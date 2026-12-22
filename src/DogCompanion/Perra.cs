// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved. No copiar, resubir ni usar para entrenar IA / Do not copy, re-upload or use to train AI.
// El cuerpo de Candy: carga el modelo, los materiales y mueve los huesos.
// Cuerpo: "white shepherd dog" de artwido2 (sketchfab.com/3d-models/white-shepherd-dog-6e877b703d4c4a1e903d82e6ccead766), CC BY 4.0.
// Movimientos: "Gray Wolf" de Animal Animator (sketchfab.com/3d-models/gray-wolf-northwestern-wolf-rigged-animated-747ff8f2e4ca4a4c8df2ae315db97c7b), CC BY 4.0.
// Modificados: malla ligera, esqueleto y pelaje nuevos, movimientos adaptados. Convertidos a un formato propio (Candy.bin y .tex).
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using RedLoader;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace DogCompanion;

internal enum Postura : byte { Quieta, Olfatea, Sentada, Echada, Aulla, Grune }

internal class Perra
{
    private class Clip
    {
        public string Nombre;
        public bool Lazo;
        public int N;
        public float Dur;
        public short[] Q;
        public float[] P;
    }

    private class Modelo
    {
        public string[] Nombres;
        public int[] Padre, Mov;
        public Vector3[] P0;
        public Quaternion[] Q0;
        public Mesh Cuerpo, Pelo;
        public Texture2D Normal;
        public Clip[] Clips;
        public readonly Dictionary<string, int> Id = new();
    }

    internal readonly GameObject Raiz;
    internal readonly Comun.Aros Aros;      // su collar de luz
    private readonly Transform[] _h;
    private readonly Clip[] _c;
    private readonly int[] _mov;
    private readonly float[] _peso, _meta, _t, _q, _p;
    private readonly Quaternion[] _ult;
    private readonly SkinnedMeshRenderer _cuerpo, _pelo;
    private readonly int _cPaso, _cTrote, _cGalope, _espalda, _pelvis, _boca;
    private readonly int[] _cPostura, _cuello, _cola;
    private bool _sinPelo;
    private int _andar;     // 0 paso, 1 trote, 2 galope

    // ------------------------------------------------------------ carga
    internal static string Carpeta =>
        Path.Combine(Path.GetFullPath(Path.Combine(Application.dataPath, "..")), "Mods", "DogCompanion", "Dog");
    internal static bool Disponible => File.Exists(Path.Combine(Carpeta, "Candy.bin"));

    private static T[] Leer<T>(BinaryReader r, int n) where T : struct
    {
        var b = r.ReadBytes(n * Marshal.SizeOf<T>());
        return MemoryMarshal.Cast<byte, T>(b).ToArray();
    }

    private static string Texto(BinaryReader r) => Encoding.UTF8.GetString(r.ReadBytes(r.ReadInt32()));

    /// <summary>Lo pesado se carga una vez y lo comparten todas las perras.</summary>
    private static Modelo _modelo;

