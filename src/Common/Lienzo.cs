// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// Lo que comparten las ventanas de los mods: cajas, letras, botones y bloquear al jugador mientras están abiertas.
using System;
using Sons.Input;
using TheForest.Utils;
using UnityEngine;
namespace Comun;

internal static class Lienzo
{
    // Azul metálico y morado. «Oro» es el color que resalta: conserva el nombre porque lo usan todas las ventanas.
    internal static readonly Color Fondo = new(.045f, .052f, .088f, .975f), Tarjeta = new(.085f, .098f, .155f, 1f), Viva = new(.140f, .158f, .262f, 1f), Oro = new(.56f, .64f, 1f), Morado = new(.72f, .52f, 1f), Tenue = new(.60f, .65f, .78f), Claro = new(.84f, .87f, .95f), Verde = new(.42f, .86f, .62f), Rojo = new(1f, .45f, .47f), Azul = new(.40f, .76f, 1f), Ambar = new(.86f, .68f, 1f);
    internal static GUIStyle Titulo, Nombre, Texto, Centro, Derecha, Numero, Menor, MenorC, Parrafo;

    internal static void Estilos()
    {
        if (Titulo != null)
            return;
        GUIStyle E(int s, TextAnchor a, bool n, bool w = false) => new(GUI.skin.label) { fontSize = s, alignment = a, fontStyle = n ? FontStyle.Bold : FontStyle.Normal, wordWrap = w, padding = new RectOffset(0, 0, 0, 0), margin = new RectOffset(0, 0, 0, 0) };
        Titulo = E(25, TextAnchor.MiddleLeft, true);
        Nombre = E(18, TextAnchor.MiddleLeft, true);
        Texto = E(14, TextAnchor.MiddleLeft, false);
        Centro = E(14, TextAnchor.MiddleCenter, true);
        Derecha = E(14, TextAnchor.MiddleRight, false);
        Numero = E(26, TextAnchor.MiddleCenter, true);
        Menor = E(12, TextAnchor.MiddleLeft, false);
        MenorC = E(12, TextAnchor.MiddleCenter, false);
        Parrafo = E(14, TextAnchor.UpperLeft, false, true);
    }

    internal static void Caja(Rect r, Color c)
    {
        GUI.color = c;
        GUI.DrawTexture(r, Texture2D.whiteTexture);
        GUI.color = Color.white;
    }

    internal static void Di(Rect r, string s, GUIStyle e, Color c)
    {
        GUI.color = c;
        GUI.Label(r, s, e);
        GUI.color = Color.white;
    }

    /// <summary>Con sombra, para leerse sobre el mundo.</summary>
    internal static void DiS(Rect r, string s, GUIStyle e, Color c)
    {
        Di(new Rect(r.x + 1, r.y + 1, r.width, r.height), s, e, new Color(0, 0, 0, .85f * c.a));
        Di(r, s, e, c);
    }
#if PRUEBA
    /// <summary>Solo en pruebas: pulsa el botón con ese texto (el número k si hay varios) como si fuera un clic.</summary>
    internal static string Pulsa;
    internal static int PulsaK;
#endif
    internal static bool Boton(Rect r, string s, bool puede, bool puesto = false)
    {
#if PRUEBA
        if (Pulsa != null
            && puede
            && Event.current.type == EventType.Repaint
            && s.StartsWith(Pulsa)
            && PulsaK-- == 0)
        {
            Pulsa = null;
            RedLoader.RLog.Msg("[NocheRoja] pulsado " + s);
            return true;
        }
#endif

        var e = Event.current;
        bool enc = puede && r.Contains(e.mousePosition);
        if (puesto)
            Brillo(r);
        else
            Redonda(r, !puede ? new Color(.105f, .115f, .165f)
            : enc ? new Color(.27f, .30f, .54f)
            : new Color(.165f, .190f, .310f));
        Di(r, s, Centro, puesto || puede ? Color.white : new Color(.42f, .45f, .56f));
        if (!enc || e.type != EventType.MouseDown || e.button != 0)
            return false;
        e.Use();
        return true;
    }

    // ---------- esquinas redondas y el degradado azul a morado ----------
    private static GUIStyle _red, _redG, _bri;
    private static Texture2D _ficha;

    private static float Borde(int x, int y, int an, int al, float r)
    {
        float dx = Mathf.Max(0, Mathf.Max(r - x - .5f, x + .5f - (an - r))), dy = Mathf.Max(0, Mathf.Max(r - y - .5f, y + .5f - (al - r)));
        return Mathf.Clamp01(r - Mathf.Sqrt(dx * dx + dy * dy) + .5f);
    }

    internal static Texture2D Haz(int an, int al, float r, Func<float, float, Color> c, Func<float, float, float> alfa = null)
    {
        var p = new Color32[an * al];
        for (int y = 0; y < al; y++)
            for (int x = 0; x < an; x++)
            {
                var q = c(x / (an - 1f), al < 2 ? 0 : y / (al - 1f));
                q.a = r > 0 ? Borde(x, y, an, al, r) : alfa != null ? alfa(x / (an - 1f), y / (al - 1f)) : 1;
                p[y * an + x] = q;
            }
        var t = new Texture2D(an, al, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp };
        t.SetPixels32(p);
        t.Apply(false, true);
        return t;
    }

