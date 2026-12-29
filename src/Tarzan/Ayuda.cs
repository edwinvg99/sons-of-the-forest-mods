// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// Lo que este mod muestra en el panel del juego (F4). Obligatorio en todo mod: sin esto no se empaqueta ni se publica.
using Comun;
using UnityEngine;
using static Comun.Idioma;
namespace Tarzan;

internal static class Ayuda
{
    internal static void Crear()
    {
        Accesos.Crear("Tarzan", "modo", () => T("Modo Tarzán", "Tarzan mode"), () => Mono.Tecla(), Config.Tecla, KeyCode.LeftAlt, KeyCode.LeftAlt);
        Manual.Crear("Tarzan", () => T("Tarzán", "Tarzan"), () => new[] { T("Cómo funciona", "How it works"), T("En el árbol", "On the tree"), T("Saltar", "Leaping") }, (i, p) =>
        {
            if (i == 0)
            {
                p.P(T("Entrar y salir", "Enter and leave"), T("Un toque a la tecla guarda lo que llevas en la mano y empieza el modo. Otro toque lo quita y te lo devuelve.", "Tap the key to put away what you hold and start the mode. Tap again to leave and get it back."), 0, p.E(Config.Tecla.Value));
                p.P(T("Correr", "Run"), T("Con Mayús corres a cuatro patas. En los ajustes escoges la velocidad, o lo apagas para correr de pie.", "Hold Shift to run on all fours. Pick the speed in the settings, or turn it off to run upright."));
                p.P(T("Subirte a un árbol", "Get on a tree"), T("Mira un árbol cercano y pulsa Espacio, o toca la tecla a su lado. También te agarras en plena caída si pulsas Espacio junto a un tronco.", "Look at a nearby tree and press Space, or tap the key next to it. You can also catch a trunk while falling with Space."));
                p.P(T("Cuándo no se puede", "When you can't"), T("En cuevas, en el agua, planeando, o cargando troncos, piedras grandes o un cuerpo.", "In caves, in water, while gliding, or while carrying logs, large stones or a body."));
            }
            else if (i == 1)
            {
                p.P(T("Trepar", "Climb"), T("W y S suben y bajan. Con Mayús subes más rápido, y bajas resbalando.", "W and S go up and down. Hold Shift to climb faster, or to slide down."));
                p.P(T("Dar la vuelta", "Go around"), T("A y D giran alrededor del tronco. Con el ratón miras a donde quieras.", "A and D move around the trunk. Look anywhere with the mouse."));
                p.P(T("Ramas", "Branches"), T("Las del árbol donde estás se apartan solo para ti, para que veas.", "The ones on your tree move away, only for you, so you can see."));
                p.P(T("Soltarse", "Let go"), T("Toca la tecla. Desde muy alto la caída te hace daño, como siempre.", "Tap the key. A long fall hurts, as usual."), 0, p.E(Config.Tecla.Value));
                p.P(T("Cuáles no", "Which ones not"), T("Los arbolitos y los que ya recibieron hachazos no aguantan. Si tumban el árbol donde estás, te caes.", "Saplings and trees already hit with an axe won't hold you. If your tree is felled, you fall."));
            }
            else
            {
                p.P(T("De árbol en árbol", "Tree to tree"), T("Mira otro tronco: sale la huella de una mano. Pulsa Espacio y saltas a él. Si miras más arriba, llegas más alto.", "Look at another trunk: a handprint appears. Press Space to leap to it. Look higher to land higher."));
                p.P(T("Seguido", "Chain"), T("Deja Espacio pulsado y mira al siguiente: encadenas saltos y cada uno va más rápido, hasta cinco.", "Hold Space and look at the next one: leaps chain together, each one faster, up to five."));
                p.P(T("Energía", "Stamina"), T("Cada salto gasta un poco. Sin energía solo llegas a la mitad de lejos. Se puede quitar en los ajustes.", "Each leap uses a little. When exhausted you only reach half as far. You can turn this off in the settings."));
                p.P(T("Sin árbol a la vista", "No tree in sight"), T("De espaldas al tronco, Espacio te lanza hacia adelante.", "Facing away from the trunk, Space throws you forward."));
                p.P(T("Con amigos", "With friends"), T("Quien tenga el mod te ve trepar y saltar. Los demás te ven moverte sin la postura.", "Players with the mod see you climb and leap. The rest see you move without the pose."));
            }
        });
        Interruptor.Crear("Tarzan", () => Mono.Salir(), () => { });
    }
}
