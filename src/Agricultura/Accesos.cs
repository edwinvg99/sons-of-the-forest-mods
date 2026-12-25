// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// Los accesos rápidos: la mochila que se saca con las cosas colgadas, y las teclas del 0 al 9.
// La mochila del juego trae una pieza fija por cada objeto que se puede colgar, y cada gancho una tabla con cómo va puesto. A lo nuestro hay que hacerle las dos cosas.
using System;
using System.Collections.Generic;
using RedLoader;
using Sons.Gameplay;
using Sons.Inventory;
using Sons.Items.Core;
using TheForest.Items.Inventory;
using UnityEngine;
using Ancla = Sons.Gameplay.ItemAnchorLocalOffsetData.ItemAnchorLocalOffsetDataElement;
namespace Agricultura;

internal static class Accesos
{
    /// <summary>Lo que tiene sentido tener a la mano, de qué objeto del juego se copia la pieza, y cuánto se gira y se corre en su gancho. Lo que solo sirve para la olla no entra.</summary>
    internal static readonly (int Id, int De, Vector3 Giro, Vector3 Corre, float Escala)[] Van = {
        (Arepa.Id, 433, new(90, 0, 0), Vector3.zero, 1.05f), (Objetos.Maiz, 454, new(90, 0, 0), new(0, 0, 0.005f), 1f), (Objetos.Tomate, 454, new(90, 0, 0), Vector3.zero, 1f), (Objetos.Cana, 454, new(90, 0, 0), new(0, 0, 0.03f), 0.75f), (Objetos.Zanahoria, 454, new(90, 0, 0), new(0, 0, 0.02f), 1f),
        (Objetos.Aji, 454, new(90, 0, 0), new(0, 0, 0.015f), 1f), (Objetos.Seca, 454, new(90, 0, 0), Vector3.zero, 1f), (Objetos.Panela, 454, new(90, 0, 0), Vector3.zero, 1f), (Azada.Id, Azada.Hacha, Vector3.zero, Vector3.zero, 0), (Objetos.Regadera, 426, Vector3.zero, new(0, 0, .16f), .5f) };
    private static bool _parche;

    internal static bool Va(int id)
    {
        foreach (var v in Van) if (v.Id == id) return true;
        return false;
    }

    /// <summary>La copia hereda del objeto del juego el permiso de colgarse. Lo que no se come crudo no lo lleva; la bolsa sí va en una tecla, para abrirla.</summary>
    internal static void Permisos(ItemData d)
    {
        d._allowQuickSelect = Va(d._id);
        d._canBeHotKeyed = Va(d._id) || d._id == Objetos.Bolsa;
    }

    internal static void EnElMundo()
    {
        if (_parche) return;
        _parche = true;
        var h = new HarmonyLib.Harmony("agricultura.accesos");
        h.Patch(HarmonyLib.AccessTools.Method(typeof(InventoryBagController), nameof(InventoryBagController.Initialize)), prefix: new HarmonyLib.HarmonyMethod(typeof(Accesos), nameof(AlSacarla)));
        h.Patch(HarmonyLib.AccessTools.Method(typeof(ItemHotkeyController), nameof(ItemHotkeyController.DoConsumedItemHotkey)), prefix: new HarmonyLib.HarmonyMethod(typeof(Accesos), nameof(AlUsarTecla)));
    }

    /// <summary>La mochila de la mano se arma cada vez: aquí se le agregan nuestras piezas antes de que reparta lo colgado.</summary>
    public static void AlSacarla(InventoryBagController __instance)
    {
        try
        {
            var l = __instance._quickSelectLayoutItems;
            if (l == null)
                return;
            var molde = new Dictionary<int, QuickSelectLayoutItem>();
            foreach (var x in l)
                if (x != null)
                    molde[x._itemId] = x;
            foreach (var v in Van)
            {
                if (molde.ContainsKey(v.Id) || !molde.TryGetValue(v.De, out var de))
                    continue;
                var c = UnityEngine.Object.Instantiate(de.gameObject, de.transform.parent, false);
                c.SetActive(false);
                c.name = "Agro_" + v.Id;
                var p = c.GetComponent<QuickSelectLayoutItem>();
                p._itemId = v.Id;
                foreach (var r in c.GetComponentsInChildren<ItemRenderable>(true))
                {
                    r._itemId = v.Id;
                    if (v.Escala > 0)
                        r.transform.localScale = Vector3.one * v.Escala;
                    if (v.Id == Azada.Id)
                    {
                        if (r.GetComponent<AzadaVista>() == null)
                            r.gameObject.AddComponent<AzadaVista>();
                    }
                    else if (r.GetComponent<ComidaVista>() == null)
                        r.gameObject.AddComponent<ComidaVista>();
                }
                l.Add(p);
            }
            foreach (var g in __instance._quickSlotHookPoints)
            {
                var t = g == null ? null : g._itemAnchorLocalOffsetData;
                if (t == null)
                    continue;
                var hay = new Dictionary<int, Ancla>();
                foreach (var a in t._anchorOffsets)
                    hay[a._itemId] = a;
                foreach (var v in Van)
                {
                    if (!hay.TryGetValue(v.De, out var a))
                        continue;
                    bool ya = hay.TryGetValue(v.Id, out var n);
                    if (!ya)
                        n = new Ancla();
                    bool chico = v.De is 433 or 454;
                    n.Set(v.Id, a._position + v.Corre, chico ? Quaternion.Euler(v.Giro) : a._rotation * Quaternion.Euler(v.Giro), Vector3.one);
                    if (!ya)
                        t._anchorOffsets.Add(n);
                }
            }
        }
        catch (Exception ex) { RLog.Error("[Agro] accesos: " + ex); }
    }

    /// <summary>La bolsa figura como algo que se come. Con su tecla se abre: que el juego no se la trague.</summary>
    public static bool AlUsarTecla(int itemId)
    {
        if (itemId != Objetos.Bolsa)
            return true;
        try
        {
            Bolsa.Abrir();
        }
        catch (Exception ex)
        {
            RLog.Warning("[Agro] tecla de la bolsa: " + ex.Message);
        }
        return false;
    }
}
