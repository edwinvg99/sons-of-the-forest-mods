// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// La arepa: se arma con dos mazorcas en la mochila, se asa en cualquier fogata del juego y se come. Usa el mismo sistema de la carne: cruda, asada, quemada o dañada.
using System;
using System.Collections.Generic;
using System.Linq;
using RedLoader;
using Sons.Gameplay;
using Sons.Gameplay.Cooking;
using Sons.Gameplay.GrabBag;
using Sons.Inventory;
using Sons.Items.Core;
using SonsSdk;
using TheForest.Utils;
using UnityEngine;
using static Comun.Idioma;
using Estado = Sons.Items.Core.PerishableItemData.State;
namespace Agricultura;

internal static class Arepa
{
    internal const int Id = 21703, Tope = 7, Carne = 433;
    private const int IdReceta = 217030001;
    internal static ItemData Datos;
    private static GameObject _guardado;
    private static CookingRecipe _asar;
    private static IntPtr _puesta;
    private static readonly Dictionary<Estado, Material> _mat = new();
    internal static Material Cruda => _mat[Estado.Raw];

    /// <summary>El aspecto que le toca a una pieza según su estado. Si aún no tiene estado, null.</summary>
    internal static Material Aspecto(ItemInstance i) =>
        i != null
        && i.TryGetModule(out PerishableItemInstanceModule m)
        && _mat.TryGetValue(m._currentState, out var x)
        ? x
        : null;

    private static StatEffect E(StatEffect.Types t, float n) => Sazon.E(t, n);

    private static PerishableItemData.StateData Est(Estado s, Estado sigue, float dias, params StatEffect[] ef)
    {
        var l = new Il2CppSystem.Collections.Generic.List<StatEffect>();
        foreach (var e in ef)
            l.Add(e);
        return new() { State = s, NextState = sigue, DurationGameDays = dias, StatEffects = l, Material = _mat[s], MaterialIndex = 0 };
    }

    private static void Registrar()
    {
        if (Datos == null)
        {
            Dibujo.Cargar();
            _guardado = new GameObject("AgriculturaComida");
            _guardado.SetActive(false);
            UnityEngine.Object.DontDestroyOnLoad(_guardado);
            _guardado.hideFlags = HideFlags.HideAndDontSave;
            _mat[Estado.Raw] = Dibujo.Comida("arepa_cruda", Color.white, .22f);
            _mat[Estado.Cooked] = Dibujo.Comida("arepa_asada", Color.white, .30f);
            _mat[Estado.Dried] = _mat[Estado.Cooked];
            _mat[Estado.Burnt] = Dibujo.Comida("arepa_asada", new Color(.36f, .22f, .13f), .12f);
            _mat[Estado.Burnt].name = "Agro_arepa_quemada";
            _mat[Estado.Rotten] = Dibujo.Comida("arepa_danada", Color.white, .15f);
            var c = ItemDatabaseManager.ItemById(Carne);
            Datos = UnityEngine.Object.Instantiate(c);
            Datos.name = Datos._name = Datos._editorName = "Arepa";
            Datos.hideFlags = HideFlags.DontUnloadUnusedAsset;
            Datos._id = Id;
            Datos._maxAmount = Tope;
            Datos._hasFirstLook = false;
            Datos._aliases = new();
            Datos._tags = new();
            Accesos.Permisos(Datos);
            Datos._usedStatEffect = new[] { E(StatEffect.Types.Fullness, 40), E(StatEffect.Types.Stamina, 40), E(StatEffect.Types.Rest, 40), E(StatEffect.Types.Health, 10) };
            var p = UnityEngine.Object.Instantiate(c._perishableData);
            p.name = "ArepaPerishable";
            p.hideFlags = HideFlags.DontUnloadUnusedAsset;
            var l = new Il2CppSystem.Collections.Generic.List<PerishableItemData.StateData>();
            l.Add(Est(Estado.Raw, Estado.Rotten, 3, E(StatEffect.Types.Fullness, 30), E(StatEffect.Types.Stamina, 20), E(StatEffect.Types.Rest, 20)));
            l.Add(Est(Estado.Cooked, Estado.Rotten, 3, E(StatEffect.Types.Fullness, 40), E(StatEffect.Types.Stamina, 40), E(StatEffect.Types.Rest, 40), E(StatEffect.Types.Health, 10)));
            l.Add(Est(Estado.Dried, Estado.None, 0, E(StatEffect.Types.Fullness, 40), E(StatEffect.Types.Stamina, 30), E(StatEffect.Types.Rest, 30), E(StatEffect.Types.Hydration, -5)));
            l.Add(Est(Estado.Burnt, Estado.None, 0, E(StatEffect.Types.Fullness, 15), E(StatEffect.Types.Hydration, -10)));
            l.Add(Est(Estado.Rotten, Estado.None, 0, E(StatEffect.Types.Fullness, 5), E(StatEffect.Types.Sickness, 15)));
            p.StatesData = l;
            p.ItemId = Id;
            Datos._perishableData = p;
            var u = Datos._uiData;
            u._itemId = Id;
            u._title = T("Arepa", "Arepa");
            u._titlePlural = T("Arepas", "Arepas");
            u._translationKey = "AREPA_AGRO";
            u._description = T("Se come así. Asada en la fogata llena más y da el doble de energía.", "Eat it as is. Grilled on a fire, it fills more and gives twice the energy.");
            Dibujo.Iconos(u, "icono_arepa");
            Datos._heldPrefab = Copia(c._heldPrefab.gameObject, _guardado.transform, 1.6f).transform;
            Datos._pickupPrefab = Copia(c._pickupPrefab.gameObject, _guardado.transform, 1.15f).transform;
            Datos._propPrefab = null;
            var k = Datos._pickupPrefab.GetComponent<PickUp>();
            k._itemId = Id;
            Dibujo.Letreros(Datos._pickupPrefab, u);
            foreach (var x in Datos._pickupPrefab.GetComponents<Component>())
                if (x != null && x.GetIl2CppType().Name == "MeatStimuli")
                    UnityEngine.Object.DestroyImmediate(x);    // el olor a carne que atrae animales
            var h = Datos._heldPrefab.GetComponent<TheForest.Items.Inventory.HeldItemIdentifier>();
            if (h != null)
                h._itemId = Id;
            Red.Suelto(Datos._pickupPrefab, Id);
        }
        if (!ItemTools.IsItemRegistered(Id))
        {
            ItemTools.RegisterItem(Datos, true);
            Objetos.Plural(Datos, "Arepas");
        }
    }