    internal static GUIStyle Nueve(Texture2D t, int b)
    {
        var s = new GUIStyle { border = new RectOffset(b, b, b, b) };
        s.normal.background = t;
        return s;
    }

    private static readonly Color Uno = new(.27f, .42f, .95f), Dos = new(.58f, .32f, .93f);

    internal static void Redonda(Rect r, Color c, bool grande = false)
    {
        _red ??= Nueve(Haz(20, 20, 6, (_, _) => Color.white), 8);
        _redG ??= Nueve(Haz(36, 36, 12, (_, _) => Color.white), 15);
        GUI.color = c;
        GUI.Label(r, "", grande ? _redG : _red);
        GUI.color = Color.white;
    }

    /// <summary>Lo escogido: azul metálico que pasa a morado.</summary>
    internal static void Brillo(Rect r, float a = 1)
    {
        _bri ??= Nueve(Haz(128, 24, 6, (x, y) => Color.Lerp(Uno, Dos, x) * (.90f + .16f * y)), 8);
        GUI.color = new Color(1, 1, 1, a);
        GUI.Label(r, "", _bri);
        GUI.color = Color.white;
    }

    private static Texture2D _raya;

    internal static void Raya(Rect r)
    {
        if (_raya == null)
            _raya = Haz(128, 1, 0, (x, _) => Color.Lerp(Uno, Dos, x) * 1.15f);
        GUI.DrawTexture(r, _raya);
    }

    /// <summary>La ficha de un icono, con el brillo del metal arriba. «v» va del azul (0) al morado (1).</summary>
    internal static void Ficha(Rect r, float v, float luz = 1)
    {
        if (_ficha == null)
            _ficha = Haz(96, 96, 24, (x, y) => Color.white * (.70f + .32f * Mathf.SmoothStep(0, 1, y)));
        GUI.color = Color.Lerp(new Color(.22f, .50f, .98f), new Color(.64f, .34f, .96f), v) * luz;
        GUI.DrawTexture(r, _ficha);
        GUI.color = Color.white;
    }

    private static GUIStyle _past, _fina;
    private static Texture2D _bola;

    private static void Bola(Rect r, Color c)
    {
        if (_bola == null)
            _bola = Haz(48, 48, 24, (_, _) => Color.white);
        GUI.color = c;
        GUI.DrawTexture(r, _bola);
        GUI.color = Color.white;
    }

    /// <summary>Prendido a la derecha en azul; apagado a la izquierda en gris. Mide 44 por 24.</summary>
    internal static void Interruptor_(Rect r, bool va, bool enc)
    {
        _past ??= Nueve(Haz(26, 24, 12, (_, _) => Color.white), 12);
        GUI.color = va
        ? Color.Lerp(Uno, Dos, .35f) * (enc ? 1.15f : 1)
        : new Color(.25f, .28f, .40f) * (enc ? 1.2f : 1);
        GUI.Label(r, "", _past);
        GUI.color = Color.white;
        Bola(new Rect(va ? r.xMax - 21 : r.x + 3, r.y + 3, 18, 18), va ? Color.white : new Color(.72f, .76f, .88f));
    }

    internal static void Deslizador(Rect r, float v, bool enc)
    {
        _fina ??= Nueve(Haz(10, 8, 4, (_, _) => Color.white), 4);
        float y = r.y + r.height / 2 - 4;
        GUI.color = new Color(1, 1, 1, .12f);
        GUI.Label(new Rect(r.x, y, r.width, 8), "", _fina);
        GUI.color = Color.Lerp(Uno, Dos, v) * 1.1f;
        if (v > .015f)
            GUI.Label(new Rect(r.x, y, Mathf.Max(9, r.width * v), 8), "", _fina);
        GUI.color = Color.white;
        float d = enc ? 20 : 16;
        Bola(new Rect(r.x + r.width * v - d / 2, y + 4 - d / 2, d, d), Color.white);
    }

    internal static bool Barra(Rect r, float v, Color c)
    {
        Caja(r, new Color(1, 1, 1, .10f));
        Caja(new Rect(r.x, r.y, r.width * Mathf.Clamp01(v), r.height), c);
        return true;
    }

    internal static void Icono(Rect r, Texture t, Color c)
    {
        if (t == null)
            return;
        GUI.color = c;
        GUI.DrawTexture(r, t, ScaleMode.ScaleToFit);
        GUI.color = Color.white;
    }

    internal static void Soltar(bool abierta)
    {
        try
        {
            InputSystem.SetState(InputState.Locked, abierta);
        }
        catch { }
        Cursor.visible = abierta;
        Cursor.lockState = abierta ? CursorLockMode.None : CursorLockMode.Locked;
    }

    /// <summary>El tamaño de la letra según la pantalla, y el lienzo que queda.</summary>
    internal static float Escala(out float ancho, out float alto)
    {
        float k = Mathf.Max(.8f, Screen.height / 1080f);
        ancho = Screen.width / k;
        alto = Screen.height / k;
        GUI.matrix = Matrix4x4.Scale(new Vector3(k, k, 1));
        return k;
    }
}
