// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// Lo que este mod muestra en la guía del juego (F4).
using Comun;
using UnityEngine;
using static Comun.Idioma;
namespace GroundMist;

internal static class Ayuda
{
    internal static void Crear() =>
        Manual.Crear("GroundMist", () => T("Neblina", "Ground mist"), () => new[] { T("Cómo funciona", "How it works") }, (i, p) =>
        {
            switch (i)
            {
                default:
                    p.P(T("Cuándo sale", "When it shows up"), T("Desde el atardecer hasta el final de la mañana. La lluvia, el invierno, una luna roja o un ataque la traen a cualquier hora.", "From dusk until late morning. Rain, winter, a blood moon or an attack bring it at any hour."));
                    p.P(T("Reacciona", "It reacts"), T("Se abre cuando pasas tú, un animal o un enemigo, y con los golpes de un arma.", "It parts when you, an animal or an enemy walk through it, and when you swing a weapon."));
                    p.P(T("Dónde no hay", "Where there is none"), T("Bajo techo y en las cuevas.", "Under a roof and in caves."));
                    p.P(T("Si el juego va lento", "If the game is slow"), T("Baja la calidad en la primera hoja de este mod: la 1 y la 2 cuestan cerca de 1 FPS.", "Lower the quality on the first page of this mod: 1 and 2 cost about 1 FPS."));
                    break;
            }
        });
}
