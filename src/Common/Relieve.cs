// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// Relieve fino sobre un arma: el material del juego trae una segunda textura de detalle que nadie usa. Se arma una vez, en otro hilo, y se queda puesta;
// por cuadro no cuesta nada más que leerla.
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;
namespace Comun;

internal enum Veta : byte { Nada, Tela, Cepillo, Cuero, Piedra, Pintura, Madera, Martillo, Facetas, Pelo }
internal static class Relieve
{
    internal const int N = 1024;
    private static readonly int PMapa = Shader.PropertyToID("_DetailMap"), PSi = Shader.PropertyToID("_EnableDetailMap"), PTam = Shader.PropertyToID("_DetailTilingOffset"), PNormal = Shader.PropertyToID("_DetailNormalScale"), PLiso = Shader.PropertyToID("_DetailSmoothnessScale"), PColor = Shader.PropertyToID("_DetailAlbedoScale");
    private class Obra { internal Task<byte[]> Va; internal Texture2D Tex; }
    private static readonly Dictionary<int, Obra> _obras = new();
    internal static event Action<int> Listo;

    /// <summary>Lo que lleva el arma encima: null mientras se arma (avisa con Listo). alto: 0 a 1 por punto, N x N, o null si no hay dibujo que levantar; se pide desde el otro hilo.</summary>
    internal static Texture2D De(int clave, Veta veta, float fVeta, Func<float[]> alto, float fAlto)
    {
        if (_obras.TryGetValue(clave, out var o))
            return o.Tex;
        _obras[clave] = new Obra { Va = Task.Run(() => Armar(veta, fVeta, fAlto != 0 ? alto?.Invoke() : null, fAlto)) };
        return null;
    }

    internal static bool Pedida(int clave) => _obras.ContainsKey(clave);
    /// <summary>Cada cuadro: sube a la tarjeta lo que ya esté armado. Sin nada pendiente es una comparación.</summary>
    internal static int Pendientes;

    internal static void Paso()
    {
        foreach (var (k, o) in _obras)
        {
            if (o.Va == null || !o.Va.IsCompleted)
                continue;
            var va = o.Va;
            o.Va = null;
            if (va.IsFaulted)
            {
                RedLoader.RLog.Warning("[Relieve] " + va.Exception?.InnerException?.Message);
                return;
            }
            var t = new Texture2D(N, N, TextureFormat.RGBA32, true, true) { name = "Relieve", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 4, hideFlags = HideFlags.DontUnloadUnusedAsset };
            var a = Pasa(va.Result);
            t.LoadRawTextureData(a);
            t.Apply(false, true);
            GC.KeepAlive(a);
            o.Tex = t;
            Listo?.Invoke(k);
            return;
        }
    }

    /// <summary>De un lado a otro de un solo golpe: la conversión corriente va byte por byte y con una textura grande se siente el tirón.</summary>
    internal static Il2CppStructArray<byte> Pasa(byte[] d)
    {
        var a = new Il2CppStructArray<byte>(d.Length);
        System.Runtime.InteropServices.Marshal.Copy(d, 0, a.Pointer + 4 * IntPtr.Size, d.Length);
        return a;
    }

    internal static byte[] Trae(Il2CppStructArray<byte> a, int cuantos = -1)
    {
        var d = new byte[cuantos < 0 ? a.Length : cuantos];
        System.Runtime.InteropServices.Marshal.Copy(a.Pointer + 4 * IntPtr.Size, d, 0, d.Length);
        return d;
    }

    internal static void Soltar(int clave)
    {
        if (_obras.Remove(clave, out var o) && o.Tex != null)
            UnityEngine.Object.Destroy(o.Tex);
    }

    internal static bool Admite(Material m) => m.HasProperty(PMapa) && m.HasProperty(PSi);

    internal static void Poner(Material m, Texture2D t, float repite, float fuerza = 1f)
    {
        if (!Admite(m)) return;
        if (t == null)
        {
            m.SetFloat(PSi, 0);
            m.SetTexture(PMapa, null);
            return;
        }
        m.SetTexture(PMapa, t);
        m.SetFloat(PSi, 1);
        m.SetVector(PTam, new Vector4(repite, repite, 0, 0));
        m.SetFloat(PNormal, fuerza);
        m.SetFloat(PLiso, 1);
        m.SetFloat(PColor, 1);
    }

