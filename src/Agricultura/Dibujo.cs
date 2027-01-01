// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// Cómo se ven las parcelas. Las mallas y las texturas se cargan una vez y las comparten todas; cada parcela son solo dos piezas: la tierra y sus 4 plantas juntas.
using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using RedLoader;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
namespace Agricultura;

internal static class Dibujo
{
    private static readonly Dictionary<string, Mesh> _m = new();
    private static readonly string[] _nombre = { null, "maiz", "papa", "tomate", "ahuyama", "cana", "frijol", "zanahoria", "aji", "cebolla" };
    private static Material[] _planta, _seca, _tierra;
    private static readonly Dictionary<int, Material> _enferma = new();
    private static Material _maleza;
    private static Material _agua;
    internal static Material Agua =>
    _agua;
    private static string Carpeta =>
        Path.Combine(Path.GetFullPath(Path.Combine(Application.dataPath, "..")), "Mods", "Agricultura", "modelos");
    private static T[] Leer<T>(BinaryReader r, int n) where T : struct =>
        MemoryMarshal.Cast<byte, T>(r.ReadBytes(n * Marshal.SizeOf<T>())).ToArray();
    internal static bool Listo => _planta != null && _planta[1] != null && _tierra[0] != null && _m.Count > 0;

    internal static void Cargar()
    {
        if (Listo)
            return;
        foreach (var a in new[] { "Cultivos.bin", "Comida.bin", "Mazorca.bin", "Frutos.bin", "Planta_papa.bin", "Planta_tomate.bin", "Planta_ahuyama.bin", "Planta_cana.bin", "Planta_frijol.bin", "Planta_zanahoria.bin", "Planta_aji.bin", "Planta_cebolla.bin", "Obras.bin", "Aparatos.bin", "Riego.bin", "Maleza.bin", "Almacen.bin" })
            Mallas(a);
        _planta = new Material[_nombre.Length];
        _seca = new Material[_nombre.Length];
        for (int i = 1; i < _nombre.Length; i++)
        {
            _planta[i] = Mat(i == 1 ? "maiz" : _nombre[i] + "_planta", .34f, true);
            _seca[i] = Tinte(_planta[i], new Color(.62f, .43f, .24f), .08f);
        }
        var t = Mat("tierra", .10f, false);
        _tierra = new[] { Tinte(t, new Color(1f, .97f, .92f), .08f), Tinte(t, new Color(.87f, .83f, .78f), .18f), Tinte(t, new Color(.72f, .66f, .60f), .33f) };
        _agua = new Material(Shader.Find("HDRP/Lit")) { name = "Agro_agua", hideFlags = HideFlags.DontUnloadUnusedAsset };
        _agua.SetColor("_BaseColor", new Color(.62f, .76f, .84f));
        _agua.SetFloat("_Smoothness", .95f);
        Montones();
    }

    /// <summary>La mata con hongo se ve con manchas blancas, y con pulgón amarilla y con puntos negros. Cada textura se lee la primera vez que hace falta.</summary>
    private static Material Enferma(int cual, bool hongo)
    {
        int k = cual * 2 + (hongo ? 1 : 0);
        if (_enferma.TryGetValue(k, out var m) && m != null)
            return m;
        m = _planta[cual];
        try
        {
            m = new Material(m) { name = m.name + (hongo ? "_hongo" : "_pulgon"), hideFlags = HideFlags.DontUnloadUnusedAsset };
            m.SetTexture("_BaseColorMap", Tex(_nombre[cual] + (hongo ? "_hongo" : "_pulgon"), false));
        }
        catch (Exception ex)
        {
            RLog.Warning("[Agro] mata enferma: " + ex.Message);
        }
        return _enferma[k] = m;
    }

    private static Material Maleza => _maleza != null ? _maleza : _maleza = Mat("maleza", .22f, true);

    private static Material Tinte(Material m, Color c, float liso)
    {
        var n = new Material(m) { name = m.name + "_t", hideFlags = HideFlags.DontUnloadUnusedAsset };
        n.SetColor("_BaseColor", c);
        Liso(n, liso);
        return n;
    }

