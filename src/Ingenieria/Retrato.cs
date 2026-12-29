// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// Los iconos a color: el juego solo trae siluetas blancas, así que se le toma una foto a la pieza de verdad, con su textura. Una vez por objeto y solo de lo que se ve en una ventana.
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Comun;
using RedLoader;
using TheForest.Utils;
using UnityEngine;
using UnityEngine.Rendering;
namespace Ingenieria;

internal static class Retrato
{
    private const int Lado = 320, Fin = 128;
    private static readonly Dictionary<int, Texture2D> _hay = new();
    private static readonly HashSet<int> _mal = new();
    private static readonly List<int> _cola = new();
    private static GameObject _g;
    private static int _de;
    private static float _desde, _lista;
    private static Material _hondo, _tinta, _claro;
    private static RenderTexture _color, _prof, _plano;
    private static CommandBuffer _cb;
    private static Task<byte[]> _haz;
    internal static int Cuantos =>
        _hay.Count;
    internal static string Malos =>
    string.Join(",", _mal);
    internal static bool Listo(int id) =>
    Config.Color.Value && _hay.ContainsKey(id);

    /// <summary>El dibujo a color, o la silueta mientras se hace o si no se pudo.</summary>
    internal static Texture De(int id, Texture silueta)
    {
        if (!Config.Color.Value || id <= 0)
            return silueta;
        if (_hay.TryGetValue(id, out var t) && t != null)
            return t;
        if (!_mal.Contains(id) && _de != id && !_cola.Contains(id))
            _cola.Add(id);
        return silueta;
    }

    internal static void Olvidar()
    {
        Suelta();
        _cola.Clear();
        _mal.Clear();
        foreach (var t in _hay.Values)
            if (t != null)
                UnityEngine.Object.Destroy(t);
        _hay.Clear();
        foreach (var r in new[] { _color, _prof, _plano })
            if (r != null)
            {
                r.Release();
                UnityEngine.Object.Destroy(r);
            }
        _color = _prof = _plano = null;
    }

    private static void Suelta()
    {
        if (_g != null) UnityEngine.Object.Destroy(_g);
        _g = null;
        _de = 0;
        _haz = null;
    }

    internal static void Paso(float t)
    {
        if (_de == 0)
        {
            if (_cola.Count == 0)
                return;
            if (!Ventana.Abierta && !Minerales.Ventana.Abierta)
            {
                _cola.Clear();
                return;
            }
            _de = _cola[0];
            _cola.RemoveAt(0);
            _desde = t;
            _lista = 0;
            try
            {
                _g = Modelos.DelJuego(null, _de, LocalPlayer.Transform.position + Vector3.down * 25, Quaternion.identity);
            }
            catch (Exception ex)
            {
                Falla(ex.Message);
            }
            return;
        }
        if (_haz != null)
        {
            if (!_haz.IsCompleted)
                return;
            var f = _haz;
            _haz = null;
            if (f.IsFaulted || f.Result == null)
                Falla(f.Exception?.InnerException?.Message ?? "salió vacía");
            else
            {
                _hay[_de] = Icono(f.Result);
                Suelta();
            }
            return;
        }
        if (_g == null)
        {
            Suelta();
            return;
        }
        try
        {
            var l = Piezas();
            if (l.Count == 0)
            {
                if (t - _desde > 3f)
                    Falla("sin pieza");
                return;
            }     // el juego la carga un momento después
            if (_lista == 0)
            {
                _lista = t + .25f;
                foreach (var r in l)
                    foreach (var m in r.sharedMaterials)
                        if (Tex(m)?.TryCast<Texture2D>() is { } x && x.streamingMipmaps)
                            x.requestedMipmapLevel = Math.Max(0, x.mipmapCount - 10);
                return;
            }
            if (t < _lista)
                return;
            var f = Tomar(l);
            foreach (var r in l)
                foreach (var m in r.sharedMaterials)
                    if (Tex(m)?.TryCast<Texture2D>() is { } x && x.streamingMipmaps)
                        x.ClearRequestedMipmapLevel();
            if (f == null)
                Falla("salió vacía");
            else
            {
                _haz = f;
                UnityEngine.Object.Destroy(_g);
                _g = null;
            }
        }
        catch (Exception ex) { Falla(ex.Message); }
    }

    private static void Falla(string s)
    {
        if (_de != 0)
            _mal.Add(_de);
        RLog.Msg($"[Inge] icono {_de}: {s}, queda la silueta");
        Suelta();
    }

    private static List<Renderer> Piezas()
    {
        var s = new List<Renderer>();
        var otros = new HashSet<int>();
        foreach (var lg in _g.GetComponentsInChildren<LODGroup>(false))
        {
            var n = lg.GetLODs();
            for (int i = 1; i < n.Length; i++)
                foreach (var r in n[i].renderers)
                    if (r != null)
                        otros.Add(r.GetInstanceID());
            if (n.Length > 0)
                foreach (var r in n[0].renderers)
                    if (r != null)
                        otros.Remove(r.GetInstanceID());
        }
        foreach (var r in _g.GetComponentsInChildren<Renderer>(false))
        {
            if (!r.enabled || otros.Contains(r.GetInstanceID()))
                continue;
            if (r.TryCast<MeshRenderer>() != null)
            {
                var f = r.GetComponent<MeshFilter>();
                if (f != null && f.sharedMesh != null)
                    s.Add(r);
            }
            else if (r.TryCast<SkinnedMeshRenderer>() is { } k && k.sharedMesh != null)
                s.Add(r);
        }
        return s;
    }

