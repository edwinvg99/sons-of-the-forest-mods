// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// Mallas y materiales de la carpeta «modelos» de cada mod. Se cargan una vez y los comparte todo lo que se ponga.
using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using RedLoader;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;
namespace Comun;

internal static class Modelos
{
    private static readonly Dictionary<string, List<(Mesh M, string Mat)>> _m = new();
    private static readonly Dictionary<string, Material> _mat = new();
    private static readonly Dictionary<string, Texture2D> _tex = new();
    private static string _carpeta;
    private static readonly Dictionary<string, (float, float)> _datos = new();
    internal const HideFlags Queda = HideFlags.DontUnloadUnusedAsset | HideFlags.HideAndDontSave;
    private static T[] Leer<T>(BinaryReader r, int n) where T : struct =>
        MemoryMarshal.Cast<byte, T>(r.ReadBytes(n * Marshal.SizeOf<T>())).ToArray();
    internal static bool Hay(string n) => _m.ContainsKey(n);

    internal static void Cargar(string mod, params string[] archivos)
    {
        if (_m.Count > 0 && First() != null)
            return;
        _m.Clear();
        _carpeta = Path.Combine(Path.GetFullPath(Path.Combine(Application.dataPath, "..")), "Mods", mod, "modelos");
        foreach (var a in archivos)
        {
            var fm = Path.Combine(_carpeta, a[..^4] + "_mat.txt");
            if (File.Exists(fm))
                foreach (var l0 in File.ReadAllLines(fm))
                {
                    var w = l0.Split(' ');
                    if (w.Length == 3)
                        _datos[w[0]] = (float.Parse(w[1], System.Globalization.CultureInfo.InvariantCulture), float.Parse(w[2], System.Globalization.CultureInfo.InvariantCulture));
                }
            using var r = new BinaryReader(new MemoryStream(File.ReadAllBytes(Path.Combine(_carpeta, a))));
            if (r.ReadInt32() != 0x31544C43)
                throw new Exception(a + " no es válido");
            for (int i = r.ReadInt32(); i > 0; i--)
            {
                int l = r.ReadInt32(), nv = r.ReadInt32(), ni = r.ReadInt32();
                string n = System.Text.Encoding.ASCII.GetString(r.ReadBytes(l));
                int c = n.IndexOf('|');
                string cual = c < 0 ? n : n[..c], mat = c < 0 || c == n.Length - 1 ? cual : n[(c + 1)..];
                var m = new Mesh { name = mod + "_" + n, hideFlags = Queda };
                m.vertices = Leer<Vector3>(r, nv);
                m.normals = Leer<Vector3>(r, nv);
                m.uv = Leer<Vector2>(r, nv);
                m.SetTriangles((Il2CppStructArray<int>)Array.ConvertAll(Leer<ushort>(r, ni), x => (int)x), 0);
                m.RecalculateTangents();
                m.RecalculateBounds();
                m.UploadMeshData(false);
                if (!_m.TryGetValue(cual, out var li)) _m[cual] = li = new();
                li.Add((m, mat));
            }
        }
    }

    private static Mesh First()
    {
        foreach (var l in _m.Values) return l[0].M;
        return null;
    }

    internal static Texture2D Tex(string n, bool lineal)
    {
        if (_tex.TryGetValue(n, out var t) && t != null)
            return t;
        var f = Path.Combine(_carpeta, n + ".tex");
        if (!File.Exists(f))
            return null;
        var b = File.ReadAllBytes(f);
        int w = BitConverter.ToInt32(b, 0), h = BitConverter.ToInt32(b, 4), q = BitConverter.ToInt32(b, 8), mips = BitConverter.ToInt32(b, 12);
        t = new Texture2D(w, h, (TextureFormat)q, mips, lineal) { name = n, hideFlags = Queda, anisoLevel = 4 };
        var d = new Il2CppStructArray<byte>(b.Length - 16);
        b.AsSpan(16).CopyTo(d.AsSpan());
        t.LoadRawTextureData(d);
        t.Apply(false, true);
        return _tex[n] = t;
    }

