// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// Las mangueras del riego: se tienden solas entre la bomba, los depósitos y los aspersores. Son solo dibujo; las cuentas del agua las lleva el motor. Cada jugador las dibuja con lo que ya sabe del huerto.
using System;
using System.Collections.Generic;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using RedLoader;
using TheForest.Utils;
using UnityEngine;
using UnityEngine.Rendering;
namespace Agricultura;

internal static class Tuberia
{
    private sealed class Tramo
    {
        internal Parcela A, B;
        internal GameObject G;
        internal Vector3 Medio;
        internal float Largo;
    }

    private static readonly List<Tramo> _t = new();
    private static readonly Queue<(Parcela A, Parcela B)> _faltan = new();
    private static long _firma;
    private static float _prox;
    private static int _turno;
    private const float Lejos = 80f, Radio = .021f;
    internal static int Cuantos =>
        _t.Count;

    internal static void Olvidar()
    {
        foreach (var x in _t)
            Borrar(x);
        _t.Clear();
        _faltan.Clear();
        _firma = 0;
        _prox = 0;
    }

    private static void Borrar(Tramo x)
    {
        if (x.G == null)
            return;
        var m = x.G.GetComponent<MeshFilter>().sharedMesh;
        UnityEngine.Object.Destroy(x.G);
        if (m != null)
            UnityEngine.Object.Destroy(m);
        x.G = null;
    }

    /// <summary>Unas 4 veces por segundo, y casi siempre no hace nada: tiende un tramo por vez, y solo si el jugador está cerca.</summary>
    internal static void Paso(float t, Motor m)
    {
        if (_t.Count > 0 && LocalPlayer.Transform != null)
        {
            if (_turno >= _t.Count)
                _turno = 0;
            var x = _t[_turno++];
            bool cerca = (LocalPlayer.Transform.position - x.Medio).sqrMagnitude < (Lejos + x.Largo) * (Lejos + x.Largo);
            if (x.G == null)
            {
                if (cerca)
                    Tender(x);
            }
            else if (x.G.activeSelf != cerca)
                x.G.SetActive(cerca);
        }
        if (t < _prox)
            return;
        _prox = t + 2f;
        long f = m.ConDeposito ? 17 : 0;
        if (f != 0)
            foreach (var p in m.Parcelas)
                if (p.Tipo is Clase.Bidon or Clase.Deposito or Clase.Aspersor or Clase.Bomba)
                    f = f * 1000003 + p.Num * 31L + (long)(p.X * 8) * 7 + (long)(p.Z * 8) + (p.Tipo == Clase.Bomba && Pozo(p) is { } w ? w.Repite * 97L + (long)(w.X * 8) * 13 : 0);
        if (f == _firma)
            return;
        _firma = f;
        Repartir(m);
    }

    /// <summary>Decide qué va con qué. Cada aspersor, a su depósito más cercano; y de la bomba sale una sola línea que pasa de un depósito al siguiente por el camino más corto.</summary>
    private static void Repartir(Motor m)
    {
        var van = new List<(Parcela A, Parcela B)>();
        if (m.ConDeposito)
        {
            var guarda = new List<Parcela>();
            foreach (var p in m.Parcelas)
            {
                if (p.Guarda)
                    guarda.Add(p);
                if (p.Tipo == Clase.Aspersor && m.Fuente(p, false) is { } f)
                    van.Add((f, p));
            }
            foreach (var b in m.Parcelas)
            {
                if (b.Tipo != Clase.Bomba)
                    continue;
                var ya = new List<Parcela> { b };
                var quedan = guarda.FindAll(p => (p.X - b.X) * (p.X - b.X) + (p.Z - b.Z) * (p.Z - b.Z) < Motor.Empuja * Motor.Empuja
                && Mathf.Abs(p.Y - b.Y) < 8f);
                if (Pozo(b) is { } w && !Huerto.AguaDulce(new Vector3(b.X, b.Y, b.Z)))
                    van.Add((b, w));
                while (quedan.Count > 0)
                {
                    Parcela de = null, a = null;
                    float mejor = float.MaxValue;
                    foreach (var p in ya)
                        foreach (var q in quedan)
                        {
                            float d = (p.X - q.X) * (p.X - q.X) + (p.Z - q.Z) * (p.Z - q.Z);
                            if (d < mejor)
                            {
                                mejor = d;
                                de = p;
                                a = q;
                            }
                        }
                    van.Add((de, a));
                    ya.Add(a);
                    quedan.Remove(a);
                }
            }
        }
        for (int i = _t.Count - 1; i >= 0; i--)
        {
            var x = _t[i];
            int k = van.FindIndex(v => v.A == x.A && v.B == x.B);
            if (k >= 0)
                van.RemoveAt(k);
            else
            {
                Borrar(x);
                _t.RemoveAt(i);
            }
        }     // las que siguen igual no se tocan
        foreach (var (a, b) in van)
        {
            var p = new Vector3(a.X, a.Y, a.Z);
            var q = new Vector3(b.X, b.Y, b.Z);
            _t.Add(new Tramo { A = a, B = b, Medio = (p + q) / 2f, Largo = (q - p).magnitude / 2f });
        }
    }

