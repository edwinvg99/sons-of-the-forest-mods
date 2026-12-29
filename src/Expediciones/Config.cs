// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
using RedLoader;
using SonsSdk.Attributes;
using UnityEngine;
using static Comun.Idioma;
namespace Expediciones;

public static class Config
{
    public static ConfigCategory Category { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<KeyCode> Tecla { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<KeyCode> TeclaUsar { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<bool> Panel { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<bool> Marcas { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<float> PanelY { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<int> Ofertas { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<bool> Enemigos { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<float> Volumen { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<bool> Textos { get; private set; }

    public static void Init()
    {
        Category = ConfigSystem.CreateFileCategory("Expediciones", T("Expediciones", "Expeditions"), "Expediciones.cfg");
        Textos = Comun.EnPantalla.Crear(Category);
        Tecla = Category.CreateEntry("tecla", KeyCode.None, T("Tecla de las expediciones", "Expeditions key"), T("Abre la bitácora en cualquier parte. Para aceptar encargos y comprar hay que estar junto al tablero.", "Opens the journal anywhere. You need to be next to the board to accept contracts and buy things."));
        TeclaUsar = Category.CreateEntry("tecla_usar", KeyCode.E, T("Tecla para usar", "Use key"), T("Se sostiene para abrir cajas, cavar, encender la señal y marcar el terreno.", "Hold it to open crates, dig, light the signal and mark the land."));
        Panel = Category.CreateEntry("panel", true, T("Mostrar el encargo en pantalla", "Show the contract on screen"), T("Un cuadro pequeño a la derecha con lo que toca hacer.", "A small box on the right with what to do next."));
        PanelY = Category.CreateEntry("panel_y", .30f, T("Altura del cuadro", "Box height"), T("0 es arriba y 1 es abajo.", "0 is the top and 1 is the bottom."));
        PanelY.SetRange(0f, .85f);
        Marcas = Category.CreateEntry("marcas", true, T("Marcas en el mundo", "World markers"), T("Señala a dónde ir, con la distancia.", "Points to where to go, with the distance."));
        Ofertas = Category.CreateEntry("ofertas", 5, T("Encargos en el tablero", "Contracts on the board"), T("Cuántos hay para escoger. En cooperativo manda el del anfitrión.", "How many to choose from. In co-op the host's value is used."));
        Ofertas.SetRange(3, 6);
        Volumen = Category.CreateEntry("volumen", .8f, T("Volumen", "Volume"), T("Tambores y golpes de los encargos. En 0 se apagan.", "Contract drums and hits. 0 turns them off."));
        Volumen.SetRange(0f, 1f);
        Enemigos = Category.CreateEntry("enemigos", true, T("Encargos con enemigos", "Contracts with enemies"), T("Si lo apagas, solo salen los de buscar, explorar y entregar. En cooperativo manda el del anfitrión.", "When off, only searching, exploring and delivery contracts appear. In co-op the host's value is used."));
    }
}
