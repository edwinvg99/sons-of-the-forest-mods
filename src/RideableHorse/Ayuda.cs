// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// Lo que este mod muestra en la guía del juego (F4).
using Comun;
using UnityEngine;
using static Comun.Idioma;
namespace RideableHorse;

internal static class Ayuda
{
    internal static void Crear()
    {
        Accesos_();
        Manual.Crear("RideableHorse", () => T("Caballo", "Horse"), () => new[] { T("Teclas", "Keys"), T("Trineo de troncos", "Log sled"), T("Bueno saberlo", "Good to know") }, (i, p) =>
        {
            string k = p.E(Config.Tecla.Value), h = p.E(Config.TeclaTrineo.Value);
            switch (i)
            {
                case 0:
                    p.P(T("Llamarlo o montarlo", "Call or ride it"), T("De lejos le silbas y viene. De cerca lo montas o te bajas. Junto al caballo montado de otro jugador, te subes atrás.", "From afar you whistle and it comes. Up close you get on or off. Next to another player on their horse, you sit behind them."), 0, k);
                    p.P(T("Sígueme o quédate aquí", "Follow me or stay"), "", 0, (Comun.Idioma.Chino ? $"Shift + {k}" : T($"Mayús + {k}", $"Shift + {k}")));
                    p.P(T("Cambiar el pelaje", "Change its coat"), T("Hay nueve.", "There are nine."), 0, $"Alt + {k}");
                    p.P(T("Cabalgar", "Ride"), T("Va hacia donde miras.", "It goes where you look."), 0, "W A S D");
                    p.P(T("Galopar", "Gallop"), "", 0, T("Mayús", "Shift"));
                    p.P(T("Saltar", "Jump"), "", 0, T("Espacio", "Space"));
                    break;
                case 1:
                    p.P(T("Enganchar el trineo", "Hitch the sled"), T("El trineo de troncos del juego, cerca de la cola. Hasta 3 trineos: 24 troncos en un viaje.", "The game's own log sled, close to its tail. Up to 3 sleds: 24 logs per trip."), 0, h);
                    p.P(T("Soltarlos", "Unhitch them"), "", 0, (Comun.Idioma.Chino ? $"Shift + {h}" : T($"Mayús + {h}", $"Shift + {h}")));
                    p.P(T("Con carga", "When loaded"), T("Galopa más despacio, se cansa antes y no salta.", "It gallops slower, tires sooner and cannot jump."));
                    break;
                default:
                    p.P(T("Pelear montado", "Fighting on horseback"), T("Mantén clic derecho: sigue su rumbo mientras apuntas hacia los lados.", "Hold right click: it keeps its course while you aim sideways."));
                    p.P(T("Por dónde no va", "Where it will not go"), T("Agua honda y cuevas.", "Deep water and caves."));
                    p.P(T("Se guarda con la partida", "Saved with your game"), T("Cada mundo y cada jugador tiene su propio caballo.", "Every world and every player has their own horse."));
                    break;
            }
        });
    }

    private static void Accesos_()
    {
        Accesos.Crear("RideableHorse", "caballo", () => T("Llamarlo o montarlo", "Call or ride it"), () => Montura.Instancia?.Accion(), Config.Tecla, UnityEngine.KeyCode.J, UnityEngine.KeyCode.J);
        Accesos.Crear("RideableHorse", "trineo", () => T("Enganchar el trineo", "Hitch the sled"), () => Montura.Instancia?.AccionTrineo(false), Config.TeclaTrineo, UnityEngine.KeyCode.H, UnityEngine.KeyCode.H);
        Accesos.Crear("RideableHorse", "modo", () => T("Que siga o se quede", "Follow or stay"), () => Montura.Instancia?.CambiarModo());
        Accesos.Crear("RideableHorse", "pelaje", () => T("Cambiarle el pelaje", "Change its coat"), () => Montura.Instancia?.CambiarPelaje(), inicio: false);
    }
}
