// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// El huerto dentro del juego: labrar con la azada, sembrar, cosechar, y revisar las parcelas por turnos. No calcula nada en cada cuadro.
using System;
using System.Collections.Generic;
using System.Linq;
using RedLoader;
using Sons.Atmosphere;
using Sons.Environment;
using SonsSdk;
using TheForest.Utils;
using UnityEngine;
using static Comun.Idioma;
namespace Agricultura;
/// <summary>Lo que va dentro de la partida.</summary>
public class DatosHuerto { public string Parcelas, Kelvin; }
public class GuardadoHuerto : ICustomSaveable<DatosHuerto>
{
    public string Name => "AgriculturaHuerto";
    public bool IncludeInPlayerSave => false;
    public DatosHuerto Save() =>
        new() { Parcelas = Huerto.ParaGuardar(), Kelvin = Kelvin.ParaGuardar() ?? "" };

    public void Load(DatosHuerto d)
    {
        Huerto.Recibir(d?.Parcelas);
        Kelvin.Recibir(d?.Kelvin);
    }
}
internal static class Huerto
{
    internal static readonly Motor M = new();
    internal static bool Activo;
    private static readonly GuardadoHuerto _guardado = new();
    private static bool _registrado;
    private static string _porCargar;

    private sealed class Visto
    {
        internal Parcela P;
        internal Dibujo.Cuerpo C;
        internal bool Cerca, Enferma;
        internal int Corte = -1;
        internal float Repaso;
    }

    internal static Anfitrion Anf;
    internal static Invitado Inv;
    private static readonly List<Visto> _v = new(), _cerca = new();
    private static readonly Dictionary<Parcela, Visto> _de = new();
    private static Visto _mira;
    private static int _turno;
    private static float _proxTurno, _proxMira;
    private static readonly System.Random _azar = new();
    private const float Alcance = 3.4f;
    internal static readonly float[] Lejanias = { 24f, 60f, 130f };

    internal static double Hora()
    {
        var t = TimeOfDayHolder.GetTimeOfDay();
        return t.Days * 24.0 + t.Hours + t.Minutes / 60.0 + t.Seconds / 3600.0;
    }

    internal static Clima Tiempo()
    {
        var c = new Clima();
        try
        {
            c.Estacion = (int)SeasonsManager.ActiveSeason;
            var w = TheForest.World.WeatherSystem.Instance;
            c.Llueve = w != null && w.IsRaining && !w.IsSnowing;
        }
        catch { }
        return c;
    }

    // ---------- entrar, salir, guardar ----------
    /// <summary>Va antes de que cargue la partida: así el juego nos entrega el huerto guardado.</summary>
    internal static void Entrar()
    {
        Olvidar();
        Semillas.Entrar();
        if (_registrado)
            return;
        SonsSaveTools.Register(_guardado);
        _registrado = true;
    }

    internal static void Olvidar()
    {
        Activo = false;
        Kelvin.Olvidar();
        Cartel.Quitar();
        Bolsa.Cerrar();
        Regadera.Olvidar();
        Latas.Olvidar();
        Tuberia.Olvidar();
        Pozos.Olvidar();
        foreach (var v in _v)
            v.C?.Quitar();
        _v.Clear();
        _cerca.Clear();
        _de.Clear();
        _mira = null;
        M.Vaciar();
        Anf = null;
        Inv = null;
        _porCargar = null;
        _golpe = null;
        Semillas.Olvidar();
        if (_registrado)
        {
            SonsSaveTools.Unregister(_guardado);
            _registrado = false;
        }
    }

    internal static void Recibir(string s) { _porCargar = s ?? ""; }
    internal static string ParaGuardar() => Activo && Anf != null ? M.Guardar(Hora(), Tiempo()) : _porCargar ?? "";

    /// <summary>Con el mundo ya cargado, y su hora puesta.</summary>
    internal static void Empezar()
    {
        if (!_registrado || Activo) return;
        Dibujo.Cargar();
        string r = "invitado";
        if (Red.SoyInvitado)
            Inv = new Invitado(M, Hora, Tiempo, b => Red.Evento.AlAnfitrion(b), _azar) { AlLlegar = p => Tocar(p), AlQuitar = Soltar, AlContar = Kelvin.Contado };
        else
        {
            r = M.Cargar(_porCargar, Hora());
            Anf = new Anfitrion(M, Hora, Tiempo, (c, b) => Red.Evento.A(c, b), _azar)
            {
                AlCambiar = (p, q) =>
                {
                    if (q == Que.Quitar)
                        Soltar(p);
                    else
                        Tocar(p);
                }
            };
            Ajustar();
        }
        _porCargar = null;
        foreach (var p in M.Parcelas)
            Meter2(p);
        Activo = true;
        Red.Empezar();
        for (int i = 0; i < 4; i++)
            Turno(_v.Count / 4 + 1);
        RLog.Msg($"[Agro] huerto: {r}; {M.Parcelas.Count} parcelas; hora {Hora():F2}");
    }

    internal static void Ajustar()
    {
        if (Anf == null)
            return;
        M.Ritmo = Config.Ritmo.Value;
        M.ConSed = Config.Sed.Value;
        M.ConSuelo = Config.Suelo.Value;
        M.ConPlagas = Config.Plagas.Value;
        M.ConDeposito = Config.Deposito.Value;
    }

    private static Visto Meter2(Parcela p)
    {
        var v = new Visto { P = p };
        _v.Add(v);
        _de[p] = v;
        return v;
    }

