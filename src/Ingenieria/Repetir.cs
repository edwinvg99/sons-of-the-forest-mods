// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// Una línea guardada como plano: qué piezas, dónde y con qué ajustes, nunca lo que tenían adentro. Se pone otra vez con lo que el jugador lleve; lo que falte queda como obra para terminarla.
// La ventana es la de Esquemas: aquí solo se le prestan las funciones, así ninguno de los dos mods necesita al otro para funcionar.
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using Comun;
using RedLoader;
using Sons.Crafting.Structures;
using SonsSdk;
using SonsSdk.Building;
using TheForest.Utils;
using UnityEngine;
using static Comun.Idioma;
using N3 = System.Numerics.Vector3;
using NQ = System.Numerics.Quaternion;
namespace Ingenieria;

internal sealed class Parte
{
    internal Tipo T;
    internal float X, Y, Z, G, Libre;
    internal bool Prende = true, Reves;
    internal byte Grupo, Corte;
    internal Dest A;
    internal ushort Elige, De;
    internal List<Regla> Reglas = new();
    internal readonly List<ushort>[] Para = { new(), new(), new(), new() };
    internal bool Aparta =>
    Para.Any(x => x.Count > 0);
    internal Vector3 P =>
    new(X, Y, Z);
}
internal static class Repetir
{
    internal const int Tope = 150;
    private const int Trozo = 400;

    // ---------- el plano en bytes: el mismo para el archivo y para la red ----------
    internal static byte[] Cierra(List<Parte> l)
    {
        var s = new MemoryStream();
        using (var g = new GZipStream(s, System.IO.Compression.CompressionLevel.Optimal)) using (var w = new BinaryWriter(g))
        {
            bool ap = l.Any(x => x.Aparta);
            w.Write((byte)(ap ? 2 : 1));
            w.Write((byte)l.Count);
            foreach (var p in l)
            {
                w.Write((byte)p.T);
                w.Write(p.X);
                w.Write(p.Y);
                w.Write(p.Z);
                w.Write(p.G);
                w.Write(p.Libre);
                w.Write((byte)((p.Prende ? 1 : 0) | (p.Reves ? 2 : 0) | p.Corte << 2));
                w.Write(p.Grupo);
                w.Write((byte)p.A);
                w.Write(p.Elige);
                w.Write(p.De);
                w.Write((byte)p.Reglas.Count);
                foreach (var r in p.Reglas)
                    r.Escribir(w);
                if (ap && p.T == Tipo.Clasificador)
                    Motor.Aparte_(w, p.Para);
            }
        }
        return s.ToArray();
    }

    /// <summary>Puede venir de un archivo ajeno o de la red: lo que no cuadre no se abre.</summary>
    internal static List<Parte> Abre(byte[] b)
    {
        using var g = new GZipStream(new MemoryStream(b), CompressionMode.Decompress);
        var s = new MemoryStream();
        var c = new byte[4096];
        for (int n; (n = g.Read(c, 0, c.Length)) > 0;)
        {
            s.Write(c, 0, n);
            if (s.Length > 200000)
                throw new InvalidDataException("muy grande");
        }
        s.Position = 0;
        var r = new BinaryReader(s);
        byte ve = r.ReadByte();
        if (ve is not (1 or 2))
            throw new InvalidDataException("versión");
        var l = new List<Parte>();
        int k = r.ReadByte();
        if (k is 0 or > Tope)
            throw new InvalidDataException("piezas");
        float F(float m)
        {
            float v = r.ReadSingle();
            if (float.IsNaN(v) || Math.Abs(v) > m)
                throw new InvalidDataException("medida");
            return v;
        }
        while (k-- > 0)
        {
            var p = new Parte { T = (Tipo)r.ReadByte(), X = F(200), Y = F(60), Z = F(200), G = F(720), Libre = F(60) };
            if (p.T == Tipo.Nada || p.T > Tipo.Yunque || Obra.EnPared(p.T))
                throw new InvalidDataException("pieza");
            byte f = r.ReadByte();
            p.Prende = (f & 1) != 0;
            p.Reves = (f & 2) != 0;
            p.Corte = (byte)(f >> 2 & 7);
            p.Grupo = Math.Min(r.ReadByte(), (byte)Motor.MaxGrupo);
            p.A = (Dest)Math.Min(r.ReadByte(), (byte)Dest.GrupoH);
            p.Elige = r.ReadUInt16();
            p.De = r.ReadUInt16();
            int n = r.ReadByte();
            if (n > Motor.MaxReglas)
                throw new InvalidDataException("reglas");
            while (n-- > 0)
                p.Reglas.Add(Regla.Leer(r));
            if (ve > 1 && p.T == Tipo.Clasificador)
                Motor.Aparte_(r, p.Para);
            l.Add(p);
        }
        return l;
    }

