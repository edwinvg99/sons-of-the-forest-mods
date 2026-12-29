// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// Une las reglas con el juego: quién manda, guardar, compartir y avisar.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Comun;
using RedLoader;
using Sons.Atmosphere;
using Sons.Environment;
using SonsSdk;
using TheForest.Utils;
using UnityEngine;
using static Comun.Idioma;
namespace ClimaExtremo;

public class DatosClima { public string Estado; }
public class GuardadoClima : ICustomSaveable<DatosClima>
{
    public string Name =>
    "ClimaExtremo";
    public bool IncludeInPlayerSave =>
    false;
    public DatosClima Save() =>
    Clima.ParaGuardar();
    public void Load(DatosClima d) =>
    Clima.Recibir(d);
}
internal static class Clima
{
    internal const byte Protocolo = 2;
    internal static Motor M;
    internal static bool Activo;
    private static readonly GuardadoClima _g = new();
    private static bool _registrado, _sucio;
    private static DatosClima _porCargar;
    internal static readonly Puestos Estaciones = new(), Pararrayos = new(), Sirenas = new();
    internal static readonly RedMod Red = new("ClimaExtremo_Red");
    internal static bool Mando =>
    Red.Mando != null;
    internal static readonly List<Vector3> Gente = new();
    internal static float MarMaximo = 3.5f, LagoMaximo = 3f;
    internal static bool Tumba = true;

    internal static double Hora()
    {
        var t = TimeOfDayHolder.GetTimeOfDay();
        return t.Days * 24.0 + t.Hours + t.Minutes / 60.0 + t.Seconds / 3600.0;
    }

    /// <summary>Desde el panel: arranca ya a medio crecer, para que se note enseguida y no a los varios minutos.</summary>
    internal static void LanzarYa(Fenomeno f, int fuerza)
    {
        if (!Activo || !Mando)
            return;
        var e = M.Lanzar(f, fuerza, Hora());
        if (e != null)
            e.Inicio -= e.Dura * Motor.Sube(f) * .85;
    }

    internal static Evento Ahora => M.Actual(Hora());

    internal static void Entrar()
    {
        Olvidar();
        if (_registrado)
            return;
        SonsSaveTools.Register(_g);
        _registrado = true;
    }

    internal static void Olvidar()
    {
        Activo = false;
        Vista.Olvidar();
        Efectos.Olvidar();
        Rayos.Olvidar();
        Tension.Olvidar();
        Danos.Olvidar();
        Lagos.Olvidar();
        Red.Cerrar();
        Estaciones.Vaciar();
        Pararrayos.Vaciar();
        Sirenas.Vaciar();
        _porCargar = null;
        _sucio = false;
        _antes = -1;
        _avisado = _tocado = 0;
        M?.Vaciar();
        AppDomain.CurrentDomain.SetData("edwingg.clima", null);
        if (_registrado)
        {
            SonsSaveTools.Unregister(_g);
            _registrado = false;
        }
    }

    internal static void Recibir(DatosClima d) => _porCargar = d;

    internal static DatosClima ParaGuardar() =>
        Activo && Mando
        ? new DatosClima { Estado = Convert.ToBase64String(Todo()) }
        : _porCargar ?? new DatosClima { Estado = "" };

    internal static void Empezar()
    {
        if (!_registrado || Activo)
            return;
        M ??= new Motor(new System.Random());
        M.Vaciar();
        M.Cambio = () => _sucio = true;
        M.Cambia = Cambia;
        string como = "nueva";
        if (RedMod.Invitado)
        {
            Red.Eco = new Eco(Protocolo, Red.AlAnfitrion) { AlCambiar = b => Leer(b), AlSuceder = Suceso };
            como = "invitado";
        }
        else
        {
            Red.Mando = new Mando(Protocolo, Red.A) { AlPedir = (c, b) => null };
            _sucio = true;
            var d = _porCargar;
            if (d != null && !string.IsNullOrEmpty(d.Estado))
                try
                {
                    como = Leer(Convert.FromBase64String(d.Estado)) ? "cargada" : "no entendida";
                }
                catch (Exception ex)
                {
                    RLog.Warning("[Clima] cargar: " + ex.Message);
                }
        }
        _porCargar = null;
        if (Mando)
        {
            Ritmo();
            if (M.Ajustar(Hora(), true))
                _sucio = true;
        }
        Activo = true;
        _entro = Time.unscaledTime;
        _dicho = false;
        try
        {
            Lagos.Buscar();
            Danos.Preparar();
        }
        catch (Exception ex)
        {
            RLog.Warning("[Clima] lagos: " + ex.Message);
        }
        RLog.Msg($"[Clima] partida {como}: {M.Plan.Count} en camino, {Estaciones.L.Count} estaciones");
    }

