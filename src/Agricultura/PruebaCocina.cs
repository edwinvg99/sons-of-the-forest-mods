// SOLO PARA PRUEBAS (-p:Prueba=si). Órdenes de cocina.
#if PRUEBA
using System;
using System.Collections.Generic;
using System.Linq;
using RedLoader;
using Sons.Gameplay.Cooking;
using Sons.Gameplay.GrabBag;
using Sons.Inventory;
using Sons.Items.Core;
using SonsSdk;
using TheForest.Utils;
using UnityEngine;
namespace Agricultura;

internal static partial class Prueba
{
    private static string Efectos(Il2CppSystem.Collections.Generic.List<StatEffect> l)
    {
        if (l == null)
            return "-";
        var s = "";
        for (int i = 0; i < l.Count; i++)
            s += $"{l[i]._type}{l[i]._amount:+0.##;-0.##}{(l[i]._buff ? "b" : "")}{(l[i]._linkedToCookingBuff ? "/nivel" + l[i]._cookingBuffTier : "")} ";
        return s.Trim();
    }

    private static string Efectos(Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<StatEffect> l) =>
        l == null
        ? "-"
        : string.Join(" ", l.Select(e => $"{e._type}{e._amount:+0.##;-0.##}{(e._buff ? "b" : "")}"));

    private static Construction.CookingFireNew Fuego() =>
        UnityEngine.Object.FindObjectsOfType<Construction.CookingFireNew>().OrderBy(f => (f.transform.position - LocalPlayer.Transform.position).sqrMagnitude).FirstOrDefault();
    [System.Runtime.InteropServices.DllImport("user32.dll")] private static extern bool SetForegroundWindow(IntPtr h);
    private static bool _oye;
    public static void OyeVital(StatEffect effect) =>
        RLog.Msg($"[Agro] suma {effect._type} {effect._amount:F1}; antes: estamina {LocalPlayer.Vitals._stamina._currentValue:F1} descanso {LocalPlayer.Vitals._rested._currentValue:F1}");
    private static bool _foco;
    private static Construction.CookingFireNew _fuegoFoco;
    private static string _bolsaAntes = "";

