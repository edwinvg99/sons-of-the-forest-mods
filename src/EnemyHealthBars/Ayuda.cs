// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// Lo que este mod muestra en la guía del juego (F4).
using Comun;
using UnityEngine;
using static Comun.Idioma;
namespace EnemyHealthBars;

internal static class Ayuda
{
    internal static void Crear() =>
        Manual.Crear("EnemyHealthBars", () => T("Barras de vida", "Health bars"), () => new[] { T("Cómo funciona", "How it works") }, (i, p) =>
        {
            switch (i)
            {
                default:
                    p.P(T("Solo lo que ves", "Only what you see"), T("Nada sale a través de paredes, rocas o terreno.", "Nothing shows through walls, rocks or terrain."));
                    p.P(T("El tramo claro", "The light section"), T("Es el daño que acabas de hacer.", "The damage you just dealt."));
                    p.P(T("Verde, amarillo y rojo", "Green, yellow and red"), T("Rojo es que está por caer.", "Red means it is about to fall."));
                    p.P(T("Si entras a la partida de alguien", "If you join someone"), T("Lo necesitan tú y quien aloja. Si no, no ves barras.", "You and the host both need it. Otherwise you see no bars."));
                    break;
            }
        });
}
