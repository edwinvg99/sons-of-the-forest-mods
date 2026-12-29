// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved. No copiar, resubir ni usar para entrenar IA / Do not copy, re-upload or use to train AI.
// ============================================================================
//  Progress Tree - Sons Of The Forest (RedLoader)
//
//  Tecla Y: un árbol de logros con ramas: cuevas, búnkeres, armas a distancia, cuerpo a cuerpo,
//  accesorios de armas, equipo clave, tarjetas, tesoros y planos.
//   - Dorado = conseguido · borde blanco = el siguiente de esa rama · gris = pendiente.
//   - Las cuevas y los búnkeres los reconoce el propio juego (en cuál estás); los objetos, al tenerlos.
//   - Al conseguir algo nuevo sale un aviso arriba a la derecha.
//  Los logros van DENTRO de cada partida guardada: cada mundo tiene los suyos y cambian con ella.
//  Las claves ("zona:Cueva A", "obj:Shovel") y el nombre "ProgresoLogros" quedan escritos en las partidas: no se cambian.
//  UserData/ProgresoLogros.json era la lista única de la versión privada 1.0.0: pasa una sola vez a la partida que le corresponde.
// ============================================================================
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Il2CppInterop.Runtime.Injection;
using RedLoader;
using Sons.Areas;
using Sons.Crafting.Structures;
using Sons.Input;
using Sons.Items.Core;
using SonsSdk;
using SonsSdk.Attributes;
using SUI;
using TheForest.Utils;
using UnityEngine;

using static Comun.Idioma;

namespace ProgressTree;