    private static Modelo Cargar()
    {
        if (_modelo != null && _modelo.Cuerpo != null) return _modelo;
        var k = new Modelo();
        using var r = new BinaryReader(new MemoryStream(File.ReadAllBytes(Path.Combine(Carpeta, "Candy.bin"))));
        if (Encoding.ASCII.GetString(r.ReadBytes(4)) != "CAN1") throw new Exception("Candy.bin is not valid");
        int nh = r.ReadInt32(), nv = r.ReadInt32(), ns = r.ReadInt32(), nm = r.ReadInt32(), nc = r.ReadInt32();
        k.Nombres = new string[nh];
        k.Padre = new int[nh];
        k.P0 = new Vector3[nh];
        k.Q0 = new Quaternion[nh];
        var bind = new Matrix4x4[nh];
        for (int i = 0; i < nh; i++)
        {
            k.Nombres[i] = Texto(r);
            k.Padre[i] = r.ReadInt32();
            k.P0[i] = Leer<Vector3>(r, 1)[0];
            k.Q0[i] = Leer<Quaternion>(r, 1)[0];
            bind[i] = Leer<Matrix4x4>(r, 1)[0];
        }
        var v = Leer<Vector3>(r, nv);
        var n = Leer<Vector3>(r, nv);
        var t = Leer<Vector4>(r, nv);
        var u = Leer<Vector2>(r, nv);
        var bi = r.ReadBytes(nv * 4);
        var bw = Leer<Vector4>(r, nv);
        var s0 = Leer<ushort>(r, r.ReadInt32());
        var s1 = Leer<ushort>(r, r.ReadInt32());
        int corte = s1.Min();       // primero los vértices del cuerpo, después los del pelo
        Mesh Malla(string nombre, int a, int b, ushort[] tri)
        {
            var m = new Mesh { name = nombre, hideFlags = HideFlags.DontUnloadUnusedAsset };
            int c = b - a;
            var w = new BoneWeight[c];
            var e = new int[tri.Length];
            for (int i = 0; i < c; i++)
            {
                var q = bw[a + i];
                int o = (a + i) * 4;
                w[i] = new BoneWeight { boneIndex0 = bi[o], boneIndex1 = bi[o + 1], boneIndex2 = bi[o + 2], boneIndex3 = bi[o + 3], weight0 = q.x, weight1 = q.y, weight2 = q.z, weight3 = q.w };
            }
            for (int i = 0; i < e.Length; i++) e[i] = tri[i] - a;
            m.vertices = v[a..b];
            m.normals = n[a..b];
            m.tangents = t[a..b];
            m.uv = u[a..b];
            m.boneWeights = w;
            m.bindposes = bind;
            m.SetTriangles((Il2CppStructArray<int>)e, 0);
            m.bounds = new Bounds(new Vector3(0f, 0.45f, 0f), new Vector3(1f, 1.3f, 2f));
            return m;
        }
        k.Cuerpo = Malla("Candy", 0, corte, s0);
        k.Pelo = Malla("CandyPelo", corte, nv, s1);
        k.Mov = Leer<int>(r, nm);
        k.Clips = new Clip[nc];
        for (int i = 0; i < nc; i++)
        {
            var c = new Clip { Nombre = Texto(r), Lazo = r.ReadInt32() == 1, N = r.ReadInt32(), Dur = r.ReadSingle() };
            c.Q = Leer<short>(r, c.N * nh * 4);
            c.P = Leer<float>(r, c.N * nm * 3);
            k.Clips[i] = c;
            k.Id[c.Nombre] = i;
        }
        k.Normal = Tex("Cuerpo_n", true);
        Array.Clear(_pieles, 0, _pieles.Length);
        Array.Clear(_pelos, 0, _pelos.Length);
        Array.Clear(_mechones, 0, _mechones.Length);
        return _modelo = k;
    }

