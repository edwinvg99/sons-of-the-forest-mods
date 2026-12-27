// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// Mover lo construido manteniendo la tecla de desarmar, igual que con los muebles del juego.
// El juego ya sabe hacerlo; aquí se le quitan los tres estorbos que tenía con lo nuestro: no deja levantar un aparato que tenga cables, muestra lo levantado a
// tamaño real en la mano (y algo grande tapa la pantalla), y lo pone de espaldas. Lo que tenía adentro lo pasa cada mod con Mudanza.
using System;
using System.Collections.Generic;
using Construction;
using HarmonyLib;
using RedLoader;
using Sons.Crafting.Structures;
using UnityEngine;
namespace Comun;

internal static class Mover
{
    /// <summary>El renglón de la guía de cada mod que tiene cosas para poner.</summary>
    internal static string Titulo => Idioma.T("Mover lo que ya pusiste", "Moving what you placed");
    internal static string Texto =>
        Idioma.T("Mira la construcción y mantén la tecla de desmontar del juego (C si no la cambiaste). La cargas, eliges el sitio y haces clic. Se va con lo que tenga adentro.", "Look at the structure and hold the game's dismantle key (C unless you changed it). You carry it, choose the spot and click. What is inside goes with it.");
    /// <summary>Lo más grande que se ve en la mano, en metros, y dónde queda su centro respecto al hueso de la mano.</summary>
    internal static float Cabe = .26f;
    internal static Vector3 Sitio = new(.77f, .912f, -.237f), Giro = new(14.9f, 294.4f, 354.7f);
    private const float Hueso = 2.5f;
    private const int Pose = 620;
    private static readonly Dictionary<int, StructureRecipe> _mias = new();
    private static readonly Dictionary<int, Bounds> _bultos = new();
    private static bool _parche;

    /// <summary>Se llama una vez por plano, cuando su modelo ya está armado.</summary>
    internal static void Poner(StructureRecipe r)
    {
        try
        {
            r._relocateMode = StructureRecipe.RelocateModeType.Relocate;
            r._relocateAnimHeldItemId = Pose;
            _mias[r._id] = r;
            _bultos[r._id] = Bulto(r._builtPrefab.transform.Find("Renderables") ?? r._builtPrefab.transform);
            Acomodar(r);
            Apoyos(r._structureNodePrefab?.transform, _bultos[r._id]);
            if (_parche)
                return;
            _parche = true;
            Parchar();
        }
        catch (Exception ex)
        {
            RLog.Warning($"[{typeof(Mover).Assembly.GetName().Name}] mover {r?.name}: {ex.Message}");
        }
    }

    internal static void Acomodar()
    {
        foreach (var r in _mias.Values) if (r != null) Acomodar(r);
    }

