// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// Lo que este mod muestra en la guía del juego (F4).
using Comun;
using UnityEngine;
using static Comun.Idioma;
namespace WorldStats;

internal static class Ayuda
{
    internal static void Crear()
    {
        Accesos_();
        Manual.Crear("WorldStats", () => T("Estadísticas del mundo", "World stats"), () => new[] { T("Cómo se usa", "How to use it") }, (i, p) =>
        {
            string k = p.E(Config.Tecla.Value);
            switch (i)
            {
                default:
                    p.P(T("Abrir y cerrar el panel", "Open and close the panel"), "", 0, k);
                    p.P(T("Qué muestra", "What it shows"), T("Muertes, enemigos vivos, cuevas, qué tan enojados están los caníbales, cada jugador, el mundo, Kelvin y Virginia.", "Kills, living enemies, caves, how angry the cannibals are, every player, the world, Kelvin and Virginia."));
                    p.P(T("No cambia nada", "It changes nothing"), T("Solo lee los números que el juego ya lleva.", "It only reads the numbers the game already keeps."));
                    break;
            }
        });
    }

    private static void Accesos_()
    {
        Accesos.Crear("WorldStats", "panel", () => T("Estadísticas del mundo", "World stats"), () =>
        {
            if (Config.Activado.Value)
                Panel.Abrir();
        }, Config.Tecla, UnityEngine.KeyCode.F10, UnityEngine.KeyCode.None);
    }
}
