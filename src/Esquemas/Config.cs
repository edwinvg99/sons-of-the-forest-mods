// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
using RedLoader;
using SonsSdk.Attributes;
using UnityEngine;
using static Comun.Idioma;
namespace Esquemas;

public static class Config
{
    public static ConfigCategory Category { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<KeyCode> Tecla { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<bool> Encajar { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<bool> Medir { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<bool> Seguir { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<float> Volumen { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<bool> Textos { get; private set; }
    public static ConfigEntry<int> Ultimo { get; private set; }
    public static ConfigEntry<string> Favoritos { get; private set; }

    public static void Init()
    {
        Category = ConfigSystem.CreateFileCategory("Esquemas", T("Esquemas", "Build Schematics"), "Esquemas.cfg");
        Textos = Comun.EnPantalla.Crear(Category);
        Tecla = Category.CreateEntry("tecla", KeyCode.O, T("Tecla de los esquemas", "Schematics key"), T("Abre la ventana para escoger qué construir.", "Opens the window to choose what to build."));
        Encajar = Category.CreateEntry("encajar", true, T("Encajar con lo construido", "Snap to what is built"), T("Al mirar una construcción de troncos, el plano se alinea y se pega a ella.", "When you look at a log building, the plan lines up and attaches to it."));
        Medir = Category.CreateEntry("medir", true, T("Tomar el tamaño de lo construido", "Match the size of the building"), T("Al pegar un techo, una pared u otro piso de casa, usa el ancho y el fondo de lo que ya está.", "A roof, a wall or another storey takes the width and depth of what is already there."));
        Seguir = Category.CreateEntry("seguir", false, T("Seguir poniendo el mismo", "Keep placing the same"), T("Después de poner un plano queda listo otro igual, hasta que canceles.", "After placing a plan another one is ready, until you cancel."));
        Volumen = Category.CreateEntry("volumen", .7f, T("Volumen", "Volume"), T("Los sonidos de la ventana. En 0 se apagan.", "The window sounds. 0 turns them off."));
        Volumen.SetRange(0f, 1f);
        Ultimo = Category.CreateEntry("ultimo", 0, "", "", true);
        Favoritos = Category.CreateEntry("favoritos", "", "", "", true);
    }
}
