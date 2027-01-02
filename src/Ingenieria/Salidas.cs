// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// La ventana del clasificador: una tarjeta por cada lado por donde sale, dicho como lo ve el jugador, con a dónde llega y qué va por ahí.
using System;
using System.Collections.Generic;
using System.Linq;
using Sons.Inventory;
using TheForest.Utils;
using UnityEngine;
using Comun;
using static Comun.Lienzo;
using static Comun.Idioma;
namespace Ingenieria;

internal static partial class Ventana
{
    internal static readonly Color[] Tonos_ = { new(.42f, .68f, 1f), new(.78f, .52f, 1f), new(1f, .48f, .78f), new(.38f, .92f, .82f) };
    private static int _lado = -1;
    private static ushort _ladoDe;
    /// <summary>Hacia dónde queda esa salida para quien está mirando. Son cuatro cuartos de vuelta: dos salidas nunca se llaman igual.</summary>
    internal static string Lado(Aparato a, int k) => Dicho(Cuarto(a, k));
    private static string Dicho(int c) =>
        c switch { 0 => "↑ " + T("Al fondo", "Away from you", "远处"), 1 => T("A tu derecha", "To your right", "你的右侧") + " →", -1 => "← " + T("A tu izquierda", "To your left", "你的左侧"), _ => "↓ " + T("Hacia ti", "Towards you", "靠近你") };
    /// <summary>De izquierda a derecha, como se ven: izquierda, al fondo, hacia ti, derecha.</summary>
    internal static int Orden_(Aparato a, int k) =>
        Puesto(Cuarto(a, k));
    private static int Puesto(int c) =>
    c switch { -1 => 0, 0 => 1, 1 => 3, _ => 2 };
    /// <summary>Quedan como al abrir: si al jugador lo corre el viento, las tarjetas no cambian de sitio debajo del cursor.</summary>
    private static readonly int[] _cuarto = new int[4];

    private static int Cuarto(Aparato a, int k)
    {
        var p = Motor.Salida(a, k);
        var t = LocalPlayer.MainCamTr;
        var f = t.forward;
        f.y = 0;
        var d = new Vector3(a.X, 0, a.Z) - new Vector3(t.position.x, 0, t.position.z);
        if (d.sqrMagnitude > .3f)
            f = d;
        float g = Vector3.SignedAngle(f, new Vector3(p.Dx, 0, p.Dz), Vector3.up);
        return Mathf.RoundToInt(g / 90);
    }

    internal static string Llega_(Aparato a, int k)
    {
        var l = Inge.M.Finales(a, k);
        if (l.Count > 0)
            return string.Join(", ", l.Select(x => x == null ? T("soporte del juego", "the game's holder", "游戏自带支架") : Obra.Nombre(x.Tipo)).Distinct().Take(2));
        return a.Hacia[k] == null && a.EstA[k] == null
        ? T("no hay nada pegado", "nothing attached", "没有连接")
        : T("la línea no llega a nada", "the line leads nowhere", "线路没有终点");
    }

    /// <summary>Por qué algo no se va por ese lado. Nada si sí puede.</summary>
    private static string Traba(Aparato a, int k, int id)
    {
        string n = Modelos.Nombre(id);
        switch (Inge.M.Estorba(a, k, id, out var q))
        {
            case 1: return T($"{n}: ahí no llega a nada.", $"{n}: that side leads nowhere.", $"{n}：那一侧没有终点。");
            case 2:
                {
                    string o = Modelos.Nombre(q.Elige);
                    return T($"{n}: más adelante una cinta solo lleva {o}.", $"{n}: a belt further on only carries {o}.", $"{n}：前方有一段传送带只运送{o}。");
                }
            case 3:
                {
                    string o = q == null ? T("el soporte", "the holder", "支架") : Obra.Nombre(q.Tipo);
                    return q is { Cola.Count: > 0 }
                    ? T($"{n}: {o} solo recibe lo de su pedido.", $"{n}: {o} only takes what its orders need.", $"{n}：{o}只接收订单所需物品。")
                    : T($"{n}: {o} no lo usa.", $"{n}: {o} has no use for it.", $"{n}：{o}用不到它。");
                }
            case 4:
                {
                    string o = q == null ? T("el soporte", "the holder", "支架") : Obra.Nombre(q.Tipo);
                    return T($"{n}: {o} ya está lleno.", $"{n}: {o} is full.", $"{n}：{o}已满。");
                }
        }
        return null;
    }

