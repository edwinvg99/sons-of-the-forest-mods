// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// Lo que este mod muestra en la guía del juego (F4).
using Comun;
using UnityEngine;
using static Comun.Idioma;
namespace ExtraMat;

internal static class Ayuda
{
    internal static void Crear() =>
        Manual.Crear("ExtraMat", () => T("Manta extra", "Extra mat"), () => new[] { T("Cómo funciona", "How it works") }, (i, p) =>
        {
            switch (i)
            {
                default:
                    p.P(T("Para qué sirve", "What it is for"), T("Da lugar en la mochila a los objetos de otros mods. No sirve para cargar más cosas del juego.", "It makes room in the backpack for items from other mods. It does not let you carry more of the game's own items."));
                    p.P(T("Cómo verla", "How to see it"), T("Con la mochila abierta, lleva el cursor abajo a la izquierda y la cámara lo sigue.", "With the backpack open, move the cursor to the bottom left and the camera follows."));
                    break;
            }
        });
}
