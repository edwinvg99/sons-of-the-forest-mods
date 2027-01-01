// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// Todo lo que el huerto agrega a la mochila, menos la azada y la arepa: frutas, caña, panela, la bolsa de cultivo y la regadera.
// Cada objeto es una copia de uno del juego que ya se comporta como hace falta (una hierba que se come, una cantimplora que guarda agua), con otra forma.
// Casi todos los modelos son de otros autores, con licencia CC BY 4.0: ver modelos/CREDITOS.txt.
using System;
using System.Collections.Generic;
using System.Linq;
using RedLoader;
using Sons.Crafting;
using Sons.Gameplay;
using Sons.Gameplay.GrabBag;
using Sons.Inventory;
using Sons.Items.Core;
using SonsSdk;
using TheForest.Utils;
using UnityEngine;
using static Comun.Idioma;
using Tipo = Sons.Items.Core.StatEffect.Types;
using Come = Sons.Items.Core.ItemData.ConsumeAnimationType;
namespace Agricultura;

internal sealed class Objeto
{
    internal int Id, Base = 454, Tope = 40;
    internal string Clave, Es, En, EsP, EnP, DeEs, DeEn, Malla, Monton;
    internal float Liso = .3f, Ancho, Fondo, Suelo = 1f, Mano = 1f;
    internal Vector3 ManoP, ManoR;
    /// <summary>Lo que da al comerlo crudo. Sin nada, no se come.</summary>
    internal (Tipo T, float N)[] Da;
    internal Come Anima = Come.Berry;
    internal bool SeCombina, EnElFuego;
    internal Material Mat;
    internal ItemData Datos;
    /// <summary>Solo en las latas: cuál es, lo que da su receta, y de qué objeto del juego se copia la pieza que se lleva en la mano.</summary>
    internal Lata Lata;
    internal StatEffect[] Efectos;
    internal int DeMano;
}
internal static class Objetos
{
    internal const int Ultimo = 21749, Maiz = 21702, Bolsa = 21704, Regadera = 21705, Panela = 21706, Papa = 21707, Tomate = 21708, Ahuyama = 21709, Cana = 21710, Frijol = 21711, Zanahoria = 21712, Aji = 21713, Cebolla = 21714, Medidor = 21715, Rociador = 21716, Seca = 21717;
    internal static readonly Objeto[] Lista = {
        new() { Id = Maiz, Clave = "mazorca", Malla = "choclo", Es = "Mazorca de maíz", EsP = "Mazorcas de maíz", En = "Corn cob", EnP = "Corn cobs", DeEs = "Con dos se arma una arepa, o se cocinan en la olla con agua.", DeEn = "Two make an arepa, or boil them in the pot.", Liso = .42f, Ancho = .12f, Fondo = .26f, Da = new[] { (Tipo.Fullness, 20f), (Tipo.Hydration, 5f), (Tipo.Stamina, 10f), (Tipo.Rest, 10f) }, SeCombina = true, EnElFuego = true },
        new() { Id = Papa, Clave = "papa", Malla = "papa", Monton = "papa_monton", Es = "Papa", EsP = "Papas", En = "Potato", EnP = "Potatoes", DeEs = "Se come así sola. Dos en la olla con agua llenan mucho más.", DeEn = "Eat it as is. Two in the pot with water fill much more.", Liso = .28f, Ancho = .19f, Fondo = .16f, Da = new[] { (Tipo.Fullness, 25f), (Tipo.Stamina, 10f), (Tipo.Rest, 10f) }, EnElFuego = true },
        new() { Id = Tomate, Clave = "tomate", Malla = "tomate", Monton = "tomate_monton", Es = "Tomate", EsP = "Tomates", En = "Tomato", EnP = "Tomatoes", DeEs = "Se come crudo o en sopa.", DeEn = "Eat it raw or in a soup.", Liso = .58f, Ancho = .17f, Fondo = .16f, Da = new[] { (Tipo.Fullness, 15f), (Tipo.Hydration, 20f) }, EnElFuego = true },
        new() { Id = Ahuyama, Clave = "ahuyama", Malla = "ahuyama", Es = "Ahuyama", EsP = "Ahuyamas", En = "Pumpkin", EnP = "Pumpkins", DeEs = "Se come así sola, o una en la olla da una crema que llena mucho.", DeEn = "Eat it as is, or boil one into a very filling cream soup.", Liso = .42f, Tope = 15, Ancho = .19f, Fondo = .19f, Da = new[] { (Tipo.Fullness, 35f), (Tipo.Hydration, 10f) }, EnElFuego = true },
        new() { Id = Cana, Clave = "cana", Malla = "cana", Es = "Caña de azúcar", EsP = "Cañas de azúcar", En = "Sugarcane", EnP = "Sugarcanes", DeEs = "Se chupa, se hierve en la olla, o con tres se hace panela.", DeEn = "Chew it, boil it in the pot, or make panela with three.", Liso = .38f, Ancho = .12f, Fondo = .33f, Da = new[] { (Tipo.Hydration, 20f), (Tipo.Stamina, 30f), (Tipo.Rest, 30f) }, SeCombina = true, EnElFuego = true },
        new() { Id = Frijol, Clave = "frijol", Malla = "frijol", Es = "Fríjol", EsP = "Fríjoles", En = "Beans", EnP = "Beans", DeEs = "Se come así solo. En la olla llena más: solo, con cebolla o con carne.", DeEn = "Eat them as is. The pot makes them more filling: alone, with onion or with meat.", Liso = .30f, Ancho = .16f, Fondo = .20f, Da = new[] { (Tipo.Fullness, 20f), (Tipo.Stamina, 10f), (Tipo.Rest, 10f) }, EnElFuego = true },
        new() { Id = Zanahoria, Clave = "zanahoria", Malla = "zanahoria", Monton = "zanahoria_monton", Es = "Zanahoria", EsP = "Zanahorias", En = "Carrot", EnP = "Carrots", DeEs = "Se come cruda o en la olla.", DeEn = "Eat it raw or cook it in the pot.", Liso = .34f, Ancho = .16f, Fondo = .21f, Da = new[] { (Tipo.Fullness, 18f), (Tipo.Hydration, 10f), (Tipo.Stamina, 10f), (Tipo.Rest, 10f) }, EnElFuego = true },
        new() { Id = Aji, Clave = "aji", Malla = "aji", Es = "Ají", EsP = "Ajíes", En = "Chili pepper", EnP = "Chili peppers", DeEs = "Crudo da energía y mucha sed. También sirve para hacer remedio contra el pulgón.", DeEn = "Raw, it gives energy and a lot of thirst. Also used to make a remedy against aphids.", Liso = .62f, Ancho = .13f, Fondo = .17f, Da = new[] { (Tipo.Stamina, 35f), (Tipo.Rest, 35f), (Tipo.Hydration, -10f) }, EnElFuego = true },
        new() { Id = Cebolla, Clave = "cebolla", Malla = "cebolla", Monton = "cebolla_monton", Es = "Cebolla", EsP = "Cebollas", En = "Onion", EnP = "Onions", DeEs = "Se come cruda o en la olla. También sirve para hacer remedio contra el hongo.", DeEn = "Eat it raw or in the pot. Also used to make a remedy against fungus.", Liso = .50f, Ancho = .18f, Fondo = .17f, Da = new[] { (Tipo.Fullness, 12f), (Tipo.Hydration, 5f) }, EnElFuego = true },
        new() { Id = Medidor, Clave = "medidor", Malla = "medidor", Es = "Medidor de tierra", EsP = "Medidores de tierra", En = "Soil meter", EnP = "Soil meters", DeEs = "Con él en la mochila, el letrero de cada parcela dice cuántos nutrientes tiene y qué tan ácida es.", DeEn = "While you carry it, each plot's label shows its nutrients and acidity.", Liso = .40f, Tope = 1, Ancho = .12f, Fondo = .22f },
        new() { Id = Rociador, Clave = "rociador", Malla = "rociador", Es = "Rociador", EsP = "Rociadores", En = "Sprayer", EnP = "Sprayers", DeEs = "Para echarles remedio a las matas enfermas. El remedio se prepara en la bolsa de cultivo.", DeEn = "Used to treat sick plants. Prepare the remedy in the seed bag.", Liso = .35f, Tope = 1, Ancho = .14f, Fondo = .28f },
        new() { Id = Seca, Clave = "verdura_seca", Malla = "verdura_seca", Es = "Verdura seca", EsP = "Verduras secas", En = "Dried vegetables", EnP = "Dried vegetables", DeEs = "Del secadero. Llena bastante y pesa poco: buena para salir de viaje. Da algo de sed.", DeEn = "From the drying rack. Filling and light: good for a trip. Makes you a bit thirsty.", Liso = .28f, Tope = 30, Ancho = .17f, Fondo = .18f, Da = new[] { (Tipo.Fullness, 40f), (Tipo.Stamina, 15f), (Tipo.Rest, 15f), (Tipo.Hydration, -5f) } },
        new() { Id = Panela, Clave = "panela", Malla = "panela", Es = "Panela", EsP = "Panelas", En = "Panela", EnP = "Panelas", DeEs = "Azúcar de caña en bloque. Con agua en la olla da aguapanela.", DeEn = "Unrefined cane sugar. With water in the pot it makes aguapanela.", Liso = .34f, Tope = 20, Ancho = .13f, Fondo = .13f, Da = new[] { (Tipo.Fullness, 15f), (Tipo.Rest, 20f), (Tipo.Stamina, 45f), (Tipo.Hydration, -5f) }, EnElFuego = true },     // el descanso va antes: el juego topa la estamina según el sueño
        new() { Id = Bolsa, Base = 426, Clave = "bolsa", Malla = "bolsa", Es = "Bolsa de cultivo", EsP = "Bolsas de cultivo", En = "Seed bag", EnP = "Seed bags", DeEs = "Aquí van las semillas. Con ella en la mano siembras, y escoges qué sembrar.", DeEn = "Holds your seeds. Take it in hand to plant, and to choose what to plant.", Liso = .12f, Tope = 1, Ancho = .16f, Fondo = .16f, Mano = .5f, ManoP = new(-.02f, -.06f, .02f), ManoR = new(0, 0, 0) },
        new() { Id = Regadera, Base = 426, Clave = "regadera", Malla = "regadera", Es = "Regadera", EsP = "Regaderas", En = "Watering can", EnP = "Watering cans", DeEs = "Llénala en un río y riega con ella en la mano.", DeEn = "Fill it at a stream and water plots with it in hand.", Liso = .35f, Tope = 1, Ancho = .42f, Fondo = .20f, Mano = .8f, ManoP = new(-.02f, -.13f, .02f), ManoR = new(0, 235, 0) } };