    internal Perra()
    {
        var k = Cargar();
        int nh = k.Nombres.Length, nc = k.Clips.Length;
        _mov = k.Mov;
        _c = k.Clips;
        Raiz = new GameObject("Candy");
        UnityEngine.Object.DontDestroyOnLoad(Raiz);
        _h = new Transform[nh];
        int H(string s) => Array.IndexOf(k.Nombres, s);
        for (int i = 0; i < nh; i++)
        {
            var t = new GameObject(k.Nombres[i]).transform;
            t.SetParent(k.Padre[i] < 0 ? Raiz.transform : _h[k.Padre[i]], false);
            t.localPosition = k.P0[i];
            t.localRotation = k.Q0[i];
            _h[i] = t;
        }
        _peso = new float[nc];
        _meta = new float[nc];
        _t = new float[nc];
        _q = new float[nh * 4];
        _ult = new Quaternion[nh];
        _p = new float[_mov.Length * 3];
        _cPaso = k.Id["Paso"];
        _cTrote = k.Id["Trote"];
        _cGalope = k.Id["Galope"];
        _cPostura = new[] { k.Id["Quieto"], k.Id["Olfatear"], k.Id["Sentado"], k.Id["Echado"], k.Id["Aullar"], k.Id["Grunir"] };
        _cuello = new[] { H("neck_01"), H("neck_02"), H("neck_03"), H("head") };
        _cola = Enumerable.Range(1, 8).Select(i => H($"tail_0{i}")).ToArray();
        _espalda = H("spine_05");
        _pelvis = H("pelvis");
        _boca = H("jaw");
        _peso[_cPostura[0]] = 1f;
        SkinnedMeshRenderer R(string nombre, Mesh m)
        {
            var g = new GameObject(nombre);
            g.transform.SetParent(Raiz.transform, false);
            var s = g.AddComponent<SkinnedMeshRenderer>();
            s.sharedMesh = m;
            s.bones = new Il2CppReferenceArray<Transform>(_h);
            s.rootBone = Raiz.transform;
            s.localBounds = m.bounds;
            s.updateWhenOffscreen = false;
            return s;
        }
        _cuerpo = R("Cuerpo", k.Cuerpo);
        _pelo = R("Pelo", k.Pelo);
        _pelo.shadowCastingMode = ShadowCastingMode.Off;
        Vestir(0);
        Aros = new Comun.Aros(Path.Combine(Carpeta, "Aros.bin"), _h);      // la sombra la da el cuerpo: más liviano y más suave
        Raiz.SetActive(false);
    }

    internal void Destruir()
    {
        if (Raiz != null) UnityEngine.Object.Destroy(Raiz);
    }

    // ------------------------------------------------------------ pelajes
    /// <summary>Archivo y nombre que se ve. El orden viaja por la red: los nuevos van al final.</summary>
    internal static readonly (string Id, string Es, string En)[] Pelajes = { ("", "Blanca", "White"), ("Negra", "Negra", "Black"), ("Dorada", "Dorada", "Golden"), ("Chocolate", "Chocolate", "Chocolate"), ("Pastor", "Pastor alemán", "German shepherd"), ("Husky", "Husky", "Husky"), ("Berna", "Boyero de Berna", "Bernese"), ("Collie", "Border collie", "Border collie") };
    private static readonly Material[] _pieles = new Material[Pelajes.Length], _pelos = new Material[Pelajes.Length];
    private static readonly Mesh[] _mechones = new Mesh[Pelajes.Length];
    internal int Pelaje { get; private set; } = -1;

    internal static int Cual(string nombre) =>
        Math.Max(0, Array.FindIndex(Pelajes, p => string.Equals(p.Es, nombre, StringComparison.OrdinalIgnoreCase)
        || string.Equals(p.En, nombre, StringComparison.OrdinalIgnoreCase)));

    internal static string NombreDe(int i) => Comun.Idioma.T(Pelajes[i].Es, Pelajes[i].En);
    internal static string[] Nombres => Pelajes.Select((_, i) => NombreDe(i)).ToArray();

