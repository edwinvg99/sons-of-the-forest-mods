// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved. No copiar, resubir ni usar para entrenar IA / Do not copy, re-upload or use to train AI.
// Cuentas de vectores hechas aquí mismo. Las de Unity, llamadas desde un mod, crean un objeto de 32 bytes en la memoria
// del juego por cada suma o cada Mathf, y el juego se frena a limpiarlos. En lo que corre en cada cuadro se usa esto:
//   using Vector3 = Comun.V3; using Mathf = Comun.Mat;
using System;
using System.Runtime.CompilerServices;
using U = UnityEngine;
namespace Comun;

internal struct V3
{
    public float x, y, z;

    public V3(float a, float b, float c)
    {
        x = a;
        y = b;
        z = c;
    }

    public static implicit operator V3(U.Vector3 v) => new(v.x, v.y, v.z);

    public static implicit operator U.Vector3(V3 v)
    {
        U.Vector3 r = default;
        r.x = v.x;
        r.y = v.y;
        r.z = v.z;
        return r;
    }

    public static V3 operator +(V3 a, V3 b) => new(a.x + b.x, a.y + b.y, a.z + b.z);
    public static V3 operator -(V3 a, V3 b) => new(a.x - b.x, a.y - b.y, a.z - b.z);
    public static V3 operator -(V3 a) => new(-a.x, -a.y, -a.z);
    public static V3 operator *(V3 a, float f) => new(a.x * f, a.y * f, a.z * f);
    public static V3 operator *(float f, V3 a) => new(a.x * f, a.y * f, a.z * f);
    public static V3 operator /(V3 a, float f) => new(a.x / f, a.y / f, a.z / f);
    public static V3 zero =>
        default;
    public static V3 one =>
    new(1, 1, 1);
    public static V3 up =>
    new(0, 1, 0);
    public static V3 down =>
    new(0, -1, 0);
    public static V3 right =>
    new(1, 0, 0);
    public static V3 left =>
    new(-1, 0, 0);
    public static V3 forward =>
    new(0, 0, 1);
    public static V3 back =>
    new(0, 0, -1);
    public float sqrMagnitude => x * x + y * y + z * z;
    public float magnitude => MathF.Sqrt(x * x + y * y + z * z);

    public V3 normalized
    {
        get
        {
            float m = magnitude;
            return m > 1e-5f ? new(x / m, y / m, z / m) : default;
        }
    }

    public void Normalize() => this = normalized;
    public static float Dot(V3 a, V3 b) => a.x * b.x + a.y * b.y + a.z * b.z;
    public static V3 Cross(V3 a, V3 b) => new(a.y * b.z - a.z * b.y, a.z * b.x - a.x * b.z, a.x * b.y - a.y * b.x);
    public static float Distance(V3 a, V3 b) => (a - b).magnitude;

    public static V3 Lerp(V3 a, V3 b, float t)
    {
        t = Mat.Clamp01(t);
        return a + (b - a) * t;
    }

    public static V3 Min(V3 a, V3 b) =>
        new(Math.Min(a.x, b.x), Math.Min(a.y, b.y), Math.Min(a.z, b.z));
    public static V3 Max(V3 a, V3 b) =>
    new(Math.Max(a.x, b.x), Math.Max(a.y, b.y), Math.Max(a.z, b.z));
}
internal static class Mat
{
    public const float PI = MathF.PI, Deg2Rad = PI / 180f, Rad2Deg = 180f / PI;
    public static float Sin(float a) =>
        MathF.Sin(a);
    public static float Cos(float a) =>
    MathF.Cos(a);
    public static float Sqrt(float a) =>
    MathF.Sqrt(a);
    public static float Pow(float a, float b) =>
    MathF.Pow(a, b);
    public static float Exp(float a) =>
    MathF.Exp(a);
    public static float Floor(float a) =>
    MathF.Floor(a);
    public static float Atan2(float a, float b) =>
    MathF.Atan2(a, b);
    public static float Abs(float a) =>
        MathF.Abs(a);
    public static int Abs(int a) =>
    Math.Abs(a);
    public static float Sign(float a) =>
    a >= 0 ? 1 : -1;
    public static float Min(float a, float b) =>
        a < b ? a : b;
    public static int Min(int a, int b) =>
    a < b ? a : b;
    public static float Max(float a, float b) =>
    a > b ? a : b;
    public static int Max(int a, int b) =>
    a > b ? a : b;
    public static float Clamp(float v, float a, float b) =>
        v < a ? a : v > b ? b : v;
    public static int Clamp(int v, int a, int b) =>
    v < a ? a : v > b ? b : v;
    public static float Clamp01(float v) =>
    v < 0 ? 0 : v > 1 ? 1 : v;
    public static float Lerp(float a, float b, float t) =>
        a + (b - a) * Clamp01(t);
    public static float InverseLerp(float a, float b, float v) =>
    a == b ? 0 : Clamp01((v - a) / (b - a));
    public static float MoveTowards(float a, float b, float d) =>
    Abs(b - a) <= d ? b : a + Sign(b - a) * d;

    public static float SmoothStep(float a, float b, float t)
    {
        t = Clamp01(t);
        t = t * t * (3 - 2 * t);
        return b * t + a * (1 - t);
    }

    public static float Repeat(float t, float l) =>
    Clamp(t - Floor(t / l) * l, 0, l);

    public static float PingPong(float t, float l)
    {
        t = Repeat(t, l * 2);
        return l - Abs(t - l);
    }

    public static float PerlinNoise(float a, float b) => U.Mathf.PerlinNoise(a, b);
    public static int RoundToInt(float f) =>
        (int)MathF.Round(f);
    public static int FloorToInt(float f) =>
    (int)MathF.Floor(f);
    public static int CeilToInt(float f) =>
    (int)MathF.Ceiling(f);
}
/// <summary>Lleva números propios a un arreglo del juego de una sola vez. Escribir punto por punto en el del juego son varias llamadas por punto.
/// Con Marshal.Copy a propósito: con referencias a memoria ajena (Unsafe.NullRef) fallaba en cuanto .NET optimizaba la función.</summary>
internal static class Lleva
{
    internal static void A<D>(float[] de, Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<D> a, int numeros) where D : unmanaged
    {
        int n = Math.Min(numeros, Math.Min(de.Length, a.Length * (Unsafe.SizeOf<D>() / 4)));
        if (n > 0)
            System.Runtime.InteropServices.Marshal.Copy(de, 0, a.Pointer + 4 * IntPtr.Size, n);
    }

    internal static void P(float[] v, int k, V3 p)
    {
        k *= 3;
        v[k] = p.x;
        v[k + 1] = p.y;
        v[k + 2] = p.z;
    }

    internal static void P(float[] v, int k, float x, float y)
    {
        k *= 2;
        v[k] = x;
        v[k + 1] = y;
    }
}