    private static void Acomodar(StructureRecipe r)
    {
        var b = _bultos[r._id];
        float e = Hueso * Mathf.Min(1, Cabe / Mathf.Max(.1f, Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z))));
        var g = Quaternion.Euler(Giro);
        r._relocateBoneScale = Vector3.one * e;
        r._relocateBoneRot = g;
        r._relocateBonePos = Sitio - g * (b.center * e);
    }

    /// <summary>La mesa del juego pide suelo bajo sus cuatro patas y casi ningún terreno le sirve: a lo que no pasa de dos metros se le juntan los apoyos.</summary>
    private static void Apoyos(Transform nodo, Bounds b)
    {
        if (nodo == null || Mathf.Max(b.size.x, b.size.z) > 2f)
            return;
        foreach (var t in nodo.GetComponentsInChildren<Transform>(true))
            if (t.name.StartsWith("GroundAnchor"))
            {
                var p = t.localPosition;
                t.localPosition = new Vector3(Mathf.Clamp(p.x, -.14f, .14f), p.y, Mathf.Clamp(p.z, -.14f, .14f));
            }
    }

    private static Bounds Bulto(Transform t)
    {
        bool hay = false;
        var b = new Bounds(new Vector3(0, .5f, 0), Vector3.one);
        var a = t.worldToLocalMatrix;
        foreach (var m in t.GetComponentsInChildren<MeshFilter>(true))
        {
            if (m.sharedMesh == null)
                continue;
            bool ve = true;
            for (var q = m.transform; q != null && q != t; q = q.parent)
                ve &= q.gameObject.activeSelf;
            if (!ve)
                continue;
            var l = m.sharedMesh.bounds;
            var x = a * m.transform.localToWorldMatrix;
            for (int i = 0; i < 8; i++)
            {
                var p = x.MultiplyPoint3x4(l.center + Vector3.Scale(l.extents, new Vector3((i & 1) == 0 ? 1 : -1, (i & 2) == 0 ? 1 : -1, (i & 4) == 0 ? 1 : -1)));
                if (!hay)
                {
                    hay = true;
                    b = new Bounds(p, Vector3.zero);
                }
                else
                    b.Encapsulate(p);
            }
        }
        return b;
    }

    private static void Parchar()
    {
        var h = new HarmonyLib.Harmony("edwingg.mover." + typeof(Mover).Assembly.GetName().Name);
        h.Patch(AccessTools.Method(typeof(ElectricDeviceScrewStructure), nameof(ElectricDeviceScrewStructure.CanBeDismantled)), postfix: new HarmonyMethod(typeof(Mover), nameof(Puede)));
        h.Patch(AccessTools.Method(typeof(ScrewStructureWireConnector), nameof(ScrewStructureWireConnector.OnDestroy)), prefix: new HarmonyMethod(typeof(Mover), nameof(SinToma)));
        Red(h);
        if (ConFuego != 0)
            h.Patch(AccessTools.Method(typeof(PlayerRelocateScrewStructureAction), nameof(PlayerRelocateScrewStructureAction.CanBeDismantled)), postfix: new HarmonyMethod(typeof(Mover), nameof(Puede2)));
        h.Patch(AccessTools.Method(typeof(PlayerRelocateScrewStructureAction), nameof(PlayerRelocateScrewStructureAction.EnterRelocateOrDismantleStructureState)), prefix: new HarmonyMethod(typeof(Mover), nameof(Antes)), postfix: new HarmonyMethod(typeof(Mover), nameof(Despues)));
    }

    // ---------- en multijugador ----------
    // El juego les cuenta a los demás qué lleva cada quien con un número que solo llega a 510, y los nuestros van por 21000: lo tomaba como «nada» y lo levantado se perdía.
    // Mientras el juego lo escribe o lo lee, cada plano grande usa un número corto que esté libre. Sale de la lista de planos, así que da igual en todos los PC con los mismos mods. Lo pone uno solo de los mods.
    private const int Tope = 510;
    private const string Corto = "edwingg.mover.corto";
    private static readonly Dictionary<IntPtr, int> _corto = new();
    private static int _eran = -1;

    private static void Red(HarmonyLib.Harmony h)
    {
        var d = AppDomain.CurrentDomain;
        if (d.GetData(Corto) != null)
            return;
        d.SetData(Corto, true);
        var t = typeof(HeldScrewStructureProxy);
        foreach (var n in new[] { nameof(HeldScrewStructureProxy.BeginRelocateStructure), nameof(HeldScrewStructureProxy.BeginRelocateRecipe), nameof(HeldScrewStructureProxy.StructureRecipeIdChanged) })
            h.Patch(AccessTools.Method(t, n), prefix: new HarmonyMethod(typeof(Mover), nameof(Acorta)), finalizer: new HarmonyMethod(typeof(Mover), nameof(Alarga)));
    }

    private static void Acorta(out List<(StructureRecipe R, int Id)> __state)
    {
        __state = new();
        try
        {
            var l = StructureCraftingSystem._instance._recipeDatabase._recipes;
            if (_eran != l.Count)
            {
                _eran = l.Count;
                _corto.Clear();
                var hay = new HashSet<int>();
                var largos = new List<StructureRecipe>();
                for (int i = 0; i < l.Count; i++)
                    if (l[i] is { } r)
                    {
                        if (r._id > Tope)
                            largos.Add(r);
                        else
                            hay.Add(r._id);
                    }
                largos.Sort((a, b) => a._id.CompareTo(b._id));
                int n = Tope - 1;
                foreach (var r in largos)
                {
                    while (n > 0 && hay.Contains(n))
                        n--;
                    if (n <= 0)
                        break;
                    _corto[r.Pointer] = n--;
                }
            }
            for (int i = 0; i < l.Count; i++)
                if (l[i] is { } r && r._id > Tope && _corto.TryGetValue(r.Pointer, out int c))
                {
                    __state.Add((r, r._id));
                    r._id = c;
                }
        }
        catch (Exception ex)
        {
            RLog.Warning($"[{typeof(Mover).Assembly.GetName().Name}] mover entre jugadores: {ex.Message}");
        }
    }

    private static Exception Alarga(Exception __exception, List<(StructureRecipe R, int Id)> __state)
    {
        if (__state != null)
            foreach (var (r, id) in __state) r._id = id;
        return __exception;
    }

    /// <summary>Por el plano mismo y no por su número: mientras se levanta algo entre varios, el número es otro.</summary>
    private static bool Mia(StructureRecipe r)
    {
        if (r == null)
            return false;
        foreach (var x in _mias.Values)
            if (x != null && x.Pointer == r.Pointer)
                return true;
        return false;
    }

    // El cable del juego que alguien tendió hasta lo nuestro: si lo nuestro se va, el juego lo deja colgando del aire. El anfitrión lo retira y el rollo queda en el piso.
    private const int Rollo = 418;
    private static readonly HashSet<ElectricWireStructure> _sueltos = new();

    private static void SinToma(ScrewStructureWireConnector __instance)
    {
        try
        {
            if (BoltNetwork.isClient || TheForest.Utils.LocalPlayer.Transform == null)
                return;
            var e = __instance.GetComponentInParent<ElectricDeviceScrewStructure>(true);
            if (e == null || !Mia(e._recipe))
                return;
            var l = __instance.Wire?._connectedWires;
            int n = l?.Count ?? 0;
            bool antes = _sueltos.Count > 0;
            for (int i = 0; i < n; i++)
                if (l[i]?.TryCast<Component>() is { } w
                && w != null
                && w.GetComponentInParent<ElectricWireStructure>() is { } h
                && h != null)
                    _sueltos.Add(h);
#if PRUEBA
            RLog.Msg($"[Mover] toma {__instance.transform.root.name}: unida a {n}, cables tendidos {_sueltos.Count}");
#endif
            if (!antes && _sueltos.Count > 0) Recoger().RunCoro();
        }
        catch (Exception ex) { RLog.Warning($"[{typeof(Mover).Assembly.GetName().Name}] toma: {ex.Message}"); }
    }

    private static System.Collections.IEnumerator Recoger()
    {
        yield return new WaitForSeconds(.5f);
        var l = new List<ElectricWireStructure>(_sueltos);
        _sueltos.Clear();
        if (TheForest.Utils.LocalPlayer.Transform == null)
            yield break;
        try
        {
            var d = Sons.Items.Core.ItemDatabaseManager.ItemById(Rollo);
            var nada = new Il2CppSystem.Nullable<Vector3>();
            foreach (var h in l)
            {
                if (h == null) continue;
                var p = h.transform.position;
                RuntimeStructureDatabase.DestroyStructure(h);
                if (d != null)
                    TheForest.Items.Utils.ItemUtils.SpawnItemPickup(d, p + Vector3.up * .3f, Quaternion.identity, Vector3.zero, false, true, false, false, null, null, 1, nada, nada, true, false);
            }
        }
        catch (Exception ex) { RLog.Warning($"[{typeof(Mover).Assembly.GetName().Name}] cable suelto: {ex.Message}"); }
    }

    /// <summary>Lo que lleva fogatas encima: el juego no deja levantarlo, pero esas las pone y las quita el propio aparato.</summary>
    internal static int ConFuego;

    private static void Puede2(IScrewStructure __0, ref bool __result)
    {
        try
        {
            if (!__result && ConFuego != 0 && __0 != null && __0.Recipe is { } r && r._id == ConFuego)
                __result = __0.CanBeDismantled();
        }
        catch { }
    }

    private static void Puede(ElectricDeviceScrewStructure __instance, ref bool __result)
    {
        try
        {
            if (!__result && Mia(__instance._recipe))
                __result = true;
        }
        catch { }
    }

    // El giro con que nace del libro (de frente a quien construye) no se vuelve a sumar al moverlo: conserva hacia dónde miraba.
    private static void Antes(StructureRecipe __0, out Vector3 __state)
    {
        __state = default;
        if (Mia(__0))
        {
            __state = __0._initialPlacementRotationOffset;
            __0._initialPlacementRotationOffset = Vector3.zero;
        }
    }

    private static void Despues(StructureRecipe __0, Vector3 __state)
    {
        if (Mia(__0))
            __0._initialPlacementRotationOffset = __state;
    }

    // Cada jugador trae siempre el mismo sitio para lo que carga: se busca una vez por jugador. Buscarlo en todo el mundo costaba 80 ms.
    private static readonly Dictionary<IntPtr, HeldScrewStructure> _manos = new();

    private static bool Lleva(Transform t, int id)
    {
        if (t == null)
            return false;
        if (!_manos.TryGetValue(t.Pointer, out var m) || m == null)
        {
            m = t.root.GetComponentInChildren<HeldScrewStructure>(true);
            if (_manos.Count > 32)
                _manos.Clear();
            _manos[t.Pointer] = m;
        }
        return m != null && m.HeldStructureRecipe is { } r && r._id == id;
    }

    /// <summary>¿Algún jugador lleva uno de estos en las manos? Solo se pregunta cuando algo desapareció.</summary>
    internal static bool EnMano(int id)
    {
        try
        {
            if (Lleva(TheForest.Utils.LocalPlayer.Transform, id))
                return true;
            var l = BoltNetwork.isRunning ? PlayerTracker.Instance?.AllPlayerEntities : null;
            if (l != null)
                for (int i = 0; i < l.Count; i++)
                {
                    var e = l[i];
                    if (e != null && e.isAttached && !e.isOwner && Lleva(e.transform, id))
                        return true;
                }
        }
        catch { }
        return false;
    }
}
/// <summary>Lo que tenía adentro algo que ya no está: se guarda mientras alguien lo lleva en las manos, y vuelve a ser suyo cuando lo pone en otra parte.</summary>
internal sealed class Mudanza<T> where T : class
{
    private sealed class Va
    {
        internal float Desde;
        internal bool Mano;
    }

