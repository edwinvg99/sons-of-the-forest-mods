// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// Une las reglas con la partida: el terreno, quién manda, guardar, compartir y lo que pasa en cada momento.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Comun;
using HarmonyLib;
using RedLoader;
using Sons.Atmosphere;
using Sons.Environment;
using Sons.Items.Core;
using SonsSdk;
using TheForest.Utils;
using UnityEngine;
using static Comun.Idioma;
namespace NocheRoja;

public class DatosNoche { public string Estado, Vivos; }
public class GuardadoNoche : ICustomSaveable<DatosNoche>
{
    public string Name =>
    "NocheRoja";
    public bool IncludeInPlayerSave =>
    false;
    public DatosNoche Save() =>
    Juego.ParaGuardar();
    public void Load(DatosNoche d) =>
    Juego.Recibir(d);
}
internal sealed class MundoJuego : IMundo
{
    private readonly List<(float, float)> _l = new();
    public double Hora() =>
    Juego.Hora();
    public int Cuantos() =>
    Math.Max(1, Juego.Gente.Count);

    /// <summary>Los que están al aire libre: a una cueva o un búnker no llega la luna.</summary>
    public IReadOnlyList<(float X, float Z)> Jugadores()
    {
        _l.Clear();
        foreach (var p in Juego.Gente)
            if (Juego.AlAire(p))
                _l.Add((p.x, p.z));
        return _l;
    }

    public (float X, float Z)? Altar(float x, float z, float r)
    {
        (float, float)? m = null;
        double d = r;
        foreach (var a in Juego.Altares.L)
        {
            double q = Motor.Lejos(a.x, a.z, x, z);
            if (q < d)
            {
                d = q;
                m = (a.x, a.z);
            }
        }
        return m;
    }

    public bool Sirve(float x, float z, float libre) =>
        Juego.Firme(x, z, libre) && !Juego.Construido(new Vector3(x, Juego.Alto(x, z), z), libre);
    public bool Item(int id) =>
    Juego.Existe(id);
    public (float X, float Y, float Z)? Junto(float x, float z) =>
    Juego.Junto(x, z);
}
internal static class Juego
{
    internal const byte Protocolo = 1;
    internal static Motor M;
    internal static bool Activo;
    internal static readonly List<Vector3> Gente = new();
    internal static readonly Puestos Altares = new();
    private static readonly GuardadoNoche _g = new();
    private static bool _registrado, _sucio, _parche;
    private static DatosNoche _porCargar;
    internal static readonly System.Random Az = new();
    internal static readonly RedMod Red = new("NocheRoja_Red");
    internal static bool Mando =>
    Red.Mando != null;
    internal static Batalla Noche =>
    Activo ? M.Noche : null;

    internal static double Hora()
    {
        var t = TimeOfDayHolder.GetTimeOfDay();
        return t.Days * 24.0 + t.Hours + t.Minutes / 60.0 + t.Seconds / 3600.0;
    }

    private static readonly Dictionary<int, bool> _hay = new();

    internal static bool Existe(int id)
    {
        if (_hay.TryGetValue(id, out bool b))
            return b;
        try
        {
            b = ItemDatabaseManager.ItemById(id) != null;
        }
        catch
        {
            b = false;
        }
        return _hay[id] = b;
    }

    // ---------- el terreno ----------
    private static int _agua;
    private static float _mar = float.NaN;

    internal static float Alto(float x, float z)
    {
        var t = Terrain.activeTerrain;
        return t == null ? 0 : t.SampleHeight(new Vector3(x, 0, z)) + t.transform.position.y;
    }

    internal static bool AlAire(Vector3 p) =>
    p.y > Alto(p.x, p.z) - 3f;

