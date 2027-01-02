// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
using RedLoader;
using SonsSdk.Attributes;
using UnityEngine;
using static Comun.Idioma;
namespace NocheRoja;

public static class Config
{
    public static ConfigCategory Category { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<bool> Noches { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<int> Cada { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<float> Dificultad { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<int> Tope { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<bool> Rompen { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<bool> Cuida { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<bool> Tumbas { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<int> CuantasTumbas { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<int> DiasTumba { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<float> Cielo { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<bool> Luna { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<bool> Panel { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<bool> Marcas { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<bool> Ultimos { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<float> Volumen { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<float> Ambiente { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<KeyCode> Tecla { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<KeyCode> TeclaUsar { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<KeyCode> TeclaFlecha { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<float> Efectos { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<bool> Textos { get; private set; }

    public static void Init()
    {
        string manda = T(" Manda quien aloja.", " Host decides.");
        Category = ConfigSystem.CreateFileCategory("NocheRoja", T("Noche Roja", "Blood Moon"), "NocheRoja.cfg");
        Textos = Comun.EnPantalla.Crear(Category);
        Noches = Category.CreateEntry("noches", true, T("Noches rojas", "Blood moons"), T("Cada tantos días sale la luna roja y los muertos atacan en oleadas.", "Every few days the red moon rises and the dead attack in waves.") + manda);
        Cada = Category.CreateEntry("cada", 5, T("Días entre noches rojas", "Days between blood moons"), T("Cuántos días de juego pasan de una a otra.", "How many in-game days between them.") + manda);
        Cada.SetRange(1, 20);
        Dificultad = Category.CreateEntry("dificultad", 1f, T("Dificultad", "Difficulty"), T("Cuántos enemigos salen y cuánta vida tienen los jefes. 1 es lo normal.", "How many enemies come and how much health bosses have. 1 is normal.") + manda);
        Dificultad.SetRange(.5f, 2f);
        Tope = Category.CreateEntry("tope", 10, T("Enemigos a la vez", "Enemies at once"), T("Los demás esperan su turno. Bájalo si el juego va lento.", "The rest wait their turn. Lower it if the game runs slowly.") + manda);
        Tope.SetRange(4, 18);
        Rompen = Category.CreateEntry("rompen", false, T("Dañan las construcciones", "They damage buildings"), T("Apagado, no rompen nada de lo construido durante estas peleas.", "When off, they cannot break your buildings during these fights.") + manda);
        Cuida = Category.CreateEntry("cuida", true, T("Cuidar a Kelvin y Virginia", "Protect Kelvin and Virginia"), T("No mueren durante una pelea de este mod.", "They cannot die during a fight from this mod.") + manda);
        Tumbas = Category.CreateEntry("tumbas", true, T("Tumbas malditas", "Cursed graves"), T("Tumbas repartidas por la isla con muy buen botín, si aguantas lo que sale.", "Graves across the island with great loot, if you survive what comes out.") + manda);
        CuantasTumbas = Category.CreateEntry("cuantas_tumbas", 12, T("Cuántas tumbas", "How many graves"), T("Cuántas hay al mismo tiempo en toda la isla.", "How many exist at once across the island.") + manda);
        CuantasTumbas.SetRange(3, 24);
        DiasTumba = Category.CreateEntry("dias_tumba", 6, T("Días para que salga otra tumba", "Days until a new grave"), T("Una tumba saqueada aparece en otro sitio al pasar estos días.", "A looted grave appears somewhere else after this many days.") + manda);
        DiasTumba.SetRange(1, 30);
        Cielo = Category.CreateEntry("cielo", 1f, T("Fuerza del cielo rojo", "Red sky strength"), T("0 lo deja como siempre.", "0 leaves it as usual."));
        Cielo.SetRange(0f, 1f);
        Luna = Category.CreateEntry("luna_gigante", true, T("Luna gigante", "Giant moon"), T("La luna sale enorme y roja detrás de los árboles.", "The moon rises huge and red behind the trees."));
        Panel = Category.CreateEntry("panel", true, T("Mostrar la pelea en pantalla", "Show the fight on screen"), T("Oleada, cuántos quedan y la vida del jefe.", "Wave, enemies left and boss health."));
        Marcas = Category.CreateEntry("marcas", true, T("Marcas en el mundo", "World markers"), T("Señala el cofre y la tumba que estés rastreando.", "Points to the chest and the grave you are tracking."));
        Ultimos = Category.CreateEntry("ultimos", true, T("Señalar a los últimos enemigos", "Point to the last enemies"), T("Cuando quedan pocos, una calavera roja muestra dónde está cada uno.", "When few are left, a red skull shows where each one is."));
        Volumen = Category.CreateEntry("volumen", .8f, T("Volumen de los efectos", "Effects volume"), T("Gritos, rayos y golpes de este mod.", "Screams, lightning and impacts from this mod."));
        Volumen.SetRange(0f, 1f);
        Ambiente = Category.CreateEntry("ambiente", .8f, T("Música y ambiente de terror", "Horror music and ambience"), T("Tambores, música de los jefes, latidos y susurros. En 0 se apaga.", "Drums, boss music, heartbeats and whispers. 0 turns it off."));
        Ambiente.SetRange(0f, 1f);
        Efectos = Category.CreateEntry("efectos", 1f, T("Energía de las armas encantadas", "Enchanted weapon energy"), T("Cuántos rayos, llamas y chispas salen del arma. En 0 quedan las vetas y los cristales.", "How much lightning, fire and sparks come off the weapon. At 0 only the veins and crystals stay."));
        Efectos.SetRange(0f, 1.5f);
        Tecla = Category.CreateEntry("tecla", KeyCode.None, T("Tecla del diario", "Journal key"), T("Abre el diario en cualquier parte: la próxima noche roja, las tumbas y tus armas. Para encantar hay que estar junto al altar.", "Opens the journal anywhere: next blood moon, graves and your weapons. You need to be at the altar to enchant."));
        TeclaFlecha = Category.CreateEntry("tecla_flecha", KeyCode.CapsLock, T("Cambiar de flecha hechizada", "Switch enchanted arrow"), T("Con un arco o la ballesta en la mano.", "With a bow or the crossbow in hand."));
        TeclaUsar = Category.CreateEntry("tecla_usar", KeyCode.E, T("Tecla para usar", "Use key"), T("Se sostiene para profanar una tumba y para abrir el cofre.", "Hold it to defile a grave and to open the chest."));
    }
}