    /// <summary>En la mochila la papa, el tomate, la cebolla y la zanahoria se ven en montón: tres juntas y una encima.</summary>
    private static void Montones()
    {
        foreach (var (n, r) in new[] { ("papa", .046f), ("tomate", .036f), ("cebolla", .040f), ("zanahoria", .015f) })
        {
            var m = Malla(n);
            if (m == null)
                continue;
            var v = _v[n];
            int nv = v.P.Length;
            var P = new Vector3[nv * 4];
            var N = new Vector3[nv * 4];
            var U = new Vector2[nv * 4];
            var I = new int[v.I.Length * 4];
            for (int k = 0; k < 4; k++)
            {
                bool larga = n == "zanahoria";
                var q = larga
                ? Quaternion.Euler(0, k == 1 ? 184 : k * 5f - 6f, 0)
                : Quaternion.Euler(k == 3 ? 14 : 0, k * 97f, k == 3 ? 9 : 0);
                float a = k * 2.094f;
                var o = larga ? (k == 3
                ? new Vector3(.008f, .024f, -.004f)
                : new Vector3((k - 1) * .036f, 0, (k - 1) * .010f))
                : k == 3 ? new Vector3(0, r * 1.45f, 0)
                : new Vector3(Mathf.Cos(a) * r * 1.15f, 0, Mathf.Sin(a) * r * 1.15f);
                for (int i = 0; i < nv; i++)
                {
                    P[k * nv + i] = q * v.P[i] + o;
                    N[k * nv + i] = q * v.N[i];
                    U[k * nv + i] = v.U[i];
                }
                for (int i = 0; i < v.I.Length; i++)
                    I[k * v.I.Length + i] = v.I[i] + k * nv;
            }
            var g = new Mesh { name = "Agro_" + n + "_monton", hideFlags = HideFlags.DontUnloadUnusedAsset };
            g.vertices = P;
            g.normals = N;
            g.uv = U;
            g.SetTriangles((Il2CppStructArray<int>)I, 0);
            g.RecalculateTangents();
            g.RecalculateBounds();
            _m[n + "_monton"] = g;
        }
        _v.Clear();
    }

    private static readonly Dictionary<string, (Vector3[] P, Vector3[] N, Vector2[] U, int[] I)> _v = new();

    private static void Mallas(string archivo)
    {
        using var r = new BinaryReader(new MemoryStream(File.ReadAllBytes(Path.Combine(Carpeta, archivo))));
        if (r.ReadInt32() != 0x31544C43)
            throw new Exception(archivo + " no es válido");
        for (int i = r.ReadInt32(); i > 0; i--)
        {
            int l = r.ReadInt32(), nv = r.ReadInt32(), ni = r.ReadInt32();
            string n = System.Text.Encoding.ASCII.GetString(r.ReadBytes(l));
            var m = new Mesh { name = "Agro_" + n, hideFlags = HideFlags.DontUnloadUnusedAsset };
            var P = Leer<Vector3>(r, nv);
            var N = Leer<Vector3>(r, nv);
            var U = Leer<Vector2>(r, nv);
            var I = Array.ConvertAll(Leer<ushort>(r, ni), x => (int)x);
            if (n is "papa" or "tomate" or "cebolla" or "zanahoria")
                _v[n] = (P, N, U, I);
            m.vertices = P;
            m.normals = N;
            m.uv = U;
            m.SetTriangles((Il2CppStructArray<int>)I, 0);
            m.RecalculateTangents();
            m.RecalculateBounds();
            m.UploadMeshData(archivo.StartsWith("Planta_") || archivo == "Cultivos.bin" && n != "mazorca");
            _m[n] = m;
        }
    }

    /// <summary>Material de una comida: la misma textura sirve para varios estados, cambiando el tinte.</summary>
    internal static Material Comida(string n, Color tinte, float liso)
    {
        var m = Mat(n, liso, false, "arepa_n");
        m.SetColor("_BaseColor", tinte);
        return m;
    }

    private static Material _brasas;
    private static Material _quieta;