[SettingsUiMode(SettingsUiMode.ESettingsUiMode.OptIn)]
public static class Config
{
    public static ConfigCategory Category { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<bool> Activado { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<KeyCode> Tecla { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<bool> Avisos { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<bool> Pistas { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<bool> Textos { get; private set; }

    public static void Init()
    {
        Category = ConfigSystem.CreateFileCategory("ProgressTree", T("Árbol de progreso", "Progress Tree"), "ProgressTree.cfg");
        Textos = Comun.EnPantalla.Crear(Category);
        Activado = Category.CreateEntry("activado", true, T("Árbol de progreso activado", "Progress tree enabled"), T("Registra tus logros y los muestra en un árbol.", "Tracks what you find and shows it in a tree."));
        Tecla = Category.CreateEntry("tecla", KeyCode.None, T("Tecla del árbol", "Tree key"), T("Abre y cierra el árbol de progreso.", "Opens and closes the progress tree."));
        Avisos = Category.CreateEntry("avisos", true, T("Aviso al conseguir un logro", "Notification when you complete one"), T("Muestra una tarjeta arriba a la derecha.", "Shows a card at the top right."));
        Pistas = Category.CreateEntry("pistas", true, T("Pistas de dónde está cada cosa", "Hints about where things are"), T("Al pasar el ratón por un logro dice dónde buscarlo. Apágalo si no quieres saberlo.", "Point at a goal to read where to look for it. Turn it off to avoid spoilers."));
    }
}

public class ProgresoMod : SonsMod
{
    protected override void OnSdkInitialized()
    {
        Config.Init();      // aquí ya se sabe el idioma del juego
        Comun.AjustesPropios.Crear(this, typeof(Config));
        Ayuda.Crear();
        SonsSaveTools.Register(new GuardadoProgreso());
        SdkEvents.AfterLoadSave.Subscribe(() => Arbol.DeUnaPartidaGuardada = true);
        SdkEvents.OnWorldExited.Subscribe(Arbol.OlvidarMundo);
        ClassInjector.RegisterTypeInIl2Cpp<Arbol>();
        var go = new GameObject("ProgressTree");
        UnityEngine.Object.DontDestroyOnLoad(go);
        go.hideFlags = HideFlags.HideAndDontSave;
        go.AddComponent<Arbol>();
        RLog.Msg("Progress Tree 1.0.0 loaded.");
    }
}

public class DatosProgreso { public string Logros; }

public class GuardadoProgreso : ICustomSaveable<DatosProgreso>
{
    public string Name => "ProgresoLogros";
    public bool IncludeInPlayerSave => true;      // también cuando eres invitado: queda en tu propia partida
    public DatosProgreso Save() => new() { Logros = Arbol.AlGuardarPartida() };

    public void Load(DatosProgreso d)
    {
        if (d?.Logros != null) Arbol.PartidaCargada(d.Logros);
    }
}

public class Arbol : MonoBehaviour
{
    public Arbol(IntPtr ptr) : base(ptr) { }
    private void Start() { useGUILayout = false; } // sin pase de Layout: menos trabajo por cuadro

    // ---------------------------------------------------------------- definición del árbol
    private enum Clase { Objeto, Zona, Planos }

    private class Nodo
    {
        public string Clave, Titulo, Pista, Letra;
        public Clase Clase;
        public int ItemId = -1, Zona;    // Zona: el bit con que el juego conoce esa cueva o búnker
        public Texture Icono;
    }

    private class Rama { public string Nombre; public Color Color; public List<Nodo> Nodos = new(); }

    // Dónde está cada cosa: S superficie, CA..CH cuevas, BA..BC mantenimiento, BD entretenimiento, BE comida, BF residencial, BG lujo.
    private static (string es, string en) Sitio(string c) => c switch
    {
        "S" => ("la superficie", "on the surface"),
        "BD" => ("el búnker de entretenimiento", "in the Entertainment Bunker"),
        "BE" => ("el búnker de comida", "in the Food Bunker"),
        "BF" => ("el búnker residencial", "in the Residential Bunker"),
        "BG" => ("el búnker de lujo", "in the Luxury Bunker"),
        _ => c[0] == 'C' ? ("la cueva " + c[1], "in Cave " + c[1]) : ("el búnker " + c[1], "in Bunker " + c[1])
    };

    // Zona: "Z:" + la clave que queda en la partida. Objeto: su nombre interno.
    private static readonly (string es, string en, string color, (string interno, string es, string en, string donde)[] nodos)[] Definicion =
    {
        ("Cuevas", "Caves", "8fb3ff", new[] { ("Z:Cueva A", "Cueva A", "Cave A", "CA"), ("Z:Cueva B", "Cueva B", "Cave B", "CB"), ("Z:Cueva C", "Cueva C", "Cave C", "CC"), ("Z:Cueva D", "Cueva D", "Cave D", "CD"),
            ("Z:Cueva F", "Cueva F", "Cave F", "CF"), ("Z:Cueva G", "Cueva G", "Cave G", "CG"), ("Z:Cueva H", "Cueva H", "Cave H", "CH"), ("Z:Cuevas de hielo", "Cuevas de hielo", "Ice caves", "H") }),
        ("Búnkeres", "Bunkers", "b48cff", new[] { ("Z:Búnker A", "Búnker A", "Bunker A", "BA"), ("Z:Búnker B", "Búnker B", "Bunker B", "BB"), ("Z:Búnker C", "Búnker C", "Bunker C", "BC"), ("Z:Búnker de comida", "Búnker de comida", "Food Bunker", "BE"),
            ("Z:Búnker de entretenimiento", "Búnker de entretenimiento", "Entertainment Bunker", "BD"), ("Z:Búnker residencial", "Búnker residencial", "Residential Bunker", "BF"), ("Z:Búnker de lujo", "Búnker de lujo", "Luxury Bunker", "BG") }),
        ("Armas a distancia", "Ranged weapons", "ff8a5c", new[] { ("Slingshot", "Tirachinas", "Slingshot", "S"), ("Crossbow", "Ballesta", "Crossbow", "BE"), ("CompactPistol", "Pistola", "Pistol", "S"), ("ShotgunPumpAction", "Escopeta", "Shotgun", "S"),
            ("Revolver", "Revólver", "Revolver", "BC"), ("Rifle", "Rifle", "Rifle", "CD"), ("TacticalBow", "Arco táctico", "Compound bow", "BB"), ("StunGun", "Pistola eléctrica", "Stun gun", "CA") }),
        ("Cuerpo a cuerpo", "Melee weapons", "ff5c6c", new[] { ("ModernAxe", "Hacha moderna", "Modern axe", "S"), ("Machete2", "Machete", "Machete", "S"), ("FireAxe", "Hacha de bombero", "Firefighter axe", "BA"), ("Katana", "Katana", "Katana", "BF"),
            ("TaserStick", "Bastón eléctrico", "Stun baton", "S"), ("TacticalChainsaw", "Motosierra táctica", "Chainsaw", "BD"), ("GolfPutter", "Putter de golf", "Putter", "S BF"), ("Guitar", "Guitarra", "Guitar", "BD") }),
        ("Accesorios de armas", "Weapon attachments", "ffd25c", new[] { ("CompactPistolRail", "Riel de pistola", "Pistol rail", "S BA"), ("PistolSuppressor", "Silenciador", "Pistol suppressor", "S BB"), ("LaserSightMod", "Mira láser", "Laser sight", "BA"),
            ("FlashlightMod", "Accesorio linterna", "Flashlight attachment", "CC BF"), ("ShotgunRail", "Riel de escopeta", "Shotgun rail", "S BD BE BG") }),
        ("Equipo clave", "Key gear", "5cd6ff", new[] { ("Shovel", "Pala", "Shovel", "CC"), ("Pickaxe", "Pico", "Pickaxe", "CF"), ("RopeGun", "Pistola de cuerda", "Rope gun", "CB"), ("Rebreather", "Rebreather", "Rebreather", "CA"), ("Wetsuit", "Traje de buceo", "Wetsuit", "CC"),
            ("NightVisionGoggles", "Visión nocturna", "Night vision goggles", "S"), ("GPSLocator", "Localizador GPS", "GPS locator", "S"), ("HangGlider", "Ala delta", "Hang glider", "S"), ("KnightV", "Knight V", "Knight V", "S"), ("SolarPanel", "Panel solar", "Solar panel", "BA BB BD") }),
        ("Tarjetas de acceso", "Keycards", "7dff9a", new[] { ("KeyCardMaintenance", "Tarjeta de mantenimiento", "Maintenance keycard", "BA"), ("KeyCardVIP", "Tarjeta VIP", "VIP keycard", "BE"), ("KeyCardGuest", "Tarjeta de invitado", "Guest keycard", "BD BF") }),
        ("Tesoros", "Treasures", "ffcf3a", new[] { ("GoldenArmour", "Armadura dorada", "Golden armor", "CD"), ("GoldMask", "Máscara dorada", "Golden mask", "BF"), ("ArtifactPieceA", "Artefacto A", "Artifact A", "CA"), ("ArtifactPieceB", "Artefacto B", "Artifact B", "CF"),
            ("ArtifactPieceC", "Artefacto C", "Artifact C", "CB"), ("ArtifactPieceD", "Artefacto D", "Artifact D", "CD"), ("ArtifactPieceE", "Artefacto E", "Artifact E", "CG"), ("ArtifactPieceF", "Artefacto F", "Artifact F", "CH"), ("ArtifactPieceG", "Artefacto G", "Artifact G", "CD") }),
        ("Planos", "Blueprints", "e0e0e0", new[] { ("P:", "Todos los planos ocultos", "All hidden blueprints", "") }),
    };
    // Las cuevas de hielo son las únicas que el juego no numera: tres sitios de la montaña.
    private static readonly Vector3[] Hielo = { new(461f, 500f, -226f), new(-113f, 394f, -90f), new(-118f, 387f, -1035f) };

    private static int Mascara(string c) => c.Length != 2 ? 0 : (int)(c switch
    {
        "CA" => AreaMask.CaveA,
        "CB" => AreaMask.CaveB,
        "CC" => AreaMask.CaveC,
        "CD" => AreaMask.CaveD,
        "CF" => AreaMask.CaveF,
        "CG" => AreaMask.CaveG,
        "CH" => AreaMask.CaveH,
        "BA" => AreaMask.BunkerA,
        "BB" => AreaMask.BunkerB,
        "BC" => AreaMask.BunkerC,
        "BD" => AreaMask.BunkerD,
        "BE" => AreaMask.BunkerE,
        "BF" => AreaMask.BunkerF,
        "BG" => AreaMask.BunkerG,
        _ => AreaMask.None
    });

    private readonly List<Rama> _ramas = new();
    private bool _listo, _enEspanol;
    private static readonly HashSet<string> _logrados = new();
    internal static bool DeUnaPartidaGuardada;
    private static bool _conDatos, _heredado, _primeraRevision = true;
    private static float _desde = -1f;
    private static readonly Queue<Nodo> _avisos = new();

    internal static void PartidaCargada(string l)
    {
        _conDatos = true;
        _primeraRevision = true;
        foreach (var k in l.Split('|')) if (k != "") _logrados.Add(k);
        RLog.Msg($"[Progress] Save loaded with {_logrados.Count} goals.");
    }

    internal static void OlvidarMundo()
    {
        _logrados.Clear();
        _avisos.Clear();
        _conDatos = _heredado = DeUnaPartidaGuardada = false;
        _primeraRevision = true;
        _desde = -1f;
    }

    internal static string AlGuardarPartida()
    {
        // La lista vieja ya quedó dentro de esta partida: se aparta para que ningún otro mundo la reciba.
        if (_heredado)
        {
            _heredado = false;
            try
            {
                File.Move(Archivo, Archivo + ".anterior", true);
            }
            catch (Exception ex)
            {
                RLog.Warning("[Progress] old list: " + ex.Message);
            }
        }
        _conDatos = true;
        return string.Join("|", _logrados);
    }

    /// <summary>La lista única de la versión anterior pasa a esta partida solo si de verdad es la suya:
    /// multijugador, ya existía y tienes encima la mayoría de los objetos de la lista.</summary>
    private void Heredar()
    {
        if (_conDatos || _heredado || !EnMultijugador || !(DeUnaPartidaGuardada || BoltNetwork.isClient) || !File.Exists(Archivo))
            return;
        HashSet<string> vieja;
        try
        {
            vieja = JsonSerializer.Deserialize<HashSet<string>>(File.ReadAllText(Archivo)) ?? new();
        }
        catch
        {
            return;
        }
        var objetos = _ramas.SelectMany(r => r.Nodos).Where(n => n.Clase == Clase.Objeto && vieja.Contains(n.Clave)).ToList();
        int tiene = objetos.Count(n => LocalPlayer.Inventory.Owns(n.ItemId));
        bool suya = objetos.Count == 0 || tiene >= objetos.Count * .6f;
        RLog.Msg($"[Progress] Old list: {vieja.Count} goals, you own {tiene} of its {objetos.Count} items -> {(suya ? "moved to this save" : "belongs to another save")}.");
        if (!suya) return;
        _logrados.UnionWith(vieja);
        _heredado = true;
    }
#if PRUEBA
    private static bool EnMultijugador => true;
    private static string Archivo => Path.Combine(Application.dataPath, "..", "UserData", "ProgresoLogros_prueba.json");
#else
    private static bool EnMultijugador { get { try { return BoltNetwork.isRunning && !BoltNetwork.IsSinglePlayer; } catch { return false; } } }
    private static string Archivo => Path.Combine(Application.dataPath, "..", "UserData", "ProgresoLogros.json");
#endif
    private int _planosFaltan = -1, _planosTotal;

    private void Preparar()
    {
        var items = ItemDatabaseManager.Items;
        if (items == null || items.Count == 0) return;

        _ramas.Clear();
        _enEspanol = Espanol;
        foreach (var (res, ren, color, nodos) in Definicion)
        {
            var r = new Rama { Nombre = T(res, ren), Color = DeHex(color) };
            foreach (var (interno, es, en, donde) in nodos)
            {
                var n = new Nodo { Titulo = T(es, en) };
                if (interno.StartsWith("Z:", StringComparison.Ordinal))
                {
                    n.Clase = Clase.Zona;
                    n.Clave = "zona:" + interno.Substring(2);
                    n.Zona = Mascara(donde);
                    n.Letra = donde == "H" ? "❄"
                        : donde is "BE" or "BD" or "BF" or "BG" ? T(es, en).Split(' ') is var w && _enEspanol ? w[^1].Substring(0, 1).ToUpperInvariant() : w[0].Substring(0, 1)
                        : donde.Substring(1);
                    // lo que hay adentro, de este mismo árbol
                    var hay = Definicion.SelectMany(d => d.nodos).Where(x => x.donde.Split(' ').Contains(donde) && !x.interno.StartsWith("Z:", StringComparison.Ordinal)).Select(x => T(x.es, x.en)).ToList();
                    n.Pista = T("Entra para completarlo.", "Go inside to complete it.") + (donde == "H" ? T(" Están en la montaña nevada.", " They are on the snowy mountain.") : "") + (hay.Count > 0 ? "\n" + T("Adentro: ", "Inside: ") + string.Join(", ", hay) + "." : "");
                }
                else if (interno == "P:")
                {
                    n.Clase = Clase.Planos;
                    n.Clave = "planos:todos";
                    n.Letra = "✎";
                    n.Pista = T("Encuentra todos los planos escondidos por la isla.", "Find every blueprint hidden around the island.");
                }
                else
                {
                    n.Clase = Clase.Objeto;
                    n.Clave = "obj:" + interno;
                    try { n.ItemId = ItemDatabaseManager.ItemIdByName(interno); } catch { }
                    if (n.ItemId <= 0)
                    {
                        RLog.Msg($"[Progress] Item {interno} not found, skipped.");
                        continue;
                    }
                    var d = ItemDatabaseManager.ItemById(n.ItemId);
                    n.Icono = d?.UiData?._icon;
                    try
                    {
                        var t = d?.UiData?.GetTitleLocalized();
                        if (!string.IsNullOrWhiteSpace(t) && !t.Contains("??"))
                            n.Titulo = t;
                    }
                    catch { }
                    var sitios = donde.Split(' ').Select(c =>
                    {
                        var (a, b) = Sitio(c);
                        return T(a, b);
                    }).ToList();
                    n.Pista = T("Búscalo en ", "Look ") + (sitios.Count == 1
                        ? sitios[0]
                        : string.Join(", ", sitios.Take(sitios.Count - 1)) + T(" o ", " or ") + sitios[^1]) + ".";
                    if (donde == "S")
                        n.Pista = T("Está en la superficie de la isla.", "It is on the surface of the island.");
                }
                r.Nodos.Add(n);
            }
            if (r.Nodos.Count > 0) _ramas.Add(r);
        }
        _listo = true;
        RLog.Msg($"[Progress] Tree ready: {_ramas.Sum(r => r.Nodos.Count)} goals.");
    }

    // ---------------------------------------------------------------- detección
    private float _proxRevision;
    private Nodo _avisoActual;
    private float _avisoHasta;

    private void Update()
    {
#if PRUEBA
        Orden();
#endif
        if (!Config.Activado.Value || LocalPlayer.Transform == null || LocalPlayer.Inventory == null)
        {
            if (_abierto)
                Cerrar();
            return;
        }
        if (!_listo)
        {
            if (Time.unscaledTime > _proxRevision)
            {
                _proxRevision = Time.unscaledTime + 3f;
                Preparar();
            }
            return;
        }

        if (Time.unscaledTime > _proxRevision)
        {
            _proxRevision = Time.unscaledTime + 2f;
            // unos segundos para que el juego termine de cargar la partida y el inventario
            if (_desde < 0f) _desde = Time.unscaledTime;
            if (Time.unscaledTime - _desde < 6f) return;
            try
            {
                if (_primeraRevision)
                    Heredar();
                Revisar();
            }
            catch (Exception ex)
            {
                RLog.Warning("[Progress] " + ex.Message);
            }
        }
        if (_abierto)
        {
            if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(Config.Tecla.Value)) Cerrar();
        }
        else if (Cursor.lockState == CursorLockMode.Locked && Input.GetKeyDown(Config.Tecla.Value)) Abrir();
    }

    private void Revisar()
    {
        var inv = LocalPlayer.Inventory;
        Vector3 yo = LocalPlayer.Transform.position;
        int zona = (int)CaveEntranceManager.CurrentAreaMask;
        var nuevos = new List<Nodo>();
        foreach (var r in _ramas)
            foreach (var n in r.Nodos)
            {
                if (_logrados.Contains(n.Clave) && n.Clase != Clase.Planos) continue;
                bool ok = false;
                switch (n.Clase)
                {
                    case Clase.Objeto:
                        try { ok = inv.Owns(n.ItemId); } catch { }
                        break;
                    case Clase.Zona:
                        if (n.Zona != 0)
                            ok = (zona & n.Zona) != 0;
                        else
                            foreach (var p in Hielo)
                                if (Mathf.Abs(p.y - yo.y) < 12f && new Vector2(p.x - yo.x, p.z - yo.z).sqrMagnitude < 25f * 25f)
                                {
                                    ok = true;
                                    break;
                                }
                        break;
                    case Clase.Planos:
                        ContarPlanos();
                        ok = _planosTotal > 0 && _planosFaltan == 0;
                        if (_logrados.Contains(n.Clave)) continue;
                        break;
                }
                if (ok)
                {
                    _logrados.Add(n.Clave);
                    nuevos.Add(n);
                }
            }
        if (_primeraRevision) RLog.Msg($"[Progress] This save: {_logrados.Count} goals.");
        if (nuevos.Count == 0)
        {
            _primeraRevision = false;
            return;
        }
        // En la primera revisión de la partida no se anuncian (ya los tenías).
        if (!_primeraRevision && Config.Avisos.Value) foreach (var n in nuevos) _avisos.Enqueue(n);
        _primeraRevision = false;
    }

    private float _proxPlanos;
    private StructureCraftingSystem _sistema;

    private void ContarPlanos()
    {
        if (Time.unscaledTime < _proxPlanos) return;
        _proxPlanos = Time.unscaledTime + 20f;
        try
        {
            if (_sistema == null) _sistema = FindObjectOfType<StructureCraftingSystem>();
            var sys = _sistema;
            var recetas = sys?._recipeDatabase?._recipes;
            if (recetas == null) return;
            int faltan = 0, total = 0;
            for (int i = 0; i < recetas.Count; i++)
            {
                var r = recetas[i];
                if (r == null || r._recipePageId < 0) continue;
                total++;
                if (!r._isDiscovered) faltan++;
            }
            _planosFaltan = faltan;
            _planosTotal = total;
        }
        catch { }
    }

#if PRUEBA
    // solo en los mundos de prueba 999000001 y 999000002
    private static float _proxOrden;
    private static string _encima;
    private static Nodo _pb;
    private static Rect _pr;

    private static void Orden()
    {
        if (Time.unscaledTime < _proxOrden) return;
        _proxOrden = Time.unscaledTime + .3f;
        string f = Path.Combine(Application.dataPath, "..", "UserData", "Progreso_Orden.txt");
        if (!File.Exists(f))
            return;
        foreach (var o in File.ReadAllLines(f))
        {
            var p = o.Trim().Split(' ', 2);
            if (p[0] == "marca")
                _logrados.Add(p[1]);
            else if (p[0] == "lista")
                RLog.Msg("[P] " + p[1] + " " + _logrados.Count + ": " + string.Join("|", _logrados));
            else if (p[0] == "abrir")
                _yo.Abrir();
            else if (p[0] == "cerrar")
                _yo.Cerrar();
            else if (p[0] == "quita")
            {
                if (p[1] == "todo")
                    _logrados.Clear();
                else _logrados.Remove(p[1]);
            }
            else if (p[0] == "encima")
            {
                _encima = p[1] == "-" ? null : p[1];
                _pb = null;
            }
            else if (p[0] == "zona")
                RLog.Msg($"[P] {p[1]} zona {CaveEntranceManager.CurrentAreaMask} en cuevas {LocalPlayer.IsInCaves} pos {LocalPlayer.Transform.position} logros {_logrados.Count(x => x.StartsWith("zona:"))}");
            else if (p[0] == "escala")
                _k = float.Parse(p[1], System.Globalization.CultureInfo.InvariantCulture);
            else if (p[0] == "idioma")
                Comun.Idioma.Forzar(p[1]);
            else if (p[0] == "sistema")
            {
                var c = p[1].Split(' ');
                float F(int i) => float.Parse(c[i], System.Globalization.CultureInfo.InvariantCulture);
                var v = new Vector3(F(1), F(2), F(3));
                var cs = CaveEntranceManager.GetCaveSystem(v, false);
                var l = new List<string>();
                foreach (var x in CaveEntranceManager._caveSystems)
                    if (x != null && x.IsInsideExtents(v))
                        l.Add(x._areaId.ToString());
                RLog.Msg($"[P] {c[0]} -> {(cs == null ? "nada" : cs._areaId.ToString())} | dentro de {string.Join(",", l)} de {CaveEntranceManager._caveSystems.Count}");
            }
            else if (p[0] == "entra")
                CaveEntranceManager.OnCaveEnter((AreaMask)int.Parse(p[1]));
            else if (p[0] == "sale")
                CaveEntranceManager.OnCaveExit((AreaMask)int.Parse(p[1]));
            else if (p[0] == "guardar" && (p[1] == "999000001" || p[1] == "999000002"))
            {
                Sons.Save.SaveGameManager.Save(Sons.Save.SaveGameManager.GetSaveFolderForId(Sons.Save.SaveGameType.SinglePlayer, int.Parse(p[1])), "PRUEBA", false);
                RLog.Msg("[P] guardado");
            }
        }
        File.Delete(f);
    }
#endif

    // ---------------------------------------------------------------- ventana
    private bool _abierto;
    private float _seguroHasta;
    private Vector2 _scroll;

    private static Arbol _yo;
    private void Awake() { _yo = this; }

    internal static void AbrirYa()
    {
        if (_yo != null && _yo._listo && !_yo._abierto) _yo.Abrir();
    }

    private void Abrir()
    {
        Preparar();      // por si cambiaron el idioma del juego
        ContarPlanos();
        _abierto = true;
        try { InputSystem.SetState(InputState.Locked, true); } catch { }
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;
    }

    private void Cerrar()
    {
        _abierto = false;
        try { InputSystem.SetState(InputState.Locked, false); } catch { }
        Cursor.visible = false;
        Cursor.lockState = CursorLockMode.Locked;
    }

    private static readonly Color Fondo = new(0.05f, 0.055f, 0.07f, 0.96f);
    private static readonly Color Oro = new(.56f, .64f, 1f, 1f);
    private static readonly Color Gris = new(0.28f, 0.3f, 0.35f, 1f);
    private GUIStyle _titulo, _texto, _peq, _letra, _tip, _nombre;

    private void Estilos()
    {
        if (_titulo != null) return;
        _titulo = new GUIStyle(GUI.skin.label) { fontSize = 22, fontStyle = FontStyle.Bold, richText = true };
        _texto = new GUIStyle(GUI.skin.label) { fontSize = 14, richText = true, fontStyle = FontStyle.Bold };
        _peq = new GUIStyle(GUI.skin.label) { fontSize = 12, richText = true, wordWrap = true };
        _letra = new GUIStyle(GUI.skin.label) { fontSize = 22, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
        _tip = new GUIStyle(GUI.skin.label) { fontSize = 13, richText = true, wordWrap = true };
        _nombre = new GUIStyle(GUI.skin.label) { fontSize = 11, richText = true, wordWrap = true, alignment = TextAnchor.UpperCenter };
    }

    private static string Hex(Color c) =>
        $"{(int)(Mathf.Clamp01(c.r) * 255):X2}{(int)(Mathf.Clamp01(c.g) * 255):X2}{(int)(Mathf.Clamp01(c.b) * 255):X2}"; // ColorUtility no existe en este juego
    private static Color DeHex(string h) =>
        new(Convert.ToInt32(h.Substring(0, 2), 16) / 255f, Convert.ToInt32(h.Substring(2, 2), 16) / 255f, Convert.ToInt32(h.Substring(4, 2), 16) / 255f, 1f);
    private static bool _errorGui;

    private static void ErrorGUI(Exception ex)
    {
        if (_errorGui)
            return;
        _errorGui = true;
        RLog.Warning("[Progress] panel: " + ex);
    }

    private static void Caja(Rect r, Color c)
    {
        var p = GUI.color;
        GUI.color = c;
        GUI.DrawTexture(r, Texture2D.whiteTexture);
        GUI.color = p;
    }

    private static void Borde(Rect r, Color c, float g)
    {
        Caja(new Rect(r.x, r.y, r.width, g), c);
        Caja(new Rect(r.x, r.yMax - g, r.width, g), c);
        Caja(new Rect(r.x, r.y, g, r.height), c);
        Caja(new Rect(r.xMax - g, r.y, g, r.height), c);
    }

    // En pantallas 4K todo se agranda parejo; las medidas de abajo son las de 1440 líneas o menos.
#if PRUEBA
    private static float _k;
    private static float K => _k > 0f ? _k : Mathf.Max(1f, Screen.height / 1440f);
#else
    private static float K => Mathf.Max(1f, Screen.height / 1440f);
#endif
    private static float Ancho => Screen.width / K;
    private static float Alto => Screen.height / K;

    private void OnGUI()
    {
        if (!Config.Activado.Value || !_listo || LocalPlayer.Transform == null) return;
        if (!_abierto && _avisoActual == null && _avisos.Count == 0)
            return;
        if (!Comun.EnPantalla.Si)
        {
            _avisos.Clear();
            _avisoActual = null;
            if (!_abierto)
                return;
        }
        Estilos();
        GUI.matrix = Matrix4x4.Scale(new Vector3(K, K, 1f));
        try
        {
            DibujarAviso();
            if (_abierto) Ventana();
        }
        finally { GUI.matrix = Matrix4x4.identity; }
    }

    private void Ventana()
    {

        float w = Mathf.Min(1180f, Ancho - 40f), h = Mathf.Min(100f + _ramas.Count * 100f, Alto - 40f);
        var r = new Rect((Ancho - w) / 2f, (Alto - h) / 2f, w, h);
        Caja(r, Fondo);
        Caja(new Rect(r.x, r.y, r.width, 3f), Oro);

        int total = _ramas.Sum(x => x.Nodos.Count), hechos = _ramas.Sum(x => x.Nodos.Count(n => _logrados.Contains(n.Clave)));
        GUI.Label(new Rect(r.x + 22, r.y + 14, 400, 30), T("Árbol de progreso", "Progress Tree"), _titulo);
        var barra = new Rect(r.x + 24, r.y + 50, 380, 12);
        Caja(barra, Gris);
        Caja(new Rect(barra.x, barra.y, barra.width * (total > 0 ? hechos / (float)total : 0f), barra.height), Oro);
        GUI.Label(new Rect(barra.xMax + 12, r.y + 45, 300, 22), $"<b>{(total > 0 ? hechos * 100 / total : 0)}%</b>  <color=#9aa0aa>{hechos} {T("de", "of")} {total} {T("logros", "goals")}</color>", _peq);
        GUI.Label(new Rect(r.xMax - 220, r.y + 16, 200, 20), $"<color=#9aa0aa>{Comun.Manual.Cierra(Config.Tecla.Value)}</color>", new GUIStyle(_peq) { alignment = TextAnchor.UpperRight });
        bool seguro = Time.unscaledTime < _seguroHasta;
        if (GUI.Button(new Rect(r.xMax - 220, r.y + 40, 200, 24), seguro
            ? T("¿Seguro? Clic otra vez", "Sure? Click again")
            : T("Borrar avance de este mundo", "Reset this world's progress")))
        {
            if (!seguro)
                _seguroHasta = Time.unscaledTime + 4f;
            else
            {
                _seguroHasta = 0f;
                _logrados.Clear();
                _avisos.Clear();
                _primeraRevision = true;
                _conDatos = true;
                _heredado = false;
            }
        }

        // ramas
        float nodo = 56f, paso = 93f, fila = 100f, etiqueta = 190f;
        int maxNodos = _ramas.Max(x => x.Nodos.Count);
        var vista = new Rect(r.x + 10, r.y + 80, r.width - 20, r.height - 90);
        var contenido = new Rect(0, 0, Mathf.Max(vista.width - 18, etiqueta + maxNodos * paso + 20), _ramas.Count * fila + 8);
        Nodo bajoRaton = null;
        Rect rectRaton = default;
        _scroll = GUI.BeginScrollView(vista, _scroll, contenido);
        try
        {
            var mouse = UnityEngine.Event.current.mousePosition;
            for (int i = 0; i < _ramas.Count; i++)
            {
                var rama = _ramas[i];
                float y = i * fila + 8;
                int hechosR = rama.Nodos.Count(n => _logrados.Contains(n.Clave));
                Caja(new Rect(4, y + 6, 4, nodo - 12), rama.Color);
                GUI.Label(new Rect(16, y + 8, etiqueta - 20, 22), rama.Nombre, _texto);
                GUI.Label(new Rect(16, y + 30, etiqueta - 20, 20), hechosR == rama.Nodos.Count
    ? $"<color=#{Hex(Oro)}>{T("¡Completa!", "Complete!")}</color>"
    : $"<color=#9aa0aa>{hechosR} {T("de", "of")} {rama.Nodos.Count}</color>", _peq);

                bool siguienteMarcado = false;
                for (int k = 0; k < rama.Nodos.Count; k++)
                {
                    var n = rama.Nodos[k];
                    bool hecho = _logrados.Contains(n.Clave);
                    var nr = new Rect(etiqueta + k * paso, y, nodo, nodo);
                    // línea hacia el siguiente
                    if (k < rama.Nodos.Count - 1)
                    {
                        bool sigHecho = _logrados.Contains(rama.Nodos[k + 1].Clave);
                        Caja(new Rect(nr.xMax, nr.y + nodo / 2f - 2f, paso - nodo, 4f), hecho && sigHecho ? Oro : Gris);
                    }
                    bool siguiente = !hecho && !siguienteMarcado;
                    if (siguiente) siguienteMarcado = true;

                    Caja(nr, hecho ? new Color(.190f, .210f, .400f, 1f) : new Color(0.11f, 0.12f, 0.15f, 1f));
                    float pulso = siguiente ? 0.55f + Mathf.Abs(Mathf.Sin(Time.unscaledTime * 2.5f)) * 0.45f : 1f;
                    Borde(nr, hecho ? Oro : siguiente ? new Color(1f, 1f, 1f, pulso) : Gris, hecho || siguiente ? 3f : 2f);

                    var gc = GUI.color;
                    if (n.Icono != null)
                    {
                        GUI.color = new Color(1f, 1f, 1f, hecho ? 1f : 0.3f);
                        GUI.DrawTexture(new Rect(nr.x + 7, nr.y + 7, nodo - 14, nodo - 14), n.Icono, ScaleMode.ScaleToFit, true);
                    }
                    else
                    {
                        GUI.color = hecho ? rama.Color : new Color(rama.Color.r, rama.Color.g, rama.Color.b, 0.35f);
                        GUI.Label(nr, n.Letra ?? "?", _letra);
                    }
                    GUI.color = gc;
                    if (hecho)
                    {
                        var ok = new Rect(nr.xMax - 16, nr.y - 6, 20, 20);
                        Caja(ok, Oro);
                        var c2 = GUI.color;
                        GUI.color = Color.black;
                        GUI.Label(ok, "✓", new GUIStyle(_peq) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold });
                        GUI.color = c2;
                    }
                    GUI.Label(new Rect(nr.center.x - paso / 2f + 2f, nr.yMax + 3f, paso - 4f, 30f),
                        hecho ? n.Titulo : $"<color=#80858f>{n.Titulo}</color>", _nombre);
                    if (nr.Contains(mouse))
                    {
                        bajoRaton = n;
                        rectRaton = nr;
                    }
#if PRUEBA
                    if (_encima != null)
                    {
                        if (nr.Contains(mouse))
                            bajoRaton = null;
                        if (_encima == n.Clave)
                        {
                            _pb = n;
                            _pr = nr;
                        }
                        bajoRaton = _pb;
                        rectRaton = _pr;
                    }
#endif
                }
            }
        }
        catch (Exception ex) { ErrorGUI(ex); }
        finally { GUI.EndScrollView(); }

        if (bajoRaton != null)
        {
            var n = bajoRaton;
            bool hecho = _logrados.Contains(n.Clave);
            string extra = n.Clase == Clase.Planos && _planosTotal > 0
                ? $"\n<color=#9aa0aa>{(Comun.Idioma.Chino
                ? $"还剩 {_planosFaltan} / {_planosTotal} 张蓝图。"
                : T($"Te faltan {_planosFaltan} de {_planosTotal} planos.", $"{_planosFaltan} of {_planosTotal} blueprints left."))}</color>"
                : "";
            string txt = $"<b>{n.Titulo}</b>\n{(hecho
                ? $"<color=#{Hex(Oro)}>{T("Conseguido", "Done")}</color>"
                : $"<color=#9aa0aa>{T("Pendiente", "Not yet")}</color>")}{(Config.Pistas.Value ? "\n" + n.Pista : "")}{extra}";
            Vector2 pos = new(vista.x + rectRaton.x - _scroll.x, vista.y + rectRaton.yMax - _scroll.y + 6);
            float tw = 300f, th = 110f;
            try { th = _tip.CalcHeight(new GUIContent(txt), tw - 20) + 16; } catch { }
            if (pos.x + tw > Ancho - 10) pos.x = Ancho - 10 - tw;
            if (pos.y + th > Alto - 10) pos.y = vista.y + rectRaton.y - _scroll.y - th - 6;
            var tr = new Rect(pos.x, pos.y, tw, th);
            Caja(tr, new Color(0.02f, 0.02f, 0.03f, 0.97f));
            Borde(tr, Oro, 1.5f);
            GUI.Label(new Rect(tr.x + 10, tr.y + 8, tw - 20, th - 12), txt, _tip);
        }
    }

