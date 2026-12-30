// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// La fundidora y lo que se fabrica en el yunque: qué se echa, cómo va y a dónde sale. Se lee de izquierda a derecha y termina en la mochila.
using System;
using System.Collections.Generic;
using System.Linq;
using Comun;
using TheForest.Utils;
using UnityEngine;
using static Comun.Idioma;
using static Comun.Lienzo;
using static Comun.Flujo;
namespace Minerales;

internal static partial class Ventana
{
    private static string _bien;
    private static float _bienHasta, _av, _avAntes, _proxOido;
    private static bool _ardia;
    private static int _fab, _pagF;
    private static ushort _deQuien;
    private static readonly Dictionary<ushort, bool> _ardian = new();
    private static readonly Rect[] _rs = new Rect[3];

    private static void Bien(string s)
    {
        _bien = s;
        _bienHasta = Time.unscaledTime + 3.2f;
    }

    /// <summary>El fuego de las que trabajan cerca y el timbre cuando a una se le acaba lo que fundía; con la ventana abierta, también el avance.</summary>
    internal static void Oir(float t)
    {
        Ruidos.Volumen = Config.Ruido.Value;
        Ruidos.Paso(Time.unscaledDeltaTime);
        if (Abierta && _p.Funde && _p.H is { } h)
        {
            if (_deQuien != h.Num)
            {
                _deQuien = h.Num;
                _avAntes = _av = h.Avance;
                _ardia = h.Arde;
            }
            else
            {
                if (h.Arde && !_ardia)
                    Ruidos.Golpe("empieza", .8f);
                if (h.Arde)
                    for (int k = 1; k <= 3; k++)
                        if (_avAntes < k * .25f && h.Avance >= k * .25f && h.Avance - _avAntes < .5f)
                            Ruidos.Golpe("paso", .5f, null, .74f + k * .12f);
                if (_avAntes > .5f && h.Avance < _avAntes - .4f)
                    Ruidos.Golpe("listo", .9f);
                _avAntes = h.Avance;
                _ardia = h.Arde;
            }
        }
        if (t < _proxOido)
            return;
        _proxOido = t + .3f;
        if (Config.Ruido.Value <= 0)
            return;
        var y = LocalPlayer.Transform.position;
        Horno m = null;
        float d = 400f;
        foreach (var o in Minas.M.Hornos)
        {
            float x = (new Vector3(o.X, o.Y, o.Z) - y).sqrMagnitude;
            if (x > 400f)
            {
                _ardian.Remove(o.Num);
                continue;
            }
            if (_ardian.TryGetValue(o.Num, out bool a) && a && !o.Arde && o.Toca < 0 && !(Abierta && _p.H == o))
                Ruidos.Golpe("listo", .8f, new Vector3(o.X, o.Y + 1, o.Z));
            _ardian[o.Num] = o.Arde;
            if (o.Arde && x < d)
            {
                d = x;
                m = o;
            }
        }
        if (m != null)
            Ruidos.Motor("horno", new Vector3(m.X, m.Y + 1, m.Z), .6f);
    }

    private static Rect Marco_(float an, float al, float w, float h, string titulo)
    {
        Estilos_();
        var r = new Rect((an - w) / 2, (al - h) / 2, w, h);
        Caja(r, Fondo);
        Raya(new Rect(r.x, r.y, w, 3));
        Di(new Rect(r.x + 24, r.y + 12, w - 260, 34), titulo, Titulo, Color.white);
        Di(new Rect(r.xMax - 224, r.y + 12, 200, 34), T("Esc para cerrar", "Esc to close"), Derecha, Tenue);
        return r;
    }

    private static void Decir(Rect r, string s, string sub, Color c)
    {
        if (_dice != null && Time.unscaledTime < _diceHasta)
        {
            s = _dice;
            sub = null;
            c = Falta;
        }
        else if (_bien != null && Time.unscaledTime < _bienHasta)
        {
            s = _bien;
            sub = T("Ya está en tu mochila.", "It is in your backpack now.");
            c = Tuyo;
        }
        Titular(r, s, sub, c);
    }