    // ---- cómo se arma, sin tocar nada de Unity
    private static float Azar(int x, int y, int s)
    {
        unchecked
        {
            uint h = (uint)(x * 374761393 + y * 668265263 + s * 982451653);
            h = (h ^ (h >> 13)) * 1274126177;
            return ((h ^ (h >> 16)) & 0xffffff) / 16777215f;
        }
    }

    private static float Liso(float t) => t * t * (3 - 2 * t);

    /// <summary>Ruido suave que repite sin costura: px y py son cuántos granos caben en la textura.</summary>
    private static float Ruido(float u, float v, int px, int py, int s)
    {
        float x = u * px, y = v * py;
        int ix = (int)x, iy = (int)y;
        float fx = Liso(x - ix), fy = Liso(y - iy);
        int x0 = ix % px, x1 = (ix + 1) % px, y0 = iy % py, y1 = (iy + 1) % py;
        float a = Azar(x0, y0, s), b = Azar(x1, y0, s), c = Azar(x0, y1, s), d = Azar(x1, y1, s);
        return (a + (b - a) * fx) * (1 - fy) + (c + (d - c) * fx) * fy;
    }

    /// <summary>La celda más cercana: distancia, distancia a la segunda, y cuál es.</summary>
    private static void Celda(float u, float v, int p, int s, out float d1, out float d2, out int cual, out float ox, out float oy)
    {
        float x = u * p, y = v * p;
        int ix = (int)x, iy = (int)y;
        d1 = d2 = 9;
        cual = 0;
        ox = oy = 0;
        for (int j = -1; j <= 1; j++)
            for (int i = -1; i <= 1; i++)
            {
                int cx = (ix + i + p) % p, cy = (iy + j + p) % p;
                float dx = ix + i + .15f + .7f * Azar(cx, cy, s) - x, dy = iy + j + .15f + .7f * Azar(cx, cy, s + 7) - y, d = MathF.Sqrt(dx * dx + dy * dy);
                if (d < d1)
                {
                    d2 = d1;
                    d1 = d;
                    cual = cy * p + cx;
                    ox = -dx;
                    oy = -dy;
                }
                else if (d < d2)
                    d2 = d;
            }
    }

    private static float Alto(Veta q, float u, float v)
    {
        switch (q)
        {
            case Veta.Tela:
                {
                    const int h = 96;
                    float x = u * h, y = v * h;
                    int ix = (int)x, iy = (int)y;
                    float a = MathF.Sin(MathF.PI * (x - ix)), b = MathF.Sin(MathF.PI * (y - iy));
                    return (((ix + iy) & 1) == 0
                    ? .25f + .75f * a * (.6f + .4f * b)
                    : .25f + .75f * b * (.6f + .4f * a)) * (.8f + .2f * Azar(ix, iy, 3));
                }
            case Veta.Cepillo: return .6f * Ruido(u, v, 6, 512, 1) + .4f * Ruido(u, v, 14, 300, 2);
            case Veta.Pelo:
                {
                    float t = v + .012f * Ruido(u, v, 9, 9, 4);
                    t -= MathF.Floor(t);
                    return .65f * Ruido(u, t, 40, 340, 1) + .35f * Ruido(u, t, 22, 200, 2);
                }
            case Veta.Cuero:
                {
                    Celda(u, v, 72, 11, out float d, out float e, out _, out _, out _);
                    float b = Math.Clamp((e - d) * 2.6f, 0, 1);
                    return .78f * Liso(b) + .22f * Ruido(u, v, 200, 200, 5);
                }
            case Veta.Piedra:
                {
                    float r = .45f * Ruido(u, v, 24, 24, 1) + .27f * Ruido(u, v, 61, 61, 2) + .18f * Ruido(u, v, 140, 140, 3) + .10f * Ruido(u, v, 320, 320, 4);
                    return r;
                }
            case Veta.Pintura: return .7f * Ruido(u, v, 110, 110, 1) + .3f * Ruido(u, v, 240, 240, 2);
            case Veta.Madera:
                {
                    float t = v + .03f * Ruido(u, v, 3, 6, 4);
                    t -= MathF.Floor(t);
                    return .5f * Ruido(u, t, 5, 90, 1) + .35f * Ruido(u, t, 9, 260, 2) + .15f * Ruido(u, t, 60, 500, 3);
                }
            case Veta.Martillo:
                {
                    Celda(u, v, 26, 5, out float d, out _, out _, out _, out _);
                    return Math.Clamp(d * d * 1.5f, 0, 1) * .9f + .1f * Ruido(u, v, 180, 180, 3);
                }
            case Veta.Facetas:
                {
                    Celda(u, v, 15, 9, out float d, out float e, out int c, out float ox, out float oy);
                    float gx = Azar(c, 1, 3) - .5f, gy = Azar(c, 2, 3) - .5f;
                    return .5f + (ox * gx + oy * gy) * 1.5f - (1 - Math.Clamp((e - d) * 9, 0, 1)) * .10f;
                }
            default: return .5f;
        }
    }