    /// <summary>El agua quieta de un bidón: oscura, con el brillo del cielo.</summary>
    internal static Material AguaQuieta
    {
        get
        {
            if (_quieta == null)
            {
                _quieta = new Material(Shader.Find("HDRP/Lit")) { name = "Agro_agua_quieta", hideFlags = HideFlags.DontUnloadUnusedAsset };
                _quieta.SetColor("_BaseColor", new Color(.035f, .075f, .085f));
                _quieta.SetFloat("_Metallic", 0);
                Liso(_quieta, .86f);
                try
                {
                    HDMaterial.ValidateMaterial(_quieta);
                }
                catch { }
            }
            return _quieta;
        }
    }

    private static readonly Dictionary<Color, Material> _rodajas = new();
    private static Material _rodaja;

    /// <summary>Las rodajas del secadero, del color de cada cultivo.</summary>
    internal static Material Rodajas(Color c)
    {
        if (_rodajas.TryGetValue(c, out var m) && m != null)
            return m;
        if (_rodaja == null)
            _rodaja = Mat("rodajas", .22f, false);
        return _rodajas[c] = Tinte(_rodaja, c, .22f);
    }

    private static Material _manguera, _plastico;

    internal static Material Manguera
    {
        get
        {
            if (_manguera == null)
            {
                _manguera = new Material(Shader.Find("HDRP/Lit")) { name = "Agro_manguera", hideFlags = HideFlags.DontUnloadUnusedAsset };
                _manguera.SetColor("_BaseColor", new Color(.045f, .055f, .05f));
                Liso(_manguera, .42f);
                try
                {
                    HDMaterial.ValidateMaterial(_manguera);
                }
                catch { }
            }
            return _manguera;
        }
    }

