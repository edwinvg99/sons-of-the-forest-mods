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
                    p.P(T("69 camuflajes", "69 skins"), T("Cada arma sube de nivel con sus bajas y va abriendo camuflajes. Con «Por niveles: no» quedan todos abiertos menos los de maestría. Es solo apariencia: el daño no cambia.", "Each weapon levels up with its kills and unlocks skins. Turn \"By levels\" off to open all of them except mastery. Looks only: damage stays the same."));
                    int v = Maestria.Veces;
                    p.P(T("De maestría", "Mastery"), Comun.Idioma.Chino
            ? $"九款通过击杀获得：单把武器 {25 * v}、{60 * v}、{100 * v} 和 {200 * v} 次，所有武器合计 {150 * v}、{300 * v}、{500 * v} 和 {1000 * v} 次；最后一款需要在 5 把武器上解锁暗物质。"
            : T($"Nueve se ganan con bajas: {25 * v}, {60 * v}, {100 * v} y {200 * v} con una misma arma; {150 * v}, {300 * v}, {500 * v} y {1000 * v} entre todas; y la última, con Materia oscura en 5 armas.", $"Nine are earned with kills: {25 * v}, {60 * v}, {100 * v} and {200 * v} with one weapon; {150 * v}, {300 * v}, {500 * v} and {1000 * v} across all of them; and the last one with Dark matter on 5 weapons."));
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