    /// <summary>Copia de una pieza de la carne, con el número y la forma de la arepa.</summary>
    private static GameObject Copia(GameObject g, Transform padre, float escala)
    {
        var c = UnityEngine.Object.Instantiate(g, padre);
        c.name = "Arepa_" + g.name;
        foreach (var r in c.GetComponentsInChildren<ItemRenderable>(true))
        {
            r._itemId = Id;
            if (escala > 0)
                r.transform.localScale = Vector3.one * escala;
            if (r.GetComponent<ComidaVista>() == null)
                r.gameObject.AddComponent<ComidaVista>();
        }
        foreach (var l in c.GetComponentsInChildren<ItemLocatorTag>(true))
        {
            l._itemId = Id;
            l._name = "Arepa";
        }
        return c;
    }

    /// <summary>Dos montones de arepas acostadas. La animación del juego mueve e inclina el puesto de cada pieza, así que se compensa por dentro, en lo que se ve.</summary>
    private static void Montones(Transform g, IEnumerable<Transform> puestos)
    {
        int i = 0;
        foreach (var p in puestos)
        {
            var t = p.GetComponentInChildren<ItemRenderable>(true).transform;
            t.SetPositionAndRotation(g.TransformPoint(new Vector3(i % 2 == 0 ? -.060f : .060f, .004f + .0245f * (i / 2), i / 2 % 2 == 0 ? .004f : -.004f)), g.rotation * Quaternion.Euler(0, i * 67f, 0));
            i++;
        }
    }