    internal static Material Mat(string n)
    {
        if (_mat.TryGetValue(n, out var m) && m != null)
            return m;
        if (n.EndsWith("_glass"))
            return _mat[n] = Liso(new Color(.62f, .70f, .72f), .92f, .1f);
        m = new Material(Shader.Find("HDRP/Lit")) { name = n, hideFlags = Queda };
        m.SetTexture("_BaseColorMap", Tex(n, false));
        var re = Tex(n + "_n", true);
        if (re != null)
        {
            m.SetTexture("_NormalMap", re);
            m.EnableKeyword("_NORMALMAP");
            m.EnableKeyword("_NORMALMAP_TANGENT_SPACE");
        }
        var (me, li) = _datos.TryGetValue(n, out var q) ? q : (0f, .3f);
        m.SetFloat("_Metallic", me * .45f);
        m.SetFloat("_Smoothness", li * .9f);
        Valida(m);
        return _mat[n] = m;
    }

    internal static bool EsMio(Material m)
    {
        foreach (var x in _mat.Values) if (x == m) return true;
        return false;
    }

    private static void Valida(Material m)
    {
        try { HDMaterial.ValidateMaterial(m); } catch { }
    }

    /// <summary>Un color parejo.</summary>
    internal static Material Liso(Color c, float liso = .3f, float metal = 0f)
    {
        string k = $"#{c}{liso}{metal}";
        if (_mat.TryGetValue(k, out var m) && m != null)
            return m;
        m = new Material(Shader.Find("HDRP/Lit")) { name = k, hideFlags = Queda };
        m.SetColor("_BaseColor", c);
        m.SetFloat("_Smoothness", liso);
        m.SetFloat("_Metallic", metal);
        Valida(m);
        return _mat[k] = m;
    }

    /// <summary>Brilla sola: no es una luz y casi no cuesta.</summary>
    internal static Material Brillo(Color c, float fuerza = 1f)
    {
        string k = $"*{c}{fuerza}";
        if (_mat.TryGetValue(k, out var m) && m != null)
            return m;
        m = new Material(Shader.Find("HDRP/Unlit")) { name = k, hideFlags = Queda };
        m.SetColor("_UnlitColor", c * fuerza);
        Valida(m);
        return _mat[k] = m;
    }

    internal static GameObject Pieza(Transform padre, string n, Mesh m, Material mat, Vector3 p, Quaternion r, Vector3 e)
    {
        var g = new GameObject(n);
        var t = g.transform;
        t.SetParent(padre, false);
        t.localPosition = p;
        t.localRotation = r;
        t.localScale = e;
        g.AddComponent<MeshFilter>().sharedMesh = m;
        g.AddComponent<MeshRenderer>().sharedMaterial = mat;
        return g;
    }

    /// <summary>Un modelo entero, con una pieza por material.</summary>
    internal static GameObject Poner(Transform padre, string cual, Vector3 p = default, Quaternion? r = null, float e = 1f)
    {
        var g = new GameObject(cual);
        g.transform.SetParent(padre, false);
        g.transform.localPosition = p;
        g.transform.localRotation = r ?? Quaternion.identity;
        g.transform.localScale = Vector3.one * e;
        if (!_m.TryGetValue(cual, out var l))
        {
            RLog.Warning("no tengo el modelo " + cual);
            return g;
        }
        foreach (var (m, mat) in l) Pieza(g.transform, mat, m, Mat(mat), Vector3.zero, Quaternion.identity, Vector3.one);
        return g;
    }

    internal static Bounds Caja(string cual)
    {
        var b = _m[cual][0].M.bounds;
        foreach (var (m, _) in _m[cual]) b.Encapsulate(m.bounds);
        return b;
    }

    private static readonly Dictionary<int, string> _nom = new();

    /// <summary>El nombre del objeto en el idioma del juego.</summary>
    internal static string Nombre(int id)
    {
        if (_nom.TryGetValue(id, out var n))
            return n;
        try
        {
            var d = Sons.Items.Core.ItemDatabaseManager.ItemById(id);
            if (d == null)
                return "?";
            try
            {
                n = d.UiData?.GetTitleLocalized();
            }
            catch { }
            n = n?.Replace("\u200b", "").Trim();
            if (string.IsNullOrEmpty(n) || n.Contains("LOC_"))
                n = d._uiData?._title;
            if (string.IsNullOrEmpty(n))
                n = d._name;
        }
        catch
        {
            n = "?";
        }
        return _nom[id] = n;
    }

