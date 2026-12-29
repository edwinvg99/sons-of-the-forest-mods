// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// Une las reglas con la partida: quién manda, guardar, compartir y lo que pide cada jugador.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Comun;
using HarmonyLib;
using RedLoader;
using SonsSdk;
using TheForest.Utils;
using UnityEngine;
using static Comun.Idioma;
namespace Minerales;

public class DatosMinas { public string Estado; }
public class GuardadoMinas : ICustomSaveable<DatosMinas>
{
    public string Name =>
    "Minerales";
    public bool IncludeInPlayerSave =>
    false;
    public DatosMinas Save() =>
    Minas.ParaGuardar();
    public void Load(DatosMinas d) =>
    Minas.Recibir(d);
}
internal enum Pide : byte { Golpe = 1, Meter, Sacar, Armas }
internal static class Minas
{
    internal const byte Protocolo = 2;
    internal static readonly Motor M = new();
    internal static bool Activo;
    internal static readonly RedMod Canal = new("Minerales_Red");
    internal static bool Mando =>
    Canal.Mando != null;
    private static readonly GuardadoMinas _g = new();
    private static bool _registrado, _sucio, _parche;
    private static DatosMinas _porCargar;
    internal static readonly List<Vector3> Gente = new();

    /// <summary>El mod viejo de minerales todavía está instalado: ese lo maneja y aquí no se pone nada, para no tener dos veces lo mismo.</summary>
    internal static bool Doble
    {
        get
        {
            _doble ??= AppDomain.CurrentDomain.GetAssemblies().Any(a => a.GetName().Name == "Minerales");
            return _doble.Value;
        }
    }

    private static bool? _doble;
    /// <summary>Hay vetas en esta partida. La cantidad la decide quien aloja.</summary>
    internal static bool Hay => !Doble && Activo && M.Densidad > 0;

    internal static void Entrar()
    {
        Olvidar();
        if (_registrado)
            return;
        SonsSaveTools.Register(_g);
        SonsSaveTools.Register(Forja.Guardado);
        _registrado = true;
    }

    internal static void Olvidar()
    {
        Activo = false;
        Ruidos.Calla();
        Ventana.Olvidar();
        Vetas.Olvidar();
        Forja.Olvidar();
        Cosas.Olvidar();
        Canal.Cerrar();
        _porCargar = null;
        _sucio = false;
        _van.Vaciar();
        M.Vaciar();
        foreach (var p in Puesta.Todas)
            if (p != null)
                p.H = null;
        if (_registrado)
        {
            SonsSaveTools.Unregister(_g);
            SonsSaveTools.Unregister(Forja.Guardado);
            _registrado = false;
        }
    }

    internal static void Recibir(DatosMinas d) => _porCargar = d;

    internal static DatosMinas ParaGuardar() =>
        Activo && Mando
        ? new DatosMinas { Estado = Convert.ToBase64String(M.Bytes(true)) }
        : _porCargar ?? new DatosMinas { Estado = "" };

    private static void Parches()
    {
        if (_parche)
            return;
        _parche = true;
        var h = new HarmonyLib.Harmony("minerales");
        void P(Type t, string m, string mio, Type de)
        {
            try
            {
                h.Patch(AccessTools.Method(t, m), postfix: new HarmonyMethod(de, mio));
            }
            catch (Exception ex)
            {
                RLog.Error($"[Minas] {t.Name}.{m}: {ex.Message}");
            }
        }
        foreach (var n in new[] { "OnAttackStart", "OnGroundAttackStart", "OnTreeChopStart" })
            P(typeof(Sons.Weapon.GenericMeleeWeaponController), n, nameof(Vetas.AlGolpear), typeof(Vetas));
        try
        {
            h.Patch(AccessTools.Method(typeof(Sons.Gameplay.TreeCutting.TreeCutManager), "CheckPercentage"), new HarmonyMethod(typeof(Forja), nameof(Forja.AntesDeCaer)), new HarmonyMethod(typeof(Forja), nameof(Forja.DespuesDeCaer)));
        }
        catch (Exception ex)
        {
            RLog.Error("[Minas] tala: " + ex.Message);
        }
        P(typeof(Sons.Player.InventoryProps), "InitializeCallback", nameof(Forja.AlEmpunar), typeof(Forja));
        try
        {
            h.Patch(AccessTools.Method(typeof(Sons.Multiplayer.Client.CoopPlayerRemoteSetup), "Attached"), new HarmonyMethod(typeof(Minas), nameof(AlLlegarOtro)));
        }
        catch (Exception ex)
        {
            RLog.Warning("[Minas] manos: " + ex.Message);
        }
    }

