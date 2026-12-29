// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// Las mismas apps del celular en un panel grande, con el ratón suelto. Es la misma página: las tarjetas se reparten en el ancho que hay. Se pinta en una textura unas pocas veces por segundo, no en cada cuadro.
using System;
using System.Collections.Generic;
using RedLoader;
using Sons.Gameplay.GPS;
using TheForest.Utils;
using UnityEngine;
using UnityEngine.UI;
using static Comun.Idioma;
using static Comun.Lienzo;
namespace Comun;

internal static partial class Telefono
{
    private static string _enG;
    private static RenderTexture _rtG;
    private static float _pintoG, _abrioG;
    private const float LadoG = 236, CabG = 66;
    /// <summary>Hay una app en el panel grande.</summary>
    internal static bool Ampliada =>
        AppDomain.CurrentDomain.GetData(Amplio) is true;
    private const string Amplio = "edwingg.telefono.grande";      // la página puede ser de otro mod: se le avisa por aquí

    internal static void Ampliar(string id)
    {
        if (_g == null)
            return;
        if (id == "mods")
        {
            Reducir();
            if (AppDomain.CurrentDomain.GetData("edwingg.manual.ir") is Action<string, int> ir)
                ir(AppMods.Cual, -1);
            return;
        }
        bool nueva = _enG == null;
        _enG = id;
        _pintoG = 0;
        if (nueva)
        {
            AppDomain.CurrentDomain.SetData(Amplio, true);
            _abrioG = Time.unscaledTime;
            _zm = 4;
            _pan = Vector2.zero;
            Soltar(true);
        }
        Suena();
    }

    internal static void Reducir()
    {
        if (_enG == null)
            return;
        _enG = null;
        AppDomain.CurrentDomain.SetData(Amplio, null);
        if (_rtG != null)
        {
            _rtG.Release();
            UnityEngine.Object.Destroy(_rtG);
        }
        _rtG = null;
        _marcas.Clear();
        Soltar(false);
        _pinto = 0;
    }

    private static void PasoG()
    {
        if (_enG == null)
            return;
        if (_g == null
        || Input.GetKeyDown(KeyCode.Escape) && Time.unscaledTime > _abrioG + .2f
        || LocalPlayer.IsInInventory)
            Reducir();
    }

    private static void EnGrande()
    {
        var e = Event.current;
        var ma = GUI.matrix;
        try
        {
            Estilos();
            float k = Escala(out float sw, out float sh), w = Mathf.Min(1280, sw - 40), h = Mathf.Min(900, sh - 40), x = (sw - w) / 2, y = (sh - h) / 2;
            var k0 = GUI.matrix;
            if (e.type == EventType.Repaint)
            {
                int rw = Mathf.RoundToInt(w * k), rh = Mathf.RoundToInt(h * k);
                if (_rtG == null || _rtG.width != rw || _rtG.height != rh)
                {
                    if (_rtG != null)
                    {
                        _rtG.Release();
                        UnityEngine.Object.Destroy(_rtG);
                    }
                    _rtG = new RenderTexture(rw, rh, 0, RenderTextureFormat.ARGB32) { name = "edwinggTelefonoGrande" };
                    _pintoG = 0;
                }
                if (Time.unscaledTime >= _pintoG)
                {
                    _pintoG = Time.unscaledTime + (_enG is "camaras" ? .1f : .5f);
                    var antes = RenderTexture.active;
                    RenderTexture.active = _rtG;
                    try
                    {
                        GL.Clear(true, true, new Color(.030f, .036f, .066f, 1));
                        Hoja(w, h, k0);
                    }
                    finally
                    {
                        RenderTexture.active = antes;
                    }
                }
                if (_rtG == null)
                    return;
                GUI.matrix = k0;
                Caja(new Rect(0, 0, sw, sh), new Color(0, 0, 0, .55f));
                Brillo(new Rect(x - 3, y - 3, w + 6, h + 6));
                GUI.DrawTexture(new Rect(x, y, w, h), _rtG, ScaleMode.StretchToFill, false);
                return;
            }
            var enc = new Rect(x, y, w, h).Contains(e.mousePosition);
            if (e.type == EventType.MouseDown && enc && e.button == 0)
            {
                Hoja(w, h, k0 * Matrix4x4.Translate(new Vector3(x, y, 0)));
                _pintoG = 0;
                GUI.matrix = k0;
                e.Use();
            }
            else if (e.type == EventType.MouseDrag && _enG == "mapa")
            {
                _pan += e.delta;
                _pintoG = 0;
                e.Use();
            }
            else if (e.type == EventType.ScrollWheel && enc)
            {
                int d = e.delta.y > 0 ? -1 : 1;
                if (_enG == "mapa")
                {
                    float z = Mathf.Clamp(_zm * (d > 0 ? 1.25f : .8f), 1, 14);
                    _pan *= z / _zm;
                    _zm = z;
                }
                else if (App(_enG) is { } a && a[CRueda] is Action<int> f)
                    f(d);
                _pintoG = 0;
                e.Use();
            }
        }
        catch (Exception ex)
        {
            RLog.Error("[phone] big: " + ex);
            Falla(_enG, ex);
            Reducir();
        }
        finally
        {
            GUI.matrix = ma;
            GUI.color = Color.white;
        }
    }

