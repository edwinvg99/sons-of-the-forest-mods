// SOLO PARA PRUEBAS (-p:Prueba=si). Órdenes: UserData/Agro_Orden.txt, separadas por ;
#if PRUEBA
using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using RedLoader;
using Sons.Items.Core;
using SonsSdk;
using TheForest.Utils;
using UnityEngine;
namespace Agricultura;

internal static partial class Prueba
{
    private static float _fov;
    private static int _apunta;
    /// <summary>La mochila con la visión de fábrica y el cursor sobre un objeto, sin tocar el ajuste de Nebula ni el ratón.</summary>
    private static bool _cam;

    public static void Camara()
    {
        if (_fov <= 0f)
            return;
        try
        {
            var cc = LocalPlayer.Inventory._inventoryCutscene._inventoryCameraController;
            cc._camera.fieldOfView = _fov;
            if (_apunta == 0)
                return;
            foreach (var g in LocalPlayer.Transform.GetComponentsInChildren<Sons.Inventory.InventoryLayoutItemGroup>())
                if (g._itemId == _apunta)
                {
                    var cu = cc._inventoryCursorController;
                    var r = g.GetComponentsInChildren<Renderer>().FirstOrDefault(x => x.enabled);
                    if (r == null)
                        continue;
                    var pt = cc._panTarget;
                    var q0 = r.bounds.center;
                    pt.position = new Vector3(q0.x, pt.position.y, q0.z);
                    cu._cursorTransform.position = q0 + Vector3.up * .05f;
                    cc._cursorMovedThisFrame = true;
                }
        }
        catch
        {
            _fov = 0f;
        }
    }

    // vista: qué recibe la cámara de la mochila y hasta dónde llega. Con "vista x y" se le dice que el cursor está en ese punto de la pantalla, como si lo moviera el ratón.
    private static Vector2? _punto;
    private static Vector3 _llega;
    private static int _panes, _tilts, _ups;
    private static bool _vistaPuesta;

    public static void PanAntes(Sons.Inventory.InventoryCameraController __instance, ref Vector3 mouseViewportCoords)
    {
        if (_fov > 0)
            __instance._camera.fieldOfView = _fov;
        _panes++;
        _llega = mouseViewportCoords;
        if (_punto is Vector2 v)
            mouseViewportCoords = new Vector3(v.x, v.y, mouseViewportCoords.z);
    }

    public static void TiltAntes(ref Vector3 mouseViewportCoords)
    {
        _tilts++;
        if (_punto is Vector2 v)
            mouseViewportCoords = new Vector3(v.x, v.y, mouseViewportCoords.z);
    }

    public static void UpAntes(Sons.Inventory.InventoryCameraController __instance)
    {
        _ups++;
        if (PruebaCocina_Ficha != 0 && LocalPlayer.Inventory.GetItemInstanceOfType(PruebaCocina_Ficha) is { } fi)
        {
            _hud = _hud != null
            ? _hud
            : Resources.FindObjectsOfTypeAll<HudGui>().First(x => x.gameObject.scene.IsValid());
            _hud.ShowInventoryItemInfo(fi, false, -1);
        }
        if (_ir is not Vector2 m)
            return;
        var ra = LocalPlayer.Inventory._inventoryCutscene._inventoryLayoutItemGroups[0].transform.parent;
        var cu = __instance._inventoryCursorController._cursorTransform;
        var p = ra.InverseTransformPoint(cu.position);
        var q = Vector2.MoveTowards(new Vector2(p.x, p.z), m, _irVel * Time.unscaledDeltaTime);
        var w = ra.TransformPoint(new Vector3(q.x, p.y, q.y));
        var v = __instance._camera.WorldToViewportPoint(w);
        if (v.x < 0 || v.x > 1 || v.y < 0 || v.y > 1)
        {
            var rr = __instance._camera.ViewportPointToRay(new Vector3(Mathf.Clamp01(v.x), Mathf.Clamp01(v.y), 0));
            var o = ra.InverseTransformPoint(rr.origin);
            var d = ra.InverseTransformDirection(rr.direction);
            float k = (p.y - o.y) / d.y;
            w = ra.TransformPoint(new Vector3(o.x + d.x * k, p.y, o.z + d.z * k));
        }
        cu.position = w;
        __instance._cursorMovedThisFrame = true;
        if ((q - m).sqrMagnitude < .000001f && v.x >= 0 && v.x <= 1 && v.y >= 0 && v.y <= 1)
            _ir = null;
    }

    // cursor x z velocidad: lleva el cursor de la mochila a ese punto, sin poder salirse de la pantalla, como con el ratón
    internal static int PruebaCocina_Ficha;
    private static HudGui _hud;
    private static Vector2? _ir;
    private static float _irVel;
    // mueve dx dy segundos: el cursor de la mochila recibe el mismo desplazamiento que le daría el ratón
    private static Vector2 _delta;
    private static float _deltaHasta;
    private static bool _mueve;

    public static void CursorAntes(Sons.Inventory.InventoryCursorController __instance)
    {
        if (Time.unscaledTime < _deltaHasta)
        {
            __instance._cursorDelta = _delta;
            __instance._movementDirection = new Vector3(_delta.x, 0, _delta.y);
            __instance._cursorMovedThisFrame = true;
        }
    }

    private static void Vista(Sons.Inventory.InventoryCameraController cc, Transform ra)
    {
        var c = cc._camera;
        string Suelo(float x, float y)
        {
            var r = c.ViewportPointToRay(new Vector3(x, y, 0));
            var o = ra.InverseTransformPoint(r.origin);
            var d = ra.InverseTransformDirection(r.direction);
            if (d.y > -.01f)
                return "cielo";
            float k = -o.y / d.y;
            return $"({o.x + d.x * k:F2}, {o.z + d.z * k:F2})";
        }
        Dice($"vista tope {cc._bottomAnchor.localPosition.ToString("F2")} arriba {cc._topAnchor.localPosition.ToString("F2")} izq {cc._leftAnchor.localPosition.ToString("F2")} meta {cc._panTarget.localPosition.ToString("F2")} vel {cc._panningVelocity.ToString("F2")} punto {_punto} llega {_llega.ToString("F2")} (pan {_panes} tilt {_tilts} cuadros {_ups}); enfoque {ra.InverseTransformPoint(cc._panTarget.position).ToString("F2")} cámara {ra.InverseTransformPoint(c.transform.position).ToString("F2")} giro {(Quaternion.Inverse(ra.rotation) * c.transform.rotation).eulerAngles.ToString("F0")} visión {c.fieldOfView:F0}; suelo ai {Suelo(0, 1)} ad {Suelo(1, 1)} bi {Suelo(0, 0)} bd {Suelo(1, 0)} centro {Suelo(.5f, .5f)}; cursor {ra.InverseTransformPoint(cc._inventoryCursorController._cursorTransform.position).ToString("F2")} pantalla {c.WorldToViewportPoint(cc._inventoryCursorController._cursorTransform.position).ToString("F2")} pausa {cc._cameraMovementIsPaused} encima {cc._isOverItem} movido {cc._cursorMovedThisFrame}");
    }