    private static void Pedir_(Aparato a, int k, int id)
    {
        Inge.Pedir(Pide.Salida, a, w =>
        {
            w.Write((byte)k);
            w.Write((ushort)id);
        }, null);
        Ruidos.Golpe("desvia", .7f);
    }

    private static void Salidas(Rect z, Aparato a)
    {
        var e = Event.current;
        var l = new List<int>();
        for (int k = 0; k < 4; k++)
            if (!a.Mete(k) && (a.Hacia[k] != null || a.EstA[k] != null || Motor.De_(a, k).Count > 0))
                l.Add(k);
        Di(new Rect(z.x, z.y, 300, 22), T("Qué sale por cada lado", "What leaves by each side", "每一侧送出什么"), Texto, Oro);
        bool puesto = a.Elige != 0 || a.Aparta;
        if (Boton(new Rect(z.xMax - 230, z.y - 3, 230, 28), T("Repartir todo por turnos", "Split everything evenly"), puesto, !puesto))
            Pedir_(a, 255, 0);
        if (l.Count == 0)
        {
            Di(new Rect(z.x, z.y + 40, z.width, 60), T("Todavía no sale por ningún lado. Pégale una cinta, una máquina o un almacén.", "Nothing leaves yet. Attach a belt, a machine or a storage.", "还没有出口。请连接传送带、机器或存储。"), Parrafo, Tenue);
            Pie_(z, a);
            return;
        }
        if (_ladoDe != a.Num)
        {
            _ladoDe = a.Num;
            for (int k = 0; k < 4; k++)
                _cuarto[k] = Cuarto(a, k);
            _lado = -1;
        }
        l.Sort((i, j) => Puesto(_cuarto[i]).CompareTo(Puesto(_cuarto[j])));
        if (!l.Contains(_lado))
            _lado = l[0];
        float w = (z.width - (l.Count - 1) * 10) / l.Count;
        const float h = 148;
        for (int i = 0; i < l.Count; i++)
        {
            int k = l[i];
            var r = new Rect(z.x + i * (w + 10), z.y + 34, w, h);
            var c = Tonos_[k];
            bool este = k == _lado;
            Caja(r, este ? new Color(.150f, .172f, .290f) : Viva);
            Caja(new Rect(r.x, r.y, r.width, este ? 4 : 2), c);
            if (este)
            {
                Caja(new Rect(r.x, r.yMax - 2, r.width, 2), c);
                Caja(new Rect(r.x, r.y, 2, r.height), c);
                Caja(new Rect(r.xMax - 2, r.y, 2, r.height), c);
            }
            var va = Motor.De_(a, k);
            Di(new Rect(r.x + 12, r.y + 9, r.width - 20, 22), Dicho(_cuarto[k]), Nombre, c);
            Di(new Rect(r.x + 12, r.y + 31, r.width - 20, 20), "→ " + Llega_(a, k), Texto, Color.white);
            string mal = null;
            foreach (int id in va)
                if ((mal = Traba(a, k, id)) != null)
                    break;
            if (va.Count == 0)
                Di(new Rect(r.x + 12, r.y + 58, r.width - 20, 30), puesto
                ? T("Todo lo demás", "Everything else", "其余所有物品")
                : T("De todo, por turnos", "Everything, in turns", "所有物品，轮流送出"), Texto, Tenue);
            int cab = Math.Max(1, (int)((r.width - 20) / 36)), ve = va.Count > cab ? cab - 1 : va.Count;
            for (int j = 0; j < ve; j++)
            {
                var q = new Rect(r.x + 10 + j * 36, r.y + 56, 32, 32);
                bool enc = q.Contains(e.mousePosition);
                Caja(q, enc ? new Color(.45f, .16f, .24f) : Tarjeta);
                Icono(new Rect(q.x + 2, q.y + 2, 28, 28), Icon(va[j]), Color.white);
                if (enc && e.type == EventType.MouseDown && e.button == 0)
                {
                    _lado = k;
                    Pedir_(a, k, va[j]);
                    e.Use();
                    return;
                }
            }
            if (ve < va.Count)
                Di(new Rect(r.x + 10 + ve * 36, r.y + 56, 34, 32), "+" + (va.Count - ve), Texto, Claro);
            if (mal != null)
                Di(new Rect(r.x + 12, r.y + 94, r.width - 20, 50), mal, Parrafo, Lienzo.Rojo);
            else if (va.Count == 1)
                Di(new Rect(r.x + 12, r.y + 94, r.width - 20, 20), Modelos.Nombre(va[0]), Menor, Claro);
            if (e.type == EventType.MouseDown && e.button == 0 && r.Contains(e.mousePosition))
            {
                _lado = k;
                Ruidos.Golpe("clic", .5f);
                e.Use();
            }
        }
        float y = z.y + 34 + h + 12;
        Buscador.Larga(new Rect(z.x, y, z.width, 27), ref _pag);
        y += 38;
        string do_ = Dicho(_cuarto[_lado]).Trim('←', '→', '↑', '↓', ' ').ToLower();
        Lista(new Rect(z.x, y, z.width, z.yMax - 76 - y), T($"Toca una cosa para mandarla {do_}. Otro toque la quita.", $"Click an item to send it {do_}. Click again to remove it.", $"点击物品，将其送往{do_}。再次点击取消。"), Filtra(Conocidos().Select(i => (i, Tengo(i)))), ref _pag, 4, (id, _) => Pedir_(a, _lado, id), null, Buscador.Nada, id =>
        {
            var s = new List<Color>();
            foreach (int k in l)
                if (Motor.De_(a, k).Contains((ushort)id))
                    s.Add(Tonos_[k]);
            return s;
        });
        Pie_(z, a);
    }

