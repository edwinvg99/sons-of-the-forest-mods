// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// Pedidos en secuencia para las máquinas, y señales: un almacén o una máquina avisa cómo está y eso prende o apaga a los de un grupo.
using System;
using System.Collections.Generic;
using System.Linq;
using Comun;
using UnityEngine;
using static Comun.Idioma;
using static Comun.Lienzo;
using static Comun.Flujo;
namespace Ingenieria;

internal static partial class Ventana
{
    /// <summary>Cada letra tiene su color: el mismo en la ventana, en la torre de luces del que avisa y en la marca del que obedece.</summary>
    internal static readonly Color[] Letras = { new(.30f, .62f, 1f), new(.72f, .42f, 1f), new(.25f, .92f, .88f), new(1f, .42f, .72f), new(.45f, 1f, .45f), new(.92f, .94f, 1f), new(1f, .30f, .30f), new(1f, .86f, .16f) };
    internal static Color Letra(int g) =>
        Letras[Mathf.Clamp(g - 1, 0, Letras.Length - 1)];
    internal static string Nombre_(int g) =>
    ((char)('A' + g - 1)).ToString();

    /// <summary>Los botones del grupo: ninguno y de la A a la H.</summary>
    private static string Grupos(Rect r, Aparato a, bool abajo = true)
    {
        float w = (r.width + 3) / 9;
        Cuenta(a);
        int ve = -1;
        for (int i = 0; i <= Motor.MaxGrupo; i++)
        {
            var c = new Rect(r.x + i * w, r.y, w - 3, r.height);
            byte k = (byte)i;
            int n = i == 0 ? 0 : _usan[i];
            bool mio = a.Grupo == i, ajeno = n > 0 && !mio;
            if (c.Contains(Event.current.mousePosition))
                ve = i;
            if (Boton(c, ajeno ? "" : i == 0 ? "–" : Nombre_(i), true, mio))
            {
                Ruidos.Golpe("clic", .7f);
                Inge.Pedir(Pide.Grupo, a, q => q.Write(k), null);
            }
            if (ajeno)
            {
                Caja(new Rect(c.x + 1, c.y + 1, c.width - 2, c.height - 2), ve == i ? new Color(.36f, .38f, .45f) : new Color(.27f, .285f, .335f));
                Di(new Rect(c.x, c.y + 1, c.width, 15), Nombre_(i), MenorC, new Color(.62f, .64f, .70f));
                Di(new Rect(c.x, c.y + 13, c.width, 14), n > 99 ? "99" : n.ToString(), MenorC, Color.white);
            }
            if (i > 0) Caja(new Rect(c.x + 4, c.yMax - 4, c.width - 8, 2), Letra(i));
        }
        int g = ve > 0 ? ve : a.Grupo;
        string s = g == 0 || _usan[g] == 0 ? ve > 0 ? Comun.Idioma.Chino ? $"{Nombre_(ve)}：空闲" : T($"{Nombre_(ve)}: libre", $"{Nombre_(ve)}: free") : T("En gris, los que ya usan otros", "Grey: already used by others", "灰色：已被其他设备使用")
        : Comun.Idioma.Chino ? $"{Nombre_(g)}：{_quienes[g]}"
        : $"{Nombre_(g)}: {_quienes[g]}";
        if (abajo)
            Di(new Rect(r.x, r.yMax + 2, r.width, 18), s, Menor, ve > 0 ? Claro : Tenue);
        return ve > 0 ? s : null;
    }

    private static readonly int[] _usan = new int[Motor.MaxGrupo + 1];
    private static readonly string[] _quienes = new string[Motor.MaxGrupo + 1];
    private static float _proxUsan;
    private static Aparato _deUsan;

