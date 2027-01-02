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
    [SettingsUiInclude] public static ConfigEntry<int> Faroles { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<bool> Orden { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<bool> Encajar { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<bool> Soportes { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<bool> Objetos { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<bool> Color { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<bool> Avisos { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<float> Volumen { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<float> Ruido { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<float> Leña { get; private set; }
    // lo de los minerales sigue en su archivo de antes, así quien ya los usaba conserva lo suyo
    [SettingsUiInclude] public static ConfigEntry<float> Densidad { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<int> Dias { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<int> Distancia { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<bool> Letrero { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<bool> Brillo { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<bool> Tapa { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<bool> Textos { get; private set; }

    public static void Init()
    {
        Category = ConfigSystem.CreateFileCategory("Ingenieria", T("Ingeniería", "Engineering"), "Ingenieria.cfg");
        Textos = Comun.EnPantalla.Crear(Category);
        Tecla = Category.CreateEntry("tecla", KeyCode.E, T("Tecla para usar", "Use key"), T("Abre la máquina que se está mirando.", "Opens the machine you are looking at."));
        Luces = Category.CreateEntry("luces", 4, T("Reflectores que alumbran a la vez", "Floodlights lit at once"), T("Los más cercanos. Los demás se ven prendidos pero no alumbran. Bajarlo da más FPS.", "The closest ones. The others look lit but cast no light. Lower means more FPS."));
        Luces.SetRange(0, 10);
        Faroles = Category.CreateEntry("faroles", 4, T("Faroles que alumbran a la vez", "Lamps lit at once"), T("Los más cercanos. Los demás se ven prendidos pero no alumbran. Bajarlo da más FPS.", "The closest ones. The others look lit but cast no light. Lower means more FPS."));
        Faroles.SetRange(0, 10);
        Orden = Category.CreateEntry("orden", true, T("Cables ordenados", "Tidy wires"), T("Van por el piso y en línea recta. Para llevarlos por arriba, usa postes. Apagado, cuelgan de un aparato a otro.", "They run along the floor in straight lines. To take them overhead, use poles. When off, they hang from one device to the other."));
        Encajar = Category.CreateEntry("encajar", true, T("Las cintas encajan solas", "Belts snap together"), T("Al ponerlas cerca de otra cinta, una máquina o un almacén.", "When placed near another belt, a machine or a storage."));
        Soportes = Category.CreateEntry("soportes", true, T("Cintas con los soportes del juego (manda quien aloja)", "Belts use the game's holders (host decides)"), T("Sacan y meten troncos, piedras, palos y demás en los soportes que construyes en el juego.", "They take and place logs, stones, sticks and more in the holders you build in the game."));
        Objetos = Category.CreateEntry("objetos", true, T("Ver lo que va en las cintas", "Show items on belts"), T("Apagado, las cintas siguen trabajando igual.", "When off, belts keep working the same."));
        Color = Category.CreateEntry("color", true, T("Iconos a color", "Colour icons", "彩色图标"), T("Los objetos salen con su color y textura en las ventanas de las máquinas. Apagado, salen las siluetas blancas del juego.", "Items show their real colour and texture in machine windows. When off, the game's white icons are used.", "机器窗口中的物品显示真实的颜色和纹理。关闭时使用游戏的白色图标。"));
        Avisos = Category.CreateEntry("avisos", true, T("Avisos", "Notices"), T("Cuando falta corriente, se acaba la leña o suena una alarma.", "When power runs short, fuel runs out or an alarm goes off."));
        Volumen = Category.CreateEntry("volumen", .6f, T("Volumen de la sirena", "Siren volume"), T("Solo para ti.", "Only for you."));
        Volumen.SetRange(0f, 1f);
        Ruido = Category.CreateEntry("ruido", .7f, T("Volumen de las máquinas", "Machine volume"), T("El motor de las que trabajan cerca y los avisos de avance y terminado. Solo para ti.", "The sound of nearby running machines and the progress and done chimes. Only for you."));
        Ruido.SetRange(0f, 1f);
        Leña = Category.CreateEntry("lena", 1f, T("Leña que gastan los generadores (manda quien aloja)", "Generator fuel use (host decides)"), T("1 es lo normal: 6 troncos dan 15 minutos a toda marcha. Más bajo, dura más.", "1 is normal: 6 logs give 15 minutes at full load. Lower lasts longer."));
        Leña.SetRange(.25f, 3f);
        var m = ConfigSystem.CreateFileCategory("Minerales", T("Minerales y metales", "Ores and Metals"), "Minerales.cfg");
        Densidad = m.CreateEntry("densidad", 1f, T("Cantidad de vetas (manda quien aloja)", "Number of veins (host decides)"), T("Cambia al volver a entrar a la partida.", "Applies the next time you enter the game."));
        Densidad.SetRange(.4f, 1.6f);
        Dias = m.CreateEntry("dias", 6, T("Días para que vuelva una veta (manda quien aloja)", "Days for a vein to return (host decides)"), T("0: no vuelven nunca.", "0: they never return."));
        Dias.SetRange(0, 30);
        Distancia = m.CreateEntry("distancia", 110, T("Hasta dónde se ven las vetas (m)", "Vein draw distance (m)"), T("Bajarlo da más FPS.", "Lower means more FPS."));
        Distancia.SetRange(40, 200);
        Letrero = m.CreateEntry("letrero", true, T("Letrero al mirar una veta", "Label when looking at a vein"), T("Dice qué mineral es, cuánto queda y con qué se pica.", "Shows the ore, how much is left and what mines it."));
        Brillo = m.CreateEntry("brillo", true, T("Ver el metal en las armas", "Show the metal on weapons"), T("Las armas recubiertas se ven de su metal, las tuyas y las de los demás.", "Coated weapons look like their metal, yours and everyone else's."));
        Tapa = m.CreateEntry("metal_encima", false, T("El metal tapa el camuflaje", "Metal covers camouflage"), T("Apagado, un arma recubierta muestra el camuflaje que le pongas y conserva todo lo que da el metal.", "When off, a coated weapon shows the camouflage you put on it and keeps everything the metal gives."));
    }
}
