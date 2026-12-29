// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// Los minerales y lingotes que van en la mochila. Cada uno es copia de un objeto del juego que solo se guarda y se suelta, con otra forma.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Comun;
using RedLoader;
using Sons.Gameplay;
using Sons.Inventory;
using Sons.Items.Core;
using SonsSdk;
using TheForest.Utils;
using UnityEngine;
using static Comun.Idioma;
namespace Minerales;

internal sealed class Cosa
{
    internal int Id, Tope = 40;
    internal string Clave, Es, En, EsP, EnP, DeEs, DeEn, Malla, Monton;
    internal float Ancho = .17f, Fondo = .13f;
    internal Func<Material> Mat;
    internal ItemData Datos;
}
internal static class Cosas
{
    private const int Base = 454;
    internal const string Marca = "Minerales_";
    internal static readonly Color CCarbon = new(.030f, .030f, .034f), CCobre = new(.70f, .30f, .14f), CHierro = new(.50f, .50f, .52f), COro = new(.95f, .60f, .14f), CDiamante = new(.42f, .86f, .95f), CSolafita = new(1f, .74f, .30f), CAcero = new(.30f, .36f, .46f), CHierroVeta = new(.46f, .27f, .19f);
    internal static readonly Cosa[] Lista = {
        new() { Id = Motor.Carbon, Clave = "carbon", Malla = "carbon", Es = "Carbón", EsP = "Carbón", En = "Coal", EnP = "Coal", DeEs = "Combustible para la fundidora y el generador. Con hierro da acero.", DeEn = "Fuel for the smelter and the generator. With iron it makes steel.", Tope = 60, Ancho = .20f, Fondo = .18f, Mat = () => Modelos.Liso(CCarbon, .45f) },
        new() { Id = Motor.CobreCrudo, Clave = "crudo_cobre", Malla = "crudo", Es = "Mineral de cobre", EsP = "Minerales de cobre", En = "Copper ore", EnP = "Copper ore", DeEs = "Se funde en la fundidora.", DeEn = "Melt it in the smelter.", Mat = () => Modelos.Mat("crudo_cobre") },
        new() { Id = Motor.HierroCrudo, Clave = "crudo_hierro", Malla = "crudo", Es = "Mineral de hierro", EsP = "Minerales de hierro", En = "Iron ore", EnP = "Iron ore", DeEs = "Se funde en la fundidora.", DeEn = "Melt it in the smelter.", Mat = () => Modelos.Mat("crudo_hierro") },
        new() { Id = Motor.OroCrudo, Clave = "crudo_oro", Malla = "crudo", Es = "Mineral de oro", EsP = "Minerales de oro", En = "Gold ore", EnP = "Gold ore", DeEs = "Se funde en la fundidora.", DeEn = "Melt it in the smelter.", Mat = () => Modelos.Mat("crudo_oro") },
        new() { Id = Motor.Diamante, Clave = "diamante", Malla = "diamante", Es = "Diamante", EsP = "Diamantes", En = "Diamond", EnP = "Diamonds", DeEs = "El mejor filo para un arma, paneles solares y la punta del taladro.", DeEn = "The finest edge for a weapon, solar panels and the drill tip.", Tope = 20, Ancho = .16f, Fondo = .12f, Mat = () => Modelos.Liso(CDiamante, .96f, .25f) },
        new() { Id = Motor.Cobre, Clave = "cobre", Malla = "lingote", Monton = "lingotes", Es = "Lingote de cobre", EsP = "Lingotes de cobre", En = "Copper ingot", EnP = "Copper ingots", DeEs = "Cables, placas y pilas en la ensambladora. También recubre armas.", DeEn = "Wire, circuits and batteries at the assembler. Also coats weapons.", Ancho = .19f, Fondo = .19f, Mat = () => Modelos.Liso(CCobre, .72f, .45f) },
        new() { Id = Motor.Hierro, Clave = "hierro", Malla = "lingote", Monton = "lingotes", Es = "Lingote de hierro", EsP = "Lingotes de hierro", En = "Iron ingot", EnP = "Iron ingots", DeEs = "Armas y picos en el yunque. Con carbón, en el horno eléctrico, da acero.", DeEn = "Weapons and pickaxes at the anvil. With coal, in the electric furnace, it makes steel.", Ancho = .19f, Fondo = .19f, Mat = () => Modelos.Liso(CHierro, .66f, .45f) },
        new() { Id = Motor.Oro, Clave = "oro", Malla = "lingote", Monton = "lingotes", Es = "Lingote de oro", EsP = "Lingotes de oro", En = "Gold ingot", EnP = "Gold ingots", DeEs = "Placas base y paneles en la ensambladora; monedas y armas rápidas en el yunque.", DeEn = "Circuits and panels at the assembler; coins and fast weapons at the anvil.", Ancho = .19f, Fondo = .19f, Mat = () => Modelos.Liso(COro, .80f, .45f) },
        new() { Id = Motor.Acero, Clave = "acero", Malla = "lingote", Monton = "lingotes", Es = "Lingote de acero", EsP = "Lingotes de acero", En = "Steel ingot", EnP = "Steel ingots", DeEs = "Sale del horno eléctrico, con hierro y carbón. Mejora las máquinas.", DeEn = "Made in the electric furnace from iron and coal. Upgrades machines.", Ancho = .19f, Fondo = .19f, Mat = () => Modelos.Liso(CAcero, .82f, .55f) } };

