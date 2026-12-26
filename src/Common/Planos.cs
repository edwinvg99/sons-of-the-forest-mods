// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// Construcciones nuevas en el libro de planos. Cada una es copia de una del juego, con otra forma: así el juego la guarda, la conecta y la muestra a los demás.
using System;
using System.Collections.Generic;
using System.Linq;
using Construction;
using RedLoader;
using Sons.Crafting.Structures;
using Sons.Electricity;
using SonsSdk;
using SonsSdk.Building;
using UnityEngine;
namespace Comun;

internal static class Planos
{
    internal const int Mesa = 48, Lampara = 85, Palo = 392, Tabla = 395, Piedra = 640, Cuerda = 403, Tela = 415, Circuito = 416, Cable = 418, Cinta = 419, Lona = 504;
    internal static readonly List<StructureRecipe> Lista = new();
    private static Transform _molde;
    private static string _pre, _titulo;
    private static bool _pagina;
    private static Func<string> _nombreHoja;
    private static readonly List<Texture2D> _fotos = new();

    /// <summary>Al entrar a la partida, antes de que se cargue lo construido.</summary>
    internal static void Entrar(string prefijo, Func<string> hoja, Action hacer)
    {
        _pre = prefijo;
        _titulo = prefijo.ToUpperInvariant() + "_HOJA";
        _nombreHoja = hoja;
        if (_molde == null)
        {
            var g = new GameObject(prefijo + "Obras");
            g.SetActive(false);
            UnityEngine.Object.DontDestroyOnLoad(g);
            g.hideFlags = HideFlags.HideAndDontSave;
            _molde = g.transform;
        }
        if (Lista.Count == 0)
            hacer();
        foreach (var r in Lista)
            CustomBlueprintManager.AddRecipeToDatabase(r);
        if (!_pagina && Lista.Count > 0)
        {
            _pagina = true;
            Pagina();
        }
        else
            Textos();
    }

    internal static void Fuera()
    {
        if (Lista.Count == 0)
            return;
        try
        {
            if (Endnight.Types.SingletonBehaviour<StructureCraftingSystem>.TryGetInstance(out var s))
                foreach (var r in Lista)
                    s._recipeDatabase._recipes.Remove(r);
        }
        catch (Exception ex)
        {
            RLog.Warning($"[{_pre}] quitar planos: {ex.Message}");
        }
    }

    internal static void Agregar(StructureRecipe r, Texture2D foto = null)
    {
        Lista.Add(r);
        _fotos.Add(foto);
    }

    // ---------- piezas ----------
    internal static StructureRecipe Copiar(int id, int de, string clave, string nombre, out Transform nodo, out Transform hecho)
    {
        var b = ConstructionTools.GetRecipe(de);
        var r = UnityEngine.Object.Instantiate(b);
        r.name = _pre + "_" + clave;
        r.hideFlags = Modelos.Queda;
        r._id = id;
        r._boltPrefabId = id - 1;
        r._displayName = nombre;
        r._isDiscovered = r._isDiscoveredInCreative = true;
        r._category = StructureRecipe.CategoryType.Utility;
        r._recipePageId = 0;
        r._alignToSurface = false;
        r._recipeImage = null;
        r._initialPlacementRotationOffset = new Vector3(0, 180, 0);
        nodo = UnityEngine.Object.Instantiate(b._structureNodePrefab, _molde).transform;
        hecho = UnityEngine.Object.Instantiate(b._builtPrefab, _molde).transform;
        nodo.name = $"{_pre}_{clave}_obra";
        hecho.name = _pre + "_" + clave;
        nodo.localPosition = hecho.localPosition = Vector3.zero;
        r._structureNodePrefab = nodo.gameObject;
        r._builtPrefab = hecho.gameObject;
        nodo.GetComponent<StructureCraftingNode>()._recipe = r;
        var tor = hecho.GetComponent<ScrewStructure>();
        if (tor != null)
            tor._recipe = r;
        foreach (var (t, k) in new[] { (nodo, id - 1), (hecho, id) })
        {
            var e = t.GetComponent<BoltEntity>();
            e._prefabId = k;
            SonsSdk.Networking.EntityManager.RegisterPrefab(e, null);
        }
        return r;
    }