    internal static Objeto De(int id)
    {
        foreach (var o in Lista) if (o.Id == id) return o;
        return Latas.De(id)?.O;
    }

    /// <summary>Qué fruto da cada cultivo.</summary>
    internal static int DeCultivo(byte c) =>
        c switch { 1 => Maiz, 2 => Papa, 3 => Tomate, 4 => Ahuyama, 5 => Cana, 6 => Frijol, 7 => Zanahoria, 8 => Aji, 9 => Cebolla, _ => 0 };

    internal static int Tengo(int id)
    {
        try { return LocalPlayer.Inventory.AmountOf(id); } catch { return 0; }
    }

    internal static int Caben(int id)
    {
        var d = ItemDatabaseManager.ItemById(id);
        return d == null ? 0 : Math.Max(0, d._maxAmount - Tengo(id));
    }

    internal static void Dar(int id, int n)
    {
        for (int i = 0; i < n; i++) LocalPlayer.Inventory.AddItem(id, 1);
    }

    // ---------- registrar: una vez por juego abierto ----------
    internal static GameObject Guardado;
    private static IntPtr _puesta;

    private static void Registrar(Objeto o)
    {
        if (o.Datos == null)
        {
            var c = ItemDatabaseManager.ItemById(o.Base);
            var cm = o.DeMano == 0 ? c : ItemDatabaseManager.ItemById(o.DeMano);
            var d = UnityEngine.Object.Instantiate(c);
            d.name = d._name = d._editorName = "Agro_" + o.Clave;
            d.hideFlags = HideFlags.DontUnloadUnusedAsset;
            d._id = o.Id;
            d._maxAmount = o.Tope;
            d._hasFirstLook = false;
            d._playFirstLookAtBeforeEveryEquip = false;
            d._aliases = new();
            d._tags = new();
            Accesos.Permisos(d);
            if (o.Lata == null)
                o.Mat = Dibujo.Fruto(o.Malla, o.Liso);
            var u = d._uiData;
            u._itemId = o.Id;
            u._title = T(o.Es, o.En);
            u._titlePlural = T(o.EsP, o.EnP);
            u._translationKey = "AGRO_" + o.Clave.ToUpperInvariant();
            u._description = T(o.DeEs, o.DeEn);
            Dibujo.Iconos(u, "icono_" + o.Clave);
            if (o.Lata != null)
            {
                d._type = Sons.Items.Core.Types.Droppable | Sons.Items.Core.Types.Edible;
                d._consumeAnimationType = o.Anima;
                d._usedStatEffect = o.Efectos;
                u._leftClick = ItemUiData.LeftClickCommands.eat;
                u._rightClick = ItemUiData.RightClickCommands.None;
            }
            else if (o.Base == 454)
            {
                d._type = Sons.Items.Core.Types.Droppable | (o.Da != null ? Sons.Items.Core.Types.Edible : 0) | (o.SeCombina ? Sons.Items.Core.Types.CraftingMaterial : 0) | (o.Id is Panela or Medidor or Rociador ? Sons.Items.Core.Types.Craftable : 0);
                d._consumeAnimationType = o.Anima;
                d._usedStatEffect = (o.Da ?? Array.Empty<(Tipo, float)>()).Select(x =>
                {
                    var e = Sazon.E(x.Item1, x.Item2);
                    if (o.Id == Panela && x.Item1 == Tipo.Stamina)
                        Sazon.Entera(e, x.Item2);
                    return e;
                }).ToArray();
                u._leftClick = o.Da != null ? ItemUiData.LeftClickCommands.eat : ItemUiData.LeftClickCommands.none;
                u._rightClick = o.SeCombina ? ItemUiData.RightClickCommands.Combine : ItemUiData.RightClickCommands.None;
            }
            else
            {
                d._type |= Sons.Items.Core.Types.Craftable;
                global::Agricultura.Regadera.Preparar(d);
            }
            d._heldPrefab = Copia(cm._heldPrefab.gameObject, o, o.Mano).transform;
            d._pickupPrefab = Copia(c._pickupPrefab.gameObject, o, o.Suelo).transform;
            d._propPrefab = null;
            foreach (var r in d._heldPrefab.GetComponentsInChildren<ItemRenderable>(true))
            {
                r.transform.localPosition = o.ManoP;
                r.transform.localEulerAngles = o.ManoR;
                if (o.Id == Regadera && r.GetComponent<RegaderaMano>() == null)
                    r.gameObject.AddComponent<RegaderaMano>();
            }
            var k = d._pickupPrefab.GetComponent<PickUp>();
            if (k != null)
                k._itemId = o.Id;
            Dibujo.Letreros(d._pickupPrefab, u);
            var h = d._heldPrefab.GetComponent<TheForest.Items.Inventory.HeldItemIdentifier>();
            if (h != null)
                h._itemId = o.Id;
            Red.Suelto(d._pickupPrefab, o.Id);
            o.Datos = d;
        }
        if (!ItemTools.IsItemRegistered(o.Id))
        {
            ItemTools.RegisterItem(o.Datos, true);
            Plural(o.Datos, T(o.EsP, o.EnP));
        }
    }