    // ---------- copiarla ----------
    /// <summary>La línea de la pieza que se está mirando: la pegada con el soplete o, si no está pegada, lo que lleve unido.</summary>
    private static List<Aparato> Mirada()
    {
        var a = Ventana.Mira?.A;
        if (a == null)
            return null;
        var l = (a.Linea != 0 ? Inge.M.L.Where(x => x.Linea == a.Linea) : Inge.M.Cadena(a)).Where(x => !x.Fuera && !Obra.EnPared(x.Tipo)).ToList();
        return l.Count == 0 ? null : l;
    }

    private static byte[] Copiar()
    {
        if (!Inge.Activo || Mirada() is not { } l)
            return null;
        if (l.Count > Tope)
            return Array.Empty<byte>();
        float cx = (l.Min(a => a.X) + l.Max(a => a.X)) / 2, cz = (l.Min(a => a.Z) + l.Max(a => a.Z)) / 2, y = l.Min(a => a.Y);
        return Cierra(l.Select(a =>
        {
            var p = new Parte { T = a.Tipo, X = a.X - cx, Y = a.Y - y, Z = a.Z - cz, G = Mathf.Repeat(a.Giro, 360), Prende = a.Prende && a.Tipo != Tipo.Boton, Reves = a.Reves, Grupo = a.Grupo, Corte = a.Corte, A = a.A, Elige = a.Elige, Reglas = a.Reglas.Select(r => r.Copia()).ToList() };
            p.Libre = Linea.Suelo(new Vector3(a.X, a.Y + 1, a.Z), 5, out float s) ? a.Y - s : 0;
            for (int i = 0; i < 4; i++)
                p.Para[i].AddRange(a.Para[i]);
            if (a.Tipo == Tipo.Ensambladora)
            {
                p.Elige = 0;
                if (Inge.M.Recetas.Where(r => r.Maq == a.Tipo).Skip(a.Elige - 1).FirstOrDefault() is { } r
        && a.Elige > 0)
                {
                    p.Elige = (ushort)r.Sale[0].Id;
                    p.De = (ushort)r.Entra[0].Id;
                }
            }
            return p;     // por lo que hace, no por su número: otra versión puede tener otra lista
        }).ToList());
    }

    // ---------- lo que cuesta ----------
    private static readonly Dictionary<Tipo, (int Id, int N)[]> _cuesta = new();

    private static (int Id, int N)[] Cuesta(Tipo t) =>
    _cuesta.TryGetValue(t, out var c)
    ? c
    : _cuesta[t] = ManualPlanos.Cuesta(Obra.Id(t)).Select(x => (x.Item1, x.Item2)).ToArray();

    private static List<(int, int)> Materiales(byte[] b)
    {
        var d = new Dictionary<int, int>();
        foreach (var p in Abre(b))
            foreach (var (id, n) in Cuesta(p.T))
            {
                d.TryGetValue(id, out int k);
                d[id] = k + n;
            }
        return d.OrderByDescending(x => x.Value).Select(x => (x.Key, x.Value)).ToList();
    }

    /// <summary>Cuáles alcanzan con lo que lleva el jugador, en orden. Una pieza se paga completa o no se paga.</summary>
    private static bool[] Alcanza(List<Parte> l, out Dictionary<int, int> gasta)
    {
        var hay = new Dictionary<int, int>();
        var g = new Dictionary<int, int>();
        var r = new bool[l.Count];
        for (int i = 0; i < l.Count; i++)
        {
            var c = Cuesta(l[i].T);
            if (c.Length == 0)
                continue;
            foreach (var (id, _) in c) if (!hay.ContainsKey(id))
                hay[id] = Carga.Tengo(id);
            if (!c.All(x => hay[x.Id] >= x.N))
                continue;
            r[i] = true;
            foreach (var (id, n) in c)
            {
                hay[id] -= n;
                g.TryGetValue(id, out int k);
                g[id] = k + n;
            }
        }
        gasta = g;
        return r;
    }

