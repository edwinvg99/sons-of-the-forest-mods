// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
#if PRUEBA
using System;
using System.IO;
using System.Linq;
using System.Text;
using Comun;
using Construction;
using Sons.Crafting.Structures;
using SonsSdk;
using SonsSdk.Building;
using TheForest.Utils;
using UnityEngine;
using Structure = Construction.Structure;
namespace Esquemas;

internal static class Prueba
{
    private static string Uno(Vector3 v) =>
        FormattableString.Invariant($"{v.x:F3},{v.y:F3},{v.z:F3}");
    private static string Q(Quaternion v) =>
    FormattableString.Invariant($"{v.x:F3},{v.y:F3},{v.z:F3},{v.w:F3}");

    private static void A(string f, string s)
    {
        File.WriteAllText(Path.Combine(Application.dataPath, "..", "UserData", f), s);
        Ordenes.Dice($"{f}: {s.Length} letras");
    }

    private static void MelonLoaderRitmo(float s) => RedLoader.Coroutines.Start(Ritmo(s));

    private static System.Collections.IEnumerator Ritmo(float s)
    {
        var l = new System.Collections.Generic.List<float>();
        float f = Time.unscaledTime + s;
        while (Time.unscaledTime < f)
        {
            yield return null;
            l.Add(Time.unscaledDeltaTime * 1000);
        }
        l.Sort();
        Ordenes.Dice($"{1000 / l.Average():F1} FPS, peor cuadro {l[^1]:F0} ms, 1% {l[(int)(l.Count * .99f)]:F1} ms");
    }

    /// <summary>Echa uno por uno lo que el plano va pidiendo, como un jugador, hasta «tope» o hasta que se trabe.</summary>
    private static System.Collections.IEnumerator Surte(int tope)
    {
        StructureCraftingNode n = null;
        var l = StructureCraftingSystem._instance._activeStructureNodes;
        for (int i = 0; i < l.Count; i++)
            if (l[i] != null && Planero.Mio(l[i]._recipe?._id ?? 0))
                n = l[i];
        if (n == null)
        {
            Ordenes.Dice("no hay plano");
            yield break;
        }
        int van = 0, mal = 0, max = 0;
        double peor = 0;
        var ids = new Il2CppSystem.Collections.Generic.List<int>();
        var t0 = Time.unscaledTime;
        while (n != null && van < tope && mal < 40)
        {
            var t = System.Diagnostics.Stopwatch.StartNew();
            bool algo = false;
            int antes = n.CountAddedIngredients();
            ids.Clear();
            n.GetNeededIngredientIds(ref ids);
            for (int k = 0; k < ids.Count && n != null; k++)
                for (int q = 0; q < 25 && van < tope; q++)
                {
                    if (n == null || !n.TryAddIngredient(ids[k], 1, false))
                        break;
                    van++;
                }
            yield return null;
            if (n == null)
                break;
            int c = n.CountAddedIngredients();
            max = Math.Max(max, c);
            mal = c == antes ? mal + 1 : 0;
            peor = Math.Max(peor, t.Elapsed.TotalMilliseconds);
        }
        Ordenes.Dice($"surtido: {(n == null ? "terminado" : "sigue")} contados {max}, trabado {mal}, {Time.unscaledTime - t0:F1} s, peor {peor:F0} ms" + (n != null ? ", falta " + string.Join(",", ids.ToArray()) : ""));
    }

    private static byte[] _z;