    private static byte[] Todo()
    {
        var m = new MemoryStream();
        var w = new BinaryWriter(m);
        w.Write(Config.MarMaximo.Value);
        w.Write(Config.Arboles.Value);
        Estaciones.Escribir(w);
        Pararrayos.Escribir(w);
        Sirenas.Escribir(w);
        M.Escribir(w);
        w.Write(Marca);
        w.Write(Config.LagoMaximo.Value);
        return m.ToArray();
    }

    private const int Marca = 0x4F47414C;

    private static void Ritmo()
    {
        (M.CalmaMin, M.CalmaMax) = Config.Cada.Value switch { Frecuencia.Rare => (96f, 168f), Frecuencia.Often => (22f, 36f), _ => (48f, 72f) };
        M.Largura = Config.Largura.Value;
    }

    private static bool Leer(byte[] b)
    {
        try
        {
            var r = new BinaryReader(new MemoryStream(b));
            MarMaximo = r.ReadSingle();
            Tumba = r.ReadBoolean();
            Estaciones.Leer(r);
            Pararrayos.Leer(r);
            Sirenas.Leer(r);
            if (b.Length > 8 && BitConverter.ToInt32(b, b.Length - 8) == Marca)
                LagoMaximo = Mathf.Clamp(BitConverter.ToSingle(b, b.Length - 4), 0, 4);
            return M.Leer(r.ReadBytes(b.Length));
        }
        catch (Exception ex)
        {
            RLog.Warning("[Clima] estado: " + ex.Message);
            return false;
        }
    }

    // ---------- lo que pasa ----------
    private static void Cambia(Evento e, Fase f) =>
        Contar(w =>
        {
            w.Write((byte)1);
            w.Write((byte)e.Tipo);
            w.Write(e.Fuerza);
            w.Write((byte)f);
        });

    /// <summary>Le pasa a todos, a mí también.</summary>
    internal static void Contar(Action<BinaryWriter> f)
    {
        var m = new MemoryStream();
        f(new BinaryWriter(m));
        var b = m.ToArray();
        Red.Mando?.Contar(b);
        Suceso(b);
    }

    private static void Suceso(byte[] b)
    {
        try
        {
            var r = new BinaryReader(new MemoryStream(b));
            switch (r.ReadByte())
            {
                case 1:
                    {
                        var t = (Fenomeno)r.ReadByte();
                        int fu = r.ReadByte();
                        var f = (Fase)r.ReadByte();
                        if (Config.Avisos.Value)
                            Vista.Cartel(Textos.Nombre(t) + (f is Fase.Empieza or Fase.Fuerte ? " · " + Textos.Fuerza(fu) : ""), Textos.Avisa(t, f), f is Fase.Fuerte or Fase.Ojo);
                        if (f is Fase.Empieza or Fase.Ojo)
                            Rayos.Sirena();
                        Tension.Cambio(f);
                        break;
                    }
                case 2:
                    {
                        var t = (Fenomeno)r.ReadByte();
                        float h = r.ReadSingle();
                        if (Config.Avisos.Value)
                            Vista.Cartel((Comun.Idioma.Chino
                            ? $"即将来临：{Textos.Nombre(t)}"
                            : T($"Se acerca: {Textos.Nombre(t)}", $"Incoming: {Textos.Nombre(t)}")), Textos.Falta(h) + " · " + Textos.Consejo(t), true);
                        Rayos.Sirena();
                        Tension.Aviso(true);
                        break;
                    }
                case 3:
                    {
                        var t = (Fenomeno)r.ReadByte();
                        if (Config.Avisos.Value)
                            Avisar(Textos.Senal(t), 5f);
                        Tension.Aviso(false);
                        break;
                    }
                case 4:
                    {
                        var p = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                        Rayos.Cae(p, r.ReadByte());
                        break;
                    }
                case 5:
                    {
                        var p = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                        Rayos.Prende(p, r.ReadSingle());
                        break;
                    }
                case 6:
                    {
                        var p = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                        byte q = r.ReadByte();
                        bool cayo = q == 2;
                        float dd = (p - LocalPlayer.Transform.position).magnitude;
                        if (dd > 90f)
                            break;
                        Musica.Golpe((cayo ? "rompe" : "cruje") + UnityEngine.Random.Range(1, cayo ? 3 : 4), cayo ? 1f : .75f, p, UnityEngine.Random.Range(.65f, .95f));
                        if (q == 0)
                            break;
                        if (Config.Avisos.Value && Time.unscaledTime > _proxGrieta)
                        {
                            _proxGrieta = Time.unscaledTime + 45f;
                            Vista.Cartel(cayo
                            ? T("El viento tumbó una parte de la base", "The wind tore down part of your base")
                            : T("El viento está aflojando la base", "The wind is loosening your base"), T("Lo torcido se puede reparar con el martillo de reparar.", "Bent pieces can be fixed with the repair tool."), true);
                        }
                        break;
                    }
            }
        }
        catch (Exception ex) { RLog.Warning("[Clima] suceso: " + ex.Message); }
    }