    // ---------- llevarla y ponerla ----------
    private static List<Parte> _l;
    private static byte[] _b;
    private static float _proxPaga;
    private static int _paga;
    internal static int Cuantas =>
    _l?.Count ?? 0;

    private static bool Empezar(byte[] b)
    {
        if (!Inge.Activo || Linea.Lleva || Linea.Mudando)
            return false;
        _l = Abre(b);
        _b = b;
        _proxPaga = 0;
        Linea.Traer(_l);
        return true;
    }

    internal static void Suelta()
    {
        _l = null;
        _b = null;
    }

    internal static string Dice()
    {
        if (Time.unscaledTime > _proxPaga)
        {
            _proxPaga = Time.unscaledTime + 1;
            _paga = Alcanza(_l, out _).Count(x => x);
        }
        int n = _l.Count;
        return _paga == n ? T("Llevas todo: queda hecha", "You carry everything: it will be finished", "材料齐全：放下即完工")
        : _paga == 0 ? T("Quedará como plano para terminarla", "It will be left as a plan to finish", "将作为图纸放下，等待完工")
        : Chino ? $"可完成 {_paga}/{n} 个部件，其余留作图纸"
        : T($"Alcanza para {_paga} de {n}; lo demás queda como plano", $"Enough for {_paga} of {n}; the rest stays as a plan");
    }

    internal static void Poner(Vector3 en, float giro, List<(int I, float Y)> baja)
    {
        var l = _l;
        var b = _b;
        var ya = Alcanza(l, out var gasta);
        var pago = new Dictionary<int, int>();
        foreach (var (id, n) in gasta) pago[id] = Carga.Quitar(id, n);
        int hechas = ya.Count(x => x), num = b.Aggregate(17, (h, x) => h * 31 + x) ^ Environment.TickCount;
        void Mal(string s)
        {
            foreach (var (id, n) in pago) if (n > 0)
                Carga.Dar(id, n);
            Ruidos.Golpe("falta", .8f);
            Inge.Avisar(s, 5f);
        }
        void Ultimo() => Pide_(w =>
        {
            w.Write((byte)2);
            w.Write(num);
            w.Write(en.x);
            w.Write(en.y);
            w.Write(en.z);
            w.Write(giro);
            var bits = new byte[(l.Count + 7) / 8];
            for (int i = 0; i < l.Count; i++)
                if (ya[i])
                    bits[i / 8] |= (byte)(1 << i % 8);
            w.Write((byte)bits.Length);
            w.Write(bits);
            w.Write((byte)baja.Count);
            foreach (var (i, y) in baja)
            {
                w.Write((byte)i);
                w.Write((short)Mathf.RoundToInt(y * 1000));
            }
        }, r =>
        {
            int n = Inge.Numero(r);
            if (n == -2)
                Mal(Chino
                ? $"最多 {Motor.MaxAparatos} 台设备：放不下这条生产线。"
                : T($"No cabe: el tope es de {Motor.MaxAparatos} aparatos.", $"It does not fit: the limit is {Motor.MaxAparatos} devices."));
            else if (n <= 0)
                Mal(T("No se pudo poner la línea.", "The line could not be placed.", "无法放置生产线。"));
            else
                Inge.Avisar(hechas == n ? Chino ? $"生产线已放置：{n} 个部件。" : T($"Línea puesta: {n} piezas.", $"Line placed: {n} pieces.")
                : Chino ? $"已完成 {hechas}/{n} 个部件，其余等待补充材料。"
                : T($"Quedaron hechas {hechas} de {n}: a las demás les faltan materiales.", $"{hechas} of {n} are done: the rest need materials."), 6f);
        });
        void Parte_(int i)
        {
            int n = (b.Length + Trozo - 1) / Trozo;
            if (i >= n)
            {
                Ultimo();
                return;
            }
            Pide_(w =>
            {
                w.Write((byte)1);
                w.Write(num);
                w.Write((byte)i);
                w.Write((byte)n);
                w.Write(b, i * Trozo, Math.Min(Trozo, b.Length - i * Trozo));
            }, r =>
            {
                if (Inge.Numero(r) > 0)
                    Parte_(i + 1);
                else
                    Mal(T("No se pudo poner la línea.", "The line could not be placed.", "无法放置生产线。"));
            });
        }
        Parte_(0);
    }