    /// <summary>El plástico del invernadero: deja ver lo de adentro.</summary>
    internal static Material Plastico
    {
        get
        {
            if (_plastico != null)
                return _plastico;
            var m = Mat("plastico", .55f, false);
            var sh = Shader.Find("Sons/HDRPLit");
            if (sh != null)
                m.shader = sh;
            else
                RLog.Warning("[Agro] no encuentro el vidrio del juego");     // el juego solo trae la variante transparente en su propio material
            m.SetColor("_BaseColor", new Color(1f, 1f, 1f, .52f));
            m.SetFloat("_SurfaceType", 1f);
            m.SetFloat("_BlendMode", 0f);
            m.SetFloat("_ZWrite", 0f);
            m.SetFloat("_TransparentZWrite", 0f);
            m.SetFloat("_EnableFogOnTransparent", 1f);
            m.SetFloat("_ReceivesSSRTransparent", 0f);
            m.SetFloat("_TransparentSortPriority", 0f);
            m.SetFloat("_NormalScale", .6f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.EnableKeyword("_ENABLE_FOG_ON_TRANSPARENT");
            m.EnableKeyword("_DISABLE_SSR_TRANSPARENT");
            m.SetOverrideTag("RenderType", "Transparent");
            m.renderQueue = 3000;
            try
            {
                HDMaterial.ValidateMaterial(m);
            }
            catch (Exception ex)
            {
                RLog.Warning("[Agro] plástico: " + ex.Message);
            }
            foreach (var (k, v) in new[] { ("_SrcBlend", 1f), ("_DstBlend", 10f), ("_AlphaSrcBlend", 1f), ("_AlphaDstBlend", 10f), ("_ZTestDepthEqualForOpaque", 4f), ("_StencilRefGBuffer", 2f), ("_StencilRefDepth", 0f), ("_StencilRefMV", 32f) }) m.SetFloat(k, v);
            m.SetColor("_Color", m.GetColor("_BaseColor"));
            return _plastico = m;     // los mismos valores que trae el vidrio del juego
        }
    }

    /// <summary>Las brasas del fogón: brillan solas, sin poner ninguna luz.</summary>
    internal static Material Brasas
    {
        get
        {
            if (_brasas == null)
            {
                var t = Tex("fogon_brasa", false);
                var sh = Shader.Find("HDRP/Unlit");
                _brasas = new Material(sh != null ? sh : Shader.Find("HDRP/Lit")) { name = "Agro_brasas", hideFlags = HideFlags.DontUnloadUnusedAsset };
                if (sh != null)
                {
                    _brasas.SetTexture("_UnlitColorMap", t);
                    _brasas.SetColor("_UnlitColor", new Color(3.2f, 2.2f, 1.6f));
                }
                else
                {
                    _brasas.SetTexture("_BaseColorMap", t);
                    _brasas.SetTexture("_EmissiveColorMap", t);
                    _brasas.SetColor("_EmissiveColor", new Color(40f, 24f, 12f));
                    _brasas.EnableKeyword("_EMISSIVE_COLOR_MAP");
                }
                try
                {
                    HDMaterial.ValidateMaterial(_brasas);
                }
                catch { }
                RLog.Msg("[Agro] brasas con " + _brasas.shader.name);
            }
            return _brasas;
        }
    }

    internal static Material Fruto(string n, float liso) => Mat(n, liso, false);

    /// <summary>El chorro de la regadera: unas gotas alargadas en una sola malla, que caen y desaparecen.</summary>
    internal static GameObject Gotas()
    {
        if (Malla("gotas") == null)
        {
            var az = new System.Random(4);
            var P = new List<Vector3>();
            var N = new List<Vector3>();
            var I = new List<int>();
            for (int k = 0; k < 46; k++)
            {
                float a = (float)az.NextDouble() * 6.283f, d = Mathf.Sqrt((float)az.NextDouble()) * .17f, y = -(float)az.NextDouble() * .75f, r = .0035f + .002f * (float)az.NextDouble(), l = .020f + .022f * (float)az.NextDouble();
                d *= .35f - y * .9f;
                var o = new Vector3(Mathf.Cos(a) * d, y, Mathf.Sin(a) * d);
                int b = P.Count;
                foreach (var q in new[] { Vector3.up * l, Vector3.down * l * .6f, Vector3.right * r, Vector3.forward * r, Vector3.left * r, Vector3.back * r })
                {
                    P.Add(o + q);
                    N.Add(q.normalized);
                }
                for (int i = 0; i < 4; i++)
                {
                    int p = b + 2 + i, s2 = b + 2 + (i + 1) % 4;
                    I.AddRange(new[] { b, s2, p, b + 1, p, s2 });
                }
            }
            var m = new Mesh { name = "Agro_gotas", hideFlags = HideFlags.DontUnloadUnusedAsset };
            m.vertices = P.ToArray();
            m.normals = N.ToArray();
            m.SetTriangles((Il2CppStructArray<int>)I.ToArray(), 0);
            m.RecalculateBounds();
            _m["gotas"] = m;
        }
        var g = new GameObject("Agro_Gotas");
        g.AddComponent<MeshFilter>().sharedMesh = Malla("gotas");
        var x = g.AddComponent<MeshRenderer>();
        x.sharedMaterial = _agua;
        x.shadowCastingMode = ShadowCastingMode.Off;
        return g;
    }

    internal static Texture2D IconoDe(string n)
    {
        if (!_iconos.TryGetValue(n, out var t) || t == null)
            _iconos[n] = t = Icono(n);
        return t;
    }

    internal static Mesh Malla(string n) => _m.TryGetValue(n, out var m) ? m : null;

    internal static Texture2D Icono(string n)
    {
        try
        {
            return Tex(n, false);
        }
        catch (Exception ex)
        {
            RLog.Warning("[Agro] ícono: " + ex.Message);
            return null;
        }
    }

    private static readonly Dictionary<string, Texture2D> _iconos = new();

    /// <summary>El ícono y su borde: el juego pinta el borde de negro encima del ícono, por eso va aparte.</summary>
    internal static void Iconos(global::ItemUiData u, string n)
    {
        Texture2D I(string x) => _iconos.TryGetValue(x, out var t) && t != null ? t : _iconos[x] = Icono(x);
        var ic = I(n);
        if (ic == null)
            return;
        u._icon = ic;
        u._outlineIcon = I(n + "_borde");
    }

    /// <summary>El letrero de recoger del suelo trae el ícono del objeto de donde se copió: se cambia por el nuestro.</summary>
    internal static void Letreros(Transform suelto, global::ItemUiData u)
    {
        if (u._icon == null)
            return;
        foreach (var l in suelto.GetComponentsInChildren<Sons.Gui.Input.LinkUiElement>(true))
            l._texture = u._icon;
    }

    private static Texture2D Tex(string n, bool lineal)
    {
        var b = File.ReadAllBytes(Path.Combine(Carpeta, n + ".tex"));
        int w = BitConverter.ToInt32(b, 0), h = BitConverter.ToInt32(b, 4), f = BitConverter.ToInt32(b, 8), mips = BitConverter.ToInt32(b, 12);
        var t = new Texture2D(w, h, (TextureFormat)f, mips, lineal) { name = "Agro_" + n, hideFlags = HideFlags.DontUnloadUnusedAsset, anisoLevel = 4 };
        var d = new Il2CppStructArray<byte>(b.Length - 16);
        b.AsSpan(16).CopyTo(d.AsSpan());
        t.LoadRawTextureData(d);
        t.Apply(false, true);
        return t;
    }

    /// <summary>La etiqueta de una lata. El archivo trae solo la mitad de abajo de cada tamaño; la de arriba, las tapas, es la misma para todas.</summary>
    internal static Texture2D Etiqueta(string n, string tapas)
    {
        if (tapas == null)
            return Tex(n, false);
        var b = File.ReadAllBytes(Path.Combine(Carpeta, n + ".tex"));
        var a = File.ReadAllBytes(Path.Combine(Carpeta, tapas + ".tex"));
        int w = BitConverter.ToInt32(b, 0), h = BitConverter.ToInt32(b, 4), mips = BitConverter.ToInt32(b, 12);
        var d = new byte[b.Length - 16 + a.Length - 16];
        int i = 0, ib = 16, ia = 16;
        for (int k = 0; k < mips; k++)
        {
            int t = Math.Max(1, (w >> k) / 4) * Math.Max(1, (h >> k) / 4) * 8;
            bool parte = (h >> k) >= 8;
            int x = parte ? t / 2 : t;
            Array.Copy(b, ib, d, i, x);
            i += x;
            ib += x;
            if (parte)
            {
                Array.Copy(a, ia, d, i, x);
                i += x;
                ia += x;
            }
        }
        var o = new Texture2D(w, h, (TextureFormat)BitConverter.ToInt32(b, 8), mips, false) { name = "Agro_" + n, hideFlags = HideFlags.DontUnloadUnusedAsset, anisoLevel = 4 };
        o.LoadRawTextureData((Il2CppStructArray<byte>)d);
        o.Apply(false, true);
        return o;
    }

    /// <summary>Un material de un solo color.</summary>
    internal static Material Liso_(string n, Color c, float liso)
    {
        var m = new Material(Shader.Find("HDRP/Lit")) { name = "Agro_" + n, hideFlags = HideFlags.DontUnloadUnusedAsset };
        m.SetColor("_BaseColor", c);
        Liso(m, liso);
        try
        {
            HDMaterial.ValidateMaterial(m);
        }
        catch { }
        return m;
    }

    private static readonly Dictionary<int, Texture2D> _liso = new();

    /// <summary>Qué tan liso es, dicho con una textura mínima. El brillo con que la mochila resalta lo que se puede combinar solo mira esa textura: sin ella la pieza se ve como un espejo oscuro.</summary>
    private static void Liso(Material m, float liso)
    {
        int k = Mathf.RoundToInt(liso * 255);
        if (!_liso.TryGetValue(k, out var t) || t == null)
        {
            t = new Texture2D(4, 4, TextureFormat.RGBA32, false, true) { name = "Agro_liso_" + k, hideFlags = HideFlags.DontUnloadUnusedAsset };
            var d = new Il2CppStructArray<byte>(64);
            for (int i = 0; i < 16; i++)
            {
                d[i * 4] = 0;
                d[i * 4 + 1] = 255;
                d[i * 4 + 2] = 0;
                d[i * 4 + 3] = (byte)k;
            }
            t.LoadRawTextureData(d);
            t.Apply(false, true);
            _liso[k] = t;
        }
        m.SetTexture("_MaskMap", t);
        m.EnableKeyword("_MASKMAP");
        m.SetFloat("_Smoothness", liso);
        m.SetFloat("_Metallic", 0f);
        m.SetFloat("_SmoothnessRemapMin", 0f);
        m.SetFloat("_SmoothnessRemapMax", 1f);
        m.SetFloat("_MetallicRemapMin", 0f);
        m.SetFloat("_MetallicRemapMax", 1f);
        m.SetFloat("_AORemapMin", 0f);
        m.SetFloat("_AORemapMax", 1f);
    }

    private static Material Mat(string n, float liso, bool dosCaras, string relieve = null)
    {
        var m = new Material(Shader.Find("HDRP/Lit")) { name = "Agro_" + n, hideFlags = HideFlags.DontUnloadUnusedAsset };
        m.SetTexture("_BaseColorMap", Tex(n, false));
        m.SetTexture("_NormalMap", Tex(relieve ?? n + "_n", true));
        m.SetColor("_BaseColor", Color.white);
        m.SetFloat("_NormalScale", 1f);
        Liso(m, liso);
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
            RLog.Warning("[Agro] material: " + ex.Message);
        }
        return m;
    }

