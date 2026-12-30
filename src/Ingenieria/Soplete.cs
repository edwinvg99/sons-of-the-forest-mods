// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// El soplete de mano: se fabrica en la manta y pega las piezas de una línea para moverla entera (Linea.cs). Por dentro es la cantimplora del juego, que ya se sostiene como hace falta.
// Modelo: «Propane Torch», de Poly Haven (dominio público).
using System;
using System.Collections.Generic;
using System.Linq;
using Comun;
using HarmonyLib;
using RedLoader;
using Sons.Crafting;
using Sons.Crafting.Structures;
using Sons.Gameplay;
using Sons.Inventory;
using Sons.Items.Core;
using SonsSdk;
using SonsSdk.Building;
using TheForest.Utils;
using UnityEngine;
using static Comun.Idioma;
namespace Ingenieria;

internal static class Soplete
{
    internal const int Id = 21811;
    private const int Base = 426, Botella = 414, Placa = 416, Cinta = 419, Hierba = 454, Capa = 23;
    internal const string Malla_ = "propane_torch", Marca = "Ingenieria_soplete";
    internal const float Mano = .82f;
    internal static Vector3 ManoP = new(-.02f, -.10f, .02f), ManoR = new(0, 235, 0);
    internal static string Nombre =>
        T("Soplete", "Blowtorch", "喷枪");
    private static string Hace =>
    T("Pega las piezas de una línea para moverla entera.", "Glues a line's pieces so it moves as one.", "把生产线的各个部件粘在一起，整体移动。");
    private static readonly (int Id, int N)[] _pide = { (Botella, 1), (Placa, 1), (Cinta, 1) };
    private static ItemData _d;
    private static GameObject _guardado;
    private static IntPtr _puesta;
    private static bool _parche;
    internal static Mesh Malla => Minerales.Cosas.Malla(Malla_);
    internal static Material Mat => Modelos.Mat(Malla_);

    private static GameObject Copia(GameObject g, float escala)
    {
        var c = UnityEngine.Object.Instantiate(g, _guardado.transform);
        c.name = Marca + "_" + g.name.Split('(')[0];
        foreach (var r in c.GetComponentsInChildren<ItemRenderable>(true))
        {
            r._itemId = Id;
            if (escala > 0)
                r.transform.localScale = Vector3.one * escala;
            if (r.GetComponent<VistaSoplete>() == null)
                r.gameObject.AddComponent<VistaSoplete>();
        }
        foreach (var l in c.GetComponentsInChildren<ItemLocatorTag>(true))
        {
            l._itemId = Id;
            l._name = Marca;
        }
        return c;
    }