    private readonly Dictionary<T, Va> _van = new();
    internal void Vaciar() => _van.Clear();
    internal void Olvidar(T x) => _van.Remove(x);

    /// <summary>Lo suyo no está construido. Devuelve si ya se puede dar por desarmado.</summary>
    internal bool Vence(T x, int plano, float t, bool cerca, float espera)
    {
        if (!_van.TryGetValue(x, out var v))
        {
            if (cerca || Mover.EnMano(plano))
                _van[x] = new Va { Desde = t, Mano = Mover.EnMano(plano) };
            return false;
        }
        if (Mover.EnMano(plano))
        {
            v.Mano = true;
            v.Desde = t;
            return false;
        }
        if (!cerca && !v.Mano)
        {
            _van.Remove(x);
            return false;
        }
        if (t - v.Desde <= (v.Mano ? 6f : espera)) return false;
        _van.Remove(x);
        return true;
    }

    /// <summary>Apareció uno nuevo: si es de los que se estaban moviendo, estos son sus datos.</summary>
    internal T Llega(Func<T, bool> es)
    {
        T r = null;
        float d = float.MinValue;
        foreach (var (x, v) in _van) if (es(x))
        {
            float p = v.Desde + (v.Mano ? 1e6f : 0);
            if (p > d)
            {
                d = p;
                r = x;
            }
        }
        if (r != null)
            _van.Remove(r);
        return r;
    }
}
