// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// Lo que este mod muestra en la guía del juego (F4).
using Comun;
using UnityEngine;
using static Comun.Idioma;
namespace RescueAlert;

internal static class Ayuda
{
    internal static void Crear()
    {
        Ajustes.Acciones("RescueAlert", "prueba", () => T("Ver cómo sale", "See what it looks like"), b => b.Boton(T("Mostrar un aviso de prueba", "Show a sample notice"), () => Dibujo.Cartel(T("Así sale el aviso cuando alguien cae", "This is the notice you get when someone goes down"), Dibujo.Rojo, 6f)));
        Guia();
    }

    private static void Guia() =>
        Manual.Crear("RescueAlert", () => T("Rescate", "Rescue alert"), () => new[] { T("Cómo funciona", "How it works") }, (i, p) =>
        {
            switch (i)
            {
                default:
                    p.P(T("Cuando alguien cae", "When someone goes down"), T("Dice quién, por qué, a qué distancia y cuánto queda para revivirlo. Lo marca una columna de luz roja.", "It tells you who, why, how far and how long you have to revive them. A column of red light marks the spot."));
                    p.P(T("Al revivir", "After a revive"), (Comun.Idioma.Chino
                        ? $"{Config.Proteccion.Value:0.#} 秒内不受伤害，并有足够体力奔跑。如果因口渴或饥饿倒下，起身时会恢复一些水分和食物。"
                        : T($"{Config.Proteccion.Value:0.#} segundos sin daño y energía para correr. Si caíste por sed o hambre, te levantas con un poco de agua y comida.", $"{Config.Proteccion.Value:0.#} seconds without damage and enough energy to run. If thirst or hunger took you down, you get up with some water and food.")));
                    p.P(T("Sed y hambre", "Thirst and hunger"), T("Avisa antes de que te maten, a ti o a otro jugador.", "It warns you before they kill you or another player."));
                    break;
            }
        });
}