    private static void Registrar()
    {
        if (_d == null)
        {
            var c = ItemDatabaseManager.ItemById(Base);
            var d = UnityEngine.Object.Instantiate(c);
            d.name = d._name = d._editorName = Marca;
            d.hideFlags = HideFlags.DontUnloadUnusedAsset;
            d._id = Id;
            d._maxAmount = 1;
            d._hasFirstLook = false;
            d._playFirstLookAtBeforeEveryEquip = false;
            d._aliases = new();
            d._tags = new();
            d._allowQuickSelect = false;
            d._canBeHotKeyed = true;
            d._type |= Sons.Items.Core.Types.Craftable;
            d._usedStatEffect = Array.Empty<StatEffect>();
            var v = UnityEngine.Object.Instantiate(d._volumeContainerData);
            v.name = Marca + "_nada";
            v.hideFlags = HideFlags.DontUnloadUnusedAsset;
            v.StartingVolume = 0;
            d._volumeContainerData = v;
            d._isVolumeContainer = true;
            d._hideVolumeBarUi = true;
            var u = d._uiData;
            u._itemId = Id;
            u._title = Nombre;
            u._titlePlural = Nombre;
            u._translationKey = "INGENIERIA_SOPLETE";
            u._description = Hace;
            u._leftClick = ItemUiData.LeftClickCommands.equip;
            u._rightClick = ItemUiData.RightClickCommands.None;
            u._icon = Modelos.Tex("icono_soplete", false);
            u._outlineIcon = Modelos.Tex("icono_soplete_borde", false);
            d._heldPrefab = Copia(c._heldPrefab.gameObject, Mano).transform;
            d._pickupPrefab = Copia(c._pickupPrefab.gameObject, 1).transform;
            d._propPrefab = null;
            foreach (var r in d._heldPrefab.GetComponentsInChildren<ItemRenderable>(true))
            {
                r.transform.localPosition = ManoP;
                r.transform.localEulerAngles = ManoR;
            }
            var k = d._pickupPrefab.GetComponent<PickUp>();
            if (k != null)
                k._itemId = Id;
            foreach (var l in d._pickupPrefab.GetComponentsInChildren<Sons.Gui.Input.LinkUiElement>(true))
                l._texture = u._icon;
            var h = d._heldPrefab.GetComponent<TheForest.Items.Inventory.HeldItemIdentifier>();
            if (h != null)
                h._itemId = Id;
            var e = d._pickupPrefab.GetComponent<BoltEntity>();
            if (e != null)
            {
                e._prefabId = Id;
                SonsSdk.Networking.EntityManager.RegisterPrefab(e, null);
            }
            _d = d;
        }
        if (ItemTools.IsItemRegistered(Id))
            return;
        ItemTools.RegisterItem(_d, true);
        try
        {
            LocalizationTools.ItemsTable.AddEntry(_d._uiData._translationKey + "_PLURAL", Nombre);
        }
        catch { }
    }

    /// <summary>En cada partida, antes de cargarla: el jugador es nuevo y la partida tiene que encontrar el objeto.</summary>
    internal static void EnElMundo()
    {
        if (LocalPlayer.Transform == null
            || LocalPlayer.Inventory == null
            || _puesta == LocalPlayer.Transform.Pointer)
            return;
        Obra.Modelos_();
        if (ItemDatabaseManager.ItemById(Base) == null)
            return;
        _puesta = LocalPlayer.Transform.Pointer;
        if (_guardado == null)
        {
            _guardado = new GameObject("IngenieriaSoplete");
            _guardado.SetActive(false);
            UnityEngine.Object.DontDestroyOnLoad(_guardado);
            _guardado.hideFlags = HideFlags.HideAndDontSave;
        }
        Registrar();
        Parches();
        var g = ItemTools.GetInventoryLayoutItemGroup(Base);
        var m = Copia(g.gameObject, 0).GetComponent<InventoryLayoutItemGroup>();
        m._itemId = Id;
        m._itemData = _d;
        m._startDisabled = false;
        m.gameObject.SetActive(true);
        m.transform.SetParent(g.transform.parent, false);
        foreach (var p in m._layoutItems.ToArray())
            foreach (var r in p.GetComponentsInChildren<ItemRenderable>(true))
            {
                var t = r.transform;
                t.SetPositionAndRotation(m.transform.position, m.transform.rotation * Acostado);
                var a = t.parent.lossyScale;
                var b = m.transform.lossyScale;
                t.localScale = new Vector3(b.x / a.x, b.y / a.y, b.z / a.z);
            }
        Manos(LocalPlayer.Inventory.InventoryProps);
        bool cabe = false;
        try
        {
            cabe = AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(a => a.GetName().Name == "ExtraMat")?.GetType("ExtraMat.Mat")?.GetMethod("Reserve")?.Invoke(null, new object[] { Id, "Ingenieria", .14f, .38f }) is true;
        }
        catch (Exception ex)
        {
            RLog.Warning("[Inge] manta: " + ex.Message);
        }
        Receta();
        RLog.Msg("[Inge] soplete puesto" + (cabe ? "" : ", sin casilla en la manta extra"));
    }