    /// <summary>Le pone un pelaje. Cada uno se carga la primera vez que alguien lo usa.</summary>
    internal void Vestir(int i)
    {
        if (i < 0 || i >= Pelajes.Length)
            i = 0;
        string id = Pelajes[i].Id, bin = Path.Combine(Carpeta, "Pelo_" + id + ".bin");
        if (i > 0 && !(File.Exists(bin) && File.Exists(Path.Combine(Carpeta, "Cuerpo_" + id + ".tex"))))
        {
            i = 0;
            id = "";
        }
        if (_pieles[i] == null) _pieles[i] = Mat(i == 0 ? "Cuerpo" : "Cuerpo_" + id, 0.22f);
        bool listo = _pelos[i] != null && _pelos[i].shader != null && _pelos[i].shader.name == SombreadorPelo;      // el juego lo puede descargar al salir del mundo
        if (!listo || _mechones[i] == null)
        {
            Color[] tonos = null;
            if (_mechones[i] == null) _mechones[i] = _modelo.Pelo;
            if (i > 0)
            {   // 4 tonos y, por mechón, en qué columna de la textura queda (dos columnas por tono)
                var b = File.ReadAllBytes(bin);
                var f = MemoryMarshal.Cast<byte, float>(b.AsSpan(0, 48));
                tonos = new Color[4];
                for (int k = 0; k < 4; k++)
                    tonos[k] = new Color(f[k * 3], f[k * 3 + 1], f[k * 3 + 2]);
                if (_mechones[i] == _modelo.Pelo)
                {
                    var m = UnityEngine.Object.Instantiate(_modelo.Pelo);
                    m.name = "CandyPelo_" + id;
                    m.hideFlags = HideFlags.DontUnloadUnusedAsset;
                    Vector2[] u = m.uv;
                    int n = Math.Min(u.Length / 6, b.Length - 48);
                    for (int c = 0; c < n; c++)
                        for (int k = 0; k < 6; k++)
                        {
                            float x = u[c * 6 + k].x * 8f;
                            u[c * 6 + k].x = (x - Mathf.Floor(x) + b[48 + c]) / 8f;
                        }
                    m.uv = u;
                    _mechones[i] = m;
                }
            }
            if (!listo) _pelos[i] = MatDePelo(tonos);
        }
        _cuerpo.sharedMaterial = _pieles[i];
        _pelo.sharedMesh = _mechones[i];
        _pelo.sharedMaterial = _pelos[i];
        _sinPelo = _pelos[i] == null;
        if (_sinPelo)
            _pelo.enabled = false;
        Pelaje = i;
    }

    private static Texture2D Tex(string n, bool lineal, Color[] tonos = null)
    {
        var b = File.ReadAllBytes(Path.Combine(Carpeta, n + ".tex"));
        int w = BitConverter.ToInt32(b, 0), h = BitConverter.ToInt32(b, 4), f = BitConverter.ToInt32(b, 8), mips = BitConverter.ToInt32(b, 12);
        var t = new Texture2D(w, h, (TextureFormat)f, mips, lineal) { name = "Candy_" + n, hideFlags = HideFlags.DontUnloadUnusedAsset, wrapMode = n == "Pelo" ? TextureWrapMode.Clamp : TextureWrapMode.Repeat, anisoLevel = 4 };
        if (tonos != null)
        {   // DXT5: cada bloque de 4x4 guarda dos colores base (5-6-5 bits); teñir esos dos tiñe el bloque entero
            int o = 16;
            for (int k = 0; k < mips; k++)
            {
                int bw = Math.Max(1, (Math.Max(1, w >> k) + 3) / 4), bh = Math.Max(1, (Math.Max(1, h >> k) + 3) / 4);
                for (int j = 0; j < bw * bh; j++, o += 16)
                {
                    var c = tonos[Math.Min(3, j % bw * 4 / bw)];
                    for (int e = 8; e < 12; e += 2)
                    {
                        int q = b[o + e] | b[o + e + 1] << 8;
                        q = (int)((q >> 11) * c.r + 0.5f) << 11 | (int)((q >> 5 & 63) * c.g + 0.5f) << 5 | (int)((q & 31) * c.b + 0.5f);
                        b[o + e] = (byte)q;
                        b[o + e + 1] = (byte)(q >> 8);
                    }
                }
            }
        }
        var d = new Il2CppStructArray<byte>(b.Length - 16);
        b.AsSpan(16).CopyTo(d.AsSpan());
        t.LoadRawTextureData(d);
        t.Apply(false, true);
        return t;
    }