    /// <summary>Suelo casi plano, sobre el mar y sin agua encima. Cuanto más espacio haga falta, más plano.</summary>
    internal static bool Firme(float x, float z, float libre = 0)
    {
        var t = Terrain.activeTerrain;
        if (t == null)
            return false;
        var o = t.transform.position;
        var s = t.terrainData.size;
        float u = (x - o.x) / s.x, v = (z - o.z) / s.z;
        if (u < .02f || u > .98f || v < .02f || v > .98f)
            return false;
        if (float.IsNaN(_mar))
            try
            {
                _mar = Sons.Physics.WaterLevelSensor.GetOceanSeaLevel();
            }
            catch
            {
                _mar = 0;
            }
        float y = Alto(x, z);
        if (y < _mar + 2.5f || t.terrainData.GetSteepness(u, v) > (libre > 5 ? 13f : 26f))
            return false;
        if (libre > 5)
            for (int i = 0; i < 6; i++)
                if (Mathf.Abs(Alto(x + Mathf.Cos(i) * 4f, z + Mathf.Sin(i) * 4f) - y) > 1.2f)
                    return false;
        try
        {
            if (_agua == 0)
                _agua = LocalPlayer.WaterLevelSensor._waterLayerMask.value;
            if (Physics.Raycast(new Vector3(x, y + 40f, z), Vector3.down, 40.5f, _agua, QueryTriggerInteraction.Collide))
                return false;
        }
        catch { }
        return true;
    }

    internal static bool Construido(Vector3 p, float r)
    {
        var y = LocalPlayer.Transform;
        if (y == null || (y.position - p).sqrMagnitude > 200f * 200f)
            return false;
        foreach (var c in Physics.OverlapSphere(p, r, ~LayerMask.GetMask("Terrain"), QueryTriggerInteraction.Ignore))
            if (EsObra(c))
                return true;
        return false;
    }

    private static bool EsObra(Collider c) =>
        c.GetComponentInParent<Construction.Structure>() != null
        || c.GetComponentInParent<Sons.Crafting.Structures.ScrewStructure>() != null
        || c.GetComponentInParent<Construction.StructureElement>() != null;

    /// <summary>¿Hay un piso o un techo construido encima?</summary>
    internal static bool Techado(Vector3 p)
    {
        foreach (var h in Physics.RaycastAll(p + Vector3.up * 40f, Vector3.down, 39.8f, ~LayerMask.GetMask("Terrain"), QueryTriggerInteraction.Ignore))
            if (EsObra(h.collider))
                return true;
        return false;
    }

    private static readonly Dictionary<(float, float, float, bool), Vector3> _donde = new();

    /// <summary>El sitio exacto: cuando ya se está cerca, el hueco más próximo sin piedras ni árboles. Todos llegan al mismo.</summary>
    internal static Vector3 Donde(float x, float z, float ancho, bool cielo = false)
    {
        if (_donde.TryGetValue((x, z, ancho, cielo), out var q))
            return q;
        var y = LocalPlayer.Transform;
        q = new Vector3(x, Alto(x, z), z);
        if (y == null || (y.position - q).sqrMagnitude > 110f * 110f)
            return q;
        int k = ~(LayerMask.GetMask("Terrain", "Player", "LocalPlayer", "Ignore Raycast", "Water", "Character", "Pusher", "PickUp") | _agua);
        bool hay = false;
        for (int i = 0; i < (cielo ? 420 : 70); i++)
        {
            float a = i * 2.4f, r = .8f * Mathf.Sqrt(i) * (cielo ? 1.6f : 1);
            var c = new Vector3(x + Mathf.Cos(a) * r, 0, z + Mathf.Sin(a) * r);
            c.y = Alto(c.x, c.z);
            if (Physics.CheckSphere(c + Vector3.up * (ancho + .35f), ancho, k, QueryTriggerInteraction.Ignore))
                continue;
            if (!hay)
            {
                hay = true;
                q = c;
            }
            if (cielo && (Techado(c) || !Firme(c.x, c.z)))
                continue;
            q = c;
            break;
        }
        return _donde[(x, z, ancho, cielo)] = q;
    }