    internal static readonly Quaternion Acostado = Quaternion.Euler(90, 0, 0);

    private static void Receta()
    {
        var b = GameState.CraftingSystem._recipeDatabase._recipes;
        Sons.Crafting.CraftingRecipe mia = null;
        void Busca()
        {
            for (int i = 0; i < b.Count; i++)
                if (b[i]._resultingItems is { Count: > 0 } q && q[0].Id == Id)
                    mia = b[i].TryCast<Sons.Crafting.CraftingRecipe>();
        }
        Busca();
        if (mia == null)
        {
            var r = new ItemTools.RecipeBuilder();
            foreach (var (id, n) in _pide) r.AddIngredient(id, n);
            r.AddResult(Id).Animation(ItemTools.CraftAnimations.HerbMix).BuildAndAdd();
            Busca();
        }
        var g = new GameObject(Marca);
        g.AddComponent<MeshFilter>().sharedMesh = Malla;
        g.AddComponent<MeshRenderer>().sharedMaterial = Mat;
        new ItemTools.ItemBuilder(g, _d).AddCraftingResultItem();
        UnityEngine.Object.Destroy(g);
        // sale al instante y se puede agarrar: el cargador lo arma sin zona de clic y en el borde de la manta
        string son = null;
        for (int i = 0; i < b.Count && son == null; i++)
            if (string.IsNullOrEmpty(b[i]._animationStateName)
            && !string.IsNullOrEmpty(b[i]._craftCompleteAudioEvent))
                son = b[i]._craftCompleteAudioEvent;
        if (mia != null)
        {
            mia._animationStateName = "";
            if (string.IsNullOrEmpty(mia._craftCompleteAudioEvent))
                mia._craftCompleteAudioEvent = son;
        }
        var l = ItemTools.GetCraftingResultLayoutItemGroup(Id)?._layoutItems;
        for (int i = 0; l != null && i < l.Count; i++)
        {
            var t = l[i].transform;
            t.localPosition = new Vector3(0, .035f, .255f - .16f);
            foreach (var f in t.GetComponentsInChildren<MeshFilter>(true))
                if (f.sharedMesh != null)
                {
                    f.transform.localRotation = Acostado;
                    if (t.GetComponentInChildren<Collider>(true) == null)
                    {
                        var c = f.gameObject.AddComponent<BoxCollider>();
                        c.center = f.sharedMesh.bounds.center;
                        c.size = f.sharedMesh.bounds.size;
                        f.gameObject.layer = Capa;
                    }
                }
        }
    }

    /// <summary>Dónde va en la mano, la de este jugador y la de los demás.</summary>
    internal static void Manos(Sons.Player.InventoryProps ip)
    {
        if (ip?._propDefinitions == null)
            return;
        Transform t = null;
        foreach (var d in ip._propDefinitions)
        {
            if (d._itemId == Id)
                return;
            if (d._itemId == Base)
                t = d._heldLocator;
        }
        if (t != null)
            ip._propDefinitions.Add(new Sons.Player.InventoryProps.PropDefinition { _heldLocator = t, _itemId = Id });
    }

    private static void Parches()
    {
        if (_parche)
            return;
        _parche = true;
        var h = new HarmonyLib.Harmony("edwingg.ingenieria.soplete");
        void P(Type t, string m, string mio, bool antes)
        {
            try
            {
                var x = new HarmonyMethod(typeof(Soplete), mio);
                h.Patch(AccessTools.Method(t, m), prefix: antes ? x : null, postfix: antes ? null : x);
            }
            catch (Exception ex)
            {
                RLog.Warning($"[Inge] soplete {m}: {ex.Message}");
            }
        }
        var f = typeof(Sons.Weapon.FlaskController);
        P(f, "Update", nameof(AlTener), false);
        P(f, "OnDisable", nameof(AlSoltar), true);
        P(f, "OnTryDrink", nameof(Nada), true);
        P(f, "OnDumpOut", nameof(Nada), true);
        P(typeof(Sons.Multiplayer.Client.CoopPlayerRemoteSetup), "Attached", nameof(AlLlegarOtro), true);
        P(typeof(Sons.Weapon.BlueprintBookController), "OnInteractWithLayout", nameof(AlTocarHoja), true);
    }

