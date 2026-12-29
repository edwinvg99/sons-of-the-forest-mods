// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// Las piezas con que se arman las pantallas del celular: tarjetas en rejilla, fotos, medidas e iconos. Todo se acomoda al ancho que haya. Las texturas se hacen una sola vez.
using System;
using System.Collections.Generic;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;
using static Comun.Lienzo;
namespace Comun;

internal static class Cartas
{
    /// <summary>Margen de la página y espacio entre tarjetas.</summary>
    internal const float M = 16, G = 12;
    internal static readonly Color Bien = new(.36f, .86f, .60f), Agua = new(.42f, .70f, 1f), Lisa = new(.080f, .094f, .160f), Alta = new(.125f, .142f, .245f), Filo = new(.165f, .190f, .310f), Suave = new(.74f, .79f, .92f);
    private static GUIStyle _pil, _bar, _uno, _dos, _tres, _cua, _nd, _nc;
    private static Texture2D _pag, _luz;

    /// <summary>Número grande, texto fuerte, texto corriente y texto pequeño. El renglón largo pasa al siguiente en vez de salirse.</summary>
    internal static GUIStyle Grande
    {
        get
        {
            Hazlos();
            return _uno;
        }
    }

    internal static GUIStyle Fuerte
    {
        get
        {
            Hazlos();
            return _dos;
        }
    }

    internal static GUIStyle Normal
    {
        get
        {
            Hazlos();
            return _tres;
        }
    }

    internal static GUIStyle Chica
    {
        get
        {
            Hazlos();
            return _cua;
        }
    }

    internal static GUIStyle NormalD
    {
        get
        {
            Hazlos();
            return _nd;
        }
    }

    internal static GUIStyle NormalC
    {
        get
        {
            Hazlos();
            return _nc;
        }
    }

    private static void Hazlos()
    {
        if (_uno != null)
            return;
        Estilos();
        _uno = new GUIStyle(Titulo) { fontSize = 38 };
        _dos = new GUIStyle(Titulo) { fontSize = 25, wordWrap = true, clipping = TextClipping.Clip };
        _tres = new GUIStyle(Texto) { fontSize = 23, wordWrap = true, clipping = TextClipping.Clip };
        _cua = new GUIStyle(Texto) { fontSize = 21, fontStyle = FontStyle.Bold };
        _nd = new GUIStyle(_tres) { alignment = TextAnchor.MiddleRight };
        _nc = new GUIStyle(_tres) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
    }

    // ---------- fotos ----------
    private static readonly Dictionary<string, Texture2D> _lam = new();

    internal static Texture2D Lamina(string n)
    {
        if (_lam.TryGetValue(n, out var t) && t != null)
            return t;
        using var s = typeof(Cartas).Assembly.GetManifestResourceStream(n);
        if (s == null)
            return null;
        var b = new byte[s.Length];
        for (int k = 0, q; k < b.Length && (q = s.Read(b, k, b.Length - k)) > 0; k += q) { }
        t = new Texture2D(2, 2, TextureFormat.RGBA32, false) { name = "edwingg_" + n, hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear };
        ImageConversion.LoadImage(t, (Il2CppStructArray<byte>)b, false);
        return _lam[n] = t;
    }

    /// <summary>La foto número «k» de una lámina de «col» columnas, en una textura propia: en este juego no se puede dibujar solo un pedazo de otra.</summary>
    private static Texture2D Tajada(string n, int col, int lado, int k)
    {
        string c = n + k;
        if (_lam.TryGetValue(c, out var t) && t != null)
            return t;
        var a = Lamina(n);
        if (a == null)
            return null;
        int y = a.height - (k / col + 1) * lado;
        if (y < 0)
            return null;
        var p = a.GetPixels(k % col * lado, y, lado, lado, 0);
        t = new Texture2D(lado, lado, TextureFormat.RGBA32, true) { name = "edwingg_" + c, hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear };
        t.SetPixels(p);
        t.Apply(true, true);
        return _lam[c] = t;
    }

    /// <summary>La foto número «k» de este mod (fichas.png, de a 8 por fila).</summary>
    internal static Texture Ficha_(int k) => Tajada("fichas.png", 8, 128, k);

    /// <summary>La foto en su cuadro, con una luz del color de como va.</summary>
    internal static void Cuadro(Rect r, Texture f, Color c, Color? tinte = null)
    {
        if (_luz == null)
            _luz = Haz(64, 64, 0, (_, _) => Color.white, (x, y) => Mathf.Pow(Mathf.Clamp01(1 - Mathf.Sqrt((x - .5f) * (x - .5f) + (y - .45f) * (y - .45f)) * 2), 1.4f));
        Redonda(r, new Color(.045f, .054f, .100f), true);
        GUI.color = new Color(c.r, c.g, c.b, .34f);
        GUI.DrawTexture(r, _luz);
        GUI.color = Color.white;
        Icono(new Rect(r.x + 7, r.y + 7, r.width - 14, r.height - 14), f, tinte ?? Color.white);
    }

    // ---------- tarjetas ----------
    internal static void Pagina(float an, float al)
    {
        if (_pag == null)
            _pag = Haz(2, 64, 0, (_, y) => Color.Lerp(new Color(.020f, .024f, .050f), new Color(.052f, .060f, .122f), y));
        GUI.DrawTexture(new Rect(0, 0, an, al), _pag);
    }