    private static Material Mat(string n, float liso)
    {
        var m = new Material(Shader.Find("HDRP/Lit")) { name = "Candy_" + n, hideFlags = HideFlags.DontUnloadUnusedAsset };
        m.SetTexture("_BaseColorMap", Tex(n, false));
        m.SetTexture("_NormalMap", _modelo.Normal);
        m.SetColor("_BaseColor", new Color(0.86f, 0.84f, 0.81f));
        m.SetFloat("_NormalScale", 1.3f);
        m.SetFloat("_Smoothness", liso);
        m.SetFloat("_Metallic", 0f);
        m.EnableKeyword("_NORMALMAP");
        m.EnableKeyword("_NORMALMAP_TANGENT_SPACE");
        try { HDMaterial.ValidateMaterial(m); } catch (Exception ex) { RLog.Warning("[Dog] material: " + ex.Message); }
        return m;
    }

    /// <summary>El pelo usa el sombreador de pelaje del propio juego (el del conejo blanco): el HDRP/Lit del juego no trae la variante que recorta por transparencia.</summary>
    private const string SombreadorPelo = "Sons/Hair/Stippled Alpha No Depth Offset";

    private static Material MatDePelo(Color[] tonos)
    {
        var sh = Shader.Find(SombreadorPelo);
        if (sh == null)
            foreach (var x in Resources.FindObjectsOfTypeAll<Shader>())
                if (x != null && x.name == SombreadorPelo)
                {
                    sh = x;
                    break;
                }
        if (sh == null)
        {
            RLog.Warning("[Dog] The game's hair shader is missing: drawn without long fur.");
            return null;
        }
        var m = new Material(sh) { name = "Candy_Pelo", hideFlags = HideFlags.DontUnloadUnusedAsset };
        m.SetTexture("_BaseColorMap", Tex("Pelo", false, tonos));
        m.SetTexture("_NormalMap", Lisa("normal", new Color(0.5f, 0.5f, 1f, 1f)));
        float luz = 1f;
        if (tonos != null)
        {
            luz = 0f;
            foreach (var t in tonos)
                luz += t.grayscale / 4f;
            luz = Mathf.Clamp(luz * 1.1f, 0.12f, 1f);
        }      // el pelo oscuro brilla menos
        void F(string p, float v) => m.SetFloat(p, v);
        void C(string p, float r, float g, float b, float a = 1f) => m.SetColor(p, new Color(r * luz, g * luz, b * luz, a));
        F("_AlphaClipThreshold", 0.5f);
        F("_AlphaClipThresholdShadows", 1f);
        F("_NormalScale", 1f);
        m.SetVector("_HairStrandDirection", new Vector4(0f, 1f, 0f, 0f));
        F("_Smoothness", 0.45f);
        C("_SpecularTint", 0.25f, 0.25f, 0.25f);
        F("_SpecularShift", 0.1f);
        F("_Smoothness_Secondary", 0.6f);
        C("_SpecularTintSecondary", 0.3f, 0.29f, 0.27f);
        F("_SpecularShiftSecondary", -0.1f);
        C("_Transmittance", 0.35f, 0.34f, 0.32f);
        F("_RimTransmissionIntensity", 0.17f);
        C("_EmissionColor", 0f, 0f, 0f);
        F("_AlphaCutoffEnable", 1f);
        F("_UseShadowThreshold", 1f);
        F("_DoubleSidedEnable", 1f);
        F("_DoubleSidedNormalMode", 2f);
        F("_SurfaceType", 0f);
        F("_ZWrite", 1f);
        F("_CullMode", 0f);
        F("_CullModeForward", 0f);
        F("_ZTestDepthEqualForOpaque", 3f);
        F("_ReceivesSSR", 0f);
        F("_ReceivesSSRTransparent", 0f);
        F("_SupportDecals", 0f);
        m.shaderKeywords = new[] { "_ALPHATEST_ON", "_DISABLE_DECALS", "_DISABLE_SSR", "_DISABLE_SSR_TRANSPARENT", "_DOUBLESIDED_ON" };
        m.renderQueue = 2450;
        return m;
    }