    /// <summary>Una parcela nueva o que cambió: se ve enseguida.</summary>
    private static void Tocar(Parcela p)
    {
        if (!_de.TryGetValue(p, out var v))
            v = Meter2(p);
        if (LocalPlayer.Transform != null)
            Revisar(v, LocalPlayer.Transform.position, Hora());
        if (p.Tipo != Clase.Bancal)
            Aparato.Tocar(p);
        _proxMira = 0;
    }

    /// <summary>Algo la cambió sin ser el jugador: se ve enseguida.</summary>
    internal static void Repintar(Parcela p) => Tocar(p);

    private static void Soltar(Parcela p)
    {
        if (!_de.Remove(p, out var v))
            return;
        _v.Remove(v);
        _cerca.Remove(v);
        v.C?.Quitar();
        if (_mira == v)
            Mirar(null);
    }

    /// <summary>Pide algo al anfitrión, o lo hace de una vez si el anfitrión soy yo. La respuesta llega siempre una sola vez; null es que nadie contestó.</summary>
    internal static void Pedir(Que q, Parcela p, byte dato, Parcela nueva, Action<Respuesta?> fin, ushort extra = 0)
    {
        if (Anf != null)
            fin(Anf.Hacer(q, p?.Num ?? 0, dato, nueva, extra));
        else if (Inv != null)
            Inv.Pedir(q, p?.Num ?? 0, dato, nueva, Time.unscaledTimeAsDouble, fin, extra);
    }

    // ---------- el pulso ----------
    internal static void Paso()
    {
        if (!Activo)
            return;
        float t = Time.unscaledTime;
        Cr(null);
        Chorro.Paso();
        Kelvin.Lluvia.Paso();
        Cr("chorro");
        if (Anf == null || Anf.Invitados > 0)
            Red.Paso(Time.unscaledTimeAsDouble);
        Cr("red");
        if (Objetos.BolsaDelFuego is { } fuego)
            Carta.Paso(fuego);
        if (Bolsa.Abierta)
            Bolsa.Paso();
        else if (_mira != null)
        {
            LataVista.Ver(false);
            Teclas(t);
        }
        else if (!Latas.Paso(t, !Ocupado()))
            TeclaGuia(t);
        if (_golpe != null && Time.time >= _golpeEn)
        {
            var g = _golpe.Value;
            _golpe = null;
            Labrar(g.P, g.N, g.Giro);
        }
        if (t >= _proxMira)
        {
            _proxMira = t + .08f;
            if (_cerca.Count > 0)
                Mirar();
            else if (_mira != null)
                Mirar(null);
            Cr("mirar");
        }
        if (t >= _proxTurno)
        {
            _proxTurno = t + .25f;
            _clima = Tiempo();
            Sazon.Mira();
            Cr("clima");
            Fogon.Paso(t, Anf != null);
            Cr("fogon");
            Kelvin.Paso(t);
            Cr("kelvin");
            Aparato.Paso(t, M, Anf);
            Cr("aparato");
            Tuberia.Paso(t, M);
            Cr("tuberia");
            Objetos.PasoBolsa(t);
            Cr("bolsa");
            Turno((_v.Count + 3) / 4);
            Cr("turno");
            if (t >= _proxAjuste)
            {
                _proxAjuste = t + 2f;
                Ajustar();
                Red.Vigilar(t);
                Semillas.Regalar();
                Cr("ajuste");
            }
        }
    }

    [System.Diagnostics.Conditional("PRUEBA")]
    private static void Cr(string que)
    {
#if PRUEBA
        Prueba.Tramo(que);
#endif
    }

    private static Clima _clima;
    private static float _proxAjuste;

    /// <summary>Revisa unas pocas parcelas: en un segundo pasa por todas.</summary>
    private static void Turno(int cuantas)
    {
        var y = LocalPlayer.Transform;
        if (y == null || _v.Count == 0) return;
        var c = y.position;
        double h = Hora();
        for (; cuantas > 0; cuantas--)
        {
            if (_turno >= _v.Count) _turno = 0;
            Revisar(_v[_turno++], c, h);
        }
    }

    private static void Revisar(Visto v, Vector3 c, double h)
    {
        var p = v.P;
        M.Crecer(p, h, _clima);
        if (Anf != null
        && (p.Riesgo < 0 || h - p.Riesgo > .25 || h < p.Riesgo)
        && M.Revisar(p, h, _clima, _azar) != 0)
            Anf.Cambio(p);
        float dx = p.X - c.x, dy = p.Y - c.y, dz = p.Z - c.z, d = dx * dx + dy * dy + dz * dz;
        bool cerca = d < 7f * 7f;
        if (cerca != v.Cerca)
        {
            v.Cerca = cerca;
            if (cerca)
                _cerca.Add(v);
            else
                _cerca.Remove(v);
        }
        // El pasto se corta al acercarse, y se da un repaso a los pocos segundos: si el juego estaba sembrando ese trozo justo entonces, el primer corte se pierde
        if (p.Tipo != Clase.Bancal)
            return;
        Avisar(v, d);
        int l = 0;
        while (l < 3 && d > Lejanias[l] * Lejanias[l])
            l++;
        if (v.C == null || !v.C.Vivo)
        {
            if (l == 3)
                return;
            v.C = new Dibujo.Cuerpo(p);
        }
        if (l < 2 && (v.Corte != Siembra || v.Repaso > 0 && Time.time > v.Repaso))
        {
            v.Repaso = v.Corte != Siembra ? Time.time + 4f : 0;
            v.Corte = Siembra;
            Pasto(new Vector3(p.X, p.Y, p.Z), .88f);
        }
        v.C.Poner(p, l);
    }