    internal static Cosa De(int id)
    {
        foreach (var c in Lista) if (c.Id == id) return c;
        return null;
    }

    private static readonly Dictionary<string, Mesh> _una = new();

    internal static Mesh Malla(string n)
    {
        if (_una.TryGetValue(n, out var m) && m != null)
            return m;
        var g = Modelos.Poner(null, n);
        m = g.GetComponentInChildren<MeshFilter>().sharedMesh;
        UnityEngine.Object.Destroy(g);
        return _una[n] = m;
    }

    private static Texture2D Icono(string n) => Modelos.Tex("icono_" + n, false);

    // ---------- registrar: una vez por juego abierto ----------
    private static GameObject _guardado;
    private static IntPtr _puesta;

    private static void Registrar(Cosa o)
    {
        if (o.Datos == null)
        {
            var c = ItemDatabaseManager.ItemById(Base);
            var d = UnityEngine.Object.Instantiate(c);
            d.name = d._name = d._editorName = Marca + o.Clave;
            d.hideFlags = HideFlags.DontUnloadUnusedAsset;
            d._id = o.Id;
            d._maxAmount = o.Tope;
            d._hasFirstLook = false;
            d._playFirstLookAtBeforeEveryEquip = false;
            d._aliases = new();
            d._tags = new();
            d._allowQuickSelect = false;
            d._canBeHotKeyed = false;
            d._type = Sons.Items.Core.Types.Droppable;
            d._usedStatEffect = Array.Empty<StatEffect>();
            var u = d._uiData;
            u._itemId = o.Id;
            u._title = T(o.Es, o.En);
            u._titlePlural = T(o.EsP, o.EnP);
            u._translationKey = "MINERALES_" + o.Clave.ToUpperInvariant();
            u._description = T(o.DeEs, o.DeEn);
            u._leftClick = ItemUiData.LeftClickCommands.none;
            u._rightClick = ItemUiData.RightClickCommands.None;
            u._icon = Icono(o.Clave);
            u._outlineIcon = Icono(o.Clave + "_borde");
            d._heldPrefab = Copia(c._heldPrefab.gameObject, o, 1).transform;
            d._pickupPrefab = Copia(c._pickupPrefab.gameObject, o, 1).transform;
            d._propPrefab = null;
            foreach (var r in d._heldPrefab.GetComponentsInChildren<ItemRenderable>(true))
            {
                r.transform.localPosition = Vector3.zero;
                r.transform.localRotation = Quaternion.identity;
            }
            var k = d._pickupPrefab.GetComponent<PickUp>();
            if (k != null)
                k._itemId = o.Id;
            foreach (var l in d._pickupPrefab.GetComponentsInChildren<Sons.Gui.Input.LinkUiElement>(true))
                l._texture = u._icon;
            var h = d._heldPrefab.GetComponent<TheForest.Items.Inventory.HeldItemIdentifier>();
            if (h != null)
                h._itemId = o.Id;
            var e = d._pickupPrefab.GetComponent<BoltEntity>();
            if (e != null)
            {
                e._prefabId = o.Id;
                SonsSdk.Networking.EntityManager.RegisterPrefab(e, null);
            }
            o.Datos = d;
        }
        if (ItemTools.IsItemRegistered(o.Id))
            return;
        ItemTools.RegisterItem(o.Datos, true);
        try
        {
            o.Datos._uiData._titlePlural = T(o.EsP, o.EnP);
            LocalizationTools.ItemsTable.AddEntry(o.Datos._uiData._translationKey + "_PLURAL", T(o.EsP, o.EnP));
        }
        catch { }
    }

