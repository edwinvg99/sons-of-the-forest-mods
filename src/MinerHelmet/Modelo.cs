// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved. No copiar, resubir ni usar para entrenar IA / Do not copy, re-upload or use to train AI.
// El modelo: malla y texturas que se cargan una sola vez, y las comparten los cascos de todos los jugadores.
using System;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using RedLoader;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace MinerHelmet;

internal static class Modelo
{
    private static Mesh _malla;
    private static Material _cuerpo, _apagada;
    private static readonly Material[] _encendida = new Material[Luz.Tonos.Length];
    /// <summary>Centro del vidrio, en el espacio del casco: de ahí sale la luz de los demás jugadores.</summary>
    internal static Vector3 Lente;
    private static string Carpeta =>
        Path.Combine(Path.GetFullPath(Path.Combine(Application.dataPath, "..")), "Mods", "MinerHelmet", "Helmet");

    private static T[] Leer<T>(BinaryReader r, int n) where T : struct =>
        MemoryMarshal.Cast<byte, T>(r.ReadBytes(n * Marshal.SizeOf<T>())).ToArray();

    internal static Mesh Malla()
    {
        if (_malla != null) return _malla;
        using var r = new BinaryReader(new MemoryStream(File.ReadAllBytes(Path.Combine(Carpeta, "Casco.bin"))));
        if (r.ReadInt32() != 0x31534143)
            throw new Exception("Casco.bin is not valid");
        int nv = r.ReadInt32(), n0 = r.ReadInt32(), n1 = r.ReadInt32();
        Lente = Leer<Vector3>(r, 1)[0];
        var m = new Mesh { name = "MinerHelmet", hideFlags = HideFlags.DontUnloadUnusedAsset };
        m.vertices = Leer<Vector3>(r, nv);
        m.normals = Leer<Vector3>(r, nv);
        m.tangents = Leer<Vector4>(r, nv);
        m.uv = Leer<Vector2>(r, nv);
        m.subMeshCount = 2;
        m.SetTriangles((Il2CppStructArray<int>)Array.ConvertAll(Leer<ushort>(r, n0), x => (int)x), 0);
        m.SetTriangles((Il2CppStructArray<int>)Array.ConvertAll(Leer<ushort>(r, n1), x => (int)x), 1);
        m.RecalculateBounds();
        return _malla = m;
    }

    private static Texture2D Tex(string n, bool lineal)
    {
        var b = File.ReadAllBytes(Path.Combine(Carpeta, n + ".tex"));
        int w = BitConverter.ToInt32(b, 0), h = BitConverter.ToInt32(b, 4), f = BitConverter.ToInt32(b, 8), mips = BitConverter.ToInt32(b, 12);
        var t = new Texture2D(w, h, (TextureFormat)f, mips, lineal) { name = "MinerHelmet_" + n, hideFlags = HideFlags.DontUnloadUnusedAsset, anisoLevel = 4 };
        var d = new Il2CppStructArray<byte>(b.Length - 16);
        b.AsSpan(16).CopyTo(d.AsSpan());
        t.LoadRawTextureData(d);
        t.Apply(false, true);
        return t;
    }

    private static Texture2D _color, _relieve, _mascara;

    private static Material Nuevo(string n)
    {
        if (_color == null)
        {
            _color = Tex("Color", false);
            _relieve = Tex("Relieve", true);
            _mascara = Tex("Mascara", true);
        }
        var m = new Material(Shader.Find("HDRP/Lit")) { name = "MinerHelmet_" + n, hideFlags = HideFlags.DontUnloadUnusedAsset };
        m.SetTexture("_BaseColorMap", _color);
        m.SetTexture("_NormalMap", _relieve);
        m.SetTexture("_MaskMap", _mascara);
        m.SetColor("_BaseColor", Color.white);
        m.SetFloat("_NormalScale", 1f);
        m.SetFloat("_SmoothnessRemapMin", 0f);
        m.SetFloat("_SmoothnessRemapMax", .8f);
        m.SetFloat("_MetallicRemapMin", 0f);
        m.SetFloat("_MetallicRemapMax", 1f);
        m.SetFloat("_AORemapMin", 0f);
        m.SetFloat("_AORemapMax", 1f);
        m.EnableKeyword("_NORMALMAP");
        m.EnableKeyword("_NORMALMAP_TANGENT_SPACE");
        m.EnableKeyword("_MASKMAP");
        return m;
    }

    private static Material Listo(Material m)
    {
        try
        {
            HDMaterial.ValidateMaterial(m);
        }
        catch (Exception ex)
        {
            RLog.Warning("[MinerHelmet] material: " + ex.Message);
        }
        return m;
    }

    /// <summary>El casco y el vidrio. El vidrio cambia de material cuando la lámpara está encendida.</summary>
    internal static Il2CppReferenceArray<Material> Materiales(bool encendida, int tono)
    {
        if (_cuerpo == null) _cuerpo = Listo(Nuevo("Casco"));
        Material v;
        if (!encendida)
        {
            if (_apagada == null) _apagada = Listo(Nuevo("Vidrio"));
            v = _apagada;
        }
        else
        {
            if (_encendida[tono] == null)
            {
                v = Nuevo("VidrioEncendido");
                v.SetFloat("_EmissiveExposureWeight", 0f);
                v.SetColor("_EmissiveColor", Luz.Tonos[tono].Color * 3f);
                _encendida[tono] = Listo(v);
            }
            v = _encendida[tono];
        }
        return new Il2CppReferenceArray<Material>(new[] { _cuerpo, v });
    }
}