    /// <summary>Un hueco a un par de pasos de quien esté parado en ese punto y en su mismo piso: sirve igual en el suelo que sobre una plataforma en el agua.</summary>
    internal static (float X, float Y, float Z)? Junto(float x, float z)
    {
        Vector3? de = null;
        foreach (var p in Gente)
            if ((p.x - x) * (p.x - x) + (p.z - z) * (p.z - z) < 1f)
                de = p;
        if (de == null)
            return null;
        var yo = de.Value;
        try
        {
            if (_agua == 0)
                _agua = LocalPlayer.WaterLevelSensor._waterLayerMask.value;
        }
        catch { }
        int k = ~(LayerMask.GetMask("Player", "LocalPlayer", "Ignore Raycast", "Water", "Character", "Pusher", "PickUp") | _agua);
        bool Moja(Vector3 q) => Physics.Raycast(new Vector3(q.x, q.y + 12f, q.z), Vector3.down, 11.95f, _agua, QueryTriggerInteraction.Collide);
        float nivel = yo.y;
        if (Physics.Raycast(yo + Vector3.up, Vector3.down, out var h0, 3.5f, k, QueryTriggerInteraction.Ignore)
        && !Moja(h0.point))
            nivel = h0.point.y;
        bool Piso(float a, float b, out Vector3 q)
        {
            q = default;
            if (!Physics.Raycast(new Vector3(a, nivel + 1.7f, b), Vector3.down, out var h, 3f, k, QueryTriggerInteraction.Ignore)
            || h.normal.y < .92f
            || Mathf.Abs(h.point.y - nivel) > 1.2f)
                return false;
            q = h.point;
            return true;
        }
        for (int i = 14; i < 150; i++)
        {
            float a = i * 2.4f, r = .55f * Mathf.Sqrt(i);
            if (!Piso(x + Mathf.Cos(a) * r, z + Mathf.Sin(a) * r, out var c) || Moja(c))
                continue;
            bool bien = true;
            for (int e = 0; e < 4 && bien; e++)
                bien = Piso(c.x + (e < 2 ? .6f : -.6f), c.z + (e % 2 == 0 ? .6f : -.6f), out var q)
                && Mathf.Abs(q.y - c.y) < .22f;
            if (!bien)
                continue;
            if (Physics.CheckSphere(c + Vector3.up * .95f, .65f, k, QueryTriggerInteraction.Ignore)
                || Physics.Linecast(new Vector3(yo.x, nivel + 1.1f, yo.z), c + Vector3.up * .8f, k, QueryTriggerInteraction.Ignore))
                continue;
            foreach (var p in Gente)
                if ((p - c).sqrMagnitude < 1.5f)
                    bien = false;
            if (bien)
                return (c.x, c.y, c.z);
        }
        return null;
    }

    // ---------- entrar, salir, guardar ----------
    internal static void Entrar()
    {
        Olvidar();
        if (_registrado)
            return;
        SonsSaveTools.Register(_g);
        SonsSaveTools.Register(Encantos.Guardado);
        _registrado = true;
    }

    internal static void Olvidar()
    {
        Activo = false;
        Ventana.Cerrar();
        Vista.Olvidar();
        Tropas.Olvidar();
        Zonas.Olvidar();
        Cielo.Olvidar();
        Encantos.Olvidar();
        Terror.Olvidar();
        Red.Cerrar();
        Altares.Vaciar();
        _donde.Clear();
        _porCargar = null;
        _sucio = false;
        _almas = 0;
        _mar = float.NaN;
        M?.Vaciar();
        if (_registrado)
        {
            SonsSaveTools.Unregister(_g);
            SonsSaveTools.Unregister(Encantos.Guardado);
            _registrado = false;
        }
    }

    internal static void Recibir(DatosNoche d) => _porCargar = d;

    internal static DatosNoche ParaGuardar() =>
        Activo && Mando
        ? new DatosNoche { Estado = Convert.ToBase64String(Todo()), Vivos = Tropas.Lista() }
        : _porCargar ?? new DatosNoche { Estado = "", Vivos = "" };