    /// <summary>Cuando a una mata cercana le cae una plaga, se avisa una vez.</summary>
    private static void Avisar(Visto v, float d)
    {
        var p = v.P;
        bool mal = p.Plaga is Plaga.Hongo or Plaga.Pulgon;
        if (mal == v.Enferma)
            return;
        v.Enferma = mal;
        if (!mal || !Activo || d > 40f * 40f || Motor.De(p.Cultivo) is not { } f)
            return;
        Avisar(p.Plaga == Plaga.Hongo
            ? (Chino
            ? $"一块{T(f.Es, f.En)}地感染了真菌。"
            : T($"Le salió hongo a una parcela de {f.Es.ToLowerInvariant()}.", $"Fungus on a plot of {f.En.ToLowerInvariant()}."))
            : (Chino
            ? $"一块{T(f.Es, f.En)}地有蚜虫。"
            : T($"Le cayó pulgón a una parcela de {f.Es.ToLowerInvariant()}.", $"Aphids on a plot of {f.En.ToLowerInvariant()}.")));
    }

    /// <summary>Cuántas veces ha vuelto a sembrar el juego su pasto: lo hace al cambiar la calidad gráfica en plena partida, y ahí toca despejar otra vez.</summary>
    internal static int Siembra;

    public static void AlSembrarPasto()
    {
        Siembra++;
#if PRUEBA
        RLog.Msg("[Agro] pasto sembrado otra vez " + Siembra);
#endif
    }

    internal static void EscucharPasto(HarmonyLib.Harmony h)
    {
        foreach (var n in new[] { "Init", "InitCells", "InitCellsFast", "RefreshGrassRenderingSettings" })
            try
            {
                h.Patch(HarmonyLib.AccessTools.Method(typeof(AdvancedTerrainGrass.GrassManager), n), postfix: new HarmonyLib.HarmonyMethod(typeof(Huerto), nameof(AlSembrarPasto)));
            }
            catch (Exception ex)
            {
                RLog.Warning("[Agro] pasto " + n + ": " + ex.Message);
            }
    }

    internal static void Pasto(Vector3 p, float radio)
    {
#if PRUEBA
        RLog.Msg($"[Agro] despejo {p.ToString("F0")} celdas {AdvancedTerrainGrass.GrassManager._instance?.isActiveAndEnabled} jugador {LocalPlayer.Transform?.position.ToString("F0")}");
#endif
        try
        {
            var g = AdvancedTerrainGrass.GrassManager._instance;
            if (g != null)
                g.RemoveGrass(p, radio);
        }
        catch (Exception ex)
        {
            RLog.Warning("[Agro] pasto: " + ex.Message);
        }
    }

    // ---------- mirar y teclas ----------
    private static bool Ocupado() =>
        Bolsa.Abierta || !LocalPlayer.IsInWorld || Cursor.lockState != CursorLockMode.Locked;

    private static void Mirar()
    {
        var k = LocalPlayer.MainCamTr;
        if (k == null || Ocupado())
        {
            Mirar(null);
            return;
        }
        Vector3 o = k.position, f = k.forward;
        Visto r = null;
        float mejor = Alcance;
        foreach (var v in _cerca)
        {
            if (v.P.Tipo == Clase.Invernadero || v.P.EsAparato && !Aparato.Hay(v.P))
                continue;
            float d = Rayo(v.P, o, f, v.P.Tipo switch { Clase.Bancal => .2f, Clase.Control or Clase.Aspersor or Clase.Semillero or Clase.Cosechadora => 1.75f, Clase.Silo => 3.2f, _ => 1.1f });
            if (d < mejor)
            {
                mejor = d;
                r = v;
            }
        }
        if (r == null)
            foreach (var v in _cerca)
            {
                if (v.P.Tipo != Clase.Bancal)
                    continue;
                float d = Rayo(v.P, o, f, Alto(v.P));
                if (d > .05f && d < mejor)
                {
                    mejor = d;
                    r = v;
                }
            }
        Mirar(r);
    }

    private static void Mirar(Visto v)
    {
        if (Comun.Libro.EnMano)
            v = null;
        if (v != _mira)
        {
            _desde = -1;
            _mira = v;
        }
        if (v == null)
            Cartel.Quitar();
        else
            Cartel.Poner(v.P, _desde < 0 ? 0 : Time.unscaledTime - _desde);
    }

    private static float Alto(Parcela p) => Motor.Etapa(p) switch { -1 => .2f, 0 => .35f, 1 => .8f, _ => 2f };

    /// <summary>A qué distancia toca el rayo la caja de la parcela, con ese alto.</summary>
    private static float Rayo(Parcela p, Vector3 o, Vector3 f, float alto)
    {
        var (ox, oz) = Motor.Local(p, o.x, o.z);
        var (fx, fz) = Motor.Local(p, p.X + f.x, p.Z + f.z);
        float a = 0f, b = Alcance, h = p.Tipo switch { Clase.Compostera => .66f, Clase.Bidon or Clase.Bomba or Clase.Control or Clase.Aspersor => .32f, Clase.Deposito => .78f, Clase.Silo => .82f, Clase.Secadero => .76f, Clase.Semillero => .60f, Clase.Cosechadora => .50f, _ => Motor.Lado / 2 }, hz = p.Tipo switch { Clase.Secadero => .38f, Clase.Semillero => .28f, _ => h };
        return Corta(ox, fx, -h, h, ref a, ref b)
            && Corta(oz, fz, -hz, hz, ref a, ref b)
            && Corta(o.y - p.Y, f.y, -.25f, alto, ref a, ref b)
            ? a
            : float.MaxValue;
    }