    private static void Hoja(float w, float h, Matrix4x4 k)
    {
        bool pinta = Event.current.type == EventType.Repaint;
        GUI.matrix = k;
        if (pinta)
            Cartas.Pagina(w, h);
        if (_enG == "mapa")
        {
            if (pinta)
                Mapa(new Rect(LadoG, CabG, w - LadoG, h - CabG));
        }
        else
        {
            var a = App(_enG);
            if (a == null)
            {
                _enG = "mapa";
                return;
            }
            GUI.matrix = k * Matrix4x4.Translate(new Vector3(LadoG, CabG + 16, 0));
            ((Action<float, float>)a[CDibuja])(w - LadoG, h - CabG - 28);
            GUI.matrix = k;
            if (_enG == null)
                return;
        }
        Caja(new Rect(0, CabG, LadoG, h - CabG), new Color(.040f, .048f, .092f));
        Caja(new Rect(0, 0, w, CabG), new Color(.070f, .082f, .150f));
        Raya(new Rect(0, CabG - 3, w, 3));
        var ab = App(_enG);
        Cartas.App(new Rect(18, 11, 42, 42), ab == null ? "_mapa" : (string)ab[CIcono], .5f);
        Di(new Rect(74, 0, 500, CabG - 3), ab == null ? T("Mapa", "Map", "地图") : ((Func<string>)ab[CNombre])(), Cartas.Grande, Color.white);
        Di(new Rect(w - 330, 0, 120, CabG - 3), Hora(), Cartas.NormalD, Claro);
        if (Cartas.Boton(new Rect(w - 186, 12, 170, 40), T("Cerrar  (Esc)", "Close  (Esc)", "关闭 (Esc)")))
        {
            Reducir();
            return;
        }
        float y = CabG + 16;
        for (int i = 0; i <= _apps.Count; i++)
        {
            var a = i == 0 ? null : _apps[i - 1];
            string id = a == null ? "mapa" : (string)a[CId];
            var r = new Rect(12, y, LadoG - 24, 64);
            bool si = id == _enG;
            if (si)
                Cartas.Carta(r, true);
            Cartas.App(new Rect(r.x + 10, r.y + 9, 46, 46), a == null ? "_mapa" : (string)a[CIcono], .5f);
            Di(new Rect(r.x + 68, r.y, r.width - 72, 64), a == null ? T("Mapa", "Map", "地图") : ((Func<string>)a[CNombre])(), Cartas.Fuerte, si ? Color.white : Claro);
            if (Cartas.Toca(r))
            {
                Ampliar(id);
                return;
            }
            y += 72;
        }
        if (_enG == "mapa")
            Di(new Rect(18, h - 96, LadoG - 30, 84), T("Rueda: zoom\nArrastrar: mover", "Wheel: zoom\nDrag: move", "滚轮：缩放\n拖动：移动"), Cartas.Normal, Claro);
    }

    // ---------- el mapa del juego, en grande: es una sola imagen y sus marcas ----------
    private struct Marca
    {
        internal Vector2 P, D;
        internal Texture T;
        internal Color C;
        internal float L;
    }

    private static readonly List<Marca> _marcas = new();
    private static float _zm = 4, _proxM;
    private static Vector2 _pan;