    /// <summary>El cargador arma el plural con una "s" al final; aquí se pone el de verdad.</summary>
    internal static void Plural(ItemData d, string plural)
    {
        try
        {
            d._uiData._titlePlural = plural;
            LocalizationTools.ItemsTable.AddEntry(d._uiData._translationKey + "_PLURAL", plural);
        }
        catch (Exception ex)
        {
            RLog.Warning("[Agro] plural: " + ex.Message);
        }
    }

    /// <summary>Copia apagada de una pieza del juego, con nuestro número y nuestra forma.</summary>
    private static GameObject Copia(GameObject g, Objeto o, float escala)
    {
        var c = UnityEngine.Object.Instantiate(g, Guardado.transform);
        c.name = "Agro_" + o.Clave + "_" + g.name.Split('(')[0];
        foreach (var r in c.GetComponentsInChildren<ItemRenderable>(true))
        {
            r._itemId = o.Id;
            if (escala > 0)
                r.transform.localScale = Vector3.one * escala;
            if (r.GetComponent<ComidaVista>() == null)
                r.gameObject.AddComponent<ComidaVista>();
        }
        foreach (var l in c.GetComponentsInChildren<ItemLocatorTag>(true))
        {
            l._itemId = o.Id;
            l._name = "Agro_" + o.Clave;
        }
        return c;
    }