    internal static void Empezar()
    {
        if (!_registrado || Activo)
            return;
        Parches();
        M ??= new Motor(new MundoJuego(), Az);
        M.Vaciar();
        M.Avisa = Avisa_;
        M.Termina = Tropas.Termina;
        M.Cambio = () => _sucio = true;
        string como = "nueva";
        RedMod.Jugadores(Gente);
        if (RedMod.Invitado)
        {
            Red.Eco = new Eco(Protocolo, Red.AlAnfitrion)
            {
                AlCambiar = b =>
                {
                    if (!Leer(b))
                        RLog.Warning("[Noche] no entendí el estado");
                },
                AlSuceder = Llego,
                AlRapido = Vista.JefeRapido
            };
            como = "invitado";
        }
        else
        {
            Red.Mando = new Mando(Protocolo, Red.A) { AlPedir = Atender };
            _sucio = true;
            var d = _porCargar;
            if (d != null && !string.IsNullOrEmpty(d.Estado))
                try
                {
                    como = Leer(Convert.FromBase64String(d.Estado)) ? "cargada" : "no entendida";
                    M.Retomar();
                    Tropas.Limpiar(d.Vivos);
                }
                catch (Exception ex)
                {
                    RLog.Warning("[Noche] cargar: " + ex.Message);
                }
        }
        _porCargar = null;
        Activo = true;
        Cielo.Buscar();
        _entro = Time.unscaledTime;
        _dicho = false;
        RLog.Msg($"[Noche] partida {como}: nivel {M.Nivel}, próxima el día {M.Proxima}, {M.Tumbas.Count} tumbas, {M.Batallas.Count} peleas, {Altares.L.Count} altares, {Encantos.Mias.Count} armas encantadas");
    }

    private static void Parches()
    {
        if (_parche)
            return;
        _parche = true;
        var h = new HarmonyLib.Harmony("nocheroja");
        void P(Type t, string m, Type de, string mio, bool antes)
        {
            try
            {
                var x = new HarmonyMethod(de, mio);
                h.Patch(AccessTools.Method(t, m), antes ? x : null, antes ? null : x);
            }
            catch (Exception ex)
            {
                RLog.Error($"[Noche] {t.Name}.{m}: {ex.Message}");
            }
        }
        P(typeof(HudGui), "ShowInventoryItemInfo", typeof(Mochila), nameof(Mochila.AlSenalar), false);
        P(typeof(Sons.Weapon.MeleeWeaponController), "OnSwingWeapon", typeof(Encantos), nameof(Encantos.AlAtacar), false);
        P(typeof(Sons.Weapon.DamageNode), "OnImpact", typeof(Encantos), nameof(Encantos.AlHerir), true);
        P(typeof(Construction.AllowStructureDamageValidator), "Validate", typeof(Tropas), nameof(Tropas.PuedeRomper), false);
        P(typeof(Sons.Crafting.Structures.ScrewStructureDestruction), "IImpactReceiver_OnImpact", typeof(Tropas), nameof(Tropas.AntesDeRomper), true);
        P(typeof(Sons.Ai.Vail.VailActor), "OnAttackDamageSuccess", typeof(Tropas), nameof(Tropas.AlMorder), false);
        if (!Enganche.Poner())
            P(typeof(Sons.Ai.Vail.Group), "Run", typeof(Tropas), nameof(Tropas.AntesDeElegir), true);
        P(typeof(Sons.Player.InventoryProps), "InitializeCallback", typeof(Encantos), nameof(Encantos.AlEmpunar), false);
        try
        {
            h.Patch(AccessTools.Method(typeof(Sons.Weapon.RangedWeapon), "Shoot", new Type[0]), postfix: new HarmonyMethod(typeof(Encantos), nameof(Encantos.AlDisparar)));
        }
        catch (Exception ex)
        {
            RLog.Error("[Noche] Shoot: " + ex.Message);
        }
    }

    // ---------- lo que se comparte ----------
    private static byte[] Todo()
    {
        var m = new MemoryStream();
        var w = new BinaryWriter(m);
        Altares.Escribir(w);
        w.Write(M.Bytes());
        return m.ToArray();
    }

    private static bool Leer(byte[] b)
    {
        var r = new BinaryReader(new MemoryStream(b));
        Altares.Leer(r);
        return M.Leer(r.ReadBytes(b.Length));
    }

    internal static void Contar(Action<BinaryWriter> f)
    {
        var m = new MemoryStream();
        f(new BinaryWriter(m));
        var b = m.ToArray();
        Red.Mando?.Contar(b);
#if PRUEBA
        Simula.Conto(b);
#endif
        Llego(b);
    }

