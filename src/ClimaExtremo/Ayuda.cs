// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// La guía de Clima extremo: qué hace cada uno, cómo se anuncia y con qué protegerse.
using System;
using System.Linq;
using Comun;
using static Comun.Idioma;
namespace ClimaExtremo;

internal static class Ayuda
{
    private static readonly Fenomeno[] _todos = Enum.GetValues(typeof(Fenomeno)).Cast<Fenomeno>().Where(f => f != Fenomeno.Nada).ToArray();

    internal static void Crear()
    {
        Accesos_();
        Manual.Crear("ClimaExtremo", () => T("Clima extremo", "Extreme Weather"), () => new[] { T("Cómo funciona", "How it works"), T("Qué hace cada uno", "What each one does"), T("Señales antes de que llegue", "Signs before it comes"), T("Qué construir", "What to build") }, Arma);
    }

    private static void Accesos_()
    {
        Accesos.Crear("ClimaExtremo", "usar", () => T("Usar la estación del clima", "Use the weather station"), null, Config.Tecla, UnityEngine.KeyCode.E, UnityEngine.KeyCode.E, aqui: true);
        Ajustes.Acciones("ClimaExtremo", "lanzar", () => T("Lanzar un clima ahora", "Start weather now"), b =>
        {
            bool va = Clima.Activo && Clima.Mando;
            var hay = Clima.Activo ? Clima.Ahora : null;
            b.Escoge(T("Fuerza", "Strength"), new[] { T("Leve", "Mild"), T("Fuerte", "Strong"), T("Extrema", "Extreme") }, _fuerza - 1, i => _fuerza = i + 1);
            foreach (var f in _todos)
                b.Boton(Textos.Nombre(f), () => Clima.LanzarYa(f, _fuerza), va, hay?.Tipo == f);
            b.Boton(T("Que vuelva la calma", "Bring back the calm"), () => Clima.M.Cortar(Clima.Hora()), va && hay != null);
        }, Estado);
    }

    private static int _fuerza = 2;

    private static string Estado()
    {
        if (!Clima.Activo)
            return null;
        if (!Clima.Mando)
            return T("En cooperativo solo quien aloja la partida puede lanzarlos.", "In co-op, only the host can start them.");
        var e = Clima.Ahora;
        double h = Clima.Hora();
        if (e != null)
            return (Comun.Idioma.Chino
            ? $"当前：{Textos.Nombre(e.Tipo)}，{Textos.Fuerza(e.Fuerza)}，剩余 {Textos.Dura(e.Fin - h)}。"
            : T($"Ahora: {Textos.Nombre(e.Tipo)}, {Textos.Fuerza(e.Fuerza)}. Le quedan {Textos.Dura(e.Fin - h)}.", $"Now: {Textos.Nombre(e.Tipo)}, {Textos.Fuerza(e.Fuerza)}, {Textos.Dura(e.Fin - h)} left."));
        return T("Empieza al cerrar el panel y lo ven todos los jugadores.", "It starts when the panel closes, and every player sees it.");
    }

    private static void Arma(int i, Hojas p)
    {
        string e = p.E(Config.Tecla.Value);
        switch (i)
        {
            case 0:
                p.P(T("Llega solo", "It comes on its own"), T("Cada dos o tres días hay un clima fuerte. Empieza suave, llega a su punto más fuerte y se va.", "Every two or three days there is severe weather. It starts mild, peaks and passes."));
                p.P(T("Cómo saber qué viene", "How to know what is coming"), T("Construye la estación meteorológica: dice qué viene, cuándo y qué hacer. Sin ella, fíjate en las señales.", "Build the weather station: it tells you what is coming, when, and what to do. Without it, watch for the signs."));
                p.P(T("Usar la estación", "Using the station"), T("Mírala y pulsa la tecla.", "Look at it and press the key."), 0, e);
                p.P(T("Tu base", "Your base"), T("El pararrayos la cuida de los rayos. El huracán puede torcer piezas y tumbar algunas; lo torcido se repara. Junto al mar o a un lago, la inundación la puede tapar un rato. Todo se ajusta en este panel.", "The lightning rod protects it from lightning. A hurricane can bend pieces and bring down a few; bent ones can be repaired. By the sea or a lake, a flood may cover it for a while. You can adjust it all in this panel."));
                p.P(T("Probarlos sin esperar", "Trying them without waiting"), T("En la primera hoja de este mod, aquí mismo, hay un botón para cada clima y otro para cortarlo. Solo quien aloja.", "On the first page of this mod, right here, there is a button for each one and another to stop it. Host only."));
                p.P(T("Con amigos", "With friends"), T("Es el mismo clima para todos. Cuánto y cada cuánto lo decide quien aloja.", "It is the same weather for everyone. How much and how often is up to the host."));
                break;
            case 1:
                foreach (var f in _todos)
                    p.P(Textos.Nombre(f), Textos.Hace(f) + " " + T("Qué hacer: ", "What to do: ") + Textos.Consejo(f));
                break;
            case 2:
                foreach (var f in _todos) p.P(Textos.Senal(f), Textos.Nombre(f));
                break;
            default:
                p.P(T("Estación meteorológica", "Weather station"), T("El pronóstico, lo que está pasando y qué hacer.", "The forecast, what is happening now and what to do."), 0, null, -1, ManualPlanos.Cuesta(Obra.Estacion));
                p.P(T("Pararrayos", "Lightning rod"), T("Protege 45 metros a la redonda.", "Protects everything within 45 metres."), 0, null, -1, ManualPlanos.Cuesta(Obra.Rayos));
                p.P(T("Sirena de alerta", "Warning siren"), T("Suena cuando se acerca un clima fuerte.", "Sounds when severe weather is close."), 0, null, -1, ManualPlanos.Cuesta(Obra.Alarma));
                p.P(T("Dónde están", "Where to find them"), T("Libro de planos, pestañas azules y moradas del final, hojas «Clima extremo».", "Blueprint book, blue and purple tabs at the end, “Extreme Weather” pages."));
                p.P(Comun.Mover.Titulo, Comun.Mover.Texto);
                break;
        }
    }
}