    public static void AlLlegarOtro(Sons.Multiplayer.Client.CoopPlayerRemoteSetup __instance)
    {
        try
        {
            if (_d != null)
                Manos(__instance._inventoryProps);
        }
        catch (Exception ex)
        {
            RLog.Warning("[Inge] manos: " + ex.Message);
        }
    }

    /// <summary>Los clics del soplete los lee Linea: la cantimplora no hace nada.</summary>
    public static bool Nada(Sons.Weapon.FlaskController __instance)
    {
        try
        {
            return __instance.GetItemId() != Id;
        }
        catch
        {
            return true;
        }
    }

    // El brazo se levanta según el número del objeto, y el nuestro el juego no lo conoce: se le dice que es la cantimplora. Al irse se baja a mano, o tardaría dos segundos en cambiar.
    private static readonly int _hMano = Animator.StringToHash("RightHandHeldItemId"), _hManoF = Animator.StringToHash("RightHandHeldItemIdFloat");
    private static float _suelta;

    public static void AlTener(Sons.Weapon.FlaskController __instance)
    {
        try
        {
            if (__instance.GetItemId() != Id)
                return;
            var a = __instance._playerAnimator;
            if (a != null && a.GetInteger(_hMano) == Id)
            {
                a.SetInteger(_hMano, Base);
                a.SetFloat(_hManoF, Base);
            }
            if (!__instance.IsLocalPlayer())
                return;
            Bajar(a);
            if ((Time.frameCount & 7) != 0)
                return;
            if (EnMano)
            {
                _suelta = 0;
                Letrero(true);
            }
            else if (_suelta == 0)
                _suelta = Time.time;
            else if (Time.time - _suelta > .6f)
            {
                _suelta = 0;
                __instance.gameObject.SetActive(false);
            }
        }
        catch { }
    }

    private static void Bajar(Animator a)
    {
        if (a == null || a.GetInteger(_hMano) != Base)
            return;
        var inv = LocalPlayer.Inventory;
        if (inv == null)
            return;
        int hay = inv.RightHandItem?._itemID ?? 0, sigue = inv._equipmentSlotsNext[(int)EquipmentSlot.RightHand]?._itemID ?? 0;
        if (hay == Base || hay == Id && (sigue == 0 || sigue == hay))
            return;
        a.SetInteger(_hMano, -1);
        a.SetFloat(_hManoF, -1);
    }

    public static void AlSoltar(Sons.Weapon.FlaskController __instance)
    {
        try
        {
            if (__instance.GetItemId() != Id)
                return;
            Letrero(false);
            if (__instance.IsLocalPlayer())
                Bajar(__instance._playerAnimator);
        }
        catch { }
    }

    internal static bool EnMano
    {
        get
        {
            try
            {
                var i = LocalPlayer.Inventory;
                return i != null && (i.RightHandItem?._itemID == Id || i.LeftHandItem?._itemID == Id);
            }
            catch
            {
                return false;
            }
        }
    }

    /// <summary>El aviso de la cantimplora dice «beber»: con el soplete se esconde, porque el suyo ya dice qué hace cada botón.</summary>
    private static GameObject _aviso;
    private static float _proxBusca;

    private static void Letrero(bool mio)
    {
        if (_aviso == null)
        {
            if (!mio || Time.unscaledTime < _proxBusca)
                return;
            _proxBusca = Time.unscaledTime + 1f;
            _aviso = GameObject.Find("ScreenPrompts/Drink");
            if (_aviso == null)
                return;
        }
        var e = mio ? Vector3.zero : Vector3.one;
        if (_aviso.transform.localScale != e)
            _aviso.transform.localScale = e;
    }