    private static bool Corta(float o, float f, float x0, float x1, ref float a, ref float b)
    {
        if (Mathf.Abs(f) < 1e-5f)
            return o >= x0 && o <= x1;
        float p = (x0 - o) / f, q = (x1 - o) / f;
        if (p > q)
            (p, q) = (q, p);
        if (p > a)
            a = p;
        if (q < b)
            b = q;
        return a <= b;
    }

    internal static KeyCode Tecla =>
        Config.TeclaUsar.Value;
    internal static KeyCode TeclaB =>
    Config.TeclaBolsa.Value;
    internal const float Sostener = 1.4f, SostenerB = .45f;
    private static float _desde = -1, _desdeB = -1;
    private static bool _usada;

    private static void Teclas(float t)
    {
        if (Input.GetKeyDown(TeclaB) && !Ocupado() && !Coloca())
            _desdeB = t;
        if (_desdeB >= 0)
        {
            if (Input.GetKey(TeclaB))
            {
                if (t - _desdeB >= SostenerB)
                {
                    _desdeB = -1;
                    Bolsa.Abrir();
                    return;
                }
            }
            else
            {
                _desdeB = -1;
                if (_mira.P.Tipo is Clase.Control or Clase.Cosechadora)
                    Umbral(_mira.P);
                else if (_mira.P.Lista && !_mira.P.Muerta)
                {
                    Semillas.Siguiente(_mira.P);
                    _proxMira = 0;
                }
            }
        }
        if (Input.GetKeyDown(Tecla) && !Ocupado())
        {
            _desde = t;
            _usada = false;
        }
        if (_desde < 0) return;
        if (Input.GetKey(Tecla))
        {
            if (!_usada && _mira.P.Tipo == Clase.Bancal && t - _desde >= Sostener)
            {
                _usada = true;
                _desde = -1;
                Quitar(_mira);
            }
            return;
        }
        bool corta = !_usada && t - _desde < .4f;
        _desde = -1;
        if (corta) Usar(_mira.P);
    }

    /// <summary>Sin mirar una parcela, la tecla sostenida también abre la ventana. Como el juego usa la misma para recargar y para girar lo que se va a poner, no vale con armas de disparo, con paneles, palos y demás cosas que se ponen, ni con el libro de planos.</summary>
    private static bool LibreR(Sons.Inventory.ItemInstance i) =>
        i == null
        || i._itemID is >= Azada.Id and <= 21749 or 418
        || i._itemID != 392
        && i.Data is { } d
        && (d._type & Sons.Items.Core.Types.Weapon) != 0
        && (d._type & Sons.Items.Core.Types.RangedWeapon) == 0;

    /// <summary>Con un panel, un palo, una tabla o el libro de planos en la mano, esa tecla es del juego: gira lo que se va a poner.</summary>
    private static bool Coloca()
    {
        try
        {
            if (LocalPlayer.Inventory.LeftHandItem?._itemID == 552 || Obras.Poniendo())
                return true;
            var i = LocalPlayer.Inventory.RightHandItem;
            if (LibreR(i))
                return false;
            const Sons.Items.Core.Types De = Sons.Items.Core.Types.Weapon | Sons.Items.Core.Types.Edible;
            return i._itemID == 392
            || i.Data is { } d && (d._type & De) == 0 && (d._type & Sons.Items.Core.Types.Droppable) != 0;
        }
        catch
        {
            return false;
        }
    }

    private static void TeclaGuia(float t)
    {
        if (Input.GetKeyDown(TeclaB) && !Ocupado())
            _desdeB = t;
        if (_desdeB < 0)
            return;
        if (!Input.GetKey(TeclaB))
        {
            _desdeB = -1;
            return;
        }
        if (t - _desdeB < SostenerB)
            return;
        _desdeB = -1;
        try
        {
            if (!LibreR(LocalPlayer.Inventory.RightHandItem)
            || LocalPlayer.Inventory.LeftHandItem?._itemID == 552
            || Obras.Poniendo())
                return;
        }
        catch
        {
            return;
        }
        Bolsa.Abrir();
    }

    private static void Umbral(Parcela p)
    {
        byte u = (byte)((p.Repite + 1) % (p.Tipo == Clase.Cosechadora ? 2 : Motor.Umbrales.Length));
        Pedir(Que.Ajustar, p, u, null, r =>
        {
            if (r is not { Bien: true })
            {
                Fallo(r);
                return;
            }
            if (Anf == null)
                p.Repite = u;
            Sonar("event:/player/actions/dig", new Vector3(p.X, p.Y + 1f, p.Z));
            _proxMira = 0;
        });
    }

    internal enum Hacer { Nada, Regar, SinAgua, Sembrar, SinBolsa, SinSemillas, Limpiar, Cosechar, Desyerbar, Tratar, Abonar, Compostera, Llenar, Verter, BidonVacio, SinRegadera, Almacen }

