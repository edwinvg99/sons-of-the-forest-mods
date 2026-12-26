// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
using RedLoader;
using SonsSdk.Attributes;
using UnityEngine;
using static Comun.Idioma;
namespace Ingenieria;

public static class Config
{
    public static ConfigCategory Category { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<KeyCode> Tecla { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<int> Luces { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<bool> Objetos { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<bool> Avisos { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<float> Volumen { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<float> Ruido { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<float> Leña { get; private set; }

    public static void Init()
    {
        Category = ConfigSystem.CreateFileCategory("Ingenieria", T("Ingeniería", "Engineering"), "Ingenieria.cfg");
        Tecla = Category.CreateEntry("tecla", KeyCode.E, T("Tecla para usar", "Use key"), T("Abre la máquina que se está mirando.", "Opens the machine you are looking at."));
        Luces = Category.CreateEntry("luces", 4, T("Reflectores que alumbran a la vez", "Floodlights lit at once"), T("Los más cercanos. Los demás se ven prendidos pero no alumbran. Bajarlo da más FPS.", "The closest ones. The others look lit but cast no light. Lower means more FPS."));
        Luces.SetRange(0, 10);
        Objetos = Category.CreateEntry("objetos", true, T("Ver lo que va en las cintas", "Show items on belts"), T("Apagado, las cintas siguen trabajando igual.", "When off, belts keep working the same."));
        Avisos = Category.CreateEntry("avisos", true, T("Avisos", "Notices"), T("Cuando falta corriente, se acaba la leña o suena una alarma.", "When power runs short, fuel runs out or an alarm goes off."));
        Volumen = Category.CreateEntry("volumen", .6f, T("Volumen de la sirena", "Siren volume"), T("Solo para ti.", "Only for you."));
        Volumen.SetRange(0f, 1f);
        Ruido = Category.CreateEntry("ruido", .7f, T("Volumen de las máquinas", "Machine volume"), T("El motor de las que trabajan cerca y los avisos de avance y terminado. Solo para ti.", "The sound of nearby running machines and the progress and done chimes. Only for you."));
        Ruido.SetRange(0f, 1f);
        Leña = Category.CreateEntry("lena", 1f, T("Leña que gastan los generadores (manda quien aloja)", "Generator fuel use (host decides)"), T("1 es lo normal: 6 troncos dan 15 minutos a toda marcha. Más bajo, dura más.", "1 is normal: 6 logs give 15 minutes at full load. Lower lasts longer."));
        Leña.SetRange(.25f, 3f);
    }
}
