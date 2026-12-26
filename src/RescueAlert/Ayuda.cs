// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// Lo que este mod muestra en la guía del juego (F4).
using Comun;
using UnityEngine;
using static Comun.Idioma;
namespace RescueAlert;

internal static class Ayuda
{
    internal static void Crear() =>
        Manual.Crear("RescueAlert", () => T("Rescate", "Rescue alert"), () => new[] { T("Cómo funciona", "How it works") }, (i, p) =>
        {
            switch (i)
            {
                default:
                    p.P(T("Cuando alguien cae", "When someone goes down"), T("Dice quién, por qué, a qué distancia y cuánto queda para revivirlo. Lo marca una columna de luz roja.", "It tells you who, why, how far and how long you have to revive them. A column of red light marks the spot."));
                    p.P(T("Al revivir", "After a revive"), T($"{Config.Proteccion.Value:0.#} segundos sin daño y energía para correr. Si caíste por sed o hambre, te levantas con un poco de agua y comida.", $"{Config.Proteccion.Value:0.#} seconds without damage and enough energy to run. If thirst or hunger took you down, you get up with some water and food."));
                    p.P(T("Sed y hambre", "Thirst and hunger"), T("Avisa antes de que te maten, a ti o a otro jugador.", "It warns you before they kill you or another player."));
                    break;
            }
        });
}