    private static void Pide_(Action<BinaryWriter> w, Action<byte[]> fin) =>
        Inge.Pedir(Pide.Plano, new Aparato(), w, fin);

    // ---------- donde se decide: quien aloja ----------
    private sealed class Falta
    {
        internal Parte P;
        internal Vector3 En;
        internal byte Linea;
        internal float Desde = Time.unscaledTime;
    }

    private static readonly List<Falta> _faltan = new();
    private static readonly Dictionary<int, byte[][]> _llegan = new();

    internal static void Olvidar()
    {
        _faltan.Clear();
        _llegan.Clear();
        Suelta();
        _cuesta.Clear();
        _trazo.Clear();
    }

    internal static bool Apartada(byte n) =>
    _faltan.Any(f => f.Linea == n);
    internal static int Pendientes =>
    _faltan.Count;

    internal static int Atender(BinaryReader r)
    {
        byte op = r.ReadByte();
        int num = r.ReadInt32();
        if (op == 1)
        {
            int i = r.ReadByte(), n = r.ReadByte();
            if (n == 0 || i >= n)
                return 0;
            if (!_llegan.TryGetValue(num, out var t) || t.Length != n)
            {
                if (_llegan.Count > 8)
                    _llegan.Clear();
                _llegan[num] = t = new byte[n][];
            }
            t[i] = r.ReadBytes(Trozo);
            return 1;
        }
        if (op != 2 || !_llegan.Remove(num, out var p) || p.Any(x => x == null))
            return 0;
        var l = Abre(p.SelectMany(x => x).ToArray());
        var en = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
        float giro = r.ReadSingle();
        if (float.IsNaN(en.x + en.y + en.z + giro))
            return 0;
        var bits = r.ReadBytes(r.ReadByte());
        if (bits.Length < (l.Count + 7) / 8)
            return 0;
        var baja = new float[l.Count];
        for (int n = r.ReadByte(); n > 0; n--)
        {
            int i = r.ReadByte();
            float y = Mathf.Clamp(r.ReadInt16() / 1000f, -1, 1);
            if (i < l.Count)
                baja[i] = y;
        }
        Limpiar();
        var m = Inge.M;
        if (m.L.Count + _faltan.Count(f => f.Linea != 0) + l.Count > Motor.MaxAparatos)
            return -2;
        byte li = m.LineaLibre();
        var q = Quaternion.Euler(0, giro, 0);
        var van = new List<(Parte, Vector3, float, bool)>();
        for (int i = 0; i < l.Count; i++)
        {
            var x = en + q * l[i].P + Vector3.up * baja[i];
            van.Add((l[i], x, Mathf.Repeat(l[i].G + giro, 360), (bits[i / 8] >> i % 8 & 1) != 0));
            _faltan.Add(new Falta { P = l[i], En = x, Linea = li });
        }
        if (_faltan.Count > 900)
            _faltan.RemoveRange(0, _faltan.Count - 900);
        Pon(van, en).RunCoro();
        return l.Count;
    }

    /// <summary>Si alguien canceló una obra a medio hacer, ya no se espera.</summary>
    private static void Limpiar()
    {
        var l = StructureCraftingSystem._instance?._activeStructureNodes;
        if (l == null)
            return;
        var hay = new List<Vector3>();
        for (int i = 0; i < l.Count; i++)
            if (l[i] != null)
                hay.Add(l[i].transform.position);
        _faltan.RemoveAll(f => f.Desde + 30 < Time.unscaledTime && !hay.Any(p => (p - f.En).sqrMagnitude < .36f));
    }