    /// <summary>Cuántos aparatos de esta red tienen ya cada letra, sin contar este, y cuáles son.</summary>
    private static void Cuenta(Aparato a)
    {
        if (a == _deUsan && Time.unscaledTime < _proxUsan)
            return;
        _deUsan = a;
        _proxUsan = Time.unscaledTime + .5f;
        for (int g = 1; g <= Motor.MaxGrupo; g++)
        {
            var l = Inge.M.L.Where(q => q != a && q.Grupo == g && !q.Fuera && (q.Red == a.Red || a.Red == 0 || q.Red == 0)).ToList();
            _usan[g] = l.Count;
            _quienes[g] = string.Join(", ", l.GroupBy(q => q.Tipo).OrderByDescending(q => q.Count()).Take(3).Select(q => q.Count() > 1 ? $"{q.Count()} {Obra.Nombre(q.Key)}" : Obra.Nombre(q.Key)));
        }
    }

    private static void Pestanas(float x, float y, params string[] n)
    {
        for (int i = 0; i < n.Length; i++)
            if (Boton(new Rect(x + i * 134, y, 128, 30), n[i], true, Hoja == i))
            {
                Hoja = i;
                _pag = _pagR = 0;
                Ruidos.Golpe("clic", .7f);
            }
    }

    internal static string Tono_(int g) =>
        g switch { 1 => T("Azul", "Blue", "蓝色"), 2 => T("Morado", "Purple", "紫色"), 3 => T("Turquesa", "Teal", "青色"), 4 => T("Rosa", "Pink", "粉色"), 5 => T("Verde", "Green", "绿色"), 6 => T("Blanco", "White", "白色"), 7 => T("Rojo", "Red", "红色"), _ => T("Amarillo", "Yellow", "黄色") };
    /// <summary>La palanca y el botón: de qué color son, a quién manejan y, en el botón, cuánto tiempo da paso.</summary>
    private static readonly int[] _segs = { 1, 3, 5, 10, 20, 60 };

    private static void Manda_(Rect z, Aparato a)
    {
        int l = a.A - Dest.GrupoA + 1;
        Di(new Rect(z.x, z.y, z.width, 26), T("Color: maneja todo lo que tenga la misma letra", "Colour: it runs everything with the same letter", "颜色：控制所有相同字母的设备"), Nombre, Color.white);
        float w = (z.width - 36) / 4;
        for (int i = 1; i <= Motor.MaxGrupo; i++)
        {
            var r = new Rect(z.x + (i - 1) % 4 * (w + 12), z.y + 34 + (i - 1) / 4 * 62, w, 54);
            byte d = (byte)((int)Dest.GrupoA + i - 1);
            if (Boton(r, "      " + Nombre_(i) + " · " + Tono_(i), true, l == i))
            {
                Ruidos.Golpe("clic", .7f);
                Inge.Pedir(Pide.Dest, a, q => q.Write(d), null);
            }
            Redonda(new Rect(r.x + 10, r.y + 15, 24, 24), Letra(i));
        }
        float y = z.y + 172;
        if (a.Tipo == Tipo.Boton)
        {
            Di(new Rect(z.x, y, z.width, 26), T("Cuánto tiempo da paso", "How long it stays on", "开启时长"), Nombre, Color.white);
            float b = (z.width - 60) / 6;
            for (int i = 0; i < 6; i++)
            {
                ushort s = (ushort)_segs[i];
                if (Boton(new Rect(z.x + i * (b + 12), y + 34, b, 36), s + " s", true, a.Elige == s))
                {
                    Ruidos.Golpe("clic", .7f);
                    Inge.Pedir(Pide.Elige, a, q => q.Write(s), null);
                }
            }
            y += 88;
        }
        var o = a.Red == 0
            ? new List<Aparato>()
            : Inge.M.L.Where(q => q.Red == a.Red && q.Grupo == l).ToList();
        var c = new Rect(z.x, y, z.width, 112);
        Redonda(c, Tarjeta, true);
        Redonda(new Rect(c.x + 8, c.y + 10, 6, c.height - 20), Letra(l));
        Di(new Rect(c.x + 26, c.y + 10, c.width - 40, 26), T("Le obedecen", "What obeys it", "受控设备"), Nombre, Color.white);
        Di(new Rect(c.x + 26, c.y + 40, c.width - 40, 66), a.Red == 0 ? T("No está conectada: ponla junto a la línea o tráele cable con un poste.", "Not connected: place it next to the line or bring wire with a pole.", "未连接：请放在生产线旁或用电线杆接线。")
            : o.Count == 0 ? T("Nadie todavía. Pon una compuerta en la cinta, o abre una luz o máquina y ponle esta letra.", "Nothing yet. Place a gate on the belt, or open a lamp or machine and give it this letter.", "还没有。请在传送带上放置闸门，或打开灯或机器并设置此字母。")
            : string.Join(", ", o.GroupBy(q => q.Tipo).Select(g => Obra.Nombre(g.Key) + (g.Count() > 1 ? " × " + g.Count() : ""))), Parrafo, a.Red == 0 || o.Count == 0 ? Falta : Claro);
    }