    /// <summary>Lo que se ve de una parcela. Solo toca el juego cuando algo cambia.</summary>
    internal sealed class Cuerpo
    {
        private readonly GameObject _go;
        private readonly Transform _raiz, _pt;
        private readonly MeshFilter _tf, _pf;
        private readonly MeshRenderer _tr, _pr;
        private int _etapa = -9, _lejos = -1, _labrado = -1;
        private int _que = -1, _humedo = -1, _mal;
        private bool _seco;
        private GameObject _yerba;
        private MeshFilter _yf;
        private MeshRenderer _yr;
        private bool _ySimple;
        private float _yAlto;
        private float _alto = -1;
        private readonly Quaternion _plano, _recto;
        private readonly bool _vuelta;
        internal bool Vivo => _go != null;

        internal Cuerpo(Parcela p)
        {
            var n = new Vector3(p.Nx, Mathf.Sqrt(Mathf.Max(.05f, 1f - p.Nx * p.Nx - p.Nz * p.Nz)), p.Nz);
            var giro = Quaternion.Euler(0, p.Giro, 0);
            var inclina = Quaternion.FromToRotation(Vector3.up, n) * giro;
            _vuelta = (Mathf.RoundToInt(p.X * 7f) + Mathf.RoundToInt(p.Z * 7f) & 1) == 1;
            var media = _vuelta ? Quaternion.Euler(0, 180, 0) : Quaternion.identity;
            _plano = media;
            _recto = Quaternion.Inverse(inclina) * giro * media;     // las plantas altas crecen derechas aunque el suelo esté inclinado
            _go = new GameObject("Agro_Parcela");
            _raiz = _go.transform;
            _raiz.SetPositionAndRotation(new Vector3(p.X, p.Y, p.Z), inclina);
            _tf = Pieza("Tierra", _tierra[0], out _tr, out _);
            _pf = Pieza("Plantas", _planta[1], out _pr, out _pt);
            _tr.shadowCastingMode = ShadowCastingMode.Off;
            _pr.enabled = false;
        }