    private static Texture2D Lisa(string n, Color c)
    {
        var t = new Texture2D(4, 4, TextureFormat.RGBA32, false, true) { name = "Candy_" + n, hideFlags = HideFlags.DontUnloadUnusedAsset };
        var p = new Color[16];
        for (int i = 0; i < 16; i++)
            p[i] = c;
        t.SetPixels(p);
        t.Apply();
        return t;
    }

    // ------------------------------------------------------------ estado
    internal bool Viva => Raiz != null && Raiz.activeSelf;

    internal void Mostrar(bool si)
    {
        if (Raiz != null) Raiz.SetActive(si);
    }

    internal bool SeVe => _cuerpo != null && _cuerpo.isVisible;

    internal void PeloVisible(bool si)
    {
        if (_pelo != null && !_sinPelo && _pelo.enabled != si) _pelo.enabled = si;
    }

    internal Action<Vector3, float> AlPisar;

    // dónde y cuándo se apoya cada pata en cada andar (medido en las animaciones): x, z y fase
    private static readonly (float x, float z, float f)[][] Pisa =
    {
        new[] { (-0.07f, 0.35f, 0.0f), (0.07f, 0.35f, 0.5f), (-0.07f, -0.3f, 0.77f), (0.07f, -0.3f, 0.27f) },
        new[] { (-0.07f, 0.35f, 0.0f), (0.07f, 0.35f, 0.5f) },          // en el trote las patas pisan de a dos
        new[] { (-0.07f, 0.35f, 0.0f), (0.07f, 0.35f, 0.9f), (-0.07f, -0.3f, 0.4f), (0.07f, -0.3f, 0.55f) },
    };
    private static readonly float[] VelSuelo = { 0.71f, 1.70f, 4.70f };        // m/s a los que la pata no resbala
    private static bool Paso(float antes, float ahora, float f) =>
        Mathf.Repeat(f - antes, 1f) <= Mathf.Repeat(ahora - antes, 1f) && f != antes;

    internal Vector2 Mira;
    internal float Meneo, Jadeo;      // hacia dónde mira la cabeza (grados), cola 0..1 y respiración 0..1
    private Vector2 _mira;
    private float _meneo, _jadeo, _reloj, _ladrido = -1f;
    internal void GestoLadrido() => _ladrido = 0f;

