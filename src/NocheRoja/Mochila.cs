// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// Las flechas hechizadas dentro de la mochila: se encienden con el color del poder elegido y el nombre lo dice. Alumbran tantas como poderes queden.
using System;
using System.Collections.Generic;
using System.Linq;
using Comun;
using RedLoader;
using TheForest.Utils;
using UnityEngine;
using static Comun.Idioma;
namespace NocheRoja;

internal static class Mochila
{
    private static readonly int[] _ids = { 507, 373, 618, 368 };
    internal static bool Es(int id) =>
    Array.IndexOf(_ids, id) >= 0;
    private static List<Sons.Inventory.InventoryLayoutItemGroup> _gr;
    private static readonly Dictionary<IntPtr, (GameObject G, byte E)> _luz = new();
    private static float _prox;
    private static bool _dicho;

    internal static void Olvidar()
    {
        foreach (var x in _luz.Values)
            if (x.G != null)
                UnityEngine.Object.Destroy(x.G);
        _luz.Clear();
        _gr = null;
        _ver = null;
    }

    internal static void Paso(float t)
    {
        if (!Abierta(t))
        {
            _ver = null;
            if (_luz.Count > 0)
            {
                foreach (var x in _luz.Values)
                    if (x.G != null)
                        UnityEngine.Object.Destroy(x.G);
                _luz.Clear();
            }
            return;
        }
        if (Input.GetKeyDown(Config.TeclaFlecha.Value) && Encantos.Flechas.Any(n => n > 0))
        {
            Encantos.Cicla();
            _prox = 0;
            Nombrar();
        }
        if (_ver != null)
        {
            byte b = Bajo();
            if (b != _bajo)
            {
                _bajo = b;
                Nombrar();
            }
            if (b != 0 && Input.GetMouseButtonDown(0))
            {
                Encantos.Elegir((Encanto)b);
                Nombrar();
            }
        }   // tocar una flecha deja puesto su poder
        if (_ver != null && _puse != _de)
            try
            {
                if (_ver._title.text != _puse)
                    _ver._title.text = _puse;
            }
            catch
            {
                _ver = null;
            }   // el juego escribe el título un momento después
        foreach (var k in _hay)
        {
            bool nueva = !Fulgor.Lista(k);
            Fulgor.Enciende(k, t, k == (byte)Encantos.Flecha);
            if (nueva)
                return;
        }      // los dibujos se leen de a uno por cuadro if (t < _prox) return; _prox = t + .3f;
        try
        {
            Pintar();
        }
        catch (Exception ex)
        {
            if (!_dicho)
            {
                _dicho = true;
                RLog.Warning("[Noche] mochila: " + ex);
            }
        }
    }

    // el aviso del juego («está en la mochila») a veces se apaga con ella todavía abierta: se mira si los objetos están a la vista
    private static float _busca;

    private static bool Abierta(float t)
    {
        if (_gr == null || _gr.Count == 0 || _gr[0] == null)
        {
            if (t < _busca)
                return false;
            _busca = t + 2f;
            _gr = new();
            var ra = LocalPlayer.Transform.Find("InventorySystem");
            if (ra == null)
                return false;
            foreach (var g in ra.GetComponentsInChildren<Sons.Inventory.InventoryLayoutItemGroup>(true))
                if (Es(g._itemId))
                    _gr.Add(g);
            if (_gr.Count == 0)
                return false;
        }
        return _gr[0].gameObject.activeInHierarchy;
    }

    private static void Pintar()
    {
        // los poderes preparados se reparten entre las flechas siempre en el mismo orden; cada clase empieza por uno distinto, así se ven todos
        _it.Clear();
        _hay.Clear();
        for (byte k = 1; k < 8; k++)
            if (Encantos.Flechas[k] > 0)
                _hay.Add(k);
        int va = 0;
        foreach (var g in _gr)
        {
            if (g == null)
            {
                _gr = null;
                return;
            }
            if (!g.gameObject.activeInHierarchy)
                continue;
            Array.Clear(_usa);
            foreach (var it in g.GetComponentsInChildren<Sons.Inventory.InventoryLayoutItem>(false))
            {
                byte e = _hay.Count == 0 ? (byte)0 : _hay[va++ % _hay.Count];
                if (e != 0 && ++_usa[e] > Encantos.Flechas[e])
                    e = 0;
                _it.Add((it, e));
                foreach (var r in it.GetComponentsInChildren<MeshRenderer>(false))
                {
                    if (r.name == "NocheVetas" || !r.enabled)
                        continue;
                    bool ya = _luz.TryGetValue(r.Pointer, out var x) && x.G != null;
                    if (ya && x.E == e || !ya && e == 0)
                        continue;
                    if (ya)
                    {
                        UnityEngine.Object.Destroy(x.G);
                        _luz.Remove(r.Pointer);
                    }
                    if (e != 0 && Fulgor.Brilla(r, e) is GameObject o)
                        _luz[r.Pointer] = (o, e);
                }
            }
        }
    }

    private static readonly List<(Sons.Inventory.InventoryLayoutItem It, byte E)> _it = new();
    private static readonly List<byte> _hay = new();
    private static readonly int[] _usa = new int[8];

