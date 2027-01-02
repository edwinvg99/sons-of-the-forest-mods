// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// La forma real de un arma: puntos sobre su superficie, aunque el juego no deje leer la malla (se pide a la tarjeta de video, una vez por malla).
using System;
using System.Collections.Generic;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using RedLoader;
using UnityEngine;
using UnityEngine.Rendering;
namespace Comun;

internal static class Forma
{
    internal struct Punto
    {
        public Transform De;
        public Vector3 P, N;
        public V3 Mundo =>
        De.TransformPoint(P);
        public V3 Hacia =>
        De.TransformDirection(N);
    }

    private static readonly Dictionary<int, (Vector3[] V, Vector3[] N)> _ya = new();
    internal static readonly string[] Balas = { "Bullet", "Casing", "Shell0", "RifleShell", "Ejected", "Ammo", "Arrow", "Projectile", "Bolt" };

    internal static bool EsBala(string n)
    {
        foreach (var b in Balas) if (n.Contains(b)) return true;
        return false;
    }

    private static byte[] Bloque(Mesh m, int s, int c, out int paso)
    {
        paso = m.GetVertexBufferStride(s);
        int n = c * paso / 4;
        var d = new Il2CppStructArray<float>(n);
        var g = m.GetVertexBuffer(s);
        try
        {
            g.InternalGetData(d.Cast<Il2CppSystem.Array>(), 0, 0, n, 4);
        }
        finally
        {
            g.Dispose();
        }
        var r = new byte[n * 4];
        System.Runtime.InteropServices.Marshal.Copy(d.Pointer + 4 * IntPtr.Size, r, 0, r.Length);
        GC.KeepAlive(d);
        return r;
    }

    private static (Vector3[], Vector3[]) Lee(Renderer r)
    {
        var piel = r.TryCast<SkinnedMeshRenderer>();
        var m = piel != null ? piel.sharedMesh : r.GetComponent<MeshFilter>()?.sharedMesh;
        if (m == null)
            return (null, null);
        if (piel != null)
        {
            var o = new Mesh();
            piel.BakeMesh(o, true);
            Vector3[] v = o.vertices, n = o.normals;
            UnityEngine.Object.Destroy(o);
            return (v, n.Length == v.Length ? n : null);
        }      // ya con la pose del momento: no se guarda
        int id = m.GetInstanceID();
        if (_ya.TryGetValue(id, out var h)) return h;
        if (m.isReadable)
        {
            Vector3[] v = m.vertices, n = m.normals;
            return _ya[id] = (v, n.Length == v.Length ? n : null);
        }
        return _ya[id] = Crudo(m);
    }

    private static (Vector3[], Vector3[]) Crudo(Mesh m)
    {
        int c = m.vertexCount, s = m.GetVertexAttributeStream(VertexAttribute.Position);
        if (s < 0 || m.GetVertexAttributeFormat(VertexAttribute.Position) != VertexAttributeFormat.Float32)
            return (null, null);
        // la normal casi siempre viene comprimida (16 u 8 bits) y a veces en otro bloque
        var q = Bloque(m, s, c, out int paso);
        int a = m.GetVertexAttributeOffset(VertexAttribute.Position);
        var pv = new Vector3[c];
        for (int i = 0; i < c; i++)
            pv[i] = new(BitConverter.ToSingle(q, i * paso + a), BitConverter.ToSingle(q, i * paso + a + 4), BitConverter.ToSingle(q, i * paso + a + 8));
        Vector3[] pn = null;
        if (m.HasVertexAttribute(VertexAttribute.Normal))
        {
            int sn = m.GetVertexAttributeStream(VertexAttribute.Normal), b = m.GetVertexAttributeOffset(VertexAttribute.Normal);
            var f = m.GetVertexAttributeFormat(VertexAttribute.Normal);
            int t = f switch { VertexAttributeFormat.Float32 => 4, VertexAttributeFormat.Float16 or VertexAttributeFormat.SNorm16 => 2, VertexAttributeFormat.SNorm8 => 1, _ => 0 };
            if (t > 0)
            {
                if (sn != s)
                    q = Bloque(m, sn, c, out paso);
                float L(int k) => f switch { VertexAttributeFormat.Float32 => BitConverter.ToSingle(q, k), VertexAttributeFormat.Float16 => (float)BitConverter.ToHalf(q, k), VertexAttributeFormat.SNorm16 => BitConverter.ToInt16(q, k) / 32767f, _ => (sbyte)q[k] / 127f };
                pn = new Vector3[c];
                for (int i = 0; i < c; i++)
                {
                    int k = i * paso + b;
                    pn[i] = new Vector3(L(k), L(k + t), L(k + 2 * t)).normalized;
                }
            }
        }
        return (pv, pn);
    }

    private static readonly Dictionary<int, int[]> _caras = new();