    public static void AlLlegarOtro(Sons.Multiplayer.Client.CoopPlayerRemoteSetup __instance)
    {
        try
        {
            if (_registrado)
                Cosas.Manos(__instance._inventoryProps);
        }
        catch (Exception ex)
        {
            RLog.Warning("[Minas] manos: " + ex.Message);
        }
    }

    internal static void Empezar()
    {
        if (!_registrado || Activo)
            return;
        Parches();
        M.Vaciar();
        M.Yo = MiNumero();
        M.Medir = Vetas.Medir;
        M.DiasVuelve = Config.Dias.Value;
        M.Cambio = () => _sucio = true;
        string como = "nueva";
        if (RedMod.Invitado)
        {
            Canal.Eco = new Eco(Protocolo, Canal.AlAnfitrion)
            {
                AlCambiar = b =>
                {
                    M.Leer(b);
                    foreach (var p in Puesta.Todas)
                        if (p != null)
                            p.H = null;
                    Forja.RepintarTodo();
                },
                AlSuceder = Suceso
            };
            como = "invitado";
        }
        else
        {
            Canal.Mando = new Mando(Protocolo, Canal.A) { AlPedir = Atender };
            var d = _porCargar;
            if (d != null && !string.IsNullOrEmpty(d.Estado))
                try
                {
                    como = M.Leer(Convert.FromBase64String(d.Estado)) ? "cargada" : "no entendida";
                }
                catch (Exception ex)
                {
                    RLog.Warning("[Minas] cargar: " + ex.Message);
                }
            if (M.Semilla == 0)
                M.Semilla = new System.Random().Next(1, int.MaxValue);
            float den = Config.Densidad.Value;
            if (M.Densidad != den)
            {
                M.Densidad = den;
                M.Olvidar();
            }
            _sucio = true;
        }
        _porCargar = null;
        Activo = true;
        _entro = Time.unscaledTime;
        _dicho = false;
        _avisadas = false;
        Forja.Todo();
        Enganchar();
        RLog.Msg($"[Minas] partida {como}: {M.Tocadas} vetas picadas, {M.Hornos.Count} fundidoras, {Forja.Mias.Count} armas recubiertas");
    }

    /// <summary>El número de Steam: es el mismo cada vez que esta persona entra, así su cuenta de cada veta no se pierde.</summary>
    private static ulong MiNumero()
    {
        try
        {
            return Steamworks.SteamUser.GetSteamID().m_SteamID;
        }
        catch (Exception ex)
        {
            RLog.Warning("[Minas] número: " + ex.Message);
            return 1;
        }
    }

    /// <summary>El taladro saca lo de la veta que tenga cerca.</summary>
    private static void Enganchar()
    {
        AppDomain.CurrentDomain.SetData("edwingg.vetas", (Func<float, float, float, int>)((x, y, z) =>
        {
            var m = Activo ? M.Junto(x, z, 9f) : null;
            return m == null ? 0 : Motor.Item(m.De);
        }));
    }

    // ---------- lo que pide un jugador ----------
    private static void Pedir(Pide q, Action<BinaryWriter> mas, Action<byte[]> fin)
    {
        var m = new MemoryStream();
        var w = new BinaryWriter(m);
        w.Write((byte)q);
        mas(w);
        var b = m.ToArray();
        if (Mando)
        {
            var r = Atender(0, b);
            fin?.Invoke(r);
        }
        else if (Canal.Eco != null)
            Canal.Eco.Pedir(b, Time.unscaledTimeAsDouble, r => fin?.Invoke(r));
        else
            fin?.Invoke(null);
    }

