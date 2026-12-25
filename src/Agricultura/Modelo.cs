// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// La azada, hecha por código: mango de madera, hoja de piedra y amarre de cuerda. El mango va a lo largo de Y y la hoja mira hacia +Z.
using System;
using System.Collections.Generic;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;
namespace Agricultura;

internal static class Modelo
{
    internal const float Largo = 1.05f;
    private static Mesh _malla;
    private static Il2CppReferenceArray<Material> _mat;
    private static readonly List<Vector3> V = new(), N = new();
    private static readonly List<Vector2> U = new();
    private static readonly List<int>[] T = { new(), new(), new() };

    private static void Cara(int s, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
    {
        var n = Vector3.Cross(b - a, c - a).normalized;
        int i = V.Count;
        V.Add(a);
        V.Add(b);
        V.Add(c);
        V.Add(d);
        for (int k = 0; k < 4; k++)
            N.Add(n);
        float w = Vector3.Distance(a, b) * 6f, h = Vector3.Distance(b, c) * 6f;
        U.Add(new(0, 0));
        U.Add(new(w, 0));
        U.Add(new(w, h));
        U.Add(new(0, h));
        T[s].AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 });
    }

    /// <summary>Tubo que sigue unos puntos; con normales suaves.</summary>
    private static void Tubo(int s, Vector3[] p, Func<int, float> radio, int lados, float vuelta, bool tapas)
    {
        int b = V.Count;
        for (int i = 0; i < p.Length; i++)
        {
            var d = (p[Mathf.Min(i + 1, p.Length - 1)] - p[Mathf.Max(i - 1, 0)]).normalized;
            var l = Vector3.Cross(d, Mathf.Abs(d.x) > .9f ? Vector3.up : Vector3.right).normalized;
            var o = Vector3.Cross(d, l);
            for (int k = 0; k <= lados; k++)
            {
                float a = k * 2f * Mathf.PI / lados;
                var n = l * Mathf.Cos(a) + o * Mathf.Sin(a);
                V.Add(p[i] + n * radio(i));
                N.Add(n);
                U.Add(new((float)k / lados * vuelta, i * .5f));
            }
        }
        for (int i = 0; i < p.Length - 1; i++)
            for (int k = 0; k < lados; k++)
            {
                int q = b + i * (lados + 1) + k, r = q + lados + 1;
                T[s].AddRange(new[] { q, q + 1, r, q + 1, r + 1, r });
            }
        if (!tapas) return;
        foreach (int e in new[] { 0, p.Length - 1 })
        {
            var n = (e == 0 ? p[0] - p[1] : p[e] - p[e - 1]).normalized;
            int c = V.Count;
            V.Add(p[e]);
            N.Add(n);
            U.Add(new(.5f, .5f));
            for (int k = 0; k <= lados; k++)
            {
                V.Add(V[b + e * (lados + 1) + k]);
                N.Add(n);
                float a = k * 2f * Mathf.PI / lados;
                U.Add(new(.5f + Mathf.Cos(a) * .3f, .5f + Mathf.Sin(a) * .3f));
            }
            for (int k = 0; k < lados; k++)
                T[s].AddRange(e == 0 ? new[] { c, c + 2 + k, c + 1 + k } : new[] { c, c + 1 + k, c + 2 + k });
        }
    }

    private static readonly Dictionary<int, Mesh> _ajustadas = new();

    /// <summary>La malla puesta en el lugar de la pieza base: mismo eje largo, con la cabeza hacia el mismo lado.</summary>
    internal static Mesh Malla(Bounds b)
    {
        bool z = b.size.z > b.size.x;
        int k = Mathf.RoundToInt(b.min.x * 97f) * 31 + Mathf.RoundToInt(b.min.y * 97f) * 7 + Mathf.RoundToInt(b.max.y * 97f);
        if (_ajustadas.TryGetValue(k, out var m) && m != null)
            return m;
        Malla();
        var v = _malla.vertices;
        var n = _malla.normals;
        float e = b.size.y * 1.15f / Largo, baja = b.max.y + b.size.y * .02f - Largo * e;
        for (int i = 0; i < v.Length; i++)
        {
            var a = v[i] * e;
            v[i] = z ? new Vector3(a.x, a.y + baja, a.z) : new Vector3(a.z, a.y + baja, -a.x);
            a = n[i];
            n[i] = z ? a : new Vector3(a.z, a.y, -a.x);
        }
        m = new Mesh { name = "Azada", hideFlags = HideFlags.DontUnloadUnusedAsset };
        m.vertices = v;
        m.normals = n;
        m.uv = _malla.uv;
        m.subMeshCount = 3;
        for (int s = 0; s < 3; s++)
            m.SetTriangles(_malla.GetTriangles(s), s);
        m.RecalculateTangents();
        m.RecalculateBounds();
        return _ajustadas[k] = m;
    }

    internal static Mesh Malla()
    {
        if (_malla != null) return _malla;
        V.Clear();
        N.Clear();
        U.Clear();
        foreach (var t in T) t.Clear();
        var m = new Vector3[15];
        for (int i = 0; i < m.Length; i++)
        {
            float f = i / 14f;
            m[i] = new(Mathf.Sin(f * 5f) * .006f, f * Largo, Mathf.Sin(f * 3.1f) * .010f);
        }
        Tubo(0, m, i => .0165f - .002f * Mathf.Sin(i * .5f) + (i > 11 ? .002f : 0f), 12, 2f, true);
        // hoja: losa de piedra que se afina hacia el filo y se inclina un poco hacia el mango
        float y = Largo - .055f;
        var centro = new Vector3[6];
        var ancho = new[] { .030f, .040f, .055f, .068f, .076f, .078f };
        var grueso = new[] { .020f, .021f, .018f, .014f, .008f, .0015f };
        for (int i = 0; i < 6; i++)
        {
            float f = i / 5f;
            centro[i] = new(0f, y - .055f * f * f, -.045f + .235f * f);
        }
        Vector3 P(int i, int sx, int sy) => centro[i] + new Vector3(ancho[i] * sx * (1f + .05f * Mathf.Sin(i * 2.3f + sx)), grueso[i] * sy, i == 5 ? sx * .006f : 0f);
        for (int i = 0; i < 5; i++)
        {
            Cara(1, P(i, -1, 1), P(i + 1, -1, 1), P(i + 1, 1, 1), P(i, 1, 1));
            Cara(1, P(i, 1, -1), P(i + 1, 1, -1), P(i + 1, -1, -1), P(i, -1, -1));
            Cara(1, P(i, 1, 1), P(i + 1, 1, 1), P(i + 1, 1, -1), P(i, 1, -1));
            Cara(1, P(i, -1, -1), P(i + 1, -1, -1), P(i + 1, -1, 1), P(i, -1, 1));
        }
        Cara(1, P(0, -1, -1), P(0, -1, 1), P(0, 1, 1), P(0, 1, -1));
        Cara(1, P(5, 1, -1), P(5, 1, 1), P(5, -1, 1), P(5, -1, -1));
        // amarre: vueltas alrededor del mango por encima y por debajo de la hoja, y dos cruces
        for (int lado = 0; lado < 2; lado++)
        {
            var c = new Vector3[49];
            for (int i = 0; i < 49; i++)
            {
                float a = i * 2f * Mathf.PI * 4f / 48f;
                c[i] = new(Mathf.Cos(a) * .022f, y + (lado == 0 ? -.068f : .026f) + i * .036f / 48f, Mathf.Sin(a) * .022f);
            }
            Tubo(2, c, _ => .0052f, 6, 1f, true);
        }
        for (int s = -1; s <= 1; s += 2)
        {
            var c = new Vector3[17];
            for (int i = 0; i < 17; i++)
            {
                float a = i * 2f * Mathf.PI / 16f;
                c[i] = new(Mathf.Cos(a) * .036f, y + Mathf.Sin(a) * .031f, s * Mathf.Cos(a) * .026f);
            }
            Tubo(2, c, _ => .0052f, 6, 1f, false);
        }
        var h = new Mesh { name = "Azada", hideFlags = HideFlags.DontUnloadUnusedAsset };
        h.vertices = V.ToArray();
        h.normals = N.ToArray();
        h.uv = U.ToArray();
        h.subMeshCount = 3;
        for (int s = 0; s < 3; s++)
            h.SetTriangles((Il2CppStructArray<int>)T[s].ToArray(), s);
        h.RecalculateTangents();
        h.RecalculateBounds();
        return _malla = h;
    }

    private static Material Mat(string n, Color claro, Color oscuro, float ex, float ey, float brillo)
    {
        var t = new Texture2D(128, 128, TextureFormat.RGBA32, true) { name = "Azada_" + n, hideFlags = HideFlags.DontUnloadUnusedAsset, wrapMode = TextureWrapMode.Repeat };
        var px = new Color32[128 * 128];
        for (int y = 0; y < 128; y++)
            for (int x = 0; x < 128; x++)
            {
                float f = .55f * Mathf.PerlinNoise(x * ex, y * ey) + .3f * Mathf.PerlinNoise(x * ex * 3f + 9f, y * ey * 3f) + .15f * Mathf.PerlinNoise(x * .9f, y * .9f + 5f);
                px[y * 128 + x] = Color.Lerp(oscuro, claro, Mathf.SmoothStep(0f, 1f, f));
            }
        t.SetPixels32(px);
        t.Apply(true, true);
        var m = new Material(Shader.Find("HDRP/Lit")) { name = "Azada_" + n, hideFlags = HideFlags.DontUnloadUnusedAsset };
        m.SetTexture("_BaseColorMap", t);
        m.SetColor("_BaseColor", Color.white);
        m.SetFloat("_Smoothness", brillo);
        m.SetFloat("_Metallic", 0f);
        try { HDMaterial.ValidateMaterial(m); } catch { }
        return m;
    }

    internal static Il2CppReferenceArray<Material> Materiales() => _mat ??= new Il2CppReferenceArray<Material>(new[] {
        Mat("Madera", new(.46f, .33f, .21f), new(.22f, .14f, .08f), .09f, .012f, .25f), Mat("Piedra", new(.45f, .45f, .43f), new(.20f, .20f, .20f), .05f, .05f, .2f), Mat("Cuerda", new(.62f, .52f, .36f), new(.34f, .26f, .16f), .35f, .35f, .1f) });
}
