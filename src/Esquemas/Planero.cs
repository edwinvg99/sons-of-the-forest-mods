// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// De un número a un plano del juego. Se arma la primera vez que hace falta: al colocarlo, al recibirlo de otro jugador o al cargar la partida.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using Construction;
using RedLoader;
using Sons.Crafting.Structures;
using SonsSdk;
using SonsSdk.Building;
using UnityEngine;
namespace Esquemas;

internal static class Planero
{
    internal const int Base = 900000, Marco = 34;
    private static Transform _molde;
    internal static readonly Dictionary<int, StructureRecipe> Hechos = new();

    private static Transform Bodega()
    {
        if (_molde == null)
        {
            var g = new GameObject("EsquemasMoldes");
            g.SetActive(false);
            UnityEngine.Object.DontDestroyOnLoad(g);
            g.hideFlags = HideFlags.HideAndDontSave;
            _molde = g.transform;
        }
        return _molde;
    }

    internal static bool EsPlan(int receta) =>
        receta > Base && receta <= Base + Plan.Todos;
    internal static bool Mio(int receta) =>
    EsPlan(receta) || Copia.Es(receta);
    private static readonly HashSet<int> _vacios = new();

    internal static StructureRecipe De(int receta)
    {
        if (Hechos.TryGetValue(receta, out var r) && r != null)
            return r;
        if (!Mio(receta) || _va)
            return null;
        _va = true;
        try
        {
            return Nueva(receta);
        }
        finally
        {
            _va = false;
        }
    }

    private static bool _va;

    /// <summary>El catálogo del juego se vacía al entrar a otro mundo: lo ya hecho se vuelve a anotar.</summary>
    internal static void Volver()
    {
        foreach (var r in Hechos.Values)
            if (r != null)
                CustomBlueprintManager.AddRecipeToDatabase(r);
    }

    private static StructureRecipe Nueva(int receta)
    {
        StructureRecipe r;
        var t = Stopwatch.StartNew();
        if (Copia.Es(receta))
        {
            Copia.Cargar();
            if (!Copia.Hay.TryGetValue(receta, out var c))
            {
                RLog.Msg($"[Esquemas] la copia {receta} aún no llega");
                _vacios.Add(receta);
                return Hacer(receta, null, null, out _);
            }
            r = Hacer(receta, c.M.Json(), c.M, out int q);
            RLog.Msg($"[Esquemas] copia {receta}: {c.Piezas} piezas, {q} materiales, {t.Elapsed.TotalMilliseconds:F0} ms");
            return r;
        }
        var p = Plan.De(receta - Base);
        var m = Casa.Armar(p);
        string j = m.Json();
        double a = t.Elapsed.TotalMilliseconds;
        r = Hacer(receta, j, m, out int piezas);
        if (r != null)
            RLog.Msg($"[Esquemas] plano {receta} {p.K} {p.An}x{p.La}x{p.Pi}: {m.Piezas.Count} piezas, {piezas} materiales, {t.Elapsed.TotalMilliseconds:F0} ms (armar {a:F1})");
        return r;
    }

    /// <summary>Llegó una copia que ya estaba puesta por otro: su plano vacío se llena donde esté.</summary>
    internal static void Rellenar(int id)
    {
        if (!_vacios.Remove(id)
            || !Hechos.TryGetValue(id, out var viejo)
            || !Copia.Hay.TryGetValue(id, out var c))
            return;
        var r = Hacer(id, c.M.Json(), c.M, out _, false);
        if (r == null)
            return;
        viejo._ingredients = r._ingredients;
        var l = StructureCraftingSystem._instance._activeStructureNodes;
        for (int i = 0; i < l.Count; i++)
            if (l[i] != null && l[i]._recipe?._id == id)
                Llenar(l[i], r);
        Llenar(viejo._structureNodePrefab.GetComponent<StructureCraftingNode>(), r);
        UnityEngine.Object.Destroy(r._structureNodePrefab);
        StructureCraftingSystem._instance._refreshRequiredItemsUi = true;
    }