    private static void Avisa_(Suceso s, Batalla b, int d)
    {
        if (s == Suceso.Empieza || s == Suceso.TumbaAbre)
            Tropas.Abre(b);
        Contar(w =>
        {
            w.Write((byte)1);
            w.Write((byte)s);
            w.Write((byte)(b?.Jefe ?? 0));
            w.Write((byte)(b?.Oleadas ?? 0));
            w.Write(b?.X ?? 0f);
            w.Write(b?.Z ?? 0f);
            w.Write((ushort)(b?.Tumba ?? 0));
            w.Write(d);
        });
    }

    /// <summary>Las almas se juntan un momento para no mandar un aviso por cada enemigo.</summary>
    private static int _almas;
    private static float _proxAlmas;
    internal static void DaAlmas(int n) =>
    _almas += n;

    internal static void Almas(float t)
    {
        if (_almas == 0 || t < _proxAlmas)
            return;
        _proxAlmas = t + 1.5f;
        int n = _almas;
        _almas = 0;
        Contar(w =>
        {
            w.Write((byte)2);
            w.Write((ushort)n);
        });
    }

    private static void Llego(byte[] b)
    {
        try
        {
            var r = new BinaryReader(new MemoryStream(b));
            switch (r.ReadByte())
            {
                case 1:
                    Vista.Suceso_((Suceso)r.ReadByte(), (Jefe)r.ReadByte(), r.ReadByte(), new Vector3(r.ReadSingle(), 0, r.ReadSingle()), r.ReadUInt16(), r.ReadInt32());
                    break;
                case 2:
                    Encantos.Gana(r.ReadUInt16());
                    break;
                case 3:
                    Zonas.Nueva((Clase)r.ReadByte(), new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle()), r.ReadSingle(), r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                    break;
                case 4:
                    {
                        var l = new List<Vector3>();
                        for (int n = r.ReadByte(); n > 0; n--)
                            l.Add(new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle()));
                        Zonas.Cadena(l);
                        break;
                    }
                case 5:
                    Zonas.Siega(new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle()));
                    break;
                case 6:
                    Encantos.Ajena(r.ReadUInt64(), r.ReadInt32(), r.ReadByte(), r.ReadByte(), r.ReadByte());
                    break;
                case 7:
                    {
                        ulong de = r.ReadUInt64();
                        var p = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                        byte e = r.ReadByte();
                        if (de != Jugadores.MiId())
                            Fulgor.Estalla(p, e, 2, 1f);
                        break;
                    }
            }
        }
        catch (Exception ex) { RLog.Warning("[Noche] suceso: " + ex.Message); }
    }

    private static byte[] Atender(uint con, byte[] b)
    {
        var r = new BinaryReader(new MemoryStream(b));
        var q = (Pide)r.ReadByte();
        if (q == Pide.Golpe)
        {
            ulong id = r.ReadUInt64();
            var e = (Encanto)r.ReadByte();
            int n = Math.Clamp((int)r.ReadByte(), 1, 3);
            Encantos.Aplica(Tropas.PorRed(id), e, n);
            return null;
        }
        if (q == Pide.Viste)
        {
            Contar(w =>
            {
                w.Write((byte)6);
                w.Write(r.ReadUInt64());
                w.Write(r.ReadInt32());
                w.Write(r.ReadByte());
                w.Write(r.ReadByte());
                w.Write(r.ReadByte());
            });
            return null;
        }
        if (q == Pide.Explota)
        {
            ulong de = r.ReadUInt64();
            Encantos.Explota(new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle()), de);
            return null;
        }
        int a = r.ReadInt32();
        if (q == Pide.Profanar)
            RedMod.Jugadores(Gente);
        var s = M.Hacer(q, a);
        return s == null ? null : BitConverter.GetBytes(s.Value);
    }

    /// <summary>Pide algo a quien aloja, o lo hace si soy yo. Null es que no se pudo.</summary>
    /// <summary>Las noches que faltan; 0 es la de hoy.</summary>
    internal static int Faltan
    {
        get
        {
            double h = Hora();
            int d = (int)(h / 24);
            return M.Proxima - (h - d * 24 < Motor.Acaba ? d - 1 : d);
        }
    }

    internal static bool EsEstaNoche =>
    M.Proxima >= 0 && Faltan <= 0;

    /// <summary>Desde el panel, solo quien aloja: la llama para hoy y, si todavía es de día, pone el reloj donde empieza.</summary>
    internal static void EmpezarYa()
    {
        if (!Activo || !Mando || M.Noche != null)
            return;
        M.Hacer(Pide.Llamar, 0);
        double hoy = Hora() % 24;
        if (hoy >= Motor.Acaba - 1.5 && hoy < Motor.Empieza)
            TimeOfDayHolder.SetDirect(-1, 20, 32, 0, 0, true);
    }

    internal static void Amanecer()
    {
        if (!Activo || !Mando || M.Noche == null)
            return;
        double a = Motor.Acaba + .1;
        TimeOfDayHolder.SetDirect(Hora() % 24 > 12 ? TimeOfDayHolder.GetTimeOfDay().Days + 1 : -1, (int)a, (int)(a % 1 * 60), 0, 0, true);
    }

    internal static void Pedir(Pide q, int a, Action<int?> fin)
    {
        if (Mando)
        {
            fin?.Invoke(M.Hacer(q, a));
            return;
        }
        if (Red.Eco == null || !Red.Eco.Conectado)
        {
            fin?.Invoke(null);
            return;
        }
        var m = new MemoryStream();
        var w = new BinaryWriter(m);
        w.Write((byte)q);
        w.Write(a);
        Red.Eco.Pedir(m.ToArray(), Time.unscaledTimeAsDouble, r => fin?.Invoke(r == null || r.Length < 4 ? null : BitConverter.ToInt32(r, 0)));
    }

    /// <summary>Un aviso corto a quien aloja, sin esperar respuesta.</summary>
    internal static void Manda_(Pide q, Action<BinaryWriter> f)
    {
        var m = new MemoryStream();
        var w = new BinaryWriter(m);
        w.Write((byte)q);
        f(w);
        if (Mando)
            Atender(0, m.ToArray());
        else if (Red.Eco != null && Red.Eco.Conectado)
            Red.Eco.Pedir(m.ToArray(), Time.unscaledTimeAsDouble, null);
    }

    internal static void PedirGolpe(ulong id, Encanto e, int n)
    {
        if (id == 0 || Red.Eco == null || !Red.Eco.Conectado)
            return;
        var m = new MemoryStream();
        var w = new BinaryWriter(m);
        w.Write((byte)Pide.Golpe);
        w.Write(id);
        w.Write((byte)e);
        w.Write((byte)n);
        Red.Eco.Pedir(m.ToArray(), Time.unscaledTimeAsDouble, null);
    }

    internal static void Dar(int id, int n)
    {
        try
        {
            var inv = LocalPlayer.Inventory;
            int van = 0;
            while (van < n && inv.AddItem(id, 1, true, false, null))
                van++;
            if (van >= n)
                return;
            var pf = ItemTools.GetPickupPrefab(id);
            if (pf == null)
                return;
            var y = LocalPlayer.Transform;
            for (int i = van; i < n && i < van + 6; i++)
            {
                var p = y.position + y.forward * (.8f + .1f * i) + Vector3.up;
                if (BoltNetwork.isRunning && pf.GetComponent<BoltEntity>() != null)
                    BoltNetwork.Instantiate(pf.gameObject, p, Quaternion.identity);
                else
                    UnityEngine.Object.Instantiate(pf.gameObject, p, Quaternion.identity);
            }
        }
        catch (Exception ex) { RLog.Warning($"[Noche] dar {id}: {ex.Message}"); }
    }

    internal static void Avisar(string s, float d = 4f)
    {
        try
        {
            if (Comun.EnPantalla.Si)
                SonsTools.ShowMessage(s, d);
        }
        catch { }
    }

    internal static void Sonar(string ev, Vector3 p, float v = 1f)
    {
        if (Config.Volumen.Value <= 0)
            return;
        try
        {
            var s = FMOD_StudioSystem._instance;
            if (s == null)
                return;
            var i = s.PlayOneShot(ev, p, v * Config.Volumen.Value, null);
            if (i.isValid())
                i.setVolume(v * Config.Volumen.Value);
        }
        catch { }
    }

    /// <summary>Un sonido lejano se acerca a la cabeza en su misma dirección: así se oye aunque el del juego no llegue tan lejos.</summary>
    internal static void SonarLejos(string ev, Vector3 p, float v)
    {
        var y = LocalPlayer.Transform.position;
        var d = p - y;
        Sonar(ev, d.magnitude > 14f ? y + d.normalized * 14f : p, v);
    }

    // ---------- el pulso ----------