    internal static void Enfoca()
    {
        if (!_foco)
            return;
        if (_fuegoFoco == null)
            _fuegoFoco = Fuego();
        if (_fuegoFoco != null)
            _fuegoFoco.CookingSurface.SetFocused(true);
        var b = LocalPlayer.Transform.root.GetComponentInChildren<GrabBagController>(true);
        var h = LocalPlayer.Inventory;
        if (b != null && b._grabBagInteractionReceiver == null && _fuegoFoco != null)
        {
            b._grabBagInteractionReceiver = _fuegoFoco.CookingSurface.Cast<IGrabBagInteractionReceiver>();
            b._cookingSurface = _fuegoFoco.CookingSurface;
        }
        var e = $"bolsa {(b == null
        ? "no"
        : b.transform.parent?.name + (b.gameObject.activeInHierarchy ? " activa" : " apagada") + $" receptor {b.ReceiverIsValid} {b._activeCategory}")}; derecha {h.RightHandItem?._itemID} izquierda {h.LeftHandItem?._itemID}";
        if (e != _bolsaAntes)
        {
            _bolsaAntes = e;
            Dice(e);
        }
    }

    private static string Partes(Collider c)
    {
        string r = "";
        try
        {
            foreach (var m in c.GetComponents(Il2CppInterop.Runtime.Il2CppType.Of<Component>()))
                r += m.GetIl2CppType().Name + ",";
        }
        catch (Exception e)
        {
            r += e.GetType().Name;
        }
        return r;
    }

    private static bool Cocina(string[] a)
    {
        var y = LocalPlayer.Transform;
        var inv = LocalPlayer.Inventory;
        switch (a[0])
        {
            case "recetas":
                {
                    var db = LocalPlayer.Vitals._cookingRecipeDatabase;
                    for (int i = 0; i < db._recipes.Count; i++)
                    {
                        var r = db._recipes[i];
                        string g = "";
                        for (int k = 0; k < r._ingredients.Count; k++)
                            g += $"{r._ingredients[k].Count}x{r._ingredients[k].ItemId} ";
                        if (a.Length > 1 && a[1] == "fuego" && r._requiresCookingPot)
                            continue;
                        Dice($"receta {r.name} id {r._hashId} ui {r._showUI} olla {r._requiresCookingPot} agua {r._requiresWater} cocer {r._cookTimeGameMinutes} quemar {r._burnTimeGameMinutes} perder {r._destroyTimeGameMinutes} ({r._destroyedAsset?.name}, {r._spawnPickupForDestroyed} {r._pickupItemIdForDestroyed}) de {g}da {Efectos(r._statEffects)} buff {r._isACookingBuff} {r._cookingBuffDuration} sonido {r._duringCookingAudioEvent}");
                    }
                    return true;
                }
            case "brillo":    // brillo <id>: propiedades de los materiales con que se dibuja en la mochila
                foreach (var r in ItemTools.GetInventoryLayoutItemGroup(int.Parse(a[1])).GetComponentsInChildren<MeshRenderer>(false))
                    foreach (var m in r.sharedMaterials)
                    {
                        if (m == null)
                            continue;
                        var s = m.shader;
                        Dice($"{r.name}: {m.name} [{s.name}]");
                        for (int i = 0; i < s.GetPropertyCount(); i++)
                        {
                            string n = s.GetPropertyName(i);
                            var t = s.GetPropertyType(i);
                            Dice($"    {n} {t} = {(t == UnityEngine.Rendering.ShaderPropertyType.Texture ? (m.GetTexture(n)?.name ?? "NADA") + " por defecto " + s.GetPropertyTextureDefaultName(i)
                            : t == UnityEngine.Rendering.ShaderPropertyType.Color ? m.GetColor(n).ToString()
                            : t == UnityEngine.Rendering.ShaderPropertyType.Vector ? m.GetVector(n).ToString()
                            : m.GetFloat(n).ToString("F2"))}");
                        }
                        if (a.Length < 3)
                            return true;
                    }
                return true;
            case "olla":      // olla <ids...>: pone la olla con agua en el fuego más cercano, echa eso y la pone a cocinar
                {
                    var c = Fuego().CookingSurface;
                    var p = c.GetCookingPot;
                    if (!p.IsActive)
                    {
                        var it = inv.GetItemInstanceOfType(517) ?? new ItemInstance(517);
                        if (!it.TryGetModule(out VolumeContainerItemInstanceModule m))
                        {
                            it.CheckForVolumeContainerModule();
                            it.TryGetModule(out m);
                        }
                        m?.SetContents(m.MaxVolume, c._recipeDatabase._cleanWaterRecipe);
                        if (inv.AmountOf(517) > 0)
                            inv.RemoveItem(517, 1, false, false, false, it);
                        p.Activate(it, c, false);
                    }
                    foreach (var x in a.Skip(1))
                    {
                        int id = int.Parse(x);
                        var it = inv.GetItemInstanceOfType(id);
                        Dice($"echo {id}: vale {c.IsValidItem(id)}, entra {c.TryAddItem(it ?? new ItemInstance(id))}");
                    }
                    p.UpdateRecipes();
                    Dice($"olla: admite {c.AllowCookingPot}, agua {p.CurrentLiquidVolume} limpia {p.HasCleanWater}; adentro {p._ingredients?.Count}; mejor receta {p.BestCompleteRecipe?.name} ({p.BestCompleteRecipe?.Name}); posibles {p._availableRecipes?.Count}");
                    return true;
                }
            case "ollacocina":
                {
                    var p = Fuego().CookingSurface.GetCookingPot;
                    p.BeginCooking();
                    Dice($"cocinando {p.IsCooking} {p.ActiveRecipe?.name}, faltan {p.CookTimeRemaining}");
                    return true;
                }
            case "ollarapida":
                {
                    var p = Fuego().CookingSurface.GetCookingPot;
                    p._cookTimeRemaining = Mathf.Min(p._cookTimeRemaining, F(a[1]));
                    return true;
                }
            case "ollamira":
                {
                    var p = Fuego().CookingSurface.GetCookingPot;
                    Dice($"olla: activa {p.IsActive} cocinando {p.IsCooking} lista {p.IsCooked} receta {p.ActiveRecipe?.name} faltan {p.CookTimeRemaining:F1}; contiene {p._liquidVolume?._statRecipe?.name} {p._liquidVolume?.CurrentVolume} da {Efectos(p._liquidVolume?._statRecipe?._statEffects)}");
                    return true;
                }
            case "ollacon":
                {
                    var mia = inv.RightHandItem?._itemID == 517 ? inv.RightHandItem : inv.GetItemInstanceOfType(517);
                    CookingRecipe q = null;
                    var db = LocalPlayer.Vitals._cookingRecipeDatabase;
                    for (int i = 0; i < db._recipes.Count; i++)
                        if (db._recipes[i].name.Contains(a[1]))
                            q = db._recipes[i];
                    if (mia.TryGetModule(out VolumeContainerItemInstanceModule m))
                        m.SetContents(m.MaxVolume, q);
                    Dice($"olla con {q?.name}");
                    return true;
                }
            case "ollacolor":
                {
                    var db = LocalPlayer.Vitals._cookingRecipeDatabase;
                    for (int i = 0; i < db._recipes.Count; i++)
                        if (db._recipes[i].name.Contains(a[1]))
                        {
                            var q = db._recipes[i];
                            if (a.Length > 4)
                            {
                                q._completedColor = new Color(F(a[2]), F(a[3]), F(a[4]), a.Length > 5 ? F(a[5]) : .93f);
                                q._completedSpecularColor = q._completedColor * (a.Length > 6 ? F(a[6]) : .35f);
                                if (a.Length > 7)
                                    q._completedAlpha = F(a[7]);
                            }
                            Dice($"{q.name} color {q._completedColor} brillo {q._completedSpecularColor} alfa {q._completedAlpha} nombre {q._displayName.TableReference.TableCollectionName}/{q._displayName.TableEntryReference.Key} = {q._displayName.GetLocalizedString()}");
                        }
                    return true;
                }
            case "aguacerca":
                foreach (var w in Resources.FindObjectsOfTypeAll<InteractableWaterNode>().Where(w => w.gameObject.scene.IsValid()).OrderBy(w => (w.transform.position - y.position).sqrMagnitude).Take(6))
                    Dice($"agua {w.name} de {w.transform.root.name} a {Vector3.Distance(w.transform.position, y.position):F0} m en {w.transform.position.ToString("F1")} activa {w.gameObject.activeInHierarchy}; llena {string.Join(",", (w._validContainers?.ToArray() ?? new int[0]).Select(z => z.ToString()))}");
                return true;
            case "sueltos":
                foreach (var g in UnityEngine.Object.FindObjectsOfType<Sons.Gameplay.PickUp>())
                    if (a.Skip(1).Contains(g._itemId.ToString()))
                    {
                        Dice($"suelto {g.name} {g._itemId} a {Vector3.Distance(g.transform.position, y.position):F1} m en {g.transform.position.ToString("F2")}; piezas {string.Join(" ", g.GetComponentsInChildren<MeshRenderer>().Select(r => r.name + ":" + r.sharedMaterial?.name))}");
                    }
                return true;
            case "recoge":
                foreach (var g in UnityEngine.Object.FindObjectsOfType<Sons.Gameplay.PickUp>())
                    if (g._itemId == int.Parse(a[1]) && Vector3.Distance(g.transform.position, y.position) < 8f)
                    {
                        g.Collect();
                        break;
                    }
                Dice($"tengo {inv.AmountOf(int.Parse(a[1]))}");
                return true;
            case "tira":
                inv.DropItem(inv.GetItemInstanceOfType(int.Parse(a[1])) ?? new ItemInstance(int.Parse(a[1])), false, 1);
                Dice("tirado");
                return true;
            case "silvestre":
                {
                    int antes = Enumerable.Range(1, Motor.Fichas.Length).Sum(q => Semillas.Hay((byte)q));
                    var pk = new GameObject("x").AddComponent<Sons.Gameplay.PickUp>();
                    pk._itemId = 454;
                    int hallo = 0;
                    for (int i = 0; i < int.Parse(a[1]); i++)
                    {
                        Semillas.SinEspera();
                        int t0 = Enumerable.Range(1, Motor.Fichas.Length).Sum(q => Semillas.Hay((byte)q));
                        Semillas.AlRecoger(pk);
                        if (Enumerable.Range(1, Motor.Fichas.Length).Sum(q => Semillas.Hay((byte)q)) > t0)
                            hallo++;
                    }
                    UnityEngine.Object.Destroy(pk.gameObject);
                    Dice($"{a[1]} plantas: {hallo} semillas; {Semillas.ParaGuardar()}");
                    return true;
                }
            case "ollasaca":
                {
                    var p = Fuego().CookingSurface.GetCookingPot;
                    var it = p.ItemInstance;
                    p.Deactivate(false);
                    if (inv.AmountOf(517) == 0 && it != null)
                    {
                        int n0 = inv.AmountOf(517);
                        inv._itemInstanceManager.TryAddItem(it, false);
                        Dice($"olla {n0}");
                    }
                    var mia = inv.GetItemInstanceOfType(517);
                    VolumeContainerItemInstanceModule m = null;
                    mia?.TryGetModule(out m);
                    Dice($"tengo olla {inv.AmountOf(517)}; con {m?._statRecipe?.name} {m?.CurrentVolume}");
                    return true;
                }
            case "comida":
                foreach (var x in a.Skip(1))
                {
                    var d = ItemDatabaseManager.ItemById(int.Parse(x));
                    if (d == null)
                    {
                        Dice(x + " no existe");
                        continue;
                    }
                    var p = d._perishableData;
                    Dice($"{x} {d._name} tipo {d._type} come {d._consumeAnimationType} dos manos {d._requiresTwoHandsToEat} perece {d._isPerishable} usa {Efectos(d._usedStatEffect)} tope {d._maxAmount} izq {d._uiData._leftClick} der {d._uiData._rightClick} recoger {d._pickupPrefab?.name} mano {d._heldPrefab?.name} utilería {d._propPrefab?.name} etiquetas {(d._tags == null ? "" : string.Join(",", d._tags.ToArray()))}");
                    if (p != null)
                        for (int i = 0; i < p.StatesData.Count; i++)
                        {
                            var s = p.StatesData[i];
                            Dice($"   {s.State} -> {s.NextState} en {s.DurationGameDays} días; {Efectos(s.StatEffects)}; material {s.Material?.name} #{s.MaterialIndex}");
                        }
                    var g = ItemTools.GetInventoryLayoutItemGroup(int.Parse(x));
                    if (g != null)
                    {
                        var e = g.GetComponentInChildren<InventoryEdibleItem>(true);
                        Dice($"   en la mochila {g.name}; comestible {e != null} reusa {e?._isReusable} usos {e?._numberOfUses} anima {e?._shouldAnimate}; piezas {g._layoutItems?.Count}; únicos {g.GetIl2CppType().Name}");
                    }
                }
                return true;
            case "estructuras":
                {
                    var db = Sons.Crafting.Structures.StructureCraftingSystem._instance._recipeDatabase._recipes;
                    for (int i = 0; i < db.Count; i++)
                        if (db[i].name.IndexOf(a[1], StringComparison.OrdinalIgnoreCase) >= 0)
                            Dice($"estructura {db[i]._id} {db[i].name} ({db[i]._displayName})");
                    return true;
                }
            case "pon":
                {
                    var s = Sons.Crafting.Structures.StructureCraftingSystem._instance;
                    Sons.Crafting.Structures.StructureRecipe r = null;
                    for (int i = 0; i < s._recipeDatabase._recipes.Count; i++)
                        if (s._recipeDatabase._recipes[i]._id == int.Parse(a[1]))
                            r = s._recipeDatabase._recipes[i];
                    var o = y.position + y.forward * F(a[2]);
                    if (Physics.Raycast(o + Vector3.up * 5, Vector3.down, out var q, 20f, LayerMask.GetMask("Terrain")))
                        o = q.point;
                    s.PlaceStructureNode(r, o, y.rotation, false, null, true, false, null);
                    Dice($"puesta {r?.name} en {o.ToString("F1")}");
                    return true;
                }
            case "fuegos":
                foreach (var f in UnityEngine.Object.FindObjectsOfType<Construction.CookingFireNew>())
                    Dice($"fuego {f.name} a {Vector3.Distance(f.transform.position, y.position):F1} m; prendido {f.IsLit}; combustible {f._fuel?.Amount}; olla {f.CookingSurface?.AllowCookingPot}; puntos {f.CookingSurface?._cookingSurfaceHookPoints?.Count}");
                return true;
            case "moldes":
                foreach (var f in Resources.FindObjectsOfTypeAll<Construction.CookingFireNew>())
                    Dice($"molde {f.name} raíz {f.transform.root.name} escena {f.gameObject.scene.name}; olla {f._cookingSurface?.AllowCookingPot}; puntos {f._cookingSurface?._cookingSurfaceHookPoints?.Count}");
                return true;
            case "copia":     // copia <molde> <metros>: pone una fogata del juego enfrente
                {
                    var f = Resources.FindObjectsOfTypeAll<Construction.CookingFireNew>().First(x => x.transform.root.name == a[1]);
                    var o = y.position + y.forward * F(a[2]);
                    if (Physics.Raycast(o + Vector3.up * 5, Vector3.down, out var q, 20f, LayerMask.GetMask("Terrain")))
                        o = q.point;
                    var g = UnityEngine.Object.Instantiate(f.transform.root.gameObject, o, y.rotation);
                    g.SetActive(true);
                    Dice($"copiada {g.name} en {o.ToString("F1")}");
                    return true;
                }
            case "bolsa":     // qué categorías de comida ofrece la bolsa que se abre junto al fuego y qué objetos hay en cada una
                {
                    foreach (var b in Resources.FindObjectsOfTypeAll<Sons.Gameplay.GrabBag.GrabBagController>())
                    {
                        Dice($"bolsa {b.name} raíz {b.transform.root.name}; grupos {b._categoryGroups?.Count}");
                        if (b._categoryGroups == null)
                            continue;
                        for (int i = 0; i < b._categoryGroups.Count; i++)
                        {
                            var g = b._categoryGroups[i];
                            string ids = "";
                            for (int k = 0; k < g._layoutItemGroups.Count; k++)
                                ids += g._layoutItemGroups[k]._itemId + " ";
                            Dice($"   {g._categoryType} raíz {g._layoutGroupRoot?.name}: {ids}");
                        }
                    }
                    return true;
                }
            case "bolsaarbol":
                foreach (var b in Resources.FindObjectsOfTypeAll<Sons.Gameplay.GrabBag.GrabBagController>())
                    for (int i = 0; i < b._categoryGroups.Count; i++)
                        for (int k = 0; k < b._categoryGroups[i]._layoutItemGroups.Count; k++)
                            if (b._categoryGroups[i]._layoutItemGroups[k]._itemId == int.Parse(a[1]))
                            {
                                Dice($"en {b._categoryGroups[i]._categoryType}, padre {b._categoryGroups[i]._layoutItemGroups[k].transform.parent.name}");
                                Arbol(b._categoryGroups[i]._layoutItemGroups[k].transform);
                            }
                return true;
            case "prende":
                {
                    var f = Fuego();
                    f.MpSetFuel(900f, true);
                    f.SetLitStatus(true);
                    f.On();
                    Dice($"prendido {f.IsLit}; combustible {f._fuel?.Amount}");
                    return true;
                }
            case "vecinos":
                {
                    var c = Fuego().transform.position;
                    foreach (var r in UnityEngine.Object.FindObjectsOfType<Renderer>())
                    {
                        if (!r.enabled || !r.isVisible)
                            continue;
                        var b = r.bounds;
                        if ((b.center - c).magnitude > F(a[1]) || b.size.magnitude > 3)
                            continue;
                        Dice($"cerca {r.transform.root.name}/{r.transform.parent?.name}/{r.name} [{r.GetIl2CppType().Name}] centro {b.center - c} tam {b.size} mat {r.sharedMaterial?.name}");
                    }
                    return true;
                }
            case "manoarepa":
                {
                    var t = Arepa.Datos._heldPrefab.GetComponentInChildren<ComidaVista>(true).transform;
                    t.localPosition = new(F(a[1]), F(a[2]), F(a[3]));
                    t.localEulerAngles = new(F(a[4]), F(a[5]), F(a[6]));
                    t.localScale = Vector3.one * F(a[7]);
                    return true;
                }
            case "enmanoarbol": Arbol(ItemDatabaseManager.ItemById(int.Parse(a[1]))._heldPrefab); return true;
            case "estado":
                {
                    int k = 0;
                    foreach (var it in inv.GetItemInstancesOfType(int.Parse(a[1])))
                    {
                        if (k + 2 >= a.Length)
                            break;
                        if (it.TryGetModule(out PerishableItemInstanceModule m))
                        {
                            m.SetState(Enum.Parse<PerishableItemData.State>(a[2 + k]));
                            Dice($"{k}: {m._currentState}");
                        }
                        else
                            Dice($"{k}: sin estado");
                        k++;
                    }
                    return true;
                }
            case "img":
                {
                    foreach (var g in UnityEngine.Object.FindObjectsOfType<UnityEngine.UI.Graphic>())
                    {
                        var x = g.mainTexture;
                        if (x == null || !x.name.Contains(a[1]))
                            continue;
                        Dice($"{g.GetIl2CppType().Name} {g.transform.parent?.parent?.name}/{g.transform.parent?.name}/{g.name} textura {x.name} {x.width} color {g.color} material {g.material?.name} / {g.material?.shader?.name} visible {g.canvasRenderer.GetAlpha():F2} {g.canvasRenderer.GetColor()}");
                    }
                    return true;
                }
            case "monton":
                {
                    var ra = LocalPlayer.Transform.Find("InventorySystem");
                    foreach (var g in LocalPlayer.Transform.GetComponentsInChildren<InventoryLayoutItemGroup>(true))
                        if (g._itemId == int.Parse(a[1]))
                        {
                            if (a.Length > 2)
                            {
                                Arbol(g.transform);
                                break;
                            }
                            Dice($"montón {g.name} activo {g.gameObject.activeInHierarchy} padre {g.transform.parent?.name} en {ra.InverseTransformPoint(g.transform.position):F3} p{g.transform.localPosition:F3} e{g.transform.lossyScale:F2}");
                            foreach (var r in g.GetComponentsInChildren<Renderer>(true))
                                Dice($"   {r.transform.parent?.parent?.parent?.name}/{r.name} enc {r.enabled && r.gameObject.activeInHierarchy} centro {ra.InverseTransformPoint(r.bounds.center):F3} tam {r.bounds.size:F3} mat {r.sharedMaterial?.name}");
                        }
                    return true;
                }
            case "mesaarbol":
                Arbol(ItemTools.GetIngredientLayoutItemGroup(int.Parse(a[1])).transform);
                Arbol(ItemTools.GetIngredientLayoutItemGroup(449).transform.parent, "", 9);
                return true;
            case "contorno":
                foreach (var x in a.Skip(1))
                {
                    var u = ItemDatabaseManager.ItemById(int.Parse(x))._uiData;
                    Dice($"{x} ícono {u._icon?.name} contorno {(u._outlineIcon == null ? "nada" : u._outlineIcon.name)}");
                }
                return true;
            case "focofijo": _foco = a.Length < 2; return true;
            case "foco":
                {
                    var f = Fuego();
                    f.GrabEnter();
                    f.CookingSurface.SetFocused(true);
                    Dice($"foco; sirve {f.CookingSurface.IsValid()} asando {f.CookingSurface.IsGrilling} puestos {f.CookingSurface.HasAvailableCookingSpots}");
                    return true;
                }
            case "bolsaabre":
                Dice($"tengo bolsa {inv.AmountOf(351)}; abrir {(a.Length > 1
                ? inv.TryEquip(351, a[1] == "1", a[2] == "1", a[3] == "1")
                : inv.TryEquip(351, false, false, false))}");
                return true;
            case "bolsaclic":
                {
                    var b = LocalPlayer.Transform.root.GetComponentInChildren<GrabBagController>(true);
                    if (b == null)
                    {
                        Dice("la bolsa no está abierta");
                        return true;
                    }
                    var it = inv.GetItemInstanceOfType(int.Parse(a[1])) ?? new ItemInstance(int.Parse(a[1]));
                    Dice($"bolsa {b.name} receptor {b.ReceiverIsValid} categoría {b._activeCategory} deja cocinar {b.CanDoCookingInteraction(it)}");
                    b.OnLayoutItemInteraction(it, false, 1);
                    return true;
                }
            case "bolsaver":
                {
                    var b = LocalPlayer.Transform.root.GetComponentInChildren<GrabBagController>(true);
                    if (b == null)
                    {
                        Dice("la bolsa no está abierta");
                        return true;
                    }
                    Dice($"bolsa {b.name} receptor {b.ReceiverIsValid} categoría {b._activeCategory}");
                    foreach (var g in b.GetComponentsInChildren<GrabBagLayoutItemGroup>(true))
                        if (g._itemId == Arepa.Id || g._itemId == 433)
                        {
                            Dice($"  {g.name} activo {g.gameObject.activeInHierarchy} p{g.transform.localPosition:F3}");
                            foreach (var l in g._layoutItems)
                                if (l.gameObject.activeInHierarchy)
                                {
                                    var r = l.GetComponentInChildren<MeshRenderer>();
                                    Dice($"     {l.name} vale {l.IsValid} r{l.transform.localEulerAngles} se ve {r != null && r.enabled} en {(r == null ? default : b.transform.InverseTransformPoint(r.bounds.center)):F3} tam {(r == null ? default : r.bounds.size):F2} mat {r?.sharedMaterial?.name}");
                                }
                        }
                    return true;
                }
            case "mapas":
                {
                    string r = "mapas:";
                    foreach (var m in Resources.FindObjectsOfTypeAll<UnityEngine.InputSystem.InputActionAsset>())
                    {
                        string z = string.Join(",", m.actionMaps.ToArray().Where(w => w.enabled).Select(w => w.name));
                        if (z != "")
                            r += " [" + z + "]";
                    }
                    r += " estados:";
                    foreach (var st in Enum.GetValues(typeof(InputState)))
                        try
                        {
                            if (Sons.Input.InputSystem.GetState((InputState)st))
                                r += " " + st;
                        }
                        catch { }
                    Dice(r + $"; izquierda {inv.LeftHandItem?._itemID} derecha {inv.RightHandItem?._itemID}");
                    return true;
                }
            case "guardai": inv.StashLeftHandItem(false, true); return true;
            case "teclas":
                {
                    var u = new SortedSet<string>();
                    foreach (var m in Resources.FindObjectsOfTypeAll<UnityEngine.InputSystem.InputActionAsset>())
                        foreach (var mp in m.actionMaps)
                            foreach (var b in mp.bindings)
                            {
                                string q = b.effectivePath;
                                if (q != null && (q.StartsWith("<Keyboard>/") || q.StartsWith("<Mouse>/")))
                                    u.Add($"{mp.name}.{b.action}={q.Split('/')[^1]}{(string.IsNullOrEmpty(b.interactions) ? "" : "(" + b.interactions + ")")}");
                            }
                    Dice(string.Join(" ", u.Where(z => a.Skip(1).Any(f => z.Contains(f, StringComparison.OrdinalIgnoreCase)))));
                    return true;
                }
            case "bolsatoca":
                {
                    var b = LocalPlayer.Transform.root.GetComponentInChildren<GrabBagController>(true);
                    int id = int.Parse(a[1]);
                    foreach (var g in b.GetComponentsInChildren<GrabBagLayoutItemGroup>(false))
                    {
                        if (g._itemId != id)
                            continue;
                        foreach (var l in g._layoutItems)
                        {
                            if (l == null || !l.gameObject.activeInHierarchy)
                                continue;
                            var it = l.ItemInstance;
                            Dice($"toco {l.name} objeto {it?._itemID} datos {it?._data?.Name} suelto {it?.ItemObject?.name}");
                            foreach (bool u in new[] { false, true })
                                try
                                {
                                    g.OnItemInteraction.Invoke(it, u, 1);
                                    Dice($"aceptó con {u}; por lanzar {b._itemInstanceToToss?._itemID} actual {b._currentItemInstance?._itemID}");
                                    return true;
                                }
                                catch (Exception e)
                                {
                                    Dice($"con {u}: {e.Message.Split('\n')[0]}");
                                }
                            return true;
                        }
                    }
                    Dice("no está");
                    return true;
                }
            case "tocables":
                {
                    var f = Fuego();
                    var fila = new List<Transform> { f.transform.root };
                    for (int i = 0; i < fila.Count && i < 200; i++)
                    {
                        var t = fila[i];
                        for (int k = 0; k < t.childCount; k++)
                            fila.Add(t.GetChild(k));
                        var c = t.GetComponent<Collider>();
                        string z = "";
                        try
                        {
                            z = c == null
                            ? ""
                            : $" CHOQUE {c.enabled} disparador {c.isTrigger} centro {c.bounds.center.ToString("F2")} tam {c.bounds.size.ToString("F2")} [{Partes(c)}]";
                        }
                        catch (Exception e)
                        {
                            z = " " + e.Message.Split('\n')[0];
                        }
                        if (c != null)
                            Dice($"{t.parent?.name}/{t.name} capa {t.gameObject.layer} activo {t.gameObject.activeInHierarchy}{z}");
                    }
                    var cam = LocalPlayer.MainCam.transform;
                    var hs = Physics.RaycastAll(cam.position, cam.forward, 4f, ~0, QueryTriggerInteraction.Collide);
                    for (int i = 0; i < hs.Length; i++)
                        Dice($"rayo {hs[i].collider.name} de {hs[i].collider.transform.root.name} capa {hs[i].collider.gameObject.layer} a {hs[i].distance:F2}");
                    return true;
                }
            case "interactua":
                {
                    var f = Fuego();
                    f.GrabEnter();
                    f.CookingSurface.SetFocused(true);
                    f.OnInteractWithFire(new UnityEngine.InputSystem.InputAction.CallbackContext());
                    Dice("interactuó");
                    return true;
                }
            case "letreros":
                foreach (var x in a.Skip(1))
                {
                    var d = ItemDatabaseManager.ItemById(int.Parse(x));
                    foreach (var l in d._pickupPrefab.GetComponentsInChildren<Sons.Gui.Input.LinkUiElement>(true))
                        Dice($"{x} {d.Name} letrero {l.name} de {l.transform.parent?.name} id {l._uiElementId} textura {l._applyTexture} {l._texture?.name}/{l._outlineTexture?.name} material {l._applyMaterial} {l._material?.name} texto {l._applyText} {l._text}");
                }
                return true;
            case "rios":
                {
                    var c = y.position;
                    int m = LayerMask.GetMask("Water");
                    foreach (var w in UnityEngine.Object.FindObjectsOfType<Collider>().Where(w => ((1 << w.gameObject.layer) & m) != 0).OrderBy(w => w.bounds.SqrDistance(c)).Take(8))
                        Dice($"agua {w.name} de {w.transform.root.name} a {Mathf.Sqrt(w.bounds.SqrDistance(c)):F0} m; caja {w.bounds.min.ToString("F0")} a {w.bounds.max.ToString("F0")}");
                    return true;
                }
            case "letrerovivo":
                foreach (var l in UnityEngine.Object.FindObjectsOfType<Sons.Gui.Input.LinkUiElement>())
                    if (l._uiGameObject != null && l._uiGameObject.activeInHierarchy)
                    {
                        Dice($"{l.transform.root.name}/{l.name} id {l._uiElementId} textura {l._texture?.name} en pantalla {l._uiGameObject.name}");
                        foreach (var g in l._uiGameObject.GetComponentsInChildren<UnityEngine.UI.RawImage>(true))
                            Dice($"   RawImage {g.name} de {g.transform.parent?.name} {g.texture?.name} activo {g.gameObject.activeInHierarchy}/{g.enabled} color {g.color.ToString()}");
                        foreach (var g in l._uiGameObject.GetComponentsInChildren<UnityEngine.UI.Image>(true))
                            Dice($"   Image {g.name} de {g.transform.parent?.name} {g.sprite?.name} activo {g.gameObject.activeInHierarchy}/{g.enabled}");
                        foreach (var g in l._uiGameObject.GetComponentsInChildren<Renderer>(true))
                            Dice($"   Dibujo {g.name} {g.sharedMaterial?.name} {g.sharedMaterial?.mainTexture?.name} activo {g.gameObject.activeInHierarchy}/{g.enabled}");
                        foreach (var c in l._uiGameObject.GetComponentsInChildren<MonoBehaviour>(true))
                            Dice($"   parte {c.name}: {c.GetIl2CppType().Name}");
                    }
                return true;
            case "litros":
                foreach (var it in new[] { inv.LeftHandItem, inv.RightHandItem })
                    if (it != null)
                        Dice($"en la mano {it._itemID}: {(it.TryGetModule(out VolumeContainerItemInstanceModule vm)
                        ? vm.CurrentVolume + " de " + vm.MaxVolume + " " + vm._statRecipe?.name
                        : "sin agua")}; riegos {Regadera.Quedan()}");
                return true;
            case "bolsaraton":
                {
                    var b = LocalPlayer.Transform.root.GetComponentInChildren<GrabBagController>(true);
                    string r = $"RATON {b._mouseScreenPosition.x:F0} {b._mouseScreenPosition.y:F0} encima {b._isOverItem}; pantalla {Screen.width} {Screen.height};";
                    foreach (var g in b.GetComponentsInChildren<GrabBagLayoutItemGroup>(false))
                        foreach (var l in g._layoutItems)
                        {
                            if (l == null || !l.gameObject.activeInHierarchy)
                                continue;
                            var mr = l.GetComponentsInChildren<MeshRenderer>().FirstOrDefault(z => z.enabled);
                            if (mr == null)
                                continue;
                            var q = LocalPlayer.MainCam.WorldToScreenPoint(mr.bounds.center);
                            r += $" {g._itemId}:{q.x:F0},{q.y:F0}{(l.IsHighlighted ? "*" : "")}";
                            break;
                        }
                    Dice(r);
                    return true;
                }
            case "bolsasitios":
                {
                    var b = LocalPlayer.Transform.root.GetComponentInChildren<GrabBagController>(true);
                    foreach (var x in b._categoryGroups)
                        if (x._categoryType == GrabBagCategory.Cooking)
                            foreach (var yy in x._layoutItemGroups)
                                Dice($"  {yy._itemId} {yy.name} p{yy.transform.localPosition:F3} piezas {yy._layoutItems.Count} activo {yy.gameObject.activeInHierarchy}");
                    return true;
                }
            case "bolsacat":
                {
                    var b = LocalPlayer.Transform.root.GetComponentInChildren<GrabBagController>(true);
                    if (a[1] == "abre")
                        b.Open();
                    else if (a[1] == "cocina")
                        b.OpenCooking();
                    else
                        b.SetActiveCategory(GrabBagCategory.Cooking);
                    Dice($"categoría {b._activeCategory} grupo {b._activeCategoryGroup?._layoutGroupRoot?.name} encendido {b._activeCategoryGroup?._layoutGroupRoot?.activeSelf}");
                    return true;
                }
            case "lanza":
                {
                    var b = LocalPlayer.Transform.root.GetComponentInChildren<GrabBagController>(true);
                    Dice($"por lanzar {b._itemInstanceToToss?._itemID} actual {b._currentItemInstance?._itemID} objeto {b._tossedItemObject?.name}");
                    b.TossItem();
                    Dice($"lanzada {b._tossedItemObject?.name}");
                    return true;
                }
            case "frente":
                {
                    var h = System.Diagnostics.Process.GetCurrentProcess().MainWindowHandle;
                    Dice($"al frente {SetForegroundWindow(h)}");
                    return true;
                }
            case "escalas":
                foreach (var g in LocalPlayer.Transform.GetComponentsInChildren<InventoryLayoutItemGroup>(true))
                    if (g._itemId == int.Parse(a[1]))
                        foreach (var r in g.GetComponentsInChildren<MeshRenderer>(true))
                            Dice($"{r.transform.parent.name} escala {r.transform.lossyScale:F2} arriba {r.transform.up:F2} malla {r.GetComponent<MeshFilter>()?.sharedMesh?.name} puestos {r.sharedMaterials.Length} {string.Join(",", r.sharedMaterials.Select(m => m?.name))} capa {r.gameObject.layer} color {r.sharedMaterial.GetColor("_BaseColor")}");
                return true;
            case "punto":
                {
                    var pt = new Vector2(F(a[1]) * Screen.width, (1 - F(a[2])) * Screen.height);
                    foreach (var g in UnityEngine.Object.FindObjectsOfType<UnityEngine.UI.Graphic>())
                    {
                        var cv = g.canvas;
                        if (cv == null
                        || cv.renderMode == RenderMode.WorldSpace
                        || !RectTransformUtility.RectangleContainsScreenPoint(g.rectTransform, pt, cv.renderMode == RenderMode.ScreenSpaceOverlay ? null : cv.worldCamera))
                            continue;
                        var n = "";
                        for (var t = g.transform; t != null; t = t.parent)
                            n = t.name + "/" + n;
                        Dice($"{n} [{g.GetIl2CppType().Name}] color {g.color} alfa {g.canvasRenderer.GetInheritedAlpha():F2} textura {g.mainTexture?.name}");
                    }
                    return true;
                }
            case "acelera":
                {
                    var h = Fuego().CookingSurface._cookingSurfaceHookPoints;
                    for (int i = 0; i < h.Count; i++)
                    {
                        var k = h[i];
                        if (k._itemInstance == null)
                            continue;
                        if (!k.IsCooked)
                            k._cookTimeRemaining = Mathf.Min(k._cookTimeRemaining, F(a[1]));
                        else if (!k.IsBurnt)
                            k._burntTimeRemaining = Mathf.Min(k._burntTimeRemaining, F(a[1]));
                        else
                            k._destroyTimeRemaining = Mathf.Min(k._destroyTimeRemaining, F(a[1]));
                    }
                    return true;
                }
            case "sacar":
                {
                    var h = Fuego().CookingSurface._cookingSurfaceHookPoints;
                    for (int i = 0; i < h.Count; i++)
                        if (h[i]._attachedPickup != null
                        && h[i]._itemInstance != null
                        && h[i]._itemInstance._itemID == int.Parse(a[1]))
                        {
                            var pk = h[i]._attachedPickup;
                            var mi = pk.GetComponentInParent<Sons.Gameplay.PickUp>();
                            string M(ItemInstance x) => x == null ? "sin objeto"
                            : x.TryGetModule(out PerishableItemInstanceModule z) ? z._currentState.ToString()
                            : "sin módulo";
                            Dice($"punto {i}: el puesto dice {M(h[i]._itemInstance)}; {pk.GetIl2CppType().Name} dice {M(mi?.GetItemInstance(false))}");
                            pk.Collect();
                            Dice("sacada");
                            break;
                        }
                    return true;
                }
            case "estados":
                {
                    var g = ItemTools.GetInventoryLayoutItemGroup(int.Parse(a[1]));
                    var todos = "";
                    foreach (var it in inv.GetItemInstancesOfType(int.Parse(a[1])))
                        todos += it.TryGetModule(out PerishableItemInstanceModule q) ? $"{q._currentState} " : "? ";
                    Dice($"en la mochila {todos}");
                    foreach (var l in g._layoutItems)
                    {
                        if (!l.gameObject.activeSelf)
                            continue;
                        PerishableItemInstanceModule m = null;
                        bool hay = l.ItemInstance != null && l.ItemInstance.TryGetModule(out m);
                        var r = l.GetComponentInChildren<MeshRenderer>(true);
                        Dice($"pieza {l.name}: {(hay ? m._currentState + $" le quedan {m._remainingSecondsUntilDecay:F0}" : "sin estado")}; {r?.sharedMaterial?.name} giro {(r == null ? 0 : Vector3.Angle(r.transform.up, Vector3.up)):F0}");
                    }
                    return true;
                }
            case "vale":
                {
                    var c = Fuego().CookingSurface;
                    foreach (var x in a.Skip(1))
                        Dice($"la fogata acepta {x}: {c.IsValidItem(int.Parse(x))}; recetas {c._recipeDatabase.FindRecipesWithIngredient(int.Parse(x), false).Count}; misma base {c._recipeDatabase.Pointer == LocalPlayer.Vitals._cookingRecipeDatabase.Pointer}");
                    return true;
                }
            case "alfuego":
                {
                    var c = Fuego().CookingSurface;
                    var it = inv.GetItemInstanceOfType(int.Parse(a[1])) ?? new ItemInstance(int.Parse(a[1]));
                    Dice($"al fuego {a[1]}: {c.TryAddItem(it)}");
                    return true;
                }
            case "brasas":
                {
                    var f = Fuego();
                    var h = f.CookingSurface._cookingSurfaceHookPoints;
                    for (int i = 0; i < h.Count; i++)
                    {
                        var k = h[i];
                        if (k._itemInstance == null)
                            continue;
                        Dice($"punto {i}: {k._itemInstance._itemID} cocido {k.IsCooked} quemado {k.IsBurnt} acabado {k.IsDestroyed}; falta cocer {k._cookTimeRemaining:F1} quemar {k._burntTimeRemaining:F1} perder {k._destroyTimeRemaining:F1}; estado {k._perishableModule?._currentState}; recoger {k._attachedPickup?.name}");
                        if (a.Length > 1)
                            Arbol(k.transform);
                    }
                    Dice($"prendido {f.IsLit}; reloj x{Time.timeScale}");
                    return true;
                }
            case "oyevitales":
                if (_oye)
                    return true;
                _oye = true;
                new HarmonyLib.Harmony("agricultura.prueba.vitales").Patch(HarmonyLib.AccessTools.Method(typeof(TheForest.Items.Utils.ItemUtils), "ApplyEffectsToPlayerStats", new[] { typeof(StatEffect), typeof(bool) }), prefix: new HarmonyLib.HarmonyMethod(typeof(Prueba), nameof(OyeVital)));
                Dice("oyendo vitales");
                return true;
            case "consola":
                TheForest.DebugConsole.Instance.SendCommand(string.Join(" ", a.Skip(1)));
                Dice("consola " + string.Join(" ", a.Skip(1)));
                return true;
            case "anclas":
                {
                    var c = Fuego();
                    var h = c.CookingSurface._cookingSurfaceHookPoints;
                    for (int i = 0; i < h.Count; i++)
                    {
                        var d = h[i]._itemAnchorLocalOffsetData;
                        Dice($"puesto {i} {h[i].name} p{c.transform.InverseTransformPoint(h[i].transform.position):F3} giro {(Quaternion.Inverse(c.transform.rotation) * h[i].transform.rotation).eulerAngles:F0} tabla {d?.name} {d?.Pointer} de {d?._anchorOffsets.Count}");
                        if (d == null || i > 0 && h[i - 1]._itemAnchorLocalOffsetData == d)
                            continue;
                        for (int k = 0; k < d._anchorOffsets.Count; k++)
                        {
                            var o = d._anchorOffsets[k];
                            Dice($"   {o._itemId} p{o._position:F3} r{o._rotation.eulerAngles:F0} e{o._scale:F2}");
                        }
                    }
                    foreach (var d in Resources.FindObjectsOfTypeAll<Sons.Gameplay.ItemAnchorLocalOffsetData>())
                        Dice($"tabla cargada {d.name} de {d._anchorOffsets.Count}");
                    return true;
                }
            case "baja":
                {
                    var v = LocalPlayer.Vitals;
                    v._fullness.SetCurrentValue(F(a[1]));
                    v._health.SetCurrentValue(F(a[2]));
                    v._hydration.SetCurrentValue(F(a[3]));
                    Dice($"bajadas a {a[1]} {a[2]} {a[3]}");
                    return true;
                }
            case "lleno":
                {
                    var v = LocalPlayer.Vitals;
                    v.SetFullVitality();
                    v.SetFullHealth();
                    v._hydration._currentValue = 100;
                    v._fullness._currentValue = 100;
                    v._rested._currentValue = 100;
                    return true;
                }
            case "vitales":
                {
                    var v = LocalPlayer.Vitals;
                    Dice($"vitales: salud {v._health._currentValue:F1} llenura {v._fullness._currentValue:F1} agua {v._hydration._currentValue:F1} energía {v._stamina._currentValue:F1} descanso {v._rested._currentValue:F1}");
                    return true;
                }
            case "pondes":
                {
                    var v = LocalPlayer.Vitals;
                    v.SetRest(F(a[1]));
                    v.SetStamina(F(a[2]));
                    return true;
                }     // descanso y estamina
            case "texbusca":
                foreach (var x in Resources.FindObjectsOfTypeAll<Texture2D>())
                    if (x.name.Contains(a[1], StringComparison.OrdinalIgnoreCase))
                        Dice($"textura {x.name} {x.width}x{x.height}");
                return true;
            case "vacia":
                {
                    var v = LocalPlayer.Vitals;
                    v.SetFullness(0);
                    v.SetHydration(0);
                    v.SetRest(5);
                    v.SetStamina(5);
                    v.SetHealth(40);
                    return true;
                }
            case "dificil":
                Sons.Gameplay.GameSetup.GameSetupManager.SetSetting("GameSetting.Survival.ConsumableEffects", a[1] == "si" ? "Hard" : "Normal");
                Dice($"consumibles {(string)Sons.Gameplay.GameSetup.GameSetupManager.GetConsumableEffectsSetting()} x{LocalPlayer.Stats.HardSurvivalConsumablePositiveMultiplier} x{LocalPlayer.Stats.HardSurvivalConsumableNegativeMultiplier}");
                return true;
            case "modo":
                Sons.Gameplay.GameSetup.GameSetupManager.SetMode(a[1]);
                Dice($"modo {TheForest.Utils.GameSetup.IsHardSurvivalMode}");
                return true;
            case "factores":
                foreach (var t in new[] { StatEffect.Types.Fullness, StatEffect.Types.Hydration, StatEffect.Types.Stamina, StatEffect.Types.Rest, StatEffect.Types.Health })
                    Dice($"{t} x{TheForest.Items.Utils.ItemUtils.GetSurvivalSettingConsumablePositiveInfluenceModifier(t)}");
                Dice($"malo x{TheForest.Items.Utils.ItemUtils.SurvivalSettingConsumableNegativeInfluenceModifier()}");
                return true;
            case "asar":
                {
                    int id = int.Parse(a[1]);
                    CookingRecipe q = null;
                    var db = LocalPlayer.Vitals._cookingRecipeDatabase;
                    for (int i = 0; i < db._recipes.Count; i++)
                        if (!db._recipes[i]._requiresCookingPot
                        && db._recipes[i]._ingredients.Count == 1
                        && db._recipes[i]._ingredients[0].ItemId == id)
                            q = db._recipes[i];
                    foreach (var h in Fuego().CookingSurface._cookingSurfaceHookPoints)
                        if (h.IsAvailable())
                        {
                            h.Initialize(new ItemInstance(id), q, true);
                            Dice($"al fuego con {q?.name}, faltan {h._cookTimeRemaining}");
                            break;
                        }
                    return true;
                }
            case "fuegomira":
                foreach (var h in Fuego().CookingSurface._cookingSurfaceHookPoints)
                    if (!h.IsAvailable())
                    {
                        if (a.Length > 1)
                            h._cookTimeRemaining = Mathf.Min(h._cookTimeRemaining, F(a[1]));
                        Dice($"asada {h.IsCooked} quemada {h.IsBurnt} faltan {h._cookTimeRemaining:F1} estado {h._perishableModule?._currentState}");
                    }
                return true;
            case "fuegoquita":
                foreach (var h in Fuego().CookingSurface._cookingSurfaceHookPoints)
                    if (!h.IsAvailable())
                    {
                        h._attachedPickup.Collect();
                        Dice("recogida");
                    }
                return true;
            case "letrero":
                {
                    var h = Resources.FindObjectsOfTypeAll<HudGui>().FirstOrDefault(x => x.gameObject.scene.IsValid());
                    var v = h._inventoryItemInfoView;
                    void D(Transform t, string s)
                    {
                        var r = t.TryCast<RectTransform>();
                        string z = "";
                        foreach (var c in t.GetComponents<Component>())
                            z += c.GetIl2CppType().Name + " ";
                        var ri = t.GetComponent<UnityEngine.UI.RawImage>();
                        Dice($"{s}{t.name} {(t.gameObject.activeSelf ? "" : "(apagado) ")}pos {r?.anchoredPosition} tam {r?.sizeDelta} rect {r?.rect.size} ancla {r?.anchorMin}{r?.anchorMax} [{z}] {ri?.texture?.name} {ri?.color}");
                        for (int i = 0; i < t.childCount; i++)
                            D(t.GetChild(i), s + "  ");
                    }
                    D(v._root.transform, "");
                    return true;
                }
            case "texturas":
                foreach (var t in Resources.FindObjectsOfTypeAll<Texture2D>())
                {
                    var n = t.name.ToLowerInvariant();
                    if (a.Skip(1).Any(n.Contains))
                        Dice($"textura {t.name} {t.width}x{t.height}");
                }
                return true;
            case "iconosbuff":
                {
                    var g = Resources.FindObjectsOfTypeAll<Sons.VitalsGui>().First();
                    foreach (StatEffect.Types t in Enum.GetValues(typeof(StatEffect.Types)))
                    {
                        g.GetIconsFromStatEffectType(t, out var i, out var j);
                        Dice($"{t}: {i?.name} / {j?.name}");
                    }
                    foreach (var r in g.GetComponentsInChildren<Renderer>(true))
                        if (r.sharedMaterial != null && r.sharedMaterial.HasProperty("_MainTex"))
                            Dice($"dibujo {r.name} de {r.transform.parent?.name}: {r.sharedMaterial.name} {r.sharedMaterial.mainTexture?.name}");
                    return true;
                }
            case "carta":
                {
                    var h = Resources.FindObjectsOfTypeAll<HudGui>().First(x => x.gameObject.scene.IsValid());
                    var bo = Objetos.BolsaDelFuego;
                    Dice($"bolsa {bo != null} hoja {bo?._activeCategory} ratón {bo?._mouseScreenPosition} pantalla {Screen.width}x{Screen.height} {Carta.Estado}");
                    foreach (var v in h._cookingRecipeViews)
                        if (v != null && v.gameObject.activeInHierarchy)
                            Dice($"  fila {v._recipe?.name} se puede {v.IsCraftable} caja {Carta.De(v)}");
                    return true;
                }
            case "lona":
                {
                    var bo = Objetos.BolsaDelFuego;
                    for (int i = 0; i < bo._categoryGroups.Count; i++)
                    {
                        var g = bo._categoryGroups[i];
                        string s = "";
                        foreach (var z in g._layoutItemGroups)
                            if (z != null)
                                s += z._itemId + " ";
                        Dice($"{g._categoryType} {g._layoutGroupRoot?.name} {g._layoutGroupRoot?.activeInHierarchy}: {s}");
                    }
                    if (a.Length > 1)
                        bo.SetActiveCategory((GrabBagCategory)int.Parse(a[1]));
                    return true;
                }
            // sin teclado ni ratón, para cuando la persona está usando el PC
            case "abrelona":
                Fogon.Todos[0].Fuegos[0]._cookingSystem.OnInteractWithFire(new UnityEngine.InputSystem.InputAction.CallbackContext());
                return true;
            case "hojasig":
                {
                    var z = Objetos.BolsaDelFuego;
                    var v = z._cookingSurface.GetValidGrabBagCategories();
                    int n = z._categoryGroups.Count, i = z._activeCategoryIndex, p = int.Parse(a[1]);
                    string de = z._activeCategory.ToString();
                    for (int k = 0; k < n; k++)
                    {
                        i = (i + p + n) % n;
                        var g = z._categoryGroups[i];
                        if (!v.Contains(g._categoryType))
                            continue;
                        bool hay = false;
                        foreach (var x in g._layoutItemGroups)
                            if (x != null && inv.AmountOf(x._itemId) > 0)
                                hay = true;
                        if (hay)
                            break;
                    }
                    string pide = z._categoryGroups[i]._categoryType.ToString();
                    z.SetActiveCategory(z._categoryGroups[i]._categoryType);
                    Dice($"{(p > 0 ? "R" : "Q")}: {de} → pide {pide} → {z._activeCategory}");
                    return true;
                }
            case "cartaarbol":
                {
                    var h = Resources.FindObjectsOfTypeAll<HudGui>().First(x => x.gameObject.scene.IsValid());
                    var c = h._cookingRecipeInfoView.GetComponentInParent<Canvas>();
                    Dice($"lienzo {c.name} {c.renderMode} cámara {c.worldCamera?.name} raíz {c.rootCanvas.name} {c.rootCanvas.renderMode} cámara {c.rootCanvas.worldCamera?.name}");
                    var v = h._cookingRecipeViews[0];
                    Dice($"fondos {v._backgroundPanels?.Count}");
                    foreach (var r in v.GetComponentsInChildren<RectTransform>(false))
                    {
                        var w = new Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<Vector3>(4);
                        r.GetWorldCorners(w);
                        Dice($"  {r.name} {r.rect.size} mundo {w[0]} {w[2]} {r.GetComponent<UnityEngine.UI.Graphic>()?.GetIl2CppType().Name}");
                    }
                    return true;
                }
            case "ollaing":
                {
                    var z = Objetos.BolsaDelFuego;
                    var p = z._cookingSurface.GetCookingPot;
                    string s = "";
                    foreach (var x in p._ingredients)
                        s += $"{x.ItemId}x{x.Count} ";
                    Dice($"adentro {p._ingredients.Count}: {s}; mejor {p.BestCompleteRecipe?.name}; posibles {p._availableRecipes?.Count}; por lanzar {z._itemInstanceToToss?._itemID} actual {z._currentItemInstance?._itemID} quieta {z.IsItemIdle()} olla quieta {p.IsItemIdle} volando {z._tossedItemObject != null} cuenta {z._itemCount}; {Carta.Estado}");
                    return true;
                }
            case "tuerca":
                {
                    var o = Objetos.BolsaDelFuego._cookingSurface.GetCookingPot;
                    if (a.Length > 1)
                        o._cookingCog.OnMouseExit();
                    else
                        o._cookingCog.OnMouseEnter();
                    return true;
                }
            case "cartaclic":
                {
                    var o = Objetos.BolsaDelFuego._cookingSurface.GetCookingPot;
                    o._cookingCog.OnInteract(new UnityEngine.InputSystem.InputAction.CallbackContext());
                    return true;
                }
            case "cartapon": Carta.Elegir(a[1]); return true;
            case "ollamide":
                {
                    var f = Fogon.Todos[0];
                    foreach (var x in f.Fuegos)
                        foreach (var r in x._cookingSystem.CookingSurface.GetCookingPot._cookingCog.transform.parent.GetComponentsInChildren<Renderer>(false))
                            if (r.enabled)
                            {
                                var bb = r.bounds;
                                Dice($"{r.name}: de {bb.min.y - f.transform.position.y:F2} a {bb.max.y - f.transform.position.y:F2}, ancho {bb.size.x:F2}");
                            }
                    return true;
                }
            case "lonacats":
                {
                    var l = Objetos.BolsaDelFuego._cookingSurface.GetValidGrabBagCategories();
                    string s = "";
                    foreach (var z in l)
                        s += z + " ";
                    Dice($"hojas: {s}; índice {Objetos.BolsaDelFuego._activeCategoryIndex}");
                    return true;
                }
            case "lonasitio":
                foreach (var g in Objetos.BolsaDelFuego._activeCategoryGroup._layoutItemGroups)
                    if (g._itemId == int.Parse(a[1]))
                        g.transform.localPosition = new Vector3(F(a[2]), 0, F(a[3]));
                return true;
            case "asada":
                {
                    foreach (var it in inv.GetItemInstancesOfType(int.Parse(a[1])))
                        if (it.TryGetModule(out PerishableItemInstanceModule m))
                            m.SetState(Enum.Parse<PerishableItemData.State>(a.Length > 2 ? a[2] : "Cooked"), 9999, true);
                    return true;
                }
            case "piezas":
                {
                    int k = 0;
                    foreach (var it in inv.GetItemInstancesOfType(int.Parse(a[1])))
                    {
                        string z = "sin módulo";
                        if (it.TryGetModule(out PerishableItemInstanceModule m))
                            z = $"{m._currentState} datos {m.CurrentStateData?.State} {Efectos(m.CurrentStateData?.StatEffects)} quedan {m._remainingSecondsUntilDecay:F0}";
                        Dice($"[{k++}] {z}");
                    }
                    var ap = inv.GetItemInstanceOfType(int.Parse(a[1]));
                    if (ap != null)
                    {
                        var l = ap.GetStatEffects().TryCast<Il2CppSystem.Collections.Generic.List<StatEffect>>();
                        Dice("daría " + (l == null ? "otra lista" : Efectos(l)));
                    }
                    return true;
                }
            case "sinajuste": Sazon.Cruda(a[1] == "si"); return true;
            case "come":
                {
                    var g = ItemTools.GetInventoryLayoutItemGroup(int.Parse(a[1]));
                    var e = g?.GetComponentInChildren<InventoryEdibleItem>(true);
                    Dice($"comer {a[1]}: {e != null && e.TryPerformAction(inv.GetItemInstanceOfType(int.Parse(a[1])), false)}");
                    return true;
                }
        }
        return false;
    }
}
#endif
