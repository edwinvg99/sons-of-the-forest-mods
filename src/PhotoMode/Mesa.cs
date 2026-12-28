// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// El panel del estudio, a la derecha de la pantalla: filtros, cielo, luz y lente.
using System;
using Comun;
using UnityEngine;
using static Comun.Idioma;
using static Comun.Lienzo;
namespace PhotoMode;

internal static class Mesa
{
    internal static bool Abierta { get; private set; }
    private static int _hoja;
    private static Perilla _tira;
    internal static bool Encima, Pide;
    private const float An = 410;
    internal static bool Tirando =>
    _tira != null;

    internal static void Abrir(bool si)
    {
        Abierta = si;
        _tira = null;
        Encima = false;
        Cursor.visible = si;
        Cursor.lockState = si ? CursorLockMode.None : CursorLockMode.Locked;
    }

    internal static void Paso()
    {
        if (_tira != null && !Input.GetMouseButton(0))
            _tira = null;
        if (Abierta && Cursor.lockState != CursorLockMode.None)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }

    private static float Fila(float x, float y, float w, Perilla p, bool puede = true)
    {
        var e = Event.current;
        float a = puede ? 1 : .35f;
        Di(new Rect(x, y, w - 120, 22), T(p.Es, p.En), Texto, new Color(Claro.r, Claro.g, Claro.b, a));
        string s = p == Estudio.Hora || p == Estudio.Nubes || p == Estudio.Suelo
        ? p.Puesta ? p.Ver(p.V) : p == Estudio.Hora ? T("la real, ", "real, ") + p.Ver(Estudio.HoraReal()) : T("la real", "real")
        : p.Ver(p.V);
        Di(new Rect(x + w - 190, y, p.Puesta ? 166 : 190, 22), s, Derecha, p.Puesta ? Oro : Tenue);
        if (p.Puesta && Boton(new Rect(x + w - 20, y + 2, 20, 18), "×", true))
        {
            p.Quita();
            if (p == Estudio.Hora)
                p.V = Estudio.HoraReal();
        }
        var r = new Rect(x + 8, y + 22, w - 16, 22);
        if (puede
        && e.type == EventType.MouseDown
        && e.button == 0
        && new Rect(x, y + 20, w, 26).Contains(e.mousePosition))
        {
            _tira = p;
            e.Use();
        }
        if (_tira == p)
        {
            float q = Mathf.Clamp01((e.mousePosition.x - r.x) / r.width);
            p.Pon(Mathf.Lerp(p.Min, p.Max, q));
        }
        if (e.type == EventType.Repaint)
            Deslizador(r, Mathf.InverseLerp(p.Min, p.Max, p.V), _tira == p || r.Contains(e.mousePosition));
        return y + 52;
    }

    private static float Si(float x, float y, float w, string s, string nota, bool va, bool puede, Action f)
    {
        var e = Event.current;
        var r = new Rect(x, y, w, 40);
        bool enc = puede && r.Contains(e.mousePosition);
        Di(new Rect(x, y + 1, w - 60, 20), s, Texto, puede ? Claro : Tenue);
        Di(new Rect(x, y + 20, w - 60, 16), nota, Menor, Tenue);
        Interruptor_(new Rect(x + w - 46, y + 8, 44, 24), va, enc);
        if (enc && e.type == EventType.MouseDown && e.button == 0)
        {
            e.Use();
            f();
        }
        return y + 46;
    }