    private static GameObject Copia(GameObject g, Cosa o, float escala)
    {
        var c = UnityEngine.Object.Instantiate(g, _guardado.transform);
        c.name = Marca + o.Clave + "_" + g.name.Split('(')[0];
        foreach (var r in c.GetComponentsInChildren<ItemRenderable>(true))
        {
            r._itemId = o.Id;
            if (escala > 0)
                r.transform.localScale = Vector3.one * escala;
            if (r.GetComponent<VistaCosa>() == null)
                r.gameObject.AddComponent<VistaCosa>();
        }
        foreach (var l in c.GetComponentsInChildren<ItemLocatorTag>(true))
        {
            l._itemId = o.Id;
            l._name = Marca + o.Clave;
        }
        return c;
    }

    /// <summary>En cada partida, antes de cargarla: el jugador es nuevo y la partida tiene que encontrar los objetos.</summary>
    internal static void EnElMundo()
    {
        if (LocalPlayer.Transform == null
            || LocalPlayer.Inventory == null
            || _puesta == LocalPlayer.Transform.Pointer)
            return;
        Ingenieria.Obra.Modelos_();
        if (ItemDatabaseManager.ItemById(Base) == null)
            return;
        _puesta = LocalPlayer.Transform.Pointer;
        if (_guardado == null)
        {
            _guardado = new GameObject("MineralesObjetos");
            _guardado.SetActive(false);
            UnityEngine.Object.DontDestroyOnLoad(_guardado);
            _guardado.hideFlags = HideFlags.HideAndDontSave;
        }
        var ip = LocalPlayer.Inventory.InventoryProps;
        string sin = "";
        foreach (var o in Lista) try
            {
                Registrar(o);
                var g = ItemTools.GetInventoryLayoutItemGroup(Base);
                var m = Copia(g.gameObject, o, 0).GetComponent<InventoryLayoutItemGroup>();
                m._itemId = o.Id;
                m._itemData = o.Datos;
                m._startDisabled = false;
                m.gameObject.SetActive(true);
                m.transform.SetParent(g.transform.parent, false);
                foreach (var p in m._layoutItems.ToArray())
                    foreach (var r in p.GetComponentsInChildren<ItemRenderable>(true))
                    {
                        var t = r.transform;
                        t.SetPositionAndRotation(m.transform.position, m.transform.rotation);
                        var a = t.parent.lossyScale;
                        var b = m.transform.lossyScale;
                        t.localScale = new Vector3(b.x / a.x, b.y / a.y, b.z / a.z);
                    }
                foreach (var e in m.GetComponentsInChildren<InventoryEdibleItem>(true))
                    e._shouldAnimate = false;
                Manos(ip, o.Id);
                if (!Casilla(o.Id, o.Ancho, o.Fondo)) sin += " " + o.Clave;
            }
            catch (Exception ex) { RLog.Error($"[Minas] {o.Clave}: {ex}"); }
        RLog.Msg($"[Minas] objetos puestos: {Lista.Length}{(sin == "" ? "" : "; sin casilla en la manta:" + sin)}");
    }