    /// <summary>Lo que se ve queda derecho y a tamaño real, aunque la pieza original vaya inclinada o encogida.</summary>
    private static void Enderezar(Transform grupo, IEnumerable<Transform> puestos)
    {
        foreach (var p in puestos)
            foreach (var r in p.GetComponentsInChildren<ItemRenderable>(true))
            {
                var t = r.transform;
                t.SetPositionAndRotation(grupo.position, grupo.rotation);
                var a = t.parent.lossyScale;
                var b = grupo.lossyScale;
                t.localScale = new Vector3(b.x / a.x, b.y / a.y, b.z / a.z);
            }
    }

    // ---------- en cada partida, antes de cargarla ----------
    internal static void EnElMundo()
    {
        if (LocalPlayer.Transform == null || _puesta == LocalPlayer.Transform.Pointer)
            return;
        _puesta = LocalPlayer.Transform.Pointer;
        Dibujo.Cargar();
        if (Guardado == null)
        {
            Il2CppInterop.Runtime.Injection.ClassInjector.RegisterTypeInIl2Cpp<ComidaVista>();
            Il2CppInterop.Runtime.Injection.ClassInjector.RegisterTypeInIl2Cpp<RegaderaMano>();
            Guardado = new GameObject("AgriculturaObjetos");
            Guardado.SetActive(false);
            UnityEngine.Object.DontDestroyOnLoad(Guardado);
            Guardado.hideFlags = HideFlags.HideAndDontSave;
        }
        string sin = "";
        foreach (var o in Lista)
        {
            Meter(o, ref sin);
        }
        // la mesa: bolsa, regadera, panela, medidor y rociador
        Receta(Bolsa, ItemTools.CraftAnimations.HerbMix, (415, 2), (403, 1));
        Receta(Regadera, ItemTools.CraftAnimations.HerbMix, (Cinta, 1), (Botella, 2));
        Receta(Panela, ItemTools.CraftAnimations.HerbMix, (Cana, 3));
        Receta(Medidor, ItemTools.CraftAnimations.HerbMix, (416, 1), (418, 1), (Cinta, 1));
        Receta(Rociador, ItemTools.CraftAnimations.HerbMix, (Botella, 1), (418, 1), (Cinta, 1));
        Ingrediente(De(Maiz), new Vector3(-.08f, .041f, Medio - .01f), new Vector3(.08f, .041f, Medio + .01f));
        Ingrediente(De(Cana), new Vector3(-.13f, .02f, Medio), new Vector3(0, .02f, Medio), new Vector3(.13f, .02f, Medio));
        foreach (int r in new[] { Bolsa, Regadera, Panela, Medidor, Rociador })
            Resultado(De(r));
        Patear();
        RLog.Msg($"[Agro] objetos puestos: {Lista.Length}{(sin == "" ? "" : "; sin casilla en la manta:" + sin)}");
    }