    // ---------- pedidos ----------
    private static void Encarga(Aparato a, byte op, int i, Pedido p)
    {
        Ruidos.Golpe("clic", .7f);
        Inge.Pedir(Pide.Pedido, a, w =>
        {
            w.Write(op);
            w.Write((byte)i);
            w.Write(p.Da);
            w.Write(p.De);
            w.Write(p.N);
        }, _ => _proxCont = 0);
    }

    private static (string S, string Sub, Color C)? DePedidos(Aparato a, List<Receta> l)
    {
        if (a.Cola.Count == 0)
            return Hoja == 1
            ? (T("Sin pedidos", "No orders", "没有订单"), T("Toca algo de la lista y se agrega. Los hace en orden, uno detrás de otro.", "Click something in the list to add it. They are made in order, one after another.", "点击列表中的物品即可添加。机器会按顺序逐个制作。"), Pone)
            : null;
        if (a.Termino)
            return (T("Terminó todos los pedidos", "All orders are done", "所有订单已完成"), T("Agrega otro, repítelos desde el comienzo o bórralos para volver a lo normal.", "Add another, run them again from the start, or clear them to go back to normal.", "可添加新订单、从头再来，或清空以恢复正常模式。"), Tuyo);
        return null;
    }

    private static void Pedidos(Rect z, Aparato a, List<Receta> l)
    {
        var van = Enumerable.Range(0, l.Count).Where(i => Buscador.Va((a.Tipo == Tipo.Ensambladora ? l[i].Sale : l[i].Entra)[0].Id, l[i].Sale.Concat(l[i].Entra).Select(q => q.Id), Junto_(a, l[i]))).ToList();
        var o = van.Select(i => l[i]).Select(x => (Icon(x.Sale[0].Id), Nom(x, l), Junto_(a, x), a.Cola.Any(p => Inge.M.De(a, p) == x))).ToList();
        var zl = new Rect(z.x, z.y, 312, z.height);
        int k = Escoger(zl, T("Toca para pedir", "Click to order", "点击以下单"), o, -1, ref _pagR, T("en verde: ya te alcanza el material", "green: you have the materials"), Buscador.Alto);
        Buscador.Barra(zl, ref _pagR);
        if (van.Count == 0)
            Di(new Rect(zl.x + 14, zl.y + 156, zl.width - 28, 44), Buscador.Nada, ChicoC, Tenue);
        if (k >= 0)
            k = van[k];
        if (k >= 0)
        {
            if (a.Cola.Count >= Motor.MaxPedidos)
            {
                Dice(Chino
                ? $"最多 {Motor.MaxPedidos} 个订单"
                : T($"Caben {Motor.MaxPedidos} pedidos", $"Only {Motor.MaxPedidos} orders fit"));
                Ruidos.Golpe("falta", .8f);
            }
            else
            {
                int s = l[k].Sale[0].N;
                Encarga(a, 0, 0, new Pedido { Da = (ushort)l[k].Sale[0].Id, De = (ushort)l[k].Entra[0].Id, N = (ushort)(s * Math.Max(1, (5 + s - 1) / s)) });
            }
        }
        var c = new Rect(z.x + 324, z.y, z.width - 324, z.height);
        Redonda(c, Tarjeta, true);
        Di(new Rect(c.x + 16, c.y + 12, 500, 26), (Chino
        ? $"按此顺序 · {a.Cola.Count} / {Motor.MaxPedidos}"
        : T($"En este orden · {a.Cola.Count} de {Motor.MaxPedidos}", $"In this order · {a.Cola.Count} of {Motor.MaxPedidos}")), Nombre, Color.white);
        if (a.Cola.Count == 0)
            Di(new Rect(c.x + 60, c.y + 120, c.width - 120, 140), T("Por ejemplo: 10 flechas, luego 2 cuerdas, y otra vez desde el comienzo.\n\nCon una cinta que venga de un almacén, la máquina trae solo lo que necesita para cada pedido.", "For example: 10 arrows, then 2 ropes, and again from the start.\n\nWith a belt coming from a storage, the machine brings only what each order needs.", "例如：10 支箭，然后 2 根绳子，再从头开始。\n\n如果有来自存储的传送带，机器只会取每个订单所需的材料。"), MedioC, Tenue);
        const float h = 49;
        for (int i = 0; i < a.Cola.Count; i++)
        {
            var p = a.Cola[i];
            var x = Inge.M.De(a, p);
            var f = new Rect(c.x + 12, c.y + 46 + i * h, c.width - 24, h - 5);
            bool va = i == a.Va, ya = i < a.Va;
            if (va)
                Brillo(f);
            else
                Redonda(f, Gris);
            var t = ya ? new Color(1, 1, 1, .45f) : Color.white;
            int paso = (x?.Sale[0].N ?? 1) * (Input.GetKey(KeyCode.LeftShift) ? 10 : 1);
            Di(new Rect(f.x + 8, f.y, 28, f.height), ya ? "✓" : (i + 1).ToString(), Centro, ya ? Tuyo : t);
            Icono(new Rect(f.x + 40, f.y + 4, 36, 36), Icon(p.Da), t);
            Di(new Rect(f.x + 84, f.y, 210, f.height), x == null ? "?" : Nom(x, l), Medio, t);
            int he = ya ? p.N : va ? a.Hechas : 0;
            Barra(new Rect(f.x + 300, f.y + 18, 130, 8), (he + (va && a.Como == Marcha.Andando && x != null ? _av * x.Sale[0].N : 0)) / p.N, ya ? Tuyo : Hace);
            Di(new Rect(f.x + 438, f.y, 84, f.height), $"{he} / {p.N}", Centro, ya ? Tuyo : Color.white);
            float b = f.xMax - 176;
            void N(int n) => Encarga(a, 2, i, new Pedido { N = (ushort)Mathf.Clamp(n, x?.Sale[0].N ?? 1, 9999) });
            if (Boton(new Rect(b, f.y + 7, 38, 30), "−", p.N > paso))
            {
                N(p.N - paso);
                return;
            }
            if (Boton(new Rect(b + 42, f.y + 7, 38, 30), "+", p.N < 9999))
            {
                N(p.N + paso);
                return;
            }
            if (Boton(new Rect(b + 88, f.y + 7, 38, 30), "↑", i > 0))
            {
                Encarga(a, 3, i, default);
                return;
            }
            if (Boton(new Rect(b + 130, f.y + 7, 38, 30), "✕", true))
            {
                Encarga(a, 1, i, default);
                return;
            }
        }
        float q = c.yMax - 42;
        var sw = new Rect(c.x + 16, q + 5, 44, 24);
        bool enc = new Rect(c.x + 12, q, 230, 34).Contains(Event.current.mousePosition);
        Interruptor_(sw, a.Repite, enc);
        Di(new Rect(c.x + 70, q, 180, 34), T("Repetir sin parar", "Repeat forever", "一直重复"), Texto, a.Repite ? Color.white : Tenue);
        if (enc && Event.current.type == EventType.MouseDown && Event.current.button == 0)
        {
            Event.current.Use();
            Encarga(a, 4, 0, new Pedido { N = (ushort)(a.Repite ? 0 : 1) });
        }
        if (Boton(new Rect(c.xMax - 372, q, 190, 34), T("Desde el comienzo", "From the start", "从头开始"), a.Cola.Count > 0))
            Encarga(a, 5, 0, default);
        if (Boton(new Rect(c.xMax - 174, q, 160, 34), T("Borrar todos", "Clear all", "全部清除"), a.Cola.Count > 0))
            Encarga(a, 6, 0, default);
    }

