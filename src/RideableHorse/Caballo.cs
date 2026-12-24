// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved. No copiar, resubir ni usar para entrenar IA / Do not copy, re-upload or use to train AI.
// El caballo: carga el modelo, los materiales y mueve los huesos con sus propias animaciones.
// Modelo "Horse" de Henry S (sketchfab.com/3d-models/horse-a6f860e43e364619bccb174a1ac7d0c9), licencia CC BY 4.0.
// Convertido a un formato propio (Caballo.bin y .tex): no necesita Unity ni descargar nada.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using RedLoader;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

namespace RideableHorse;

internal class Caballo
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

    internal readonly GameObject Raiz;
    internal readonly Transform Lomo;
    internal readonly Comun.Aros Aros;      // collar y tobilleras de luz
    private readonly Transform[] _h;
    private readonly Clip[] _c;
    private readonly int[] _mov;
    private readonly float[] _peso, _meta, _t;
    private readonly float[] _q, _p;
    private readonly Quaternion[] _ult;
    private readonly SkinnedMeshRenderer _smr, _crin;
    private readonly CapsuleCollider _choque;
    private readonly Dictionary<string, int> _id;
    private int _ocio;
    private bool _galopa;
    internal string Info = "";

    // ------------------------------------------------------------ carga
    internal static string Carpeta =>
        Path.Combine(Path.GetFullPath(Path.Combine(Application.dataPath, "..")), "Mods", "RideableHorse", "Caballo");
    internal static bool Disponible => File.Exists(Path.Combine(Carpeta, "Caballo.bin"));

    private static T[] Leer<T>(BinaryReader r, int n) where T : struct
    {
        var b = r.ReadBytes(n * Marshal.SizeOf<T>());
        return MemoryMarshal.Cast<byte, T>(b).ToArray();
    }

    private static string Texto(BinaryReader r) => Encoding.UTF8.GetString(r.ReadBytes(r.ReadInt32()));

    /// <summary>Lo pesado (malla, texturas, animaciones) se carga una vez y lo comparten todos los caballos.</summary>
    private class Modelo
    {
        public string[] Nombres;
        public int[] Padre, Mov;
        public Vector3[] P0;
        public Quaternion[] Q0;
        public Mesh Malla, Crin, Arnes;
        public Material Silla, Cuero;
        public Vector3[] Punta;
        public int HuesoPunta;
        public Texture2D Normal;
        public Clip[] Clips;
        public readonly Dictionary<string, int> Id = new();
    }

    private static Modelo _modelo;

    private static Modelo Cargar()
    {
        if (_modelo != null && _modelo.Malla != null) return _modelo;
        var k = new Modelo();
        using var r = new BinaryReader(new MemoryStream(File.ReadAllBytes(Path.Combine(Carpeta, "Caballo.bin"))));
        if (Encoding.ASCII.GetString(r.ReadBytes(4)) != "CAB1") throw new Exception("Caballo.bin is not valid");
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
        var tg = Leer<Vector4>(r, nv);
        var u = Leer<Vector2>(r, nv);
        var bi = r.ReadBytes(nv * 4);
        var bw = Leer<Vector4>(r, nv);
        var tris = new ushort[ns][];
        for (int s = 0; s < ns; s++)
            tris[s] = Leer<ushort>(r, r.ReadInt32());
        // cada malla lleva solo sus vértices: el cuerpo con la silla por un lado, la crin y la cola por otro
        Mesh Armar(string nombre, params ushort[][] partes)
        {
            var nuevo = new int[nv];
            Array.Fill(nuevo, -1);
            var usa = new List<int>();
            foreach (var p in partes)
                foreach (var i in p)
                    if (nuevo[i] < 0)
                    {
                        nuevo[i] = usa.Count;
                        usa.Add(i);
                    }
            T[] Solo<T>(T[] a)
            {
                var b = new T[usa.Count];
                for (int i = 0; i < b.Length; i++)
                    b[i] = a[usa[i]];
                return b;
            }
            var pesos = new BoneWeight[usa.Count];
            for (int i = 0; i < pesos.Length; i++)
            {
                int o = usa[i] * 4;
                var w = bw[usa[i]];
                pesos[i] = new BoneWeight { boneIndex0 = bi[o], boneIndex1 = bi[o + 1], boneIndex2 = bi[o + 2], boneIndex3 = bi[o + 3], weight0 = w.x, weight1 = w.y, weight2 = w.z, weight3 = w.w };
            }
            var m = new Mesh { name = nombre, hideFlags = HideFlags.DontUnloadUnusedAsset };
            m.vertices = Solo(v);
            m.normals = Solo(n);
            m.tangents = Solo(tg);
            m.uv = Solo(u);
            m.boneWeights = pesos;
            m.bindposes = bind;
            m.subMeshCount = partes.Length;
            for (int s = 0; s < partes.Length; s++)
            {
                var e = new int[partes[s].Length];
                for (int i = 0; i < e.Length; i++)
                    e[i] = nuevo[partes[s][i]];
                m.SetTriangles((Il2CppStructArray<int>)e, s);
            }
            m.bounds = new Bounds(new Vector3(0f, 1.05f, 0.2f), new Vector3(1.4f, 2.6f, 4f));
            return m;
        }
        k.Malla = Armar("Caballo", tris[0], tris[2]);
        k.Crin = Armar("CaballoCrin", tris[1]);
        CargarArnes(k, bind);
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
        k.Silla = Mat("Silla", Tex("Silla_n", true), 0.38f, true);
        Array.Clear(_pieles, 0, _pieles.Length);
        Array.Clear(_crines, 0, _crines.Length);
        return _modelo = k;
    }

    // la pechera para jalar: se mueve con la piel. Sale de herramientas_modelo/arnes.py
    private static void CargarArnes(Modelo k, Matrix4x4[] bind)
    {
        string f = Path.Combine(Carpeta, "Arnes.bin");
        if (!File.Exists(f)) return;
        using var r = new BinaryReader(new MemoryStream(File.ReadAllBytes(f)));
        if (Encoding.ASCII.GetString(r.ReadBytes(4)) != "ARN1")
            return;
        k.HuesoPunta = r.ReadInt32();
        int nv = r.ReadInt32(), ni = r.ReadInt32();
        k.Punta = Leer<Vector3>(r, 2);
        var m = new Mesh { name = "CaballoArnes", hideFlags = HideFlags.DontUnloadUnusedAsset };
        m.vertices = Leer<Vector3>(r, nv);
        m.normals = Leer<Vector3>(r, nv);
        m.uv = Leer<Vector2>(r, nv);
        var bi = r.ReadBytes(nv * 4);
        var bw = Leer<Vector4>(r, nv);
        var w = new BoneWeight[nv];
        for (int i = 0; i < nv; i++)
            w[i] = new BoneWeight { boneIndex0 = bi[i * 4], boneIndex1 = bi[i * 4 + 1], boneIndex2 = bi[i * 4 + 2], boneIndex3 = bi[i * 4 + 3], weight0 = bw[i].x, weight1 = bw[i].y, weight2 = bw[i].z, weight3 = bw[i].w };
        m.boneWeights = w;
        m.bindposes = bind;
        m.SetTriangles((Il2CppStructArray<int>)Array.ConvertAll(Leer<ushort>(r, ni), x => (int)x), 0);
        m.bounds = new Bounds(new Vector3(0f, 1.05f, 0.2f), new Vector3(1.4f, 2.6f, 4f));
        k.Arnes = m;
        k.Cuero = new Material(Shader.Find("HDRP/Lit")) { name = "Caballo_Cuero", hideFlags = HideFlags.DontUnloadUnusedAsset };
        k.Cuero.SetColor("_BaseColor", new Color(0.115f, 0.06f, 0.034f));
        k.Cuero.SetFloat("_Smoothness", 0.42f);
        k.Cuero.SetFloat("_Metallic", 0f);
    }

    private SkinnedMeshRenderer _arnes;

    /// <summary>Pone o quita la pechera. Se crea la primera vez que hace falta.</summary>
    internal void Aparejo(bool si)
    {
        if (_arnes == null)
        {
            if (!si || Raiz == null || _modelo.Arnes == null)
                return;
            var g = new GameObject("Arnes");
            g.transform.SetParent(Raiz.transform, false);
            _arnes = g.AddComponent<SkinnedMeshRenderer>();
            _arnes.sharedMesh = _modelo.Arnes;
            _arnes.sharedMaterial = _modelo.Cuero;
            _arnes.bones = new Il2CppReferenceArray<Transform>(_h);
            _arnes.rootBone = Raiz.transform;
            _arnes.localBounds = _modelo.Arnes.bounds;
            _arnes.updateWhenOffscreen = false;
        }
        if (_arnes.enabled != si) _arnes.enabled = si;
    }

    /// <summary>De dónde sale cada cuerda: 0 izquierda, 1 derecha.</summary>
    internal Vector3 Punta(int k) =>
        _modelo.Punta == null
        ? Raiz.transform.TransformPoint(k == 0 ? -0.27f : 0.27f, 1.08f, -0.26f)
        : _h[_modelo.HuesoPunta].TransformPoint(_modelo.Punta[k]);

    internal Caballo(int capaChoque)
    {
        var k = Cargar();
        int nh = k.Nombres.Length, nc = k.Clips.Length;
        _mov = k.Mov;
        _c = k.Clips;
        _id = k.Id;
        Raiz = new GameObject("CaballoMontable");
        UnityEngine.Object.DontDestroyOnLoad(Raiz);
        _h = new Transform[nh];
        for (int i = 0; i < nh; i++)
        {
            var t = new GameObject(k.Nombres[i]).transform;
            t.SetParent(k.Padre[i] < 0 ? Raiz.transform : _h[k.Padre[i]], false);
            t.localPosition = k.P0[i];
            t.localRotation = k.Q0[i];
            _h[i] = t;
            if (k.Nombres[i].StartsWith("BN_Spine_01")) Lomo = t;
        }
        _peso = new float[nc];
        _meta = new float[nc];
        _t = new float[nc];
        _q = new float[nh * 4];
        _ult = new Quaternion[nh];
        _p = new float[_mov.Length * 3];
        _peso[_ocio = _id["Quieto1"]] = 1f;

        var g = new GameObject("Malla");
        g.transform.SetParent(Raiz.transform, false);
        var g2 = new GameObject("Crin");
        g2.transform.SetParent(Raiz.transform, false);
        _smr = g.AddComponent<SkinnedMeshRenderer>();
        _smr.sharedMesh = k.Malla;
        _crin = g2.AddComponent<SkinnedMeshRenderer>();
        _crin.sharedMesh = k.Crin;
        _crin.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        foreach (var x in new[] { _smr, _crin })
        {
            x.bones = new Il2CppReferenceArray<Transform>(_h);
            x.rootBone = Raiz.transform;
            x.localBounds = k.Malla.bounds;
            x.updateWhenOffscreen = false;
        }
        Vestir(0);
        Aros = new Comun.Aros(Path.Combine(Carpeta, "Aros.bin"), _h);

        // cuerpo sólido para que no se le atraviese caminando
        var s2 = new GameObject("Choque") { layer = capaChoque };
        s2.transform.SetParent(Raiz.transform, false);
        var rb = s2.AddComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.useGravity = false;
        _choque = s2.AddComponent<CapsuleCollider>();
        _choque.direction = 2;
        _choque.radius = 0.36f;
        _choque.height = 2.0f;
        _choque.center = new Vector3(0f, 1.1f, 0f);
        Raiz.SetActive(false);
    }

    internal void Destruir()
    {
        if (Raiz != null) UnityEngine.Object.Destroy(Raiz);
    }

    private static Texture2D Tex(string n, bool lineal, Color? tinte = null)
    {
        var b = File.ReadAllBytes(Path.Combine(Carpeta, n + ".tex"));
        int w = BitConverter.ToInt32(b, 0), h = BitConverter.ToInt32(b, 4), f = BitConverter.ToInt32(b, 8), mips = BitConverter.ToInt32(b, 12);
        var t = new Texture2D(w, h, (TextureFormat)f, mips, lineal) { name = "Caballo_" + n, hideFlags = HideFlags.DontUnloadUnusedAsset, wrapMode = TextureWrapMode.Repeat, anisoLevel = 4 };
        if (tinte.HasValue)
        {   // DXT5: cada bloque guarda dos colores base (5-6-5 bits) y el resto se mezcla entre ellos; teñir esos dos tiñe la imagen entera
            Color c = tinte.Value;
            var tono = new ushort[65536];
            for (int i = 0; i < tono.Length; i++)
                tono[i] = (ushort)((int)((i >> 11) * c.r + 0.5f) << 11 | (int)((i >> 5 & 63) * c.g + 0.5f) << 5 | (int)((i & 31) * c.b + 0.5f));
            var q = MemoryMarshal.Cast<byte, ushort>(b.AsSpan(16));
            for (int i = 4; i < q.Length; i += 8)
            {
                q[i] = tono[q[i]];
                q[i + 1] = tono[q[i + 1]];
            }
        }
        var d = new Il2CppStructArray<byte>(b.Length - 16);
        b.AsSpan(16).CopyTo(d.AsSpan());
        t.LoadRawTextureData(d);
        t.Apply(false, true);
        return t;
    }

    // ------------------------------------------------------------ pelajes
    /// <summary>Archivo de la piel, nombre que se ve y color de crin y cola. El orden viaja por la red: los nuevos van al final.</summary>
    internal static readonly (string Id, string Es, string En, Color Crin)[] Pelajes =
    {
        ("Cuerpo", "Pinto", "Pinto bay", new Color(0.86f, 0.83f, 0.78f)), ("Cuerpo_PintoNegro", "Pinto negro", "Black pinto", new Color(0.13f, 0.12f, 0.12f)), ("Cuerpo_Negro", "Negro", "Black", new Color(0.10f, 0.09f, 0.09f)),
        ("Cuerpo_Castano", "Castaño", "Bay", new Color(0.10f, 0.08f, 0.07f)), ("Cuerpo_Alazan", "Alazán", "Chestnut", new Color(0.52f, 0.29f, 0.17f)), ("Cuerpo_Palomino", "Palomino", "Palomino", new Color(1f, 0.94f, 0.80f)),
        ("Cuerpo_Blanco", "Blanco", "White", new Color(0.97f, 0.95f, 0.92f)), ("Cuerpo_Tordo", "Tordo", "Dapple gray", new Color(0.33f, 0.33f, 0.35f)), ("Cuerpo_Appaloosa", "Appaloosa", "Appaloosa", new Color(0.20f, 0.13f, 0.10f)),
    };
    private static readonly Material[] _pieles = new Material[Pelajes.Length], _crines = new Material[Pelajes.Length];
    private static Texture2D _texCrinN;
    internal int Pelaje { get; private set; } = -1;

    internal static int Cual(string nombre) =>
        Math.Max(0, Array.FindIndex(Pelajes, p => string.Equals(p.Es, nombre, StringComparison.OrdinalIgnoreCase)
        || string.Equals(p.En, nombre, StringComparison.OrdinalIgnoreCase)));

    internal static string NombreDe(int i) => Comun.Idioma.T(Pelajes[i].Es, Pelajes[i].En);
    internal static string[] Nombres => Pelajes.Select((_, i) => NombreDe(i)).ToArray();

    /// <summary>Le pone un pelaje. Cada piel se carga la primera vez que alguien la usa.</summary>
    internal void Vestir(int i)
    {
        if (i < 0 || i >= Pelajes.Length)
            i = 0;
        string f = Pelajes[i].Id;
        if (!File.Exists(Path.Combine(Carpeta, f + ".tex")))
        {
            i = 0;
            f = "Cuerpo";
        }
        if (_pieles[i] == null) _pieles[i] = Mat(f, _modelo.Normal, 0.28f, false);
        var c = _crines[i];
        if (c == null || c.shader == null || (c.shader.name != SombreadorPelo && c.shader.name != "HDRP/Lit"))
            _crines[i] = MatCrin(Pelajes[i].Crin);
        _smr.sharedMaterials = new Il2CppReferenceArray<Material>(new[] { _pieles[i], _modelo.Silla });
        _crin.sharedMaterial = _crines[i];
        Pelaje = i;
    }

    /// <summary>Crin y cola con el sombreador de pelo del propio juego: el HDRP/Lit del juego no trae la variante que recorta por transparencia.</summary>
    private const string SombreadorPelo = "Sons/Hair/Stippled Alpha No Depth Offset";

    private static Material MatCrin(Color color)
    {
        if (_texCrinN == null) _texCrinN = Tex("Pelo_n", true);
        var tex = Tex("Pelo", false, color);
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
            RLog.Warning("[RideableHorse] Hair shader not found: the mane will look simpler.");
            var s = Mat("Pelo", _texCrinN, 0.3f, true);
            s.SetTexture("_BaseColorMap", tex);
            return s;
        }
        var m = new Material(sh) { name = "Caballo_Crin", hideFlags = HideFlags.DontUnloadUnusedAsset };
        m.SetTexture("_BaseColorMap", tex);
        m.SetTexture("_NormalMap", _texCrinN);
        void F(string p, float v) => m.SetFloat(p, v);
        float b = Mathf.Clamp01(color.grayscale);
        void C(string p, float v) => m.SetColor(p, new Color(v, v, v, 1f));
        F("_AlphaClipThreshold", 0.5f);
        F("_AlphaClipThresholdShadows", 1f);
        F("_NormalScale", 0.6f);
        m.SetVector("_HairStrandDirection", new Vector4(1f, 0f, 0f, 0f));      // en la textura los mechones van acostados
        F("_Smoothness", 0.5f);
        C("_SpecularTint", 0.10f + 0.12f * b);
        F("_SpecularShift", 0.1f);
        F("_Smoothness_Secondary", 0.6f);
        C("_SpecularTintSecondary", 0.08f + 0.2f * b);
        F("_SpecularShiftSecondary", -0.1f);
        C("_Transmittance", 0.32f * b);
        F("_RimTransmissionIntensity", 0.15f);
        C("_EmissionColor", 0f);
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
#if PRUEBA
    internal Material MatPrueba(bool crin) => crin ? _crines[Pelaje] : _pieles[Pelaje];