    internal static void Carta(Rect r, bool si = false)
    {
        if (si)
        {
            Brillo(new Rect(r.x - 4, r.y - 4, r.width + 8, r.height + 8));
            Redonda(r, Alta, true);
        }
        else
        {
            Redonda(r, Filo, true);
            Redonda(new Rect(r.x + 1.5f, r.y + 1.5f, r.width - 3, r.height - 3), Lisa, true);
        }
    }

    /// <summary>Una etiqueta redonda. Devuelve lo que ocupó de ancho.</summary>
    internal static float Pildora(float x, float y, string s, Color c, float tope = 400)
    {
        Hazlos();
        _pil ??= Nueve(Haz(36, 34, 17, (_, _) => Color.white), 17);
        float w = Mathf.Min(tope, _cua.CalcSize(new GUIContent(s)).x + 22);
        GUI.color = new Color(c.r, c.g, c.b, .20f);
        GUI.Label(new Rect(x, y, w, 34), "", _pil);
        GUI.color = Color.white;
        Di(new Rect(x + 11, y, w - 13, 34), s, _cua, Color.Lerp(c, Color.white, .35f));
        return w;
    }

    internal static void Medida(Rect r, float v, Color c)
    {
        _bar ??= Nueve(Haz(10, 8, 4, (_, _) => Color.white), 4);
        GUI.color = new Color(1, 1, 1, .11f);
        GUI.Label(r, "", _bar);
        if (v > .01f)
        {
            GUI.color = c;
            GUI.Label(new Rect(r.x, r.y, Mathf.Max(9, r.width * Mathf.Clamp01(v)), r.height), "", _bar);
        }
        GUI.color = Color.white;
    }

    /// <summary>Los datos de arriba: un número y qué es, repartidos en el ancho.</summary>
    internal static float Datos(float an, float y, params (string N, string Q, Color C)[] l)
    {
        Hazlos();
        float w = (an - 2 * M - (l.Length - 1) * G) / l.Length;
        for (int i = 0; i < l.Length; i++)
        {
            var r = new Rect(M + i * (w + G), y, w, 92);
            Carta(r);
            Di(new Rect(r.x + 14, r.y + 8, w - 20, 44), l[i].N, _uno, l[i].C);
            Di(new Rect(r.x + 14, r.y + 54, w - 18, 28), l[i].Q, _cua, Suave);
        }
        return y + 92 + G;
    }

    /// <summary>Lo de arriba de una tarjeta: la foto, cuántas son y cómo van. Devuelve dónde sigue lo demás.</summary>
    internal static float Cosa(Rect r, Texture f, int n, string dice, Color c, Color? tinte = null)
    {
        Hazlos();
        Carta(r);
        Cuadro(new Rect(r.x + 12, r.y + 12, 84, 84), f, c, tinte);
        if (n > 1)
            Di(new Rect(r.x + 108, r.y + 12, r.width - 114, 48), "× " + n, _uno, Color.white);
        float y = r.y + 102, w = r.width - 24;
        if (_cua.CalcSize(new GUIContent(dice)).x + 22 <= w)
        {
            Pildora(r.x + 12, y + 2, dice, c, w);
            return y + 42;
        }
        Di(new Rect(r.x + 14, y, w, 56), dice, _tres, Color.Lerp(c, Color.white, .3f));
        return y + 58;
    }

    /// <summary>Un clic encima, en el panel grande. En el celular no hay cursor: siempre dice que no.</summary>
    internal static bool Toca(Rect r)
    {
        var e = Event.current;
        return Telefono.Ampliada && e.type == EventType.MouseDown && r.Contains(e.mousePosition);
    }

    internal static bool Boton(Rect r, string s, bool puesto = false)
    {
        Hazlos();
        if (puesto)
            Brillo(r);
        else
            Redonda(r, new Color(.165f, .190f, .310f));
        Di(r, s, _nc, Color.white);
        return Toca(r);
    }

    /// <summary>Reparte «n» tarjetas en las columnas que quepan (ninguna más angosta que «ancho») y pinta solo las que se ven. «fila» es la primera a la vista.</summary>
    internal static void Rejilla(float an, float y, float al, int n, float ancho, float alto, ref int fila, out int tope, Action<int, Rect> pinta)
    {
        int col = Columnas(an, ancho), filas = (n + col - 1) / col, caben = Mathf.Max(1, (int)((al - y - 4 + G) / (alto + G)));
        tope = Mathf.Max(0, filas - caben);
        fila = Mathf.Clamp(fila, 0, tope);
        float w = (an - 2 * M - (col - 1) * G) / col;
        for (int i = fila * col; i < n && i < (fila + caben) * col; i++)
            pinta(i, new Rect(M + i % col * (w + G), y + (i / col - fila) * (alto + G), w, alto));
        Telefono.Riel(an, y, caben * (alto + G) - G, fila, tope);
    }

    internal static int Columnas(float an, float ancho) => Mathf.Max(1, (int)((an - 2 * M + G) / (ancho + G)));

    // ---------- los iconos de las apps ----------
    private static readonly string[] _apps = { "_mapa", "_ajustes", "_camara", "_energia", "Agricultura" };

    /// <summary>El icono a color de una app. La que no lo tenga lleva su dibujo sobre una ficha del mismo estilo.</summary>
    internal static void App(Rect r, string icono, float v)
    {
        int k = Array.IndexOf(_apps, icono);
        var t = k < 0 ? null : Tajada("apps.png", _apps.Length, 192, k);
        if (t != null)
        {
            Icono(r, t, Color.white);
            return;
        }
        Ficha(r, v);
        float b = r.width * .2f;
        Icono(new Rect(r.x + b, r.y + b, r.width - 2 * b, r.height - 2 * b), Iconos.De(icono), Color.white);
    }
}
