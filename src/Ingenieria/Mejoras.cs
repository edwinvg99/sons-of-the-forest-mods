// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// Mejorar un aparato con metal: acero para las máquinas, diamante para el taladro y cobre para la batería. Se paga una vez y se recupera al desarmarlo.
using System;
using System.Linq;
using Comun;
using UnityEngine;
using static Comun.Idioma;
using static Comun.Lienzo;
using static Comun.Flujo;
namespace Ingenieria;

internal static partial class Ventana
{
    private static bool _paga;
    private static string[] Con_(Aparato a, string[] n) =>
        n.Append(a.Mejora ? T("Mejorada", "Upgraded") : T("Mejora", "Upgrade")).ToArray();
    internal static string Mejora_(Tipo t) =>
        t switch { Tipo.Taladro => T("Punta de diamante", "Diamond tip"), Tipo.Bateria => T("Bornes de cobre", "Copper terminals"), _ => T("Piezas de acero", "Steel parts") };

    private static (string Que, string Hoy, string Con)[] Cambia(Tipo t) => t switch
    {
        Tipo.Taladro => new[] { (T("Mineral que saca de la veta", "Ore it gets from the vein"), $"{Motor.DeVeta} %", $"{Motor.DeVetaPunta} %") },
        Tipo.Bateria => new[] { (T("Corriente que guarda al cargar", "Power kept while charging"), $"{Motor.Pierde * 100:F0} %", $"{Motor.PierdeCobre * 100:F0} %") },
        _ => new[] { (T("Rapidez", "Speed"), "100 %", $"{Motor.Rapido * 100:F0} %"), (T("Corriente que gasta", "Power it uses"), $"{Motor.Gasta(t):F0} W", $"{Motor.Gasta(t) * Motor.GastaMas:F0} W") }
    };

    private static (string, string, Color) DeMejora(Aparato a)
    {
        string n = Mejora_(a.Tipo);
        if (a.Mejora)
            return (T("Mejorada: ", "Upgraded: ") + n.ToLower(), a.Tipo == Tipo.Taladro
            ? T("Saca más mineral de cada veta.", "It gets more ore from each vein.")
            : T("Trabaja más rápido y gasta solo un poco más de corriente.", "It works faster and uses only a little more power.", "工作更快，仅多耗少量电力。"), Tuyo);
        var fa = Motor.CuestaMejora(a.Tipo).Where(c => Tengo(c.Id) < c.N).Select(c => $"{c.N - Tengo(c.Id)} × {Modelos.Nombre(c.Id)}").ToList();
        return fa.Count == 0
        ? (T("Ya puedes mejorarla", "You can upgrade it"), T("Toca «Poner la mejora».", "Click “Install the upgrade”."), Hace)
        : (T("Te falta conseguir ", "You still need ") + string.Join(", ", fa), T("El acero sale del horno eléctrico: 2 hierros y 1 carbón.", "Steel comes from the electric furnace: 2 iron and 1 coal."), Falta);
    }

    private static void Mejoras(Rect z, Aparato a)
    {
        var cu = Motor.CuestaMejora(a.Tipo);
        if (cu == null)
            return;
        Redonda(new Rect(z.x, z.y, z.width, 176), Tarjeta, true);
        float x = z.x + 22, y = z.y + 14, mitad = z.width / 2;
        Di(new Rect(x, y, mitad, 26), Mejora_(a.Tipo), Nombre, a.Mejora ? Tuyo : Color.white);
        y += 34;
        foreach (var (que, hoy, con) in Cambia(a.Tipo))
        {
            bool an = mitad < 456;
            float q = an ? mitad - 130 : 250, h = an ? 50 : 74, f = an ? 24 : 30;
            Di(new Rect(x, y, q, 30), que, an ? Chico : Texto, Claro);
            Di(new Rect(x + q, y, h, 30), hoy, Centro, Tenue);
            Di(new Rect(x + q + h, y, f, 30), "→", Centro, Tenue);
            Di(new Rect(x + q + h + f, y, an ? 56 : 80, 30), con, Centro, a.Mejora ? Tuyo : Color.white);
            y += 32;
        }     // en la ventana angosta (batería) el valor nuevo quedaba debajo del material
        Di(new Rect(x, z.y + 136, mitad - 30, 30), a.Mejora
            ? T("Ya la tiene. Si desarmas el aparato, recuperas el material.", "Installed. If you take the device apart, you get the material back.")
            : T("Se paga una vez. Si lo desarmas, recuperas el material.", "You pay once. If you take it apart, you get the material back."), Menor, Tenue);
        if (a.Mejora)
            return;
        x = z.x + mitad + 30;
        bool alcanza = true;
        for (int i = 0; i < cu.Length; i++)
        {
            var (id, n) = cu[i];
            int hay = Tengo(id);
            bool si = hay >= n;
            alcanza &= si;
            var c = new Rect(x, z.y + 14 + i * 54, z.width / 2 - 52, 48);
            Redonda(c, Gris);
            Icono(new Rect(c.x + 8, c.y + 5, 38, 38), Icon(id), si ? Color.white : new Color(1, 1, 1, .45f));
            Di(new Rect(c.x + 56, c.y, c.width - 150, 48), Modelos.Nombre(id), Medio, si ? Color.white : Tenue);
            Di(new Rect(c.xMax - 96, c.y, 84, 48), $"{hay} / {n}", Derecha, si ? Tuyo : Falta);
        }
        if (Boton(new Rect(x, z.y + 126, z.width / 2 - 52, 38), alcanza
            ? T("Poner la mejora", "Install the upgrade")
            : T("Te falta material", "You lack materials"), alcanza && !_paga, alcanza))
            Pagar(a, cu);
    }
#if PRUEBA
    internal static void PMejorar(Aparato a) => Pagar(a, Motor.CuestaMejora(a.Tipo));
#endif
    /// <summary>Primero se le quita al jugador; si quien aloja no la acepta, se le devuelve.</summary>
    private static void Pagar(Aparato a, (int Id, int N)[] cu)
    {
        for (int i = 0; i < cu.Length; i++)
            if (!Minerales.Cosas.Quitar(cu[i].Id, cu[i].N))
            {
                while (--i >= 0)
                    Inge.Dar(cu[i].Id, cu[i].N);
                _proxTengo = 0;
                Dice(T("Te falta material", "You lack materials"));
                return;
            }
        _paga = true;
        _proxTengo = 0;
        Inge.Pedir(Pide.Mejora, a, _ => { }, r =>
        {
            _paga = false;
            _proxTengo = 0;
            if (Inge.Numero(r) == 1)
            {
                a.Mejora = true;
                Ruidos.Golpe("martillo", .8f);
                Ruidos.Golpe("listo", .9f);
                if (Abierta)
                    Dice(T("Mejora puesta", "Upgrade installed"));
            }
            else
            {
                foreach (var (id, n) in cu) Inge.Dar(id, n);
                if (Abierta)
                    Dice(r == null
            ? T("Quien aloja no contestó: te lo devolví.", "The host did not answer: you got it back.")
            : T("Ya la tenía: te lo devolví.", "It already had it: you got it back."));
            }
        });
    }
}