    private static IEnumerator Pon(List<(Parte P, Vector3 En, float G, bool Ya)> l, Vector3 en)
    {
        int k = 0;
        foreach (var (p, x, g, ya) in l)
        {
            try
            {
                StructureCraftingSystem._instance.PlaceStructureNode(ConstructionTools.GetRecipe(Obra.Id(p.T)), x, Quaternion.Euler(0, g, 0), false, default, ya, false, null);
            }
            catch (Exception ex)
            {
                RLog.Error("[Inge] poner línea: " + ex);
            }
            if (++k % 3 == 0)
                yield return null;
            if (!Inge.Activo)
                yield break;
        }
        Inge.Contar(w =>
        {
            w.Write((byte)4);
            w.Write((byte)3);
            w.Write(en.x);
            w.Write(en.y + .5f);
            w.Write(en.z);
            w.Write((ushort)l.Count);
        });
    }

    /// <summary>Se terminó una pieza de un plano: recibe los ajustes que tenía la original y entra a su línea.</summary>
    internal static void Lista(Aparato a)
    {
        int k = _faltan.FindIndex(f => f.P.T == a.Tipo
            && Mathf.Abs(f.En.x - a.X) < .3f
            && Mathf.Abs(f.En.z - a.Z) < .3f
            && Mathf.Abs(f.En.y - a.Y) < .6f);
        if (k < 0)
            return;
        var f = _faltan[k];
        _faltan.RemoveAt(k);
        var p = f.P;
        a.Linea = f.Linea;
        a.Prende = p.Prende;
        a.Reves = p.Reves && a.EsCinta;
        a.Grupo = p.Grupo;
        a.Corte = p.Corte;
        a.A = p.A;
        a.Elige = p.Elige;
        for (int i = 0; i < 4; i++)
        {
            a.Para[i].Clear();
            a.Para[i].AddRange(p.Para[i]);
        }
        a.Reglas.Clear();
        a.Reglas.AddRange(p.Reglas.Select(r => r.Copia()));
        if (a.Tipo == Tipo.Ensambladora && p.Elige != 0)
        {
            int i = 0, cual = 0, casi = 0;
            foreach (var r in Inge.M.Recetas)
                if (r.Maq == a.Tipo)
                {
                    i++;
                    if (r.Sale[0].Id != p.Elige)
                        continue;
                    if (casi == 0)
                        casi = i;
                    if (r.Entra[0].Id == p.De)
                    {
                        cual = i;
                        break;
                    }
                }
            a.Elige = (ushort)(cual != 0 ? cual : casi);
        }
        Inge.M.Enlaces();
    }

    /// <summary>Lo que quedó sin terminar se guarda con la partida.</summary>
    internal static string Guardar()
    {
        if (_faltan.Count == 0)
            return "";
        var s = new MemoryStream();
        var w = new BinaryWriter(s);
        int n = (_faltan.Count + 99) / 100;
        w.Write((byte)n);
        for (int i = 0; i < n; i++)
        {
            var l = _faltan.Skip(i * 100).Take(100).ToList();
            var b = Cierra(l.Select(f => f.P).ToList());
            w.Write(b.Length);
            w.Write(b);
            foreach (var f in l)
            {
                w.Write(f.En.x);
                w.Write(f.En.y);
                w.Write(f.En.z);
                w.Write(f.Linea);
            }
        }
        return Convert.ToBase64String(s.ToArray());
    }

    internal static void Cargar(string t)
    {
        _faltan.Clear();
        if (string.IsNullOrEmpty(t))
            return;
        try
        {
            var r = new BinaryReader(new MemoryStream(Convert.FromBase64String(t)));
            for (int n = r.ReadByte(); n > 0; n--)
                foreach (var p in Abre(r.ReadBytes(r.ReadInt32())))
                    _faltan.Add(new Falta { P = p, En = new(r.ReadSingle(), r.ReadSingle(), r.ReadSingle()), Linea = r.ReadByte() });
        }
        catch (Exception ex)
        {
            RLog.Warning("[Inge] planos pendientes: " + ex.Message);
        }
    }

    // ---------- el dibujo: se calcula aquí mismo, sin cámara ni modelos en el mundo ----------
    private sealed class Trazo
    {
        internal N3[] V;
        internal int[] T;
    }

    private static readonly Dictionary<Tipo, Trazo> _trazo = new();