    /// <summary>Lo que haría la tecla en esta parcela, ahora mismo. El letrero dice lo mismo.</summary>
    internal static Hacer Toca(Parcela p)
    {
        if (p.Tipo == Clase.Compostera)
            return Hacer.Compostera;
        if (p.Almacena)
            return Hacer.Almacen;
        int r = Regadera.Quedan();
        if (p.EsAparato && !p.Guarda)
            return Hacer.Nada;
        if (p.Guarda)
            return r < 0 ? Hacer.SinRegadera
            : r < Regadera.Riegos && Motor.Quedan(p) > 0 ? Hacer.Llenar
            : r > 0 && p.Agua < .99 ? Hacer.Verter
            : r > 0 ? Hacer.Nada
            : Hacer.BidonVacio;
        if (!p.Lista)
            return Hacer.Nada;
        if (p.Muerta)
            return Hacer.Limpiar;
        if (p.Madura)
            return Hacer.Cosechar;
        if (p.Plaga == Plaga.Maleza)
            return Hacer.Desyerbar;
        int rem = Semillas.Remedio(p.Plaga);
        if (rem != 0 && Semillas.Dosis(rem) > 0 && Objetos.Tengo(Objetos.Rociador) > 0)
            return Hacer.Tratar;
        if (r >= 0 && M.ConSed && p.Agua < .85)
            return r > 0 ? Hacer.Regar : Hacer.SinAgua;
        bool bolsa = Semillas.TengoBolsa;
        if (bolsa && Semillas.Modo > 0 && Semillas.Dosis(Semillas.Modo) > 0)
            return M.Sirve(p, (Abono)Semillas.Modo) ? Hacer.Abonar : Hacer.Nada;
        return p.Cultivo != 0 ? Hacer.Nada
            : !bolsa ? Hacer.SinBolsa
            : Semillas.Hay(Semillas.Elegida) == 0 ? Hacer.SinSemillas
            : Hacer.Sembrar;
    }

    internal static void Usar(Parcela p)
    {
        M.Crecer(p, Hora(), Tiempo());
        var aqui = new Vector3(p.X, p.Y + .2f, p.Z);
        switch (Toca(p))
        {
            case Hacer.Sembrar:
                {
                    byte c = Semillas.Elegida;
                    ushort g = Semillas.Puesta(c).G;
                    Semillas.Sumar(c, -1, g);
                    Pedir(Que.Sembrar, p, c, null, r =>
                    {
                        if (r is { Bien: true })
                            Sonar("event:/SotF Events/player sounds/Inv/Pickups/pickup_BlueberrySeed", aqui);
                        else
                        {
                            Semillas.Sumar(c, 1, g);
                            Fallo(r);
                        }
                    }, g);
                    break;
                }
            case Hacer.Regar: Regar(p); break;
            case Hacer.SinAgua:
                Avisar(T("La regadera está vacía. Llénala en un río, un lago o un bidón.", "The watering can is empty. Fill it at a stream, a lake or a barrel."));
                break;
            case Hacer.SinBolsa:
                Avisar(T("Necesitas una bolsa de cultivo: 2 telas y 1 cuerda.", "You need a seed bag: 2 cloth and 1 rope."));
                break;
            case Hacer.SinSemillas:
                Avisar(T("No tienes semillas. Salen al recoger plantas silvestres, o de un fruto en la bolsa.", "You have no seeds. Pick wild plants, or take them from a fruit in the bag."));
                break;
            case Hacer.Limpiar:
                Pedir(Que.Limpiar, p, 0, null, r =>
                {
                    if (r is { Bien: true })
                        Sonar(Hojas, aqui);
                    else
                        Fallo(r);
                });
                break;
            case Hacer.Desyerbar:
                Pedir(Que.Desyerbar, p, 0, null, r =>
                {
                    if (r is { Bien: true })
                        Sonar(Hojas, aqui);
                    else
                        Fallo(r);
                });
                break;
            case Hacer.Tratar:
                {
                    var mal = p.Plaga;
                    int d = Semillas.Remedio(mal);
                    Semillas.SumarDosis(d, -1);
                    Pedir(Que.Tratar, p, (byte)mal, null, r =>
                    {
                        if (r is { Bien: true })
                            Chorro.Rociar(new Vector3(p.X, p.Y, p.Z));
                        else
                        {
                            Semillas.SumarDosis(d, 1);
                            Fallo(r);
                        }
                    });
                    break;
                }
            case Hacer.Abonar:
                {
                    int d = Semillas.Modo;
                    Semillas.SumarDosis(d, -1);
                    Pedir(Que.Abonar, p, (byte)d, null, r =>
                    {
                        if (r is { Bien: true })
                            Sonar("event:/player/actions/dig", aqui);
                        else
                        {
                            Semillas.SumarDosis(d, 1);
                            Fallo(r);
                        }
                    });
                    break;
                }
            case Hacer.Compostera: case Hacer.Almacen: Bolsa.AbrirDe(p); break;
            case Hacer.SinRegadera:
                Avisar(T("Ten la regadera en la mano para llenarla aquí.", "Hold the watering can to fill it here."));
                break;
            case Hacer.BidonVacio:
                Avisar(T("Está vacío. Se llena con la lluvia, con una bomba o echándole agua con la regadera.", "It is empty. Rain or a pump fills it, or you can pour water in with the watering can."));
                break;
            case Hacer.Llenar:
                Pedir(Que.Tomar, p, (byte)(Regadera.Riegos - Regadera.Quedan()), null, r =>
                {
                    if (r is { Bien: true } b)
                    {
                        Regadera.Echar(b.Frutos);
                        Sonar("event:/SotF Events/player sounds/EatDrink/Water Container/waterContainer_FillingUp", aqui);
                    }
                    else
                        Fallo(r);
                });
                break;
            case Hacer.Verter:
                {
                    int va = Regadera.Quedan();
                    Regadera.Echar(-va);
                    Pedir(Que.Verter, p, (byte)va, null, r =>
                    {
                        int entro = r is { Bien: true } b ? b.Frutos : 0;
                        if (entro < va)
                            Regadera.Echar(va - entro);
                        if (entro > 0)
                            Sonar("event:/SotF Events/player sounds/EatDrink/Water Container/waterContainer_FillingUp", aqui);
                        else
                            Fallo(r);
                    });
                    break;
                }     // lo que no cupo vuelve a la regadera
            case Hacer.Cosechar:
                {
                    var f = Motor.De(p.Cultivo);
                    int id = Objetos.DeCultivo(p.Cultivo), tope = (int)Math.Ceiling(f.Max * M.Fertil(f, p) * (1 + .06 * Genes.De(p.Genes, Genes.Rinde)));
                    ushort era = p.Genes;
                    if (Objetos.Caben(id) < tope)
                    {
                        Avisar((Chino
                        ? $"你带不下更多{T(f.Es, f.En)}了。"
                        : T($"No te cabe más: {f.Es.ToLowerInvariant()}.", $"You can't carry more {f.En.ToLowerInvariant()}.")));
                        return;
                    }
                    Pedir(Que.Cosechar, p, 0, null, r =>
                    {
                        if (r is not { Bien: true } b)
                        {
                            Fallo(r);
                            return;
                        }
                        Objetos.Dar(Objetos.DeCultivo(b.Cultivo), b.Frutos);
                        bool bolsa = Semillas.TengoBolsa;
                        if (bolsa)
                            Semillas.Sumar(b.Cultivo, b.Semillas, b.Genes);
                        Sonar(Hojas, aqui);
                        var g = Motor.De(b.Cultivo);
                        bool mejor = bolsa && Genes.Suma(b.Genes) > Genes.Suma(era);
                        Avisar((Chino
    ? $"{T(g.Es, g.En)}：{b.Frutos}" + (bolsa ? $"，种子 {b.Semillas} 粒" : "")
    : T($"{g.Es}: {b.Frutos}" + (bolsa ? $" y {b.Semillas} de semilla" : ""), $"{g.En}: {b.Frutos}" + (bolsa ? $" and {b.Semillas} seed{(b.Semillas == 1 ? "" : "s")}" : ""))) + (mejor
    ? (Chino
    ? $"。更好的种子！{Semillas.Cualidades(b.Genes)}"
    : T($". ¡Semilla mejor! {Semillas.Cualidades(b.Genes)}", $". Better seed! {Semillas.Cualidades(b.Genes)}"))
    : ""));
                    });
                    break;
                }
        }
        _proxMira = 0;
    }