    // ---------- señales ----------
    private static int Forma_(Regla g) =>
        g.Que switch { Var.Llenura => 0, Var.Trabaja => 4, Var.Termino => 5, _ => !g.Mayor && g.Valor <= 1 && g.Item == 0 ? 1 : g.Mayor ? 2 : 3 };

    private static Regla Con(Regla g, int f)
    {
        var n = Copia_(g);
        n.Item = 0;
        switch (f)
        {
            case 0:
                n.Que = Var.Llenura;
                n.Mayor = true;
                n.Valor = 99;
                break;
            case 1:
                n.Que = Var.Dentro;
                n.Mayor = false;
                n.Valor = 1;
                break;
            case 2:
            case 3:
                n.Que = Var.Dentro;
                n.Mayor = f == 2;
                n.Item = g.Item;
                n.Valor = (short)(g.Que == Var.Dentro && g.Valor > 1 ? g.Valor : 20);
                break;
            case 4:
                n.Que = Var.Trabaja;
                n.Mayor = true;
                n.Valor = 0;
                break;
            default:
                n.Que = Var.Termino;
                n.Mayor = true;
                n.Valor = 0;
                break;
        }
        n.Cumple = false;
        return n;
    }

    /// <summary>En pocas palabras: qué espera y qué hace.</summary>
    internal static string Dicho(Regla g)
    {
        string que = g.Item == 0 ? "" : " " + Modelos.Nombre(g.Item).ToLower();
        return Forma_(g) switch { 0 => T("lleno", "full", "已满"), 1 => T("vacío", "empty", "空的"), 2 => $"> {g.Valor}{que}", 3 => $"< {g.Valor}{que}", 4 => T("trabajando", "working", "运行中"), _ => T("pedidos listos", "orders done", "订单完成") } + " → " + (g.Prender ? T("prende", "turns on", "开启") : T("apaga", "turns off", "关闭")) + " " + Nombre_(g.A - Dest.GrupoA + 1);
    }

