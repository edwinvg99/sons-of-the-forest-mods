// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved. No copiar, resubir ni usar para entrenar IA / Do not copy, re-upload or use to train AI.
// ============================================================================
//  Armas y accesorios - mod propio para Sons Of The Forest (RedLoader)
//
//  Tecla U: panel con todas las armas del juego.
//   - A la izquierda, la lista de armas (las que aún no tienes salen apagadas)
//     con cuántos accesorios lleva puestos cada una.
//   - A la derecha, el arma elegida y TODOS los accesorios que acepta:
//       verde  = ya lo tiene puesto
//       ámbar  = lo tienes en la mochila, solo falta combinarlo
//       gris   = todavía te falta conseguirlo
//     y la munición que usa, con cuántas balas/flechas llevas.
//  Los accesorios salen de los datos del propio juego, así que si instalas un mod
//  que agrega miras (p. ej. ScopeWorks) también aparecen aquí.
// ============================================================================
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Il2CppInterop.Runtime.Injection;
using RedLoader;
using Sons.Input;
using Sons.Inventory;
using Sons.Items.Core;
using Sons.Weapon;
using SonsSdk;
using SonsSdk.Attributes;
using SUI;
using TheForest.Utils;
using UnityEngine;
using static Comun.Idioma;

namespace WeaponSkins;