    private static readonly string[] _texs = { "_BaseColorMap", "_BaseMap", "_UnlitColorMap", "_MainTex" }, _cols = { "_BaseColor", "_UnlitColor", "_Color" };

    private static Texture Tex(Material m)
    {
        if (m != null)
            foreach (var n in _texs)
                if (m.HasProperty(n) && m.GetTexture(n) is { } t && t != null)
                    return t;
        return null;
    }

    private static Color Tono(Material m)
    {
        foreach (var n in _cols)
            if (m.HasProperty(n))
            {
                var c = m.GetColor(n);
                float v = Mathf.Max(1, c.maxColorComponent);
                return new Color(c.r / v, c.g / v, c.b / v, 1);
            }
        return Color.white;
    }

    private static Task<byte[]> Tomar(List<Renderer> l)
    {
        if (_hondo == null)
        {
            _hondo = new Material(Shader.Find("Hidden/Internal-Colored")) { hideFlags = Modelos.Queda };
            _hondo.SetInt("_SrcBlend", 0);
            _hondo.SetInt("_DstBlend", 1);
            _hondo.SetInt("_Cull", 0);
            _hondo.SetInt("_ZWrite", 1);
            _hondo.SetInt("_ZTest", 4);
            _tinta = new Material(Shader.Find("Sprites/Default")) { hideFlags = Modelos.Queda };
        }
        if (_color == null)
        {
            _color = new RenderTexture(Lado, Lado, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { name = "IngeRetrato" };
            _prof = new RenderTexture(Lado, Lado, 24, RenderTextureFormat.Depth) { name = "IngeRetratoHondo" };
            _plano = new RenderTexture(Lado, Lado, 0, RenderTextureFormat.RFloat, RenderTextureReadWrite.Linear) { name = "IngeRetratoPlano" };
        }
        // desde dónde: lo largo se ve de lado y en diagonal; lo demás, de frente y un poco desde arriba
        var b = l[0].bounds;
        foreach (var r in l)
            b.Encapsulate(r.bounds);
        var e = b.size;
        int a0 = e.x >= e.y && e.x >= e.z ? 0 : e.y >= e.z ? 1 : 2, a2 = e.x <= e.y && e.x <= e.z ? 0 : e.y <= e.z ? 1 : 2;
        if (a2 == a0)
            a2 = (a0 + 1) % 3;
        int a1 = 3 - a0 - a2;
        Vector3 Eje(int k) => k == 0 ? Vector3.right : k == 1 ? Vector3.up : Vector3.forward;
        bool largo = e[a0] > e[a1] * 2f, chato = e[a2] < e[a1] * .35f;
        Vector3 ve, su;
        if (largo)
        {
            ve = (Eje(a2) + Eje(a1) * .55f + Eje(a0) * .28f).normalized;
            su = Eje(a1) + Eje(a0) * .9f;
        }
        else if (chato)
        {
            ve = (Eje(a2) + Eje(a1) * .62f + Eje(a0) * .42f).normalized;
            su = a2 == 1 ? Eje(a1) * -1 : Vector3.up;
        }
        else
        {
            ve = new Vector3(-.62f, .50f, -.60f).normalized;
            su = Vector3.up;
        }
        var giro = Quaternion.LookRotation(-ve, su);
        var inv = Quaternion.Inverse(giro);
        float x0 = 1e9f, x1 = -1e9f, y0 = 1e9f, y1 = -1e9f;
        foreach (var r in l)
        {
            var q = r.bounds;
            for (int i = 0; i < 8; i++)
            {
                var p = inv * (q.center + Vector3.Scale(q.extents, new Vector3((i & 1) * 2 - 1, (i >> 1 & 1) * 2 - 1, (i >> 2 & 1) * 2 - 1)) - b.center);
                x0 = Mathf.Min(x0, p.x);
                x1 = Mathf.Max(x1, p.x);
                y0 = Mathf.Min(y0, p.y);
                y1 = Mathf.Max(y1, p.y);
            }
        }
        float m = Mathf.Max(x1 - x0, y1 - y0) * .52f, z = e.magnitude * 1.2f;
        if (m < .0005f)
            return null;
        var ojo = b.center + giro * new Vector3((x0 + x1) / 2, (y0 + y1) / 2, 0) + ve * z;
        var vista = Matrix4x4.Scale(new Vector3(1, 1, -1)) * Matrix4x4.TRS(ojo, giro, Vector3.one).inverse;
        var proy = Matrix4x4.Ortho(-m, m, -m, m, z * .02f, z * 2);
        var suelto = new List<UnityEngine.Object>();
        var rts = new List<RenderTexture>();
        var antes = RenderTexture.active;
        Texture2D c = null, d = null;
        try
        {
            _cb ??= new CommandBuffer { name = "IngeRetrato" };
            _cb.Clear();
            _cb.SetRenderTarget(new RenderTargetIdentifier(_color), new RenderTargetIdentifier(_prof));
            _cb.ClearRenderTarget(true, true, new Color(0, 0, 0, 0));
            _cb.SetViewProjectionMatrices(vista, proy);
            int dib = 0;
            for (int v = 0; v < 2; v++) foreach (var r in l)
            {
                var ms = r.sharedMaterials;
                for (int i = 0; i < ms.Length; i++)
                {
                    if (ms[i] == null)
                        continue;
                    if (v == 0)
                    {
                        if (!Hueca(ms[i]))
                        {
                            _cb.SetGlobalDepthBias(1, 1);
                            _cb.DrawRenderer(r, _hondo, i, 0);
                            _cb.SetGlobalDepthBias(0, 0);
                        }
                        continue;
                    }
                    var t = Tex(ms[i]);
                    var n = new Material(_tinta) { hideFlags = HideFlags.HideAndDontSave };
                    suelto.Add(n);
                    n.SetColor("_Color", Tono(ms[i]));
                    if (t != null)
                    {
                        if (Hueca(ms[i]))
                            n.mainTexture = t;
                        else
                        {
                            var o = RenderTexture.GetTemporary(256, 256, 0, RenderTextureFormat.RGB111110Float, RenderTextureReadWrite.Linear);
                            rts.Add(o);
                            Graphics.Blit(t, o);
                            n.mainTexture = o;
                        }
                    }
                    _cb.DrawRenderer(r, n, i, 0);
                    dib++;     // sin la transparencia de la textura: en muchas del juego ahí va el brillo
                }
            }
            if (dib == 0)
                return null;
            Graphics.ExecuteCommandBuffer(_cb);
            Graphics.Blit(_prof, _plano);
            RenderTexture.active = _color;
            c = new Texture2D(Lado, Lado, TextureFormat.RGBA32, false);
            c.ReadPixels(new Rect(0, 0, Lado, Lado), 0, 0, false);
            RenderTexture.active = _plano;
            d = new Texture2D(Lado, Lado, TextureFormat.RFloat, false, true);
            d.ReadPixels(new Rect(0, 0, Lado, Lado), 0, 0, false);
            var pc = new byte[Lado * Lado * 4];
            var h = new float[Lado * Lado];
            var a = c.GetRawTextureData();
            System.Runtime.InteropServices.Marshal.Copy(a.Pointer + 4 * IntPtr.Size, pc, 0, Math.Min(pc.Length, a.Length));
            var a_ = d.GetRawTextureData();
            System.Runtime.InteropServices.Marshal.Copy(a_.Pointer + 4 * IntPtr.Size, h, 0, Math.Min(h.Length, a_.Length / 4));
            GC.KeepAlive(a);
            GC.KeepAlive(a_);
            float ho = z * 1.98f * Lado / (2 * m);
            return Task.Run(() => Revelar(pc, h, ho));
        }
        finally
        {
            RenderTexture.active = antes;
            foreach (var o in rts)
                RenderTexture.ReleaseTemporary(o);
            foreach (var o in suelto)
                UnityEngine.Object.Destroy(o);
            if (c != null)
                UnityEngine.Object.Destroy(c);
            if (d != null)
                UnityEngine.Object.Destroy(d);
        }
    }

    private static bool Hueca(Material m)
    {
        try
        {
            return m.IsKeywordEnabled("_ALPHATEST_ON");
        }
        catch
        {
            return false;
        }
    }

    /// <summary>Recorta lo que se ve, le pone la luz (sale de la profundidad: hacia dónde mira cada punto) y lo deja del tamaño del icono.</summary>
    private static byte[] Revelar(byte[] c, float[] h, float hondo)
    {
        int x0 = Lado, x1 = -1, y0 = Lado, y1 = -1;
        for (int y = 0; y < Lado; y++)
            for (int x = 0; x < Lado; x++)
                if (c[(y * Lado + x) * 4 + 3] > 40)
                {
                    if (x < x0)
                        x0 = x;
                    if (x > x1)
                        x1 = x;
                    if (y < y0)
                        y0 = y;
                    if (y > y1)
                        y1 = y;
                }
        if (x1 - x0 < 6 && y1 - y0 < 6)
            return null;
        return Retoque.Hacer(c, h, Lado, hondo, x0, x1, y0, y1, Fin);
    }

    private static Texture2D Icono(byte[] p)
    {
        var a = new Color32[Fin * Fin];
        for (int i = 0; i < a.Length; i++)
            a[i] = new Color32(p[i * 4], p[i * 4 + 1], p[i * 4 + 2], p[i * 4 + 3]);
        var t = new Texture2D(Fin, Fin, TextureFormat.RGBA32, true) { name = "IngeIcono" + _de, hideFlags = Modelos.Queda, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear };
        t.SetPixels32(a);
        t.Apply(true, true);
        return t;
    }
}