    /// <summary>El poder de la flecha que está bajo el cursor; 0 si es normal o no hay ninguna.</summary>
    private static byte Bajo()
    {
        foreach (var (it, e) in _it) if (it != null && it.IsHighlighted) return e;
        return 0;
    }

    // el nombre que sale al señalarlas
    private static HudGui.InventoryItemInfoView _ver;
    private static string _de, _puse;
    private static byte _bajo;

    public static void AlSenalar(HudGui __instance, Sons.Inventory.ItemInstance itemInstance)
    {
        try
        {
            _ver = null;
            if (!Juego.Activo || itemInstance == null || !Es(itemInstance._itemID))
                return;
            _ver = __instance._inventoryItemInfoView;
            _de = ParaQue.Nombre(itemInstance._itemID);
            _bajo = Bajo();
            Nombrar();
        }
        catch (Exception ex)
        {
            if (!_dicho)
            {
                _dicho = true;
                RLog.Warning("[Noche] nombre: " + ex);
            }
        }
    }

    private static void Nombrar()
    {
        if (_ver == null)
            return;
        byte e = _bajo;
        _puse = e == 0 || Encantos.Flechas[e] <= 0 || !EnPantalla.Si
        ? _de
        : $"{_de} <color=#{Rotulo.Hex(Color.Lerp(Textos.Color_(e), Color.white, .15f))}>({Textos.De((Encanto)e)} {Encantos.Flechas[e]}{(e == (byte)Encantos.Flecha ? T(" · puesta", " · active") : "")})</color>";
        _ver._title.text = _puse;
    }
#if PRUEBA
    internal static void Dice_()
    {
        Ordenes.Dice($"dentro {LocalPlayer.IsInInventory} grupos {_gr?.Count} luces {_luz.Count} poder {Encantos.Flecha} prox {_prox - Time.unscaledTime:F1} " + string.Join(" ", (_gr ?? new()).Select(g => $"{g._itemId}:{g.gameObject.activeInHierarchy}:{g.GetComponentsInChildren<Sons.Inventory.LayoutItem>(false).Length}/{g.GetComponentsInChildren<Sons.Inventory.InventoryLayoutItem>(false).Length}")));
        foreach (var g in LocalPlayer.Transform.GetComponentsInChildren<Sons.Inventory.InventoryLayoutItemGroup>(true))
        {
            string n = ParaQue.Nombre(g._itemId);
            if (!Es(g._itemId) && !n.Contains("lecha") && !n.Contains("irote") && !n.Contains("erno"))
                continue;
            Ordenes.Dice($"{g._itemId} {n} grupo {g.name} activo {g.gameObject.activeInHierarchy} puestos {g._layoutItems.Count} tipo {g.GetIl2CppType().Name}");
            if (g._layoutItems.Count == 0)
                Ordenes.Dice("   hijos: " + string.Join(", ", g.GetComponentsInChildren<Transform>(true).Take(14).Select(x => x.name + (x.gameObject.activeInHierarchy ? "" : "(no)") + "<" + string.Join("+", x.GetComponents<Component>().Skip(1).Select(c => c.GetIl2CppType().Name)) + ">")));
            foreach (var it in g._layoutItems)
            {
                Ordenes.Dice($"   {it?.name} {it?.gameObject.activeInHierarchy}: " + (it == null
                ? ""
                : string.Join(", ", it.GetComponentsInChildren<Renderer>(true).Select(r => $"{r.name}<{r.GetIl2CppType().Name}>[{r.enabled} {r.gameObject.activeInHierarchy}]"))));
                break;
            }
        }
    }

    internal static void Simula(int id)
    {
        var v = LocalPlayer.Inventory.GetItemInstancesOfType(id);
        var h = UnityEngine.Object.FindObjectOfType<HudGui>();
        if (v == null || v.Count == 0 || h == null)
        {
            Ordenes.Dice("nada");
            return;
        }
        h.ShowInventoryItemInfo(v[0], false, 0);
        Ordenes.Dice($"nombre: {h._inventoryItemInfoView._title.text} a la vista {h._inventoryItemInfoView._root.activeInHierarchy}");
        foreach (var (a, b) in Renglones() ?? new()) Ordenes.Dice($"   {a}: {b}");
    }
#endif
    internal static List<(string, string)> Renglones()
    {
        var hay = new List<string>();
        for (int i = 1; i < 8; i++)
            if (Encantos.Flechas[i] > 0)
                hay.Add($"{Textos.De((Encanto)i)} {Encantos.Flechas[i]}");
        if (hay.Count == 0)
            return null;
        var f = Encantos.Flecha;
        string k = Config.TeclaFlecha.Value == KeyCode.CapsLock
        ? T("Bloq Mayús", "Caps Lock")
        : Config.TeclaFlecha.Value.ToString();
        return new() { (T("Poder puesto", "Active power"), f == 0
            ? T("Ninguno: salen como flechas normales.", "None: they fly as normal arrows.")
            : $"{Textos.De(f)}: {Encantos.Flechas[(byte)f]}"), (T("Preparadas", "Prepared"), string.Join(" · ", hay)), (T("Cambiar de poder", "Switch power"), k + T(" o un clic en la flecha de ese color", " or click the arrow of that color")) };
    }
}