    private static void Senales(Rect z, Aparato a)
    {
        var l = a.Reglas;
        void Manda(List<Regla> n)
        {
            Ruidos.Golpe("clic", .7f);
            if (!Inge.Mando)
            {
                l.Clear();
                l.AddRange(n);
            }
            Inge.Pedir(Pide.Reglas, a, w =>
            {
                w.Write((byte)n.Count);
                foreach (var g in n)
                    g.Escribir(w);
            }, null);
        }
        List<Regla> Copia() => l.Select(Copia_).ToList();
        if (l.Count == 0)
        {
            Redonda(new Rect(z.x, z.y, z.width, 150), Tarjeta, true);
            Di(new Rect(z.x + 24, z.y + 14, z.width - 48, 26), T("Que esto mande a los demás", "Let this one run the others", "让它控制其他设备"), Nombre, Color.white);
            Di(new Rect(z.x + 24, z.y + 46, z.width - 48, 94), a.EsAlmacen
            ? T("Cuando se llene, se vacíe o tenga cierta cantidad, da una señal por el cable y prende o apaga las cintas, máquinas o luces del grupo que elijas. No necesita controlador.", "When it fills up, runs empty or reaches an amount, it sends a signal through the wire and turns the belts, machines or lights of the group you pick on or off. No controller needed.", "当它装满、变空或达到一定数量时，会通过电线发出信号，开启或关闭你所选分组的传送带、机器或灯。无需控制器。")
            : T("Cuando trabaje, termine sus pedidos o junte cierta cantidad, da una señal por el cable y prende o apaga las cintas, máquinas o luces del grupo que elijas. No necesita controlador.", "When it works, finishes its orders or piles up an amount, it sends a signal through the wire and turns the belts, machines or lights of the group you pick on or off. No controller needed.", "当它运行、完成订单或积累到一定数量时，会通过电线发出信号，开启或关闭你所选分组的传送带、机器或灯。无需控制器。"), Parrafo, Claro);
            z.y += 162;
        }
        const float alto = 112;
        for (int i = 0; i < l.Count; i++)
        {
            var g = l[i];
            var r = new Rect(z.x, z.y + i * (alto + 6), z.width, alto);
            int gr = g.A - Dest.GrupoA + 1;
            var tono = Letra(gr);
            Redonda(r, Tarjeta, true);
            Redonda(new Rect(r.x + 8, r.y + 10, 6, r.height - 20), g.Cumple ? tono : new Color(1, 1, 1, .12f));
            float x = r.x + 26, y = r.y + 8;
            Regla nuevo = null;
            int f = Forma_(g);
            Di(new Rect(x, y, 92, 28), T("CUANDO", "WHEN", "当"), Texto, Oro);
            string[] n = { T("está lleno", "it is full", "已满"), T("está vacío", "it is empty", "空的"), T("tiene más de", "has more than", "多于"), T("tiene menos de", "has less than", "少于"), T("trabaja", "it works", "运行中"), T("termina pedidos", "orders are done", "订单完成") };
            int c = a.HacePedidos ? 6 : a.EsMaquina ? 5 : 4;
            float w = Mathf.Min(150, (r.width - 170) / c);
            for (int k = 0; k < c; k++)
                if (Boton(new Rect(x + 96 + k * w, y, w - 6, 28), n[k], true, f == k) && f != k)
                    nuevo = Con(g, k);
            if (Boton(new Rect(r.xMax - 40, y, 30, 28), "✕", true))
            {
                var q = Copia();
                q.RemoveAt(i);
                Manda(q);
                return;
            }
            y += 34;
            if (f is 2 or 3)
            {
                int s = 0;
                if (Boton(new Rect(x + 96, y, 40, 28), "−−", g.Valor > 1))
                    s = -10;
                if (Boton(new Rect(x + 140, y, 34, 28), "−", g.Valor > 1))
                    s = -1;
                Di(new Rect(x + 176, y, 64, 28), g.Valor.ToString(), Centro, Color.white);
                if (Boton(new Rect(x + 242, y, 34, 28), "+", g.Valor < Motor.Tope(a.Tipo) - 1))
                    s = 1;
                if (Boton(new Rect(x + 280, y, 40, 28), "++", g.Valor < Motor.Tope(a.Tipo) - 1))
                    s = 10;
                if (s != 0)
                {
                    nuevo = Copia_(g);
                    nuevo.Valor = (short)Mathf.Clamp(g.Valor + s, 1, Motor.Tope(a.Tipo) - 1);
                }
                var co = Conocidos();
                int q = g.Item == 0 ? -1 : co.IndexOf(g.Item);
                if (Boton(new Rect(x + 340, y, 30, 28), "<", co.Count > 0))
                {
                    nuevo = Copia_(g);
                    nuevo.Item = (ushort)(q == 0 ? 0 : co[(q < 0 ? co.Count : q) - 1]);
                }
                if (Boton(new Rect(x + 374, y, 30, 28), ">", co.Count > 0))
                {
                    nuevo = Copia_(g);
                    nuevo.Item = (ushort)(q == co.Count - 1 ? 0 : co[q + 1]);
                }
                if (g.Item != 0)
                    Icono(new Rect(x + 412, y - 2, 32, 32), Icon(g.Item), Color.white);
                Di(new Rect(x + (g.Item != 0 ? 450 : 414), y, r.xMax - x - 456, 28), g.Item == 0 ? T("cosas en total", "items in total", "件物品（总计）") : Modelos.Nombre(g.Item), Texto, Color.white);
            }
            else
                Di(new Rect(x + 96, y, r.width - 140, 28), g.Cumple
                ? T("Está pasando ahora.", "This is happening now.", "正在发生。")
                : T("Ahora no está pasando.", "This is not happening now.", "现在没有发生。"), Texto, g.Cumple ? Color.white : Tenue);
            y += 34;
            Di(new Rect(x, y, 92, 28), T("ENTONCES", "THEN"), Texto, Oro);
            if (Boton(new Rect(x + 96, y, 84, 28), T("Prende", "Turn on", "开启"), true, g.Prender) && !g.Prender)
            {
                nuevo = Copia_(g);
                nuevo.Prender = true;
            }
            if (Boton(new Rect(x + 184, y, 84, 28), T("Apaga", "Turn off", "关闭"), true, !g.Prender) && g.Prender)
            {
                nuevo = Copia_(g);
                nuevo.Prender = false;
            }
            for (int k = 1; k <= Motor.MaxGrupo; k++)
            {
                var b = new Rect(x + 278 + (k - 1) * 31, y, 28, 28);
                if (Boton(b, Nombre_(k), true, gr == k) && gr != k)
                {
                    nuevo = Copia_(g);
                    nuevo.A = (Dest)((int)Dest.GrupoA + k - 1);
                }
                Caja(new Rect(b.x + 4, b.yMax - 4, 20, 2), Letra(k));
            }
            int oyen = a.Red == 0 ? 0 : Inge.M.L.Count(q => q.Red == a.Red && q.Grupo == gr && q != a);
            Di(new Rect(x + 532, y, r.xMax - x - 540, 28), oyen == 0 ? T("nadie en ese grupo", "nobody in that group", "该分组没有设备")
            : Chino ? $"{oyen} 台设备响应"
            : T(oyen == 1 ? "1 aparato obedece" : $"{oyen} aparatos obedecen", oyen == 1 ? "1 device obeys" : $"{oyen} devices obey"), Menor, oyen == 0 ? Falta : tono);
            if (nuevo != null)
            {
                var q = Copia();
                q[i] = nuevo;
                Manda(q);
                return;
            }
        }
        float ab = z.y + l.Count * (alto + 6);
        if (l.Count < Motor.MaxSeñales)
        {
            if (Boton(new Rect(z.x, ab, 200, 32), T("Agregar señal", "Add signal", "添加信号"), true))
            {
                var q = Copia();
                var usadas = l.Select(g => g.A).ToHashSet();
                var libre = Dest.GrupoA;
                while (usadas.Contains(libre) && libre < Dest.GrupoH)
                    libre++;
                q.Add(new Regla { Que = Var.Llenura, Mayor = true, Valor = 99, A = libre, Prender = false });
                Manda(q);
                return;
            }
        }
        Di(new Rect(z.x + 216, ab, z.width - 216, 36), a.Red == 0
            ? T("No está conectado: ponle una cinta, un aparato o un poste al lado.", "Not connected: place a belt, a device or a pole next to it.", "未连接：请在旁边放置传送带、设备或电线杆。")
            : T("Ponle la misma letra a lo que debe obedecer: ábrelo y elige su grupo.", "Give the same letter to whatever should obey: open it and pick its group.", "给需要响应的设备设置相同字母：打开它并选择分组。"), Parrafo, a.Red == 0 ? Falta : Tenue);
    }
}