    /// <summary>La base de lo eléctrico: una copia de la lámpara sin la lámpara. Queda el sitio del cable, y el juego la conecta, la guarda y la comparte. Si «da», es una fuente en vez de un gasto.</summary>
    internal static StructureRecipe Electrico(int id, string clave, string nombre, float gasta, bool da, out Transform nodo, out Transform hecho, out Transform ver, out GameObject cable)
    {
        var r = Copiar(id, Lampara, clave, nombre, out nodo, out hecho);
        var ing = nodo.Find("Ingredients");
        var ca = ing.GetComponentsInChildren<StructureCraftingNodeIngredient>(true).First(x => x._itemId == Cable).transform;
        ca.SetParent(nodo, true);
        Borrar(ing);
        ca.SetParent(ing, true);
        cable = ca.gameObject;
        ver = hecho.Find("Renderables");
        var lod = ver.GetComponent<LODGroup>();
        if (lod != null)
            UnityEngine.Object.DestroyImmediate(lod);
        Borrar(ver);
        UnityEngine.Object.DestroyImmediate(hecho.GetComponent<ElectricLight>());
        var ap = hecho.gameObject.AddComponent<ElectricDevice>();
        ap._powerDrain = gasta;
        ap._isOn = true;
        var pieza = hecho.GetComponent<ElectricDeviceScrewStructure>();
        pieza._device = ap;
        pieza._recipe = r;
        var w = hecho.GetComponent<Wire>();
        w._connectedDevices.Clear();
        w._connectedDevices.Add(ap);
        if (da)
        {
            var g = hecho.gameObject.AddComponent<PowerGenerator>();
            g._maximumPowerOutput = 0;
            g._currentPowerOutput = 0;
            w._connectedPowerSources.Clear();
            w._connectedPowerSources.Add(g);
        }
        var off = hecho.GetComponent<ElectricDevicePoweredOff>();
        if (off != null)
        {
            off._electricDevice = ap;
            off._materialSwapData = Array.Empty<ElectricDevicePoweredOff.MaterialSwapData>();
            off._poweredOnObjects = Array.Empty<GameObject>();
        }
        var sw = hecho.Find("DeviceSwitch");
        if (sw != null)
            sw.gameObject.SetActive(false);
        return r;
    }

    internal static void Borrar(Transform t)
    {
        for (int i = t.childCount - 1; i >= 0; i--)
            UnityEngine.Object.DestroyImmediate(t.GetChild(i).gameObject);
    }

    internal static void Pide(StructureRecipe r, Transform nodo, params (int Item, GameObject[] Piezas)[] que)
    {
        var n = nodo.GetComponent<StructureCraftingNode>();
        n._craftingIngredientLinks.Clear();
        r._ingredients = new();
        foreach (var (item, piezas) in que)
        {
            var l = new Il2CppSystem.Collections.Generic.List<StructureCraftingNodeIngredient>();
            foreach (var g in piezas)
            {
                foreach (var x in g.GetComponentsInChildren<Renderer>(true))
                    if (x.GetComponent<StructureGhostSwapper>() == null)
                        x.gameObject.AddComponent<StructureGhostSwapper>();
                var i = g.GetComponent<StructureCraftingNodeIngredient>();
                if (i == null)
                {
                    i = g.AddComponent<StructureCraftingNodeIngredient>();
                    i.OnValidate();
                }
                i._itemId = item;
                i._requiresAllPreviousIngredients = false;
                l.Add(i);
            }
            n._craftingIngredientLinks.Add(new StructureCraftingNode.CraftingIngredientLink { Ingredient = new StructureCraftingRecipeIngredient { ItemId = item, Count = piezas.Length }, _ingredients = l });
            r._ingredients.Add(new StructureCraftingRecipeIngredient { ItemId = item, Count = piezas.Length });
        }
    }

    internal static void Medida(Transform nodo, Transform hecho, Vector3 t)
    {
        var centro = new Vector3(0, t.y / 2, 0);
        var caja = nodo.GetComponent<BoxCollider>();
        caja.center = centro;
        caja.size = t + new Vector3(.05f, .1f, .05f);
        var ui = nodo.Find("StructureInteractionObjects/UiLocator");
        if (ui != null)
            ui.localPosition = new Vector3(0, t.y * .7f, 0);
        int k = 0;
        foreach (var g in nodo.GetComponentsInChildren<Transform>(true).Where(x => x.name.StartsWith("GroundAnchor")))
        {
            g.localPosition = new Vector3((k & 1) == 0 ? t.x * .4f : -t.x * .4f, .08f, (k & 2) == 0 ? t.z * .4f : -t.z * .4f);
            k++;
        }
        var c0 = hecho.GetComponent<BoxCollider>();
        if (c0 != null)
        {
            c0.center = centro;
            c0.size = t;
        }
        var col = hecho.Find("Collision");
        var b0 = col != null ? col.GetComponent<BoxCollider>() : null;
        if (b0 != null)
        {
            col.localPosition = Vector3.zero;
            col.localRotation = Quaternion.identity;
            col.localScale = Vector3.one;
            b0.center = centro;
            b0.size = t;
        }
    }

    // ---------- el libro ----------
    // Varios mods pueden agregar hojas: cada uno pone las suyas después de las de los demás y ninguno guarda en qué número quedaron.
    private static Sons.Weapon.BlueprintBookController Molde =>
        ItemTools.GetHeldPrefab(552).GetComponent<Sons.Weapon.BlueprintBookController>();