#if PRUEBA
    private static void Mide(string n, Action f) => Comun.Reloj.Mide(n, f);
#else
    private static void Mide(string _, Action f) => f();
#endif
    private static float _proxTurno, _proxSegundo, _proxPublica, _antes, _entro;
    private static bool _dicho;
    private static string _roto;

    internal static void Paso()
    {
        if (!Activo || LocalPlayer.Transform == null) return;
        float t = Time.unscaledTime;
        try
        {
            Rotulo.Paso();
            Mide("mochila", () => Mochila.Paso(t));
            Mide("red", Red.Paso);
            Mide("ventana", () => Ventana.Paso(t));
            Mide("vista", () => Vista.Paso(t));
            Mide("zonas", () => Zonas.Paso(t));
            Mide("cielo", Cielo.Paso);
            Mide("terror", () => Terror.Paso(t));
            Encantos.Tecla();
            Mide("arma", Fulgor.Paso);
            if (t < _proxTurno)
                return;
            _proxTurno = t + .2f;
            Mide("cosas", () => Vista.Turno(t));
            Mide("mano", () => Encantos.Turno(t));
            if (Mando)
            {
                Mide("tropas", () => Tropas.Paso(t));
                Almas(t);
            }
            if (t >= _proxSegundo)
            {
                float dt = Mathf.Min(3f, t - _antes);
                _antes = t;
                _proxSegundo = t + 1f;
                RedMod.Jugadores(Gente);
                if (Mando)
                {
                    M.ConNoches = Config.Noches.Value && Tropas.SeSuelen();
                    M.ConTumbas = Config.Tumbas.Value && Tropas.SeSuelen();
                    M.Cada = Config.Cada.Value;
                    M.CuantasTumbas = Config.CuantasTumbas.Value;
                    M.DiasTumba = Config.DiasTumba.Value;
                    M.Dificultad = Config.Dificultad.Value;
                    if (Altares.Paso(Altar.Todos.Where(a => a != null).Select(a => a.transform.position), t))
                        _sucio = true;
                    if (Gente.Count > 0 && Time.timeScale > 0)
                        Mide("reglas", () => M.Turno(dt, Tropas.Vivos));
                }
                else
                {
                    foreach (var b in M.Batallas)
                        if (b.Paso == global::NocheRoja.Paso.Espera)
                            b.Reloj = Mathf.Max(0, b.Reloj - dt);
                    Vigilar(t);
                }
            }
            if (Mando && _sucio && t > _proxPublica)
            {
                _sucio = false;
                _proxPublica = t + .4f;
                var todo = Todo();
                Red.Mando.Publicar(todo);
#if PRUEBA
                Simula.Publicado = todo;
#endif
            }
        }
        catch (Exception ex)
        {
            var s = ex.ToString();
            if (s != _roto)
            {
                _roto = s;
                RLog.Error("[Noche] " + s);
            }
        }
    }

    private static void Vigilar(float t)
    {
        var e = Red.Eco;
        if (_dicho || e == null || e.Conectado || !e.OtraVersion && t - _entro < 45f)
            return;
        _dicho = true;
        Avisar(e.OtraVersion
        ? T("Quien aloja tiene otra versión de Noche Roja. Pónganse la misma.", "The host has a different version of Blood Moon. Use the same one.")
        : T("Quien aloja no tiene Noche Roja: aquí no habrá.", "The host does not have Blood Moon: there will not be any here."), 8f);
    }
}