    /// <summary>El pozo del que bebe una bomba, si lo hay. Con río al lado, no tiende manguera al pozo.</summary>
    private static Parcela Pozo(Parcela b) => Pozos.Cerca(new Vector3(b.X, b.Y, b.Z)) is { } w ? Pozos.Punto(w) : null;
    private static float Borde(Parcela p) =>
        p.Tipo switch { Clase.Deposito => .60f, Clase.Bidon => .20f, Clase.Bomba => Pozos.Es(p) ? 1.6f : .24f, _ => .02f };
    private static float Boca(Parcela p) =>
        p.Tipo switch { Clase.Deposito => .24f, Clase.Bidon => .16f, Clase.Bomba => .22f, _ => .16f };

    private static void Tender(Tramo x)
    {
        Vector3 a = new(x.A.X, x.A.Y, x.A.Z), b = new(x.B.X, x.B.Y, x.B.Z), d = b - a;
        d.y = 0;
        float l = d.magnitude;
        if (l < .3f)
        {
            x.G = new GameObject("Agro_Manguera");
            x.G.AddComponent<MeshFilter>();
            return;
        }
        d /= l;
        var lado = new Vector3(d.z, 0, -d.x);
        float ini = Borde(x.A), fin = l - Borde(x.B);
        if (fin < ini + .3f)
        {
            ini = 0;
            fin = l;
        }
        int n = Mathf.Clamp(Mathf.CeilToInt((fin - ini) / .55f), 2, 90);
        var c = new List<Vector3>();
        c.Add(a + d * ini + Vector3.up * Boca(x.A));
        c.Add(a + d * (ini + .05f) + Vector3.up * Boca(x.A) * .9f);
        float olas = x.A.Num * 1.7f + x.B.Num * .9f;
        for (int i = 1; i < n; i++)
        {
            float s = i / (float)n;
            var p = a + d * Mathf.Lerp(ini + .1f, fin - .1f, s);
            p += lado * (Mathf.Sin(s * l * .55f + olas) * .16f * Mathf.Sin(s * Mathf.PI));
            p.y = Mathf.Lerp(a.y, b.y, s);
            p.y = Huerto.Piso(p, p.y) + Radio * .55f;
            c.Add(p);
        }     // una manguera nunca queda del todo derecha
        c.Add(b - d * (l - fin + .05f) + Vector3.up * Boca(x.B) * .9f);
        c.Add(b - d * (l - fin) + Vector3.up * Boca(x.B));
        if (Pozos.Es(x.B))     // en el pozo: sube por los troncos o el muro, pasa el borde y baja al agua
        {
            c.RemoveRange(c.Count - 2, 2);
            if (l < 2.2f)
            {
                ini = Mathf.Min(.24f, l * .3f);
                c.Clear();
                c.Add(a + d * ini + Vector3.up * Boca(x.A));
            }
            float muro = x.B.Repite > 1 ? 0 : .40f, antes = -9;
            for (float r = Mathf.Min(1.55f, l - ini - .05f); r > .42f; r -= .09f)
            {
                var p = b - d * r;
                float y = Mathf.Max(Huerto.Piso(p, b.y), Pozos.Alto(x.B, p));
                if (r < .74f)
                    y = Mathf.Max(y, b.y + muro);
                y += Radio;
                if (antes > -9 && y < antes - .3f)
                    y = antes - .3f;
                antes = y;
                p.y = y;
                c.Add(p);
            }
            var q = b - d * .36f;
            q.y = antes - .06f;
            c.Add(q);
            q = b - d * .31f;
            q.y = b.y + .06f;
            c.Add(q);
        }
        const int K = 6;
        var P = new Vector3[c.Count * (K + 1)];
        var N = new Vector3[P.Length];
        var U = new Vector2[P.Length];
        var I = new int[(c.Count - 1) * K * 6];
        float va = 0;
        int w = 0;
        for (int i = 0; i < c.Count; i++)
        {
            if (i > 0)
                va += (c[i] - c[i - 1]).magnitude;
            var f = (c[Mathf.Min(i + 1, c.Count - 1)] - c[Mathf.Max(i - 1, 0)]).normalized;
            var r = Vector3.Cross(Mathf.Abs(f.y) > .9f ? lado : Vector3.up, f).normalized;
            var u = Vector3.Cross(f, r);
            for (int k = 0; k <= K; k++)
            {
                float g = k * Mathf.PI * 2 / K;
                var o = r * Mathf.Cos(g) + u * Mathf.Sin(g);
                int q = i * (K + 1) + k;
                P[q] = c[i] + o * Radio - a;
                N[q] = o;
                U[q] = new Vector2(k / (float)K, va * 4f);
                if (i == c.Count - 1 || k == K)
                    continue;
                int s = q + K + 1;
                I[w++] = q;
                I[w++] = q + 1;
                I[w++] = s;
                I[w++] = q + 1;
                I[w++] = s + 1;
                I[w++] = s;
            }
        }
        var m = new Mesh { name = "Agro_manguera", hideFlags = HideFlags.DontUnloadUnusedAsset };
        m.vertices = P;
        m.normals = N;
        m.uv = U;
        m.SetTriangles((Il2CppStructArray<int>)I, 0);
        m.RecalculateBounds();
        x.G = new GameObject("Agro_Manguera");
        x.G.transform.position = a;
        x.G.AddComponent<MeshFilter>().sharedMesh = m;
        var mr = x.G.AddComponent<MeshRenderer>();
        mr.sharedMaterial = Dibujo.Manguera;
        mr.shadowCastingMode = ShadowCastingMode.Off;
    }
}