    /// <summary>Un objeto en la mochila de esta partida, con su casilla.</summary>
    internal static void Meter(Objeto o, ref string sin)
    {
        var inv = LocalPlayer.Inventory;
        var ip = inv.InventoryProps;
        int mano = o.DeMano == 0 ? o.Base : o.DeMano;
        try
        {
            Registrar(o);
            var g = ItemTools.GetInventoryLayoutItemGroup(o.Base);
            var m = Copia(g.gameObject, o, 0).GetComponent<InventoryLayoutItemGroup>();
            m._itemId = o.Id;
            m._itemData = o.Datos;
            m._startDisabled = false;
            m.gameObject.SetActive(true);
            m.transform.SetParent(g.transform.parent, false);
            Enderezar(m.transform, m._layoutItems.ToArray().Select(x => x.transform));
            for (int i = 0, n = ip._propDefinitions.Count; i < n; i++)
                if (ip._propDefinitions[i]._itemId == mano)
                {
                    ip._propDefinitions.Add(new Sons.Player.InventoryProps.PropDefinition { _heldLocator = ip._propDefinitions[i]._heldLocator, _itemId = o.Id });
                    break;
                }
            if (!Azada.Casilla(o.Id, o.Ancho, o.Fondo)) sin += " " + o.Clave;
        }
        catch (Exception ex) { RLog.Error($"[Agro] {o.Clave}: {ex}"); }
    }

    internal const int Cinta = 419, Botella = 414;

    private static void Receta(int da, string anima, params (int Id, int N)[] de)
    {
        try
        {
            var b = GameState.CraftingSystem._recipeDatabase._recipes;
            for (int i = 0; i < b.Count; i++)
            {
                var q = b[i]._resultingItems;
                if (q != null && q.Count > 0 && q[0].Id == da)
                    return;
            }
            var r = new ItemTools.RecipeBuilder();
            foreach (var (id, n) in de) r.AddIngredient(id, n);
            r.AddResult(da).Animation(anima).BuildAndAdd();
        }
        catch (Exception ex) { RLog.Error($"[Agro] receta {da}: {ex}"); }
    }

    private static GameObject Suelta(Objeto o)
    {
        var g = new GameObject("Agro_" + o.Clave);
        g.AddComponent<MeshFilter>().sharedMesh = Dibujo.Malla(o.Malla);
        g.AddComponent<MeshRenderer>().sharedMaterial = o.Mat;
        return g;
    }

    private static void Ingrediente(Objeto o, params Vector3[] sitios)
    {
        try
        {
            var g = Suelta(o);
            new ItemTools.ItemBuilder(g, o.Id, false).AddIngredientItem(sitios);
            UnityEngine.Object.Destroy(g);
            var grupo = ItemTools.GetIngredientLayoutItemGroup(o.Id);
            grupo.transform.localPosition = Vector3.zero;
            var l = grupo._layoutItems;     // el cargador corre también el grupo: quedaban al doble de lejos, fuera de la manta gris
            for (int i = 0; i < l.Count; i++)
            {
                if (i < sitios.Length)
                    l[i].transform.localPosition = sitios[i];
                for (int k = 0, ya = 0; k < l[i].transform.childCount; k++)
                    if (l[i].transform.GetChild(k).GetComponent<MeshRenderer>() is { } sobra && sobra != null && ya++ > 0)
                        UnityEngine.Object.Destroy(sobra.gameObject);
            }     // el cargador deja una copia de más
        }
        catch (Exception ex) { RLog.Error($"[Agro] ingrediente {o.Clave}: {ex}"); }
    }

    private static void Resultado(Objeto o)
    {
        try
        {
            var g = Suelta(o);
            new ItemTools.ItemBuilder(g, o.Datos).AddCraftingResultItem();
            UnityEngine.Object.Destroy(g);
            AlCentro(o.Id);
        }
        catch (Exception ex)
        {
            RLog.Error($"[Agro] resultado {o.Clave}: {ex}");
        }
    }

    /// <summary>El centro de la manta gris, medido con lo que fabrica el juego (orden «centros»). El cargador copia el sitio de la mezcla de hierbas, que cae en el borde.</summary>
    private const float Medio = .255f;

    internal static void AlCentro(int id)
    {
        var l = ItemTools.GetCraftingResultLayoutItemGroup(id)._layoutItems;
        for (int i = 0; i < l.Count; i++)
        {
            var p = l[i].transform.localPosition;
            l[i].transform.localPosition = new Vector3(0, p.y, Medio);
        }
    }