    internal static bool Orden(string[] a)
    {
        var y = LocalPlayer.Transform;
        switch (a[0])
        {
            case "perfiles":
                {
                    var b = new StringBuilder();
                    foreach (var e in ElementProfileDatabase._instance._profiles)
                        if (e != null)
                            b.Append($"{e._id};{e.name};{(e._item != null ? e._item._id : 0)};{(e._prefab != null ? Uno(e._prefab._size) : "-")};{e._profileFlags};{e._tileSlots};{e._regularLodsProfile?._id}\n");
                    A("esq_perfiles.txt", b.ToString());
                    return true;
                }
            case "recetas":
                {
                    var b = new StringBuilder();
                    var l = StructureCraftingSystem._instance._recipeDatabase._recipes;
                    for (int i = 0; i < l.Count; i++)
                    {
                        var r = l[i];
                        if (r == null)
                            continue;
                        var n = r._structureNodePrefab;
                        b.Append($"{r._id};{r.name};bolt {r._boltPrefabId};{r._category};libre {(n != null && n.GetComponentInChildren<FreeFormGhostPrefab>(true) != null)};auto {(n != null && n.GetComponentInChildren<AutoFoundations>(true) != null)};\n");
                    }
                    A("esq_recetas.txt", b.ToString());
                    return true;
                }
            case "molde":
                {
                    var r = ConstructionTools.GetRecipe(int.Parse(a[1]));
                    var b = new StringBuilder();
                    Ver(r._structureNodePrefab.transform, r._structureNodePrefab.transform, 0, b);
                    A($"esq_molde{a[1]}.txt", b.ToString());
                    return true;
                }
            case "json":
                File.WriteAllText(Path.Combine(Application.dataPath, "..", "UserData", "esq.json"), Casa.Armar(Pl(a)).Json());
                return true;
            case "arma":
                {
                    var r = Planero.De(Planero.Base + Pl(a).Id);
                    if (r == null)
                    {
                        Ordenes.Dice("nada");
                        return true;
                    }
                    var b = new StringBuilder();
                    Ver(r._structureNodePrefab.transform, r._structureNodePrefab.transform, 0, b);
                    A("esq_mio.txt", b.ToString());
                    var l = r._structureNodePrefab.GetComponent<StructureCraftingNode>()._craftingIngredientLinks;
                    for (int i = 0; i < l.Count; i++)
                        Ordenes.Dice($"pide {l[i].Ingredient.ItemId} x {l[i].Ingredient.Count}");
                    return true;
                }
            case "pon":
                {
                    var pl = Pl(a);
                    var r = Planero.De(Planero.Base + pl.Id);
                    var f = y.forward;
                    f.y = 0;
                    f.Normalize();
                    var p = y.position + f * (3 + pl.La * 1.2f);
                    p.y = Terrain.activeTerrain.SampleHeight(p) + Terrain.activeTerrain.transform.position.y + .2f;
                    StructureCraftingSystem._instance.PlaceStructureNode(r, p, Quaternion.LookRotation(-f), true, null, false, false, null);
                    return true;
                }
            case "nodos":
                {
                    var l = StructureCraftingSystem._instance._activeStructureNodes;
                    for (int i = 0; i < l.Count; i++)
                    {
                        var n = l[i];
                        if (n != null)
                            Ordenes.Dice($"nodo {n.name} receta {n._recipe?._id} a {Vector3.Distance(n.transform.position, y.position):F1} puestos {n.CountAddedIngredients()}");
                    }
                    return true;
                }
            case "borra":
                {
                    var l = StructureCraftingSystem._instance._activeStructureNodes;
                    for (int i = l.Count - 1; i >= 0; i--)
                        if (l[i] != null && Planero.Mio(l[i]._recipe?._id ?? 0))
                            l[i].CancelStructure();
                    return true;
                }
            case "elige": Ventana.P = Pl(a); return true;
            case "linea": Ordenes.Dice(Ventana.PLinea(a)); return true;
            case "ventana":
                if (Ventana.Abierta)
                    Ventana.Cerrar();
                else Ventana.Abrir();
                return true;
            case "listo":
                Ventana.P = Pl(a);
                Ventana.Listo();
                return true;
            case "puesto":
                Ordenes.Dice($"va {Poner.Va} pegado {Poner.Pegado} falla {Poner.Falla} uniones {Enlace.Unidas} hechos {Planero.Hechos.Count}; {Poner.Leyo}, cambios {Poner.Cambios}, donde {LocalPlayer.GameObject.GetComponentInChildren<TheForest.Player.Actions.PlayerStructurePlaceAction>(true)?._defaultPlaceOperation?._placementTargetRoot?.position}");
                return true;
            case "fila":
                {
                    float x0 = Ordenes.F(a[1]), z0 = Ordenes.F(a[2]);
                    int n = 0;
                    foreach (var q in new[] { new Plan { K = Clase.Casa, An = 3, La = 4, Pi = 2, Techo = 2, Vent = 2, Puerta = 2 }, new Plan { K = Clase.Torre, An = 2, La = 2, Pi = 2, Techo = 3 }, new Plan { K = Clase.Porche, An = 4, La = 2, Pi = 1, Techo = 2 }, new Plan { K = Clase.Rampa, An = 2, La = 1, Pi = 1 }, new Plan { K = Clase.Casa, An = 6, La = 6, Pi = 1, Techo = 2, Vent = 1, Puerta = 1 } })
                    {
                        var r = Planero.De(Planero.Base + q.Limpio().Id);
                        var p = new Vector3(x0 + n % 3 * 16f, 0, z0 + n / 3 * 20f);
                        n++;
                        p.y = Terrain.activeTerrain.SampleHeight(p) + Terrain.activeTerrain.transform.position.y + .2f;
                        StructureCraftingSystem._instance.PlaceStructureNode(r, p, Quaternion.Euler(0, 180, 0), true, null, false, false, null);
                    }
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
            case "piezas":
                {
                    float d = Ordenes.F(a[1]);
                    foreach (var t in UnityEngine.Object.FindObjectsOfType<Structure>())
                    {
                        if (Vector3.Distance(t.transform.position, y.position) > d)
                            continue;
                        var rs = t.GetComponentsInChildren<Renderer>(true);
                        int v = 0;
                        Bounds b = default;
                        foreach (var r in rs)
                            if (r.enabled && r.gameObject.activeInHierarchy)
                            {
                                if (v++ == 0)
                                    b = r.bounds;
                                else
                                    b.Encapsulate(r.bounds);
                            }
                        Ordenes.Dice($"{Poner.Tipo(t)} {t.name} en {Uno(t.transform.position)} ve {v}/{rs.Length} caja {Uno(b.center)} {Uno(b.size)}");
                    }
                    return true;
                }
            case "choca":
                {
                    var f = y.forward;
                    var c = LocalPlayer.FpCharacter._primaryCollider;
                    var p = c.transform.TransformPoint(c.center);
                    float h = c.height / 2 - c.radius;
                    Ordenes.Dice($"capsula r {c.radius:F2} alto {c.height:F2} centro {Uno(p)} limites {LocalPlayer.FpCharacter._extremeAngleGroundedLimitStart:F0}-{LocalPlayer.FpCharacter._extremeAngleGroundedLimitMax:F0}");
                    foreach (var k in Physics.OverlapCapsule(p + f * .15f + Vector3.up * h, p + f * .15f - Vector3.up * (h - .1f), c.radius, ~0, QueryTriggerInteraction.Ignore))
                        if (!k.transform.IsChildOf(y))
                        {
                            var q = k.ClosestPoint(p);
                            Ordenes.Dice($"toca {k.name} de {k.GetComponentInParent<Structure>()?.name} capa {LayerMask.LayerToName(k.gameObject.layer)} en {Uno(q - p)}");
                        }
                    return true;
                }
            case "saca":
                {
                    var l = new Il2CppSystem.Collections.Generic.List<Structure>();
                    foreach (var t in UnityEngine.Object.FindObjectsOfType<Structure>())
                        if (Vector3.Distance(t.transform.position, y.position) < Ordenes.F(a[1])
                        && t.GetComponentInParent<StructureCraftingNode>() == null)
                            l.Add(t);
                    A("esq_saca.json", RuntimeStructureDatabase.ExportToSaveData(l));
                    return true;
                }
            case "copia":
                {
                    var c = Copia.Mirada(out var no);
                    Ordenes.Dice(c == null ? "no: " + no : $"copia {c.Id} {c.Piezas} piezas, {c.Z.Length} bytes");
                    return true;
                }
            case "pega":
                {
                    var c = Copia.Hay[Copia.Mias[^1]];
                    Ventana.Listo(c);
                    return true;
                }
            case "build":
                {
                    Builds.Buscar();
                    while (Builds.Buscando)
                    {
                        System.Threading.Thread.Sleep(5);
                        Builds.Paso();
                    }
                    var b = Builds.Lista.First(x => x.Ruta.Contains(a[1]));
                    Builds.Abrir(b, y.forward);
                    if (b.C == null)
                    {
                        Ordenes.Dice("no: " + b.Falla);
                        return true;
                    }
                    var t = System.Diagnostics.Stopwatch.StartNew();
                    var c = b.C.Alta(a.Length > 2 ? Ordenes.F(a[2]) : 0);
                    c.Guarda();
                    Ordenes.Dice("costo: " + string.Join(", ", Vista.Contar(c.M).Select(x => $"{x.Item} {Vista.Nombre(x.Item)} {x.N}")));
                    t.Restart();
                    var r = Planero.De(c.Id);
                    if (r == null)
                    {
                        Ordenes.Dice("el juego no lo aceptó");
                        return true;
                    }
                    var li = r._structureNodePrefab.GetComponent<StructureCraftingNode>()._craftingIngredientLinks;
                    var pide = new System.Collections.Generic.Dictionary<int, int>();
                    for (int k = 0; k < li.Count; k++)
                    {
                        int id = li[k].Ingredient.ItemId;
                        pide.TryGetValue(id, out int v);
                        pide[id] = v + li[k].Ingredient.Count;
                    }
                    Ordenes.Dice($"{b.Nombre}: {c.Piezas} piezas, {c.Z.Length} bytes, {t.ElapsedMilliseconds} ms, {li.Count} etapas; pide " + string.Join(", ", pide.OrderByDescending(x => x.Value).Select(x => $"{x.Key} {x.Value}")));
                    t.Restart();
                    for (int k = 0; k < 10; k++)
                        Vista.Pintar(c.M, 148 + k);
                    Ordenes.Dice($"dibujo {t.ElapsedMilliseconds / 10f:F0} ms");
                    if (a.Length < 4)
                        Ventana.Listo(c);
                    else if (a[3] == "pon")
                    {
                        var f = y.forward;
                        f.y = 0;
                        f.Normalize();
                        var q = y.position + f * 9;
                        q.y = Terrain.activeTerrain.SampleHeight(q) + Terrain.activeTerrain.transform.position.y + .3f;
                        t.Restart();
                        StructureCraftingSystem._instance.PlaceStructureNode(r, q, Quaternion.LookRotation(-f), true, null, false, false, null);
                        Ordenes.Dice($"puesto en {t.ElapsedMilliseconds} ms");
                    }
                    return true;
                }
            case "echa":
                {
                    var l = StructureCraftingSystem._instance._activeStructureNodes;
                    for (int i = 0; i < l.Count; i++)
                    {
                        var n = l[i];
                        if (n == null || !Planero.Mio(n._recipe?._id ?? 0))
                            continue;
                        int id = int.Parse(a[1]), van = 0;
                        var t = System.Diagnostics.Stopwatch.StartNew();
                        for (int k = 0; k < int.Parse(a[2]); k++)
                            if (n.TryAddIngredient(id, 1, false))
                                van++;
                        Ordenes.Dice($"{van} puestos en {t.ElapsedMilliseconds} ms, total {n.CountAddedIngredients()}");
                    }
                    return true;
                }
            case "exporta": Ordenes.Dice(Builds.Exportar(Copia.Hay[Copia.Mias[^1]], "Prueba", 148)); return true;
            case "medidas":
                {
                    foreach (var x in a.Skip(1))
                    {
                        var p = Vista.Perfil(int.Parse(x));
                        var g = p?._prefab;
                        Ordenes.Dice($"{x} {p?.name} tam {(g != null ? Uno(g._size) : "-")} ventana {p?._isWindow}");
                        if (g != null)
                            foreach (var m in g.GetComponentsInChildren<MeshFilter>(true))
                                Ordenes.Dice($"   {m.name} c {Uno(g.transform.InverseTransformPoint(m.transform.TransformPoint(m.sharedMesh.bounds.center)))} t {Uno(m.sharedMesh.bounds.size)}");
                    }
                    return true;
                }
            case "surte": RedLoader.Coroutines.Start(Surte(int.Parse(a[1]))); return true;
            case "vacia":
                {
                    int id = Copia.Mias[^1];
                    _z = Copia.Hay[id].Z;
                    Copia.Hay.Remove(id);
                    Planero.Hechos.Remove(id);
                    Poner.Empezar(new Copia { Id = id });
                    return true;
                }
            case "llega":
                {
                    var c = Copia.Nueva(_z, false, false);
                    Planero.Rellenar(c.Id);
                    Ordenes.Dice("llegó " + c.Id);
                    return true;
                }
            case "muchos":
                {
                    var az = new System.Random(int.Parse(a[1]));
                    int n = int.Parse(a[2]), mal = 0;
                    double peor = 0, suma = 0;
                    string cual = "";
                    for (int i = 0; i < n; i++)
                    {
                        var p = i == 0
                        ? new Plan { K = Clase.Casa, An = 8, La = 8, Pi = 4, Techo = 2, Vent = 2, Puerta = 1, Sube = 1 }
                        : Plan.De(1 + az.Next(Plan.Todos));
                        p = p.Limpio();
                        File.WriteAllText(Path.Combine(Application.dataPath, "..", "UserData", "esq_va.txt"), $"{p.Id} {p.K} {p.An} {p.La} {p.Pi} {p.Techo} {p.Vent} {p.Puerta} {p.Sobre} {p.Sube}");
                        int id = Planero.Base + p.Id;
                        Planero.Hechos.Remove(id);
                        var t = System.Diagnostics.Stopwatch.StartNew();
                        var r = Planero.De(id);
                        double ms = t.Elapsed.TotalMilliseconds;
                        var links = r == null ? 0 : r._ingredients.Count;
                        int pide = 0;
                        if (r != null)
                        {
                            var li = r._structureNodePrefab.GetComponent<StructureCraftingNode>()._craftingIngredientLinks;
                            for (int k = 0; k < li.Count; k++)
                                pide += li[k].Ingredient.Count;
                        }
                        int espera = Vista.Contar(Casa.Armar(p)).Sum(x => x.N);
                        if (r == null || pide != espera)
                        {
                            mal++;
                            Ordenes.Dice($"MAL {p.K} {p.An}x{p.La}x{p.Pi} t{p.Techo} v{p.Vent} p{p.Puerta} s{p.Sobre} e{p.Sube}: pide {pide} de {espera}");
                        }
                        suma += ms;
                        if (ms > peor)
                        {
                            peor = ms;
                            cual = $"{p.K} {p.An}x{p.La}x{p.Pi} {pide}";
                        }
                        if (r != null)
                        {
                            Planero.Hechos.Remove(id);
                            UnityEngine.Object.Destroy(r._structureNodePrefab);
                        }
                    }
                    Ordenes.Dice($"{n} planos, {mal} mal, media {suma / n:F0} ms, peor {peor:F0} ms ({cual})");
                    return true;
                }
            case "ritmo":
                {
                    MelonLoaderRitmo(float.Parse(a[1]));
                    return true;
                }
            case "carga": Ordenes.Dice($"en el mundo {LocalPlayer.IsInWorld} abierta {Ventana.Abierta}"); return true;
            case "hay":
                {
                    var c = new System.Collections.Generic.SortedDictionary<string, int>();
                    Vector3 q = Vector3.zero;
                    int n = 0;
                    float d = Ordenes.F(a[1]);
                    foreach (var t in UnityEngine.Object.FindObjectsOfType<Structure>())
                    {
                        if (Vector3.Distance(t.transform.position, y.position) > d)
                            continue;
                        var k = t.GetIl2CppType().Name + (t.GetComponentInParent<StructureCraftingNode>() != null ? "(plano)" : "");
                        c.TryGetValue(k, out int m);
                        c[k] = m + 1;
                        q += t.transform.position;
                        n++;
                    }
                    Ordenes.Dice($"{n} piezas, centro {(n > 0 ? q / n : q)}: " + string.Join(", ", c.Select(x => x.Key + " " + x.Value)));
                    return true;
                }
            case "llena":
                {
                    if (Poner.Va)
                    {
                        Ordenes.Dice("todavía en la mano: no se puso");
                        LocalPlayer.GameObject.GetComponentInChildren<TheForest.Player.Actions.PlayerStructurePlaceAction>(true).ExitPlacementMode();
                        return true;
                    }
                    var l = StructureCraftingSystem._instance._activeStructureNodes;
                    for (int i = l.Count - 1; i >= 0; i--)
                        if (l[i] != null && Planero.Mio(l[i]._recipe?._id ?? 0))
                        {
                            l[i].StructureCompleted(false);
                            Ordenes.Dice("completado");
                        }
                    return true;
                }
        }
        return false;
    }

    /// <summary>clase ancho largo pisos techo ventanas puerta</summary>
    private static Plan Pl(string[] a)
    {
        int I(int k, int d) => a.Length > k ? int.Parse(a[k]) : d;
        return new Plan { K = Enum.Parse<Clase>(a[1], true), An = I(2, 2), La = I(3, 2), Pi = I(4, 1), Techo = I(5, 0), Vent = I(6, 0), Puerta = I(7, 0), Sube = I(8, 0), Sobre = I(9, 0) };
    }

    private static void Ver(Transform raiz, Transform t, int n, StringBuilder b)
    {
        b.Append(' ', n * 2).Append(t.name).Append(t.gameObject.activeSelf ? "" : " (apagado)").Append(" p ").Append(Uno(raiz.InverseTransformPoint(t.position))).Append(" q ").Append(Q(Quaternion.Inverse(raiz.rotation) * t.rotation));
        if (t.localScale != Vector3.one)
            b.Append(" s ").Append(Uno(t.localScale));
        b.Append(" [").Append(string.Join(",", t.GetComponents<Component>().Where(c => c != null && c.GetIl2CppType().Name != "Transform").Select(c =>
        {
            var s = c.GetIl2CppType().Name;
            var e = c.TryCast<StructureElement>();
            if (e != null)
                return $"{s} {e._profile?._id} {e._profile?.name}";
            var i = c.TryCast<StructureCraftingNodeIngredient>();
            if (i != null)
                return $"{s} {i._itemId} antes {i._requiresAllPreviousIngredients}";
            var x = c.TryCast<BoxCollider>();
            if (x != null)
                return $"{s} c {Uno(x.center)} t {Uno(x.size)} trig {x.isTrigger}";
            var st = c.TryCast<Structure>();
            if (st != null)
            {
                var l = new StringBuilder();
                try
                {
                    for (int k = 0; k < st.LinkedStructureCount; k++)
                    {
                        if (!st.TryGetStructureAtDir<Structure>(k, out var o))
                            continue;
                        if (o != null)
                            l.Append($" {k}>{o.name}");
                    }
                }
                catch (Exception ex)
                {
                    l.Append(ex.Message.Split('\n')[0]);
                }
                return $"{s} T{st.TypeID}{l}";
            }
            return s;
        }))).Append("]\n");
        for (int i = 0; i < t.childCount; i++)
            if (!t.GetChild(i).name.StartsWith("LOD") && t.GetChild(i).name != "Renderables")
                Ver(raiz, t.GetChild(i), n + 1, b);
    }
}
#endif