    internal static void Olvidar()
    {
        _puesta = IntPtr.Zero;
        _aviso = null;
        _llama = null;
        _proxBusca = 0;
    }

    // ---------- la llama ----------
    private static GameObject _llama;
    private static float _hasta;
    internal static void Prender(float s) => _hasta = Time.time + s;
    internal static Transform Pieza;     // lo que se ve en la mano de este jugador: lo dice VistaSoplete

    internal static Vector3 Boquilla =>
        Pieza != null
        ? Pieza.TransformPoint(new Vector3(.036f, .327f, 0))
        : LocalPlayer.MainCamTr.position + LocalPlayer.MainCamTr.forward * .5f - Vector3.up * .2f;

    internal static void Paso(float t)
    {
        bool si = Time.time < _hasta && Pieza != null && EnMano;
        if (!si)
        {
            if (_llama != null && _llama.activeSelf)
                _llama.SetActive(false);
            return;
        }
        if (_llama == null || _llama.transform.parent != Pieza)
        {
            if (_llama != null)
                UnityEngine.Object.Destroy(_llama);
            _llama = new GameObject("Llama");
            _llama.transform.SetParent(Pieza, false);
            _llama.transform.localPosition = new Vector3(.036f, .327f, 0);
            _llama.transform.localRotation = Quaternion.FromToRotation(Vector3.up, new Vector3(.8f, .6f, 0));
            foreach (var (c, f, y, g, l) in new[] { (new Color(.20f, .42f, 1f), 5f, .042f, .017f, .085f), (new Color(.70f, .86f, 1f), 9f, .024f, .009f, .046f) })
            {
                var x = Modelos.Pieza(_llama.transform, "Fuego", Modelos.Esfera, Modelos.Brillo(c, f), new Vector3(0, y, 0), Quaternion.identity, new Vector3(g, l, g));
                x.layer = Pieza.gameObject.layer;
                x.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }
        if (!_llama.activeSelf)
            _llama.SetActive(true);
        float r = .85f + .3f * Mathf.PerlinNoise(t * 21f, 0);
        _llama.transform.localScale = new Vector3(1.1f - r * .15f, r, 1.1f - r * .15f);
    }

    // ---------- la hoja del cuaderno ----------
    private static StructureRecipe _hoja;

    /// <summary>No es una construcción: es la hoja que dice cómo se fabrica en la manta.</summary>
    internal static StructureRecipe Hoja()
    {
        if (_hoja != null)
            return _hoja;
        var r = UnityEngine.Object.Instantiate(ConstructionTools.GetRecipe(Planos.Lampara));
        r.name = Marca + "_hoja";
        r.hideFlags = Modelos.Queda;
        r._id = 100000 + Id;
        r._boltPrefabId = 0;
        r._displayName = T("Soplete", "Blowtorch", "喷枪");
        r._isDiscovered = r._isDiscoveredInCreative = true;
        r._category = StructureRecipe.CategoryType.Utility;
        r._recipePageId = 0;
        r._structureNodePrefab = null;
        r._builtPrefab = null;
        r._recipeImage = null;
        r._ingredients = new();
        Libro.Dice(r._id, () => Hace);
        return _hoja = r;
    }

    public static bool AlTocarHoja(Sons.Weapon.BlueprintBookController __instance, Sons.Crafting.HeldBookInteraction heldBookInteraction)
    {
        try
        {
            if (heldBookInteraction == null || _hoja == null)
                return true;
            var t = __instance._tabs;
            for (int i = 0; i < t.Count; i++)
                if (t[i] != null && t[i].Pointer == heldBookInteraction.Pointer)
                    return true;
            var h = __instance._pages._pages[__instance._currentPageIndex];
            var r = heldBookInteraction.PageSlot == 0 ? h._topRecipe : h._bottomRecipe;
            if (r == null || r.Pointer != _hoja.Pointer)
                return true;
            string pide = string.Join(", ", _pide.Select(x => $"{Modelos.Nombre(x.Id)} {Math.Min(LocalPlayer.Inventory.AmountOf(x.Id), 99)}/{x.N}"));
            bool todo = _pide.All(x => LocalPlayer.Inventory.AmountOf(x.Id) >= x.N);
            Inge.Avisar(todo
            ? T("Soplete: tienes todo. Abre la mochila, pon los materiales en la manta y pulsa la tuerca.", "Blowtorch: you have everything. Open your backpack, put the materials on the mat and press the gear.", "喷枪：材料已齐。打开背包，把材料放在垫子上并点击齿轮。")
            : Nombre + ". " + T("Tienes: ", "You have: ", "你有：") + pide + ".", 5f);
            return false;
        }
        catch (Exception ex)
        {
            RLog.Warning("[Inge] hoja a mano: " + ex.Message);
            return true;
        }
    }
}
/// <summary>Va junto a la pieza del juego: cuando la carga, le pone la forma del soplete.</summary>
public class VistaSoplete : MonoBehaviour
{
    public VistaSoplete(IntPtr p) : base(p) { }