    /// <summary>En cada partida, antes de cargarla, después de los demás objetos.</summary>
    internal static void EnElMundo()
    {
        if (LocalPlayer.Transform == null || _puesta == LocalPlayer.Transform.Pointer)
            return;
        _puesta = LocalPlayer.Transform.Pointer;
        Registrar();
        var inv = LocalPlayer.Inventory;
        var g = ItemTools.GetInventoryLayoutItemGroup(Carne);
        var m = Copia(g.gameObject, _guardado.transform, 0).GetComponent<InventoryLayoutItemGroup>();
        m._itemId = Id;
        m._itemData = Datos;
        m._startDisabled = false;
        Montones(m.transform, m._layoutItems.ToArray().Select(x => x.transform));
        m.gameObject.SetActive(true);
        m.transform.SetParent(g.transform.parent, false);
        var ip = inv.InventoryProps;
        for (int i = 0, n = ip._propDefinitions.Count; i < n; i++)
            if (ip._propDefinitions[i]._itemId == Carne)
            {
                ip._propDefinitions.Add(new Sons.Player.InventoryProps.PropDefinition { _heldLocator = ip._propDefinitions[i]._heldLocator, _itemId = Id });
                break;
            }
        // en la mesa: dos mazorcas dan una arepa
        var b = GameState.CraftingSystem._recipeDatabase._recipes;
        bool ya = false;
        for (int i = 0; i < b.Count; i++)
        {
            var q = b[i]._resultingItems;
            if (q != null && q.Count > 0 && q[0].Id == Id)
                ya = true;
        }
        if (!ya)
            new ItemTools.RecipeBuilder().AddIngredient(Objetos.Maiz, 2).AddResult(Id).Animation(ItemTools.CraftAnimations.HerbMix).BuildAndAdd();
        var masa = new GameObject("Arepa");
        masa.AddComponent<MeshFilter>().sharedMesh = Dibujo.Malla("arepa");
        masa.AddComponent<MeshRenderer>().sharedMaterial = Cruda;
        new ItemTools.ItemBuilder(masa, Datos).AddCraftingResultItem();
        UnityEngine.Object.Destroy(masa);
        Objetos.AlCentro(Id);
        EnElFuego();
        RLog.Msg($"[Agro] arepa puesta; receta {(ya ? "ya estaba" : "nueva")}; manta {Azada.Casilla(Id, .25f, .13f)}");
    }

    /// <summary>La receta de cocción, que comparten todas las fogatas, y el puesto en la bolsa que se abre junto al fuego.</summary>
    private static void EnElFuego()
    {
        var db = LocalPlayer.Vitals._cookingRecipeDatabase;
        if (_asar == null)
        {
            CookingRecipe c = null;
            for (int i = 0; i < db._recipes.Count; i++)
                if (db._recipes[i].name == "GrilledMeatRecipe")
                    c = db._recipes[i];
            if (c == null)
                throw new Exception("no encuentro la receta de la carne asada");
            _asar = UnityEngine.Object.Instantiate(c);
            _asar.name = "GrilledArepaRecipe";
            _asar.hideFlags = HideFlags.DontUnloadUnusedAsset;
            _asar._hashId = IdReceta;
            _asar._icon = Datos._uiData._icon;
            _asar._burnTimeGameMinutes = 15;
            var l = new Il2CppSystem.Collections.Generic.List<CookingRecipe.CookingIngredient>();
            l.Add(new CookingRecipe.CookingIngredient { ItemId = Id, Count = 1 });
            _asar._ingredients = l;
        }
        if (db.FindRecipeById(IdReceta) == null) db._recipes.Add(_asar);
        if (_parche)
            return;
        _parche = true;
        new HarmonyLib.Harmony("agricultura.bolsa").Patch(HarmonyLib.AccessTools.Method(typeof(GrabBagController), nameof(GrabBagController.Initialize)), prefix: new HarmonyLib.HarmonyMethod(typeof(Arepa), nameof(AlAbrirBolsa)));
        new HarmonyLib.Harmony("agricultura.brillo").Patch(HarmonyLib.AccessTools.Method(typeof(InventoryLayoutItem), nameof(InventoryLayoutItem.SheenRenderable)), prefix: new HarmonyLib.HarmonyMethod(typeof(Arepa), nameof(AlBrillar)));
        new HarmonyLib.Harmony("agricultura.fuego").Patch(HarmonyLib.AccessTools.Method(typeof(CookingSurfaceHookPoint), nameof(CookingSurfaceHookPoint.Initialize)), prefix: new HarmonyLib.HarmonyMethod(typeof(Arepa), nameof(AlPonerEnElFuego)));
    }

    private static bool _parche;