    private static byte[] Atender(uint c, byte[] b)
    {
        try
        {
            var r = new BinaryReader(new MemoryStream(b));
            switch ((Pide)r.ReadByte())
            {
                case Pide.Golpe:
                    {
                        int celda = r.ReadUInt16(), item = r.ReadUInt16();
                        var g = (Metal)r.ReadByte();
                        ulong q = r.ReadUInt64();
                        if (g > Metal.Solafita)
                            return null;
                        if (q == 0)
                            q = 100 + c;
                        int s = M.Golpe(q, celda, item, g, out var de);
                        if (s != -2)
                            Contar(w =>
                            {
                                w.Write((byte)1);
                                w.Write((ushort)celda);
                                w.Write((byte)de);
                                w.Write(s > 0);
                                w.Write((byte)Mathf.Clamp(M.QuedanA(q, celda), 0, 255));
                                w.Write(q);
                            });
                        return new[] { (byte)(sbyte)s, (byte)de };
                    }
                case Pide.Meter:
                    {
                        var h = M.HornoDe(r.ReadUInt16());
                        int id = r.ReadUInt16(), n = r.ReadUInt16();
                        return h == null ? null : BitConverter.GetBytes(M.Meter(h, id, n));
                    }
                case Pide.Sacar:
                    {
                        var h = M.HornoDe(r.ReadUInt16());
                        int id = r.ReadUInt16(), n = r.ReadUInt16();
                        return h == null ? null : BitConverter.GetBytes(M.Sacar(h, id, n));
                    }
                case Pide.Armas:
                    {
                        ulong q = r.ReadUInt64();
                        if (q == 0)
                            return null;
                        M.Armas[q] = Motor.LeerArmas(r);
                        _sucio = true;
                        Forja.Repintar(q);
                        return new byte[] { 1 };
                    }
            }
        }
        catch (Exception ex) { RLog.Warning("[Minas] pedido: " + ex.Message); }
        return null;
    }

    internal static int Numero(byte[] b) => b == null || b.Length < 4 ? 0 : BitConverter.ToInt32(b, 0);

    internal static void Meter(Horno h, int id, int n, Action<int> fin) =>
        Pedir(Pide.Meter, w =>
        {
            w.Write(h.Num);
            w.Write((ushort)id);
            w.Write((ushort)n);
        }, r => fin(r == null ? -1 : Numero(r)));

    internal static void Sacar(Horno h, int id, int n, Action<int> fin) =>
    Pedir(Pide.Sacar, w =>
    {
        w.Write(h.Num);
        w.Write((ushort)id);
        w.Write((ushort)n);
    }, r => fin(Numero(r)));

    /// <summary>El brazo ya llegó a la veta.</summary>
    internal static void Golpear(Vetas.Vista v, int item, Vector3 p)
    {
        var g = Forja.Lleva(item);
        var de = v.V.De;
        if (Motor.Pica(item, g).Nivel < Motor.Dureza(de))
        {
            Sonar("event:/player/actions/impacts/metal_impact_rock", p, .5f);
            v.Tiembla = .08f;
            Ventana.Dice(T($"Muy duro: necesitas {Ventana.Pide_(de)}.", $"Too hard: you need {Ventana.Pide_(de)}.", $"太硬了：你需要{Ventana.Pide_(de)}。"));
            return;
        }
        int celda = v.V.Celda;
        Pedir(Pide.Golpe, w =>
        {
            w.Write((ushort)celda);
            w.Write((ushort)item);
            w.Write((byte)g);
            w.Write(M.Yo);
        }, r =>
        {
            if (r == null || r.Length < 2)
                return;
            int s = (sbyte)r[0];
            if (s > 0)
                Cosas.Dar(Motor.Item((Mineral)r[1]), s);
        });
    }

