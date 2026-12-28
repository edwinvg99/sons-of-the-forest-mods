// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
using RedLoader;
using SonsSdk.Attributes;
using UnityEngine;
using static Comun.Idioma;
namespace ClimaExtremo;

public enum Frecuencia { Rare, Normal, Often }
public static class Config
{
    public static ConfigCategory Category { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<Frecuencia> Cada { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<bool> Tormentas { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<bool> Huracanes { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<bool> Inundaciones { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<bool> Sequias { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<bool> Ventiscas { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<bool> Nieblas { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<bool> Vendavales { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<bool> Arboles { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<bool> SobreLaBase { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<float> MarMaximo { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<bool> Empuja { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<bool> Avisos { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<float> Volumen { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<float> Ambiente { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<bool> Provocar { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<KeyCode> Tecla { get; private set; }

    public static void Init()
    {
        string manda = T(" En cooperativo manda el del anfitrión.", " In co-op the host's value is used.");
        Category = ConfigSystem.CreateFileCategory("ClimaExtremo", T("Clima extremo", "Extreme Weather"), "ClimaExtremo.cfg");
        const string M = "|";
        ConfigEntry<bool> B(string id, string es, string en, string des, string den, bool v = true) => Category.CreateEntry(id, v, T(es, en), T(des.TrimEnd('|'), den.TrimEnd('|')) + (den.EndsWith(M) ? manda : ""));
        Cada = Category.CreateEntry("cada", Frecuencia.Normal, T("Cada cuánto", "How often"), T("Poco: cada 4 a 8 días del juego. Normal: cada 2 a 4. Seguido: cada día, más o menos.", "Rare: every 4 to 8 game days. Normal: every 2 to 4. Often: about every day.") + manda);
        Tormentas = B("tormentas", "Tormentas eléctricas", "Thunderstorms", "Rayos que caen en árboles y en quien esté cerca." + M, "Lightning that hits trees and whoever is close." + M);
        Huracanes = B("huracanes", "Huracanes", "Hurricanes", "Viento que tumba árboles y empuja, con un ojo de calma en el medio." + M, "Wind that fells trees and pushes you, with a calm eye in the middle." + M);
        Inundaciones = B("inundaciones", "Inundaciones", "Floods", "Sube el mar y se mete en las playas y las partes bajas." + M, "The sea rises over the beaches and low ground." + M);
        Sequias = B("sequias", "Sequías", "Droughts", "Días sin lluvia, con más sed y riesgo de incendio." + M, "Days without rain, with more thirst and fire risk." + M);
        Ventiscas = B("ventiscas", "Nevadas extremas", "Blizzards", "Nieve hasta abajo, mucho frío y casi no se ve." + M, "Snow down to the coast, bitter cold and almost no visibility." + M);
        Nieblas = B("nieblas", "Niebla densa", "Dense fog", "Se ve a pocos metros." + M, "You can only see a few metres." + M);
        Vendavales = B("vendavales", "Vientos fuertes", "Gales", "Ráfagas que empujan y tumban algún árbol." + M, "Gusts that push you and bring down a tree or two." + M);
        Arboles = B("arboles", "Tumbar árboles", "Trees can fall", "El viento y los rayos tumban árboles de verdad; queda la madera." + M, "Wind and lightning really fell trees; you keep the wood." + M);
        SobreLaBase = B("sobre_la_base", "También junto a la base", "Also next to your base", "Si lo prendes, los árboles pueden caer cerca de lo construido y dañarlo." + M, "When on, trees can fall near your buildings and damage them." + M, false);
        MarMaximo = Category.CreateEntry("mar_maximo", 3.5f, T("Subida máxima del mar", "Highest sea rise"), T("En metros. 0 lo apaga. Bájalo si tu base está en la playa.", "In metres. 0 turns it off. Lower it if your base is on the beach.") + manda);
        MarMaximo.SetRange(0f, 6f);
        Empuja = B("empuja", "El viento empuja", "Wind pushes you", "Se siente al aire libre; bajo techo no.", "Felt outdoors; not under a roof.");
        Avisos = B("avisos", "Avisos en pantalla", "On-screen notices", "Cuando algo empieza, se pone fuerte o termina. Con una estación meteorológica avisa antes.", "When something starts, gets strong or ends. A weather station warns you earlier.");
        Volumen = Category.CreateEntry("volumen", .8f, T("Volumen", "Volume"), T("Del viento, los truenos y la sirena de este mod.", "Of this mod's wind, thunder and siren."));
        Volumen.SetRange(0f, 1f);
        Ambiente = Category.CreateEntry("ambiente", .8f, T("Ambiente de tensión", "Tension ambience"), T("Golpes graves, tensión en las tormentas y susurros en la niebla. En 0 se apaga.", "Deep hits, storm tension and whispers in the fog. 0 turns it off."));
        Ambiente.SetRange(0f, 1f);
        Provocar = B("provocar", "Provocarlo desde la estación", "Trigger it from the station", "Agrega una hoja a la ventana de la estación para empezar o cortar cualquiera. Solo quien aloja.", "Adds a page to the station window to start or stop any of them. Host only.", false);
        Tecla = Category.CreateEntry("tecla", KeyCode.E, T("Tecla para usar la estación", "Use station key"), T("Mirando la estación.", "While looking at the station."));
    }
}