        private MeshFilter Pieza(string n, Material m, out MeshRenderer r, out Transform t)
        {
            var g = new GameObject(n);
            t = g.transform;
            t.SetParent(_raiz, false);
            var f = g.AddComponent<MeshFilter>();
            r = g.AddComponent<MeshRenderer>();
            r.sharedMaterial = m;
            r.motionVectorGenerationMode = MotionVectorGenerationMode.Camera;
            return f;
        }

        /// <param name="lejos">0: con todo el detalle; 1: sencilla; 2: sencilla y sin sombra; 3: no se dibuja.</param>
        internal void Poner(Parcela p, int lejos)
        {
            if (lejos != _lejos)
            {
                if (lejos == 3 || _lejos is 3 or -1) _go.SetActive(lejos != 3);
            }
            if (lejos == 3)
            {
                _lejos = 3;
                return;
            }
            int e = Motor.Etapa(p);
            bool simple = lejos > 0, antes = _lejos is 1 or 2, nuevo = _lejos is -1 or 3 || simple != antes;
            if (nuevo) _tf.sharedMesh = Malla(simple ? "bancal_lejos" : "bancal");
            if (_labrado != p.Labrado)
            {
                _labrado = p.Labrado;
                float k = p.Lista ? 1f : p.Labrado == 1 ? .45f : .75f;
                _tf.transform.localScale = new Vector3(k, p.Lista ? 1f : .55f + .15f * p.Labrado, k);
            }
            int hu = p.Agua > .55 ? 2 : p.Agua > .2 ? 1 : 0;
            if (hu != _humedo)
            {
                _humedo = hu;
                _tr.sharedMaterial = _tierra[hu];
            }
            int mal = p.Muerta || p.Mal < .12 ? 0 : p.Plaga == Plaga.Hongo ? 1 : p.Plaga == Plaga.Pulgon ? 2 : 0;
            if (e >= 0 && (p.Cultivo != _que || p.Muerta != _seco || mal != _mal))
            {
                if (p.Cultivo != _que)
                    _etapa = -9;
                _que = p.Cultivo;
                _seco = p.Muerta;
                _mal = mal;
                _pr.sharedMaterial = _seco ? _seca[_que] : mal != 0 ? Enferma(_que, mal == 1) : _planta[_que];
                _alto = -1;
            }
            if (e != _etapa || nuevo)
            {
                _pr.enabled = e >= 0;
                if (e >= 0)
                {
                    _pf.sharedMesh = Malla(_nombre[p.Cultivo] + (e + 1) + (simple ? "_lejos" : ""));
                    _pt.localRotation = e < 2 ? _plano : _recto;
                }
                _etapa = e;
                _alto = -1;
            }
            if (e >= 0)
            {
                float a = e == 3 ? 1f : Mathf.Round((.74f + .26f * Motor.Dentro(p)) * 50f) / 50f;
                if (_seco)
                    a *= .72f;
                if (a != _alto)
                {
                    _alto = a;
                    _pt.localScale = new Vector3(1f, a, 1f);
                }
                var s = e >= 1 && lejos < 2 ? ShadowCastingMode.On : ShadowCastingMode.Off;
                if (_pr.shadowCastingMode != s)
                    _pr.shadowCastingMode = s;
            }
            Yerba(p.Plaga == Plaga.Maleza ? Mathf.Round((.45f + .6f * (float)p.Mal) * 12f) / 12f : 0f, simple);
            _lejos = lejos;
        }

        /// <summary>La maleza solo existe mientras hay.</summary>
        private void Yerba(float alto, bool simple)
        {
            if (alto <= 0)
            {
                if (_yerba != null)
                {
                    UnityEngine.Object.Destroy(_yerba);
                    _yerba = null;
                }
                return;
            }
            if (_yerba == null)
            {
                _yf = Pieza("Maleza", Maleza, out _yr, out var t);
                _yerba = t.gameObject;
                t.localRotation = _plano;
                _yAlto = -1;
                _ySimple = !simple;
            }
            if (_ySimple != simple)
            {
                _ySimple = simple;
                _yf.sharedMesh = Malla(simple ? "maleza_lejos" : "maleza");
                _yr.shadowCastingMode = simple ? ShadowCastingMode.Off : ShadowCastingMode.On;
            }
            if (alto != _yAlto)
            {
                _yAlto = alto;
                _yerba.transform.localScale = new Vector3(1f, alto, 1f);
            }
        }

        internal void Quitar()
        {
            if (_go != null) UnityEngine.Object.Destroy(_go);
        }
    }
}
