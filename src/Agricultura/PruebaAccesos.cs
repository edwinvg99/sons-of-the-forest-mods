// SOLO PARA PRUEBAS (-p:Prueba=si). Órdenes de los accesos rápidos.
#if PRUEBA
using System;
using System.Linq;
using RedLoader;
using Sons.Inventory;
using Sons.Items.Core;
using TheForest.Utils;
using UnityEngine;
namespace Agricultura;

internal static partial class Prueba
{
    private static string Ruta(Transform t)
    {
        string r = t.name;
        for (t = t.parent; t != null; t = t.parent)
            r = t.name + "/" + r;
        return r;
    }

    private static InventoryBagController Morral()
    {
        var c = LocalPlayer.Inventory._inventoryCutscene._inventoryBagController;
        if (c != null && c._quickSelectLayoutItems != null)
            return c;
        InventoryBagController m = null;
        foreach (var x in Resources.FindObjectsOfTypeAll<InventoryBagController>())
        {
            Dice($"morral {Ruta(x.transform)} escena {x.gameObject.scene.name} piezas {x._quickSelectLayoutItems?.Count}");
            if (m == null || x.gameObject.scene.IsValid())
                m = x;
        }
        return m;
    }

    private static bool Accesos(string[] a)
    {
        var inv = LocalPlayer.Inventory;
        switch (a[0])
        {
            case "accesos":
                {
                    var b = Morral();
                    Dice($"morral {b.name} activo {b.gameObject.activeInHierarchy}; piezas {b._quickSelectLayoutItems.Count}: " + string.Join(" ", b._quickSelectLayoutItems.ToArray().Select(x => x == null ? "nulo" : $"{x._itemId}/{x._slotType}")));
                    for (int i = 0; i < b._quickSlotHookPoints.Count; i++)
                    {
                        var h = b._quickSlotHookPoints[i];
                        var d = h._itemAnchorLocalOffsetData;
                        Dice($"puesto {i} {h.name} {h._slotType} tabla {d?.name} de {d?._anchorOffsets.Count} padre {h.transform.parent.name} tiene {h._layoutItem?._itemId} tablaIds {(d == null ? "" : string.Join(" ", d._anchorOffsets.ToArray().Select(x => x._itemId)))}");
                    }
                    var q = inv._quickSlots;
                    Dice("ranuras " + string.Join(" ", q.ToArray().Select(s => $"{s._type}:{s._itemId}")));
                    var t = LocalPlayer.Transform.GetComponentInChildren<TheForest.Items.Inventory.ItemHotkeyController>(true)?._hotkeySaveData;
                    if (t != null)
                        Dice($"teclas der {string.Join(" ", t.RightHandItemIds.ToArray())} izq {string.Join(" ", t.LeftHandItemIds.ToArray())}");
                    return true;
                }
            case "pieza":
                {
                    var b = Morral();
                    int id = int.Parse(a[1]);
                    var x = b._quickSelectLayoutItems.ToArray().FirstOrDefault(z => z != null && z._itemId == id);
                    if (x == null)
                    {
                        Dice("no hay pieza " + id);
                        return true;
                    }
                    void Ve(Transform t, string s)
                    {
                        Dice($"{s}{t.name} on {t.gameObject.activeSelf} capa {t.gameObject.layer} p{t.localPosition:F3} r{t.localEulerAngles:F0} e{t.localScale:F2} [{string.Join(",", t.GetComponents(Il2CppInterop.Runtime.Il2CppType.Of<Component>()).Select(c => c.GetIl2CppType().Name))}]");
                        for (int i = 0; i < t.childCount; i++)
                            Ve(t.GetChild(i), s + "  ");
                    }
                    Dice($"pieza de {id} en {x.transform.parent.name}; esc mundo {x.transform.lossyScale:F2}");
                    Ve(x.transform, " ");
                    foreach (var h in b._quickSlotHookPoints)
                        if (h._itemAnchorLocalOffsetData != null)
                            foreach (var o in h._itemAnchorLocalOffsetData._anchorOffsets)
                                if (o._itemId == id)
                                    Dice($"  ancla {h.name}: p{o._position:F3} r{o._rotation.eulerAngles:F0} e{o._scale:F2}");
                    return true;
                }
            case "ajuste":
                {
                    int id = int.Parse(a[1]);
                    float F(int i) => float.Parse(a[i], System.Globalization.CultureInfo.InvariantCulture);
                    for (int i = 0; i < global::Agricultura.Accesos.Van.Length; i++)
                        if (global::Agricultura.Accesos.Van[i].Id == id)
                            global::Agricultura.Accesos.Van[i] = (id, global::Agricultura.Accesos.Van[i].De, new Vector3(F(2), F(3), F(4)), new Vector3(F(5), F(6), F(7)), F(8));
                    Dice("ajustado " + id);
                    return true;
                }
            case "ganchos":
                {
                    var b = Resources.FindObjectsOfTypeAll<InventoryBagController>().FirstOrDefault(x => x.gameObject.activeInHierarchy);
                    if (b == null)
                    {
                        Dice("mochila guardada");
                        return true;
                    }
                    var k = LocalPlayer.MainCamTr;
                    foreach (var h in b._quickSlotHookPoints)
                    {
                        var t = h.transform;
                        Dice($"{h.name}: hacia mí {t.InverseTransformDirection(-k.forward):F2} arriba {t.InverseTransformDirection(Vector3.up):F2} derecha {t.InverseTransformDirection(k.right):F2} en pantalla {k.GetComponent<Camera>()?.WorldToViewportPoint(t.position):F2}");
                    }
                    return true;
                }
            case "tecla":
                {
                    var t = LocalPlayer.Transform.GetComponentInChildren<TheForest.Items.Inventory.ItemHotkeyController>(true)._hotkeySaveData;
                    t.RightHandItemIds[int.Parse(a[1])] = int.Parse(a[2]);
                    t.LeftHandItemIds[int.Parse(a[1])] = -1;
                    Dice($"tecla {a[1]} = {a[2]}");
                    return true;
                }
            case "partida":
                {
                    string N(Func<string> f)
                    {
                        try
                        {
                            return f();
                        }
                        catch (Exception ex)
                        {
                            return ex.GetType().Name;
                        }
                    }
                    Dice($"invitado se guarda en {N(() => TheForest.Save.PlayerSpawn.GetClientSaveFileName())}; elegida {N(() => Sons.Gameplay.GameSetup.GameSetupManager.GetSelectedSaveId().ToString())}");
                    return true;
                }
            case "permisos":
                Dice("permisos " + string.Join(" ", Enumerable.Range(21701, 17).Select(i =>
                {
                    var d = ItemDatabaseManager.ItemById(i);
                    return $"{d._name.Replace("Agro_", "")}:{(d._allowQuickSelect ? "cuelga" : "-")}/{(d.IsHotkeyable() ? "tecla" : "-")}";
                })));
                return true;
            case "cuelga":
                foreach (var s in a.Skip(1))
                    Dice($"colgar {s}: {inv.TryAddItemToQuickSlot(ItemDatabaseManager.ItemById(int.Parse(s)), true)}");
                return true;
            case "descuelga":
                foreach (var s in a.Skip(1))
                    Dice($"descolgar {s}: {inv.TryRemoveItemFromQuickSlot(ItemDatabaseManager.ItemById(int.Parse(s)))}");
                return true;
        }
        return false;
    }
}
#endif
