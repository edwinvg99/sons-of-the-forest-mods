// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// El buscador de las listas de cosas: se escribe el nombre o se toca una clase. Lo usan las máquinas, los almacenes, las cintas y el yunque.
using System;
using System.Collections.Generic;
using System.Linq;
using Comun;
using Sons.Items.Core;
using UnityEngine;
using static Comun.Idioma;
using static Comun.Lienzo;
namespace Ingenieria;

internal enum Clase { Todo, Tengo, Electronica, Metal, Armas, Material, Comida }
internal static class Buscador
{
    internal static string Que = "";
    internal static Clase De_;
    private static bool _escribe;
    private static int _cuadro;
    internal static bool Usa =>
    Que.Length > 0 || De_ != Clase.Todo;

    internal static void Nuevo()
    {
        Que = "";
        De_ = Clase.Todo;
        _escribe = false;
    }

    /// <summary>Se llama una vez por cuadro con la ventana abierta. Dice si las teclas son para escribir: entonces la ventana no se cierra.</summary>
    internal static bool Paso()
    {
        if (!_escribe)
            return false;
        if (Time.frameCount - _cuadro > 3)
        {
            _escribe = false;
            return false;
        }     // ya no se ve la barra: se fue a otra pestaña
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (Que.Length > 0)
                Que = "";
            else _escribe = false;
            return true;
        }
        foreach (char c in Input.inputString ?? "")
        {
            if (c == '\b')
            {
                if (Que.Length > 0)
                    Que = Que[..^1];
            }
            else if (c is '\n' or '\r')
            {
                _escribe = false;
                return true;
            }
            else if (!char.IsControl(c) && (c != ' ' || Que.Length > 0) && Que.Length < 22)
                Que += c;
        }
        return true;
    }

    private static string Nom(Clase c) =>
        c switch { Clase.Todo => T("Todo", "All", "全部"), Clase.Tengo => T("Ya puedo", "Ready", "可制作"), Clase.Electronica => T("Electrónica", "Electronics", "电子"), Clase.Metal => T("Metal", "Metal", "金属"), Clase.Armas => T("Armas", "Weapons", "武器"), Clase.Material => T("Materiales", "Materials", "材料"), _ => T("Comida", "Food", "食物") };
    private static readonly Clase[] _maquina = { Clase.Todo, Clase.Tengo, Clase.Electronica, Clase.Metal, Clase.Armas, Clase.Material }, _todas = { Clase.Todo, Clase.Tengo, Clase.Electronica, Clase.Metal, Clase.Armas, Clase.Material, Clase.Comida };

    private static void Caja_(Rect r, ref int pag)
    {
        _cuadro = Time.frameCount;
        var e = Event.current;
        if (e.type == EventType.MouseDown && e.button == 0)
        {
            bool si = r.Contains(e.mousePosition);
            if (si && !_escribe)
                Ruidos.Golpe("clic", .5f);
            _escribe = si;
        }
        bool pinta = _escribe || Que.Length > 0;
        Redonda(r, _escribe ? new Color(.150f, .172f, .290f) : new Color(.090f, .104f, .172f));
        Icono(new Rect(r.x + 8, r.y + (r.height - 17) / 2, 17, 17), Iconos.De("_lupa"), Oro);
        Di(new Rect(r.x + 32, r.y, r.width - 62, r.height), pinta
            ? Que + (_escribe && Time.unscaledTime % 1f < .5f ? "|" : "")
            : T("Buscar por nombre", "Search by name", "按名称搜索"), Texto, pinta ? Color.white : Tenue);
        if (Que.Length > 0 && Boton(new Rect(r.xMax - 28, r.y + (r.height - 22) / 2, 22, 22), "×", true))
        {
            Que = "";
            pag = 0;
        }
        if (_antes != Que)
        {
            _antes = Que;
            pag = 0;
        }
    }

    private static string _antes = "";

    private static void Clases(Rect r, Clase[] l, int col, ref int pag, bool lleva)
    {
        float w = (r.width - (col - 1) * 5) / col;
        string N(Clase c) => lleva && c == Clase.Tengo ? T("Llevo", "Carried", "携带") : Nom(c);
        bool una = l.Length <= col;
        float Pesa(string s) => Mathf.Max(5, s.Length) + 2.5f;
        float x = r.x, por = una ? (r.width - (col - 1) * 5) / l.Sum(c => Pesa(N(c))) : 0;
        for (int i = 0; i < l.Length; i++)
        {
            string n = N(l[i]);
            float an = una ? por * Pesa(n) : w;
            var q = una
            ? new Rect(x, r.y, an, 25)
            : new Rect(r.x + i % col * (w + 5), r.y + i / col * 29, w, 25);
            x += an + 5;
            if (!Boton(q, n, true, De_ == l[i]))
                continue;
            De_ = l[i];
            pag = 0;
            Ruidos.Golpe("clic", .6f);
        }
    }

    internal const float Alto = 98;

    /// <summary>La barra angosta de una máquina: arriba se escribe, abajo las clases en dos filas.</summary>
    internal static void Barra(Rect z, ref int pag)
    {
        Caja_(new Rect(z.x + 12, z.y + 46, z.width - 24, 30), ref pag);
        Clases(new Rect(z.x + 12, z.y + 82, z.width - 24, 54), _maquina, 3, ref pag, false);
    }

    /// <summary>La barra larga, en un solo renglón.</summary>
    internal static void Larga(Rect z, ref int pag)
    {
        float w = Mathf.Min(200, z.width * .3f);
        Caja_(new Rect(z.x, z.y, w, 27), ref pag);
        Clases(new Rect(z.x + w + 8, z.y + 1, z.width - w - 8, 25), _todas, 7, ref pag, true);
    }

    private static readonly Dictionary<int, string> _llano = new();
    private static string _idi;

    private static string Llano(int id)
    {
        if (_idi != Idi)
        {
            _idi = Idi;
            _llano.Clear();
        }
        return _llano.TryGetValue(id, out var s) ? s : _llano[id] = Manual.Llano(Modelos.Nombre(id));
    }

    private static string Idi =>
    Chino ? "zh" : T("es", "en", "zh");

    /// <summary>¿Va en la lista? «principal» es lo que le da la clase; los demás también se pueden escribir: buscar «cable» en la trituradora muestra todo lo que da cable.</summary>
    internal static bool Va(int principal, IEnumerable<int> todos, bool tengo)
    {
        if (De_ == Clase.Tengo ? !tengo : De_ != Clase.Todo && De(principal) != De_)
            return false;
        if (Que.Length == 0)
            return true;
        var q = Manual.Llano(Que.Trim());
        foreach (int i in todos)
            if (Llano(i).Contains(q))
                return true;
        return false;
    }

    internal static bool Va(int id, bool tengo) => !Usa || Va(id, new[] { id }, tengo);
    internal static string Nada =>
        T("Nada con ese nombre o de esa clase.", "Nothing with that name or of that kind.", "没有符合的物品。");

    private static readonly HashSet<int> _elec = new() { 416, 418, 527, 661, 635, 634, 590, 486, 471, 378, 375, 354, 341, 396, 353, 410, 529, 553, 554, 412, 413, 637 }, _mat = new() { 78, 392, 393, 395, 405, 476, 640, 484, 415, 403, 419, 390, 430, 506, 472, 479, 504, 523, 592 }, _met = new() { 664, 502, 517, 432, 469, 560, 663, 485, 525 };
    private static readonly Dictionary<int, Clase> _cl = new();

    /// <summary>Qué clase de cosa es. Lo que no está anotado sale de lo que dice el propio juego del objeto.</summary>
    internal static Clase De(int id)
    {
        if (_cl.TryGetValue(id, out var c))
            return c;
        if (_elec.Contains(id))
            c = Clase.Electronica;
        else if (_mat.Contains(id))
            c = Clase.Material;
        else if (_met.Contains(id) || id is >= 21901 and <= 21909)
            c = Clase.Metal;
        else
        {
            int t = 0;
            try
            {
                t = (int)ItemDatabaseManager.ItemById(id)._type;
            }
            catch { }
            c = (t & 8) != 0 ? Clase.Comida
            : id is 420 or 508 || (t & (32 | 4096 | 8192 | 16384)) != 0 ? Clase.Armas
            : Clase.Material;
        }
        return _cl[id] = c;
    }
}