/// <summary>Un casco puesto en la cabeza de alguien.</summary>
internal sealed class Casco
{
    // Dónde queda sobre el hueso de la cabeza (el esqueleto es el mismo para todos).
    internal static Vector3 Lugar = new(0f, .13f, .03f), Giro = Vector3.zero;
    internal static float Talla = 2.68f;      // el hueso viene a escala 0,4; con esta talla no asoma el pelo de ninguno de los 8 personajes
    private readonly GameObject _go;
    private readonly MeshRenderer _r;
    private bool _luz;
    private int _tono = -1;
    private readonly Luz _lampara;
    internal bool Vivo => _go != null;
    internal Transform T => _go.transform;
    internal Luz Lampara => _lampara;

    internal Casco(Transform cabeza, bool mio)
    {
        _go = new GameObject("MinerHelmet") { layer = cabeza.gameObject.layer };
        _go.transform.SetParent(cabeza, false);
        _go.AddComponent<MeshFilter>().sharedMesh = Modelo.Malla();
        // El propio no se ve en primera persona, solo su sombra: igual que hace el juego con la cabeza.
        _r = _go.AddComponent<MeshRenderer>();
        _r.shadowCastingMode = mio ? ShadowCastingMode.ShadowsOnly : ShadowCastingMode.On;
        Acomodar();
        _lampara = new Luz(mio);
    }

    internal void Acomodar()
    {
        var t = _go.transform;
        t.localPosition = Lugar;
        t.localRotation = Quaternion.Euler(Giro);
        t.localScale = Vector3.one * Talla;
    }

    internal void Poner(bool luz, int tono)
    {
        if (luz != _luz || tono != _tono)
        {
            _luz = luz;
            _tono = tono;
            _r.sharedMaterials = Modelo.Materiales(luz, tono);
        }
        _lampara.Encender(luz, tono);
    }

    internal void Quitar()
    {
        _lampara.Quitar();
        if (_go != null) UnityEngine.Object.Destroy(_go);
    }
}

/// <summary>La luz de la lámpara. Sin sombras: sale de tus ojos, así que casi no se verían, y son lo que cuesta FPS.</summary>
internal sealed class Luz
{
    internal static readonly (string Es, string En, Color Color)[] Tonos = { ("Cálida", "Warm", new(1f, .74f, .45f)), ("Neutra", "Neutral", new(1f, .92f, .80f)), ("Fría", "Cool", new(.80f, .90f, 1f)) };
    private readonly GameObject _go;
    private readonly HDAdditionalLightData _hd;
    private readonly Light _l;
    private readonly bool _mia;
    private Quaternion _mira;
    private float _fuerza = -1f, _alcance, _ancho;
    internal bool Encendida => _go != null && _go.activeSelf;

    internal Luz(bool mia)
    {
        _mia = mia;
        _go = new GameObject("MinerHelmet_Light");
        UnityEngine.Object.DontDestroyOnLoad(_go);
        _hd = GameObjectExtension.AddHDLight(_go, HDLightTypeAndShape.ConeSpot);
        _l = _go.GetComponent<Light>();
        _hd.EnableShadows(false);
        _hd.affectsVolumetric = false;
        _hd.fadeDistance = 90f;
        var z = Haz();
        if (z != null)
            _hd.SetCookie(z);
        _go.SetActive(false);
    }

    internal void Encender(bool si, int tono)
    {
        if (_go == null) return;
        if (si)
        {
            float f = _mia ? Config.Fuerza.Value : 100f, a = _mia ? Config.Alcance.Value : 30f, w = _mia ? Config.Apertura.Value : 80f;
            _hd.SetColor(Tonos[tono].Color);
            if (f != _fuerza || a != _alcance || w != _ancho)
            {
                _fuerza = f;
                _alcance = a;
                _ancho = w;
                _hd.SetRange(a);
                _hd.SetSpotAngle(w, 15f);
                _hd.SetIntensity(Base * f / 100f, LightUnit.Candela);
            }
        }
        if (_go.activeSelf != si)
        {
            _go.SetActive(si);
            _mira = Quaternion.identity;
        }
    }

    internal static float Base = 14000f;      // candelas: un poco más que la linterna fuerte del juego (11.600), porque el haz es más ancho y sale de detrás de la cabeza
    private static Texture _haz;
    private static bool _buscado;

    /// <summary>El dibujo del haz de las linternas del propio juego. Sin él la luz sale lisa, pero alumbra igual.</summary>
    private static Texture Haz()
    {
        if (_haz != null || _buscado) return _haz;
        _buscado = true;
        foreach (var x in Resources.FindObjectsOfTypeAll<Texture2D>())
            if (x != null && x.name == "TorchCookie")
                return _haz = x;
        return null;
    }

    internal void Repasar() => _fuerza = -1f;

    /// <summary>La mía sigue la mirada con un pequeñísimo retraso, como una lámpara de verdad; la de los demás, a su casco.</summary>
    internal void Seguir(Vector3 p, Quaternion q, float dt)
    {
        if (!Encendida)
            return;
        _mira = !_mia || _mira == Quaternion.identity || Quaternion.Angle(_mira, q) > 60f
        ? q
        : Quaternion.Slerp(_mira, q, 1f - Mathf.Exp(-28f * dt));
        _go.transform.SetPositionAndRotation(p, _mira);
    }

    internal void Quitar()
    {
        if (_go != null) UnityEngine.Object.Destroy(_go);
    }
#if PRUEBA
    internal string Datos =>
        $"{_l.type} {_l.intensity} {_hd.intensity} {_hd.lightUnit} rango {_l.range} áng {_l.spotAngle} sombras {_l.shadows} pos {_go.transform.position}";
#endif
}