    /// <summary>Lo que se fabrica en la manta sale al instante y se puede agarrar. El cargador arma el puesto sin zona de clic: se veía, pero no se dejaba tomar hasta cerrar la mochila.</summary>
    internal static void AlInstante(params int[] ids)
    {
        try
        {
            var b = GameState.CraftingSystem._recipeDatabase._recipes;
            string son = null;
            for (int i = 0; i < b.Count && son == null; i++)
                if (string.IsNullOrEmpty(b[i]._animationStateName)
                && !string.IsNullOrEmpty(b[i]._craftCompleteAudioEvent))
                    son = b[i]._craftCompleteAudioEvent;
            for (int i = 0; i < b.Count; i++)
                if (b[i]._resultingItems is { Count: > 0 } q && Array.IndexOf(ids, q[0].Id) >= 0)
                {
                    b[i]._animationStateName = "";
                    if (string.IsNullOrEmpty(b[i]._craftCompleteAudioEvent))
                        b[i]._craftCompleteAudioEvent = son;
                }
            foreach (int id in ids)
                if (ItemTools.GetCraftingResultLayoutItemGroup(id) is { } g && g != null)
                    for (int i = 0; i < g._layoutItems.Count; i++)
                        Tocable(g._layoutItems[i].transform);
            foreach (int id in new[] { Maiz, Cana })
                if (ItemTools.GetIngredientLayoutItemGroup(id) is { } g && g != null)
                    for (int i = 0; i < g._layoutItems.Count; i++)
                        Tocable(g._layoutItems[i].transform);
            Guardables(Medidor, Rociador, Panela, global::Agricultura.Arepa.Id);
        }
        catch (Exception ex) { RLog.Error("[Agro] al instante: " + ex); }
    }

    // Lo que no se lleva en la mano, recién fabricado: el clic lo guarda en la mochila (y el letrero dice «agarrar»). Si no, el clic se lo comía o no hacía nada.
    private static readonly Dictionary<int, ItemUiData.LeftClickCommands> _seGuarda = new();
    private static bool _parcheClic;

    private static void Guardables(params int[] ids)
    {
        foreach (int id in ids)
            if (ItemDatabaseManager.ItemById(id) is { } d && d != null)
                _seGuarda.TryAdd(id, d._uiData._leftClick);
        if (_parcheClic)
            return;
        _parcheClic = true;
        var h = new HarmonyLib.Harmony("agricultura.manta");
        h.Patch(HarmonyLib.AccessTools.Method(typeof(Sons.Inventory.LayoutItem), "OnMouseEnter"), prefix: new HarmonyLib.HarmonyMethod(typeof(Objetos), nameof(AlMirar)));
        h.Patch(HarmonyLib.AccessTools.Method(typeof(CraftingResultLayoutItem), "OnInteractWithItem"), prefix: new HarmonyLib.HarmonyMethod(typeof(Objetos), nameof(AlAgarrar)));
    }

    private static void Clic(int id, bool guarda)
    {
        if (_seGuarda.TryGetValue(id, out var suyo) && ItemDatabaseManager.ItemById(id) is { } d)
            d._uiData._leftClick = guarda ? ItemUiData.LeftClickCommands.take : suyo;
    }

    public static void AlMirar(Sons.Inventory.LayoutItem __instance)
    {
        try
        {
            var i = __instance.ItemInstance;
            if (i != null && _seGuarda.ContainsKey(i._itemID))
                Clic(i._itemID, __instance.TryCast<CraftingResultLayoutItem>() != null);
        }
        catch { }
    }

    public static bool AlAgarrar(CraftingResultLayoutItem __instance)
    {
        try
        {
            var i = __instance.ItemInstance;
            if (i == null || !_seGuarda.ContainsKey(i._itemID))
                return true;
            int id = i._itemID;
            __instance.GetComponentInParent<CraftingResultLayoutItemGroup>().StashToInventory();
            Clic(id, false);
            return false;
        }
        catch (Exception ex)
        {
            RLog.Warning("[Agro] agarrar: " + ex.Message);
            return true;
        }
    }

    private const int CapaMochila = 23;

    private static void Tocable(Transform puesto)
    {
        if (puesto.GetComponentInChildren<Collider>(true) != null)
            return;
        var f = puesto.GetComponentInChildren<MeshFilter>(true);
        if (f == null || f.sharedMesh == null)
            return;
        var c = f.gameObject.AddComponent<BoxCollider>();
        var m = f.sharedMesh.bounds;
        c.center = m.center;
        c.size = Vector3.Max(m.size, Vector3.one * .04f);
        f.gameObject.layer = CapaMochila;
    }

    // ---------- la bolsa que se abre junto al fuego ----------
    private static bool _parche;

    private static void Patear()
    {
        if (_parche)
            return;
        _parche = true;
        new HarmonyLib.Harmony("agricultura.objetos").Patch(HarmonyLib.AccessTools.Method(typeof(GrabBagController), nameof(GrabBagController.Initialize)), prefix: new HarmonyLib.HarmonyMethod(typeof(Objetos), nameof(AlAbrirBolsa)));
    }