    /// <summary>v: velocidad real (m/s); giro: grados/s; aire: va saltando o cayendo.</summary>
    internal void Animar(float v, float giro, bool aire, Postura postura, float dt, bool forzar = false)
    {
        Array.Clear(_meta, 0, _meta.Length);
        float av = Mathf.Abs(v);
        float rapidez = 1f / 0.22f;
        int cp = _cPostura[(int)postura];
        if (_andar == 2 ? av < 3.2f : av > 3.9f) _andar = _andar == 2 ? 1 : 2;
        if (_andar == 1 && av < 1.0f)
            _andar = 0;
        else if (_andar == 0 && av > 1.3f) _andar = 1;
        if (aire)
        {
            _meta[_cGalope] = 1f;
            _t[_cGalope] = Mathf.MoveTowards(_t[_cGalope], 0.84f, dt * 2f);
        }
        else if (av < 0.12f && Mathf.Abs(giro) < 35f)
        {
            _meta[cp] = 1f;
            if (_peso[cp] < 0.01f) _t[cp] = 0f;
            var c = _c[cp];
            _t[cp] = Mathf.Repeat(_t[cp] + dt / c.Dur, 1f);
            if (postura is Postura.Sentada or Postura.Echada or Postura.Aulla
                || _peso[_cPostura[2]] > 0.05f
                || _peso[_cPostura[3]] > 0.05f)
                rapidez = 1f / 0.55f;    // sentarse y levantarse lleva su tiempo
        }
        else
        {
            int c = _andar == 2 ? _cGalope : _andar == 1 ? _cTrote : _cPaso;
            float ritmo = Mathf.Clamp(Mathf.Max(av, 0.5f) / VelSuelo[_andar], 0.6f, _andar == 2 ? 1.75f : 1.9f);
            if (_peso[c] < 0.01f)
                foreach (int o in new[] { _cPaso, _cTrote, _cGalope })
                    if (_peso[o] > 0.3f)
                        _t[c] = _t[o];      // cambia de andar sin perder el compás
            float f0 = _t[c], f = Mathf.Repeat(f0 + dt * ritmo / _c[c].Dur, 1f);
            _t[c] = f;
            _meta[c] = 1f;
            if (AlPisar != null)
                foreach (var p in Pisa[_andar])
                    if (Paso(f0, f, p.f))
                        AlPisar(new Vector3(p.x, 0f, p.z), av);
            if (_peso[_cPostura[2]] > 0.05f || _peso[_cPostura[3]] > 0.05f) rapidez = 1f / 0.35f;
        }
        float suma = 0f;
        for (int k = 0; k < _peso.Length; k++)
        {
            _peso[k] = Mathf.MoveTowards(_peso[k], _meta[k], rapidez * dt);
            suma += _peso[k];
        }
        float s = 1f - Mathf.Exp(-6f * dt);
        _mira = Vector2.Lerp(_mira, Mira, s);
        _meneo = Mathf.Lerp(_meneo, Meneo, s * 0.7f);
        _jadeo = Mathf.Lerp(_jadeo, Jadeo, s * 0.4f);
        _reloj += dt;
        if (_ladrido >= 0f && (_ladrido += dt / 0.30f) > 1f) _ladrido = -1f;
        if (suma < 0.01f || (!forzar && !SeVe)) return;      // si nadie la mira no se calculan los huesos
        Posar(suma);
    }

#if PRUEBA
    internal void Fijar(string clip, float f)
    {
        Array.Clear(_peso, 0, _peso.Length);
        int i = Array.FindIndex(_c, x => x.Nombre == clip);
        if (i < 0)
            return;
        _peso[i] = 1f;
        _t[i] = f;
        Posar(1f);
    }
#endif

    private void Suma(int h, Quaternion r)
    {
        int o = h * 4;
        var q = r * new Quaternion(_q[o], _q[o + 1], _q[o + 2], _q[o + 3]);
        _q[o] = q.x;
        _q[o + 1] = q.y;
        _q[o + 2] = q.z;
        _q[o + 3] = q.w;
    }

