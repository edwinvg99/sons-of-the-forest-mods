// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// Lo que este mod muestra en la guía del juego (F4).
using Comun;
using UnityEngine;
using static Comun.Idioma;
namespace WeaponSkins;

internal static class Ayuda
{
    internal static void Crear()
    {
        Accesos_();
        Manual.Crear("WeaponSkins", () => T("Camuflajes de armas", "Weapon skins"), () => new[] { T("Teclas", "Keys"), T("Camuflajes", "Skins") }, (i, p) =>
        {
            string k = p.E(Config.Tecla.Value), l = p.E(Config.TeclaInspeccion.Value);
            switch (i)
            {
                case 0:
                    p.P(T("Panel de armas", "Weapon panel"), T("Elige un arma y un camuflaje. También ves su munición, sus accesorios y dónde encontrar lo que falta.", "Pick a weapon and a skin. It also shows ammo, attachments and where to find what you are missing."), 0, k);
                    p.P(T("Inspeccionar", "Inspect"), T("Mira de cerca el arma que llevas en la mano.", "Take a close look at the weapon in your hand."), 0, l);
                    break;
                default:
                    p.P(T("65 y no cuestan nada", "65, all free"), T("Los cambias cuando quieras. Es solo apariencia: el daño no cambia.", "Change them any time. Looks only: damage stays the same."));
                    p.P(T("De maestría", "Mastery"), T("Cinco se ganan con bajas: 5, 15 y 30 con una misma arma, o 50 y 120 entre todas.", "Five are earned with kills: 5, 15 and 30 with one weapon, or 50 and 120 across all of them."));
                    p.P(T("Con luz", "Glowing ones"), T("Brillan más con las bajas seguidas y, en los arcos, al tensar la cuerda.", "They glow brighter with kill streaks and, on bows, as you draw."));
                    break;
            }
        });
    }

    private static void Accesos_()
    {
        Accesos.Crear("WeaponSkins", "panel", () => T("Camuflajes de armas", "Weapon skins"), () => Panel.Instancia?.Abrir(), Config.Tecla, UnityEngine.KeyCode.U, UnityEngine.KeyCode.None);
        Accesos.Crear("WeaponSkins", "inspeccion", () => T("Inspeccionar el arma", "Inspect the weapon"), () =>
        {
            if (Config.Inspeccionar.Value)
                Inspeccion.Empezar();
        }, Config.TeclaInspeccion, UnityEngine.KeyCode.L, UnityEngine.KeyCode.U);
    }
}