    internal const string Hojas = "event:/SotF Events/Combat/Bullets/bullet_plant_impact";

    /// <summary>Lo llama la tecla, y también el botón de beber cuando se tiene la regadera en la mano.</summary>
    internal static void RegarMirada()
    {
        if (!Activo || Ocupado())
            return;
        if (_mira == null)
        {
            Avisar(T("Apunta a una parcela para regarla.", "Look at a plot to water it."));
            return;
        }
        if (_mira.P.Tipo != Clase.Bancal)
        {
            if (_mira.P.Guarda)
                Usar(_mira.P);
            return;
        }
        if (Regadera.Quedan() <= 0)
            Avisar(T("La regadera está vacía. Llénala en un río, un lago o un bidón.", "The watering can is empty. Fill it at a stream, a lake or a barrel."));
        else if (_mira.P.Lista && _mira.P.Agua < .92)
            Regar(_mira.P);
    }

    /// <summary>El clic con la bolsa en la mano: siembra o abona la parcela que se mira, y si falta algo dice qué.</summary>
    internal static void SembrarMirada()
    {
        if (!Activo || Ocupado())
            return;
        if (Semillas.Modo == 0 && Semillas.Hay(Semillas.Elegida) == 0)
        {
            Usar(Hacer.SinSemillas);
            return;
        }
        if (_mira == null || _mira.P.Tipo != Clase.Bancal)
        {
            Avisar(M.Parcelas.Any(p => p.Tipo == Clase.Bancal)
            ? T("Apunta a una parcela vacía para sembrar.", "Look at an empty plot to plant.")
            : T("Primero haz una parcela: golpea la tierra con la azada.", "Make a plot first: hit the soil with the hoe."));
            return;
        }
        var h = Toca(_mira.P);
        if (h is Hacer.Sembrar or Hacer.Abonar or Hacer.Tratar or Hacer.Limpiar or Hacer.Desyerbar or Hacer.Cosechar)
            Usar(_mira.P);
        else if (_mira.P.Cultivo != 0)
            Avisar(T("Aquí ya hay algo sembrado.", "Something is already growing here."));
    }

    private static void Usar(Hacer h)
    {
        if (h == Hacer.SinSemillas)
            Avisar(T("No tienes semillas. Salen al recoger plantas silvestres, o de un fruto en la bolsa.", "You have no seeds. Pick wild plants, or take them from a fruit in the bag."));
    }

    internal static void AbrirEnMano()
    {
        if (Activo && !Ocupado()) Bolsa.Abrir();
    }

    /// <summary>Saca la bolsa a la mano, si no está ya, y dice qué se va a sembrar.</summary>
    internal static void Sacar()
    {
        try
        {
            if (Regadera.EnMano(Objetos.Bolsa) == null && Objetos.Tengo(Objetos.Bolsa) > 0)
                LocalPlayer.Inventory.TryEquip(Objetos.Bolsa, false, true, false);
        }
        catch (Exception ex)
        {
            RLog.Warning("[Agro] sacar la bolsa: " + ex.Message);
        }
        var f = Motor.De(Semillas.Elegida);
        int n = Semillas.Hay(Semillas.Elegida);
        Avisar((Chino
        ? $"{T(f.Es, f.En)}：{n} 粒种子。看向地块并点击。"
        : T($"{f.Es}: {n} {(n == 1 ? "semilla" : "semillas")}. Apunta a una parcela y haz clic.", $"{f.En}: {n} seed{(n == 1 ? "" : "s")}. Look at a plot and click.")), 4f);
    }

