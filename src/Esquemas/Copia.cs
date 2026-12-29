// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// Copiar una construcción ya hecha y volverla un plano. Se guarda en un archivo y se le reparte a los demás jugadores cuando alguien la usa.
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Text.Json;
using Comun;
using Construction;
using RedLoader;
using Sons.Crafting.Structures;
using SonsSdk;
using TheForest.Utils;
using UnityEngine;
using static Comun.Idioma;
using Structure = Construction.Structure;
namespace Esquemas;

internal sealed class Copia
{
    internal const int Base = 2000000, Todas = 0x3FFFFF, Tope = 6000;
    internal string Nombre;
    internal int Id;
    internal byte[] Z;
    internal bool Propia;
    internal int Piezas;
    private Molde _m;
    internal static readonly Dictionary<int, Copia> Hay = new();
    internal static readonly List<int> Mias = new();
    private static bool _leidas;
    internal static bool Es(int receta) =>
        receta >= Base && receta <= Base + Todas;
    private static string Lugar(bool propia) =>
    Path.Combine(Application.dataPath, "..", "UserData", "Esquemas", propia ? "mias" : "de_otros");
    internal Molde M => _m ??= Leer(Encoding.UTF8.GetString(Abre(Z)));

    // ---------- copiar ----------
    /// <summary>Copia la construcción que se mira: todo lo que está unido a esa pieza.</summary>
    internal static Copia Mirada(out string falla)
    {
        falla = null;
        var c = Camera.main?.transform;
        if (c == null)
            return null;
        Structure uno = null;
        float d = 1e9f;
        var toca = new Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<RaycastHit>(200);
        foreach (float g in new[] { 0, 1f })
        {
            int n = g > 0
            ? Physics.SphereCastNonAlloc(c.position, g, c.forward, toca, 40f, ~0, QueryTriggerInteraction.Ignore)
            : Physics.RaycastNonAlloc(c.position + c.forward * .3f, c.forward, toca, 40f, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var h = toca[i];
                var s = h.collider?.GetComponentInParent<Structure>();
                if (s == null || h.distance >= d || s.GetComponentInParent<StructureCraftingNode>() != null)
                    continue;
                d = h.distance;
                uno = s;
            }
            if (uno != null)
                break;
        }
        if (uno == null)
        {
            falla = T("Mira una construcción antes de abrir esta ventana.", "Look at a building before opening this window.");
            return null;
        }
        var todas = new Dictionary<int, Structure>();
        var une = new Dictionary<int, List<int>>();
        foreach (var s in UnityEngine.Object.FindObjectsOfType<Structure>())
            if ((s.transform.position - uno.transform.position).sqrMagnitude < 3600
            && s.GetComponentInParent<StructureCraftingNode>() == null)
                todas[s.GetInstanceID()] = s;
        void Va(int a, int b)
        {
            if (!une.TryGetValue(a, out var l))
                une[a] = l = new();
            l.Add(b);
        }
        foreach (var (i, s) in todas) for (int k = 0; k < s.LinkedStructureCount; k++)
            if (s.TryGetStructureAtDir<Structure>((Directions)k, out var v)
            && v != null
            && todas.ContainsKey(v.GetInstanceID()))
            {
                Va(i, v.GetInstanceID());
                Va(v.GetInstanceID(), i);
            }
        var ya = new HashSet<int> { uno.GetInstanceID() };
        var cola = new Queue<int>(ya);
        while (cola.Count > 0)
            if (une.TryGetValue(cola.Dequeue(), out var l))
                foreach (int v in l)
                    if (ya.Add(v))
                        cola.Enqueue(v);
        // tablas de rampa y puertas no siempre están unidas: entra lo de troncos que quede dentro
        var b = new Bounds(uno.transform.position, Vector3.zero);
        foreach (int i in ya)
            b.Encapsulate(todas[i].transform.position);
        b.Expand(.4f);
        foreach (var (i, s) in todas) if (s.TypeID is 1 or 2 or 3 or 5 or 6 or 7 or 16 or 20 or 21 or 30 or 38 or 40
        && b.Contains(s.transform.position))
            ya.Add(i);
        if (ya.Count < 2)
        {
            falla = T("Esa pieza está sola: mira una construcción.", "That piece is on its own: look at a building.");
            return null;
        }
        if (ya.Count > Tope)
        {
            falla = T($"Es muy grande: {ya.Count} piezas y el tope es {Tope}.", $"Too big: {ya.Count} pieces and the limit is {Tope}.", $"太大了：{ya.Count} 个部件，上限为 {Tope}。");
            return null;
        }
        var lista = new Il2CppSystem.Collections.Generic.List<Structure>();
        foreach (int i in ya)
            lista.Add(todas[i]);
        var m = Leer(RuntimeStructureDatabase.ExportToSaveData(lista));
        if (m == null || m.Piezas.Count < 2)
        {
            falla = T("El juego no dejó copiarla.", "The game did not let it be copied.");
            return null;
        }
        Enderezar(m, c.forward, m.Piezas.Any(p => p.T > Molde.Puerta));
        if (Vista.Contar(m).Count == 0)
        {
            falla = T("Eso no se puede copiar.", "That cannot be copied.");
            return null;
        }
        return Nueva(Cierra(Encoding.UTF8.GetBytes(m.Json())), true);
    }

