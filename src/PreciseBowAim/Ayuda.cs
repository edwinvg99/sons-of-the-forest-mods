// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// Lo que este mod muestra en el panel del juego (F4).
using Comun;
using static Comun.Idioma;
namespace PreciseBowAim;

internal static class Ayuda
{
    internal static void Crear() =>
        Manual.Crear("PreciseBowAim", () => T("Puntería del arco", "Bow aim"), () => new[] { T("Cómo funciona", "How it works") }, (i, p) =>
        {
            p.P(T("La curva y el punto", "The curve and the dot"), T("Tensa el arco o el tirachinas: la curva es el camino del tiro y el punto es donde pega.", "Draw the bow or the slingshot: the curve is the path of the shot and the dot is where it hits."));
            p.P(T("Zoom y vista de costado", "Zoom and side view"), T("Salen al tensar el arco del todo, para que el arco no tape la caída.", "They start at full draw, so the bow does not cover the drop."));
            p.P(T("Si el blanco se mueve", "Moving targets"), T("La curva no adivina: apunta un poco por delante.", "The curve cannot guess: aim a little ahead."));
            p.P(T("Qué armas", "Which weapons"), T("Arcos y tirachinas. La ballesta, la lanza y las armas de fuego no.", "Bows and slingshot. Not the crossbow, the spear or firearms."));
            p.P(T("Cambiar grosor, color o zoom", "Change thickness, color or zoom"), T("En la primera hoja de este mod, aquí mismo.", "On the first page of this mod, right here."));
        });
}
