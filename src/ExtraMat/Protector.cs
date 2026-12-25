// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// Los objetos hechos con ItemTools.ItemBuilder llevan un componente del cargador que hereda de uno del juego. La limpieza de memoria
// del juego no ve lo que ese componente guarda, lo recicla mientras se usa y el juego se cierra al abrir la mochila. Aquí se retiene.
using System;
using System.Collections.Generic;
using Il2CppInterop.Runtime;
using RedLoader;
using SonsSdk;
using UnityEngine;
namespace ExtraMat;

internal static class Protector
{
    private static readonly List<(Component de, List<IntPtr> manijas)> _retenidos = new();

    internal static void Poner()
    {
#if PRUEBA
        if (System.IO.File.Exists(System.IO.Path.Combine(Application.dataPath, "..", "UserData", "ExtraMat_SinProtector.txt")))
        {
            RLog.Msg("[ExtraMat] sin protector");
            return;
        }
#endif
        try
        {
            var m = HarmonyLib.AccessTools.Method(HarmonyLib.AccessTools.Inner(typeof(ItemTools), "CustomItemRenderable"), "Init");
            if (m == null)
                return;    // otra versión del cargador: no hay nada que cuidar
            new HarmonyLib.Harmony("extramat.protector").Patch(m, postfix: new HarmonyLib.HarmonyMethod(typeof(Protector), nameof(Retener)));
        }
        catch (Exception ex) { RLog.Warning("[ExtraMat] Item guard is off: " + ex.Message); }
    }

    /// <summary>Suelta lo de partidas anteriores, cuyos objetos ya no existen.</summary>
    internal static void Limpiar() =>
        _retenidos.RemoveAll(r =>
        {
            if (r.de != null)
                return false;
            foreach (var h in r.manijas)
                IL2CPP.il2cpp_gchandle_free(h);
            return true;
        });

    public static unsafe void Retener(Component __instance)
    {
        try
        {
            var manijas = new List<IntPtr>();
            IntPtr objeto = __instance.Pointer;
            for (IntPtr c = IL2CPP.il2cpp_object_get_class(objeto); c != IntPtr.Zero; c = IL2CPP.il2cpp_class_get_parent(c))
            {
                IntPtr paso = IntPtr.Zero, f;
                while ((f = IL2CPP.il2cpp_class_get_fields(c, ref paso)) != IntPtr.Zero)
                {
                    if ((IL2CPP.il2cpp_field_get_flags(f) & 0x50) != 0)
                        continue;
                    var clase = IL2CPP.il2cpp_class_from_type(IL2CPP.il2cpp_field_get_type(f));
                    if (IL2CPP.il2cpp_class_is_valuetype(clase))
                        continue;
                    IntPtr v = *(IntPtr*)(objeto + (int)IL2CPP.il2cpp_field_get_offset(f));
                    if (v != IntPtr.Zero)
                        manijas.Add(IL2CPP.il2cpp_gchandle_new(v, false));
                }
            }
            _retenidos.Add((__instance, manijas));
#if PRUEBA
            RLog.Msg($"[ExtraMat] retenido {__instance.GetComponentInParent<Sons.Inventory.InventoryLayoutItemGroup>(true)?._itemId}: {manijas.Count} partes");
#endif
        }
        catch (Exception ex) { RLog.Warning("[ExtraMat] Item guard: " + ex.Message); }
    }
}