    /// <summary>Una construcción de la web. No se guarda hasta que se ponga.</summary>
    internal static Copia DeBuild(string json, Vector3 mira, out string falla)
    {
        falla = null;
        var m = Leer(json);
        for (int i = m.Piezas.Count - 1; i >= 0; i--)
            if (m.Piezas[i].E.Count == 0)
                m.Quita(i); /* una pieza vacía hace fallar al juego */ if (m.Piezas.Count < 2)
        {
            falla = T("Está vacía.", "It is empty.");
            return null;
        }
        if (m.Piezas.Count > Tope)
        {
            falla = T($"Es demasiado grande para un plano: {m.Piezas.Count} piezas y el tope es {Tope}.", $"Too big for a plan: {m.Piezas.Count} pieces and the limit is {Tope}.", $"作为图纸太大了：{m.Piezas.Count} 个部件，上限为 {Tope}。");
            return null;
        }
        Enderezar(m, mira, true);
        return Nueva(Cierra(Encoding.UTF8.GetBytes(m.Json())), false, false);
    }

    /// <summary>La misma, más arriba o más abajo respecto al suelo.</summary>
    internal Copia Alta(float h)
    {
        if (Mathf.Abs(h) < .01f)
            return this;
        var m = Leer(Encoding.UTF8.GetString(Abre(Z)));
        foreach (var p in m.Piezas)
        {
            p.P.y += h;
            for (int i = 0; i < p.E.Count; i++)
            {
                var e = p.E[i];
                e.P.y += h;
                p.E[i] = e;
            }
        }
        var c = Nueva(Cierra(Encoding.UTF8.GetBytes(m.Json())), false, false);
        c.Nombre = Nombre;
        return c;
    }

    internal void Guarda()
    {
        try
        {
            Directory.CreateDirectory(Lugar(Propia));
            var f = Path.Combine(Lugar(Propia), Id + ".plano");
            if (!File.Exists(f))
                File.WriteAllBytes(f, Z);
        }
        catch (Exception e)
        {
            RLog.Warning("[Esquemas] guardar copia: " + e.Message);
        }
    }

    private static Molde Leer(string json)
    {
        using var doc = JsonDocument.Parse(json.TrimStart('\uFEFF'));
        var m = new Molde();
        var por = new List<List<int>>();
        var pide = new List<(int T, int N)[]>();
        float F(JsonElement e, string n) => e.TryGetProperty(n, out var x) ? x.GetSingle() : 0;
        Vector3 V(JsonElement e) => new(F(e, "x"), F(e, "y"), F(e, "z"));
        Quaternion Q(JsonElement e) => new Quaternion(F(e, "x"), F(e, "y"), F(e, "z"), F(e, "w")).normalized;
        int t = -1;
        foreach (var l in doc.RootElement.GetProperty("Structures").EnumerateArray())
        {
            t++;
            por.Add(new());
            if (l.ValueKind != JsonValueKind.Array) continue;
            foreach (var s in l.EnumerateArray())
            {
                por[t].Add(m.Piezas.Count);
                var p = m.Pon(t, V(s.GetProperty("Position")), Q(s.GetProperty("Rotation")));
                foreach (var e in s.GetProperty("Elements").EnumerateArray())
                    p.E.Add((e.GetProperty("ProfileID").GetInt32() is var pe && pe == 191 ? 23 : pe, V(e.GetProperty("Position")), Q(e.GetProperty("Rotation")), e.TryGetProperty("LengthScale", out var x) ? x.GetSingle() : 1));
                pide.Add(!s.TryGetProperty("LinkedStructures", out var li) || li.ValueKind != JsonValueKind.Array
                    ? Array.Empty<(int, int)>()
                    : li.EnumerateArray().Select(k => k.ValueKind != JsonValueKind.Object
                    ? (-1, 0)
                    : (k.GetProperty("TypeID").GetInt32(), k.TryGetProperty("InstanceID", out var n) ? n.GetInt32() : 0)).ToArray());
            }
        }
        for (int i = 0; i < m.Piezas.Count; i++)
            m.Piezas[i].Une = pide[i].Select(k =>
            {
                if (k.T < 0 || k.T > t || k.N < 0 || k.N >= por[k.T].Count)
                    return -1;
                int j = por[k.T][k.N];
                return (m.Piezas[j].P - m.Piezas[i].P).sqrMagnitude < (m.Piezas[i].T > 16 ? 400 : 30) ? j : -1;
            }).ToArray();
        return m;
    }

