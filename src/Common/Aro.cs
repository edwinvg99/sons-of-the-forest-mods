// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved. No copiar, resubir ni usar para entrenar IA / Do not copy, re-upload or use to train AI.
// Aros de luz (collar y tobilleras) para Candy y el caballo. No son luces: es una cinta que brilla, así que casi no cuesta.
// La forma sale de aros.py, medida sobre el cuello y las patas de cada modelo.
using System;
using System.IO;
using System.Runtime.InteropServices;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using RedLoader;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace Comun;

internal class Aros
{
    /// <summary>El orden viaja por la red: los nuevos van al final.</summary>
    internal static readonly (string Es, string En, Color Color)[] Colores =
    {
        ("Apagado", "Off", Color.black), ("Turquesa", "Turquoise", new(.05f, .85f, .75f)), ("Ámbar", "Amber", new(1f, .42f, .04f)), ("Rosa", "Pink", new(1f, .12f, .45f)), ("Verde", "Green", new(.15f, 1f, .12f)), ("Azul", "Blue", new(.06f, .25f, 1f)),
        ("Violeta", "Purple", new(.45f, .1f, 1f)), ("Rojo", "Red", new(1f, .04f, .03f)), ("Blanco", "White", new(.8f, .85f, .95f)), ("Arcoíris", "Rainbow", Color.white),
    };
    private const int Arcoiris = 9;
    internal static string[] Nombres => Array.ConvertAll(Colores, c => Idioma.T(c.Es, c.En));

    internal static byte Cual(string nombre) =>
        (byte)Math.Max(0, Array.FindIndex(Colores, c => string.Equals(c.Es, nombre, StringComparison.OrdinalIgnoreCase)
        || string.Equals(c.En, nombre, StringComparison.OrdinalIgnoreCase)));

    private static readonly Material[] _mats = new Material[Colores.Length];
    private static (int Hueso, Mesh Malla)[] _formas;
    private static int _cuadro;
    internal static float Fuerza = .6f;
    private static readonly int PLuz = Shader.PropertyToID("_EmissiveColor");
    private readonly MeshRenderer[] _r;
    internal byte Puesto { get; private set; }

    internal Aros(string archivo, Transform[] huesos)
    {
        try
        {
            if (_formas == null || _formas.Length == 0 || _formas[0].Malla == null) _formas = Cargar(archivo);
            _r = new MeshRenderer[_formas.Length];
            for (int i = 0; i < _r.Length; i++)
            {
                var g = new GameObject("AroDeLuz");
                g.transform.SetParent(huesos[_formas[i].Hueso], false);
                g.AddComponent<MeshFilter>().sharedMesh = _formas[i].Malla;
                var r = _r[i] = g.AddComponent<MeshRenderer>();
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.lightProbeUsage = LightProbeUsage.Off;
                r.reflectionProbeUsage = ReflectionProbeUsage.Off;
                g.SetActive(false);
            }
        }
        catch (Exception ex)
        {
            _r = Array.Empty<MeshRenderer>();
            RLog.Warning("[Aros] " + ex.Message);
        }
    }

    private static T[] Leer<T>(BinaryReader r, int n) where T : struct =>
        MemoryMarshal.Cast<byte, T>(r.ReadBytes(n * Marshal.SizeOf<T>())).ToArray();

    private static (int, Mesh)[] Cargar(string archivo)
    {
        using var r = new BinaryReader(new MemoryStream(File.ReadAllBytes(archivo)));
        if (r.ReadInt32() != 0x314F5241)
            throw new Exception("Aros.bin is not valid");
        var f = new (int, Mesh)[r.ReadInt32()];
        for (int i = 0; i < f.Length; i++)
        {
            int h = r.ReadInt32(), nv = r.ReadInt32(), ni = r.ReadInt32();
            var m = new Mesh { name = "AroDeLuz", hideFlags = HideFlags.DontUnloadUnusedAsset };
            m.vertices = Leer<Vector3>(r, nv);
            m.normals = Leer<Vector3>(r, nv);
            m.SetTriangles((Il2CppStructArray<int>)Array.ConvertAll(Leer<ushort>(r, ni), x => (int)x), 0);
            m.RecalculateBounds();
            f[i] = (h, m);
        }
        return f;
    }

    internal void Poner(byte c)
    {
        if (c >= Colores.Length) c = 0;
        Puesto = c;
        if (_r.Length == 0) return;
        if (c > 0 && (_mats[c] == null || _mats[c].shader == null))
        {
            var m = _mats[c] = new Material(Shader.Find("HDRP/Lit")) { name = "AroDeLuz", hideFlags = HideFlags.DontUnloadUnusedAsset };
            var b = Colores[c].Color;
            m.SetColor("_BaseColor", new Color(b.r * .3f, b.g * .3f, b.b * .3f));
            m.SetFloat("_Smoothness", .6f);
            m.SetFloat("_Metallic", 0f);
            m.SetFloat("_EmissiveExposureWeight", 0f);
            m.SetColor(PLuz, b * Fuerza);
            try { HDMaterial.ValidateMaterial(m); } catch { }
        }
        foreach (var r in _r)
        {
            if (r == null)
                continue;
            if (c > 0)
                r.sharedMaterial = _mats[c];
            if (r.gameObject.activeSelf != c > 0)
                r.gameObject.SetActive(c > 0);
        }
    }

    /// <summary>Solo el arcoíris cambia: un color por cuadro para todos los que lo lleven.</summary>
    internal void Paso()
    {
        if (Puesto != Arcoiris || _cuadro == Time.frameCount || _r.Length == 0) return;
        _cuadro = Time.frameCount;
        _mats[Arcoiris].SetColor(PLuz, UnityEngine.Color.HSVToRGB(Time.time * .12f % 1f, .85f, 1f).linear * Fuerza);
    }
}
