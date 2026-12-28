// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// Lo que este mod muestra en la guía del juego (F4).
using Comun;
using UnityEngine;
using static Comun.Idioma;
namespace MinerHelmet;

internal static class Ayuda
{
    internal static void Crear()
    {
        Accesos_();
        Manual.Crear("MinerHelmet", () => T("Casco minero", "Miner helmet"), () => new[] { T("Cómo se usa", "How to use it") }, (i, p) =>
        {
            string k = p.E(Config.Tecla.Value);
            switch (i)
            {
                default:
                    p.P(T("Ponértelo, y prender o apagar la luz", "Put it on, and switch the light"), "", 0, k);
                    p.P(T("Quitártelo", "Take it off"), "", 0, (Comun.Idioma.Chino ? $"按住 {k}" : T($"Sostener {k}", $"Hold {k}")));
                    p.P(T("No pide nada", "No requirements"), T("No hay que buscarlo ni fabricarlo, y no gasta pilas. Deja las dos manos libres.", "No need to find or craft it, and it uses no batteries. Both hands stay free."));
                    p.P(T("Automática en las cuevas", "Automatic in caves"), T("Se activa en la primera hoja de este mod: con el casco puesto, prende al entrar y apaga al salir.", "Turn it on on the first page of this mod: with the helmet on, it lights up as you enter and goes off as you leave."));
                    break;
            }
        });
    }

    private static void Accesos_()
    {
        Accesos.Crear("MinerHelmet", "casco", () => T("Ponerlo, prender, apagar", "Wear it, lamp on/off"), () => Minero.Toque(), Config.Tecla, UnityEngine.KeyCode.N, UnityEngine.KeyCode.N);
        Accesos.Crear("MinerHelmet", "quitar", () => T("Quitárselo", "Take the helmet off"), () =>
        {
            if (Minero.Puesto)
                Minero.Ponerse(false);
        }, inicio: false);
    }
}
