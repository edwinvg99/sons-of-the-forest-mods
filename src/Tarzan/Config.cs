// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
using RedLoader;
using SonsSdk.Attributes;
using UnityEngine;
using static Comun.Idioma;
namespace Tarzan;

public static class Config
{
    public static ConfigCategory Category { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<KeyCode> Tecla { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<float> Alcance { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<float> Carrera { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<bool> Cansa { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<bool> Mira { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<float> Volumen { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<bool> Textos { get; private set; }

    public static void Init()
    {
        Category = ConfigSystem.CreateFileCategory("Tarzan", "Tarzan", "Tarzan.cfg");
        Textos = Comun.EnPantalla.Crear(Category);
        Tecla = Category.CreateEntry("tecla", KeyCode.LeftAlt, T("Tecla de Tarzán", "Tarzan key"), T("Activa y quita el modo Tarzán. En un árbol, te suelta.", "Turns Tarzan mode on and off. On a tree, lets go."));
        Alcance = Category.CreateEntry("alcance", 13f, T("Alcance del salto", "Leap range"), T("Hasta cuántos metros puede estar el otro árbol.", "How many metres away the other tree can be."));
        Alcance.SetRange(6f, 20f);
        Carrera = Category.CreateEntry("carrera", 1.35f, T("Velocidad a cuatro patas", "Speed on all fours"), T("Cuánto más rápido corres que a pie. 1 es igual.", "How much faster than running on foot. 1 is the same."));
        Carrera.SetRange(1f, 1.8f);
        Cansa = Category.CreateEntry("cansa", true, T("Saltar cansa", "Leaping is tiring"), T("Cada salto gasta energía. Colgado del árbol se recupera.", "Each leap uses stamina. It comes back while you hang on a tree."));
        Mira = Category.CreateEntry("mira", true, T("Marcar el árbol al que saltas", "Mark the tree you will leap to"), T("Una mano en el tronco que estás mirando.", "A hand on the trunk you are looking at."));
        Volumen = Category.CreateEntry("volumen", .7f, T("Volumen", "Volume"), T("De los agarres y los saltos.", "Grabs and leaps."));
        Volumen.SetRange(0f, 1f);
    }
}
