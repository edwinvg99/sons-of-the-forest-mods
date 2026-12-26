// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// El cable que se ve entre dos aparatos cercanos: sale de la toma de uno, cuelga un poco y llega a la del otro. Uno por unión, sin formar vueltas.
using System;
using System.Collections.Generic;
using Comun;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;
namespace Ingenieria;

internal static class Hilos
{
    private const int Lados = 6, Tramos = 12;
    private const float Grueso = .011f;
    private static readonly Dictionary<(ushort, ushort), (GameObject G, Vector3 A, Vector3 B)> _h = new();
    private static Material _mat;
    internal static int Hay =>
    _h.Count;

    internal static void Olvidar()
    {
        foreach (var x in _h.Values) Borra(x.G);
        _h.Clear();
    }

    private static void Borra(GameObject g)
    {
        if (g == null)
            return;
        var m = g.GetComponent<MeshFilter>()?.sharedMesh;
        if (m != null)
            UnityEngine.Object.Destroy(m);
        UnityEngine.Object.Destroy(g);
    }

    /// <summary>Deja puestos justo estos cables. Los que ya estaban no se tocan.</summary>
    internal static void Poner(List<(Puesta A, Puesta B)> l)
    {
        var van = new HashSet<(ushort, ushort)>();
        foreach (var (a, b) in l)
        {
            var k = (a.A.Num, b.A.Num);
            van.Add(k);
            var p = a.transform.Find("WireHookPoint");
            var q = b.transform.Find("WireHookPoint");
            if (p == null || q == null)
                continue;
            Vector3 de = p.position, al = q.position;
            if (_h.TryGetValue(k, out var y))
            {
                if (y.G != null && (y.A - de).sqrMagnitude + (y.B - al).sqrMagnitude < .0025f)
                    continue;
                Borra(y.G);
            }
            _h[k] = (Tender(de, al), de, al);
        }
        var sobran = new List<(ushort, ushort)>();
        foreach (var x in _h)
            if (!van.Contains(x.Key))
                sobran.Add(x.Key);
        foreach (var k in sobran)
        {
            Borra(_h[k].G);
            _h.Remove(k);
        }
    }

    private static GameObject Tender(Vector3 a, Vector3 b)
    {
        if (_mat == null)
            _mat = Modelos.Liso(new Color(.035f, .035f, .04f), .45f);
        float d = Vector3.Distance(a, b), cae = Mathf.Min(.06f + d * .07f, .26f);
        var g = new GameObject("IngenieriaHilo") { hideFlags = HideFlags.DontSave };
        g.transform.position = a;
        var c = new Vector3[Tramos + 1];
        for (int i = 0; i <= Tramos; i++)
        {
            float t = i / (float)Tramos;
            c[i] = (b - a) * t + Vector3.down * cae * 4 * t * (1 - t);
        }
        var v = new Vector3[(Tramos + 1) * Lados];
        var n = new Vector3[v.Length];
        var s = new int[Tramos * Lados * 6];
        int f = 0;
        for (int i = 0; i <= Tramos; i++)
        {
            var va = (c[Math.Min(i + 1, Tramos)] - c[Math.Max(i - 1, 0)]).normalized;
            var x = Vector3.Cross(va, Mathf.Abs(va.y) > .95f ? Vector3.right : Vector3.up).normalized;
            var y = Vector3.Cross(x, va);
            for (int j = 0; j < Lados; j++)
            {
                float w = j * Mathf.PI * 2 / Lados;
                var r = x * Mathf.Cos(w) + y * Mathf.Sin(w);
                v[i * Lados + j] = c[i] + r * Grueso;
                n[i * Lados + j] = r;
                if (i == Tramos)
                    continue;
                int o = i * Lados + j, u = i * Lados + (j + 1) % Lados;
                s[f++] = o;
                s[f++] = u;
                s[f++] = o + Lados;
                s[f++] = u;
                s[f++] = u + Lados;
                s[f++] = o + Lados;
            }
        }
        var m = new Mesh { name = "IngenieriaHilo" };
        m.vertices = v;
        m.normals = n;
        m.uv = new Vector2[v.Length];
        m.SetTriangles((Il2CppStructArray<int>)s, 0);
        m.RecalculateTangents();
        m.RecalculateBounds();
        g.AddComponent<MeshFilter>().sharedMesh = m;
        var e = g.AddComponent<MeshRenderer>();
        e.sharedMaterial = _mat;
        e.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return g;
    }
}