    private static void Fundidora(float an, float al)
    {
        const float W = 1200, H = 690;
        var r = Marco_(an, al, W, H, T("Fundidora", "Smelter"));
        var h = _p.H;
        if (h == null)
        {
            Di(new Rect(r.x + 24, r.y + 70, 600, 24), T("Un momento…", "One moment…"), Texto, Tenue);
            return;
        }
        int k0 = h.Toca, listos = h.Listo.Sum(x => x);
        bool llevaCrudo = Motor.Crudos.Any(i => Tengo(i) > 0);
        _av = Sigue(_av, h.Avance, k0 >= 0 ? Motor.Dura(k0) : 10, h.Arde);
        string s, sub;
        Color c;
        if (h.Arde && k0 >= 0)
        {
            int seg = Mathf.Max(1, Mathf.CeilToInt((1 - _av) * Motor.Dura(k0)));
            s = T($"Fundiendo {Metal_(k0).ToLower()}: sale un lingote en {seg} s", $"Smelting {Metal_(k0).ToLower()}: one ingot in {seg} s", $"正在熔炼{Metal_(k0)}：{seg} 秒后产出一个锭");
            int q = h.Crudo.Sum(x => x);
            sub = T($"Quedan {q} minerales por fundir. El fuego alcanza para {Rato(h.Fuego)}.", $"{q} ores left to smelt. The fire lasts {Rato(h.Fuego)}.", $"还有 {q} 个矿石待熔炼。火还能烧 {Rato(h.Fuego)}。");
            c = Hace;
        }
        else if (k0 >= 0)
        {
            s = T("Le falta fuego: échale leña o carbón", "It needs fire: add wood or coal");
            sub = T("Es la columna de la izquierda.", "It is the column on the left.");
            c = Falta;
        }
        else if (listos > 0)
        {
            s = T(listos == 1 ? "Hay 1 lingote listo" : $"Hay {listos} lingotes listos", listos == 1 ? "1 ingot is ready" : $"{listos} ingots are ready");
            sub = T("Pásalos a tu mochila con el botón verde.", "Move them to your backpack with the green button.");
            c = Tuyo;
        }
        else
        {
            s = llevaCrudo
            ? T("Échale mineral para fundirlo", "Add ore to smelt it")
            : T("Te falta mineral", "You need ore");
            sub = llevaCrudo
            ? T("Lo llevas en la mochila: tócale «Echar».", "You carry some: click “Add”.")
            : T("Pícalo de las vetas de cobre, hierro u oro.", "Mine it from copper, iron or gold veins.");
            c = llevaCrudo ? Pone : Falta;
        }
        Decir(new Rect(r.x + 20, r.y + 54, W - 40, 68), s, sub, c);
        float y = r.y + 134, alto = H - 134 - 20;
        var f = new Rect(r.x + 20, y, 286, alto);
        Redonda(f, Tarjeta, true);
        bool vivo = h.Fuego > 0;
        Di(new Rect(f.x + 14, f.y + 12, 250, 28), T("El fuego", "The fire"), Nombre, vivo ? Color.white : Falta);
        Barra(new Rect(f.x + 14, f.y + 46, f.width - 28, 12), h.Fuego / Motor.TopeFuego, Hace);
        Di(new Rect(f.x + 14, f.y + 62, f.width - 28, 20), vivo
        ? T($"alcanza para {Rato(h.Fuego)}", $"lasts {Rato(h.Fuego)}", $"还能烧 {Rato(h.Fuego)}")
        : T("apagado", "out"), Texto, vivo ? Claro : Falta);
        float y1 = f.y + 92;
        foreach (int id in _lena)
        {
            int n = Tengo(id);
            bool cabe = h.Fuego + Motor.Quema(id) <= Motor.TopeFuego + 1;
            var q = new Rect(f.x + 10, y1, f.width - 20, 62);
            int k = Fila(q, Icon(id), Color.white, Modelos.Nombre(id), n > 0
            ? T($"llevas {n}  ·  {Motor.Quema(id):F0} s", $"you have {n}  ·  {Motor.Quema(id):F0} s", $"你有 {n}  ·  {Motor.Quema(id):F0} 秒")
            : T("no llevas", "none on you"), n > 0 ? Tenue : Falta, cabe ? T("Echar", "Add") : T("Lleno", "Full"), n > 0 && cabe, null, false, 66);
            if (k == 1)
            {
                Ruidos.Golpe("echa", .9f);
                Vuela(Icon(id), q, new Rect(f.x + f.width / 2, f.y + 46, 12, 12));
                Meter(h, id, Input.GetKey(KeyCode.LeftShift)
                ? Math.Max(1, (int)((Motor.TopeFuego + 1 - h.Fuego) / Motor.Quema(id)))
                : 1);
            }
            y1 += 68;
        }
        Di(new Rect(f.x + 14, y1 + 6, f.width - 28, 60), T("Solo se gasta mientras haya algo que fundir. Con Shift echas todo lo que quepa.", "It only burns while there is something to smelt. Hold Shift to add all that fits."), Parrafo, Tenue);
        float x = f.xMax + 14, w = r.xMax - 20 - x;
        void Cab(float x0, int n, string t, Color co)
        {
            Redonda(new Rect(x0, y + 4, 28, 28), co, true);
            Di(new Rect(x0, y + 4, 28, 28), n.ToString(), Centro, new Color(.04f, .05f, .10f));
            Di(new Rect(x0 + 38, y + 4, 240, 28), t, Nombre, co);
        }
        Cab(x + 14, 1, T("Echa el mineral", "Add the ore"), Pone);
        Cab(x + 352, 2, T("Se funde", "It smelts"), Hace);
        Cab(x + 616, 3, T("A tu mochila", "To your backpack"), Tuyo);
        float ah = (alto - 40) / 3;
        for (int k = 0; k < 3; k++)
        {
            var z = new Rect(x, y + 40 + k * ah, w, ah - 10);
            Redonda(z, Tarjeta, true);
            Redonda(new Rect(z.x + 8, z.y + 12, 4, z.height - 24), Color_(k));
            int cr = Motor.Crudos[k], li = Motor.Lingotes[k], n = Tengo(cr), van = Math.Min(n, Motor.TopeCrudo - h.Crudo[k]);
            bool va = k0 == k;
            var tin = Tinta(cr);
            float l = z.height - 34;
            var a = new Rect(z.x + 24, z.y + 17, l, l);
            Cuadro(a, Icon(cr), h.Crudo[k] > 0 ? h.Crudo[k].ToString() : null, h.Crudo[k] > 0 ? Pone : Gris, h.Crudo[k] + n > 0 ? tin : new Color(1, 1, 1, .35f));
            float bx = a.xMax + 12;
            Di(new Rect(bx, z.y + 14, 200, 22), Metal_(k), Nombre, Color_(k));
            Di(new Rect(bx, z.y + 36, 200, 18), n > 0
            ? T($"llevas {n} sin fundir", $"you carry {n} ore", $"你带着 {n} 个矿石")
            : T("no llevas mineral", "no ore on you"), Menor, n > 0 ? Claro : Tenue);
            if (Boton(new Rect(bx, z.y + 60, van > 1 ? 80 : 166, 32), T("Echar 1", "Add 1"), van > 0))
            {
                Ruidos.Golpe("echa", .9f);
                Vuela(Icon(cr), new Rect(bx, z.y + 60, 60, 32), a);
                Meter(h, cr, 1);
            }
            if (van > 1
            && Boton(new Rect(bx + 86, z.y + 60, 80, 32), T($"Echar {van}", $"Add {van}", $"加 {van}"), true))
            {
                Ruidos.Golpe("echa", .9f);
                Vuela(Icon(cr), new Rect(bx + 86, z.y + 60, 60, 32), a);
                Meter(h, cr, van);
            }
            if (h.Crudo[k] > 0
            && Boton(new Rect(bx, z.y + 98, 166, 26), T($"Sacar los {h.Crudo[k]}", $"Take back {h.Crudo[k]}", $"取回 {h.Crudo[k]}"), true))
            {
                Ruidos.Golpe("toma", .8f);
                Sacar(h, cr, h.Crudo[k]);
            }
            float mx = x + 352;
            bool arde = va && h.Arde;
            Di(new Rect(mx - 10, z.y + 10, 150, 38), arde ? $"{Mathf.FloorToInt(_av * 100)} %" : "—", Enorme, arde ? Hace : Tenue);
            Flecha(new Rect(mx, z.y + 52, 130, 50), arde ? _av : 0, Hace, arde);
            Di(new Rect(mx - 10, z.y + 106, 150, 20), va ? arde ? T("fundiendo", "smelting") : T("espera fuego", "waiting for fire")
            : h.Crudo[k] > 0 ? T("en turno", "queued")
            : T($"{Motor.Dura(k):F0} s cada uno", $"{Motor.Dura(k):F0} s each", $"每个 {Motor.Dura(k):F0} 秒"), ChicoC, va && !arde ? Falta : Tenue);
            var b = _rs[k] = new Rect(x + 520, z.y + 17, l, l);
            int hay = h.Listo[k];
            Cuadro(b, Icon(li), hay > 0 ? hay.ToString() : null, hay > 0 ? Tuyo : Gris, hay > 0 ? tin : new Color(1, 1, 1, .35f));
            float gx = b.xMax + 12, gw = z.xMax - gx - 12;
            Di(new Rect(gx, z.y + 16, gw, 20), Modelos.Nombre(li), Texto, hay > 0 ? Color.white : Tenue);
            if (Grande(new Rect(gx, z.y + 42, gw, 44), hay > 0 ? T($"Tomar {hay}", $"Take {hay}", $"取 {hay}") : T("Nada todavía", "Nothing yet"), Tuyo, hay > 0))
                Tomar(h, li, hay, b);
            var mo = new Rect(gx, z.y + 94, 30, 30);
            Icono(mo, Iconos.De("ExtraMat"), hay > 0 ? Tuyo : Tenue);
            Di(new Rect(gx + 38, z.y + 94, gw - 38, 30), T($"llevas {Tengo(li)}", $"you have {Tengo(li)}", $"你有 {Tengo(li)}"), Chico, Claro);
        }
        Vuelos();
    }