#endif

    private static Material Mat(string n, Texture2D normal, float liso, bool dosCaras)
    {
        var m = new Material(Shader.Find("HDRP/Lit")) { name = "Caballo_" + n, hideFlags = HideFlags.DontUnloadUnusedAsset };
        m.SetTexture("_BaseColorMap", Tex(n, false));
        m.SetTexture("_NormalMap", normal);
        m.SetColor("_BaseColor", Color.white);
        m.SetFloat("_NormalScale", 1f);
        m.SetFloat("_Smoothness", liso);
        m.SetFloat("_Metallic", 0f);
        if (dosCaras)
        {
            m.SetFloat("_DoubleSidedEnable", 1f);
            m.SetFloat("_DoubleSidedNormalMode", 1f);
        }
        m.EnableKeyword("_NORMALMAP");
        m.EnableKeyword("_NORMALMAP_TANGENT_SPACE");
        try
        {
            HDMaterial.ValidateMaterial(m);
        }
        catch (Exception ex)
        {
            RLog.Warning("[RideableHorse] material: " + ex.Message);
        }
        return m;
    }

    // ------------------------------------------------------------ estado
    internal bool Vivo => Raiz != null && Raiz.activeSelf;

    internal void Mostrar(bool si)
    {
        if (Raiz != null) Raiz.SetActive(si);
    }

    internal void Solido(bool si)
    {
        if (_choque != null) _choque.enabled = si;
    }

    internal byte Ocio => (byte)_ocio;
    /// <summary>En el aire, la pose sale de la velocidad vertical (sube = despegue, baja = aterrizaje).</summary>
    internal static float PoseSalto(float vy) => 0.12f + 0.8f * Mathf.Clamp01((6.8f - vy) / 13.6f);
    internal bool SeVe => _smr != null && _smr.isVisible;

    // En qué punto de cada zancada se apoya cada casco (medido en la animación): x, z y fase.
    private static readonly (float x, float z, float f)[] PisaPaso = { (-0.2f, -0.75f, 0.95f), (-0.2f, 0.6f, 0.11f), (0.2f, -0.75f, 0.43f), (0.2f, 0.6f, 0.63f) };
    private static readonly (float x, float z, float f)[] PisaGalope = { (-0.2f, -0.75f, 0.45f), (0.2f, -0.75f, 0.61f), (-0.2f, 0.6f, 0.69f), (0.2f, 0.6f, 0.93f) };
    internal Action<Vector3, bool> AlPisar;
    internal Action AlMascar, AlEscarbar;

    private static bool Paso(float antes, float ahora, float f, bool adelante)
        =>
            adelante
            ? Mathf.Repeat(f - antes, 1f) <= Mathf.Repeat(ahora - antes, 1f) && f != antes
            : Mathf.Repeat(antes - f, 1f) <= Mathf.Repeat(antes - ahora, 1f) && f != antes;

    private float _descansoHasta;

    /// <summary>v: velocidad real (m/s, negativa = atrás); giro: grados/s; salto: 0..1 si va por el aire, -1 si no.</summary>
    /// ocioFijo: descanso que manda el dueño por la red (-1: lo elige solo).
    internal void Animar(float v, float giro, float salto, bool suelto, float dt, bool forzar, int ocioFijo = -1)
    {
        Array.Clear(_meta, 0, _meta.Length);
        float av = Mathf.Abs(v);
        if (_galopa ? av < 2.1f : av > 2.7f) _galopa = !_galopa;
        float lado = Mathf.Clamp(giro / 70f, -1f, 1f), recto = 1f - Mathf.Abs(lado);
        if (salto >= 0f)
        {
            int s = _id["Salto"];
            _meta[s] = 1f;
            _t[s] = salto * 0.999f;
        }
        else if (av < 0.12f && Mathf.Abs(giro) < 25f)
        {
            if (ocioFijo >= 0)
            {
                if (ocioFijo != _ocio && ocioFijo < _c.Length)
                {
                    _ocio = ocioFijo;
                    if (_peso[_ocio] < 0.01f)
                        _t[_ocio] = 0f;
                }
            }
            else if (Time.time > _descansoHasta || (!suelto && (_ocio == _id["Comer"] || _ocio == _id["Dormir"])))
                ElegirDescanso(suelto);
            float a0 = _t[_ocio];
            _meta[_ocio] = 1f;
            _t[_ocio] = Mathf.Repeat(_t[_ocio] + dt / _c[_ocio].Dur, 1f);
            if (_ocio == _id["Comer"])
            {
                if (Paso(a0, _t[_ocio], 0.22f, true)) AlMascar?.Invoke();
            }
            else if (_ocio == _id["Quieto3"])
            {
                if (Paso(a0, _t[_ocio], 0.43f, true)) AlEscarbar?.Invoke();
            }
        }
        else
        {
            string n = _galopa ? "Galope" : "Paso";
            int c = _id[n], i = _id[n + "I"], d = _id[n + "D"];
            float ritmo = _galopa
                ? Mathf.Clamp(av / 6.5f, 0.62f, 1.75f)
                : Mathf.Clamp(Mathf.Max(av / 1.05f, 0.7f), 0.7f, 2.1f) * (v < -0.05f ? -1f : 1f);
            float f0 = _t[c], f = Mathf.Repeat(f0 + dt * ritmo / _c[c].Dur, 1f);
            if (AlPisar != null)
                foreach (var p in _galopa ? PisaGalope : PisaPaso)
                    if (Paso(f0, f, p.f, ritmo > 0f))
                        AlPisar(new Vector3(p.x, 0f, p.z), _galopa);
            _t[c] = _t[i] = _t[d] = f;
            _meta[c] = recto;
            _meta[i] = lado < 0f ? -lado : 0f;
            _meta[d] = lado > 0f ? lado : 0f;
        }
        float paso = dt / (salto >= 0f ? 0.12f : 0.28f), suma = 0f;
        for (int k = 0; k < _peso.Length; k++)
        {
            _peso[k] = Mathf.MoveTowards(_peso[k], _meta[k], paso);
            suma += _peso[k];
        }
        if (suma < 0.01f || (!forzar && !SeVe)) return;      // si nadie lo mira no se calculan los huesos
        Posar(suma);
    }

    internal void Fijar(string clip, float f)
    {
        Array.Clear(_peso, 0, _peso.Length);
        int i = _id[clip];
        _peso[i] = 1f;
        _t[i] = f;
        Posar(1f);
    }

    private void ElegirDescanso(bool suelto)
    {
        float a = UnityEngine.Random.value;
        string n = suelto && a < 0.45f ? "Comer"
            : a < 0.65f ? "Quieto1"
            : a < 0.85f ? "Quieto3"
            : suelto ? "Dormir"
            : "Quieto2";
        _ocio = _id[n];
        if (_peso[_ocio] < 0.01f) _t[_ocio] = 0f;
        _descansoHasta = Time.time + _c[_ocio].Dur * (n == "Comer" ? 2f : n == "Dormir" ? 4f : 1f) - 0.05f;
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
            if (b >= c.N) b = c.Lazo ? 0 : c.N - 1;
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
            }
            else
            {
                var u = _ult[i];    // los huesos que casi no se mueven (cara, orejas...) no se tocan
                if (MathF.Abs(u.x - q.x) + MathF.Abs(u.y - q.y) + MathF.Abs(u.z - q.z) + MathF.Abs(u.w - q.w) < 0.0012f)
                    continue;
                _h[i].localRotation = q;
                _ult[i] = q;
            }
        }
    }

#if PRUEBA
    internal string Resumen() =>
        string.Join(" ", Enumerable.Range(0, _c.Length).Where(k => _peso[k] > 0.01f).Select(k => $"{_c[k].Nombre}({_peso[k]:F2} f{_t[k]:F2})")) + $" visible {SeVe}";
#endif
}