    private static void Regar(Parcela p) =>
        Pedir(Que.Regar, p, 0, null, r =>
        {
            if (r is { Bien: true })
                Regadera.Gastar(new Vector3(p.X, p.Y, p.Z));
            else
                Fallo(r);
        });

    internal static void Fallo(Respuesta? r)
    {
        if (r == null)
            Avisar(T("El anfitrión no respondió.", "The host didn't respond."));
        else if (r.Value.Motivo == 1)
            Avisar(T("Otro jugador se adelantó.", "Another player got there first."));
        else if (r.Value.Motivo == 2)
            Avisar(T("Ya no cabe más.", "There is no more room."));
    }

    private static void Quitar(Visto v)
    {
        if (v == null || v.P.Tipo != Clase.Bancal)
            return;
        var p = v.P;
        Sonar("event:/player/actions/dig", new Vector3(p.X, p.Y, p.Z));
        Pedir(Que.Quitar, p, 0, null, r =>
        {
            if (r == null)
                Fallo(r);
        });
    }

    // ---------- labrar ----------
    private static (Vector3 P, Vector3 N, float Giro)? _golpe;
    private static float _golpeEn;
    internal static float Tarda = .45f;

    /// <summary>La azada empezó a bajar: la tierra se abre cuando la hoja llega al suelo.</summary>
    internal static void Golpe(Vector3 p, Vector3 n, float giro)
    {
        if (!Activo)
            return;
        _golpe = (p, n, giro);
        _golpeEn = Time.time + Tarda;
    }

    internal static bool Labrar(Vector3 a, Vector3 n, float giro)
    {
        var p = M.En(a.x, a.z, a.y, .15f);
        Parcela n2 = null;
        if (p == null)
        {
            n2 = Nueva(a, n, giro, out string no);
            if (n2 == null)
            {
                Avisar(no);
                return false;
            }
        }
        else if (p.Lista)
            return false;
        Sonar("event:/player/actions/dig", a);
        Pedir(Que.Labrar, p, 0, n2, r =>
        {
            if (r == null)
                Fallo(r);
            else if (r.Value.Motivo == 2)
                Avisar(T("No cabe: hay otra parcela muy cerca.", "No room: another plot is too close."));
        });
        return true;
    }

    private static Parcela Nueva(Vector3 a, Vector3 n, float giro, out string no)
    {
        no = T("Aquí el suelo está muy inclinado.", "The ground is too steep here.");
        if (Vector3.Angle(n, Vector3.up) > Inclina)
            return null;
        no = T("El huerto ya tiene todas las parcelas que caben.", "The garden is full.");
        if (M.Parcelas.Count >= Motor.Tope || M.DeOtraVersion)
            return null;
        var (x, z, g) = M.Acomodar(a.x, a.z, a.y, giro);
        no = T("No cabe: hay otra parcela muy cerca.", "No room: another plot is too close.");
        if (M.Choca(x, z, a.y, g))
            return null;
        // el suelo en el centro y las esquinas: tiene que haber tierra y ser parejo
        var q = Quaternion.Euler(0, g, 0);
        var s = new Vector3[5];
        no = T("Aquí no hay tierra suficiente.", "There isn't enough soil here.");
        for (int i = 0; i < 5; i++)
        {
            var o = i == 4 ? Vector3.zero : q * new Vector3(i is 0 or 3 ? -.7f : .7f, 0, i < 2 ? -.7f : .7f);
            if (!Physics.Raycast(new Vector3(x + o.x, a.y + 2f, z + o.z), Vector3.down, out var r, 4f, Suelo))
                return null;
            s[i] = r.point;
        }
        var m = Vector3.Cross(s[2] - s[0], s[1] - s[3]).normalized;
        if (m.y < 0)
            m = -m;
        var c = (s[0] + s[1] + s[2] + s[3]) / 4f;
        float sobra = 0;
        foreach (var r in s)
            sobra = Mathf.Max(sobra, Mathf.Abs(Vector3.Dot(r - c, m)));
        no = T("Aquí el suelo está muy inclinado.", "The ground is too steep here.");
        if (Vector3.Angle(m, Vector3.up) > Inclina)
            return null;
        no = T("Aquí el suelo está muy disparejo.", "The ground is too uneven here.");
        if (sobra > .16f)
            return null;
        float sube = Mathf.Clamp(Vector3.Dot(s[4] - c, m), 0f, .08f);
        c += m * sube;
        no = T("Aquí hay agua.", "There is water here.");
        if (Agua(c))
            return null;
        no = T("Algo estorba para labrar aquí.", "Something is in the way here.");
        var estorbos = Physics.OverlapBox(c + m * .75f, new Vector3(.68f, .6f, .68f), Quaternion.FromToRotation(Vector3.up, m) * q, Estorba, QueryTriggerInteraction.Ignore);
#if PRUEBA
        foreach (var e in estorbos)
        {
            string q1 = $"{e.name.Split('(')[0].Trim()} de {e.transform.root.name.Split('(')[0]}, capa {LayerMask.LayerToName(e.gameObject.layer)}";
            if (Estorbos.Add(q1) && Estorbos.Count < 40)
                RLog.Msg("[Agro] estorba " + q1);
        }
#endif
        if (estorbos.Length > 0) return null;
        return new Parcela { X = c.x, Y = c.y, Z = c.z, Giro = g, Nx = m.x, Nz = m.z, Labrado = 1, Revisada = Hora() };
    }

