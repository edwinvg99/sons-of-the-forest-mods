// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// Lo que este mod muestra en la guía del juego (F4).
using Comun;
using UnityEngine;
using static Comun.Idioma;
namespace ProgressTree;

internal static class Ayuda
{
    internal static void Crear()
    {
        Accesos_();
        Manual.Crear("ProgressTree", () => T("Árbol de progreso", "Progress tree"), () => new[] { T("Cómo se usa", "How to use it") }, (i, p) =>
        {
            string k = p.E(Config.Tecla.Value);
            switch (i)
            {
                default:
                    p.P(T("Abrir y cerrar el árbol", "Open and close the tree"), "", 0, k);
                    p.P(T("Se llena solo", "It fills itself"), T("Recoge un objeto o entra a una cueva y el logro se pone dorado.", "Pick up an item or enter a cave and the goal turns gold."));
                    p.P(T("Pistas", "Hints"), T("Pasa el ratón por un logro para leer dónde buscarlo.", "Hover over a goal to read where to look for it."));
                    p.P(T("Borde blanco", "White border"), T("Es lo que sigue en esa rama.", "That is what comes next on that branch."));
                    p.P(T("Un árbol por mundo", "One tree per world"), T("En un mundo ya empezado cuenta lo que llevas encima.", "In a world you already started, it counts what you carry."));
                    break;
            }
        });
    }

    private static void Accesos_()
    {
        Accesos.Crear("ProgressTree", "panel", () => T("Árbol de progreso", "Progress tree"), () => Arbol.AbrirYa(), Config.Tecla, UnityEngine.KeyCode.Y, UnityEngine.KeyCode.None);
    }
}
