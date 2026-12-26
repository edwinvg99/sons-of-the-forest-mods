// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved. No copiar, resubir ni usar para entrenar IA / Do not copy, re-upload or use to train AI.
// Panel de estadísticas de la partida (tecla F10): el mundo, cada jugador y las muertes, en el idioma del juego.
// Los datos los lleva el propio juego; aquí solo se leen, y solo mientras el panel está abierto.
using System;
using HarmonyLib;
using Il2CppInterop.Runtime.Injection;
using RedLoader;
using SonsSdk;
using SonsSdk.Attributes;
using SUI;
using UnityEngine;

using static Comun.Idioma;

namespace WorldStats;

[SettingsUiMode(SettingsUiMode.ESettingsUiMode.OptIn)]
public static class Config
{
    public static ConfigCategory Category { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<bool> Activado { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<KeyCode> Tecla { get; private set; }

    public static void Init()
    {
        Category = ConfigSystem.CreateFileCategory("WorldStats", T("Estadísticas", "World Stats"), "WorldStats.cfg");
        Activado = Category.CreateEntry("activado", true, T("Estadísticas activadas", "World stats enabled"), T("Panel con los datos del mundo, los jugadores y las muertes.", "Panel with the data of the world, the players and the kills."));
        Tecla = Category.CreateEntry("tecla", KeyCode.None, T("Tecla del panel", "Panel key"), T("Abre y cierra el panel de estadísticas.", "Opens and closes the stats panel."));
    }
}

public class EstadisticasMod : SonsMod
{
    protected override void OnSdkInitialized()
    {
        Config.Init();      // aquí ya se sabe el idioma del juego
        Comun.AjustesPropios.Crear(this, typeof(Config));
        Ayuda.Crear();
        ClassInjector.RegisterTypeInIl2Cpp<Panel>();
        var go = new GameObject("WorldStats");
        UnityEngine.Object.DontDestroyOnLoad(go);
        go.hideFlags = HideFlags.HideAndDontSave;
        go.AddComponent<Panel>();
        try
        {
            SonsSdk.Networking.Packets.Register(Red.Canal);
            new HarmonyLib.Harmony("edwingg.worldstats").PatchAll(typeof(PaquetePerdido));
        }
        catch (Exception ex)
        {
            RLog.Warning("[Stats] network: " + ex.Message);
        }
        SdkEvents.OnWorldExited.Subscribe(Datos.Olvidar);
        SdkEvents.OnWorldExited.Subscribe(Red.Olvidar);
        RLog.Msg("World Stats 1.0.1 loaded.");
    }
}