    private static string Rato(float s) => s >= 60 ? $"{Mathf.Floor(s / 60):F0} min {s % 60:F0} s" : $"{s:F0} s";

    private static void Tomar(Horno h, int id, int n, Rect de)
    {
        int cabe = n;
        try
        {
            cabe = Carga.Caben(id);
        }
        catch { }
        n = Math.Min(n, cabe);
        if (n <= 0)
            Ruidos.Golpe("falta", .8f);
        else
        {
            Ruidos.Golpe("toma");
            Vuela(Icon(id), de, new Rect(de.xMax + 12, de.y + 77, 30, 30));
            Bien($"+ {n}  {Modelos.Nombre(id)}");
        }
        Sacar(h, id, Math.Max(1, n));
    }

    private static void Fabricar(Rect z)
    {
        var f = Fabricas[_fab = Mathf.Clamp(_fab, 0, Fabricas.Length - 1)];
        int cabe = 0;
        try
        {
            cabe = LocalPlayer.Inventory.GetMaxAmountOf(f.Da) - Tengo(f.Da);
        }
        catch { }
        bool lleno = cabe < f.N, si = Alcanza(f.De);
        string n = (f.N > 1 ? f.N + " × " : "") + Modelos.Nombre(f.Da);
        var fa = f.De.Where(e => Tengo(e.Id) < e.N).ToList();
        Decir(new Rect(z.x, z.y, z.width, 68), lleno ? T("Ya no te cabe más: ", "You cannot carry more: ") + Modelos.Nombre(f.Da)
            : si ? T("Listo para fabricar: ", "Ready to make: ") + n
            : T("Te falta conseguir ", "You still need ") + string.Join(", ", fa.Select(e => $"{e.N - Tengo(e.Id)} × {Modelos.Nombre(e.Id)}")), lleno ? T("Gasta algunos y vuelve.", "Use some and come back.")
            : si ? T("Tócale «Fabricar» y queda en tu mochila.", "Click “Make” and it goes to your backpack.")
            : T("Para hacer: ", "To make: ") + n, lleno || !si ? Falta : Tuyo);
        float y = z.y + 80, h = z.yMax - y;
        var van = Enumerable.Range(0, Fabricas.Length).Where(i => Ingenieria.Buscador.Va(Fabricas[i].Da, Fabricas[i].De.Select(q => q.Id).Append(Fabricas[i].Da), Alcanza(Fabricas[i].De))).ToList();
        var l = van.Select(i => Fabricas[i]).Select(x => (Icon(x.Da), Modelos.Nombre(x.Da) + (x.N > 1 ? $" × {x.N}" : ""), Alcanza(x.De), false)).ToList();
        var zl = new Rect(z.x, y, 312, h);
        int k = Escoger(zl, T("¿Qué quieres hacer?", "What to make?"), l, van.IndexOf(_fab), ref _pagF, T("en verde: ya te alcanza el material", "green: you have the materials"), Ingenieria.Buscador.Alto);
        Ingenieria.Buscador.Barra(zl, ref _pagF);
        if (van.Count == 0)
            Di(new Rect(zl.x + 14, zl.y + 156, zl.width - 28, 44), Ingenieria.Buscador.Nada, ChicoC, Tenue);
        if (k >= 0)
        {
            _fab = van[k];
            Ruidos.Golpe("clic", .7f);
        }
        float x0 = z.x + 324, w = z.width - 324;
        var a = Columna(new Rect(x0, y, 300, h), 1, T("Pide", "Needs"), Pone);
        var b = Columna(new Rect(x0 + 344, y, w - 344 - 44 - 160, h), 2, T("Sale esto", "You get"), Hace);
        var c = Columna(new Rect(x0 + w - 160, y, 160, h), 3, T("Mochila", "Backpack"), Tuyo);
        Flecha(new Rect(x0 + 302, y + 96, 40, 28), f.De.Average(e => Mathf.Clamp01(Tengo(e.Id) / (float)e.N)), Pone, si);
        Flecha(new Rect(x0 + w - 202, y + 96, 40, 28), si && !lleno ? 1 : 0, Tuyo, si && !lleno);
        float hh = Mathf.Min(90, a.height / f.De.Length);
        for (int i = 0; i < f.De.Length; i++)
        {
            var (id, pide) = f.De[i];
            int hay = Tengo(id);
            bool ok = hay >= pide;
            var q = new Rect(a.x, a.y + i * hh, a.width, hh - 8);
            Redonda(q, Gris);
            Cuadro(new Rect(q.x + 8, q.y + (q.height - 60) / 2, 60, 60), Icon(id), null, ok ? Tuyo : Falta, Tinta(id));
            Di(new Rect(q.x + 80, q.y + q.height / 2 - 30, q.width - 86, 24), Modelos.Nombre(id), Medio, Color.white);
            Di(new Rect(q.x + 80, q.y + q.height / 2 - 6, 90, 26), $"{hay} / {pide}", Cifra, ok ? Tuyo : Falta);
            Di(new Rect(q.x + 160, q.y + q.height / 2 - 6, q.width - 166, 26), ok
            ? T("tienes", "you have it")
            : T($"faltan {pide - hay}", $"{pide - hay} short", $"还差 {pide - hay}"), Texto, ok ? Tenue : Falta);
        }
        float t = Mathf.Min(b.width - 10, 140);
        var g = new Rect(b.x + (b.width - t) / 2, b.y + 6, t, t);
        Cuadro(g, Icon(f.Da), f.N > 1 ? "× " + f.N : null, si ? Hace : Gris, si ? Color.white : new Color(1, 1, 1, .5f));
        Di(new Rect(b.x - 6, g.yMax + 10, b.width + 12, 46), Modelos.Nombre(f.Da), MedioC, Color.white);
        var mo = new Rect(c.x + c.width / 2 - 42, c.y + 14, 84, 106);
        Mochila(mo, T($"llevas {Tengo(f.Da)}", $"you have {Tengo(f.Da)}", $"你有 {Tengo(f.Da)}"), si && !lleno);
        if (Grande(new Rect(b.x, b.yMax - 52, b.width, 52), lleno ? T("Lleno", "Full")
            : si ? T("Fabricar", "Make")
            : T("Falta material", "Not enough"), Tuyo, !lleno && si)
            && Time.unscaledTime > _espera)
        {
            _espera = Time.unscaledTime + .3f;
            if (Pagar(f.De))
            {
                Cosas.Dar(f.Da, f.N);
                Ruidos.Golpe("martillo", .8f);
                Ruidos.Golpe("listo", .6f);
                Vuela(Icon(f.Da), g, mo);
                Bien("+ " + n);
            }
            _proxTengo = 0;
        }
        Vuelos();
    }
}
