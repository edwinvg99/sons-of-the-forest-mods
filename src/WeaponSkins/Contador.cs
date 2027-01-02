#if CONTADOR      // guardado para otra actualización: falta que se lea en las armas de fuego. Al volver, mover auras/contador/* a modelos/
// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved. No copiar, resubir ni usar para entrenar IA / Do not copy, re-upload or use to train AI.
// ============================================================================
//  Las bajas que llevas con cada arma, grabadas en su superficie.
//   - No es una pieza encima: se copia el trozo de malla del arma que cae en el sitio y ahí se dibuja el número,
//     así sigue sus curvas. Rojo con borde negro en todas, para que se lea sobre cualquier skin.
//   - El sitio de cada arma está en modelos/marcas.txt (lo elige auras/elige.py). Sin sitio (armas de otros mods), no lleva.
//   - Solo se ve mientras se inspecciona el arma (tecla L). Existe desde que se saca el arma porque ScopeWorks anota
//     las piezas en ese momento; escondido, el dibujo queda corrido fuera de la textura.
// ============================================================================
using System; using System.Collections.Generic; using System.Globalization; using System.IO; using System.Linq; using Comun; using RedLoader; using TheForest.Utils; using UnityEngine;
namespace WeaponSkins;
internal static class Contador
{
    private struct Sitio { public string Ruta; public Vector3 P; public Quaternion Q; public float Largo; }
    private sealed class Placa { public Skins.EnMano E; public readonly List<GameObject> Gos = new(); public GameObject Go => Gos.Count > 0 ? Gos[0] : null; public void Quitar() { foreach (var g in Gos) if (g != null) UnityEngine.Object.Destroy(g); Gos.Clear(); } public int N = -1; public float Golpe; }
    private static Dictionary<int, List<Sitio>> _sitios; private static Placa _p; private static float _prox; private static bool _seVe; private static Material _surco, _luz; private static byte[] _dib; private static Texture2D _tl, _ts; private static readonly Dictionary<(int, int), (Mesh M, int De)> _trozos = new();
    private static string Archivo => Path.Combine(Path.GetFullPath(Path.Combine(Application.dataPath, "..")), "Mods", "WeaponSkins", "modelos", "marcas.txt");
    private static float F(string s) => float.Parse(s, CultureInfo.InvariantCulture);
    private static void Leer() { _sitios = new(); try { if (File.Exists(Archivo)) foreach (var l in File.ReadAllLines(Archivo)) { var a = l.Split('|'); if (a.Length < 5) continue; var p = a[2].Split(' '); var q = a[3].Split(' '); int id = int.Parse(a[0]); if (!_sitios.TryGetValue(id, out var ls)) _sitios[id] = ls = new(); ls.Add(new Sitio { Ruta = a[1], P = new(F(p[0]), F(p[1]), F(p[2])), Q = new(F(q[0]), F(q[1]), F(q[2]), F(q[3])), Largo = F(a[4]) }); } } catch (Exception ex) { RLog.Warning("[Skins] counter: " + ex.Message); } }
    /// <summary>Cómo se llama una parte en marcas.txt: su ruta, y en las que lleva un hueso, el hueso y la pieza.</summary>
    private static string Nombre(Forma.Parte p, Transform tope) { string r = Ruta(p.R.transform, tope); return p.T == p.R.transform ? r : Ruta(p.T, tope) + "@" + r; }
    private static string Ruta(Transform t, Transform tope) { string s = ""; for (; t != null && t != tope; t = t.parent) s = t.name + (s == "" ? "" : "/" + s); return s; }
    internal static void Olvidar() { _p?.Quitar(); _p = null; }
    internal static void Baja() { if (_p != null) _p.Golpe = 1; _prox = 0; }