    internal static void Avisar(string s, float d = 3.5f)
    {
        try
        {
            if (Comun.EnPantalla.Si)
                SonsTools.ShowMessage(s, d);
        }
        catch { }
    }

    /// <summary>Con una estación se avisa tres horas antes y con nombre; sin ella, solo una señal poco antes.</summary>
    private static ushort _avisado, _tocado;

    private static void Anunciar(double h)
    {
        var p = M.Proximo(h);
        if (p == null || M.Actual(h) != null)
            return;
        double f = p.Inicio - h;
        if (Estaciones.L.Count > 0)
        {
            if (f < 3 && _avisado != p.Num)
            {
                _avisado = _tocado = p.Num;
                Contar(w =>
                {
                    w.Write((byte)2);
                    w.Write((byte)p.Tipo);
                    w.Write((float)f);
                });
            }
        }
        else if (f < 1.2 && _tocado != p.Num)
        {
            _tocado = p.Num;
            Contar(w =>
            {
                w.Write((byte)3);
                w.Write((byte)p.Tipo);
            });
        }
    }

    // ---------- el pulso ----------
#if PRUEBA
    internal static double Corre;
#endif
    private static float _prox, _proxPublica, _entro, _proxGrieta;
    private static double _antes = -1;
    private static bool _dicho;
    private static string _roto;
    internal static Aire Quiere;

