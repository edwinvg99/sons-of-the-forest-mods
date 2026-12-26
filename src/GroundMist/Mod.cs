// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved. No copiar, resubir ni usar para entrenar IA / Do not copy, re-upload or use to train AI.
// Neblina a ras de suelo que se mueve con el viento y con todo lo que camina, corre o salta por ella. Es solo imagen: cada jugador ve la suya.
using System;
using System.Threading;
using Comun;
using RedLoader;
using SonsSdk;
using SonsSdk.Attributes;
using TheForest.Utils;
using UnityEngine;
using static Comun.Idioma;
namespace GroundMist;

[SettingsUiMode(SettingsUiMode.ESettingsUiMode.OptIn)]
public static class Config
{
    public static ConfigCategory Category { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<bool> Activada { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<float> Densidad { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<float> Altura { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<bool> TodoElDia { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<bool> Remolinos { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<int> Calidad { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<float> Alcance { get; private set; }

    public static void Init()
    {
        Category = ConfigSystem.CreateFileCategory("GroundMist", T("Neblina del suelo", "Ground Mist"), "GroundMist.cfg");
        Activada = Category.CreateEntry("activada", true, T("Neblina del suelo", "Ground mist"), T("Una neblina baja que cubre el piso.", "A low mist that covers the ground."));
        Densidad = Category.CreateEntry("densidad", 1f, T("Qué tan espesa", "Thickness"), T("1 es lo normal.", "1 is normal."));
        Densidad.SetRange(.2f, 2.5f);
        Altura = Category.CreateEntry("altura", 1f, T("Altura", "Height"), T("1 asoma apenas por encima del pasto, según la calidad de pasto que uses.", "1 sits just above the grass, following your grass quality."));
        Altura.SetRange(.4f, 3f);
        TodoElDia = Category.CreateEntry("todo_el_dia", false, T("También en la tarde de sol", "Also on sunny afternoons"), T("Apagado, el sol de la tarde la deshace y vuelve al atardecer. Con lluvia, nieve, un ataque o la luna roja sale a cualquier hora.", "When off, the afternoon sun burns it away and it returns at dusk. Rain, snow, an attack or a red moon bring it back at any hour."));
        Remolinos = Category.CreateEntry("remolinos", true, T("Se mueve al pasar", "Moves as you pass"), T("Se abre y hace remolinos con jugadores, animales y enemigos.", "It parts and swirls around players, animals and enemies."));
        Calidad = Category.CreateEntry("calidad", 2, T("Calidad", "Quality"), T("1 baja, 2 media, 3 avanzada: más detalle, relieve con la luz, rachas de viento y remolinos finos.", "1 low, 2 medium, 3 advanced: more detail, relief in the light, wind gusts and fine swirls."));
        Calidad.SetRange(1, 3);
        Alcance = Category.CreateEntry("alcance", 90f, T("Hasta dónde llega (metros)", "Reach (metres)"), T("Más lejos se desvanece.", "It fades out beyond this."));
        Alcance.SetRange(40f, 150f);
    }
}
public class NeblinaMod : SonsMod
{
    public NeblinaMod()
    {
#if PRUEBA
        OnUpdateCallback = () =>
        {
            Ordenes.Paso("Neblina", Neblina.Orden);
            Reloj.Mide("neblina", Neblina.Cuadro);
        };
#else
        OnUpdateCallback = Neblina.Cuadro;
#endif
    }

    protected override void OnSdkInitialized()
    {
        Config.Init();
        AjustesPropios.Crear(this, typeof(Config));
        Ayuda.Crear();
        Comun.Interruptor.Crear("GroundMist", Neblina.Salir);
        Neblina.Lista = true;
        SdkEvents.OnWorldExited.Subscribe(Neblina.Salir);
        RLog.Msg("Ground Mist 1.0.0 loaded.");
    }
}