    private static void Mapa(Rect r)
    {
        var s = _g._surfaceMap;
        var im = s == null ? null : s.GetComponent<Image>() ?? s.GetComponentInChildren<Image>(true);
        var t = im?.sprite?.texture;
        if (t == null)
        {
            Di(r, T("Sin señal", "No signal", "无信号"), Cartas.Grande, Claro);
            return;
        }
        var m = im.rectTransform;
        float lm = m.rect.width, l = Mathf.Max(r.width, r.height) * _zm, u = l / lm;
        var yo = -m.anchoredPosition / Mathf.Max(.01f, m.localScale.x);      // el juego corre el mapa para dejar al jugador en el centro
        var c = r.center + _pan;
        Caja(r, new Color(.10f, .16f, .20f));
        Vector2 En(Vector2 q) => new(c.x + (q.x - yo.x) * u, c.y - (q.y - yo.y) * u);
        var o = En(Vector2.zero);
        GUI.color = im.color;
        GUI.DrawTexture(new Rect(o.x - l / 2, o.y - l / 2, l, l), t, ScaleMode.StretchToFill, true);
        GUI.color = Color.white;
        if (Time.unscaledTime > _proxM)
        {
            _proxM = Time.unscaledTime + 1;
            Marcas(m);
        }
        foreach (var x in _marcas)
        {
            var q = En(x.P) + x.D;
            {
                GUI.color = x.C;
                GUI.DrawTexture(new Rect(q.x - x.L / 2, q.y - x.L / 2, x.L, x.L), x.T, ScaleMode.ScaleToFit, true);
                GUI.color = Color.white;
            }
        }
        var ma = GUI.matrix;
        GUI.matrix = ma * Matrix4x4.TRS(new Vector3(c.x, c.y, 0), Quaternion.Euler(0, 0, LocalPlayer.Transform.eulerAngles.y), Vector3.one);
        var f = Iconos.De("_yo");
        if (f != null)
        {
            Icono(new Rect(-19, -19, 38, 38), f, new Color(0, 0, 0, .8f));
            Icono(new Rect(-15, -15, 30, 30), f, new Color(1f, .92f, .30f));
        }
        GUI.matrix = ma;
    }

    // Solo las que el teléfono ya enseña: lo que no se ha descubierto sigue sin salir.
    private static void Marcas(RectTransform mapa)
    {
        _marcas.Clear();
        var a = _g._gpsLocators;
        var b = _g._gpsLocatorVisuals;
        if (a == null || b == null)
            return;
        float cv = Mathf.Abs(_g._rootCanvas.transform.lossyScale.x), lm = mapa.rect.width;
        var ws = _g._worldSize * 2;
        const float Px = 120;
        for (int i = 0; i < a.Count && i < b.Count; i++)
        {
            var v = b[i];
            if (a[i] == null || v == null || !v.gameObject.activeInHierarchy)
                continue;
            var w = a[i].Position();
            var p = new Vector2(w.x / ws.x * lm, w.z / ws.y * lm);
            float e = Mathf.Abs(v.lossyScale.x) / cv * Px;
            foreach (var g in v.GetComponentsInChildren<Graphic>(false))
            {
                if (!g.enabled || g.color.a < .05f)
                    continue;
                Texture t = g.TryCast<RawImage>()?.texture;
                if (t == null)
                    t = g.TryCast<Image>()?.sprite?.texture;
                if (t == null)
                    continue;
                var d = v.InverseTransformPoint(g.transform.position) * e;
                _marcas.Add(new Marca { P = p, D = new Vector2(d.x, -d.y), T = t, C = g.color, L = g.rectTransform.rect.width * Mathf.Abs(g.transform.lossyScale.x) / cv * Px });
            }
        }
    }
#if PRUEBA
    internal static void DeMapa()
    {
        var s = new System.Text.StringBuilder();
        s.Append($"superficie {_g?._surfaceMap?.name} raíz {_g?._mapRoot?.name} mundo {_g?._worldSize} marcas {_marcas.Count}");
        foreach (var m in _marcas)
            s.Append($"\n{m.P} {m.D} {m.L} {m.T?.name} {m.C}");
        RLog.Msg("[phone] " + s);
    }
#endif
}