    private void DibujarAviso()
    {
        if (_avisoActual == null || Time.unscaledTime > _avisoHasta)
        {
            _avisoActual = _avisos.Count > 0 ? _avisos.Dequeue() : null;
            if (_avisoActual != null) _avisoHasta = Time.unscaledTime + 5f;
        }
        if (_avisoActual == null || UnityEngine.Event.current.type != EventType.Repaint) return;
        float t = 5f - (_avisoHasta - Time.unscaledTime);
        float entra = Mathf.Clamp01(t * 4f) * Mathf.Clamp01((_avisoHasta - Time.unscaledTime) * 3f);
        var r = new Rect(Ancho - 340f * entra - 10f, 20f, 330f, 72f);
        Caja(r, new Color(0.05f, 0.05f, 0.07f, 0.94f));
        Borde(r, Oro, 2f);
        var ic = new Rect(r.x + 10, r.y + 10, 52, 52);
        Caja(ic, new Color(.190f, .210f, .400f, 1f));
        if (_avisoActual.Icono != null)
            GUI.DrawTexture(new Rect(ic.x + 5, ic.y + 5, 42, 42), _avisoActual.Icono, ScaleMode.ScaleToFit, true);
        else
        {
            var c = GUI.color;
            GUI.color = Oro;
            GUI.Label(ic, _avisoActual.Letra ?? "★", _letra);
            GUI.color = c;
        }
        GUI.Label(new Rect(r.x + 72, r.y + 12, 250, 22), $"<color=#{Hex(Oro)}><b>{T("¡Logro conseguido!", "Goal completed!")}</b></color>", _peq);
        GUI.Label(new Rect(r.x + 72, r.y + 32, 250, 34), _avisoActual.Titulo, _texto);
    }
}