    internal static void Manos(Sons.Player.InventoryProps ip, int solo = 0)
    {
        if (ip?._propDefinitions == null)
            return;
        Transform t = null;
        var hay = new HashSet<int>();
        foreach (var d in ip._propDefinitions)
        {
            hay.Add(d._itemId);
            if (d._itemId == Base)
                t = d._heldLocator;
        }
        if (t != null)
            foreach (var o in Lista)
                if ((solo == 0 || solo == o.Id) && !hay.Contains(o.Id))
                    ip._propDefinitions.Add(new Sons.Player.InventoryProps.PropDefinition { _heldLocator = t, _itemId = o.Id });
    }

    private static bool Casilla(int id, float ancho, float fondo)
    {
        try
        {
            var m = AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(a => a.GetName().Name == "ExtraMat")?.GetType("ExtraMat.Mat")?.GetMethod("Reserve");
            return m != null && (bool)m.Invoke(null, new object[] { id, "Minerales", ancho, fondo });
        }
        catch (Exception ex)
        {
            RLog.Error("[Minas] manta: " + ex.Message);
            return false;
        }
    }

    internal static void Olvidar() => _puesta = IntPtr.Zero;

    internal static int Tengo(int id)
    {
        try { return LocalPlayer.Inventory.AmountOf(id); } catch { return 0; }
    }

    internal static bool Quitar(int id, int n)
    {
        var inv = LocalPlayer.Inventory;
        int van = 0;
        while (van < n && inv.RemoveItem(id, 1))
            van++;
        if (van == n)
            return true;
        Dar(id, van);
        return false;
    }

    /// <summary>Lo recibe este jugador. Lo que no le quepa queda en el suelo.</summary>
    internal static void Dar(int id, int n)
    {
        if (n <= 0)
            return;
        try
        {
            var inv = LocalPlayer.Inventory;
            int van = 0;
            while (van < n && inv.AddItem(id, 1, true, false, null))
                van++;
            if (van >= n)
                return;
            var pf = ItemTools.GetPickupPrefab(id);
            if (pf == null)
                return;
            var y = LocalPlayer.Transform;
            for (int i = van; i < n && i < van + 30; i++)
            {
                var p = y.position + y.forward * (.9f + .05f * (i % 6)) + y.right * (i / 6 * .2f - .5f) + Vector3.up;
                if (BoltNetwork.isRunning && pf.GetComponent<BoltEntity>() != null)
                    BoltNetwork.Instantiate(pf.gameObject, p, Quaternion.identity);
                else
                    UnityEngine.Object.Instantiate(pf.gameObject, p, Quaternion.identity).SetActive(true);
            }
        }
        catch (Exception ex)
        {
            RLog.Warning("[Minas] dar: " + ex.Message);
        }
    }
}
/// <summary>Va junto a la pieza del juego: cuando la carga, le pone la forma de la nuestra.</summary>
public class VistaCosa : MonoBehaviour
{
    public VistaCosa(IntPtr p) : base(p) { }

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
            RLog.Error("[Minas] vista: " + ex);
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
            var o = ir == null ? null : Cosas.De(ir._itemId);
            if (o == null)
                return;
            var puesto = GetComponentInParent<InventoryLayoutItem>();
            var malla = Cosas.Malla(o.Monton != null && puesto != null ? o.Monton : o.Malla);
            var mat = o.Mat();
            MeshRenderer primero = null;
            foreach (var r in t.GetComponentsInChildren<MeshRenderer>(true))
            {
                var f = r.GetComponent<MeshFilter>();
                if (f == null)
                    continue;
                if (primero == null)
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
                    r.enabled = false;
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
                if (primero.sharedMaterial != mat)
                {
                    primero.sharedMaterial = mat;
                    puesto.ForceNewVisuals(t);
                    if (primero.sharedMaterial != mat)
                        primero.sharedMaterial = mat;
                }
            }    // recién conseguido, el juego lo tiene con brillo de nuevo y devuelve el aspecto de antes
#if PRUEBA
            RLog.Msg($"[Minas] vista {o.Clave} en {transform.root.name}/{transform.parent?.name} pieza {primero.name}: otra {otra} puesto {puesto != null} queda {primero.sharedMaterial?.name}");
#endif
        }
        catch (Exception ex) { RLog.Error("[Minas] poner: " + ex); }
    }
}