    internal const float Inclina = 18f;
    private static int _suelo, _estorba, _agua;
    private static int Suelo => _suelo != 0 ? _suelo : _suelo = LayerMask.GetMask("Terrain");

    private static int Estorba
    {
        get
        {
            if (_estorba == 0)
            {
                _estorba = Physics.DefaultRaycastLayers & ~Suelo & ~(1 << LocalPlayer.GameObject.layer);
                foreach (var c in LocalPlayer.Transform.GetComponentsInChildren<Collider>(true))
                    _estorba &= ~(1 << c.gameObject.layer);
            }
            return _estorba;
        }
    }

    private static bool Agua(Vector3 p)
    {
        try
        {
            if (p.y < Sons.Physics.WaterLevelSensor.GetOceanSeaLevel() + .1f)
                return true;
            if (_agua == 0)
                _agua = LocalPlayer.WaterLevelSensor._waterLayerMask.value;
            return Physics.Raycast(p + Vector3.up * 6f, Vector3.down, 6f, _agua, QueryTriggerInteraction.Collide);
        }
        catch
        {
            return false;
        }
    }

    /// <summary>La altura del suelo ahí, o la que se dio si no hay terreno cargado.</summary>
    internal static float Piso(Vector3 p, float si) =>
        Physics.Raycast(new Vector3(p.x, p.y + 6f, p.z), Vector3.down, out var r, 14f, Suelo)
        ? r.point.y
        : si;

    /// <summary>¿Hay un río o un lago a unos pasos? El mar no sirve: es agua salada.</summary>
    internal static bool AguaDulce(Vector3 p, float lejos = 3.25f)
    {
        try
        {
            if (_agua == 0)
                _agua = LocalPlayer.WaterLevelSensor._waterLayerMask.value;
            float mar = Sons.Physics.WaterLevelSensor.GetOceanSeaLevel();
            int n = lejos > 4f ? 41 : 25;
            float paso = (lejos - 1.5f) / ((n - 1) / 8 - 1);
            for (int i = 0; i < n; i++)
            {
                float a = i * Mathf.PI / 4, d = i == 0 ? 0 : 1.5f + (i - 1) / 8 * paso;
                var q = p + new Vector3(Mathf.Cos(a) * d, 5f, Mathf.Sin(a) * d);
                if (Physics.Raycast(q, Vector3.down, out var w, 12f, _agua, QueryTriggerInteraction.Collide)
                && w.point.y > mar + .3f
                && (!Physics.Raycast(q, Vector3.down, out var s, 12f, Suelo) || s.point.y < w.point.y + .05f))
                    return true;
            }
        }
        catch (Exception ex) { RLog.Warning("[Agro] agua cerca: " + ex.Message); }
        return false;
    }

    private static float _proxAviso;

    internal static void Avisar(string s, float dura = 3f)
    {
        if (Time.unscaledTime < _proxAviso)
            return;
        _proxAviso = Time.unscaledTime + 1.5f;
        try
        {
            if (Comun.EnPantalla.Si)
                SonsTools.ShowMessage(s, dura);
        }
        catch { }
    }

    internal static void Sonar(string ev, Vector3 p)
    {
        try
        {
            var s = FMOD_StudioSystem._instance;
            if (s != null)
                s.PlayOneShot(ev, p, 1f, null);
        }
        catch { }
    }
#if PRUEBA
    private static readonly HashSet<string> Estorbos = new();

    internal static string Estado()
    {
        int[] e = new int[5];
        foreach (var p in M.Parcelas)
            if (p.Tipo == Clase.Bancal)
                e[Motor.Etapa(p) + 1]++;
        return $"{M.Parcelas.Count} parcelas (vacías {e[0]}, etapas {e[1]}/{e[2]}/{e[3]}/{e[4]}); cerca {_cerca.Count}; miro {(_mira == null ? "nada" : Cartel.Texto(_mira.P))}; hora {Hora():F2}; capas que estorban {Estorba:x}";
    }

    internal static string Probar(Vector3 a, Vector3 n, float giro)
    {
        if (M.En(a.x, a.z, a.y, .15f) != null)
            return "ya hay";
        var p = Nueva(a, n, giro, out string no);
        if (p == null)
            return no;
        Meter(p);
        return "labrada";
    }

    internal static string Rayos()
    {
        var k = LocalPlayer.MainCamTr;
        string r = "";
        foreach (var v in _cerca)
            r += $" [{v.P.X:F2} {v.P.Y:F2} {v.P.Z:F2} giro {v.P.Giro:F0}: {Rayo(v.P, k.position, k.forward, Alto(v.P)):F2}]";
        return r;
    }

    internal static void ComoInvitado()
    {
        Anf = null;
        foreach (var v in _v)
            v.C?.Quitar();
        _v.Clear();
        _cerca.Clear();
        _de.Clear();
        Mirar(null);
        M.Vaciar();
        Inv = new Invitado(M, Hora, Tiempo, b => Red.Evento.AlAnfitrion(b), _azar) { AlLlegar = p => Tocar(p), AlQuitar = Soltar };
    }

    internal static void Meter(Parcela p)
    {
        M.Agregar(p);
        Meter2(p);
    }

    internal static void Vaciar()
    {
        for (int i = _v.Count - 1; i >= 0; i--)
            if (_v[i].P.Tipo == Clase.Bancal)
                Anf.Hacer(Que.Quitar, _v[i].P.Num, 0, null);
    }

    internal static void Ya()
    {
        _clima = Tiempo();
        foreach (var v in _v)
            Revisar(v, LocalPlayer.Transform.position, Hora());
    }

    internal static Parcela Mirada =>
    _mira?.P;
#endif
}