    private static Trazo De(Tipo t)
    {
        if (_trazo.TryGetValue(t, out var z))
            return z;
        var v = new List<N3>();
        var q = new List<int>();
        var ver = Obra.Forma(t);
        var inv = ver.parent.worldToLocalMatrix;
        foreach (var f in ver.GetComponentsInChildren<MeshFilter>(true))
        {
            var r = f.GetComponent<MeshRenderer>();
            if (f.sharedMesh == null || r == null || !r.enabled || !f.sharedMesh.isReadable)
                continue;
            bool ve = true;
            for (var x = f.transform; x != null && x != ver; x = x.parent)
                ve &= x.gameObject.activeSelf;
            if (!ve)
                continue;
            var k = inv * f.transform.localToWorldMatrix;
            int de = v.Count;
            Vector3[] mv = f.sharedMesh.vertices;
            int[] mt = f.sharedMesh.triangles;
            foreach (var p in mv)
            {
                var w = k.MultiplyPoint3x4(p);
                v.Add(new(w.x, w.y, w.z));
            }
            foreach (int i in mt)
                q.Add(de + i);
        }
        return _trazo[t] = new Trazo { V = v.ToArray(), T = q.ToArray() };
    }

    private static N3 Tono(Tipo t) =>
        new Aparato { Tipo = t } switch
{ { EsCinta: true } => new(.34f, .52f, .98f), { EsMaquina: true } => new(.66f, .44f, .98f), { EsAlmacen: true } => new(.74f, .78f, .95f),
    _ => t is Tipo.Generador or Tipo.Eolico or Tipo.Bateria or Tipo.Transformador or Tipo.Fusibles ? new(.34f, .80f, .98f)
        : t is Tipo.Fundidora or Tipo.Yunque ? new(.62f, .66f, .84f)
        : new(.50f, .60f, .90f)
};

    private static float[] _z = Array.Empty<float>();

    /// <summary>Todas las piezas, vistas desde arriba y de lado. La primera fila es la de abajo.</summary>
    private static Color32[] Pintar(byte[] b, float giro, int an, int al)
    {
        var l = Abre(b);
        var px = new Color32[an * al];
        if (_z.Length != px.Length)
            _z = new float[px.Length];
        Array.Fill(_z, 1e9f);
        const float Pica = 32 * MathF.PI / 180;
        var mira = NQ.CreateFromAxisAngle(N3.UnitX, -Pica) * NQ.CreateFromAxisAngle(N3.UnitY, giro * MathF.PI / 180);
        var luz = N3.Transform(N3.Normalize(new(.45f, .85f, .35f)), mira);
        var pts = new List<(N3[] V, int[] T, N3 C)>();
        N3 a = new(1e9f), c = new(-1e9f);
        foreach (var p in l)
        {
            var t = De(p.T);
            var q = NQ.CreateFromAxisAngle(N3.UnitY, p.G * MathF.PI / 180);
            var v = new N3[t.V.Length];
            for (int i = 0; i < v.Length; i++)
            {
                v[i] = N3.Transform(N3.Transform(t.V[i], q) + new N3(p.X, p.Y, p.Z), mira);
                a = N3.Min(a, v[i]);
                c = N3.Max(c, v[i]);
            }
            pts.Add((v, t.T, Tono(p.T)));
        }
        var me = (a + c) / 2;
        float e = MathF.Min(an * .92f / MathF.Max(1, c.X - a.X), al * .88f / MathF.Max(1, c.Y - a.Y));
        foreach (var (v, t, col) in pts) for (int i = 0; i + 2 < t.Length; i += 3)
        {
            N3 p = v[t[i]] - me, q = v[t[i + 1]] - me, s = v[t[i + 2]] - me;
            var n = N3.Cross(q - p, s - p);
            float ln = n.Length();
            if (ln < 1e-9f)
                continue;
            n /= ln;
            if (n.Z > 0)
                n = -n;
            float x0 = p.X * e + an / 2f, y0 = p.Y * e + al / 2f, x1 = q.X * e + an / 2f, y1 = q.Y * e + al / 2f, x2 = s.X * e + an / 2f, y2 = s.Y * e + al / 2f, d = (x1 - x0) * (y2 - y0) - (x2 - x0) * (y1 - y0);
            if (MathF.Abs(d) < 1e-4f)
                continue;
            int ax = Math.Max(0, (int)MathF.Min(x0, MathF.Min(x1, x2))), bx = Math.Min(an - 1, (int)MathF.Max(x0, MathF.Max(x1, x2)) + 1), ay = Math.Max(0, (int)MathF.Min(y0, MathF.Min(y1, y2))), by = Math.Min(al - 1, (int)MathF.Max(y0, MathF.Max(y1, y2)) + 1);
            var k = N3.Clamp(col * (.36f + .68f * MathF.Max(0, N3.Dot(n, luz))), N3.Zero, N3.One) * 255;
            var c32 = new Color32((byte)k.X, (byte)k.Y, (byte)k.Z, 255);
            for (int y = ay; y <= by; y++)
                for (int x = ax; x <= bx; x++)
                {
                    float fx = x + .5f, fy = y + .5f, w1 = ((fx - x0) * (y2 - y0) - (x2 - x0) * (fy - y0)) / d, w2 = ((x1 - x0) * (fy - y0) - (fx - x0) * (y1 - y0)) / d;
                    if (w1 < 0 || w2 < 0 || w1 + w2 > 1)
                        continue;
                    float z = p.Z + (q.Z - p.Z) * w1 + (s.Z - p.Z) * w2;
                    int o = y * an + x;
                    if (z >= _z[o])
                        continue;
                    _z[o] = z;
                    px[o] = c32;
                }
        }
        for (int y = al - 2; y >= 0; y--)
            for (int x = 0; x < an - 1; x++)
            {
                int o = y * an + x;
                if (px[o].a == 0)
                    continue;
                float z = _z[o];
                if (MathF.Abs(_z[o + 1] - z) > .35f || MathF.Abs(_z[o + an] - z) > .35f)
                    px[o] = new Color32((byte)(px[o].r / 3), (byte)(px[o].g / 3), (byte)(px[o].b / 3 + 20), 255);
            }
        return px;
    }