    /// <summary>Cada puesto de una fogata tiene una tabla con el sitio de cada comida. Sin esto la arepa caería al centro de las brasas, donde no se ve ni se puede recoger.</summary>
    public static void AlPonerEnElFuego(CookingSurfaceHookPoint __instance, ItemInstance itemInstance)
    {
        try
        {
            if (itemInstance == null || itemInstance._itemID != Id)
                return;
            var d = __instance._itemAnchorLocalOffsetData;
            if (d == null)
                return;
            ItemAnchorLocalOffsetData.ItemAnchorLocalOffsetDataElement carne = null;
            foreach (var x in d._anchorOffsets)
            {
                if (x._itemId == Id)
                    return;
                if (x._itemId == Carne)
                    carne = x;
            }
            if (carne == null)
                return;
            var afuera = new Vector3(carne._position.x, 0, carne._position.z);
            var n = new ItemAnchorLocalOffsetData.ItemAnchorLocalOffsetDataElement();
            if (afuera.magnitude < .06f)
                n.Set(Id, carne._position, Quaternion.identity, Vector3.one);    // una parrilla: acostada
            else
            {
                afuera.Normalize();
                n.Set(Id, afuera * Lejos + Vector3.up * Alto, Quaternion.FromToRotation(Vector3.up, Quaternion.AngleAxis(Recostada, Vector3.Cross(Vector3.up, afuera)) * Vector3.up), Vector3.one);
            }    // recostada contra los palos, mirando hacia afuera
            d._anchorOffsets.Add(n);
        }
        catch (Exception ex) { RLog.Error("[Agro] arepa en el fuego: " + ex); }
    }

    private const float Lejos = .17f, Alto = .10f, Recostada = 58;

    /// <summary>El juego crea la bolsa cada vez que se saca; ahí se le agrega el puesto de la arepa. No se toca el molde, que comparten todas las partidas.</summary>
    public static void AlAbrirBolsa(GrabBagController __instance)
    {
        try
        {
            if (_puesta != IntPtr.Zero)
                EnLaBolsa(__instance);
        }
        catch (Exception ex)
        {
            RLog.Error("[Agro] bolsa del fuego: " + ex);
        }
    }

    private static void EnLaBolsa(GrabBagController b)
    {
        foreach (var x in b._categoryGroups)
            foreach (var y in x._layoutItemGroups)
                if (y != null && y._itemId == Id)
                    return;
        foreach (var x in b._categoryGroups) if (x._categoryType == GrabBagCategory.Cooking)
        {
            GrabBagLayoutItemGroup carne = null;
            foreach (var y in x._layoutItemGroups)
            {
                if (y == null)
                    continue;
                if (y._itemId == Id)
                    return;
                if (y._itemId == Carne)
                    carne = y;
            }
            if (carne == null)
                return;
            var g = Copia(carne.gameObject, carne.transform.parent, 0);
            var n = g.GetComponent<GrabBagLayoutItemGroup>();
            n._itemId = Id;
            n._itemData = Datos;
            g.transform.localPosition = SitioBolsa;
            Montones(g.transform, n._layoutItems.ToArray().Select(z => z.transform));
            x._layoutItemGroups.Add(n);
            return;
        }
    }

    internal static Vector3 SitioBolsa = new(.11f, 0, -.50f);

    /// <summary>Al salir de la partida se quita todo lo que el juego comparte entre mundos, para no dejar rastro en otra partida.</summary>
    /// <summary>El brillo con que la mochila resalta lo que se puede combinar vuelve metálica la pieza: con los materiales de aquí, la arepa reflejaba el pasto y se veía verde.</summary>
    public static bool AlBrillar(InventoryLayoutItem __instance)
    {
        try
        {
            var i = __instance.ItemInstance;
            return i == null || i._itemID < Azada.Id || i._itemID > Objetos.Ultimo;
        }
        catch
        {
            return true;
        }
    }

    internal static void Olvidar()
    {
        try
        {
            _puesta = IntPtr.Zero;
            if (_asar != null)
                foreach (var db in Resources.FindObjectsOfTypeAll<CookingRecipeDatabase>())
                    db._recipes.Remove(_asar);
        }
        catch (Exception ex) { RLog.Warning("[Agro] arepa, al salir: " + ex.Message); }
    }
}