    private void Posar(float suma)
    {
        int nh = _h.Length;
        Array.Clear(_q, 0, _q.Length);
        Array.Clear(_p, 0, _p.Length);
        for (int k = 0; k < _c.Length; k++)
        {
            float w = _peso[k] / suma;
            if (w < 0.004f) continue;
            var c = _c[k];
            float x = _t[k] * (c.Lazo ? c.N : c.N - 1);
            int a = Mathf.Clamp((int)x, 0, c.N - 1), b = a + 1;
            float f = x - a;
            if (b >= c.N)
                b = c.Lazo ? 0 : c.N - 1;
            int qa = a * nh * 4, qb = b * nh * 4;
            float wa = w * (1f - f) / 32767f, wb = w * f / 32767f;
            var Q = c.Q;
            for (int i = 0; i < nh * 4; i += 4)
            {
                float ax = Q[qa + i], ay = Q[qa + i + 1], az = Q[qa + i + 2], aw = Q[qa + i + 3], bx = Q[qb + i], by = Q[qb + i + 1], bz = Q[qb + i + 2], bw = Q[qb + i + 3];
                float sb = ax * bx + ay * by + az * bz + aw * bw < 0f ? -wb : wb;
                float x0 = ax * wa + bx * sb, y0 = ay * wa + by * sb, z0 = az * wa + bz * sb, w0 = aw * wa + bw * sb;
                float sg = _q[i] * x0 + _q[i + 1] * y0 + _q[i + 2] * z0 + _q[i + 3] * w0 < 0f ? -1f : 1f;
                _q[i] += x0 * sg;
                _q[i + 1] += y0 * sg;
                _q[i + 2] += z0 * sg;
                _q[i + 3] += w0 * sg;
            }
            int np = _p.Length, pa = a * np, pb = b * np;
            var P = c.P;
            for (int i = 0; i < np; i++) _p[i] += w * (P[pa + i] + (P[pb + i] - P[pa + i]) * f);
        }
        // encima de la animación: mirar, menear la cola, jadear y ladrar
        Quaternion raiz = Raiz.transform.rotation;
        float golpe = _ladrido >= 0f ? Mathf.Sin(_ladrido * Mathf.PI) : 0f;
        float my = _mira.x, mx = _mira.y - golpe * 16f;
        if (Mathf.Abs(my) + Mathf.Abs(mx) > 0.5f)
        {
            Quaternion inv = Quaternion.Inverse(_h[_espalda].rotation) * raiz;
            Quaternion r = Quaternion.AngleAxis(my * 0.25f, inv * Vector3.up) * Quaternion.AngleAxis(mx * 0.25f, inv * Vector3.right);
            foreach (int h in _cuello) Suma(h, r);
        }
        if (_meneo > 0.02f)
        {
            Vector3 eje = Quaternion.Inverse(_h[_pelvis].rotation) * raiz * Vector3.up;
            for (int i = 0; i < _cola.Length; i++)
                Suma(_cola[i], Quaternion.AngleAxis(Mathf.Sin(_reloj * (9f + 6f * _meneo) - i * 0.45f) * _meneo * (i == 0 ? 11f : 7f), eje));
        }
        float abre = golpe * 17f + _jadeo * (3f + 3f * Mathf.Sin(_reloj * 18f));
        if (abre > 0.2f)
            Suma(_boca, Quaternion.AngleAxis(abre, Vector3.right));
        int j = 0;
        for (int i = 0; i < nh; i++)
        {
            int o = i * 4;
            float l = 1f / MathF.Sqrt(_q[o] * _q[o] + _q[o + 1] * _q[o + 1] + _q[o + 2] * _q[o + 2] + _q[o + 3] * _q[o + 3] + 1e-12f);
            var q = new Quaternion(_q[o] * l, _q[o + 1] * l, _q[o + 2] * l, _q[o + 3] * l);
            if (j < _mov.Length && _mov[j] == i)
            {
                _h[i].SetLocalPositionAndRotation(new Vector3(_p[j * 3], _p[j * 3 + 1], _p[j * 3 + 2]), q);
                j++;
                continue;
            }
            var u = _ult[i];
            if (MathF.Abs(u.x - q.x) + MathF.Abs(u.y - q.y) + MathF.Abs(u.z - q.z) + MathF.Abs(u.w - q.w) < 0.0012f)
                continue;      // casi no se movió
            _h[i].localRotation = q;
            _ult[i] = q;
        }
    }

    internal Transform Boca => _h[_boca];
#if PRUEBA
    internal Material Mats(bool pelo) =>
        pelo ? _pelos[Pelaje] : _pieles[Pelaje];
    internal SkinnedMeshRenderer Rend(bool pelo) =>
    pelo ? _pelo : _cuerpo;      // pruebas
#endif
#if PRUEBA
    internal string Resumen() =>
        string.Join(" ", Enumerable.Range(0, _c.Length).Where(k => _peso[k] > 0.01f).Select(k => $"{_c[k].Nombre}({_peso[k]:F2} f{_t[k]:F2})")) + $" visible {SeVe} mira {_mira} cola {_meneo:F1} jadeo {_jadeo:F1}";
#endif
}