    private static byte B(float v) => (byte)Math.Clamp(v * 255f + .5f, 0, 255);

    private static byte[] Armar(Veta veta, float fv, float[] dib, float fd)
    {
        var mi = new float[N * N];
        if (veta != Veta.Nada && fv != 0)
            Parallel.For(0, N, new ParallelOptions { MaxDegreeOfParallelism = 4 }, y =>
            {
                float v = (y + .5f) / N;
                for (int x = 0; x < N; x++)
                    mi[y * N + x] = Alto(veta, (x + .5f) / N, v);
            });
        // cuánto se empina cada textura, para que la misma fuerza se vea igual en todas
        float emp = veta switch { Veta.Tela => 1.6f, Veta.Cuero => 2.2f, Veta.Piedra => 3.4f, Veta.Pintura => 1.1f, Veta.Martillo => 4.2f, Veta.Facetas => 11f, Veta.Cepillo => .8f, Veta.Pelo => 1.5f, Veta.Madera => 2f, _ => 1f };
        var r = new byte[Largo(N)];
        Parallel.For(0, N, new ParallelOptions { MaxDegreeOfParallelism = 4 }, y =>
        {
            int a = ((y + N - 1) % N) * N, b = ((y + 1) % N) * N, f = y * N;
            for (int x = 0; x < N; x++)
            {
                int l = (x + N - 1) % N, e = (x + 1) % N;
                float gx = (mi[f + e] - mi[f + l]) * fv * emp, gy = (mi[b + x] - mi[a + x]) * fv * emp, h = (mi[f + x] - .5f) * fv, k = 0;
                if (dib != null)
                {
                    gx += (dib[f + e] - dib[f + l]) * fd * 3.2f;
                    gy += (dib[b + x] - dib[a + x]) * fd * 3.2f;
                    k = (dib[f + x] - .5f) * fd;
                }
                float g = MathF.Sqrt(gx * gx + gy * gy);
                if (g > 1.6f)
                {
                    gx *= 1.6f / g;
                    gy *= 1.6f / g;
                    g = 1.6f;
                }
                float n = .5f / MathF.Sqrt(1 + gx * gx + gy * gy);
                int i = (f + x) * 4;
                r[i] = B(.5f + .30f * h + .10f * k - .05f * g);
                r[i + 1] = B(.5f - gy * n);
                r[i + 2] = B(.5f + .28f * h + .16f * k - .07f * g);
                r[i + 3] = B(.5f - gx * n);
            }
        });
        Mips(r, N);
        return r;
    }

    /// <summary>Llena las copias pequeñas de una textura de 4 bytes por punto, que van seguidas después de la grande.</summary>
    internal static int Largo(int n)
    {
        int t = 0;
        for (int q = n; q > 0; q /= 2) t += q * q * 4;
        return t;
    }

    internal static void Mips(byte[] r, int n)
    {
        for (int q = n, de = 0; q > 1; q /= 2)
        {
            int a = de + q * q * 4, m = q / 2;
            for (int y = 0; y < m; y++)
                for (int x = 0; x < m; x++)
                    for (int c = 0; c < 4; c++)
                    {
                        int p = de + (y * 2 * q + x * 2) * 4 + c;
                        r[a + (y * m + x) * 4 + c] = (byte)((r[p] + r[p + 4] + r[p + q * 4] + r[p + q * 4 + 4] + 2) >> 2);
                    }
            de = a;
        }
    }
}