    internal static void Dibujar()
    {
        Estilos();
        var antes = GUI.matrix;
        Escala(out float w, out float h);
        var z = new Rect(w - An - 24, 24, An, h - 48);
        var e = Event.current;
        Encima = z.Contains(e.mousePosition);
        float al = 0;
        int hoja = _hoja;
        al = hoja switch { 0 => 780, 1 => 538, 2 => 462, _ => 506 };
        z.height = Mathf.Min(z.height, al);
        Encima = z.Contains(e.mousePosition);
        Redonda(z, new Color(Fondo.r, Fondo.g, Fondo.b, .90f), true);
        Raya(new Rect(z.x + 12, z.y, z.width - 24, 2));
        float x = z.x + 18, y = z.y + 14, an = z.width - 36;
        Di(new Rect(x, y, 240, 30), T("Estudio de fotos", "Photo studio"), Nombre, Color.white);
        Di(new Rect(x, y, an, 30), T("Tab lo esconde", "Tab hides it"), Derecha, Tenue);
        y += 40;
        string[] hs = { T("Filtros", "Filters"), T("Cielo", "Sky"), T("Luz", "Light"), T("Cámara", "Camera") };
        for (int i = 0; i < 4; i++)
            if (Boton(new Rect(x + i * (an + 6) / 4, y, (an + 6) / 4 - 6, 32), hs[i], true, i == _hoja))
            {
                _hoja = i;
                _tira = null;
            }
        y += 46;
        switch (hoja)
        {
            case 0:
                for (int i = 0; i < Estudio.Filtros.Length; i++)
                {
                    var f = Estudio.Filtros[i];
                    var r = new Rect(x + i % 3 * (an + 8) / 3, y + i / 3 * 50, (an + 8) / 3 - 8, 42);
                    if (Boton(r, "", true, Estudio.Elegido == i))
                    {
                        Estudio.Elegido = i;
                        Estudio.Sucio = true;
                    }
                    Di(new Rect(r.x, r.y + 3, r.width, 24), T(f.Es, f.En), Centro, Color.white);
                    Caja(new Rect(r.x + 12, r.y + 29, (r.width - 24) / 2, 5), f.Uno);
                    Caja(new Rect(r.x + r.width / 2, r.y + 29, (r.width - 24) / 2, 5), f.Dos);
                }
                y += 206;
                foreach (var p in Estudio.DeFiltro)
                    y = Fila(x, y, an, p, p != Estudio.Fuerza || Estudio.Elegido != 0);
                break;
            case 1:
                {
                    string[] cs = { T("El real", "Real"), T("Despejado", "Clear"), T("Nublado", "Cloudy"), T("Llovizna", "Drizzle"), T("Lluvia", "Rain"), T("Aguacero", "Downpour"), T("Nieve", "Snow"), T("Ventisca", "Blizzard") };
                    for (int i = 0; i < 8; i++)
                        if (Boton(new Rect(x + i % 4 * (an + 6) / 4, y + i / 4 * 38, (an + 6) / 4 - 6, 32), cs[i], true, (int)Estudio.Clima == i))
                            Estudio.Pon((Tiempo)i);
                    y += 88;
                    foreach (var p in Estudio.DeCielo)
                        y = Fila(x, y, an, p);
                    Di(new Rect(x, y, an, 34), T("Solo cambia lo que ves. Al salir vuelve el cielo de verdad.", "Only what you see changes. The real sky returns on exit."), Menor, Tenue);
                    break;
                }
            case 2:
                foreach (var p in Estudio.DeLuz)
                    y = Fila(x, y, an, p, p == Estudio.Foco || p == Estudio.Ambiente || Estudio.Foco.V > 0);
                Di(new Rect(x, y, an, 34), T("La luz de estudio apunta a tu personaje.", "The studio light points at your character."), Menor, Tenue);
                break;
            default:
                foreach (var p in Estudio.DeLente)
                    y = Fila(x, y, an, p, p == Estudio.Borroso || Estudio.Borroso.V > 0);
                if (Boton(new Rect(x, y, an, 32), T("Enfocar a mi personaje", "Focus on my character"), Estudio.Borroso.V > 0))
                    Pide = true;
                y += 46;
                y = Si(x, y, an, T("Gráficos al máximo", "Maximum graphics"), T("Solo durante la foto. Baja los FPS; al salir vuelven los tuyos.", "Only for the photo. Lowers FPS; yours return on exit."), Estudio.Lindo, true, () => Estudio.Embellecer(!Estudio.Lindo));
                y = Si(x, y, an, T("Congelar el mundo", "Freeze the world"), Estudio.Solo
                ? T("Todo queda quieto mientras tomas la foto.", "Everything stays still while you shoot.")
                : T("Solo cuando juegas sin nadie más.", "Only when you play alone."), Estudio.Congelado, Estudio.Solo, () => Estudio.Congelar(!Estudio.Congelado));
                y = Si(x, y, an, T("Franjas de cine", "Cinema bars"), T("Salen en la foto.", "They appear in the photo."), Estudio.Franjas, true, () => Estudio.Franjas = !Estudio.Franjas);
                y = Si(x, y, an, T("Cuadrícula", "Grid"), T("Para encuadrar. No sale en la foto.", "To frame the shot. Not in the photo."), Estudio.Guia, true, () => Estudio.Guia = !Estudio.Guia);
                break;
        }
        y = z.yMax - 50;
        float m = (an - 8) / 2;
        if (Estudio.HayMemo)
        {
            if (Boton(new Rect(x, y, m, 36), T("Repetir lo último", "Repeat last look"), true))
                Estudio.Repetir();
        }
        else if (Boton(new Rect(x, y, m, 36), T("Quitar todo", "Clear all"), Estudio.Tocado))
        {
            Estudio.Limpiar();
            Estudio.Hora.V = Estudio.HoraReal();
        }
        if (Boton(new Rect(x + m + 8, y, m, 36), T("Tomar la foto", "Take the photo"), true, true))
        {
            e.type = EventType.Used;
            Camarografo.Instancia.Disparar();
        }
        if (Encima && e.type == EventType.MouseDown) e.Use();
        GUI.matrix = antes;
        GUI.color = Color.white;
    }

    /// <summary>Lo que va sobre la imagen: las franjas (salen en la foto) y la cuadrícula (no sale).</summary>
    internal static void Marco(bool foto)
    {
        float w = Screen.width, h = Screen.height;
        if (Estudio.Franjas)
        {
            float f = Mathf.Max(0, (h - w / 2.39f) / 2);
            Caja(new Rect(0, 0, w, f), Color.black);
            Caja(new Rect(0, h - f, w, f), Color.black);
        }
        if (foto || !Estudio.Guia)
            return;
        var c = new Color(1, 1, 1, .28f);
        for (int i = 1; i < 3; i++)
        {
            Caja(new Rect(w * i / 3, 0, 1, h), c);
            Caja(new Rect(0, h * i / 3, w, 1), c);
        }
    }
}