    private static Transform Prefab(int id)
    {
        Transform t = null;
        try
        {
            t = SonsSdk.ItemTools.GetPickupPrefab(id);
        }
        catch { }
        if (t == null)
            try
            {
                t = SonsSdk.ItemTools.GetHeldPrefab(id);
            }
            catch { }
#if PRUEBA
        if (t == null) RLog.Msg($"[Expe] {id} no tiene prefab");
#endif
        return t;
    }

    /// <summary>Los objetos que no traen pieza aparte (troncos, tablas, piedras grandes): se copia solo lo que se ve.</summary>
    private static void Copia(Transform de, Transform a)
    {
        var solo = new HashSet<int>();
        var otros = new HashSet<int>();
        foreach (var lg in de.GetComponentsInChildren<LODGroup>(true))
        {
            var l = lg.GetLODs();
            for (int i = 0; i < l.Length; i++)
                foreach (var r in l[i].renderers)
                    if (r != null)
                        (i == 0 ? solo : otros).Add(r.GetInstanceID());
        }
        var inv = de.worldToLocalMatrix;
        foreach (var r in de.GetComponentsInChildren<MeshRenderer>(true))
        {
            int id = r.GetInstanceID();
            if (!r.enabled || !solo.Contains(id) && otros.Contains(id))
                continue;
            bool v = true;
            for (var t = r.transform; t != null && t != de; t = t.parent)
                if (!t.gameObject.activeSelf)
                    v = false;
            var f = r.GetComponent<MeshFilter>();
            if (!v || f == null || f.sharedMesh == null)
                continue;
            var m = inv * r.transform.localToWorldMatrix;
            var g = Pieza(a, r.name, f.sharedMesh, r.sharedMaterial, m.GetColumn(3), m.rotation, m.lossyScale);
            g.GetComponent<MeshRenderer>().sharedMaterials = r.sharedMaterials;
        }
    }

    /// <summary>La forma de un objeto del juego, a su tamaño real por la escala dada y sin nada de lo que hace. El juego carga la pieza por su cuenta un momento después.</summary>
    internal static GameObject DelJuego(Transform padre, int id, Vector3 p, Quaternion r, float escala = 1f)
    {
        var g = new GameObject("Obj" + id);
        g.transform.SetParent(padre, false);
        g.transform.localPosition = p;
        g.transform.localRotation = r;
        g.transform.localScale = Vector3.one * escala;
        var pf = Prefab(id);
        var v = pf == null ? null : pf.GetComponentInChildren<Sons.Items.Core.ItemRenderable>(true);
        if (v == null)
        {
            if (pf != null)
                Copia(pf, g.transform);
            return g;
        }
        var h = UnityEngine.Object.Instantiate(v.gameObject, g.transform);
        h.transform.localPosition = Vector3.zero;
        h.transform.localRotation = Quaternion.identity;
        h.SetActive(true);
        return g;
    }

    // ---------- formas sencillas ----------
    private static Mesh _cubo, _tubo, _cuadro, _esfera;
    internal static Mesh Esfera =>
    _esfera != null ? _esfera : _esfera = DePrimitiva(PrimitiveType.Sphere);
    internal static Mesh Cubo =>
        _cubo != null ? _cubo : _cubo = DePrimitiva(PrimitiveType.Cube);
    internal static Mesh Tubo =>
    _tubo != null ? _tubo : _tubo = DePrimitiva(PrimitiveType.Cylinder);
    internal static Mesh Cuadro =>
    _cuadro != null ? _cuadro : _cuadro = DePrimitiva(PrimitiveType.Quad);

    private static Mesh DePrimitiva(PrimitiveType t)
    {
        var g = GameObject.CreatePrimitive(t);
        var m = g.GetComponent<MeshFilter>().sharedMesh;
        UnityEngine.Object.Destroy(g);
        return m;
    }
}