    /// <summary>Cada cuadro: casi siempre una comparación.</summary>
    internal static void Paso()
    {
        if (Inspeccion.Mirando_ != _seVe) Ver(!_seVe);      // solo se ve al inspeccionar el arma
        if (_p != null && _p.Golpe > 0) { _p.Golpe = Mathf.Max(0, _p.Golpe - Time.deltaTime * .9f); Brilla(_p); }
        if (Time.unscaledTime < _prox) return; _prox = Time.unscaledTime + .3f;
        try
        {
            if (!Config.Contador.Value || Interruptor.Apagados || LocalPlayer.Transform == null) { if (_p != null) Olvidar(); return; }
            Skins.EnMano e = null; foreach (var v in Skins._vivas) if (v.Dueno == 0 && v.Go != null && v.Go.activeInHierarchy && Panel.EsArma(v.Arma) && (e == null || Maestria.De(v.Arma) > Maestria.De(e.Arma))) e = v;
            if (e == null) return; if (_p == null || _p.E != e || _p.Go == null) { _p?.Quitar(); _p = null; if (!Poner(e)) return; }
            int n = Maestria.De(e.Arma); if (_p.N != n) { _p.N = n; Numero(_p); }
        }
        catch (Exception ex) { _prox = Time.unscaledTime + 30; RLog.Warning("[Skins] counter: " + ex); }
    }
    private static bool Poner(Skins.EnMano e)
    {
        if (_sitios == null) Leer(); if (!_sitios.TryGetValue(e.Arma, out var sitios)) return false; var hechos = new List<(Transform, Mesh, int)>(); var ps = Forma.Partes(e.Go, true);
        for (int i = 0; i < sitios.Count; i++) { var s = sitios[i]; int k = ps.FindIndex(q => Nombre(q, e.Go.transform) == s.Ruta); var m = k < 0 ? null : Trozo(e.Arma, i, ps[k], s); if (m != null) hechos.Add((ps[k].T, m, ps[k].R.gameObject.layer)); } if (hechos.Count == 0) { _sitios.Remove(e.Arma); return false; }
        if (_dib == null) { using var z = new System.IO.Compression.GZipStream(File.OpenRead(Path.Combine(Path.GetDirectoryName(Archivo), "marcador.gz")), System.IO.Compression.CompressionMode.Decompress); using var o = new MemoryStream(); z.CopyTo(o); _dib = o.ToArray(); }
        if (_tl == null) { Texture2D Nueva(string n) => new(TW, TH, TextureFormat.RGBA32, true, true) { name = n, hideFlags = HideFlags.DontUnloadUnusedAsset, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, anisoLevel = 8 }; _tl = Nueva("SkinNumeroLuz"); _ts = Nueva("SkinNumeroSurco"); }
        if (_surco == null) { _surco = Movimiento.HacerLuz(new Skin { Clave = "surco", Repite = 1, RepFondo = 1 }, Texture2D.blackTexture, _ts); _surco.SetFloat("_BlendMode", 0); _surco.SetFloat("_DstBlend", 10); _surco.SetFloat("_AlphaDstBlend", 10); _surco.renderQueue = 3001; _luz = Movimiento.HacerLuz(new Skin { Clave = "numero", Repite = 1, RepFondo = 1 }, Texture2D.blackTexture, _tl); _luz.renderQueue = 3002; }
        _p = new Placa { E = e }; foreach (var (t, m, capa) in hechos) { var g = new GameObject("SkinContador") { layer = capa }; g.transform.SetParent(t, false); g.AddComponent<MeshFilter>().sharedMesh = m; var v = g.AddComponent<MeshRenderer>(); v.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; v.receiveShadows = false; v.sharedMaterials = new[] { _surco, _luz }; _p.Gos.Add(g); } Brilla(_p); Ver(_seVe); return true;
    }
    private const int TW = 484, TH = 144, CW = 112, PasoN = 92; private const float Alto = TH / (float)TW;
    /// <summary>La parte de la superficie que mira hacia afuera en el sitio, con el número estirado sobre ella.</summary>
    private static Mesh Trozo(int arma, int cual, Forma.Parte q, Sitio s)
    {
        var v = q.V; if (v == null) return null; int de = v.Length; if (_trozos.TryGetValue((arma, cual), out var h) && h.M != null && h.De == de) return h.M;
        var c = q.C; var t = q.T; var ls = t.lossyScale; var inv = Quaternion.Inverse(s.Q); var nuevo = new Dictionary<int, int>(); var pv = new List<Vector3>(); var uv = new List<Vector2>(); var tr = new List<int>(); float fondo = s.Largo * .45f;
        Vector3 L(int i) => inv * Vector3.Scale(v[i] - s.P, ls); var fuera = s.Q * Vector3.forward; float piz = .0013f / Mathf.Max(.001f, ls.x);
        for (int i = 0; i + 2 < c.Length; i += 3)
        {
            if (c[i] >= de || c[i + 1] >= de || c[i + 2] >= de) continue; Vector3 a = L(c[i]), b = L(c[i + 1]), d = L(c[i + 2]); var n = Vector3.Cross(b - a, d - a); if (n.z <= n.magnitude * .18f) continue;
            float hx = s.Largo * .5f, hy = hx * Alto; if (Mathf.Min(a.x, Mathf.Min(b.x, d.x)) > hx || Mathf.Max(a.x, Mathf.Max(b.x, d.x)) < -hx || Mathf.Min(a.y, Mathf.Min(b.y, d.y)) > hy || Mathf.Max(a.y, Mathf.Max(b.y, d.y)) < -hy || Mathf.Min(a.z, Mathf.Min(b.z, d.z)) > fondo || Mathf.Max(a.z, Mathf.Max(b.z, d.z)) < -fondo) continue;
            for (int k = 0; k < 3; k++) { int u = c[i + k]; if (!nuevo.TryGetValue(u, out int z)) { nuevo[u] = z = pv.Count; var p = L(u); pv.Add(v[u] + fuera * piz); uv.Add(new(.5f - p.x / s.Largo, .5f + p.y / (s.Largo * Alto))); } tr.Add(z); }
        }
        if (tr.Count == 0) return null; var m = new Mesh { name = "SkinNumero", hideFlags = HideFlags.DontUnloadUnusedAsset }; m.vertices = pv.ToArray(); m.uv = uv.ToArray(); m.subMeshCount = 2; var ta = tr.ToArray(); m.SetTriangles(ta, 0); m.SetTriangles(ta, 1);      // una parte por dibujo: ScopeWorks lo exige
        m.RecalculateNormals(); m.RecalculateBounds(); _trozos[(arma, cual)] = (m, de); return m;
    }
    /// <summary>El número, centrado. La luz y el surco van en dos dibujos con el hueco en la transparencia.</summary>
    private static void Numero(Placa p)
    {
        string s = Math.Min(p.N, 99999).ToString(); var l = new float[TW * TH]; var o = new float[TW * TH]; int n = s.Length, x0 = (TW - PasoN * n - (CW - PasoN)) / 2;
        for (int k = 0; k < n; k++) { int q = s[k] - '0', x = x0 + k * PasoN; for (int j = 0; j < TH; j++) for (int i = 0; i < CW; i++) { int a = (TH - 1 - j) * TW + x + i, b = j * CW * 10 + q * CW + i; if (x + i < 0 || x + i >= TW) continue; l[a] = Math.Max(l[a], _dib[b] / 255f); o[a] = Math.Max(o[a], _dib[b + TH * CW * 10] / 255f); } }
        void Pon(Texture2D t, float[] f) { var d = new int[f.Length]; for (int i = 0; i < d.Length; i++) { int x = i % TW, y = i / TW; bool borde = x < 2 || y < 2 || x > TW - 3 || y > TH - 3; d[i] = (255 - (borde ? 0 : (int)(f[i] * 255))) << 24 | 0xFFFFFF; } var c = new Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<Color32>(d.Length); System.Runtime.InteropServices.Marshal.Copy(d, 0, c.Pointer + 4 * IntPtr.Size, d.Length); t.SetPixels32(c); t.Apply(true, false); GC.KeepAlive(c); }
        Pon(_tl, l); Pon(_ts, o);
    }
    private static void Ver(bool si) { _seVe = si; if (_luz == null) return; var o = new Vector2(si ? 0 : 3, 0); _luz.SetTextureOffset("_UnlitColorMap", o); _surco.SetTextureOffset("_UnlitColorMap", o); if (si && _p != null) _p.Golpe = .7f; }
    private static void Brilla(Placa p) { float g = p.Golpe * p.Golpe; _luz.SetColor("_UnlitColor", new Color(1f, .035f + .5f * g, .03f + .4f * g, 1) * (1 + 2.5f * g)); }      // con cada baja da un destello

#if PRUEBA
    private static string T(float f) => f.ToString("0.#####", CultureInfo.InvariantCulture);
    internal static string Estado() => _p == null ? "sin número" : $"marca {_p.E.Arma}: {_p.Gos.Count} sitios, {string.Join("+", _p.Gos.Select(g => g.GetComponent<MeshFilter>().sharedMesh.vertexCount))} puntos, bajas {_p.N}";
    /// <summary>La forma del arma en la mano, vista desde los ojos, para elegir el sitio afuera (auras/marcas.py).</summary>
    internal static string Vuelca(string dir)
    {
        var e = Skins._vivas.Where(v => v.Dueno == 0 && v.Go != null && v.Go.activeInHierarchy && Panel.EsArma(v.Arma)).FirstOrDefault(); if (e == null) return "sin arma"; var ojo = LocalPlayer.MainCamTr; int n = 0;
        using var w = new BinaryWriter(File.Create(Path.Combine(dir, e.Arma + ".geo"))); w.Write(ojo.GetComponent<Camera>()?.fieldOfView ?? 70f); var ps = Forma.Partes(e.Go, true); w.Write(ps.Count); void V(Vector3 v) { w.Write(v.x); w.Write(v.y); w.Write(v.z); }
        foreach (var p in ps) { w.Write(Nombre(p, e.Go.transform)); w.Write(Skins.EsMira(p.R.transform, e.Go.transform)); for (int k = 0; k < 4; k++) V(ojo.InverseTransformPoint(k == 0 ? p.T.position : p.T.TransformPoint(new Vector3(k == 1 ? 1 : 0, k == 2 ? 1 : 0, k == 3 ? 1 : 0)))); w.Write(p.V.Length); foreach (var q in p.V) V(q); w.Write(false); w.Write(p.C.Length); foreach (int q in p.C) w.Write(q); n += p.V.Length; }
        return $"geo {e.Arma}: {ps.Count} piezas, {n} puntos";
    }
    internal static void Relee() { Olvidar(); _trozos.Clear(); Leer(); _prox = 0; }
#endif
}
#endif