    /// <summary>A los demás jugadores se les cuenta qué armas llevo recubiertas, para que las vean.</summary>
    internal static void Contar_()
    {
        if (Mando)
        {
            ulong yo = Jugadores.MiId();
            if (yo != 0)
            {
                M.Armas[yo] = new Dictionary<int, byte>(Forja.Mias);
                _sucio = true;
            }
            _avisadas = true;
            return;
        }
        ulong q = Jugadores.MiId();
        if (q == 0)
            return;
        Pedir(Pide.Armas, w =>
        {
            w.Write(q);
            Motor.Escribir(w, Forja.Mias);
        }, r => _avisadas = r != null);
    }

    private static bool _avisadas;

    // ---------- lo que les pasa a todos ----------
    private static void Contar(Action<BinaryWriter> f)
    {
        var m = new MemoryStream();
        f(new BinaryWriter(m));
        var b = m.ToArray();
        Canal.Mando?.Contar(b);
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
                        int c = r.ReadUInt16();
                        var de = (Mineral)r.ReadByte();
                        bool sale = r.ReadBoolean();
                        int q = r.ReadByte();
                        bool yo = r.ReadUInt64() == M.Yo;
                        if (!Vetas.Hay.TryGetValue(c, out var v))
                            break;
                        if (yo && v.V.Quedan > q)
                            v.V.Quedan = q;
                        v.Tiembla = sale ? .22f : .12f;
                        var p = v.Centro + (LocalPlayer.MainCamTr.position - v.Centro).normalized * v.Radio * .7f;
                        Vetas.Saltar(p, de, sale);
                        Sonar(sale
                        ? "event:/SotF Events/player sounds/Solafite/pickaxe_Solafite"
                        : "event:/player/actions/impacts/axe_rock", p, sale ? 1f : .8f);
                        if (q == 0)
                        {
                            Vetas.Saltar(v.Centro, de, true);
                            Sonar("event:/combat/weapons/rock/rock_smash", v.Centro, 1f);
                        }
                        break;
                    }
                case 3:
                    {
                        ulong quien = r.ReadUInt64();
                        int id = r.ReadUInt16(), n = r.ReadUInt16();
                        if (quien == Jugadores.MiId())
                            Cosas.Dar(id, n);
                        break;
                    }
            }
        }
        catch (Exception ex) { RLog.Warning("[Minas] suceso: " + ex.Message); }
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

    internal static void Sonar(string ev, Vector3 p, float v)
    {
        try
        {
            var s = FMOD_StudioSystem._instance;
            if (s == null || (p - LocalPlayer.Transform.position).sqrMagnitude > 2500)
                return;
            var i = s.PlayOneShot(ev, p, v, null);
            if (i.isValid())
                i.setVolume(v);
        }
        catch { }
    }

    // ---------- fundidoras construidas ----------
    private static readonly Mudanza<Horno> _van = new();

    private static void Mirar(float t)
    {
        foreach (var p in Puesta.Todas)
        {
            if (p == null || !p.Funde || p.H != null && M.Hornos.Contains(p.H))
                continue;
            var q = p.transform.position;
            p.H = M.HornoEn(q.x, q.y, q.z);
        }
        if (!Mando) return;
        for (int i = M.Hornos.Count - 1; i >= 0; i--)
        {
            var h = M.Hornos[i];
            var q = new Vector3(h.X, h.Y, h.Z);
            bool hay = false;
            foreach (var p in Puesta.Todas)
                if (p != null && p.H == h)
                    hay = true;
            if (hay)
            {
                _van.Olvidar(h);
                continue;
            }
            int cerca = -1;
            for (int k = 0; k < Gente.Count; k++)
                if ((Gente[k] - q).sqrMagnitude < 400f)
                    cerca = k;
            if (_van.Vence(h, Obra.Fundidora, t, cerca >= 0, cerca == 0 ? 3f : 20f))
                Repartir(M.QuitarHorno(h), q);
        }
        if (t - _entro > 1f)
            foreach (var p in Puesta.Todas)
            {
                if (p == null || !p.Funde || p.H != null)
                    continue;
                var q = p.transform.position;
                p.H = _van.Llega(_ => true);
                if (p.H != null)
                    M.MudarHorno(p.H, q.x, q.y, q.z);
                else
                    p.H = M.PonerHorno(q.x, q.y, q.z);
            }
    }

    /// <summary>Lo que tenía la fundidora que se desarmó le queda a quien esté más cerca.</summary>
    private static void Repartir(List<(int Id, int N)> l, Vector3 p)
    {
        ulong quien = Jugadores.MiId();
        float d = (LocalPlayer.Transform.position - p).sqrMagnitude;
        try
        {
            var t = BoltNetwork.isRunning ? PlayerTracker.Instance?.AllPlayerEntities : null;
            if (t != null)
                for (int i = 0; i < t.Count; i++)
                {
                    var e = t[i];
                    if (e == null || !e.isAttached || e.isOwner)
                        continue;
                    float x = (e.transform.position - p).sqrMagnitude;
                    if (x < d)
                    {
                        d = x;
                        quien = e.networkId.Packed;
                    }
                }
        }
        catch { }
        foreach (var (id, n) in l) Contar(w =>
        {
            w.Write((byte)3);
            w.Write(quien);
            w.Write((ushort)id);
            w.Write((ushort)n);
        });
    }

    // ---------- el pulso ----------
    private static float _prox, _proxPublica, _proxFunde, _proxLento, _entro;
    private static bool _dicho;
    private static string _roto;

    internal static void Paso()
    {
        if (!Activo || LocalPlayer.Transform == null) return;
        float t = Time.unscaledTime;
        try
        {
            Canal.Paso();
            Ventana.Paso(t);
            Ventana.Oir(t);
            Vetas.Paso(M, t);
            Forja.Paso(t);
            foreach (var p in Puesta.Todas)
                if (p != null && p.Funde && (p.transform.position - LocalPlayer.Transform.position).sqrMagnitude < 1600f)
                    p.Pintar();
            if (Time.time - _proxFunde > .5f)
            {
                float dt = Mathf.Min(Time.time - _proxFunde, 2f);
                _proxFunde = Time.time;
                if (M.Hornos.Count > 0)
                {
                    if (Mando)
                        M.Fundir(dt);
                    else
                        foreach (var h in M.Hornos)
                            if (h.Arde && h.Toca >= 0)
                            {
                                h.Fuego = Mathf.Max(0, h.Fuego - dt);
                                h.Avance = Mathf.Min(.99f, h.Avance + dt / Motor.Dura(h.Toca));
                            }
                }
            }
            if (t < _prox)
                return;
            _prox = t + .5f;
            RedMod.Jugadores(Gente);
            Mirar(t);
            if (!_avisadas && t > _proxLento)
            {
                _proxLento = t + 4f;
                if (BoltNetwork.isRunning && Forja.Mias.Count > 0)
                    Contar_();
            }
            if (Mando)
            {
                M.Amanece(Dia());
                if (_sucio && t > _proxPublica)
                {
                    _sucio = false;
                    _proxPublica = t + .4f;
                    Canal.Mando.Publicar(M.Bytes(false));
                }
            }
            else
                Vigilar(t);
        }
        catch (Exception ex)
        {
            var s = ex.ToString();
            if (s != _roto)
            {
                _roto = s;
                RLog.Error("[Minas] " + s);
            }
        }
    }

    private static int Dia()
    {
        try
        {
            return Sons.Environment.TimeOfDayHolder.GetTimeOfDay().Days;
        }
        catch
        {
            return M.Dia;
        }
    }

    private static void Vigilar(float t)
    {
        var e = Canal.Eco;
        if (_dicho || e == null || e.Conectado || !e.OtraVersion && t - _entro < 45f)
            return;
        _dicho = true;
        Avisar(e.OtraVersion
        ? T("Quien aloja tiene otra versión de Ingeniería. Pónganse la misma.", "The host has a different version of Engineering. Use the same one.")
        : T("Quien aloja no tiene los minerales de Ingeniería.", "The host does not have the ores from Engineering."), 8f);
    }
}
