// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// Los accesos de cada mod para el panel común: qué se puede abrir o usar, con qué tecla, y si esa tecla choca con el juego.
// Igual que la guía, entre mods solo se pasan tipos de .NET, y el que lleva la cuenta es el dueño del panel.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using RedLoader;
using UnityEngine;
using static Comun.Idioma;
namespace Comun;

internal static class Accesos
{
    private const string Lista = "edwingg.accesos";
    private const int CId = 0, CClave = 1, CNombre = 2, CCorre = 3, CLee = 4, CPone = 5, CVieja = 6, CNueva = 7, CAqui = 8, CInicio = 9;

    /// <summary>Un acceso del mod. Con «tecla» se cambia su ajuste; sin ella, la tecla la guarda el panel. «vieja»: la que traía antes; si sigue puesta, pasa una sola vez a «nueva». «aqui»: solo sirve mirando algo.</summary>
    internal static void Crear(string id, string clave, Func<string> nombre, Action corre, ConfigEntry<KeyCode> tecla = null, KeyCode vieja = KeyCode.None, KeyCode nueva = KeyCode.None, bool aqui = false, bool inicio = true)
    {
        try
        {
            var d = AppDomain.CurrentDomain;
            if (d.GetData(Lista) is not List<object[]> l)
                d.SetData(Lista, l = new List<object[]>());
            l.RemoveAll(x => (string)x[CId] == id && (string)x[CClave] == clave);
            l.Add(new object[] { id, clave, nombre, corre, tecla == null ? null : (Func<int>)(() => (int)tecla.Value), tecla == null
                ? null
                : (Action<int>)(k =>
                {
                tecla.Value = (KeyCode)k;
                try
                {
                tecla.Category?.SaveToFile(false);
                }
                catch { }
                }), (int)vieja, (int)nueva, aqui, inicio && !aqui });
        }
        catch (Exception ex) { RLog.Warning($"[{id}] access: {ex.Message}"); }
    }

    internal static List<object[]> Todos =>
        AppDomain.CurrentDomain.GetData(Lista) as List<object[]> ?? new();
    internal static IEnumerable<object[]> De(string id) =>
    Todos.Where(a => (string)a[CId] == id);
    internal static string Id(object[] a) =>
        a[CId] + "." + a[CClave];
    internal static string Mod(object[] a) =>
    (string)a[CId];
    internal static string Nombre(object[] a) =>
    ((Func<string>)a[CNombre])();
    internal static bool Aqui(object[] a) =>
    (bool)a[CAqui];
    internal static bool Inicio(object[] a) =>
    (bool)a[CInicio]; /// <summary>Las ventanas van primero en el inicio, con los números; después las acciones.</summary>
    internal static bool Ventana(object[] a) =>
        (int)a[CVieja] != 0 && (int)a[CNueva] == 0;
    internal static Action Corre(object[] a) =>
    a[CCorre] as Action;

    // ---------- las teclas (solo el dueño del panel) ----------
    private static readonly Dictionary<string, int> _mias = new();
    private static readonly HashSet<string> _pasados = new();
    internal static string Avisados = "";

    internal static KeyCode Tecla(object[] a)
    {
        try
        {
            return a[CLee] is Func<int> f ? (KeyCode)f()
            : _mias.TryGetValue(Id(a), out int k) ? (KeyCode)k
            : KeyCode.None;
        }
        catch
        {
            return KeyCode.None;
        }
    }

    internal static void Poner(object[] a, KeyCode k)
    {
        if (a[CPone] is Action<int> p)
            p((int)k);
        else if (k == KeyCode.None)
            _mias.Remove(Id(a));
        else
            _mias[Id(a)] = (int)k;
    }

    internal static void Leer(string[] l)
    {
        foreach (var s in l)
        {
            int i = s.IndexOf('=');
            if (i <= 0)
                continue;
            string q = s[..i], v = s[(i + 1)..].Trim();
            if (q == "moved")
                _pasados.UnionWith(v.Split(',', StringSplitOptions.RemoveEmptyEntries));
            else if (q == "warned")
                Avisados = v;
            else if (Enum.TryParse(v, out KeyCode k))
                _mias[q] = (int)k;
        }
    }

    internal static IEnumerable<string> Escribir()
    {
        yield return "moved=" + string.Join(",", _pasados);
        yield return "warned=" + Avisados;
        foreach (var p in _mias)
            yield return $"{p.Key}={(KeyCode)p.Value}";
    }

    /// <summary>Las teclas de fábrica que chocaban con el juego se sueltan una sola vez. Las que alguien escogió no se tocan.</summary>
    internal static bool Pasar()
    {
        bool algo = false;
        foreach (var a in Todos)
        {
            if ((int)a[CVieja] == (int)a[CNueva] || !_pasados.Add(Id(a)))
                continue;
            algo = true;
            if ((int)Tecla(a) == (int)a[CVieja])
                Poner(a, (KeyCode)(int)a[CNueva]);
        }
        return algo;
    }

    /// <summary>El acceso sin ajuste propio cuya tecla se acaba de pulsar.</summary>
    internal static object[] Pulsado()
    {
        if (_mias.Count == 0 || !Input.anyKeyDown)
            return null;
        foreach (var p in _mias)
            if (Input.GetKeyDown((KeyCode)p.Value))
                return Todos.Find(a => Id(a) == p.Key && a[CLee] == null);
        return null;
    }