    public static void AlAbrirBolsa(GrabBagController __instance)
    {
        try
        {
            if (_puesta != IntPtr.Zero)
            {
                EnLaBolsa(__instance);
                _bolsa = __instance;
                _olla = -1;
            }
        }
        catch (Exception ex)
        {
            RLog.Error("[Agro] bolsa del fuego, frutos: " + ex);
        }
    }

    // El juego decide qué comida sale apagada solo al abrir la bolsa o cambiar de pestaña. Las suyas de esta pestaña sirven con olla o sin ella; las de aquí, solo con olla: sin esto seguirían apagadas al ponerla.
    private static GrabBagController _bolsa;
    private static int _olla;
    private static float _bolsaProx;

    internal static void PasoBolsa(float t)
    {
        if (_bolsa is null || t < _bolsaProx)
            return;
        _bolsaProx = t + .2f;
        if (_bolsa == null)
        {
            _bolsa = null;
            return;
        }
        var c = _bolsa._cookingSurface;
        if (c == null || _bolsa._activeCategoryGroup?._layoutItemGroups == null) return;
        var p = c.GetCookingPot;
        int ahora = !c.HasCookingPot
        ? 0
        : 1 + (p.HasCleanWater ? 1 : 0) + (p.HasWater ? 2 : 0) + (p.IsCooking ? 4 : 0) + 8 * (p._ingredients?.Count ?? 0);
        if (ahora == _olla)
            return;
        bool primera = _olla < 0;
        _olla = ahora;
        if (primera)
            return;
        foreach (var g in _bolsa._activeCategoryGroup._layoutItemGroups)
            if (g != null && g._itemId >= Azada.Id && g._itemId <= Ultimo)
                g.GrayOutItems(!c.IsValidItem(g._itemId));
    }

    internal static readonly Dictionary<int, Vector3> SitioFuego = new() { [Papa] = new(.41f, 0, -.25f), [Tomate] = new(.41f, 0, -.45f), [Maiz] = new(.30f, 0, -.50f), [Ahuyama] = new(.03f, 0, -.19f), [Panela] = new(-.11f, 0, -.08f), [Frijol] = new(.21f, 0, -.11f), [Zanahoria] = new(.37f, 0, -.05f), [Aji] = new(-.47f, 0, -.14f), [Cebolla] = new(-.26f, 0, -.17f), [Cana] = new(-.02f, 0, -.52f) };
    internal static GrabBagController BolsaDelFuego => _bolsa is null || _bolsa == null ? null : _bolsa;
    // ---------- la hoja del huerto: con la carne y lo demás del juego, lo nuestro quedaba tapado. Se llega con las mismas teclas que cambian de hoja ----------
    internal static bool Directo;
    internal const GrabBagCategory Hoja = (GrabBagCategory)77;
    private static bool _parcheHoja;

    private static void HojaPropia(GrabBagController b, GrabBagController.GrabBagCategoryGroup cocina)
    {
        foreach (var x in b._categoryGroups)
            if (x._categoryType == Hoja)
                return;
        if (cocina._layoutGroupRoot == null)
            return;
        var raiz = UnityEngine.Object.Instantiate(cocina._layoutGroupRoot, cocina._layoutGroupRoot.transform.parent, false);
        raiz.name = "HojaDelHuerto";
        raiz.SetActive(false);
        foreach (var g in raiz.GetComponentsInChildren<GrabBagLayoutItemGroup>(true))
            UnityEngine.Object.DestroyImmediate(g.gameObject);
        var n = new GrabBagController.GrabBagCategoryGroup { _categoryType = Hoja, _layoutGroupRoot = raiz, _layoutItemGroups = new Il2CppSystem.Collections.Generic.List<GrabBagLayoutItemGroup>() };
        for (int i = cocina._layoutItemGroups.Count - 1; i >= 0; i--)
        {
            var g = cocina._layoutItemGroups[i];
            if (g == null || !EsMio(g._itemId))
                continue;
            cocina._layoutItemGroups.RemoveAt(i);
            var de = g.transform.parent;
            var a = de == cocina._layoutGroupRoot.transform
            ? raiz.transform
            : raiz.transform.Find(Ruta(de, cocina._layoutGroupRoot.transform)) ?? raiz.transform;
            var p = g.transform.localPosition;
            var r = g.transform.localRotation;
            g.transform.SetParent(a, false);
            g.transform.localPosition = SitioHoja.TryGetValue(g._itemId, out var s) ? s : p;
            g.transform.localRotation = r;
            n._layoutItemGroups.Add(g);
        }
        b._categoryGroups.Add(n);
        if (_parcheHoja)
            return;
        _parcheHoja = true;
        new HarmonyLib.Harmony("agricultura.hoja").Patch(HarmonyLib.AccessTools.Method(typeof(GrabBagController), nameof(GrabBagController.SetActiveCategory)), prefix: new HarmonyLib.HarmonyMethod(typeof(Objetos), nameof(AlCambiarHoja)));
    }

