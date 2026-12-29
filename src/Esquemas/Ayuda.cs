// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// Lo que este mod muestra en el panel del juego (F4). Obligatorio en todo mod: sin esto no se empaqueta ni se publica.
using Comun;
using static Comun.Idioma;
namespace Esquemas;

internal static class Ayuda
{
    internal static void Crear()
    {
        Accesos.Crear("Esquemas", "abrir", () => T("Esquemas de construcción", "Build schematics"), () => Ventana.Abrir(), Config.Tecla, UnityEngine.KeyCode.O, UnityEngine.KeyCode.O);
        Manual.Crear("Esquemas", () => T("Esquemas", "Build Schematics"), () => new[] { T("Cómo funciona", "How it works"), T("Qué se puede hacer", "What you can build"), T("Pegar a lo construido", "Attach to a building"), T("Copiar lo mío", "Copy my building"), T("Builds de la web", "Web Builds") }, (i, p) =>
        {
            if (i == 0)
            {
                p.P(T("Escoger", "Choose"), T("Abre la ventana, escoge qué construir y su tamaño, y mira el plano y lo que cuesta.", "Open the window, pick what to build and its size, and see the plan and its cost."), 0, p.E(Config.Tecla.Value));
                p.P(T("Poner", "Place"), T("Queda en tus manos como un plano del libro: rotar, colocar y cancelar son las teclas de siempre.", "It works like a plan from the book: turning, placing and cancelling use the usual keys."));
                p.P(T("Llenarlo", "Fill it"), T("Lleva los troncos y tablones que pide. Los demás jugadores también pueden echarlos, y Kelvin puede traerte troncos.", "Bring the logs and planks it asks for. Other players can add them too, and Kelvin can bring you logs."), 78);
                p.P(T("Al terminar", "When finished"), T("Queda como construcción normal del juego: se puede cambiar, reforzar y desarmar pieza por pieza.", "It becomes a normal game building: change it, reinforce it and take it apart piece by piece."));
                p.P(T("En un terreno inclinado", "On a slope"), T("Le salen columnas solo, y esas también piden troncos.", "Pillars are added by themselves, and those need logs too."));
            }
            else if (i == 1)
                foreach (Clase k in System.Enum.GetValues(typeof(Clase)))
                    p.P(Ventana.Nombre_(k), Ventana.Hace(k) + ".");
            else if (i == 3)
            {
                p.P(T("Copiar", "Copy"), T("Mira tu construcción, abre la ventana, entra a Copias y Builds y pulsa el botón de copiar.", "Look at your building, open the window, go to Copies and Builds and press the copy button."), 78);
                p.P(T("Repetirla", "Repeat it"), T("Queda guardada con su plano y su costo. Ponla donde quieras, en esta partida o en otra.", "It is saved with its plan and cost. Place it anywhere, in this world or another."));
                p.P(T("Límites", "Limits"), T("Hasta 6000 piezas por copia y 10 copias guardadas. Copia lo que esté unido: troncos, tablones, piedra, puertas y cables. No copia lo que hay dentro de los cofres.", "Up to 6000 pieces per copy and 10 saved copies. It copies what is joined together: logs, planks, stone, doors and wires. It does not copy what is inside chests."));
                p.P(T("Con otros jugadores", "With other players"), T("Todos necesitan este mod. La copia les llega sola cuando la pones.", "Everyone needs this mod. The copy reaches them by itself when you place it."));
            }
            else if (i == 4)
            {
                p.P(T("Conseguir uno", "Get one"), T("Entra a la sección Builds de sotf-mods.com y baja el archivo .json.", "Go to the Builds section of sotf-mods.com and download the .json file."));
                p.P(T("Abrirlo", "Open it"), T("En la ventana, Copias y Builds > Builds de la web > Abrir la carpeta. Deja ahí el archivo y pulsa Actualizar. También salen los que ya tengas en la carpeta de BuildShare.", "In the window, Copies and Builds > Web Builds > Open the folder. Drop the file there and press Refresh. Those already in your BuildShare folder show up too."), 0, p.E(Config.Tecla.Value));
                p.P(T("Ponerlo", "Place it"), T("Se pone como un plano y pide sus materiales. Con Altura lo subes o lo bajas si el terreno no es parejo.", "It is placed as a plan and asks for its materials. Use Height to raise or lower it on uneven ground."));
                p.P(T("Los muy grandes", "Very large ones"), T("Hasta 6000 piezas. Con uno enorme en la mano o sin terminar bajan los FPS; al terminarlo mejora.", "Up to 6000 pieces. A huge one lowers the FPS while you hold it or until it is finished."));
                p.P(T("Compartir el tuyo", "Share yours"), T("En Mis copias, pulsa Guardar esta como Build para la web. El archivo queda en la misma carpeta, listo para subirlo.", "In My copies, press Save this one as a web Build. The file goes to the same folder, ready to upload."));
            }
            else
            {
                p.P(T("Se pega solo", "It snaps by itself"), T("Mira una construcción de troncos con el plano en la mano: se alinea y suena un clic.", "Look at a log building with the plan in your hands: it lines up and clicks."));
                p.P(T("Techo", "Roof"), T("Mira una pared o su viga de arriba.", "Look at a wall or its top beam."));
                p.P(T("Otro piso encima", "Another storey"), T("Mira la pared, o el techo plano, con una casa, un porche o una torre. Si el piso ya tiene paredes, sube solo al siguiente.", "Look at the wall, or the flat roof, with a house, a porch or a tower. If that storey already has walls, it moves up by itself."), 78);
                p.P(T("Agrandar el piso", "Extend the floor"), T("Mira el piso: el nuevo sale por el borde hacia donde miras.", "Look at the floor: the new one grows from the edge you face."));
                p.P(T("Rampa", "Ramp"), T("Mira la puerta o el borde del piso desde afuera: baja hasta el suelo.", "Look at the door or the edge of the floor from outside: it goes down to the ground."));
                p.P(T("Pared", "Wall"), T("Mira el borde o el medio del piso; sobre otra pared, sube un piso.", "Look at the edge or the middle of the floor; on another wall, it goes one storey up."));
            }
        });
        Interruptor.Crear("Esquemas", () => Ventana.Cerrar(), () => { });
    }
}
