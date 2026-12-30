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
    private static Func<int, string> _tema;
    private static Func<(string, string)[]> _temas;
    private static readonly List<Texture2D> _fotos = new();

    /// <summary>Al entrar a la partida, antes de que se cargue lo construido.</summary>
    internal static void Entrar(string prefijo, Func<string> hoja, Action hacer, Func<int, string> tema = null, Func<(string, string)[]> temas = null)
    {
        _pre = prefijo;
        _titulo = Libro.Clave(prefijo);
        _nombreHoja = hoja;
        _tema = tema;
        _temas = temas;
        if (_molde == null)
        {
            var g = new GameObject(prefijo + "Obras");
            g.SetActive(false);
            UnityEngine.Object.DontDestroyOnLoad(g);
            g.hideFlags = HideFlags.HideAndDontSave;
            _molde = g.transform;
        }
        if (Lista.Count == 0)
        {
            Idioma.Apunta = true;
            hacer();
            Idioma.Apunta = false;
        }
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

    /// <summary>«para» dice en una frase corta (hasta unas 110 letras) para qué sirve: sale en la hoja, debajo del dibujo.</summary>
    internal static void Agregar(StructureRecipe r, Func<string> para, Texture2D foto = null)
    {
        Lista.Add(r);
        Mover.Poner(r);
        _fotos.Add(foto);
        Libro.Dice(r._id, para);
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
    /// <summary>Hojas que van al final y no son construcciones: lo que se fabrica en la manta.</summary>
    internal static Func<List<(StructureRecipe R, Texture2D Foto)>> Aparte;
    private static List<(StructureRecipe R, Texture2D Foto)> _aparte = new();
    internal static int Hojas =>
    (Lista.Count + 1) / 2;

    private static void Pagina()
    {
        if (Aparte != null)
            _aparte = Aparte();
        Textos();
        var l = new List<(StructureRecipe, StructureRecipe, Texture2D)>();
        int van = Lista.Count;
        for (int i = 0; i < van; i += 2)
            l.Add((Lista[i], i + 1 < van ? Lista[i + 1] : null, _fotos[i] ?? Modelos.Tex("hoja" + (i / 2 + 1), false)));
        foreach (var (r, f) in _aparte) l.Add((r, null, f));
        Libro.Poner(_pre, l, Textos, _tema);
    }

    private static void Textos()
    {
        foreach (var t in new[] { LocalizationTools.ItemsTable, LocalizationTools.BlueprintBookTable })
        {
            if (t == null)
                continue;
            foreach (var r in Lista.Concat(_aparte.Select(x => x.R)))
            {
                r._localizationId = $"{_pre.ToUpperInvariant()}_PLANO_{r._id}";
                t.AddEntry(r._localizationId, Idioma.Pasa(r._displayName));
            }
            t.AddEntry(_titulo, _nombreHoja());
            if (_temas != null)
                foreach (var (k, n) in _temas()) if (k != "")
                    t.AddEntry(_titulo + k, n);
        }
    }
}