    private static bool _lupa;

    public static void LupaSi()
    {
        _lupa = true;
    }

    public static void LupaNo()
    {
        _lupa = false;
    }

    public static void LupaB(System.Reflection.MethodBase __originalMethod, object[] __args, bool __result)
    {
        if (_lupa)
            RLog.Msg($"[Agro]     ? {__originalMethod.DeclaringType.Name}.{__originalMethod.Name}({string.Join(", ", __args.Select(x => x?.ToString() ?? "nada"))}) = {__result}");
    }

    public static void LupaI(System.Reflection.MethodBase __originalMethod, object[] __args, int __result)
    {
        if (_lupa)
            RLog.Msg($"[Agro]     ? {__originalMethod.DeclaringType.Name}.{__originalMethod.Name}({string.Join(", ", __args.Select(x => x?.ToString() ?? "nada"))}) = {__result}");
    }

    public static void Sigue(System.Reflection.MethodBase __originalMethod, object[] __args)
    {
        try
        {
            RLog.Msg($"[Agro]   > {__originalMethod.Name}({string.Join(", ", __args.Select(x => x is Sons.Inventory.ItemInstance i ? "objeto " + i._itemID : x?.ToString() ?? "nada"))})");
        }
        catch (Exception ex)
        {
            RLog.Msg("[Agro]   > " + __originalMethod.Name + " " + ex.Message);
        }
    }

    internal static bool SinArmar;
    private static string U(string n) =>
        Path.Combine(Application.dataPath, "..", "UserData", n);
    private static float F(string s) =>
    float.Parse(s, CultureInfo.InvariantCulture);
    private static void Dice(string m) => RLog.Msg("[Agro] " + m);

    internal static void Paso()
    {
        if (_rastro > Time.time) Rastro();
        if (!File.Exists(U("Agro_Orden.txt")))
            return;
        string l;
        try
        {
            l = File.ReadAllText(U("Agro_Orden.txt")).Trim();
            File.Delete(U("Agro_Orden.txt"));
        }
        catch
        {
            return;
        }
        foreach (var x in l.Split(';'))
            try
            {
                Una(x.Trim());
            }
            catch (Exception ex)
            {
                RLog.Error($"[Agro] '{x}': {ex}");
            }
    }

    internal static void Arbol(Transform t, string s = "", int hondo = 0)
    {
        var sb = new StringBuilder();
        foreach (var c in t.GetComponents<Component>())
            if (c != null)
            {
                var n = c.GetIl2CppType().Name;
                if (n != "Transform")
                    sb.Append(n).Append(' ');
            }
        Dice($"{s}{t.name} p{t.localPosition.ToString("F3")} r{t.localEulerAngles.ToString("F0")} e{t.localScale.x:F2} {(t.gameObject.activeSelf ? "" : "(apagado) ")}: {sb}");
        if (hondo > 6)
            return;
        for (int i = 0; i < t.childCount; i++)
            Arbol(t.GetChild(i), s + "  ", hondo + 1);
    }

