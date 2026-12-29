// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
using RedLoader;
using SonsSdk.Attributes;
using UnityEngine;
using static Comun.Idioma;
namespace Agricultura;

public static class Config
{
    public static ConfigCategory Category { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<float> Ritmo { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<bool> Sed { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<bool> Suelo { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<bool> Plagas { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<bool> Deposito { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<float> Hallazgo { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<KeyCode> TeclaUsar { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<KeyCode> TeclaBolsa { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<bool> Kelvin { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<float> Ruido { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<bool> Textos { get; private set; }
    private static ConfigEntry<int> _pista;

    /// <summary>A quien empieza se le dice tres veces cómo abrir la guía; después, nunca más.</summary>
    internal static bool FaltaPista()
    {
        try
        {
            if (_pista.Value >= 3)
                return false;
            _pista.Value++;
            Category.SaveToFile(false);
            return true;
        }
        catch
        {
            return false;
        }
    }

    public static void Init()
    {
        Category = ConfigSystem.CreateFileCategory("Agricultura", T("Agricultura", "Farming"), "Agricultura.cfg");
        Textos = Comun.EnPantalla.Crear(Category);
        Ritmo = Category.CreateEntry("ritmo", 1f, T("Rapidez de los cultivos", "Crop growth speed"), T("1 es lo normal: el maíz tarda unos 3 días. En cooperativo manda la del anfitrión.", "1 is normal: corn takes about 3 days. In co-op the host's value is used."));
        Ritmo.SetRange(.25f, 5f);
        Sed = Category.CreateEntry("sed", true, T("Los cultivos necesitan agua", "Crops need water"), T("Si lo apagas, la tierra nunca se seca. En cooperativo manda el del anfitrión.", "When off, the soil never dries out. In co-op the host's value is used."));
        Suelo = Category.CreateEntry("suelo", true, T("La tierra se cansa", "Soil gets tired"), T("Cada cosecha gasta la tierra: hay que abonar y rotar cultivos. En cooperativo manda el del anfitrión.", "Each harvest uses up the soil, so you fertilize and rotate crops. In co-op the host's value is used."));
        Plagas = Category.CreateEntry("plagas", true, T("Plagas y maleza", "Pests and weeds"), T("Hongo, pulgón y maleza. En cooperativo manda el del anfitrión.", "Fungus, aphids and weeds. In co-op the host's value is used."));
        Deposito = Category.CreateEntry("deposito", true, T("Los aspersores gastan agua", "Sprinklers use up water"), T("La toman de un bidón o depósito a menos de 16 metros. En cooperativo manda el del anfitrión.", "From a barrel or tank within 16 meters. In co-op the host's value is used."));
        Hallazgo = Category.CreateEntry("hallazgo", 20f, T("Encontrar semillas (%)", "Find seeds (%)"), T("Al recoger plantas silvestres, con qué frecuencia sale una semilla.", "How often picking wild plants also gives you a seed."));
        Hallazgo.SetRange(0f, 100f);
        Kelvin = Category.CreateEntry("kelvin", true, T("Kelvin ayuda en el huerto", "Kelvin helps in the garden"), T("Agrega «cuida el huerto» a su cuaderno cuando hay parcelas cerca.", "Adds “tend the garden” to his notepad when there are plots nearby."));
        Ruido = Category.CreateEntry("ruido", .7f, T("Volumen de las ventanas", "Window sounds volume"), T("Al echar, recoger y preparar abonos. Solo para ti.", "When you add, collect and make fertilizer. Only for you."));
        Ruido.SetRange(0f, 1f);
        _pista = Category.CreateEntry("veces_guia", 0, "", "");
        TeclaUsar = Category.CreateEntry("tecla_usar", KeyCode.E, T("Tecla del huerto", "Garden key"), T("Sembrar, regar y cosechar. Sostenida, quita la parcela.", "Plant, water and harvest. Hold it to remove the plot."));
        TeclaBolsa = Category.CreateEntry("tecla_bolsa", KeyCode.R, T("Tecla de las semillas", "Seeds key"), T("Mirando una parcela: cambia de semilla o de abono. Sostenida, abre la bolsa y la guía.", "While looking at a plot: switch seed or fertilizer. Hold it to open the bag and the guide."));
    }
}
