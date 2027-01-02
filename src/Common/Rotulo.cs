// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// El letrero pequeño que sale arriba al empuñar un arma: de qué está hecha, qué encanto lleva. Cada mod dice lo suyo y lo dibuja uno solo.
using System;
using System.Collections.Generic;
using System.Linq;
using TheForest.Utils;
using UnityEngine;
namespace Comun;

internal static class Rotulo
{
    private const string Sitio = "edwingg.rotulo";
    private const float Dura = 5f;
    private static int _yo = int.MaxValue;

    private static SortedDictionary<int, Func<int, string>> Todos
    {
        get
        {
            if (AppDomain.CurrentDomain.GetData(Sitio) is SortedDictionary<int, Func<int, string>> d)
                return d;
            d = new();
            AppDomain.CurrentDomain.SetData(Sitio, d);
            return d;
        }
    }

    /// <summary>orden: 1 material, 2 encantos, 3 camuflaje. Lo que devuelve es un texto con color, o null si no hay nada que decir.</summary>
    internal static void Crear(int orden, Func<int, string> dice)
    {
        _yo = orden;
        Todos[orden] = dice;
    }

    internal static string Hex(Color c) =>
        $"{(int)(Mathf.Clamp01(c.r) * 255):X2}{(int)(Mathf.Clamp01(c.g) * 255):X2}{(int)(Mathf.Clamp01(c.b) * 255):X2}";
    private static bool _dicho;
    private static int _mano = -1;
    private static float _prox, _desde = -99f, _mira;
    private static string _texto;
    private static GUIStyle _e;

    private static bool Manda
    {
        get
        {
            foreach (var k in Todos.Keys) return k == _yo;
            return false;
        }
    }

    /// <summary>Cambió algo del arma que llevas puesta (la bañaste, la encantaste): se vuelve a mostrar.</summary>
    internal static void Otra() =>
        AppDomain.CurrentDomain.SetData(Sitio + ".v", Time.unscaledTime);
    private static object _v;

    internal static void Paso()
    {
        float t = Time.unscaledTime;
        if (t < _prox)
            return;
        _prox = t + .15f;
        if (!Manda)
            return;
        if (LocalPlayer.Transform == null || LocalPlayer.Inventory == null)
        {
            _mano = -1;
            _texto = null;
            return;
        }
        int h = 0;
        try
        {
            var r = LocalPlayer.Inventory.RightHandItem;
            if (r != null)
                h = r._itemID;
        }
        catch { }
        var v = AppDomain.CurrentDomain.GetData(Sitio + ".v");
        if (h != _mano || !Equals(v, _v))
        {
            _mano = h;
            _v = v;
            _mira = t + .35f;
            if (h == 0)
                _texto = null;
        }
        if (_mira == 0 || t < _mira || LocalPlayer.IsInInventory)
            return;
        _mira = 0;
        var l = new List<string>();
        if (h != 0)
            foreach (var f in Todos.Values)
            {
                string s = null;
                try
                {
                    s = f(h);
                }
                catch (Exception ex)
                {
                    if (!_dicho)
                    {
                        _dicho = true;
                        RedLoader.RLog.Warning("[Rotulo] " + ex);
                    }
                }
                if (!string.IsNullOrEmpty(s))
                    l.Add(s);
            }
        if (l.Count == 0)
        {
            _texto = null;
            return;
        }
        string n = "";
        try
        {
            if (Sons.Items.Core.ItemDatabaseManager.TryFindItemById(h, out var d) && d != null)
                n = d.UiData?.GetTitleLocalized() ?? d.Name;
        }
        catch { }
        _texto = $"<b>{n}</b><color=#aeb8d0>  ·  </color>" + string.Join("<color=#aeb8d0>  ·  </color>", l);
        _desde = t;
    }

    private static Texture2D _fondo;

    /// <summary>Una franja oscura que se pierde hacia los lados.</summary>
    private static Texture2D Fondo()
    {
        if (_fondo != null)
            return _fondo;
        _fondo = new Texture2D(64, 1, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp };
        for (int i = 0; i < 64; i++)
        {
            float f = Mathf.Min(i, 63 - i) / 14f;
            _fondo.SetPixel(i, 0, new Color(1, 1, 1, Mathf.SmoothStep(0, 1, f)));
        }
        _fondo.Apply();
        return _fondo;
    }

    /// <summary>Para los mods que solo prenden su pantalla cuando hay algo que dibujar.</summary>
    internal static bool Visible => _texto != null && Time.unscaledTime - _desde <= Dura + .1f;
    internal static string Estado() =>
        $"yo {_yo} manda {Manda} mano {_mano} mira {_mira} texto {_texto} desde {Time.unscaledTime - _desde:F1}";

    internal static void Dibujar()
    {
        if (_texto == null || Event.current.type != EventType.Repaint)
            return;
        float t = Time.unscaledTime - _desde;
        if (t > Dura || t < 0)
        {
            _texto = null;
            return;
        }
        if (LocalPlayer.IsInInventory)
            return;
        float k = Mathf.Clamp(Screen.height / 1080f, .8f, 2f) * 2f, a = Mathf.Clamp01(Mathf.Min(t / .25f, (Dura - t) / .9f));
        _e ??= new GUIStyle(GUI.skin.label) { richText = true, alignment = TextAnchor.MiddleCenter, wordWrap = false };
        _e.fontSize = (int)(14 * k);
        var c = new GUIContent(_texto);
        float w = _e.CalcSize(c).x, tope = Screen.width * .9f;
        if (w > tope)
        {
            k *= tope / w;
            _e.fontSize = (int)(14 * k);
            w = _e.CalcSize(c).x;
        }
        w += 30 * k;
        float h = 26 * k;
        var r = new Rect((Screen.width - w) / 2, 12 * k - (1 - Mathf.Clamp01(t / .25f)) * 10 * k, w, h);
        var g = GUI.color;
        GUI.color = new Color(.05f, .06f, .09f, .62f * a);
        GUI.DrawTexture(new Rect(r.x - r.width * .25f, r.y, r.width * 1.5f, r.height), Fondo());
        GUI.color = new Color(1, 1, 1, a);
        GUI.Label(r, c, _e);
        GUI.color = g;
    }
}