    private static void Llenar(StructureCraftingNode n, StructureRecipe r)
    {
        var x = UnityEngine.Object.Instantiate(r._structureNodePrefab, Bodega());
        var de = x.GetComponentInChildren<FreeFormGhostPrefab>(true).transform;
        var a = n.GetComponentInChildren<FreeFormGhostPrefab>(true).transform;
        while (de.childCount > 0)
            de.GetChild(0).SetParent(a, false);
        var m = x.GetComponent<StructureCraftingNode>();
        n._craftingIngredientLinks = m._craftingIngredientLinks;
        var b = x.GetComponent<BoxCollider>();
        foreach (var y in n.GetComponents<BoxCollider>())
        {
            y.center = b.center;
            y.size = b.size;
        }
        UnityEngine.Object.Destroy(x);
        try
        {
            if (n.entity != null && n.entity.isAttached)
            {
                n.SetAddedIngredients(n.entity.GetState<IStructureCraftingNodeState>().AddedIngredients, true);
                n.RefreshIngredientUI();
            }
        }
        catch (Exception e)
        {
            RLog.Warning("[Esquemas] rellenar: " + e.Message);
        }
    }

    internal static StructureRecipe Hacer(int id, string json, Molde m, out int piezas, bool anotar = true)
    {
        piezas = 0;
        var primera = m?.Primera();
        var b = ConstructionTools.GetRecipe(Marco);
        if (b == null)
            return null;
        GameObject g = null;
        if (json != null
        && (!RuntimeStructureDatabase.TryImportGhostPrefabFromSaveData("Esquema" + id, json, out g) || g == null))
        {
            RLog.Error($"[Esquemas] el juego no aceptó el plano {id}");
            return null;
        }
        var r = UnityEngine.Object.Instantiate(b);
        r.name = "Esquema" + id;
        r.hideFlags = HideFlags.HideAndDontSave;
        r._id = id;
        r._boltPrefabId = id;
        r._isDiscovered = r._isDiscoveredInCreative = true;
        r._recipeImage = null;
        var nodo = UnityEngine.Object.Instantiate(b._structureNodePrefab, Bodega());
        nodo.name = r.name + "Nodo";
        var n = nodo.GetComponent<StructureCraftingNode>();
        var libre = nodo.GetComponentInChildren<FreeFormGhostPrefab>(true).transform;
        for (int i = libre.childCount - 1; i >= 0; i--)
            UnityEngine.Object.DestroyImmediate(libre.GetChild(i).gameObject);
        libre.localPosition = Vector3.zero;
        if (json != null)
        {
            g.transform.position = Vector3.zero;
            g.transform.rotation = Quaternion.identity;
            var uno = g.transform.GetChild(0);
            var gira = primera.Q * Quaternion.Inverse(uno.localRotation);
            var de = uno.localPosition;
            while (g.transform.childCount > 0)
            {
                var h = g.transform.GetChild(0);
                h.SetParent(libre, false);
                h.localPosition = primera.P + gira * (h.localPosition - de);
                h.localRotation = gira * h.localRotation;
            }
            UnityEngine.Object.DestroyImmediate(g);
            Etapas(id, libre, out var etapas, out var caja);
            Quitar(m, libre, etapas);
            ScrewGhostExportUtils.GenerateIngredientsPerItemPerStages(etapas, out var pide);
            n._craftingIngredientLinks.Clear();
            r._ingredients = new();
            ScrewGhostExportUtils.SetNodeIngredients(n, pide);
            ScrewGhostExportUtils.SetRecipeIngredients(r, pide);
            foreach (var x in nodo.GetComponents<BoxCollider>())
            {
                x.center = caja.center;
                x.size = caja.size;
            }
        }
        else
        {
            n._craftingIngredientLinks.Clear();
            r._ingredients = new();
        }
        var af = nodo.GetComponent<AutoFoundations>();
        if (af != null)
        {
            af._climbRope = null;
            af._climbRopeSupport = null;
            var so = nodo.transform.Find("AutoFoundationRope");
            if (so != null)
                UnityEngine.Object.DestroyImmediate(so.gameObject);
            af.InitDefinitionsFromHierarchy();
            if (af._pillars == null || af._pillars.Length == 0)
                UnityEngine.Object.DestroyImmediate(af);
        }
        r._structureNodePrefab = nodo;
        n._recipe = r;
        for (int i = 0; i < n._craftingIngredientLinks.Count; i++)
            piezas += n._craftingIngredientLinks[i].Ingredient.Count;
        if (!anotar)
            return r;
        var e = nodo.GetComponent<BoltEntity>();
        e._prefabId = id;
        SonsSdk.Networking.EntityManager.RegisterPrefab(e, null);
        CustomBlueprintManager.AddRecipeToDatabase(r);
        Hechos[id] = r;
        return r;
    }