    internal static void Paso()
    {
        if (!Activo || LocalPlayer.Transform == null) return;
        float t = Time.unscaledTime;
        try
        {

#if PRUEBA
            Medir.R.Restart();
            try
            {
#endif
                Red.Paso();
                Vista.Paso(t);
                Efectos.Cuadro();
                Lagos.Cuadro();
#if PRUEBA
                if (Corre > 0)
                {
                    Corre -= .01;
                    Rayos.Turno(.01);
                    Danos.Turno(.01);
                }
#endif
                Rayos.Paso(t);
                Tension.Paso(t);
#if PRUEBA
            }
            finally { Medir.Gasto = Medir.R.Elapsed.TotalMilliseconds; }
            if (Medir.SinTurno) return;
#endif
            if (t < _prox) return;
            _prox = t + .5f;
            double h = Hora();
            if (Mando)
            {
                Ritmo();
                var p = M.Permite;
                p[1] = Config.Tormentas.Value;
                p[2] = Config.Huracanes.Value;
                p[3] = Config.Inundaciones.Value;
                p[4] = Config.Sequias.Value;
                p[5] = Config.Ventiscas.Value;
                p[6] = Config.Nieblas.Value;
                p[7] = Config.Vendavales.Value;
                if (LagoMaximo != Config.LagoMaximo.Value)
                {
                    LagoMaximo = Config.LagoMaximo.Value;
                    Lagos.Turno(0);
                    _sucio = true;
                }
                if (MarMaximo != Config.MarMaximo.Value || Tumba != Config.Arboles.Value)
                {
                    MarMaximo = Config.MarMaximo.Value;
                    Tumba = Config.Arboles.Value;
                    _sucio = true;
                }
                bool pausa = OtroManda();
                if (pausa != M.Pausa)
                {
                    M.Pausa = pausa;
                    RLog.Msg("[Clima] el mod Clima y hora " + (pausa ? "tiene el clima fijo: no empiezo nada" : "lo soltó"));
                }
                M.Paso(h, (int)SeasonsManager.ActiveSeason);
                Anunciar(h);
                _sucio |= Estaciones.Paso(Obra.Donde(Obra.Estacion), t) | Pararrayos.Paso(Obra.Donde(Obra.Rayos), t) | Sirenas.Paso(Obra.Donde(Obra.Alarma), t);
                if (_sucio && t > _proxPublica)
                {
                    _sucio = false;
                    _proxPublica = t + 1f;
                    Red.Mando.Publicar(Todo());
                }
            }
            else Vigilar(t);
            Quiere = Motor.Medir(M.Actual(h), h);
            Quiere.Mar = Mathf.Min(Quiere.Mar, MarMaximo);
            Quiere.Lago *= LagoMaximo;
            double dh = _antes < 0 ? 0 : Math.Clamp(h - _antes, 0, .25);
            _antes = h;
#if PRUEBA
            Medir.R.Restart();
#endif
            Efectos.Turno(h, dh);
#if PRUEBA
            Medir.GastoTurno = Medir.R.Elapsed.TotalMilliseconds;
#endif
            if (Mando)
            {
                Rayos.Turno(dh);
                Danos.Turno(dh);
            }
            Compartir();
        }
        catch (Exception ex)
        {
            var s = ex.ToString();
            if (s != _roto)
            {
                _roto = s;
                RLog.Error("[Clima] " + s);
            }
        }
    }

    /// <summary>Para los otros mods míos: viento, lluvia, nieve, sequía, subida del mar en metros, visibilidad y qué es.</summary>
    private static readonly float[] _dato = new float[8];

    private static void Compartir()
    {
        var a = Efectos.A;
        _dato[0] = a.Viento;
        _dato[1] = a.Lluvia;
        _dato[2] = a.Nieve;
        _dato[3] = a.Calor;
        _dato[4] = a.Mar;
        _dato[5] = a.Ver;
        _dato[6] = (float)(Ahora?.Tipo ?? 0);
        _dato[7] = Rayos.Cayeron;
        AppDomain.CurrentDomain.SetData("edwingg.clima", _dato);
    }

    /// <summary>Si el mod Clima y hora tiene fijo el clima o la estación, manda él.</summary>
    private static Func<bool> _otro;

    private static bool OtroManda()
    {
        if (_otro == null)
        {
            _otro = () => false;
            try
            {
                var a = AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(x => x.GetName().Name == "ClimaHora");
                var c = a?.GetTypes().FirstOrDefault(x => x.Name == "Config");
                if (c != null)
                {
                    object V(string n)
                    {
                        var e = c.GetProperty(n)?.GetValue(null);
                        return e?.GetType().GetProperty("Value")?.GetValue(e);
                    }
                    _otro = () => V("Activado") is true
                    && (Convert.ToInt32(V("ClimaFijo")) != 0 || Convert.ToInt32(V("AmbienteRapido")) != 0);
                    _ = _otro();
                }
            }
            catch (Exception ex)
            {
                _otro = () => false;
                RLog.Warning("[Clima] otro mod: " + ex.Message);
            }
        }
        return _otro();
    }

    private static void Vigilar(float t)
    {
        var e = Red.Eco;
        if (_dicho || e == null || e.Conectado || !e.OtraVersion && t - _entro < 45f)
            return;
        _dicho = true;
        Avisar(e.OtraVersion
        ? T("Quien aloja tiene otra versión de Clima extremo. Pónganse la misma.", "The host has a different version of Extreme Weather. Use the same one.")
        : T("Quien aloja no tiene Clima extremo.", "The host does not have Extreme Weather."), 8f);
    }
}