    /// <summary>Los triángulos de una pieza, aunque la malla no se deje leer.</summary>
    internal static int[] Caras(Renderer r)
    {
        var m = r.TryCast<SkinnedMeshRenderer>()?.sharedMesh ?? r.GetComponent<MeshFilter>()?.sharedMesh;
        if (m == null)
            return Array.Empty<int>();
        int id = m.GetInstanceID();
        if (_caras.TryGetValue(id, out var h))
            return h;
        if (m.isReadable) return _caras[id] = m.triangles;
        var g = m.GetIndexBuffer();
        byte[] q;
        bool largo = m.indexFormat == IndexFormat.UInt32;
        int total;
        try
        {
            total = g.count;
            int n = (total * (largo ? 4 : 2)) / 4;
            var d = new Il2CppStructArray<int>(n);
            g.InternalGetData(d.Cast<Il2CppSystem.Array>(), 0, 0, n, 4);
            q = new byte[n * 4];
            System.Runtime.InteropServices.Marshal.Copy(d.Pointer + 4 * IntPtr.Size, q, 0, q.Length);
            GC.KeepAlive(d);
        }
        finally
        {
            g.Dispose();
        }
        var l = new List<int>(total);
        int hay = q.Length / (largo ? 4 : 2);
        for (int s = 0; s < m.subMeshCount; s++)
        {
            int i0 = (int)m.GetIndexStart(s), c = (int)m.GetIndexCount(s), b = (int)m.GetBaseVertex(s);
            for (int i = i0; i < i0 + c - c % 3 && i < hay; i++)
                l.Add(b + (largo ? BitConverter.ToInt32(q, i * 4) : BitConverter.ToUInt16(q, i * 2)));
        }
        while (l.Count % 3 != 0)
            l.RemoveAt(l.Count - 1);
        return _caras[id] = l.ToArray();
    }

    /// <summary>Una parte rígida del arma: se mueve con «T» (la pieza misma, o el hueso que la lleva en las armas con animación).</summary>
    internal struct Parte { public Transform T; public Renderer R; public Vector3[] V, N; public int[] C; }
    private static readonly Dictionary<int, List<(int Hueso, Vector3[] V, Vector3[] N, int[] C)>> _piel = new();

    private static List<(int Hueso, Vector3[] V, Vector3[] N, int[] C)> Piel(SkinnedMeshRenderer r)
    {
        var m = r.sharedMesh;
        int id = m.GetInstanceID();
        if (_piel.TryGetValue(id, out var h))
            return h;
        h = _piel[id] = new();
        int c = m.vertexCount;
        if (!m.HasVertexAttribute(VertexAttribute.BlendIndices))
            return h;
        Vector3[] pv, pn;
        if (m.isReadable)
        {
            pv = m.vertices;
            pn = m.normals;
            if (pn.Length != c)
                pn = null;
        }
        else
            (pv, pn) = Crudo(m);
        if (pv == null)
            return h;
        var q = Bloque(m, m.GetVertexAttributeStream(VertexAttribute.BlendIndices), c, out int paso);
        int a = m.GetVertexAttributeOffset(VertexAttribute.BlendIndices);
        var f = m.GetVertexAttributeFormat(VertexAttribute.BlendIndices);
        var bp = m.bindposes;
        var de = new int[c];
        for (int i = 0; i < c; i++)
        {
            int k = i * paso + a;
            de[i] = f switch { VertexAttributeFormat.UInt8 or VertexAttributeFormat.SInt8 => q[k], VertexAttributeFormat.UInt16 or VertexAttributeFormat.SInt16 => BitConverter.ToUInt16(q, k), _ => BitConverter.ToInt32(q, k) };
        }      // el primero es el que más pesa
        var caras = Caras(r);
        var por = new Dictionary<int, (Dictionary<int, int> Nuevo, List<int> V, List<int> C)>();
        for (int i = 0; i + 2 < caras.Length; i += 3)
        {
            if (caras[i] >= c || caras[i + 1] >= c || caras[i + 2] >= c)
                continue;
            int b = de[caras[i]];
            if (b >= bp.Length)
                continue;
            if (!por.TryGetValue(b, out var g))
                por[b] = g = (new(), new(), new());
            for (int k = 0; k < 3; k++)
            {
                int v = caras[i + k];
                if (!g.Nuevo.TryGetValue(v, out int z))
                {
                    g.Nuevo[v] = z = g.V.Count;
                    g.V.Add(v);
                }
                g.C.Add(z);
            }
        }
        foreach (var (b, g) in por)
        {
            if (g.V.Count < 8)
                continue;
            var mt = bp[b];
            var v = new Vector3[g.V.Count];
            var n = pn == null ? null : new Vector3[v.Length];
            for (int i = 0; i < v.Length; i++)
            {
                v[i] = mt.MultiplyPoint3x4(pv[g.V[i]]);
                if (n != null)
                    n[i] = mt.MultiplyVector(pn[g.V[i]]).normalized;
            }
            h.Add((b, v, n, g.C.ToArray()));
        }
        return h;
    }