    /// <summary>Lo que usa la ventana de Esquemas, con tipos que los dos conocen.</summary>
    internal static void Prestar() => AppDomain.CurrentDomain.SetData("edwingg.lineas", new Dictionary<string, Delegate>
    {
        ["mirada"] = (Func<int>)(() => Inge.Activo ? Mirada()?.Count ?? 0 : 0),
        ["copia"] = (Func<byte[]>)Copiar,
        ["piezas"] = (Func<byte[], int>)(b =>
        {
            try
            {
                return Abre(b).Count;
            }
            catch
            {
                return 0;
            }
        }),
        ["cuesta"] = (Func<byte[], List<(int, int)>>)Materiales,
        ["pinta"] = (Func<byte[], float, int, int, Color32[]>)Pintar,
        ["pon"] = (Func<byte[], bool>)Empezar,
        ["tope"] = (Func<int>)(() => Tope)
    });
#if PRUEBA
    internal static string Orden(string[] a)
    {
        switch (a[1])
        {
            case "copia":
                {
                    var p = Inge.M.Por(ushort.Parse(a[2]));
                    Ventana.PMira(p);
                    _prueba = Copiar();
                    return $"{_prueba?.Length} bytes, {(_prueba is { Length: > 0 } ? Abre(_prueba).Count : 0)} piezas, cuesta " + string.Join(", ", Materiales(_prueba).Select(x => $"{Modelos.Nombre(x.Item1)} {x.Item2}"));
                }
            case "pon":
                return "empieza " + Empezar(_prueba);
            case "calca":
            case "calca2":
                {     // pone la línea de un estado guardado en un archivo: archivo, pieza de referencia, dónde, y radio; con «calca2» le pasa lo que tenía dentro y los pedidos, y une la corriente
                    var q = new Motor(new System.Random(1)) { Recetas = Inge.M.Recetas };
                    q.Leer(Convert.FromBase64String(File.ReadAllText(a[2])));
                    q.Repasa();
                    var o = q.Por(ushort.Parse(a[3]));
                    float N_(int i) => float.Parse(a[i], System.Globalization.CultureInfo.InvariantCulture);
                    var l = q.L.Where(x => !x.Fuera
                    && !Obra.EnPared(x.Tipo)
                    && Mathf.Abs(x.Y - o.Y) < 3
                    && (x.X - o.X) * (x.X - o.X) + (x.Z - o.Z) * (x.Z - o.Z) < N_(7) * N_(7)).ToList();
                    var en = new Vector3(N_(4), N_(5), N_(6)) - new Vector3(o.X, o.Y, o.Z);
                    int n = 0;
                    var v = new List<(Parte, Vector3, float, bool)>();
                    Sons.Electricity.Wire an = null;
                    foreach (var x in l)
                    {
                        var w = en + new Vector3(x.X, x.Y, x.Z);
                        if (a[1] == "calca")
                        {
                            var p = new Parte { T = x.Tipo, G = Mathf.Repeat(x.Giro, 360), Prende = x.Prende, Reves = x.Reves, Grupo = x.Grupo, Elige = x.Elige };
                            for (int i = 0; i < 4; i++)
                                p.Para[i].AddRange(x.Para[i]);
                            _faltan.Add(new Falta { P = p, En = w });
                            v.Add((p, w, p.G, true));
                            n++;
                            continue;
                        }
                        var z = Inge.M.L.FirstOrDefault(y => y.Tipo == x.Tipo && (new Vector3(y.X, y.Y, y.Z) - w).sqrMagnitude < .3f);
                        if (z == null)
                            continue;
                        n++;
                        z.Cola.Clear();
                        z.Cola.AddRange(x.Cola);
                        foreach (var (id, c) in x.Entra) z.Entra[id] = c;
                        Ordenes.Dice($"{x.Num} es {z.Num} {z.Tipo}");
                        var wi = Puesta.Todas.FirstOrDefault(u => u.A == z)?.GetComponent<Sons.Electricity.Wire>();
                        if (wi == null)
                            continue;
                        if (an != null && !wi.IsConnectedWithWire(an))
                        {
                            an.ConnectWith(wi);
                            wi.ConnectWith(an);
                            Sons.Electricity.PowerGrid.MergePowerGrids(an.PowerGrid, wi.PowerGrid);
                        }
                        an = wi;
                    }
                    if (v.Count > 0)
                        Pon(v, en).RunCoro();
                    return n + " de " + l.Count;
                }
            case "dibuja":
                {
                    Pintar(_prueba, 148, 760, 560);
                    var t = System.Diagnostics.Stopwatch.StartNew();
                    Pintar(_prueba, 30, 760, 560);
                    return $"dibujo {t.ElapsedMilliseconds} ms, {Abre(_prueba).Sum(p => De(p.T).T.Length / 3)} triángulos";
                }
            case "da":
                foreach (var (id, n) in Materiales(_prueba)) Ordenes.Dice($"{id}: {Carga.Dar(id, Math.Max(0, n - Carga.Tengo(id)))} llevo {Carga.Tengo(id)}");
                return "dado";
            case "limpia":
                Limpiar();
                break;
            case "llena":
                {
                    int n = a.Length > 2 ? int.Parse(a[2]) : 99, van = 0, mal = 0;
                    var nl = StructureCraftingSystem._instance._activeStructureNodes;
                    for (int i = nl.Count - 1; i >= 0 && van < n; i--)
                    {
                        var o = nl[i];
                        if (o == null || o._recipe == null)
                            continue;
                        int rid = o._recipe._id;
                        Parte p = _faltan.FirstOrDefault(f => Obra.Id(f.P.T) == rid && (f.En - o.transform.position).sqrMagnitude < .36f)?.P;
                        if (p == null)
                            continue;
                        foreach (var (id, k) in Cuesta(p.T)) for (int j = 0; j < k; j++)
                            if (!o.TryAddIngredient(id, 1, false))
                                mal++;
                        van++;
                    }
                    return $"{van} obras llenas, {mal} materiales no entraron";
                }
            case "guarda":
                {
                    var s = Guardar();
                    int n = _faltan.Count;
                    Cargar(s);
                    return $"{s.Length} letras, {n} → {_faltan.Count}";
                }
        }
        return $"faltan {_faltan.Count}: " + string.Join(" ", _faltan.Take(12).Select(f => $"{f.P.T}@{f.En.x:F1},{f.En.z:F1}"));
    }

    private static byte[] _prueba;
#endif
}