    private static void Pagina()
    {
        Textos();
        var libro = Molde;
        var h = libro._pages._pages;
        int en = h.Count;
        for (int i = 0; i < h.Count; i++)
            if (h[i]._pageTitleLocalizationId == "BLUEPRINT_PAGE_UTILITY")
                en = i + 1;
        while (en < h.Count && !(h[en]._pageTitleLocalizationId ?? "").StartsWith("BLUEPRINT_PAGE"))
            en++;
        int n = (Lista.Count + 1) / 2;
        bool alFinal = en == h.Count;
        for (int i = 0; i < n; i++)
            h.Insert(en + i, new Sons.Crafting.BlueprintBookPageData { _topRecipe = Lista[2 * i], _bottomRecipe = 2 * i + 1 < Lista.Count ? Lista[2 * i + 1] : null, _pageTitleLocalizationId = _titulo, _pageImage = _fotos[2 * i] ?? Modelos.Tex("hoja" + (i + 1), false) });
        if (!alFinal)
        {
            var ini = libro._categoryStartingPage;
            for (int i = 0; i < ini.Count; i++)
                if (ini[i] >= en)
                    ini[i] += n;
            var l = libro._tabs;
            for (int i = 0; i < l.Count; i++)
                if (l[i] != null && l[i].GetTabPageIndex() >= en)
                    l[i].OverrideTabPageIndex(l[i].GetTabPageIndex() + n);
        }
        var m = new HarmonyLib.HarmonyMethod(typeof(Planos), nameof(AlSacarLibro)) { priority = HarmonyLib.Priority.Last };
        new HarmonyLib.Harmony(_pre + ".libro").Patch(HarmonyLib.AccessTools.Method(typeof(Sons.Weapon.BlueprintBookController), nameof(Sons.Weapon.BlueprintBookController.Initialize)), prefix: m);
    }

    /// <summary>El juego apunta por número de hoja qué dibujos lleva cada hoja de notas. Con hojas nuevas antes, esos números quedan viejos: apagaban los nombres de otras hojas y las notas salían vacías.</summary>
    private static void Notas(Sons.Weapon.BlueprintBookController libro)
    {
        var o = libro._pageObjectsList;
        var h = libro._pages._pages;
        if (o == null || o.Count == 0)
            return;
        int va = -1, son = 0, esta = int.MaxValue;
        for (int i = 0; i < h.Count; i++)
            if (h[i]._pageTitleLocalizationId == "BLUEPRINT_PAGE_NOTES")
            {
                if (va < 0)
                    va = i;
                son++;
            }
        for (int i = 0; i < o.Count; i++)
            esta = Math.Min(esta, o[i]._pageIndex);
        if (va < 0 || son != o.Count || esta == va)
            return;
        for (int i = 0; i < o.Count; i++)
            o[i]._pageIndex += va - esta;
    }

    /// <summary>La lengüeta de cada hoja nueva. Se le hace a toda hoja que no tenga, sea del mod que sea.</summary>
    private static void AlSacarLibro(Sons.Weapon.BlueprintBookController __instance)
    {
        try
        {
            Notas(__instance);
            var l = __instance._tabs;
            var h = __instance._pages._pages;
            if (l == null)
                return;
            for (int p = 1; p < h.Count; p++)
            {
                if ((h[p]._pageTitleLocalizationId ?? "").StartsWith("BLUEPRINT_PAGE"))
                    continue;
                int donde = -1;
                bool ya = false;
                for (int i = 0; i < l.Count; i++)
                {
                    if (l[i] == null)
                        continue;
                    int q = l[i].GetTabPageIndex();
                    if (q == p)
                        ya = true;
                    if (q == p - 1)
                        donde = i;
                }
                if (ya || donde < 0)
                    continue;
                var otra = l[donde];
                var raiz = otra._rootTab;
                var de = otra.transform.Find("AnimRoot");
                if (raiz == null || de == null)
                    continue;
                var g = UnityEngine.Object.Instantiate(otra.gameObject, de);
                g.name = "Tab_" + _pre;
                g.transform.localPosition = otra.transform.localPosition;
                g.transform.localRotation = otra.transform.localRotation;
                g.transform.localScale = otra.transform.localScale;
                var n = g.GetComponent<Sons.Crafting.HeldBookInteraction>();
                n._rootTab = raiz;
                n.OverrideTabPageIndex(p);
                l.Insert(donde + 1, n);
                var x = g.GetComponentInChildren<TMPro.TextMeshProUGUI>(true);
                if (x != null)
                    x.text = (p - raiz.GetTabPageIndex() + 1).ToString();
            }
        }
        catch (Exception ex) { RLog.Warning($"[{_pre}] libro: {ex}"); }
    }

    private static void Textos()
    {
        foreach (var t in new[] { LocalizationTools.ItemsTable, LocalizationTools.BlueprintBookTable })
        {
            if (t == null)
                continue;
            foreach (var r in Lista)
            {
                r._localizationId = $"{_pre.ToUpperInvariant()}_PLANO_{r._id}";
                t.AddEntry(r._localizationId, r._displayName);
            }
            t.AddEntry(_titulo, _nombreHoja());
        }
    }
}