    private static void Pie_(Rect z, Aparato a)
    {
        float y = z.yMax - 66;
        Di(new Rect(z.x, y, 110, 30), T("Dirección", "Direction", "方向"), Texto, Oro);
        if (Boton(new Rect(z.x + 112, y, 270, 30), T("Invertir toda la línea", "Reverse the whole line", "反转整条线"), true))
            Voltear(a, true);
        if (Boton(new Rect(z.x + 394, y, 220, 30), T("Solo esta pieza", "Only this piece", "仅此一段"), true))
            Voltear(a, false);
        Di(new Rect(z.x, z.yMax - 30, z.width, 34), T("Lo que elijas sale solo por ese lado. Lo demás se reparte por los lados que no tengan nada elegido.", "What you pick leaves only by that side. The rest is shared among the sides with nothing picked.", "选中的物品只从该侧送出，其余物品由未选择物品的各侧分担。"), Menor, Tenue);
    }

    private static void Voltear(Aparato a, bool li)
    {
        Inge.Pedir(Pide.Reves, a, w => w.Write(li), b =>
        {
            int n = Inge.Numero(b);
            if (n > 0)
                Dice(li
        ? T($"Cambiaron {n} piezas.", $"{n} pieces turned around.", $"已反转 {n} 段。")
        : T("Ahora va al contrario.", "It now runs the other way.", "现在反向运行。"));
        });
        Ruidos.Golpe("desvia", .9f);
    }
}