    private static void Una(string l)
    {
        if (l == "titulo")
        {
            if (!Environment.CommandLine.Contains("999000001") || BoltNetwork.isRunning)
            {
                Dice("no es el mundo de prueba");
                return;
            }
            Sons.Gui.PauseMenu.QuitToTitleSkipConfirm();
            Dice("saliendo al menú");
            return;
        }
        if (l == "entrar")
        {
            var lm = Resources.FindObjectsOfTypeAll<Sons.Gui.LoadMenu>().First(x => x.name == "SinglePlayerLoadPanel");
            lm.LoadSlotActivated(999000001, Sons.Save.SaveGameManager.GetData<Sons.Save.GameStateData>(Sons.Save.SaveGameType.SinglePlayer, 999000001));
            Dice("entrando al mundo de prueba");
            return;
        }
        if (l == "" || OrdenRed(l) || OrdenKelvin(l)) return;
        var a = l.Split(' ');
        var inv = LocalPlayer.Inventory;
        switch (a[0])
        {
            case "arbol":
                {
                    var d = ItemDatabaseManager.ItemById(int.Parse(a[1]));
                    Dice($"{d._name} tipo {d._type} ranura {d._equipmentSlot} anims {string.Join(",", d._equippedAnimVars.ToArray())} gui {d._guiType} máx {d._maxAmount} izq {d._uiData._leftClick} der {d._uiData._rightClick}");
                    foreach (var p in new[] { d._heldPrefab, d._pickupPrefab, d._propPrefab })
                        if (p != null)
                            Arbol(p);
                    break;
                }
            case "mesa2":       // pone los ingredientes en la mesa y fabrica, con la mochila abierta
                {
                    var f = GameState.CraftingSystem;
                    foreach (var x in a.Skip(1))
                    {
                        var it = inv.GetItemInstanceOfType(int.Parse(x));
                        inv.RemoveItem(int.Parse(x), 1, false, false, false, it);
                        f.AddIngredient(it);
                    }
                    f.RefreshAvailableRecipes(false);
                    Dice($"recetas posibles {string.Join(",", f._availableRecipes.ToArray().Select(r => r.Name))}");
                    break;
                }
            case "fabrica": Dice($"fabricar: {GameState.CraftingSystem.TryCombineIngredients()}"); break;
            case "punto":
                {
                    var cam = Camera.allCameras.FirstOrDefault(c => c.isActiveAndEnabled);
                    var cu = cam.WorldToScreenPoint(UnityEngine.Object.FindObjectOfType<Sons.Inventory.InventoryCursorController>()._cursorTransform.position);
                    foreach (var g in LocalPlayer.Transform.GetComponentsInChildren<Sons.Inventory.InventoryLayoutItem>())
                    {
                        if (g.GetComponentInParent<Sons.Inventory.InventoryLayoutItemGroup>()?._itemId != int.Parse(a[1]))
                            continue;
                        var p = cam.WorldToScreenPoint(g.GetComponentsInChildren<Renderer>().First(r => r.enabled).bounds.center);
                        Dice($"punto {p.x:F0} {p.y:F0} raton {cu.x:F0} {cu.y:F0} señala {LocalPlayer.Inventory._hoveredItem?._itemID} letrero {Comun.ParaQue.Viendo} {Comun.ParaQue.Texto_}");
                        break;
                    }
                    break;
                }
            case "dale": LocalPlayer.Inventory.AddItem(int.Parse(a[1]), a.Length > 2 ? int.Parse(a[2]) : 1); break;
            case "misitio":
                {
                    foreach (var g in LocalPlayer.Transform.GetComponentsInChildren<Sons.Inventory.InventoryLayoutItemGroup>(true))
                        if (g._itemId == Azada.Id)
                        {
                            g.transform.localPosition = new(F(a[1]), F(a[2]), F(a[3]));
                            g.transform.localEulerAngles = new(F(a[4]), F(a[5]), F(a[6]));
                            if (a.Length > 7)
                                Arbol(g.transform);
                        }
                    break;
                }
            case "raton":
                foreach (var g in LocalPlayer.Transform.GetComponentsInChildren<Sons.Inventory.InventoryLayoutItemGroup>(true))
                    if (a.Skip(1).Contains(g._itemId.ToString()))
                        Dice($"{g.name} activo {g.gameObject.activeInHierarchy} zonas {string.Join(",", g.GetComponentsInChildren<Collider>(true).Select(c => c.GetIl2CppType().Name + ":" + (c.enabled ? "sí" : "no") + ":" + c.gameObject.layer))}");
                break;
            case "apunta":
                {
                    foreach (var g in LocalPlayer.Transform.GetComponentsInChildren<Sons.Inventory.InventoryLayoutItem>())
                    {
                        if (g.GetComponentInParent<Sons.Inventory.InventoryLayoutItemGroup>()?._itemId != int.Parse(a[1]))
                            continue;
                        var cam = Camera.allCameras.FirstOrDefault(c => c.isActiveAndEnabled);
                        var b = g.GetComponentsInChildren<Renderer>().First(r => r.enabled).bounds;
                        int n = 0, si = 0;
                        for (float x = .1f; x < 1f; x += .1f)
                            for (float z = .1f; z < 1f; z += .1f)
                            {
                                var q = new Vector3(Mathf.Lerp(b.min.x, b.max.x, x), b.center.y, Mathf.Lerp(b.min.z, b.max.z, z));
                                n++;
                                if (Physics.Raycast(cam.transform.position, q - cam.transform.position, out var h, 10f, 1 << 23, QueryTriggerInteraction.Collide)
                                && h.collider.transform.IsChildOf(g.transform))
                                    si++;
                            }
                        Dice($"rayo a {a[1]} con {cam.name}: {si} de {n}");
                    }
                    break;
                }
            case "busca":
                {
                    int n = 0;
                    foreach (var x in Resources.FindObjectsOfTypeAll<Transform>())
                        if (x.name.IndexOf(a[1], StringComparison.OrdinalIgnoreCase) >= 0
                        && x.position.sqrMagnitude > 1f
                        && x.gameObject.scene.IsValid()
                        && n++ < 14)
                            Dice($"{x.name} {x.position.ToString("F0")}");
                    break;
                }
            case "donde": Dice($"estoy en {LocalPlayer.Transform.position.ToString("F1")}"); break;
            case "ir":
                LocalPlayer.SetPosition(new Vector3(F(a[1]), F(a[2]), F(a[3])));
                LocalPlayer.Rigidbody.velocity = Vector3.zero;
                break;
            case "parches":
                foreach (var m in HarmonyLib.Harmony.GetAllPatchedMethods())
                {
                    string q = m.DeclaringType?.Name ?? "";
                    if (!(q.Contains("Inventory") || q.Contains("ItemInstance") || q.Contains("ItemData")))
                        continue;
                    var i = HarmonyLib.Harmony.GetPatchInfo(m);
                    Dice($"{q}.{m.Name}: {string.Join(", ", i.Prefixes.Concat(i.Postfixes).Concat(i.Transpilers).Select(x => x.owner).Distinct())}");
                }
                break;
            case "topes":
                foreach (var x in a.Skip(1))
                {
                    int id = int.Parse(x);
                    Dice($"{x}: tope {inv.GetMaxAmountOf(id)} datos {ItemDatabaseManager.ItemById(id)._maxAmount} tengo {inv.AmountOf(id)}/{inv.AmountOf(id, true, true)}");
                }
                break;
            case "guarda": inv.StashRightHandItem(false, true, a.Length > 1); break;
            case "mano2":
                {
                    var it = inv.GetItemInstanceOfType(int.Parse(a[1]));
                    Dice($"equipar ejemplar {a[1]}: {it != null
                    && inv.TryEquip(it, false, true, new Il2CppSystem.Nullable<EquipmentSlot>(), false, false)}");
                    break;
                }
            case "sigue":
                {
                    var h = new HarmonyLib.Harmony("agro.sigue");
                    var y = typeof(TheForest.Items.Inventory.PlayerInventory);
                    foreach (var n in new[] { "DropItemInternal", "UnequipItemAtSlot", "DropHeldOnlyItem", "AddItem", "StashRightHandItem", "StashHeldItems", "DropRightHandItem", "MemorizeItem" })
                    {
                        var m = HarmonyLib.AccessTools.GetDeclaredMethods(y).Find(x => x.Name == n);
                        if (m != null)
                            h.Patch(m, prefix: new HarmonyLib.HarmonyMethod(typeof(Prueba), nameof(Sigue)));
                    }
                    Dice("siguiendo");
                    break;
                }
            case "espacio":
                foreach (var x in a.Skip(1))
                {
                    int id = int.Parse(x);
                    var mg = inv._itemInstanceManager;
                    Dice($"{x}: cabe {inv.HasRoomFor(id, 1)} libre {inv.GetAvailableSpaceForItem(id)} tengo {inv.AmountOf(id)} guardados {mg.GetItemCount(id)} mano {inv.RightHandItem?._itemID}");
                }
                break;
            case "dato":
                foreach (var x in a.Skip(1))
                {
                    var d = ItemDatabaseManager.ItemById(int.Parse(x));
                    Dice($"{x} {d._name}: " + string.Join(" ", typeof(ItemData).GetProperties().Where(q => q.PropertyType == typeof(bool) && q.Name.StartsWith("_")).Where(q => (bool)q.GetValue(d)).Select(q => q.Name)) + $" cajón {d._quickSelectSlot}");
                }
                break;
            case "cajones":
                {
                    var qs = inv._quickSlots;
                    Dice($"cajones {qs?.Count}: " + (qs == null ? "" : string.Join(" ", qs.ToArray().Select(q => q?.ToString()))));
                    break;
                }
            case "sinparche":
                {
                    int n = 0;
                    foreach (var m in HarmonyLib.Harmony.GetAllPatchedMethods().ToArray())
                    {
                        string q = m.DeclaringType?.Name ?? "";
                        if (a.Length > 2 && !(q + "." + m.Name).Contains(a[2]))
                            continue;
                        var i = HarmonyLib.Harmony.GetPatchInfo(m);
                        foreach (var o in i.Prefixes.Concat(i.Postfixes).Select(x => x.owner).Distinct().Where(o => o.Contains(a[1])).ToArray())
                        {
                            new HarmonyLib.Harmony("agro.quita").Unpatch(m, HarmonyLib.HarmonyPatchType.All, o);
                            n++;
                        }
                    }
                    Dice($"quitados {n} de {a[1]}");
                    break;
                }
            case "lupa":
                {
                    var h = new HarmonyLib.Harmony("agro.lupa");
                    int n = 0;
                    foreach (var y in new[] { typeof(TheForest.Items.Inventory.PlayerInventory), typeof(ItemData), typeof(Sons.Inventory.ItemInstance), typeof(Sons.Inventory.ItemInstanceManager) })
                        foreach (var m in HarmonyLib.AccessTools.GetDeclaredMethods(y))
                        {
                            if (m.IsGenericMethod
    || m.IsStatic && y != typeof(TheForest.Items.Inventory.PlayerInventory)
    || !(m.ReturnType == typeof(bool) || m.ReturnType == typeof(int))
    || m.GetParameters().Any(q => q.ParameterType.IsByRef || q.ParameterType.IsGenericType)
    || m.Name.StartsWith("get__")
    || m.Name.Contains("ISave")
    || m.Name.StartsWith("Equals")
    || m.Name == "TryEquip")
                                continue;
                            try
                            {
                                h.Patch(m, postfix: new HarmonyLib.HarmonyMethod(typeof(Prueba), m.ReturnType == typeof(bool) ? nameof(LupaB) : nameof(LupaI)));
                                n++;
                            }
                            catch { }
                        }
                    var u = HarmonyLib.AccessTools.Method(typeof(TheForest.Items.Inventory.PlayerInventory), "UnequipItemAtSlot");
                    h.Patch(u, prefix: new HarmonyLib.HarmonyMethod(typeof(Prueba), nameof(LupaSi)), postfix: new HarmonyLib.HarmonyMethod(typeof(Prueba), nameof(LupaNo)));
                    Dice($"lupa en {n}");
                    break;
                }
            case "lista":
                {
                    var ic = inv._inventoryCutscene;
                    var lg = ic._inventoryLayoutItemGroups;
                    string r = "";
                    for (int i = 0; i < lg.Count; i++)
                        if (lg[i] != null && (lg[i]._itemId == Azada.Id || lg[i]._itemId == 431))
                            r += lg[i].name + " ";
                    Dice($"lista de {lg.Count}: {r}");
                    if (a.Length > 1)
                    {
                        ic.ToggleItemColliders();
                        Dice("zonas alternadas");
                    }
                    break;
                }
            case "cerca":
                foreach (var g in LocalPlayer.Transform.GetComponentsInChildren<Sons.Inventory.InventoryLayoutItem>(true))
                    if (a.Skip(1).Contains(g.GetComponentInParent<Sons.Inventory.InventoryLayoutItemGroup>(true)?._itemId.ToString()))
                        g._colliderActivationRange = 99f;
                break;
            case "encima":
                foreach (var g in LocalPlayer.Transform.GetComponentsInChildren<Sons.Inventory.InventoryLayoutItem>())
                    if (g.GetComponentInParent<Sons.Inventory.InventoryLayoutItemGroup>()?._itemId == int.Parse(a[1]))
                    {
                        g.OnMouseEnter();
                        g.OnMouseOver();
                        Dice($"encima de {a[1]}: resaltado {g.IsHighlighted}");
                    }
                break;
            case "vista":
                {
                    var cc = inv._inventoryCutscene._inventoryCameraController;
                    if (!_vistaPuesta)
                    {
                        _vistaPuesta = true;
                        var h = new HarmonyLib.Harmony("agro.vista");
                        var y = typeof(Sons.Inventory.InventoryCameraController);
                        h.Patch(HarmonyLib.AccessTools.Method(y, "ApplyCameraPan"), prefix: new HarmonyLib.HarmonyMethod(typeof(Prueba), nameof(PanAntes)));
                        h.Patch(HarmonyLib.AccessTools.Method(y, "ApplyCameraTilt"), prefix: new HarmonyLib.HarmonyMethod(typeof(Prueba), nameof(TiltAntes)));
                        h.Patch(HarmonyLib.AccessTools.Method(y, "Update"), prefix: new HarmonyLib.HarmonyMethod(typeof(Prueba), nameof(UpAntes)));
                    }
                    if (a.Length > 2)
                        _punto = new Vector2(F(a[1]), F(a[2]));
                    else if (a.Length > 1)
                        _punto = null;
                    Vista(cc, inv._inventoryCutscene._inventoryLayoutItemGroups[0].transform.parent);
                    break;
                }
            case "mueve":
                {
                    if (!_mueve)
                    {
                        _mueve = true;
                        new HarmonyLib.Harmony("agro.mueve").Patch(HarmonyLib.AccessTools.Method(typeof(Sons.Inventory.InventoryCursorController), "LastUpdate"), prefix: new HarmonyLib.HarmonyMethod(typeof(Prueba), nameof(CursorAntes)));
                    }
                    _delta = new Vector2(F(a[1]), F(a[2]));
                    _deltaHasta = Time.unscaledTime + F(a[3]);
                    break;
                }
            case "entrada":
                {
                    var m = UnityEngine.InputSystem.Mouse.current;
                    var cu = inv._inventoryCutscene._inventoryCameraController._inventoryCursorController;
                    var vm = inv._inventoryCutscene._virtualMouse;
                    Dice($"ratón {m?.name} activo {m?.enabled} posición {m?.position.ReadValue().ToString("F0")} foco {Application.isFocused} fondo {UnityEngine.InputSystem.InputSystem.settings.backgroundBehavior} pantalla {Screen.width}x{Screen.height} bloqueo {Cursor.lockState}; delta {cu._cursorDelta.ToString("F2")} dirección {cu._movementDirection.ToString("F2")} virtual {vm?.name} {vm?.enabled} {vm?.virtualMouse?.position.ReadValue().ToString("F0")} últ {inv._inventoryCutscene._inventoryCameraController._lastScreenMousePosition.ToString("F1")}");
                    break;
                }
            case "tcursor":    // tcursor cog | <id> [i]: lleva el cursor de la mochila encima de la tuerca, o de lo recién fabricado (con i, de un material puesto en la manta)
                {
                    if (!_vistaPuesta)
                        Una("vista");
                    var raz = inv._inventoryCutscene._inventoryLayoutItemGroups[0].transform.parent;
                    var de = a[1] == "cog"
                    ? GameState.CraftingSystem._craftingCog._renderer.bounds.center
                    : (a.Length > 2
                    ? ItemTools.GetIngredientLayoutItemGroup(int.Parse(a[1])).transform
                    : ItemTools.GetCraftingResultLayoutItemGroup(int.Parse(a[1])).transform).GetComponentsInChildren<Renderer>().First(x => x.enabled).bounds.center;
                    var pp = raz.InverseTransformPoint(de);
                    _ir = new Vector2(pp.x, pp.z);
                    _irVel = 2f;
                    Dice($"cursor a {pp.ToString("F2")}");
                    break;
                }
            case "sobre":
                {
                    if (!_vistaPuesta)
                        Una("vista");
                    var rz = inv._inventoryCutscene._inventoryLayoutItemGroups[0].transform.parent;
                    var gr = ItemTools.GetInventoryLayoutItemGroup(int.Parse(a[1]));
                    var ce = gr.GetComponentsInChildren<Renderer>().First(x => x.enabled).bounds.center;
                    var po = rz.InverseTransformPoint(ce);
                    _ir = new Vector2(po.x, po.z);
                    _irVel = 3f;
                    Dice($"cursor a {po:F2}");
                    break;
                }
            case "ficha": PruebaCocina_Ficha = int.Parse(a[1]); break;
            case "cursor":
                {
                    var cc = inv._inventoryCutscene._inventoryCameraController;
                    if (a.Length < 3)
                    {
                        _ir = null;
                        Vista(cc, inv._inventoryCutscene._inventoryLayoutItemGroups[0].transform.parent);
                        break;
                    }
                    if (!_vistaPuesta)
                        Una("vista");
                    _ir = new Vector2(F(a[1]), F(a[2]));
                    _irVel = a.Length > 3 ? F(a[3]) : 1.2f;
                    break;
                }
            case "medida":
                Dice((string)AppDomain.CurrentDomain.GetAssemblies().First(x => x.GetName().Name == "ExtraMat").GetType("ExtraMat.Vista").GetMethod("Medida", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).Invoke(null, null));
                break;
            case "fuera":
            case "grupo":
            case "velocidad":
                foreach (var g in LocalPlayer.Transform.GetComponentsInChildren<Sons.Inventory.InventoryLayoutItemGroup>())
                    if (g._itemId == int.Parse(a[1]))
                    {
                        if (a[0] == "fuera")
                            for (int i = 0; i < g._layoutItems.Count; i++)
                                g._layoutItems[i].OnMouseExit();
                        if (a[0] == "velocidad")
                            g._animationSpeedMultiplier = F(a[2]);
                        Dice($"grupo {a[1]} piezas {g._layoutItems.Count} clip {g._animationClip?.name} {g._animationClip?.length:F2} s, velocidad {g._animationSpeedMultiplier} demora {g._delayTime} tiempo {g._currentAnimTime:F2} abierto {g._spreadOut} abriendo {g._spreadingOut} cerrando {g._pullingIn} giros {string.Join(" ", g._layoutItems.ToArray().Where(x => x != null).Select(x => x.transform.localEulerAngles.y.ToString("F0") + (x.gameObject.activeSelf ? "" : "x")))}");
                    }
                break;
            case "curvas":
                {
                    var cc = inv._inventoryCutscene._inventoryCameraController;
                    string C(AnimationCurve q) => q == null
                    ? "nada"
                    : string.Join(" ", Enumerable.Range(-10, 21).Select(i => $"{i / 10f:F1}:{q.Evaluate(i / 10f):F2}"));
                    Dice("curva x " + C(cc._panXCurve));
                    Dice("curva y " + C(cc._panYCurve));
                    Dice($"usaCurva {cc._useCurve} suave {cc._panSmoothTime} borde {C(cc._panSmoothTimeEdgeMultiplier)}");
                    Dice($"inclina {cc._useTilt} máx {cc._maxTiltDegrees.ToString("F1")} umbral {cc._maxTiltThreshold.ToString("F2")} pivote {cc._usePivot} ángulo {cc._maxPivotAngle}");
                    var cu = inv._inventoryCutscene._inventoryCameraController._inventoryCursorController;
                    Dice($"cursor velocidad {cu._cursorMouseSpeed} capa {cu._layer} freno {cu._cursorThrottleSpeedWhenOverItem}");
                    foreach (var w in new[] { cc._panTarget, cu._cursorTransform, cc._bottomAnchor, cc._camera.transform })
                    {
                        string s = "";
                        for (var q = w; q != null && q.name != "InventorySystem"; q = q.parent)
                            s = "/" + q.name + s;
                        Dice("  " + s + " : " + string.Join(" ", w.GetComponents<Component>().Select(x => x.GetIl2CppType().Name)));
                    }
                    break;
                }
            case "camara":
                {
                    if (!_cam)
                    {
                        _cam = true;
                        var h = new HarmonyLib.Harmony("agro.camara");
                        foreach (var n in new[] { "Update", "LateUpdate" })
                            h.Patch(HarmonyLib.AccessTools.Method(typeof(Sons.Inventory.InventoryCameraController), n), prefix: new HarmonyLib.HarmonyMethod(typeof(Prueba), nameof(Camara)), postfix: new HarmonyLib.HarmonyMethod(typeof(Prueba), nameof(Camara)));
                    }
                    var cc = inv._inventoryCutscene._inventoryCameraController;
                    _fov = a.Length > 1 ? F(a[1]) : 0;
                    _apunta = a.Length > 2 ? int.Parse(a[2]) : 0;
                    var cu = cc._inventoryCursorController;
                    Dice($"visión {cc._camera.fieldOfView} de fábrica {cc._defaultFieldOfView} cursor {cu?._cursorTransform?.name} {cu?._cursorTransform?.position.ToString("F2")} topes izq {cc._leftAnchor.position.ToString("F2")} der {cc._rightAnchor.position.ToString("F2")} arr {cc._topAnchor.position.ToString("F2")} aba {cc._bottomAnchor.position.ToString("F2")} cámara {cc._camera.transform.position.ToString("F2")}");
                    var ra = inv._inventoryCutscene._inventoryLayoutItemGroups[0].transform.parent;
                    Dice("  enfoque " + ra.InverseTransformPoint(cc._panTarget.position).ToString("F2") + " cámara " + ra.InverseTransformPoint(cc._camera.transform.position).ToString("F2") + " giro " + cc._camera.transform.localEulerAngles.ToString("F0"));
                    Dice("  topes en la manta " + string.Join(" ", new[] { cc._leftAnchor, cc._rightAnchor, cc._topAnchor, cc._bottomAnchor }.Select(x => ra.InverseTransformPoint(x.position).ToString("F2"))));
                    foreach (var g in LocalPlayer.Transform.GetComponentsInChildren<Sons.Inventory.InventoryLayoutItem>())
                    {
                        int id = g.GetComponentInParent<Sons.Inventory.InventoryLayoutItemGroup>()?._itemId ?? 0;
                        if (id == Azada.Id)
                        {
                            var r = g.GetComponentsInChildren<Renderer>().FirstOrDefault(x => x.enabled);
                            if (r != null)
                                Dice($"  {id} mundo {r.bounds.center.ToString("F2")} pantalla {cc._camera.WorldToViewportPoint(r.bounds.min).ToString("F2")} a {cc._camera.WorldToViewportPoint(r.bounds.max).ToString("F2")}");
                        }
                    }
                    break;
                }
            case "llena":
                {
                    var lg = inv._inventoryCutscene._inventoryLayoutItemGroups;
                    int ok = 0;
                    string no = "";
                    var ids = new System.Collections.Generic.HashSet<int>();
                    for (int i = 0; i < lg.Count; i++)
                    {
                        var g = lg[i];
                        if (g == null || g._itemId <= 0 || !ids.Add(g._itemId))
                            continue;
                        int hueco = Mathf.Max(1, g._layoutItems.Count), falta = Mathf.Min(hueco, inv.GetMaxAmountOf(g._itemId)) - inv.AmountOf(g._itemId);
                        if (falta <= 0)
                        {
                            ok++;
                            continue;
                        }
                        try
                        {
                            inv.AddItem(g._itemId, falta, true, true, null);
                        }
                        catch { }
                        if (inv.AmountOf(g._itemId) > 0)
                            ok++;
                        else
                            no += " " + g._itemId + ":" + ItemDatabaseManager.ItemById(g._itemId)?._name;
                    }
                    Dice($"mochila llena: {ok} de {ids.Count}; no entraron:{no}");
                    break;
                }
            case "choques":
                {
                    var lg = inv._inventoryCutscene._inventoryLayoutItemGroups;
                    var raiz = lg[0].transform.parent;
                    var todo = new System.Collections.Generic.List<(int id, string n, Bounds b)>();
                    for (int i = 0; i < lg.Count; i++)
                    {
                        var g = lg[i];
                        if (g == null || !g.gameObject.activeInHierarchy)
                            continue;
                        foreach (var r in g.GetComponentsInChildren<Renderer>())
                        {
                            if (!r.enabled || r.name == "Body")
                                continue;
                            var f = r.GetComponent<MeshFilter>();
                            Bounds l0 = f != null && f.sharedMesh != null ? f.sharedMesh.bounds : r.localBounds;
                            var bb = new Bounds(raiz.InverseTransformPoint(r.transform.TransformPoint(l0.center)), Vector3.zero);
                            for (int k = 0; k < 8; k++)
                                bb.Encapsulate(raiz.InverseTransformPoint(r.transform.TransformPoint(l0.center + Vector3.Scale(l0.extents, new Vector3((k & 1) == 0 ? 1 : -1, (k & 2) == 0 ? 1 : -1, (k & 4) == 0 ? 1 : -1)))));
                            todo.Add((g._itemId, g.name.Replace("LayoutGroup", ""), bb));
                        }
                    }
                    var mia = todo.Where(x => x.id == Azada.Id).ToArray();
                    foreach (var m in mia)
                    {
                        Dice($"azada de {m.b.min.ToString("F2")} a {m.b.max.ToString("F2")}");
                        foreach (var x in todo.Where(x => x.id != Azada.Id).Select(x => (x, d: Vector2.Distance(Vector2.zero, new Vector2(Mathf.Max(0, Mathf.Max(x.b.min.x - m.b.max.x, m.b.min.x - x.b.max.x)), Mathf.Max(0, Mathf.Max(x.b.min.z - m.b.max.z, m.b.min.z - x.b.max.z)))))).OrderBy(x => x.d).GroupBy(x => x.x.id).Select(q => q.First()).Take(9))
                            Dice($"   a {x.d:F2} m: {x.x.id} {x.x.n} {x.x.b.min.ToString("F2")} a {x.x.b.max.ToString("F2")}");
                    }
                    System.IO.File.WriteAllLines(U("cajas.txt"), todo.Select(x => string.Format(System.Globalization.CultureInfo.InvariantCulture, "{0};{1};{2};{3};{4};{5}", x.id, x.n, x.b.min.x, x.b.min.z, x.b.max.x, x.b.max.z)));
                    Dice($"cajas {todo.Count}");
                    break;
                }
            case "mallas":
                {
                    var geo = LocalPlayer.Transform.Find("InventorySystem/Visuals/InventoryWrap/Geo");
                    var ra = LocalPlayer.Transform.Find("InventorySystem");
                    for (int i = 0; i < geo.childCount; i++)
                    {
                        var s = geo.GetChild(i).GetComponent<SkinnedMeshRenderer>();
                        if (s == null)
                            continue;
                        var k = s.sharedMesh;
                        var o = new Mesh();
                        s.BakeMesh(o, true);
                        var mt = s.sharedMaterial;
                        Dice($"{s.name}: malla {k.name} vert {k.vertexCount} legible {k.isReadable} sub {k.subMeshCount} caja {k.bounds.min.ToString("F2")} a {k.bounds.max.ToString("F2")} | horneada {o.bounds.min.ToString("F2")} a {o.bounds.max.ToString("F2")} raíz {s.rootBone?.name} | {mt.name} {mt.mainTexture?.name}");
                    }
                    break;
                }
            case "animas":
                {
                    foreach (var a2 in LocalPlayer.Transform.Find("InventorySystem").GetComponentsInChildren<Animator>(true))
                        if (a2.runtimeAnimatorController != null)
                            Dice($"{a2.name}: " + string.Join(", ", a2.runtimeAnimatorController.animationClips.Select(c => $"{c.name} {c.length:F2}s")));
                    foreach (var e in LocalPlayer.Transform.Find("InventorySystem").GetComponentsInChildren<Sons.Inventory.InventoryEnableLayoutGroups>(true))
                        Dice($"etapa {e.name} encendida {e.gameObject.activeInHierarchy}: {e._layoutGroups.Count} grupos");
                    break;
                }
            case "relleno":    // relleno <n>: n objetos de mentira de otro mod, de varios tamaños, para llenar la manta
                {
                    var az = new System.Random(3);
                    int n = int.Parse(a[1]);
                    var res = AppDomain.CurrentDomain.GetAssemblies().First(x => x.GetName().Name == "ExtraMat").GetType("ExtraMat.Mat").GetMethod("Reserve");
                    int bien = 0;
                    for (int i = 0; i < n; i++)
                    {
                        int id = 21900 + i;
                        float w = az.Next(4) == 0 ? .36f : .11f + .12f * az.Next(2), d = az.Next(4) == 0 ? .22f : .11f;
                        var it = ItemTools.IsItemRegistered(id)
                        ? ItemDatabaseManager.ItemById(id)
                        : ItemTools.CreateAndRegisterItem(id, "Relleno " + i, 5);
                        var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
                        g.transform.localScale = new Vector3(w, .05f, d);
                        var m = new Material(Shader.Find("Sons/HDRPLit"));
                        m.SetColor("_BaseColor", Color.HSVToRGB(i * .137f % 1f, .6f, .7f));
                        g.GetComponent<Renderer>().sharedMaterial = m;
                        new ItemTools.ItemBuilder(g, it).AddInventoryItem(new Vector3(i * .02f, 0, 0));
                        UnityEngine.Object.Destroy(g);
                        if ((bool)res.Invoke(null, new object[] { id, "Relleno", w, d }))
                            bien++;
                        inv.AddItem(id, 1, true);
                    }
                    Dice($"relleno: {bien} de {n} con casilla pedida");
                    break;
                }
            case "manta":
                {
                    var ra = LocalPlayer.Transform.Find("InventorySystem");
                    var mm = ra.Find("Visuals/ExtraMat");
                    if (mm == null)
                    {
                        Dice("no hay manta");
                        break;
                    }
                    Dice($"manta encendida {mm.gameObject.activeInHierarchy}, paneles {Enumerable.Range(0, mm.childCount).Count(i => mm.GetChild(i).gameObject.activeSelf)}");
                    foreach (var r in mm.GetComponentsInChildren<MeshRenderer>())
                    {
                        var b = r.bounds;
                        Dice($"  {r.transform.parent.name}/{r.name} centro {ra.InverseTransformPoint(b.center).ToString("F2")} escala {r.transform.parent.localScale.z:F2}");
                    }
                    foreach (var g in ra.GetComponentsInChildren<Sons.Inventory.InventoryLayoutItemGroup>(true))
                        if (g._itemId >= 21700 && g._itemId < 22100)
                            Dice($"  objeto {g._itemId} {g.name} en {g.transform.localPosition.ToString("F3")} visible {g.gameObject.activeInHierarchy} tengo {inv.AmountOf(g._itemId)}");
                    break;
                }
            case "basura":
                for (int i = 0; i < 3; i++)
                {
                    GC.Collect();
                    GC.WaitForPendingFinalizers();
                    Il2CppSystem.GC.Collect();
                }
                Dice("limpio");
                break;
            case "ensucia":    // limpia la memoria del juego y ocupa enseguida lo que quedó libre: si alguien usaba algo ya reciclado, se nota
                {
                    for (int v = 0; v < 3; v++)
                    {
                        for (int i = 0; i < 2; i++)
                        {
                            GC.Collect();
                            GC.WaitForPendingFinalizers();
                            Il2CppSystem.GC.Collect();
                        }
                        for (int i = 0; i < 6000; i++)
                        {
                            new UnityEngine.Events.UnityEvent();
                            new Il2CppSystem.Collections.Generic.List<UnityEngine.Vector3>();
                            new Il2CppSystem.Collections.Generic.Dictionary<int, int>();
                            new Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<Il2CppSystem.Object>(i % 12);
                            new Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<long>(i % 12);
                        }
                    }
                    Dice("sucio");
                    break;
                }
            case "rama":      // rama <hondo> <ruta desde el jugador>: árbol con mallas, materiales y tamaños
                {
                    int hondo = int.Parse(a[1]);
                    var raiz = a.Length > 2
                    ? LocalPlayer.Transform.Find(string.Join(" ", a.Skip(2)))
                    : LocalPlayer.Transform;
                    if (raiz == null)
                    {
                        Dice("no existe");
                        break;
                    }
                    void Baja(Transform x, int n)
                    {
                        string c = string.Join(" ", x.GetComponents<Component>().Where(k => k != null).Select(k => k.GetIl2CppType().Name).Where(k => k != "Transform"));
                        var r = x.GetComponent<Renderer>();
                        string m = r == null
                        ? ""
                        : $" [{string.Join(",", r.sharedMaterials.Where(k => k != null).Select(k => k.name + "/" + k.shader.name))}] tam {r.bounds.size.ToString("F2")} sombra {r.shadowCastingMode}";
                        Dice(new string(' ', n * 2) + $"{x.name} ({x.childCount}) p{x.localPosition.ToString("F2")} r{x.localEulerAngles.ToString("F0")} e{x.localScale.x:F2} capa{x.gameObject.layer}{(x.gameObject.activeSelf ? "" : " APAGADO")} {c}{m}");
                        if (n < hondo)
                            for (int i = 0; i < x.childCount; i++)
                                Baja(x.GetChild(i), n + 1);
                    }
                    Baja(raiz, 0);
                    break;
                }
            case "consola": TheForest.DebugConsole.Instance.SendCommand(string.Join(" ", a.Skip(1))); break;
            case "golpe":
                {
                    var c = inv.RightHandItem.ItemObject.GetComponent<Sons.Weapon.GenericMeleeWeaponController>();
                    Dice($"golpe con {c.GetIl2CppType().Name} id {c.GetItemId()} daño {c._meleeWeaponData?.Damage}");
                    if (a.Length > 1)
                        c.DoGroundAttack();
                    else
                        c.DoAttack();
                    break;
                }
            case "soltar":
                {
                    var i = inv.RightHandItem;
                    inv.DropItem(i, false, 1);
                    Dice("soltado");
                    break;
                }
            case "suelo":
                foreach (var p in UnityEngine.Object.FindObjectsOfType<Sons.Gameplay.PickUp>())
                    if (p._itemId == Azada.Id)
                    {
                        Dice($"en el suelo: {p.name} a {Vector3.Distance(p.transform.position, LocalPlayer.Transform.position):F1} m");
                        if (a.Length > 1)
                            p.Collect();
                    }
                break;
            case "borra": inv.RemoveItem(int.Parse(a[1]), 1); break;
            case "sitio":
                {
                    var g = ItemTools.GetInventoryLayoutItemGroup(int.Parse(a[1]));
                    Dice($"padre {g.transform.parent.name} capa {g.gameObject.layer}");
                    Arbol(g.transform);
                    break;
                }
            case "sitios":
                {
                    var q = ItemTools.GetInventoryLayoutItemGroup(449).transform.parent;
                    foreach (var g in q.root.GetComponentsInChildren<Sons.Inventory.InventoryLayoutItemGroup>(true))
                    {
                        var w = ItemTools.GetInventoryLayoutItemGroup(449).transform.parent.InverseTransformPoint(g.transform.position);
                        Dice($"sitio {g._itemId} {g.name} padre {g.transform.parent.name} {w.ToString("F2")}");
                    }
                    break;
                }
            case "centros":    // dónde queda, en la mochila, lo recién fabricado (r) y los materiales puestos (i): el centro de lo que se ve. Necesita la mochila abierta
                {
                    var ra = inv._inventoryCutscene._inventoryLayoutItemGroups[0].transform.parent;
                    void Uno(string q, int id, Transform g, System.Collections.Generic.IEnumerable<Transform> l)
                    {
                        int k = 0;
                        foreach (var x in l)
                        {
                            if (x == null || k++ > 2)
                                continue;
                            Bounds b = default;
                            bool hay = false;
                            foreach (var m in x.GetComponentsInChildren<MeshFilter>(true))
                            {
                                if (m.sharedMesh == null)
                                    continue;
                                var c = ra.InverseTransformPoint(m.transform.TransformPoint(m.sharedMesh.bounds.center));
                                if (!hay)
                                {
                                    b = new Bounds(c, Vector3.zero);
                                    hay = true;
                                }
                                else
                                    b.Encapsulate(c);
                            }
                            Dice($"{q} {id} {g.name} puesto {ra.InverseTransformPoint(x.position).ToString("F3")} dibujo {(hay ? b.center.ToString("F3") : "sin cargar")}");
                        }
                    }
                    foreach (var g in LocalPlayer.Transform.root.GetComponentsInChildren<Sons.Crafting.CraftingResultLayoutItemGroup>(true).Concat(ra.root.GetComponentsInChildren<Sons.Crafting.CraftingResultLayoutItemGroup>(true)).GroupBy(x => x.Pointer).Select(x => x.First()))
                        Uno("r", g._itemId, g.transform, g._layoutItems.ToArray().Select(x => x?.transform));
                    foreach (var g in ra.root.GetComponentsInChildren<Sons.Inventory.IngredientLayoutItemGroup>(true))
                        Uno("i", g._itemId, g.transform, g._layoutItems.ToArray().Select(x => x?.transform));
                    break;
                }
            case "mesa":
                Arbol(ItemTools.GetIngredientLayoutItemGroup(449).transform);
                Arbol(ItemTools.GetCraftingResultLayoutItemGroup(455).transform);
                break;
            case "tengo":
                Dice("tengo " + string.Join(", ", a.Skip(1).Select(x => x + ":" + inv.AmountOf(int.Parse(x)))));
                break;
            case "dar": Dice($"dar {a[1]}: {inv.AddItem(int.Parse(a[1]), a.Length > 2 ? int.Parse(a[2]) : 1)}"); break;
            case "quitar": inv.RemoveItem(int.Parse(a[1]), a.Length > 2 ? int.Parse(a[2]) : 1); break;
            case "abre": inv.Open(); break;
            case "cierra": inv.Close(false); break;
            case "mano": Dice($"equipar {a[1]}: {inv.TryEquip(int.Parse(a[1]), false, true, false)}"); break;
            case "enmano":
                {
                    var i = inv.RightHandItem;
                    Dice($"en la mano {i?._itemID} {i?.Data?._name} objeto {i?.ItemObject?.name}");
                    if (i?.ItemObject != null && a.Length > 1)
                        Arbol(i.ItemObject.transform);
                    break;
                }
            case "foto": ScreenCapture.CaptureScreenshot(U(a[1])); break;
            case "mira": LocalPlayer.SetLookRotation(Quaternion.Euler(F(a[1]), F(a[2]), 0f)); break;
            case "guardar":
                if (BoltNetwork.isServer)
                {
                    Sons.Save.SaveGameManager.Save(Sons.Save.SaveGameManager.GetSaveFolderForId(Sons.Save.SaveGameType.Multiplayer, 999000111), "PRUEBA HUERTO", false);
                    Dice("guardado en la copia de prueba");
                    break;
                } // carpeta fija: nunca otra
                if (!Environment.CommandLine.Contains("999000001") || BoltNetwork.isRunning)
                {
                    Dice("no es el mundo de prueba");
                    return;
                }
                Sons.Save.SaveGameManager.Save(Sons.Save.SaveGameManager.GetSaveFolderForId(Sons.Save.SaveGameType.SinglePlayer, 999000001), "PRUEBA ALCE", false);
                Dice("guardado");
                break;
            default:
                if (!OrdenHuerto(a) && !Cocina(a) && !Modelos(a) && !Accesos(a) && !OrdenObra(a) && !Pozos.Orden(a))
                    Dice("no conozco " + a[0]);
                break;
        }
    }
}
#endif
