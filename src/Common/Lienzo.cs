// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// Lo que comparten las ventanas de los mods: cajas, letras, botones y bloquear al jugador mientras están abiertas.
using System;
using Sons.Input;
using TheForest.Utils;
using UnityEngine;
namespace Comun;

internal static class Lienzo
{
    internal static readonly Color Fondo = new(.075f, .068f, .055f, .97f), Tarjeta = new(.125f, .115f, .092f, 1f), Viva = new(.20f, .19f, .115f, 1f), Oro = new(.93f, .74f, .36f), Tenue = new(.68f, .66f, .60f), Claro = new(.86f, .84f, .78f), Verde = new(.52f, .82f, .42f), Rojo = new(.94f, .45f, .34f), Azul = new(.42f, .70f, .96f), Ambar = new(.96f, .70f, .32f);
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

    internal static bool Boton(Rect r, string s, bool puede, bool puesto = false)
    {
        var e = Event.current;
        bool enc = puede && r.Contains(e.mousePosition);
        Caja(r, puesto ? Oro
        : !puede ? new Color(.17f, .16f, .14f)
        : enc ? new Color(.40f, .34f, .20f)
        : new Color(.28f, .25f, .17f));
        Di(r, s, Centro, puesto ? new Color(.12f, .10f, .05f) : puede ? Color.white : new Color(.45f, .44f, .41f));
        if (!enc || e.type != EventType.MouseDown || e.button != 0)
            return false;
        e.Use();
        return true;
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