    /// <summary>Todas las partes que se ven. Las balas y las flechas no cuentan. Las caras solo si se piden.</summary>
    internal static List<Parte> Partes(GameObject arma, bool caras = false, bool bala = false)
    {
        var l = new List<Parte>();
        foreach (var r in arma.GetComponentsInChildren<Renderer>(bala))
        {
            if (!bala && (!r.enabled || EsBala(r.name))
                || r.name.StartsWith("Noche")
                || r.name.StartsWith("Skin")
                || r.bounds.size.magnitude > 3f)
                continue;
            var piel = r.TryCast<SkinnedMeshRenderer>();
            if (piel == null && r.TryCast<MeshRenderer>() == null)
                continue;
            try
            {
                if (piel != null && piel.sharedMesh != null)
                {
                    var hs = piel.bones;
                    int antes = l.Count;
                    foreach (var (b, v, n, c) in Piel(piel)) if (b < hs.Length && hs[b] != null)
                        l.Add(new Parte { T = hs[b], R = r, V = v, N = n, C = c });
                    if (l.Count > antes)
                        continue;
                }
                var (pv, pn) = Lee(r);
                if (pv != null && pv.Length >= 8)
                    l.Add(new Parte { T = r.transform, R = r, V = pv, N = pn, C = caras ? Caras(r) : null });
            }
            catch (Exception ex) { RLog.Warning("forma " + r.name + ": " + ex.Message); }
        }
        return l;
    }

    /// <summary>Hasta «cuantos» puntos repartidos por las partes que se ven.</summary>
    internal static List<Punto> Puntos(GameObject arma, int cuantos, System.Random az, bool bala = false)
    {
        var ps = Partes(arma, false, bala);
        var peso = new float[ps.Count];
        float suma = 0;
        for (int i = 0; i < ps.Count; i++)
        {
            Vector3 a = ps[i].V[0], b = a;
            foreach (var v in ps[i].V)
            {
                a = Vector3.Min(a, v);
                b = Vector3.Max(b, v);
            }
            suma += peso[i] = Mathf.Min(2f, Vector3.Scale(b - a, ps[i].T.lossyScale).magnitude);
        }
        var s = new List<Punto>(cuantos);
        if (suma <= 0)
            return s;
        for (int i = 0; i < ps.Count; i++)
        {
            int k = (int)(cuantos * peso[i] / suma + .5f);
            if (k < 1)
                continue;
            var c = Vector3.zero;
            foreach (var v in ps[i].V)
                c += v;
            c /= ps[i].V.Length;
            foreach (var (pp, nn) in Parejo(ps[i].V, ps[i].N, c, k, az)) s.Add(new Punto { De = ps[i].T, P = pp, N = nn });
        }
        return s;
    }

    /// <summary>Repartidos por todo el largo de la pieza: una hoja lisa tiene pocos vértices y su mango muchos, y al azar saldrían casi todos en el mango.</summary>
    private static IEnumerable<(Vector3, Vector3)> Parejo(Vector3[] v, Vector3[] n, Vector3 c, int k, System.Random az)
    {
        const int T = 24;
        Vector3 a = v[0], b = v[0];
        foreach (var q in v)
        {
            a = Vector3.Min(a, q);
            b = Vector3.Max(b, q);
        }
        var d = b - a;
        int e = d.x >= d.y && d.x >= d.z ? 0 : d.y >= d.z ? 1 : 2;
        float l = Mathf.Max(1e-6f, d[e]);
        var tr = new List<int>[T];
        for (int i = 0; i < v.Length; i++)
        {
            int j = Mathf.Min(T - 1, (int)((v[i][e] - a[e]) / l * T));
            (tr[j] ??= new()).Add(i);
        }
        Vector3 N(int i) => n != null ? n[i].normalized : (v[i] - c).normalized;
        for (int i = 0; i < k; i++)
        {
            float x = ((float)az.NextDouble() + i) / k * T;
            int j = Mathf.Min(T - 1, (int)x);
            if (tr[j] != null)
            {
                int u = tr[j][az.Next(tr[j].Count)];
                yield return (v[u], N(u));
                continue;
            }
            int lo = j, hi = j;
            while (lo > 0 && tr[lo] == null)
                lo--;
            while (hi < T - 1 && tr[hi] == null)
                hi++;
            if (tr[lo] == null || tr[hi] == null)
            {
                int u = az.Next(v.Length);
                yield return (v[u], N(u));
                continue;
            }
            int p = tr[lo][az.Next(tr[lo].Count)], q = tr[hi][az.Next(tr[hi].Count)];
            for (int z = 0; z < 6; z++)
            {
                int q2 = tr[hi][az.Next(tr[hi].Count)];
                if (Vector3.Dot(N(p), N(q2)) > Vector3.Dot(N(p), N(q)))
                    q = q2;
            }
            float f = Mathf.InverseLerp(v[p][e], v[q][e], a[e] + x / T * l);
            yield return (Vector3.Lerp(v[p], v[q], f), Vector3.Lerp(N(p), N(q), f).normalized);
        }
    }
}