    /// <summary>La pone en el origen, derecha y con el lado que se miraba hacia quien la ponga. Las patas que el terreno alargó vuelven a ser patas.</summary>
    private static void Enderezar(Molde m, Vector3 mira, bool ajena = false)
    {
        var vigas = m.Piezas.Where(p => p.T == Molde.Viga
            && Mathf.Abs((p.Q * Vector3.forward).y) < .05f
            && p.E.Count > 0
            && Mathf.Abs((p.E[0].Q * Vector3.forward).y) < .05f).ToList();
        if (vigas.Count == 0)
            vigas = m.Piezas.Where(p => p.T == Molde.VigaPiedra && Mathf.Abs((p.Q * Vector3.forward).y) < .05f).ToList();
        float y0 = vigas.Count > 0 ? vigas.Min(p => p.P.y) : m.Piezas.Min(p => p.P.y);
        if (ajena)
        {
            var ap = m.Piezas.Where(p => p.T == Molde.Apoyo).ToList();
            if (ap.Count > 0)
            {
                y0 = ap.GroupBy(p => Mathf.RoundToInt(p.P.y * 10)).OrderByDescending(g => g.Count()).First().Average(p => p.P.y);
                if (m.Piezas.Any(p => p.P.y < y0 - .3f
                && p.T is not (Molde.Apoyo or Molde.Poste or Molde.PostePiedra or Molde.Tejado or 6 or 18 or 38)))
                    y0 = ap.Min(p => p.P.y);
            }
        }
        var uno = vigas.Count > 0 ? vigas[0] : m.Piezas[0];
        float g = (uno.Q * Vector3.forward is var f && Mathf.Abs(f.y) < .9f ? Mathf.Atan2(f.x, f.z) : 0) * Mathf.Rad2Deg, quiere = Mathf.Atan2(-mira.x, -mira.z) * Mathf.Rad2Deg;
        g += Mathf.Round(Mathf.DeltaAngle(g, quiere) / 90) * 90;
        for (int i = m.Piezas.Count - 1; i >= 0; i--)
        {
            var p = m.Piezas[i];
            if (vigas.Count == 0
            || p.P.y > y0 - .3f
            || ajena && p.T is not (Molde.Apoyo or Molde.Poste or Molde.PostePiedra))
                continue;
            bool piedra = p.T == Molde.PostePiedra || p.E.Count > 0 && p.E[0].Perfil == 226, pata = p.T is Molde.Poste or Molde.PostePiedra or Molde.Apoyo
            && !m.Piezas.Any(x => x != p
            && x.T == Molde.Apoyo
            && x.P.y > y0 - .1f
            && new Vector2(x.P.x - p.P.x, x.P.z - p.P.z).sqrMagnitude < .02f);
            if (pata)
            {
                p.T = Molde.Apoyo;
                p.P.y = y0;
                p.E.Clear();
                p.Con(piedra ? 226 : 66, Vector3.zero, new Quaternion(0, .7071068f, .7071068f, 0));
            }
            else
                m.Quita(i);
        }
        var q = Quaternion.Euler(0, -g, 0);
        Vector3 a = new(1e9f, 0, 1e9f), b = -a;
        foreach (var p in m.Piezas)
            foreach (var e in p.E)
            {
                var v = q * e.P;
                a = Vector3.Min(a, v);
                b = Vector3.Max(b, v);
            }
        var o = new Vector3((a.x + b.x) / 2, y0, b.z - Mathf.Min(Molde.C, (b.z - a.z) / 2));
        foreach (var p in m.Piezas)
        {
            p.P = q * p.P - o;
            p.Q = q * p.Q;
            for (int i = 0; i < p.E.Count; i++)
            {
                var e = p.E[i];
                p.E[i] = (e.Perfil, q * e.P - o, q * e.Q, e.L);
            }
        }
        m.SinVueltas();
    }

    // ---------- guardar ----------
    internal static byte[] Cierra(byte[] b)
    {
        var s = new MemoryStream();
        using (var g = new GZipStream(s, System.IO.Compression.CompressionLevel.Optimal)) g.Write(b, 0, b.Length);
        return s.ToArray();
    }

