// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// Lo que este mod muestra en la guía del juego (F4).
using Comun;
using UnityEngine;
using static Comun.Idioma;
namespace DogCompanion;

internal static class Ayuda
{
    internal static void Crear()
    {
        Accesos_();
        Manual.Crear("DogCompanion", () => T("Perra", "Dog"), () => new[] { T("Teclas", "Keys"), T("Qué hace sola", "What she does") }, (i, p) =>
        {
            string k = p.E(Config.Tecla.Value);
            switch (i)
            {
                case 0:
                    p.P(T("Llamarla o acariciarla", "Call or pet her"), "", 0, k);
                    p.P(T("Sígueme o quédate aquí", "Follow me or stay"), "", 0, (Comun.Idioma.Chino ? $"Shift + {k}" : T($"Mayús + {k}", $"Shift + {k}")));
                    p.P(T("Que traiga algo", "Fetch"), T("Trae el objeto que miras. Si no miras nada, recoge tus flechas.", "She brings the item you look at. If you look at nothing, she collects your arrows."), 0, $"Alt + {k}");
                    p.P(T("Cambiar el pelaje", "Change her coat"), T("Hay ocho.", "There are eight."), 0, $"Ctrl + {k}");
                    p.P(T("Mandarla a descansar", "Send her to rest"), "", 0, (Comun.Idioma.Chino ? $"按住 {k}" : T($"Sostener {k}", $"Hold {k}")));
                    break;
                default:
                    p.P(T("Avisa", "She warns you"), T("Gruñe y mira hacia los enemigos que se acercan.", "She growls and looks at approaching enemies."));
                    p.P(T("Rastrea", "She tracks"), T("Cuando un animal cae cerca, síguela hasta él.", "When an animal falls nearby, follow her to it."));
                    p.P(T("Cuevas", "Caves"), T("No entra: te espera afuera.", "She does not go in: she waits outside."));
                    break;
            }
        });
    }

    private static void Accesos_()
    {
        Accesos.Crear("DogCompanion", "perra", () => T("Llamarla o acariciarla", "Call or pet her"), () => Compania.Instancia?.Accion(), Config.Tecla, UnityEngine.KeyCode.P, UnityEngine.KeyCode.K);
        Accesos.Crear("DogCompanion", "traer", () => T("Que traiga lo que miras", "Fetch what you look at"), () => Compania.Instancia?.Pedir());
        Accesos.Crear("DogCompanion", "modo", () => T("Que siga o se quede", "Follow or stay"), () => Compania.Instancia?.CambiarModo());
        Accesos.Crear("DogCompanion", "descansa", () => T("Mandarla a descansar", "Send her to rest"), () => Compania.Instancia?.Descansar(), inicio: false);
        Accesos.Crear("DogCompanion", "pelaje", () => T("Cambiar el pelaje de la perra", "Change the dog coat"), () => Compania.Instancia?.CambiarPelaje(), inicio: false);
    }
}