    /// <summary>El juego ordena las piezas según cuál sostiene a cuál, y una sola unión a medias lo hace fallar con todo el plano: pasa en Builds hechas fuera del juego. Ahí se prueba cada unión con la misma cuenta del juego y se suelta la que no sirve.</summary>
    private static void Etapas(int id, Transform libre, out Il2CppSystem.Collections.Generic.List<Il2CppSystem.Collections.Generic.List<Construction.Structure>> etapas, out Bounds caja)
    {
        for (int van = 0; ; van++)
        {
            try
            {
                ScrewGhostExportUtils.ProcessStructuresStages(libre.gameObject, false, out etapas, out caja);
                return;
            }
            catch (Exception e) when (van < 4)
            {
                int n = Soltar(libre);
                RLog.Warning($"[Esquemas] plano {id}: {n} uniones que no sirven, sueltas");
                if (n == 0)
                {
                    RLog.Warning("[Esquemas] etapas: " + e.Message);
                    throw;
                }
            }
        }
    }

    private static int Soltar(Transform libre)
    {
        int n = 0;
        foreach (var s in libre.GetComponentsInChildren<Construction.Structure>(true))
            for (int k = 0; k < s.LinkedStructureCount; k++)
            {
                if (!s.TryGetStructureAtDir<Construction.Structure>((Construction.Directions)k, out var o) || o == null)
                    continue;
                bool mal = false;
                try
                {
                    s.IsSupportedBy(o.Cast<Construction.IStructure>(), out bool _);
                }
                catch
                {
                    mal = true;
                }
                if (mal)
                {
                    s.SetStructureAtDir(k, null);
                    n++;
                    RLog.Msg($"[Esquemas] unión suelta: {s.name} lado {k} con {o.name}");
                }
            }
        return n;
    }

    /// <summary>Fuera lo que ya está construido: hizo falta para ordenar las etapas, pero no se pide ni se dibuja.</summary>
    private static void Quitar(Molde m, Transform libre, Il2CppSystem.Collections.Generic.List<Il2CppSystem.Collections.Generic.List<Construction.Structure>> etapas)
    {
        var fuera = new HashSet<int>();
        var todas = libre.GetComponentsInChildren<Construction.Structure>(true);
        foreach (var p in m.Piezas)
            if (p.Ya)
                foreach (var s in todas)
                    if (Poner.Tipo(s) == p.T
                    && (s.transform.localPosition - p.P).sqrMagnitude < .01f
                    && !fuera.Contains(s.GetInstanceID())
                    && (p.T != Molde.Viga
                    || Vector3.Dot(s.transform.localRotation * Vector3.forward, p.Q * Vector3.forward) > .9f))
                    {
                        fuera.Add(s.GetInstanceID());
                        break;
                    }
        if (fuera.Count == 0)
            return;
        for (int i = etapas.Count - 1; i >= 0; i--)
        {
            var l = etapas[i];
            for (int k = l.Count - 1; k >= 0; k--)
                if (l[k] == null || fuera.Contains(l[k].GetInstanceID()))
                    l.RemoveAt(k);
            if (l.Count == 0)
                etapas.RemoveAt(i);
        }
        foreach (var s in todas)
            if (!fuera.Contains(s.GetInstanceID()))
                for (int k = 0; k < s.LinkedStructureCount; k++)
                    if (s.TryGetStructureAtDir<Construction.Structure>((Construction.Directions)k, out var v)
                    && v != null
                    && fuera.Contains(v.GetInstanceID()))
                        s.SetStructureAtDir(k, null);
        foreach (var s in todas)
            if (fuera.Contains(s.GetInstanceID()))
                UnityEngine.Object.DestroyImmediate(s.gameObject);
    }
}