    private static bool EsMio(int id) => id == Arepa.Id || id >= Azada.Id && id <= Ultimo;

    private static string Ruta(Transform t, Transform hasta)
    {
        string r = t.name;
        for (t = t.parent; t != null && t != hasta; t = t.parent)
            r = t.name + "/" + r;
        return r;
    }

    private static bool Hay(GrabBagController.GrabBagCategoryGroup g)
    {
        foreach (var x in g._layoutItemGroups)
            if (x != null && LocalPlayer.Inventory.AmountOf(x._itemId) > 0)
                return true;
        return false;
    }

    /// <summary>El juego no sabe ponerla en su orden, así que se intercala aquí: Cocina, Huerto, y siguen las demás. Con dos hojas nada más, ir y volver es lo mismo: solo ahí se mira la Q.</summary>
    public static void AlCambiarHoja(GrabBagController __instance, ref GrabBagCategory category)
    {
        try
        {
            var c = __instance._cookingSurface;
            var de = __instance._activeCategory;
            if (Directo
            || _bolsa == null
            || __instance.Pointer != _bolsa.Pointer
            || c == null
            || category == de
            || category == Hoja
            || de != Hoja && de != GrabBagCategory.Cooking && category != GrabBagCategory.Cooking)
                return;
            var valen = c.GetValidGrabBagCategories();
            var l = new List<GrabBagCategory>();
            bool mia = false;
            foreach (var g in __instance._categoryGroups)
            {
                if (g._categoryType == Hoja)
                    mia = Hay(g);
                else if (valen != null
                && valen.Contains(g._categoryType)
                && (g._categoryType == GrabBagCategory.Cooking || Hay(g)))
                    l.Add(g._categoryType);
            }
            int n = l.Count, i = l.IndexOf(GrabBagCategory.Cooking);
            if (i < 0)
                return;
            var sigue = l[(i + 1) % n];
            var antes = l[(i + n - 1) % n];
            if (de == Hoja)
                category = category == GrabBagCategory.Cooking ? sigue : GrabBagCategory.Cooking;     // adelante, el juego da la vuelta y cae en Cocina
            else if (!mia)
                return;
            else if (de == GrabBagCategory.Cooking)
            {
                if (category == sigue && (sigue != antes || !Input.GetKey(KeyCode.Q)))
                    category = Hoja;
            }
            else if (de == sigue && (sigue != antes || Input.GetKey(KeyCode.Q))) category = Hoja;
        }
        catch (Exception ex) { RLog.Warning("[Agro] hojas del fuego: " + ex.Message); }
    }

    internal static readonly Dictionary<int, Vector3> SitioHoja = new()
    {
        [Zanahoria] = new(.44f, 0, -.10f),
        [Tomate] = new(.41f, 0, -.47f),
        [Frijol] = new(.28f, 0, -.12f),
        [Maiz] = new(.24f, 0, -.47f),
        [Ahuyama] = new(.03f, 0, -.14f),
        [Papa] = new(.07f, 0, -.47f),
        [Panela] = new(-.13f, 0, -.06f),
        [Cebolla] = new(-.13f, 0, -.23f),
        [Cana] = new(-.10f, 0, -.48f),
        [Aji] = new(-.31f, 0, -.10f),
        [Arepa.Id] = new(-.27f, 0, -.47f)
    };

    private static void EnLaBolsa(GrabBagController b)
    {
        GrabBagController.GrabBagCategoryGroup cocina = null;
        GrabBagLayoutItemGroup molde = null;
        foreach (var x in b._categoryGroups)
        {
            if (x._categoryType == GrabBagCategory.Cooking)
                cocina = x;
            if (x._categoryType == GrabBagCategory.Plants)
                foreach (var y in x._layoutItemGroups)
                    if (y != null && y._itemId == 454)
                        molde = y;
        }
        if (cocina == null || molde == null || cocina._layoutItemGroups.Count == 0)
            return;
        Transform padre = null;
        foreach (var y in cocina._layoutItemGroups)
        {
            if (y == null)
                continue;
            if (y._itemId == Papa)
                return;
            padre ??= y.transform.parent;
        }
        foreach (var o in Lista)
        {
            if (!o.EnElFuego)
                continue;
            var g = Copia(molde.gameObject, o, 0);
            g.transform.SetParent(padre, false);
            var n = g.GetComponent<GrabBagLayoutItemGroup>();
            n._itemId = o.Id;
            n._itemData = o.Datos;
            g.transform.localPosition = SitioFuego[o.Id];
            g.transform.localRotation = Quaternion.identity;
            Enderezar(g.transform, n._layoutItems.ToArray().Select(z => z.transform));
            cocina._layoutItemGroups.Add(n);
        }
        Arepa.AlAbrirBolsa(b);
        HojaPropia(b, cocina);
        Carta.Poner();
    }

    internal static void Olvidar() => _puesta = IntPtr.Zero;
}