    /// <summary>Lo de otros llega por la red: lo que al abrirse pese demasiado no se abre.</summary>
    internal static byte[] Abre(byte[] z)
    {
        using var g = new GZipStream(new MemoryStream(z), CompressionMode.Decompress);
        var s = new MemoryStream();
        var b = new byte[8192];
        for (int n; (n = g.Read(b, 0, b.Length)) > 0;)
        {
            s.Write(b, 0, n);
            if (s.Length > 12000000)
                throw new InvalidDataException("muy grande");
        }
        return s.ToArray();
    }

    private static int Numero(byte[] z)
    {
        uint h = 2166136261;
        foreach (byte x in z)
            h = (h ^ x) * 16777619;
        return Base + (int)((h ^ h >> 22) & Todas);
    }

    internal static Copia Nueva(byte[] z, bool propia, bool escribe = true)
    {
        int id = Numero(z);
        if (!Hay.TryGetValue(id, out var c))
        {
            c = new Copia { Id = id, Z = z };
            if (c.M.Piezas.Count is 0 or > Tope)
                throw new InvalidDataException("piezas");
            c.Piezas = c.M.Piezas.Count;
            Hay[id] = c;
        }
        if (propia && !c.Propia)
        {
            c.Propia = true;
            if (!Mias.Contains(id))
                Mias.Add(id);
        }
        if (escribe)
            try
            {
                Directory.CreateDirectory(Lugar(propia));
                File.WriteAllBytes(Path.Combine(Lugar(propia), id + ".plano"), z);
            }
            catch (Exception e)
            {
                RLog.Warning("[Esquemas] guardar copia: " + e.Message);
            }
        return c;
    }

    internal static void Cargar()
    {
        if (_leidas)
            return;
        _leidas = true;
        foreach (bool mia in new[] { true, false })
            try
            {
                if (!Directory.Exists(Lugar(mia)))
                    continue;
                foreach (var f in new DirectoryInfo(Lugar(mia)).GetFiles("*.plano").OrderBy(f => f.CreationTimeUtc))
                    try
                    {
                        Nueva(File.ReadAllBytes(f.FullName), mia, false);
                    }
                    catch (Exception e)
                    {
                        RLog.Warning($"[Esquemas] {f.Name}: {e.Message}");
                    }
            }
            catch (Exception e)
            {
                RLog.Warning("[Esquemas] copias: " + e.Message);
            }
    }

    /// <summary>Sale de la lista, pero el archivo pasa a la otra carpeta: puede haber un plano suyo sin terminar en alguna partida.</summary>
    internal void Olvida()
    {
        Mias.Remove(Id);
        Propia = false;
        try
        {
            Directory.CreateDirectory(Lugar(false));
            var de = Path.Combine(Lugar(true), Id + ".plano");
            if (File.Exists(de))
                File.Move(de, Path.Combine(Lugar(false), Id + ".plano"), true);
        }
        catch (Exception e)
        {
            RLog.Warning("[Esquemas] quitar copia: " + e.Message);
        }
    }
}
/// <summary>Repartir las copias: van en trozos, con acuse, y solo cuando alguien las usa.</summary>
internal static class Reparto
{
    private const int Trozo = 420;
    internal static readonly RedMod Red = new("Esquemas");
    private static readonly Dictionary<int, byte[][]> _llegan = new();
    private static readonly Dictionary<uint, (HashSet<int> Tiene, Queue<int> Falta, Queue<byte[]> Va)> _de = new();
    private static readonly HashSet<int> _usadas = new(), _dadas = new();
    private static bool _listo;
    private static int _espera, _van;
    private static bool _mal;
    private static readonly Queue<byte[]> _salen = new();

    internal static void Paso()
    {
        if (!BoltNetwork.isRunning)
        {
            if (_listo)
                Olvidar();
            return;
        }
        if (!_listo)
        {
            _listo = true;
            if (RedMod.Invitado)
                Red.Eco = new Eco(1, Red.AlAnfitrion) { AlSuceder = b => Llega(b, 0) };
            else
            {
                Red.Mando = new Mando(1, Red.A) { AlPedir = (c, b) => Llega(b, c) ? new byte[] { 1 } : null, AlLlegar = Llego };
                Red.Mando.Publicar(new byte[] { 1 });
            }
        }
        Red.Paso();
        if (Red.Mando != null)
            foreach (var (c, x) in _de)
            {
                if (!Red.Mando.Conoce(c))
                    continue;
                if (x.Va.Count == 0 && x.Falta.Count > 0 && Copia.Hay.TryGetValue(x.Falta.Dequeue(), out var k))
                    foreach (var b in Partes(k))
                        x.Va.Enqueue(b);
                while (x.Va.Count > 0 && Red.Mando.Pendientes(c) < 40)
                    Red.Mando.ContarA(c, x.Va.Dequeue());
            } // de a pocos: una casa grande son cientos de trozos
        while (_salen.Count > 0 && _van < 30 && Red.Eco != null)
        {
            int id = _espera;
            _van++;
            Red.Eco.Pedir(_salen.Dequeue(), Time.unscaledTimeAsDouble, x =>
            {
                if (_espera != id)
                    return;
                if (x == null)
                {
                    _mal = true;
                    _salen.Clear();
                }
                _van--;
            });
        }
    }