    public void Awake()
    {
        try
        {
            var r = GetComponent<Endnight.Rendering.AssetReferenceRenderable>();
            if (r == null)
                return;
            Action<Transform> a = Poner;
            r.AddOnRenderableLoadedListener(a, true);
        }
        catch (Exception ex)
        {
            RLog.Error("[Inge] vista: " + ex);
        }
    }

    private void Poner(Transform t)
    {
        try
        {
            if (t == null)
                return;
            if (t.parent == transform.parent)
            {
                t.localPosition = transform.localPosition;
                t.localRotation = transform.localRotation;
            }
            var ir = GetComponent<ItemRenderable>();
            if (ir == null || ir._itemId != Soplete.Id)
                return;
            var puesto = GetComponentInParent<InventoryLayoutItem>();
            var malla = Soplete.Malla;
            var mat = Soplete.Mat;
            MeshRenderer cuerpo = null, primero = null;
            foreach (var r in t.GetComponentsInChildren<MeshRenderer>(true))
                if (r.name == "Flask")
                    cuerpo = r;     // la tapa va primero y gira al abrirse: lo nuestro va en el cuerpo
            foreach (var r in t.GetComponentsInChildren<MeshRenderer>(true))
            {
                var f = r.GetComponent<MeshFilter>();
                if (f == null || r.name == "Fuego")
                    continue;
                if (primero == null && (cuerpo == null || r == cuerpo))
                {
                    primero = r;
                    f.sharedMesh = malla;
                    if (r.transform != t)
                    {
                        r.transform.localPosition = Vector3.zero;
                        r.transform.localRotation = Quaternion.identity;
                        r.transform.localScale = Vector3.one;
                    }
                }
                else
                {
                    r.enabled = false;
                    if (cuerpo != null)
                        f.sharedMesh = null;
                }
            }
            if (primero == null)
                return;
            var lod = t.GetComponentInChildren<LODGroup>(true);
            if (lod != null)
                lod.enabled = false;
            foreach (var c in t.GetComponentsInChildren<MeshCollider>(true))
                c.sharedMesh = malla;
            foreach (var r in t.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                r.enabled = false;
            bool otra = primero.sharedMaterial != mat;
            primero.sharedMaterial = mat;
            if (otra && puesto != null)
            {
                puesto.ForceNewVisuals(t);
                primero.sharedMaterial = mat;
            }
            if (puesto == null && LocalPlayer.Transform != null && transform.root == LocalPlayer.Transform.root)
                Soplete.Pieza = primero.transform;
        }
        catch (Exception ex) { RLog.Error("[Inge] poner soplete: " + ex); }
    }
}
