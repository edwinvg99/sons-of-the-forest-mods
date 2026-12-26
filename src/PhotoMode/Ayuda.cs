// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// Lo que este mod muestra en la guía del juego (F4).
using Comun;
using UnityEngine;
using static Comun.Idioma;
namespace PhotoMode;

internal static class Ayuda
{
    internal static void Crear()
    {
        Accesos_();
        Manual.Crear("PhotoMode", () => T("Modo foto", "Photo mode"), () => new[] { T("Teclas", "Keys") }, (i, p) =>
        {
            string k = p.E(Config.Tecla.Value);
            switch (i)
            {
                default:
                    p.P(T("Entrar y salir", "Enter and leave"), T("El mundo no se pausa: busca un momento tranquilo.", "The world is not paused: pick a quiet moment."), 0, k);
                    p.P(T("Tomar la foto", "Take the photo"), T("Queda en Imágenes > Sons Of The Forest.", "Saved in Pictures > Sons Of The Forest."), 0, T("Clic", "Click"));
                    p.P(T("Mover la cámara", "Move the camera"), T("Con Mayús va más rápido.", "Hold Shift to go faster."), 0, "W A S D");
                    p.P(T("Bajar y subir", "Down and up"), "", 0, "Q / E");
                    p.P(T("Acercar y alejar", "Zoom"), "", 0, T("Rueda", "Wheel"));
                    p.P(T("Inclinar", "Tilt"), "", 0, "← →");
                    p.P(T("Volver al inicio", "Reset"), "", 0, "R");
                    p.P(T("Esconder la ayuda", "Hide the help"), "", 0, "Tab");
                    break;
            }
        });
    }

    private static void Accesos_()
    {
        Accesos.Crear("PhotoMode", "foto", () => T("Modo foto", "Photo mode"), () =>
        {
            if (Config.Activado.Value)
                Camarografo.Instancia?.Entrar();
        }, Config.Tecla, UnityEngine.KeyCode.F9, UnityEngine.KeyCode.None);
    }
}