[SettingsUiMode(SettingsUiMode.ESettingsUiMode.OptIn)]
public static class Config
{
    public static ConfigCategory Category { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<bool> Activado { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<KeyCode> Tecla { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<bool> SoloMias { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<bool> Skins { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<bool> SkinsAjenas { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<bool> SkinsMovil { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<float> BrilloSkins { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<int> Calidad { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<bool> SkinsReaccion { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<float> Auras { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<float> Sonido { get; private set; }
#if CONTADOR
    [SettingsUiInclude] public static ConfigEntry<bool> Contador { get; private set; }
#endif
    [SettingsUiInclude] public static ConfigEntry<bool> Avance { get; private set; }
    public static ConfigEntry<string> Candados { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<int> Reto { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<bool> AvisoBajas { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<bool> Inspeccionar { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<KeyCode> TeclaInspeccion { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<bool> Textos { get; private set; }

    public static void Init()
    {
        Category = ConfigSystem.CreateFileCategory("WeaponSkins", T("Camuflajes de armas", "Weapon Skins"), "WeaponSkins.cfg");
        Textos = Comun.EnPantalla.Crear(Category);
        Activado = Category.CreateEntry("activado", true, T("Panel de armas activado", "Weapon panel enabled"), T("Panel con las armas, sus camuflajes y sus accesorios.", "Panel with your weapons, their skins and attachments."));
        Tecla = Category.CreateEntry("tecla", KeyCode.None, T("Tecla del panel", "Panel key"), T("Abre y cierra el panel de armas.", "Opens and closes the weapon panel."));
        SoloMias = Category.CreateEntry("solo_mias", false, T("Mostrar solo mis armas", "Show only my weapons"), T("Oculta las armas que aún no has encontrado.", "Hides the weapons you have not found yet."));
        Skins = Category.CreateEntry("skins", true, T("Skins de armas", "Weapon skins"), T("Pinta tus armas con la skin que elijas en el panel (pestaña Skins).", "Paints your weapons with the skin you pick in the panel (Skins tab)."));
        SkinsAjenas = Category.CreateEntry("skins_ajenas", true, T("Ver las skins de los demás", "See other players' skins"), T("Muestra las armas de los otros jugadores con la skin que ellos eligieron.", "Shows other players' weapons with the skin they picked."));
        SkinsMovil = Category.CreateEntry("skins_movil", true, T("Skins con movimiento", "Animated skins"), T("Magma, galaxia, neón y otras se mueven mientras tienes el arma en la mano. Apagado, brillan pero quedan quietas.", "Magma, galaxy, neon and others move while you hold the weapon. Off: they glow but stay still."));
        Calidad = Category.CreateEntry("skins_calidad", 1, T("Calidad de las skins", "Skin quality"), T("1 = alta: dibujos al doble de nitidez y con relieve. 0 = baja: más livianas, para equipos modestos.", "1 = high: twice as sharp and with relief. 0 = low: lighter, for modest PCs."));
        BrilloSkins = Category.CreateEntry("skins_brillo", 1f, T("Brillo de las skins", "Skin glow"), T("Cuánta luz dan magma, galaxia, neón y las demás que brillan. 1 = normal, 0 = sin luz.", "How much magma, galaxy, neon and the other glowing skins shine. 1 = normal, 0 = no light."));
        BrilloSkins.SetRange(0f, 2f);
        Calidad.SetRange(0, 1);
        SkinsReaccion = Category.CreateEntry("skins_reaccion", true, T("Camuflajes que reaccionan", "Reactive skins"), T("Los que tienen luz brillan más con las bajas seguidas, y en el arco según qué tan tensa esté la cuerda.", "Glowing skins shine brighter with kill streaks and, on bows, as you draw the string."));
        Auras = Category.CreateEntry("auras", 1f, T("Efectos de maestría", "Mastery effects"), T("Cuánto humo, rayos y chispas sueltan las skins de maestría. 1 = normal, 0 = nada.", "How much smoke, lightning and sparks mastery skins give off. 1 = normal, 0 = none."));
        Auras.SetRange(0f, 1.5f);
        Sonido = Category.CreateEntry("sonido", 1f, T("Sonido de las skins", "Skin sounds"), T("Lo que suena al empuñar un arma con una skin de maestría y al conseguir una baja con ella.", "What you hear when you draw a weapon with a mastery skin and when you get a kill with it."));
        Sonido.SetRange(0f, 1f);
#if CONTADOR
        Contador = Category.CreateEntry("contador", true, T("Bajas grabadas en el arma", "Kills engraved on the weapon"), T("Al inspeccionar un arma aparecen en ella las bajas que llevas con esa arma.", "Inspecting a weapon shows the kills you have with it, engraved on it."));
#endif
        Avance = Category.CreateEntry("avance", true, T("Camuflajes por niveles", "Skins by weapon level"), T("Cada arma sube de nivel con sus bajas y va abriendo camuflajes. Apagado, todos quedan abiertos menos los de maestría.", "Each weapon levels up with its kills and unlocks skins. Off: all are open except the mastery ones."));
        Candados = Category.CreateEntry("candados", "", "Locks", "Skins you locked (+) or unlocked (-) by hand.");
        Reto = Category.CreateEntry("maestria_reto", 1, T("Dificultad del avance", "Progress difficulty"), T("Por cuánto se multiplican las bajas que pide todo. 1 = normal. Tus bajas no se borran.", "Multiplies the kills everything needs. 1 = normal. Your kills are kept."));
        Reto.SetRange(1, Maestria.Tope);
        AvisoBajas = Category.CreateEntry("aviso_bajas", true, T("Aviso de bajas", "Kill notice"), T("Muestra un momento cuántas bajas llevas con esa arma y avisa cuando ganas un camuflaje de maestría.", "Briefly shows your kills with that weapon and tells you when you earn a mastery skin."));
        Inspeccionar = Category.CreateEntry("inspeccionar", true, T("Inspeccionar el arma", "Inspect weapon"), T("Con una tecla miras de cerca el arma que tienes en la mano.", "One key to take a close look at the weapon in your hand."));
        TeclaInspeccion = Category.CreateEntry("tecla_inspeccion", KeyCode.U, T("Tecla para inspeccionar", "Inspect key"), T("Mira de cerca el arma que tienes en la mano. Otra vez, disparar o apuntar lo corta.", "Take a close look at the weapon in your hand. Press again, shoot or aim to stop."));
    }
}

public class ArmasMod : SonsMod
{
    protected override void OnSdkInitialized()
    {
        Config.Init();      // aquí ya se sabe el idioma del juego
        Comun.AjustesPropios.Crear(this, typeof(Config));
        Ayuda.Crear();
        Comun.Interruptor.Crear("WeaponSkins", Skins.Interruptor, Skins.Interruptor, "Skins", "AlPonerEnLaMano", "AlRehacerMateriales", "AlBanar", "AlMontarAccesorio", "VistaScopeWorks");
        SonsSaveTools.Register(new GuardadoArmas());
        SdkEvents.AfterLoadSave.Subscribe(() => Panel.DeUnaPartidaGuardada = true);
        SdkEvents.OnWorldExited.Subscribe(Panel.OlvidarMundo);
        SdkEvents.OnWorldExited.Subscribe(Skins.OlvidarMundo);
        Skins.Iniciar();
        Comun.Musica.Inicia("WeaponSkins");
        ClassInjector.RegisterTypeInIl2Cpp<Panel>();
        ClassInjector.RegisterTypeInIl2Cpp<Giro>();
        var go = new GameObject("ArmasAccesorios");
        UnityEngine.Object.DontDestroyOnLoad(go);
        go.hideFlags = HideFlags.HideAndDontSave;
        go.AddComponent<Panel>();
        RLog.Msg("Weapon Skins 2.0.0 loaded.");
    }

    protected override void OnSonsSceneInitialized(ESonsScene s)
    {
        if (s == ESonsScene.Game) Maestria.EntrarMundo();
    }
}

/// <summary>Dentro de cada partida solo va un número propio que la distingue (el del juego sale igual en todos los mundos).</summary>
public class DatosArmas { public uint Mundo; }

public class GuardadoArmas : ICustomSaveable<DatosArmas>
{
    public string Name => "ArmasAccesorios";
    public bool IncludeInPlayerSave => true;
    public DatosArmas Save() => new() { Mundo = Panel.AlGuardarPartida() };

    public void Load(DatosArmas d)
    {
        if (d != null) Panel.MundoCargado(d.Mundo);
    }
}

public class Panel : MonoBehaviour
{
    public Panel(IntPtr ptr) : base(ptr) { }
    internal static Panel Instancia;
    private void Awake() { Instancia = this; }
#if PRUEBA
    internal void PruebaPanel(string[] a)
    {
        if (a[1] == "0")
        {
            Cerrar();
            return;
        }
        if (!_abierto)
            Abrir();
        if (a.Length > 2)
            _elegida = _armas.First(x => x.Id == int.Parse(a[2]));
        if (a.Length > 3)
            _verSkins = a[3] == "1";
        _encimaPrueba = a.Length > 4 ? int.Parse(a[4]) : -1;
        if (a.Length > 5)
        {
            _grupoDe = _elegida.Id;
            _grupo = int.Parse(a[5]);
        }
        if (_elegida != null && !EnPestana(_elegida, _pestana))
            _pestana = Pestana.Todas;
    }

    private int _encimaPrueba = -1;

    internal string Ids()
    {
        if (!_catalogo)
            ArmarCatalogo();
        return string.Join(" ", _armas.Select(x => x.Id + "=" + x.Nombre.Replace(" ", "_")));
    }
#endif
    private void Start() { useGUILayout = false; } // sin pase de Layout: menos trabajo por cuadro

    // ---------------------------------------------------------------- catálogo
    private class Accesorio
    {
        public int Id;
        public string Nombre;
        public Texture Icono;
        public WeaponMod.Slot Ranura, Requiere;
        public string Donde;
        public bool DeScopeWorks;
    }

    // ---------------------------------------------------------------- qué lleva cada arma
    // El juego no deja leer los espacios de un arma que no tienes en la mano, así que va fijo.
    // Fuentes: guía de IGN (juego base) y la página de ScopeWorks (miras nuevas).
    private const int RielPistola = 376, RielEscopeta = 346, Laser = 375, Linterna = 378, Silenciador = 374;
    private const int PuntoRojo = 350, Holografica = 384, Precision = 470, Variable = 377;
    private const int Pistola = 355, Escopeta = 358, Revolver = 386, Rifle = 361, Ballesta = 365, Lanza = 474;      // el juego no cuenta la lanza como arma

    private static readonly Dictionary<int, int[]> Compatibilidad = new()
    {
        [Pistola] = new[] { RielPistola, Silenciador, Laser, Linterna, PuntoRojo },
        [Escopeta] = new[] { RielEscopeta, Laser, Linterna, PuntoRojo, Holografica, Precision },
        [Revolver] = new[] { Linterna, PuntoRojo, Precision },
        [Rifle] = new[] { PuntoRojo, Holografica, Precision, Variable },
        [Ballesta] = new[] { PuntoRojo, Holografica, Precision, Variable },
    };
    // accesorio que necesita el riel primero (por arma)
    private static readonly Dictionary<int, int> RielDe = new() { [Pistola] = RielPistola, [Escopeta] = RielEscopeta };

    private static readonly Dictionary<int, (string es, string en, string dondeEs, string dondeEn, bool scopeWorks)> InfoAccesorio = new()
    {
        [RielPistola] = ("Riel de pistola", "Pistol rail", "Mantenimiento A · pala", "Maintenance A · shovel", false),
        [RielEscopeta] = ("Riel de escopeta", "Shotgun rail", "Búnker de comida", "Food bunker", false),
        [Laser] = ("Mira láser", "Laser sight", "Mantenimiento A · pala", "Maintenance A · shovel", false),
        [Linterna] = ("Linterna para arma", "Weapon flashlight", "Cueva de la pala", "Shovel cave", false),
        [Silenciador] = ("Silenciador", "Silencer", "Mantenimiento B", "Maintenance B", false),
        [PuntoRojo] = ("Mira de punto rojo", "Red dot sight", "Jianyu · playa norte", "Jianyu · north beach", true),
        [Holografica] = ("Mira holográfica", "Holographic sight", "Campamentos Jianyu", "Jianyu camps", true),
        [Precision] = ("Mira de precisión 2×", "Precision scope 2×", "Jianyu (hay 2)", "Jianyu (there are 2)", true),
        [Variable] = ("Mira variable 2,5–5×", "Variable scope 2.5–5×", "Mantenimiento C", "Maintenance C", true),
    };

    private static bool? _scopeWorks;

    private static bool ScopeWorksInstalado
    {
        get
        {
            if (_scopeWorks == null)
            {
                try
                {
                    var dir = Path.Combine(Application.dataPath, "..", "Mods");
                    _scopeWorks = Directory.Exists(dir)
                        && Directory.GetFiles(dir, "*.dll").Any(f => Path.GetFileName(f).IndexOf("scope", StringComparison.OrdinalIgnoreCase) >= 0);
                }
                catch { _scopeWorks = false; }
                // la mira holográfica (384) solo existe si ScopeWorks está cargado
                try
                {
                    if (_scopeWorks != true && ItemDatabaseManager.TryFindItemById(Holografica, out var h) && h != null)
                        _scopeWorks = true;
                }
                catch { }
            }
            return _scopeWorks.Value;
        }
    }

    private class Arma
    {
        public int Id;
        public string Nombre;
        public Texture Icono;
        public bool Distancia, Recubrible, Lanzable;
        public HashSet<WeaponMod.Slot> Ranuras = new();
        public List<int> Municion = new();
        // estado (se refresca)
        public bool Tiene;
        public HashSet<int> Puestos = new();
        public List<Accesorio> Compatibles = new();
    }

    private readonly List<Arma> _armas = new();

    internal static bool EsArma(int id)
    {
        var p = Instancia;
        if (p == null || SinSkin.Contains(id))
            return false;
        if (!p._catalogo)
        {
            if (LocalPlayer.Inventory == null)
                return false;
            p.ArmarCatalogo();
        }
        foreach (var a in p._armas)
            if (a.Id == id)
                return true;
        return false;
    }

    private readonly List<Accesorio> _accesorios = new();
    private readonly Dictionary<int, (string nombre, Texture icono)> _municionInfo = new();
    private bool _catalogo;

    // Ranuras aprendidas de armas que tuviste (por si el juego no deja leerlas sin tenerla).
    private static Dictionary<int, List<int>> _ranurasGuardadas = new();
    private static string Archivo =>
        Path.Combine(Application.dataPath, "..", "UserData", "ArmasAccesorios_Ranuras.json");

    // Memoria por partida: qué accesorios lleva cada arma. Al cargar una partida el juego deja los
    // accesorios "dormidos" hasta que miras el arma; mientras tanto se usa lo último que se vio.
    private static Dictionary<string, Dictionary<int, List<int>>> _memoria = new();
    private static bool _diag;
    private static string ArchivoMemoria =>
        Path.Combine(Application.dataPath, "..", "UserData", "ArmasAccesorios_Memoria.json");
    // Cada mundo tiene su número, guardado con la partida. La memoria solo pasa al archivo cuando ese número
    // ya quedó guardado; si no, sería de una partida que no se va a poder reconocer después.
    internal static bool DeUnaPartidaGuardada;
    private static uint _mundo;
    private static bool _mundoGuardado, _memoriaLeida;
    private const string Vieja = "0";       // versión anterior: todos los mundos juntos

    private static string ClavePartida()
    {
        while (_mundo == 0)
            _mundo = (uint)UnityEngine.Random.Range(1, int.MaxValue);
        return _mundo.ToString("x8");
    }

    internal static void MundoCargado(uint m)
    {
        if (m == 0) return;
        _mundo = m;
        _mundoGuardado = true;
    }

    internal static void OlvidarMundo()
    {
        if (_mundo != 0 && !_mundoGuardado) _memoria.Remove(ClavePartida());
        _mundo = 0;
        _mundoGuardado = DeUnaPartidaGuardada = false;
    }

    /// <summary>Lo que recordaba la versión anterior pasa al primer mundo multijugador que ya existía.</summary>
    private static bool Hereda =>
        DeUnaPartidaGuardada && !_mundoGuardado && _memoria.ContainsKey(Vieja) && EnMultijugador;
#if PRUEBA
    private static bool EnMultijugador => true;
#else
    private static bool EnMultijugador => EnRed;
#endif
    private static bool EnRed
    {
        get
        {
            try
            {
                return BoltNetwork.isRunning && !BoltNetwork.IsSinglePlayer;
            }
            catch
            {
                return false;
            }
        }
    }

    internal static uint AlGuardarPartida()
    {
        LeerMemoria();
        string clave = ClavePartida();
        if (Hereda)
        {
            if (!_memoria.TryGetValue(clave, out var mem)) _memoria[clave] = mem = new();
            foreach (var kv in _memoria[Vieja]) if (!mem.ContainsKey(kv.Key)) mem[kv.Key] = kv.Value;
            _memoria.Remove(Vieja);
        }
        bool nuevo = !_mundoGuardado;
        _mundoGuardado = true;
        if (nuevo && _memoria.ContainsKey(clave)) EscribirMemoria();
        return _mundo;
    }

    private static void LeerMemoria()
    {
        if (_memoriaLeida) return;
        _memoriaLeida = true;
        try
        {
            if (File.Exists(ArchivoMemoria))
                _memoria = JsonSerializer.Deserialize<Dictionary<string, Dictionary<int, List<int>>>>(File.ReadAllText(ArchivoMemoria)) ?? new();
        }
        catch (Exception ex) { RLog.Warning("[Weapons] reading memory: " + ex.Message); }
    }

    private static void EscribirMemoria()
    {
        if (!_mundoGuardado) return;
        try
        {
            File.WriteAllText(ArchivoMemoria, JsonSerializer.Serialize(_memoria));
        }
        catch (Exception ex)
        {
            RLog.Warning("[Weapons] memory: " + ex.Message);
        }
    }

    private static string Titulo(ItemData d)
    {
        string t = null;
        try { t = d.UiData?.GetTitleLocalized(); } catch { }
        if (string.IsNullOrWhiteSpace(t)) t = d.Name;
        return t;
    }

    private void ArmarCatalogo()
    {
        var items = ItemDatabaseManager.Items;
        if (items == null || items.Count == 0) return;
        LeerMemoria();
        try
        {
            if (File.Exists(Archivo))
                _ranurasGuardadas = JsonSerializer.Deserialize<Dictionary<int, List<int>>>(File.ReadAllText(Archivo)) ?? new();
        }
        catch { }

        _accesorios.Clear();
        var mods = ItemDatabaseManager.WeaponMods;
        if (mods != null)
            for (int i = 0; i < mods.Count; i++)
            {
                var m = mods[i];
                if (m == null || !ItemDatabaseManager.TryFindItemById(m.ModItemId, out var d) || d == null) continue;
                if (_accesorios.Any(a => a.Id == m.ModItemId)) continue;
                _accesorios.Add(new Accesorio { Id = m.ModItemId, Nombre = Titulo(d), Icono = d.UiData?._icon, Ranura = m.AttachesToSlot, Requiere = m.RequiredSlot });
            }

        foreach (var kv in InfoAccesorio)
        {
            var ac = _accesorios.FirstOrDefault(x => x.Id == kv.Key);
            if (ac == null)
            {
                ItemDatabaseManager.TryFindItemById(kv.Key, out var d0);
                ac = new Accesorio { Id = kv.Key, Icono = d0?.UiData?._icon };
                _accesorios.Add(ac);
            }
            ac.Nombre = T(kv.Value.es, kv.Value.en);
            ac.Donde = T(kv.Value.dondeEs, kv.Value.dondeEn);
            ac.DeScopeWorks = kv.Value.scopeWorks;
        }

        _armas.Clear();
        for (int i = 0; i < items.Count; i++)
        {
            var d = items[i];
            if (d == null || d._isLegacyItem || (d._guiType != ItemData.GuiType.Weapon && d._id != Lanza)) continue;
            var icono = d.UiData?._icon;
            string nombre = Titulo(d);
            if (icono == null || string.IsNullOrWhiteSpace(nombre)) continue;
            var a = new Arma
            {
                Id = d._id,
                Nombre = nombre,
                Icono = icono,
                Distancia = d._weaponType == ItemData.WeaponType.AmmoBased,
                Lanzable = d._weaponType == ItemData.WeaponType.Thrown,
                Recubrible = SeguroBool(() => d.CanBePlated),
            };
            var ammo = d.CompatibleAmmo;
            if (ammo != null)
                for (int k = 0; k < ammo.Count; k++)
                {
                    int id = ammo[k]?._itemId ?? -1;
                    if (id < 0 || a.Municion.Contains(id)) continue;
                    a.Municion.Add(id);
                    if (!_municionInfo.ContainsKey(id) && ItemDatabaseManager.TryFindItemById(id, out var md) && md != null)
                        _municionInfo[id] = (Titulo(md), md.UiData?._icon);
                }
            if (a.Municion.Count > 0) a.Distancia = true;
            // Ranuras desde el modelo del arma en la mano (si el juego lo tiene cargado)
            try
            {
                var wm = d.HeldPrefab != null ? d.HeldPrefab.GetComponentInChildren<WeaponMods>(true) : null;
                if (wm != null) LeerRanuras(wm, a.Ranuras);
            }
            catch { }
            if (_ranurasGuardadas.TryGetValue(a.Id, out var g)) foreach (var s in g) a.Ranuras.Add((WeaponMod.Slot)s);
            _armas.Add(a);
        }
        _armas.Sort((x, y) => x.Distancia != y.Distancia
            ? (x.Distancia ? -1 : 1)
            : string.Compare(x.Nombre, y.Nombre, StringComparison.CurrentCultureIgnoreCase));
        _catalogo = _armas.Count > 0;
        _scopeWorks = null;
        RLog.Msg($"[Weapons] Catalog: {_armas.Count} weapons, {_accesorios.Count} attachments, ScopeWorks: {(ScopeWorksInstalado ? "yes" : "no")}.");
        foreach (var a in _armas.Where(x => x.Ranuras.Count > 0))
            RLog.Msg($"[Weapons]   {a.Nombre}: {string.Join(", ", a.Ranuras)}");
    }

    private static bool SeguroBool(Func<bool> f)
    {
        try { return f(); } catch { return false; }
    }

    private static void LeerRanuras(WeaponMods wm, HashSet<WeaponMod.Slot> destino)
    {
        var locs = wm._modLocations;
        if (locs == null) return;
        for (int i = 0; i < locs.Count; i++)
            if (locs[i] != null && locs[i].Slot != WeaponMod.Slot.None)
                destino.Add(locs[i].Slot);
    }

    // ---------------------------------------------------------------- estado del jugador
    private void Refrescar()
    {
        var inv = LocalPlayer.Inventory;
        if (inv == null) return;
        bool aprendio = false, memCambio = false;
        string clave = ClavePartida();
        if (!_memoria.TryGetValue(clave, out var mem))
        {
            mem = new();
            _memoria[clave] = mem;
        }
        var vieja0 = Hereda ? _memoria[Vieja] : null;
        foreach (var a in _armas)
        {
            a.Puestos.Clear();
            a.Tiene = false;
            try { a.Tiene = inv.Owns(a.Id); } catch { }
            if (a.Tiene && a.Distancia)
            {
                try
                {
                    // Puede haber varias copias del arma (p. ej. al desarmar y volver a armar): se leen
                    // TODAS, más la que tienes en la mano, y se queda la que más accesorios lleva.
                    var candidatas = new List<ItemInstance>();
                    try
                    {
                        var r = inv.RightHandItem;
                        if (r != null && r._itemID == a.Id) candidatas.Add(r);
                    }
                    catch { }
                    try
                    {
                        var l = inv.GetItemInstancesOfType(a.Id);
                        if (l != null)
                            for (int q = 0; q < l.Count; q++)
                                if (l[q] != null)
                                    candidatas.Add(l[q]);
                    }
                    catch { }
                    try
                    {
                        var u = inv.GetItemInstanceOfType(a.Id);
                        if (u != null) candidatas.Add(u);
                    }
                    catch { }
                    HashSet<int> mejor = new();
                    foreach (var inst in candidatas)
                    {
                        a.Puestos.Clear();
                        var mods = inst?._modules;
                        if (mods != null)
                            for (int i = 0; i < mods.Count; i++)
                            {
                                var rw = mods[i]?.TryCast<RangedWeaponItemInstanceModule>();
                                if (rw == null) continue;
                                var activos = rw._weaponMods;
                                if (activos != null)
                                    for (int k = 0; k < activos.Count; k++)
                                        if (activos[k] != null)
                                            a.Puestos.Add(activos[k].ModItemId);
                                if (rw._weaponModsComponent != null)
                                {
                                    int antes = a.Ranuras.Count;
                                    LeerRanuras(rw._weaponModsComponent, a.Ranuras);
                                    if (a.Ranuras.Count != antes) aprendio = true;
                                }
                            }
                        if (a.Puestos.Count > mejor.Count) mejor = new HashSet<int>(a.Puestos);
                    }
                    a.Puestos.Clear();
                    a.Puestos.UnionWith(mejor);
                    if (_diag)
                        RLog.Msg($"[Weapons] {a.Nombre}: {candidatas.Count} copia(s), accesorios leídos {mejor.Count}");
                }
                catch { }

                // Lo leído es confiable si trae accesorios o si el arma está en tu mano (datos vivos).
                if (a.Puestos.Count > 0) // nunca se guarda un "0": así un mal momento no borra lo recordado
                {
                    var lista = a.Puestos.OrderBy(x => x).ToList();
                    if (!mem.TryGetValue(a.Id, out var vieja) || !vieja.SequenceEqual(lista))
                    {
                        mem[a.Id] = lista;
                        memCambio = true;
                    }
                }
                else if (mem.TryGetValue(a.Id, out var guardada))
                    a.Puestos.UnionWith(guardada);
                else if (vieja0 != null && vieja0.TryGetValue(a.Id, out var heredada)) a.Puestos.UnionWith(heredada);
            }
            // Compatibles: ranuras conocidas, o lo que ya lleva puesto
            Compatibilidad.TryGetValue(a.Id, out var fijos);
            a.Compatibles = _accesorios.Where(m =>
                    (fijos != null && fijos.Contains(m.Id)) || a.Puestos.Contains(m.Id)
                    || (fijos == null && m.Ranura != WeaponMod.Slot.None && a.Ranuras.Contains(m.Ranura)))
                .OrderBy(m => fijos != null ? Array.IndexOf(fijos, m.Id) : 99).ToList();
        }
        if (memCambio) EscribirMemoria();
#if PRUEBA
        if (_diag)
            RLog.Msg($"[Weapons] PRUEBA mundo {clave} guardado {_mundoGuardado} de partida {DeUnaPartidaGuardada} hereda {Hereda} en red {EnRed} | pistola {_armas.First(x => x.Id == Pistola).Tiene}: {string.Join(",", _armas.First(x => x.Id == Pistola).Puestos.OrderBy(x => x))}");
#endif
        if (aprendio)
        {
            foreach (var a in _armas.Where(x => x.Ranuras.Count > 0))
                _ranurasGuardadas[a.Id] = a.Ranuras.Select(s => (int)s).ToList();
            try { File.WriteAllText(Archivo, JsonSerializer.Serialize(_ranurasGuardadas)); } catch { }
        }
    }

    private static int Cantidad(int id)
    {
        try { return LocalPlayer.Inventory?.AmountOf(id, false) ?? 0; } catch { return 0; }
    }

    // ---------------------------------------------------------------- abrir / cerrar
    private bool _abierto;
    private int _ajustes = -1, _calidad = -1;
    private Arma _elegida;
    private float _proxRefresco;
    private Vector2 _scroll;

    private void Update()
    {
#if PRUEBA
        Instancia = this;
        Prueba.Paso();
#endif
#if PRUEBA
        if (Input.GetKeyDown(KeyCode.F13) || File.Exists(ArchivoMemoria + ".orden"))
        {
            if (LocalPlayer.Inventory == null) return;
            string o = "";
            try
            {
                o = File.ReadAllText(ArchivoMemoria + ".orden").Trim();
                File.Delete(ArchivoMemoria + ".orden");
            }
            catch { }
            if (o == "pistola") LocalPlayer.Inventory.AddItem(Pistola, 1);
            if (!_catalogo) ArmarCatalogo();
            _diag = true;
            Refrescar();
            _diag = false;
            if (o == "recuerda")
            {
                _memoria[ClavePartida()][Pistola] = new() { Laser, Linterna };
                EscribirMemoria();
                Refrescar();
            }
        }
#endif
        Red.Evento?.Paso();
        Maestria.Paso();
        Bolsa.Paso();
        Movimiento.Paso();
        Aura.Paso();
        Inspeccion.Paso(_abierto);
        Comun.Relieve.Paso();
        if (_calidad != Config.Calidad.Value)
        {
            bool ya = _calidad >= 0;
            _calidad = Config.Calidad.Value;
            if (ya)
                Skins.OtraCalidad();
        }
        int aj = (Config.Skins.Value ? 1 : 0) | (Config.SkinsAjenas.Value ? 2 : 0) | (Config.SkinsMovil.Value ? 4 : 0) | (Config.Avance.Value ? 8 : 0) | Maestria.Veces << 4;
        if (aj != _ajustes)
        {
            if ((aj ^ _ajustes) >> 3 != 0)
                Red.Pendiente();
            _ajustes = aj;
            Skins.Repintar();
        }
        if (!Config.Activado.Value || LocalPlayer.Transform == null)
        {
            if (_abierto) Cerrar();
            return;
        }
        if (_abierto)
        {
            if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(Config.Tecla.Value))
            {
                Cerrar();
                return;
            }
            if (Time.unscaledTime > _proxRefresco)
            {
                _proxRefresco = Time.unscaledTime + 1f;
                Refrescar();
            }
        }
        else if (Cursor.lockState == CursorLockMode.Locked && Input.GetKeyDown(Config.Tecla.Value)) Abrir();
    }

    internal void Abrir()
    {
        if (!_catalogo) ArmarCatalogo();
        if (!_catalogo) return;
        _diag = true;
        Refrescar();
        _diag = false;
        // Empieza por el arma que tienes en la mano, si es una
        _elegida = null;
        try
        {
            var inv = LocalPlayer.Inventory;
            foreach (var a in _armas)
                if (inv.HasInSlot(EquipmentSlot.RightHand, a.Id))
                {
                    _elegida = a;
                    break;
                }
        }
        catch { }
        _elegida ??= _armas.FirstOrDefault(a => a.Tiene && a.Distancia) ?? _armas[0];
        _abierto = true;
        try { InputSystem.SetState(InputState.Locked, true); } catch { }
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;
    }

    private void Cerrar()
    {
        _abierto = false;
        Skins.SoltarVista();
        try { InputSystem.SetState(InputState.Locked, false); } catch { }
        Cursor.visible = false;
        Cursor.lockState = CursorLockMode.Locked;
    }

    // ---------------------------------------------------------------- dibujo
    private static readonly Color Fondo = new(0.055f, 0.06f, 0.075f, 0.96f);
    private static readonly Color Tarjeta = new(0.1f, 0.11f, 0.135f, 1f);
    private static readonly Color Verde = new(0.36f, 0.86f, 0.48f, 1f);
    private static readonly Color Ambar = new(.56f, .64f, 1f, 1f);
    private static readonly Color Gris = new(0.5f, 0.53f, 0.58f, 1f);
    private static readonly Color Cian = new(0.1f, 0.85f, 1f, 1f);
    private GUIStyle _titulo, _texto, _peq, _chip, _chipMini, _chipDer, _nombreTarjeta, _donde, _invisible;
    private GUIStyle Invisible => _invisible ??= new GUIStyle();

    private void Estilos()
    {
        if (_titulo != null) return;
        _titulo = new GUIStyle(GUI.skin.label) { fontSize = 22, fontStyle = FontStyle.Bold, richText = true };
        _texto = new GUIStyle(GUI.skin.label) { fontSize = 14, richText = true, wordWrap = true };
        _peq = new GUIStyle(GUI.skin.label) { fontSize = 12, richText = true, wordWrap = true };
        _chip = new GUIStyle(GUI.skin.label) { fontSize = 11, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
        _nombreTarjeta = new GUIStyle(GUI.skin.label) { fontSize = 12, alignment = TextAnchor.UpperCenter, wordWrap = true, richText = true };
        _chipMini = new GUIStyle(GUI.skin.label) { fontSize = 10, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
        _chipDer = new GUIStyle(GUI.skin.label) { fontSize = 11, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleRight, richText = true };
        _donde = new GUIStyle(GUI.skin.label) { fontSize = 10, alignment = TextAnchor.UpperCenter, wordWrap = true, richText = true };
    }

    private static string Hex(Color c) =>
        $"{(int)(Mathf.Clamp01(c.r) * 255):X2}{(int)(Mathf.Clamp01(c.g) * 255):X2}{(int)(Mathf.Clamp01(c.b) * 255):X2}"; // ColorUtility no existe en este juego
    private static bool _errorGui;

    private static void ErrorGUI(Exception ex)
    {
        if (_errorGui)
            return;
        _errorGui = true;
        RLog.Warning("[Panel] " + ex);
    }

    private static void Caja(Rect r, Color c)
    {
        var p = GUI.color;
        GUI.color = c;
        GUI.DrawTexture(r, Texture2D.whiteTexture);
        GUI.color = p;
    }

    private static void Borde(Rect r, Color c, float g = 2f)
    {
        Caja(new Rect(r.x, r.y, r.width, g), c);
        Caja(new Rect(r.x, r.yMax - g, r.width, g), c);
        Caja(new Rect(r.x, r.y, g, r.height), c);
        Caja(new Rect(r.xMax - g, r.y, g, r.height), c);
    }

    private static void Icono(Rect r, Texture t, float alfa = 1f)
    {
        if (t == null) return;
        var p = GUI.color;
        GUI.color = new Color(1f, 1f, 1f, alfa);
        GUI.DrawTexture(r, t, ScaleMode.ScaleToFit, true);
        GUI.color = p;
    }

    // ---------------------------------------------------------------- pestañas
    private enum Pestana { Principales, Distancia, CuerpoACuerpo, Lanzables, Todas }
    private Pestana _pestana = Pestana.Principales;
    private static readonly int[] PrincipalesIds = { 355, 358, 386, 361, 365, 360 }; // pistola, escopeta, revólver, fusil, ballesta, arco compuesto
    private static readonly Color Rojo = new(0.93f, 0.38f, 0.33f, 1f);
    private static readonly Color Linea = new(0.2f, 0.215f, 0.255f, 1f);

    private bool EnPestana(Arma a, Pestana p) => p switch
    {
        Pestana.Principales => PrincipalesIds.Contains(a.Id),
        Pestana.Distancia => a.Distancia,
        Pestana.CuerpoACuerpo => !a.Distancia && !a.Lanzable,
        Pestana.Lanzables => a.Lanzable,
        _ => true,
    };

    private static string NombrePestana(Pestana p) => p switch
    {
        Pestana.Principales => T("★ Principales", "★ Main"),
        Pestana.Distancia => T("A distancia", "Ranged"),
        Pestana.CuerpoACuerpo => T("Cuerpo a cuerpo", "Melee"),
        Pestana.Lanzables => T("Lanzables", "Throwables"),
        _ => T("Todas", "All"),
    };

    private static void Chip(Rect r, string txt, Color fondo, Color letra, GUIStyle st)
    {
        Caja(r, fondo);
        var p = GUI.color;
        GUI.color = letra;
        GUI.Label(r, txt, st);
        GUI.color = p;
    }

    private int Puestos(Arma a) => a.Compatibles.Count(m => a.Puestos.Contains(m.Id));

    private void OnGUI()
    {
        if (!_abierto)
        {
            if (Maestria.HayAviso && Comun.EnPantalla.Si)
                try
                {
                    Maestria.Dibujar();
                }
                catch (Exception ex)
                {
                    ErrorGUI(ex);
                }
            return;
        }
        if (_elegida == null) return;
        Estilos();
        float w = Mathf.Min(1060f, Screen.width - 40f), h = Mathf.Min(680f, Screen.height - 40f);
        var r = new Rect((Screen.width - w) / 2f, (Screen.height - h) / 2f, w, h);
        Caja(r, Fondo);
        Caja(new Rect(r.x, r.y, r.width, 3f), Ambar);

        // ------- cabecera
        int puestosTot = 0, posiblesTot = 0;
        foreach (var a in _armas.Where(x => x.Tiene && x.Compatibles.Count > 0))
        {
            puestosTot += Puestos(a);
            posiblesTot += a.Compatibles.Count;
        }
        GUI.Label(new Rect(r.x + 22, r.y + 14, 400, 30), T("Armas y camuflajes", "Weapon Skins"), _titulo);
        Chip(new Rect(r.x + 280, r.y + 20, 96, 22), $"{_armas.Count(a => a.Tiene)} / {_armas.Count} {T("armas", "weapons")}", new Color(0.16f, 0.17f, 0.21f, 1f), Color.white, _chip);
        Chip(new Rect(r.x + 382, r.y + 20, 130, 22), $"{puestosTot} / {posiblesTot} {T("accesorios", "attachments")}", puestosTot > 0 ? new Color(0.1f, 0.3f, 0.17f, 1f) : new Color(0.16f, 0.17f, 0.21f, 1f), puestosTot > 0 ? Verde : Color.white, _chip);
        GUI.Label(new Rect(r.xMax - 100, r.y + 22, 84, 20), $"<color=#6d727b>{(Config.Tecla.Value == KeyCode.None ? "" : Config.Tecla.Value + " · ")}Esc</color>", _peq);
        var mias = new Rect(r.xMax - 230, r.y + 20, 120, 22);
        Chip(mias, Config.SoloMias.Value
            ? T("✓ Solo las mías", "✓ Only mine")
            : T("Solo las mías", "Only mine"), Config.SoloMias.Value ? Verde : new Color(0.16f, 0.17f, 0.21f, 1f), Config.SoloMias.Value ? Color.black : Gris, _chip);
        if (GUI.Button(mias, GUIContent.none, Invisible)) Config.SoloMias.Value = !Config.SoloMias.Value;

        // ------- pestañas
        float tx = r.x + 18, ty = r.y + 58;
        foreach (Pestana p in Enum.GetValues(typeof(Pestana)))
        {
            string t = NombrePestana(p);
            float tw = 26 + t.Length * 7.2f;
            var tr = new Rect(tx, ty, tw, 26);
            bool on = _pestana == p;
            Caja(tr, on ? Ambar : new Color(0.13f, 0.14f, 0.17f, 1f));
            var pc = GUI.color;
            GUI.color = on ? Color.black : new Color(0.8f, 0.82f, 0.86f, 1f);
            GUI.Label(tr, t, _chip);
            GUI.color = pc;
            if (GUI.Button(tr, GUIContent.none, Invisible))
            {
                _pestana = p;
                _scroll = Vector2.zero;
                var primera = _armas.FirstOrDefault(a => EnPestana(a, p) && (!Config.SoloMias.Value || a.Tiene));
                if (primera != null && !EnPestana(_elegida, p)) _elegida = primera;
            }
            tx += tw + 6;
        }
        Caja(new Rect(r.x + 18, ty + 34, r.width - 36, 1), Linea);

        // ------- lista
        var visibles = _armas.Where(a => EnPestana(a, _pestana) && (!Config.SoloMias.Value || a.Tiene)).ToList();
        if (_pestana == Pestana.Principales)
            visibles = visibles.OrderBy(a => Array.IndexOf(PrincipalesIds, a.Id)).ToList();
        float top = ty + 46, listaW = 250f, listaH = r.yMax - top - 14;
        var vista = new Rect(r.x + 14, top, listaW, listaH);
        float fila = 44f;
        var contenido = new Rect(0, 0, listaW - 18, Mathf.Max(1, visibles.Count) * fila);
        _scroll = GUI.BeginScrollView(vista, _scroll, contenido);
        try
        {
            float y = 0;
            if (visibles.Count == 0)
                GUI.Label(new Rect(8, 8, listaW - 30, 40), T("<color=#6d727b>Nada aquí todavía.</color>", "<color=#6d727b>Nothing here yet.</color>"), _peq);
            foreach (var a in visibles)
            {
                var fr = new Rect(0, y, contenido.width, fila - 4);
                bool sel = a == _elegida;
                Caja(fr, sel ? new Color(.150f, .165f, .290f, 1f) : Tarjeta);
                if (sel) Caja(new Rect(fr.x, fr.y, 3f, fr.height), Ambar);
                Icono(new Rect(fr.x + 10, fr.y + 5, 30, 30), a.Icono, a.Tiene ? 1f : 0.25f);
                GUI.Label(new Rect(fr.x + 48, fr.y + 10, fr.width - 110, 22), a.Tiene ? a.Nombre : $"<color=#6d727b>{a.Nombre}</color>", _texto);
                if (a.Compatibles.Count > 0)
                {
                    int p = Puestos(a), n = a.Compatibles.Count;
                    var barra = new Rect(fr.xMax - 52, fr.y + 25, 42, 4);
                    Caja(barra, Linea);
                    Caja(new Rect(barra.x, barra.y, barra.width * p / n, barra.height), Verde);
                    GUI.Label(new Rect(fr.xMax - 54, fr.y + 5, 46, 18), $"<color=#{(p == n ? Hex(Verde) : "9aa0aa")}>{p}/{n}</color>", _chipDer);
                }
                if (GUI.Button(fr, GUIContent.none, Invisible)) _elegida = a;
                y += fila;
            }
        }
        catch (Exception ex) { ErrorGUI(ex); }
        finally { GUI.EndScrollView(); }

        // ------- ficha
        var dr = new Rect(vista.xMax + 16, top, r.xMax - vista.xMax - 30, listaH);
        try { DibujarDetalle(dr, _elegida); } catch (Exception ex) { ErrorGUI(ex); }
    }

    private void DibujarDetalle(Rect r, Arma a)
    {
        // nombre + estado
        float nw = Mathf.Min(r.width - 180, 22 + a.Nombre.Length * 13f);
        GUI.Label(new Rect(r.x, r.y - 4, nw + 20, 32), $"<b>{a.Nombre.ToUpperInvariant()}</b>", _titulo);
        Chip(new Rect(r.x + nw + 20, r.y + 2, a.Tiene ? 84 : 120, 20), a.Tiene ? T("LA TIENES", "OWNED") : T("NO ENCONTRADA", "NOT FOUND"),
            a.Tiene ? new Color(0.1f, 0.3f, 0.17f, 1f) : new Color(0.32f, 0.11f, 0.1f, 1f), a.Tiene ? Verde : Rojo, _chip);

        float y = r.y + 34;
        if (a.Compatibles.Count > 0)
        {
            GUI.Label(new Rect(r.x, y, 200, 18), $"<color=#9aa0aa>{T("Accesorios", "Attachments")}</color>  <b>{Puestos(a)} / {a.Compatibles.Count}</b>", _peq);
            float px = r.x + 120;
            foreach (var m in a.Compatibles)
            {
                bool puesto = a.Puestos.Contains(m.Id), mochila = Cantidad(m.Id) > 0;
                Caja(new Rect(px, y + 4, 14, 8), puesto ? Verde : mochila ? Ambar : Linea);
                px += 18;
            }
        }
        if (a.Recubrible)
            Chip(new Rect(r.xMax - 92, y, 92, 18), T("✦ Solafita", "✦ Solafite"), new Color(0.05f, 0.2f, 0.25f, 1f), Cian, _chip);
        y += 26;

        // vitrina: arma grande sobre cuadrícula + munición
        bool hayMunicion = a.Municion.Count > 0;
        float alto = hayMunicion ? 220 : 170;
        var vit = new Rect(r.x, y, r.width, alto);
        Caja(vit, new Color(0.075f, 0.082f, 0.1f, 1f));
        Borde(vit, Linea, 1f);
        var zona = new Rect(vit.x + 14, vit.y + 10, vit.width - 28, 140);
        for (float gx = zona.x; gx < zona.xMax; gx += 28)
            Caja(new Rect(gx, zona.y, 1, zona.height), new Color(1, 1, 1, 0.035f));
        for (float gy = zona.y; gy < zona.yMax; gy += 28)
            Caja(new Rect(zona.x, gy, zona.width, 1), new Color(1, 1, 1, 0.035f));
        bool conSkins = Config.Skins.Value && TieneSkin(a);
        byte ver = !conSkins ? (byte)0 : _verSkins && _encima != 255 ? _encima : Skins.Mia(a.Id);
        Skins.DibujarVista(new Rect(zona.x + zona.width * 0.2f, zona.y + 10, zona.width * 0.6f, zona.height - 16), a.Id, a.Icono, ver, a.Tiene ? 1f : ver != 0 ? 0.6f : 0.3f);
        if (ver != 0)
            GUI.Label(new Rect(zona.x + 4, zona.y + 2, 260, 20), $"<color=#{Hex(Ambar)}><b>{Skins.De(ver)?.Nombre}</b></color>{(ver != Skins.Mia(a.Id)
            ? T("  <color=#9aa0aa>así se vería</color>", "  <color=#9aa0aa>preview</color>")
            : "")}", _peq);

        if (hayMunicion)
        {
            float mx = vit.x + 14, my = zona.yMax + 12;
            foreach (var id in a.Municion)
            {
                _municionInfo.TryGetValue(id, out var info);
                int n = Cantidad(id);
                var c = new Rect(mx, my, 190, 44);
                if (c.xMax > vit.xMax - 10) break;
                Caja(c, Tarjeta);
                Borde(c, n > 0 ? new Color(Verde.r, Verde.g, Verde.b, 0.6f) : Linea, 1f);
                Icono(new Rect(c.x + 8, c.y + 6, 32, 32), info.icono, n > 0 ? 1f : 0.3f);
                GUI.Label(new Rect(c.x + 46, c.y + 5, 140, 18), info.nombre ?? "?", _peq);
                GUI.Label(new Rect(c.x + 46, c.y + 22, 140, 18), n > 0 ? $"<b><color=#{Hex(Verde)}>{n}</color></b>" : "<color=#6d727b>0</color>", _peq);
                mx += 198;
            }
        }
        y += alto + 16;

        // accesorios | skins
        bool hayAcc = a.Compatibles.Count > 0;
        if (conSkins)
        {
            float bx = r.x;
            if (hayAcc
                && BotonVista(ref bx, y - 4, $"{T("ACCESORIOS", "ATTACHMENTS")}  {Puestos(a)}/{a.Compatibles.Count}", !_verSkins))
                _verSkins = false;
            if (BotonVista(ref bx, y - 4, "✦ " + T("SKINS", "SKINS"), _verSkins || !hayAcc)) _verSkins = true;
            if (_verSkins || !hayAcc)
            {
                DibujarSkins(new Rect(r.x, y + 30, r.width, r.yMax - y - 30), a, r.xMax, y - 4);
                return;
            }
            y += 32;
        }
        if (!hayAcc) return;
        if (!conSkins)
        {
            GUI.Label(new Rect(r.x, y, 300, 20), $"<b><color=#{Hex(Ambar)}>{T("ACCESORIOS", "ATTACHMENTS")}</color></b>  <color=#9aa0aa>{Puestos(a)} / {a.Compatibles.Count}</color>", _peq);
            y += 24;
        }
        float gap = 10;
        int cols = Mathf.Clamp((int)((r.width + gap) / (128 + gap)), 1, 6);
        cols = Mathf.Min(cols, Mathf.Max(a.Compatibles.Count, 4));
        float cw = (r.width - gap * (cols - 1)) / cols, ch = 132;
        int i = 0;
        foreach (var m in a.Compatibles)
        {
            var c = new Rect(r.x + (i % cols) * (cw + gap), y + (i / cols) * (ch + gap), cw, ch);
            if (c.yMax > r.yMax + 2) break;
            TarjetaAccesorio(c, a, m);
            i++;
        }
    }

    // ---------------------------------------------------------------- skins
    private static int _grupo;
    private int _grupoDe;
    private static bool _verSkins;
    private byte _encima = 255;      // la que está bajo el ratón (255: ninguna)
    private static readonly HashSet<int> SinSkin = new() { 381, 388 };        // granada y molotov no usan el material de armas del juego
    private static bool TieneSkin(Arma a) => !SinSkin.Contains(a.Id);

    private bool BotonVista(ref float x, float y, string txt, bool on)
    {
        var b = new Rect(x, y, 24 + txt.Length * 7.4f, 26);
        x = b.xMax + 6;
        Chip(b, txt, on ? Ambar : new Color(0.13f, 0.14f, 0.17f, 1f), on ? Color.black : new Color(0.8f, 0.82f, 0.86f, 1f), _chip);
        return GUI.Button(b, GUIContent.none, Invisible);
    }

    private void DibujarSkins(Rect r, Arma a, float derecha, float yBotones)
    {
        byte mia = Skins.Mia(a.Id);
        if (_grupoDe != a.Id)
        {
            _grupoDe = a.Id;
            if (mia != 0)
                _grupo = (int)Skins.GrupoDe(Skins.De(mia));
        }      // al cambiar de arma, abre donde está la suya
        var lista = Skins.Grupos[_grupo].Skins;
        // ponerla en todas / sorpresa
        float x = derecha - 154;
        if (mia != 0)
        {
            var bt = new Rect(x, yBotones, 154, 26);
            Chip(bt, T("Poner en todas mis armas", "Use on all my weapons"), new Color(0.1f, 0.3f, 0.17f, 1f), Verde, _chip);
            x -= 104;
            if (GUI.Button(bt, GUIContent.none, Invisible))
                Skins.Elegir(_armas.Where(TieneSkin).Select(z => z.Id), _ => mia);
        }
        else x += 56;
        var bs = new Rect(x, yBotones, 98, 26);
        Chip(bs, T("Sorpréndeme", "Surprise me"), new Color(0.05f, 0.2f, 0.25f, 1f), Cian, _chip);
        if (GUI.Button(bs, GUIContent.none, Invisible))
        {
            var hay = lista.Where(z => z.Codigo != mia && Maestria.Abierta(z, a.Id)).ToArray();
            if (hay.Length > 0)
            {
                mia = hay[UnityEngine.Random.Range(0, hay.Length)].Codigo;
                Skins.Elegir(a.Id, mia);
            }
        }

        // pestañas: metales, dibujos, con luz, luz y movimiento
        float px = r.x, pide = 0;
        string Txt(int g) => g == (int)Skins.Grupo.Maestria || Config.Avance.Value
        ? $"{Skins.Grupos[g].Nombre}  {Skins.Grupos[g].Skins.Count(z => Maestria.Abierta(z, a.Id))}/{Skins.Grupos[g].Skins.Length}"
        : $"{Skins.Grupos[g].Nombre}  {Skins.Grupos[g].Skins.Length}";
        for (int g = 0; g < Skins.Grupos.Length; g++)
            pide += 30 + Txt(g).Length * 6.6f;
        float cabe = Mathf.Min(1f, (r.width - 6 * (Skins.Grupos.Length - 1)) / pide);
        int suya = mia == 0 ? -1 : (int)Skins.GrupoDe(Skins.De(mia));
        for (int g = 0; g < Skins.Grupos.Length; g++)
        {
            bool gana = g == (int)Skins.Grupo.Maestria;
            string txt = Txt(g);
            bool activa = g == _grupo;
            var p = new Rect(px, r.y, (30 + txt.Length * 6.6f) * cabe, 24);
            px = p.xMax + 6;
            Chip(p, txt, activa ? new Color(0.08f, 0.32f, 0.38f, 1f) : new Color(0.11f, 0.12f, 0.145f, 1f), activa ? Cian : gana ? Ambar : new Color(0.7f, 0.72f, 0.76f, 1f), _chip);
            if (activa)
                Caja(new Rect(p.x, p.yMax - 2, p.width, 2), Cian);
            if (g == suya)
                Caja(new Rect(p.x + 5, p.y + 9, 6, 6), Verde);      // el punto verde: ahí está la que llevas
            if (GUI.Button(p, GUIContent.none, Invisible)) _grupo = g;
        }
        r = new Rect(r.x, r.y + 32, r.width, r.height - 32);

        int n = lista.Length + 1, cols = Mathf.Max(1, Mathf.Min(7, (int)((r.width + 8) / 92f))), filas = (n + cols - 1) / cols;
        float gap = 8f;
        float cw = (r.width - gap * (cols - 1)) / cols, ch = Mathf.Clamp((r.height - 114 - gap * (filas - 1)) / filas, 43f, 86f);
        byte encima = 255;
        var raton = Event.current.mousePosition;
        for (int i = 0; i < n; i++)
        {
            var s = i == 0 ? null : lista[i - 1];
            byte cod = s?.Codigo ?? 0;
            var c = new Rect(r.x + (i % cols) * (cw + gap), r.y + (i / cols) * (ch + gap), cw, ch);
            bool on = cod == mia, sobre = c.Contains(raton), cerrada = !Maestria.Abierta(s, a.Id);
            if (sobre) encima = cod;
            Caja(c, Tarjeta);
            var m = new Rect(c.x, c.y, c.width, c.height - 20);
            if (s == null)
                Icono(new Rect(m.x + 8, m.y + 4, m.width - 16, m.height - 8), a.Icono, 0.9f);
            else if (Skins.Muestra(s) is Texture2D mu) GUI.DrawTexture(m, mu, ScaleMode.StretchToFill, false);
            if (cerrada)
            {
                Caja(m, new Color(0.04f, 0.045f, 0.06f, sobre ? 0.3f : 0.55f));
                Chip(new Rect(m.x + 5, m.yMax - 21, m.width - 10, 16), Maestria.Falta(s, a.Id), new Color(0f, 0f, 0f, 0.7f), Ambar, _chipMini);
            }
            Borde(c, on ? Verde : sobre ? Color.white : Linea, on || sobre ? 2f : 1f);
            if (s != null && s.Alumbra)
                Chip(new Rect(c.x + 4, c.y + 4, 18, 16), s.SeMueve ? "▶" : "☀", new Color(0f, 0f, 0f, 0.65f), s.SeMueve ? Cian : Ambar, _chipMini);
            if (on) Chip(new Rect(c.xMax - 22, c.y + 4, 18, 18), "✓", Verde, Color.black, _chip);
            GUI.Label(new Rect(c.x + 1, c.yMax - 19, c.width - 2, 18), s == null ? T("Original", "Original") : s.Nombre, _chipMini);
            if (GUI.Button(c, GUIContent.none, Invisible))
            {
                if (Event.current.button == 1)
                {
                    if (s != null)
                        Maestria.Candado(s);
                }
                else if (!on && !cerrada)
                    Skins.Elegir(a.Id, cod);
            }
        }
        DibujarBajas(new Rect(r.x, r.y + filas * (ch + gap) + 4, r.width, 66), a);
#if PRUEBA
        Instancia = this;
        if (_encimaPrueba >= 0) encima = (byte)_encimaPrueba;
#endif
        if (Event.current.type == EventType.Repaint) _encima = encima;
    }

    /// <summary>Debajo de las de maestría: cuánto llevas con esta arma y entre todas.</summary>
    private void DibujarBajas(Rect r, Arma a)
    {
        float an = (r.width - 12) / 2f;
        int de = Maestria.De(a.Id), v = Maestria.Veces, niv = Maestria.Nivel(a.Id);
        bool tope = niv >= Maestria.Niveles.Length;
        int desde = Maestria.Niveles[niv - 1] * v, hasta = tope ? desde : Maestria.Niveles[niv] * v;
        void Barra(float x, string titulo, int van, float lleno, string pie)
        {
            var c = new Rect(x, r.y, an, r.height);
            Caja(c, Tarjeta);
            GUI.Label(new Rect(c.x + 12, c.y + 6, an - 24, 20), $"<b>{titulo}</b>  <color=#8fa3ff>{van} {(van == 1 ? T("baja", "kill") : T("bajas", "kills"))}</color>", _peq);
            var b = new Rect(c.x + 12, c.y + 29, an - 24, 6);
            Caja(b, Linea);
            Caja(new Rect(b.x, b.y, b.width * Mathf.Clamp01(lleno), b.height), Verde);
            GUI.Label(new Rect(c.x + 12, c.y + 40, an - 24, 20), pie, _peq);
        }
        int abre = tope ? 0 : Skins.Todas.Count(z => z.BajasArma == hasta && !Maestria.Abierta(z, a.Id));
        string gris = "<color=#9aa0aa>", listo = $"<color=#{Hex(Verde)}>{T("Completo", "Complete")}</color>";
        Barra(r.x, $"{a.Nombre} · {T("Nivel", "Level")} {niv}/{Maestria.Niveles.Length}", de, tope ? 1 : (de - desde) / (float)(hasta - desde), tope
            ? listo
            : $"{gris}{T("Nivel", "Level")} {niv + 1}: {de}/{hasta}{(abre > 0
            ? $" · {abre} {(abre == 1 ? T("camuflaje", "skin") : T("camuflajes", "skins"))}"
            : "")}</color>");
        var s = Maestria.ProximaTotal();
        var ult = Skins.Todas.First(z => z.PideMaestras > 0);
        Barra(r.x + an + 12, T("Entre todas tus armas", "All weapons together"), Maestria.Total, s != null ? Maestria.Total / (float)s.BajasTotal
        : ult.Maestras == 0 ? 1
        : Maestria.ConOscura / (float)ult.Maestras,
                    s != null ? $"{s.Nombre} {gris}{Maestria.Total}/{s.BajasTotal}</color>"
        : Maestria.Abierta(ult, a.Id) ? listo
        : $"{ult.Nombre} {gris}{T("Materia oscura en", "Dark matter on")} {Maestria.ConOscura}/{ult.Maestras} {T("armas", "weapons")}</color>");
        DibujarReto(new Rect(r.x, r.yMax + 6, r.width, 34));
    }

    /// <summary>Si los camuflajes se ganan y cuántas bajas piden: lo mismo que en el panel F4.</summary>
    private void DibujarReto(Rect r)
    {
        int v = Maestria.Veces;
        bool si = Config.Avance.Value;
        Caja(r, Tarjeta);
        var b = new Rect(r.x + 8, r.y + 5, 170, 24);
        Chip(b, si ? T("Por niveles: sí", "By levels: on") : T("Por niveles: no", "By levels: off"), si ? new Color(.20f, .26f, .58f, 1f) : new Color(.16f, .18f, .28f, 1f), new Color(.86f, .89f, 1f), _chip);
        if (GUI.Button(b, GUIContent.none, Invisible))
        {
            Config.Avance.Value = !si;
            Config.Category.SaveToFile(false);
        }
        GUI.Label(new Rect(b.xMax + 12, r.y + 7, r.width - 480, 20), $"<color=#9aa0aa>{T("Clic derecho en uno: ponerle o quitarle el candado", "Right-click one to lock or unlock it")}</color>", _peq);
        GUI.Label(new Rect(r.xMax - 250, r.y + 7, 96, 20), T("Dificultad", "Difficulty"), _peq);
        Boton(new Rect(r.xMax - 152, r.y + 5, 30, 24), "-", v - 1);
        GUI.Label(new Rect(r.xMax - 118, r.y + 5, 74, 24), "x" + v, _chip);
        Boton(new Rect(r.xMax - 40, r.y + 5, 30, 24), "+", v + 1);
    }

    private void Boton(Rect b, string s, int pone)
    {
        bool si = pone is >= 1 and <= Maestria.Tope;
        Chip(b, s, new Color(.16f, .18f, .28f, si ? 1f : .4f), si ? new Color(.72f, .77f, 1f) : Gris, _chip);
        if (GUI.Button(b, GUIContent.none, Invisible) && si)
        {
            Config.Reto.Value = pone;
            Config.Category.SaveToFile(false);
        }
    }

    private void TarjetaAccesorio(Rect c, Arma a, Accesorio m)
    {
        bool puesto = a.Puestos.Contains(m.Id);
        int enMochila = Cantidad(m.Id);
        bool mochila = !puesto && enMochila > 0;
        Color col = puesto ? Verde : mochila ? Ambar : Gris;

        Caja(c, puesto ? new Color(0.07f, 0.17f, 0.1f, 1f) : Tarjeta);
        Borde(c, puesto ? Verde : mochila ? Ambar : Linea, puesto || mochila ? 2f : 1f);
        Icono(new Rect(c.x + (c.width - 56) / 2f, c.y + 12, 56, 42), m.Icono, puesto || mochila ? 1f : 0.3f);
        if (puesto) Chip(new Rect(c.xMax - 24, c.y + 6, 18, 18), "✓", Verde, Color.black, _chip);

        // necesita el riel antes
        if (!puesto && RielDe.TryGetValue(a.Id, out int riel) && riel != m.Id && !a.Puestos.Contains(riel))
            Chip(new Rect(c.x + 6, c.y + 6, 36, 16), T("RIEL", "RAIL"), new Color(.150f, .170f, .340f, 1f), Ambar, _chipMini);
        else if (m.DeScopeWorks && !ScopeWorksInstalado)
            Chip(new Rect(c.x + 6, c.y + 6, 40, 16), "MOD", new Color(0.08f, 0.2f, 0.32f, 1f), new Color(0.45f, 0.75f, 1f, 1f), _chipMini);

        GUI.Label(new Rect(c.x + 6, c.y + 58, c.width - 12, 20), puesto || mochila ? $"<b>{m.Nombre}</b>" : $"<color=#b4b8bf>{m.Nombre}</color>", _nombreTarjeta);
        if (!puesto && !string.IsNullOrEmpty(m.Donde))
            GUI.Label(new Rect(c.x + 6, c.y + 78, c.width - 12, 26), $"<color=#7f8590>{m.Donde}</color>", _donde);

        var chip = new Rect(c.x + 8, c.yMax - 24, c.width - 16, 16);
        Chip(chip, puesto ? T("PUESTO", "ATTACHED")
            : mochila ? T("EN LA MOCHILA", "IN BACKPACK")
            : T("TE FALTA", "MISSING"),
            puesto ? Verde : mochila ? Ambar : new Color(0.18f, 0.19f, 0.23f, 1f), puesto || mochila ? Color.black : new Color(0.7f, 0.72f, 0.76f, 1f), _chipMini);
    }
}