    internal static void Olvidar()
    {
        Red.Cerrar();
        _listo = false;
        _llegan.Clear();
        _de.Clear();
        _usadas.Clear();
        _dadas.Clear();
        _espera = 0;
        _salen.Clear();
    }

    private static IEnumerable<byte[]> Partes(Copia k)
    {
        int n = (k.Z.Length + Trozo - 1) / Trozo;
        for (int i = 0; i < n; i++)
        {
            var m = new MemoryStream();
            var w = new BinaryWriter(m);
            w.Write(k.Id);
            w.Write((ushort)i);
            w.Write((ushort)n);
            w.Write(k.Z, i * Trozo, Math.Min(Trozo, k.Z.Length - i * Trozo));
            yield return m.ToArray();
        }
    }

    private static void Llego(uint c)
    {
        var f = new Queue<int>();
        var l = StructureCraftingSystem._instance?._activeStructureNodes;
        if (l != null)
            for (int i = 0; i < l.Count; i++)
            {
                int id = l[i]?._recipe?._id ?? 0;
                if (Copia.Es(id))
                    _usadas.Add(id);
            }
        foreach (int id in _usadas)
            f.Enqueue(id);
        _de[c] = (new HashSet<int>(_usadas), f, new());
    }

    private static void Dar(int id, uint menos)
    {
        _usadas.Add(id);
        foreach (var (c, x) in _de) if (c != menos && x.Tiene.Add(id))
            x.Falta.Enqueue(id);
        else if (c == menos)
            x.Tiene.Add(id);
    }

    private static bool Llega(byte[] b, uint de)
    {
        try
        {
            var r = new BinaryReader(new MemoryStream(b));
            int id = r.ReadInt32(), i = r.ReadUInt16(), n = r.ReadUInt16();
            if (!Copia.Es(id) || n is 0 or > 1500 || i >= n)
                return false;
            if (Copia.Hay.ContainsKey(id))
            {
                if (de != 0)
                    Dar(id, de);
                return true;
            }
            if (!_llegan.TryGetValue(id, out var t) || t.Length != n)
            {
                if (_llegan.Count > 20)
                    _llegan.Clear();
                _llegan[id] = t = new byte[n][];
            }
            t[i] = r.ReadBytes(Trozo);
            if (t.Any(x => x == null))
                return true;
            _llegan.Remove(id);
            var c = Copia.Nueva(t.SelectMany(x => x).ToArray(), false, de != 0);
            if (c.Id != id)
                return false;
            RLog.Msg($"[Esquemas] llegó la copia {id}: {c.Piezas} piezas");
            if (de != 0)
                Dar(id, de);
            Planero.Rellenar(id);
            return true;
        }
        catch (Exception e)
        {
            RLog.Warning("[Esquemas] copia ajena: " + e.Message);
            return false;
        }
    }

    /// <summary>Antes de ponerla, los demás tienen que conocerla. Dice sí cuando ya se puede.</summary>
    internal static bool Lista(int id, out string falla)
    {
        falla = null;
        if (!Copia.Es(id) || !BoltNetwork.isRunning)
            return true;
        if (Red.Mando != null)
        {
            Dar(id, 0);
            return true;
        }
        if (_dadas.Contains(id) || Red.Eco == null)
            return true;
        if (_espera != id)
        {
            _espera = id;
            _mal = false;
            _van = 0;
            _salen.Clear();
            foreach (var b in Partes(Copia.Hay[id]))
                _salen.Enqueue(b);
            return false;
        }
        if (_van > 0 || _salen.Count > 0)
            return false;
        _espera = 0;
        if (_mal)
        {
            falla = T("Quien aloja la partida no recibió la copia. ¿Tiene el mod?", "The host did not get the copy. Do they have the mod?");
            return true;
        }
        _dadas.Add(id);
        return true;
    }
}
