// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
using RedLoader;
using SonsSdk.Attributes;
using UnityEngine;
using static Comun.Idioma;
namespace ClimaExtremo;

public enum Frecuencia { Rare, Normal, Often }
public enum Destrozo { Off, Light, Normal, Severe }
public static class Config
{
    public static ConfigCategory Category { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<Frecuencia> Cada { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<float> Largura { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<bool> Tormentas { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<bool> Huracanes { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<bool> Inundaciones { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<bool> Sequias { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<bool> Ventiscas { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<bool> Nieblas { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<bool> Vendavales { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<bool> Arboles { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<bool> SobreLaBase { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<float> CuantosArboles { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<Destrozo> Dano { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<bool> Muebles { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<float> MarMaximo { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<float> LagoMaximo { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<bool> Empuja { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<float> Fuerza { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<bool> Arrastra { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<bool> Avisos { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<float> Volumen { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<float> Ambiente { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<bool> Provocar { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<KeyCode> Tecla { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<bool> Textos { get; private set; }

    public static void Init()
    {
        string manda = T(" En cooperativo manda el del anfitrión.", " In co-op the host's value is used.");
        Category = ConfigSystem.CreateFileCategory("ClimaExtremo", T("Clima extremo", "Extreme Weather"), "ClimaExtremo.cfg");
        Textos = Comun.EnPantalla.Crear(Category);
        const string M = "|";
        ConfigEntry<bool> B(string id, string es, string en, string des, string den, bool v = true) => Category.CreateEntry(id, v, T(es, en), T(des.TrimEnd('|'), den.TrimEnd('|')) + (den.EndsWith(M) ? manda : ""));
        Cada = Category.CreateEntry("cada", Frecuencia.Normal, T("Cada cuánto", "How often"), T("Poco: cada 4 a 7 días del juego. Normal: cada 2 o 3. Seguido: cada día, más o menos.", "Rare: every 4 to 7 game days. Normal: every 2 or 3. Often: about every day.") + manda);
        Largura = Category.CreateEntry("duracion", 1f, T("Cuánto duran", "How long they last"), T("1 es lo normal: de 3 a 10 horas del juego. 0.5 es la mitad y 2 el doble.", "1 is normal: 3 to 10 game hours. 0.5 is half and 2 is double.") + manda);
        Largura.SetRange(.5f, 2f);
        Tormentas = B("tormentas", "Tormentas eléctricas", "Thunderstorms", "Rayos que caen en árboles y en quien esté cerca." + M, "Lightning that hits trees and whoever is close." + M);
        Huracanes = B("huracanes", "Huracanes", "Hurricanes", "Viento que tumba árboles y empuja, con un ojo de calma en el medio." + M, "Wind that fells trees and pushes you, with a calm eye in the middle." + M);
        Inundaciones = B("inundaciones", "Inundaciones", "Floods", "Suben el mar, los lagos y las lagunas, y se meten en la tierra." + M, "The sea, lakes and ponds rise over the land." + M);
        Sequias = B("sequias", "Sequías", "Droughts", "Días sin lluvia, con más sed y riesgo de incendio." + M, "Days without rain, with more thirst and fire risk." + M);
        Ventiscas = B("ventiscas", "Nevadas extremas", "Blizzards", "Nieve hasta abajo, mucho frío y casi no se ve." + M, "Snow down to the coast, bitter cold and almost no visibility." + M);
        Nieblas = B("nieblas", "Niebla densa", "Dense fog", "Se ve a pocos metros." + M, "You can only see a few metres." + M);
        Vendavales = B("vendavales", "Vientos fuertes", "Gales", "Ráfagas que empujan y tumban algún árbol." + M, "Gusts that push you and bring down a tree or two." + M);
        Arboles = B("arboles", "Tumbar árboles", "Trees can fall", "El viento y los rayos tumban árboles de verdad; queda la madera." + M, "Wind and lightning really fell trees; you keep the wood." + M);
        SobreLaBase = B("sobre_la_base", "También junto a la base", "Also next to your base", "Los árboles pueden caer junto a lo construido y golpearlo. Apágalo para que caigan lejos." + M, "Trees can fall next to your buildings and hit them. Turn it off to keep them away." + M);
        CuantosArboles = Category.CreateEntry("cuantos_arboles", 1f, T("Cuántos árboles caen", "How many trees fall"), T("1 es lo normal. 0.5 es la mitad y 3 el triple.", "1 is normal. 0.5 is half and 3 is triple.") + manda);
        CuantosArboles.SetRange(.25f, 3f);
        Dano = Category.CreateEntry("dano_base", Destrozo.Normal, T("Daño a la base", "Damage to your base"), T("Nada: no la toca. Leve: tuerce piezas, sin tumbarlas. Normal: puede tumbar unas pocas. Fuerte: puede tumbar muchas. Lo torcido se repara.", "Off: never. Light: bends pieces but none fall. Normal: a few may fall. Severe: many may fall. Bent pieces can be repaired.") + manda);
        Muebles = B("danar_muebles", "También muebles y máquinas", "Furniture and machines too", "El viento puede romper muebles, almacenes y máquinas que estén al aire libre. Se puede perder lo guardado." + M, "Wind can break furniture, storage and machines left in the open. Stored items may be lost." + M, false);
        MarMaximo = Category.CreateEntry("mar_maximo", 3.5f, T("Subida máxima del mar", "Highest sea rise"), T("En metros. 0 lo apaga. Bájalo si tu base está en la playa.", "In metres. 0 turns it off. Lower it if your base is on the beach.") + manda);
        MarMaximo.SetRange(0f, 6f);
        LagoMaximo = Category.CreateEntry("lago_maximo", 3f, T("Subida máxima de los lagos", "Highest lake rise"), T("En metros. 0 lo apaga. Bájalo si tu base está junto a un lago.", "In metres. 0 turns it off. Lower it if your base is by a lake.") + manda);
        LagoMaximo.SetRange(0f, 4f);
        Empuja = B("empuja", "El viento empuja", "Wind pushes you", "Se siente al aire libre; bajo techo no. Agachado resistes mejor.", "Felt outdoors; not under a roof. Crouch to resist it.");
        Fuerza = Category.CreateEntry("fuerza_viento", 1f, T("Fuerza del viento", "Wind strength"), T("Cuánto arrastra. 1 es lo normal, 2 el doble.", "How hard it drags. 1 is normal, 2 is double."));
        Fuerza.SetRange(.25f, 2f);
        Arrastra = B("arrastra", "Arrastra animales y objetos", "Drags animals and objects", "En los huracanes, los animales pequeños y lo que esté suelto se van con las ráfagas." + M, "In hurricanes, small animals and loose items are carried by the gusts." + M);
        Avisos = B("avisos", "Avisos en pantalla", "On-screen notices", "Cuando algo empieza, se pone fuerte o termina. Con una estación meteorológica avisa antes.", "When something starts, gets strong or ends. A weather station warns you earlier.");
        Volumen = Category.CreateEntry("volumen", .8f, T("Volumen", "Volume"), T("Del viento, los truenos y la sirena de este mod.", "Of this mod's wind, thunder and siren."));
        Volumen.SetRange(0f, 1f);
        Ambiente = Category.CreateEntry("ambiente", .8f, T("Ambiente de tensión", "Tension ambience"), T("Golpes graves, tensión en las tormentas y susurros en la niebla. En 0 se apaga.", "Deep hits, storm tension and whispers in the fog. 0 turns it off."));
        Ambiente.SetRange(0f, 1f);
        Provocar = B("provocar", "Provocarlo desde la estación", "Trigger it from the station", "Agrega una hoja a la ventana de la estación para empezar o cortar cualquiera. Solo quien aloja.", "Adds a page to the station window to start or stop any of them. Host only.", false);
        Tecla = Category.CreateEntry("tecla", KeyCode.E, T("Tecla para usar la estación", "Use station key"), T("Mirando la estación.", "While looking at the station."));
    }
}