    // ---------- los choques ----------
    private static readonly Dictionary<string, SortedSet<string>> _juego = new();
    private static readonly Dictionary<string, string> _choques = new();
    internal static int Choques =>
        _choques.Count;
    internal static string Choque(object[] a) =>
    _choques.TryGetValue(Id(a), out var s) ? s : null;
    internal static string Firma =>
    string.Join(",", _choques.Keys.OrderBy(k => k, StringComparer.Ordinal));

    /// <summary>Lee las teclas del juego como están ahora, también las que cambió el jugador. Hay que llamarlo jugando: con una ventana abierta el juego las apaga.</summary>
    internal static void MirarJuego()
    {
        try
        {
            var nuevo = new Dictionary<string, SortedSet<string>>();
            foreach (var m in Resources.FindObjectsOfTypeAll<UnityEngine.InputSystem.InputActionAsset>())
            {
                var ms = m.actionMaps;
                for (int i = 0; i < ms.Count; i++)
                {
                    var mp = ms[i];
                    if (!mp.enabled)
                        continue;
                    var bs = mp.bindings;
                    for (int j = 0; j < bs.Count; j++)
                    {
                        var b = bs[j];
                        string q = Camino(b.effectivePath);
                        if (q == null || b.isPartOfComposite && b.action == null)
                            continue;
                        if (!nuevo.TryGetValue(q, out var s))
                            nuevo[q] = s = new(StringComparer.Ordinal);
                        s.Add(b.action);
                    }
                }
            }
            if (nuevo.Count == 0) return;
            _juego.Clear();
            foreach (var p in nuevo) _juego[p.Key] = p.Value;
        }
        catch (Exception ex) { RLog.Warning("[Panel] game keys: " + ex.Message); }
    }

    private static string Camino(string p)
    {
        if (string.IsNullOrEmpty(p))
            return null;
        bool r = p.StartsWith("<Mouse>/");
        if (!r && !p.StartsWith("<Keyboard>/"))
            return null;
        string q = p[(p.IndexOf('/') + 1)..].ToLowerInvariant();
        if (q.StartsWith("#("))
            q = q[2..].TrimEnd(')');
        return r ? "mouse " + q : q;
    }

    private static string Camino(KeyCode k) => k switch
    {
        >= KeyCode.Alpha0 and <= KeyCode.Alpha9 => ((int)k - 48).ToString(),
        >= KeyCode.Keypad0 and <= KeyCode.Keypad9 => "numpad" + ((int)k - 256),
        KeyCode.Return => "enter",
        KeyCode.LeftControl => "leftctrl",
        KeyCode.RightControl => "rightctrl",
        KeyCode.Mouse2 => "mouse middlebutton",
        KeyCode.Mouse3 => "mouse backbutton",
        KeyCode.Mouse4 => "mouse forwardbutton",
        _ => k.ToString().ToLowerInvariant()
    };

    internal static string DelJuego(KeyCode k) =>
        k != KeyCode.None && _juego.TryGetValue(Camino(k), out var s)
        ? string.Join(", ", s.Select(Legible).Distinct())
        : null;

    internal static void Contar(KeyCode panel)
    {
        _choques.Clear();
        var l = Todos.Where(a => !Aqui(a) && Tecla(a) != KeyCode.None).ToList();
        foreach (var a in l)
        {
            var k = Tecla(a);
            if (k == panel)
            {
                _choques[Id(a)] = T("es la tecla del panel", "it is the panel key");
                continue;
            }
            var o = l.Find(b => b != a && Tecla(b) == k);
            if (o != null)
            {
                _choques[Id(a)] = (Chino
                ? $"“{Nombre(o)}”也在使用"
                : T($"también es de «{Nombre(o)}»", $"also used by “{Nombre(o)}”"));
                continue;
            }
            if (DelJuego(k) is string j)
                _choques[Id(a)] = (Chino ? $"游戏正在使用：{j}" : T($"el juego la usa: {j}", $"the game uses it: {j}"));
        }
    }

    private static string Legible(string s) => s switch
    {
        "QuickSave" => T("guardado rápido", "quick save"),
        "QuickLoad" => T("carga rápida", "quick load"),
        "Lighter" or "IgniteObject" => T("encendedor", "lighter"),
        "PlayerList" => T("lista de jugadores", "player list"),
        "Sleep" => T("dormir", "sleep"),
        "VoiceChat" or "PushToTalk" => T("hablar", "voice chat"),
        "Console" => T("consola", "console"),
        "Book" => T("libro de planos", "blueprint book"),
        "Unequip" or "Drop" => T("soltar o guardar", "drop or put away"),
        "Inventory" or "OpenInventory" or "OpenQuickSelect" or "CloseQuickSelect" => T("inventario", "inventory"),
        "Interact" or "Take" or "Use" or "Open" or "Save" => T("usar y recoger", "use and pick up"),
        "Reload" or "Rotate" or "RotateElement" or "CycleCategory" => T("recargar y girar", "reload and rotate"),
        "Crouch" => T("agacharse", "crouch"),
        "Run" or "MovementBoost" => T("correr", "run"),
        "Jump" => T("saltar", "jump"),
        "Horizontal" or "Vertical" or "Turn" => T("caminar", "walk"),
        "OpenChat" or "Submit" => T("chat", "chat"),
        "DismantleElement" => T("desmontar", "dismantle"),
        "GpsTracker" or "Map" => T("mapa", "map"),
        "Place" or "CancelStructure" or "ToggleInventoryMode" => T("construir", "build"),
        _ => s != null && s.StartsWith("Debug") ? T("pantallas de desarrollo", "developer screens")
            : s != null && s.Contains("Hotkey") ? T("accesos rápidos", "hotbar")
            : s
    };
}
