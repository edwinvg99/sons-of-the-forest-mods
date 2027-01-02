// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// Generadores, baterías, controladores con reglas, cintas y máquinas, sobre la electricidad del propio juego e iguales para todos los jugadores.
using System;
using System.Linq;
using Comun;
using Il2CppInterop.Runtime.Injection;
using RedLoader;
using SonsSdk;
using SonsSdk.Attributes;
using TheForest.Utils;
using UnityEngine;
namespace Ingenieria;

public class IngenieriaMod : SonsMod, IOnBeforeLoadSaveReceiver
{
    public IngenieriaMod()
    {
#if PRUEBA
        OnUpdateCallback = () =>
        {
            Ordenes.Paso("Ingenieria", Prueba.Orden);
            Reloj.Mide("paso", Paso);
        };
#else
        OnUpdateCallback = Paso;
#endif
    }

    protected override void OnSdkInitialized()
    {
        ClassInjector.RegisterTypeInIl2Cpp<Pantalla>();
        ClassInjector.RegisterTypeInIl2Cpp<Puesta>();
        ClassInjector.RegisterTypeInIl2Cpp<VistaSoplete>();
        ClassInjector.RegisterTypeInIl2Cpp<Minerales.Pantalla>();
        ClassInjector.RegisterTypeInIl2Cpp<Minerales.Puesta>();
        ClassInjector.RegisterTypeInIl2Cpp<Minerales.VistaCosa>();
        Rotulo.Crear(1, Minerales.Forja.Letrero);
        Config.Init();
        AjustesPropios.Crear(this, typeof(Config));
        Ayuda.Crear();
        Repetir.Prestar();
        Camaras.EnTelefono();
        Ruidos.Inicia("Ingenieria");
        Comun.Interruptor.Crear("Ingenieria", () =>
        {
            Bocina.Calla();
            Ruidos.Calla();
            Ventana.Olvidar();
            Puesta.Olvidar();
            Camaras.Olvidar();
            Planta.Olvidar();
            Minerales.Ventana.Olvidar();
            if (!Minerales.Minas.Doble)
                Minerales.Forja.Interruptor();
        }, () =>
        {
            if (!Minerales.Minas.Doble)
                Minerales.Forja.Interruptor();
        }, "Forja.AlEmpunar");
        Inge.Canal.Registrar();
        if (!Minerales.Minas.Doble)
        {
            Minerales.Minas.Canal.Registrar();
            SdkEvents.OnWorldExited.Subscribe(Minerales.Minas.Olvidar);
        }
        else
            RLog.Warning("[Inge] el mod viejo de Minerales sigue instalado: quítalo, ya viene aquí / remove the old Minerales mod, it is included here");
        SdkEvents.OnWorldExited.Subscribe(Inge.Olvidar);
        RLog.Msg("[Inge] listo");
    }

    protected override void OnSonsSceneInitialized(ESonsScene s)
    {
        if (s == ESonsScene.Game)
        {
            if (Mundo.Vale("Ingenieria"))
            {
                Obra.Entrar();
                Encaje.Poner();
                Linea.Poner();
                Zonas.Poner();
                Inge.Entrar();
                if (!Minerales.Minas.Doble)
                {
                    Minerales.Minas.Entrar();
                }
                Objetos();
            }
            else
                Planos.Fuera();
        }
        else
        {
            Inge.Olvidar();
            if (!Minerales.Minas.Doble)
                Minerales.Minas.Olvidar();
            Mundo.Otra();
        }
    }

    private static void Paso()
    {
        Rotulo.Paso();
        Inge.Paso();
        Minerales.Minas.Paso();
    }

    private static void Objetos()
    {
        if (!Mundo.Vale("Ingenieria"))
            return;
        try
        {
            if (!Minerales.Minas.Doble)
                Minerales.Cosas.EnElMundo();
        }
        catch (Exception ex)
        {
            RLog.Error("[Minas] objetos: " + ex);
        }
        try
        {
            Soplete.EnElMundo();
        }
        catch (Exception ex)
        {
            RLog.Error("[Inge] soplete: " + ex);
        }
    }

    public void OnBeforeLoadSave() => Objetos();

    protected override void OnGameStart()
    {
        Objetos();
        if (!Minerales.Minas.Doble)
            Minerales.Minas.Empezar();
        Inge.Empezar();
    }     // primero los minerales: de ellos depende qué piden las recetas
}
#if PRUEBA
internal static class Prueba
{
    private static Aparato A(string s)
    {
        if (int.TryParse(s, out int n))
            return Inge.M.Por((ushort)n);
        var t = Enum.Parse<Tipo>(s, true);
        var y = LocalPlayer.Transform.position;
        return Inge.M.L.Where(a => a.Tipo == t).OrderBy(a => (new Vector3(a.X, a.Y, a.Z) - y).sqrMagnitude).FirstOrDefault();
    }

    private static System.Collections.IEnumerator Tirones(float seg)
    {
        var l = new System.Collections.Generic.List<(float D, float T)>();
        float t0 = Time.realtimeSinceStartup, a = t0;
        while (a - t0 < seg)
        {
            yield return null;
            float b = Time.realtimeSinceStartup;
            l.Add(((b - a) * 1000, b - t0));
            a = b;
        }
        Ordenes.Dice($"cuadros {l.Count}, medio {l.Average(x => x.D):F1} ms, peores " + string.Join(" · ", l.OrderByDescending(x => x.D).Take(5).Select(x => $"{x.D:F0} ms a los {x.T:F1} s")));
    }

    internal static bool Orden(string[] a)
    {
        if (a[0] == "plano")
        {
            Ordenes.Dice(Repetir.Orden(a));
            return true;
        }
        if (a[0] == "min")
            return Minerales.Prueba.Orden(a[1..]);
        var y = LocalPlayer.Transform;
        float F(int i, float d = 0) => a.Length > i ? Ordenes.F(a[i]) : d;
        switch (a[0])
        {
            case "cam":
                Camaras.Prueba(a);
                return true;
            case "gps":
                Ordenes.Dice(Comun.Telefono.Arbol());
                return true;
            case "marcas":
                Comun.Telefono.EnDueno("DeMapa");
                return true;
            case "grande":
                if (a.Length > 1)
                    Comun.Telefono.EnDueno("Ampliar", a[1]);
                else
                    Comun.Telefono.EnDueno("Reducir");
                return true;
            case "app":
                Comun.Telefono.Mostrar(a.Length > 1 ? a[1] : null);
                return true;
            case "gira":
                foreach (var q in (System.Collections.Generic.List<object[]>)AppDomain.CurrentDomain.GetData("edwingg.telefono"))
                    if ((string)q[0] == a[1])
                        ((Action<int>)q[8])(int.Parse(a[2]));
                return true;
            case "planos":
                return true;
            case "viejo":
                Inge.Viejo = a[1] == "si";
                return true;
            case "fuera":
                Ordenes.Dice("fuera " + string.Join(",", Inge.M.L.Where(q => q.Fuera).Select(q => q.Num + " " + q.Tipo)) + " en mano " + string.Join(",", Enum.GetValues(typeof(Tipo)).Cast<Tipo>().Where(q => Mover.EnMano(Obra.Id(q)))) + " pegado " + Encaje.Pegado);
                return true;
            case "cuenta":
                foreach (var e in UnityEngine.Object.FindObjectsOfType<BoltEntity>())
                    if (e.name.Contains(a[1], StringComparison.OrdinalIgnoreCase)
                    && (e.transform.position - y.position).sqrMagnitude < 900)
                        Ordenes.Dice($"  {e.name} en {e.transform.position.ToString("F2")} red {(e.isAttached ? e.networkId.ToString() : "no")} mía {(e.isAttached ? e.isOwner : false)} activa {e.gameObject.activeInHierarchy}");
                return true;
            case "alumbran":
                Config.Luces.Value = int.Parse(a[1]);
                Config.Faroles.Value = int.Parse(a[2]);
                return true;
            case "plano?":
                {
                    var db = Sons.Crafting.Structures.StructureCraftingSystem._instance._recipeDatabase._recipes;
                    for (int i = 0; i < db.Count; i++)
                        if (db[i] != null && db[i].name.Contains(a[1], StringComparison.OrdinalIgnoreCase))
                            Ordenes.Dice($"{db[i]._id} {db[i].name} {db[i]._category}");
                    return true;
                }
            case "colma":
                {
                    var x = A(a[1]);
                    x.Lleva.Clear();
                    int c = int.Parse(a[2]);
                    for (int i = c - 1; i >= 0; i--)
                        x.Lleva.Add(new Bulto { Item = ushort.Parse(a[3 + (c - 1 - i) % (a.Length - 3)]), En = (i + .5f) / c });
                    return true;
                }
            case "relieve":
                {
                    var te = Terrain.activeTerrain;
                    float g = F(3) * Mathf.Deg2Rad;
                    for (float v = -8; v <= 24; v += 2)
                    {
                        string r = $"{v,4}:";
                        for (float u = -16; u <= 16; u += 2)
                        {
                            float x = F(1) + u * Mathf.Cos(g) + v * Mathf.Sin(g), z = F(2) - u * Mathf.Sin(g) + v * Mathf.Cos(g);
                            r += $" {te.SampleHeight(new Vector3(x, 0, z)) + te.transform.position.y - 140:F1}";
                        }
                        Ordenes.Dice(r);
                    }
                    return true;
                }
            case "paga": Ventana.PMejorar(A(a[1])); return true;
            case "mejora": Ordenes.Dice($"mejora {Inge.M.Mejorar(A(a[1]))}"); return true;
            // obra Tipo adelante derecha [giro]
            case "obra":
                {
                    var g = Quaternion.Euler(0, y.eulerAngles.y, 0);
                    Ordenes.Dice(Ponedor.Poner(Obra.Id(Enum.Parse<Tipo>(a[1], true)), y.position + g * new Vector3(F(3), 0, F(2)), y.eulerAngles.y + F(4, 180)));
                    return true;
                }
            case "en":
                {
                    Ordenes.Dice(Ponedor.Poner(Obra.Id(Enum.Parse<Tipo>(a[1], true)), new Vector3(F(2), y.position.y, F(3)), F(4), a.Length > 5 ? F(5) : 0));
                    return true;
                }
            case "conect":
                {
                    foreach (var c in Resources.FindObjectsOfTypeAll<Construction.ScrewStructureWireConnector>())
                    {
                        var t = c.transform;
                        string r = "";
                        while (t != null)
                        {
                            r = t.name + "/" + r;
                            t = t.parent;
                        }
                        Ordenes.Dice($"tornillo {r} hilo {c._Wire_k__BackingField != null} num {c.Id?.GetIl2CppType().Name}");
                    }
                    foreach (var c in Resources.FindObjectsOfTypeAll<Construction.FreeWireSnapPoint>())
                    {
                        var t = c.transform;
                        string r = "";
                        while (t != null)
                        {
                            r = t.name + "/" + r;
                            t = t.parent;
                        }
                        Ordenes.Dice("punto " + r + " capa " + LayerMask.LayerToName(c.gameObject.layer));
                    }
                    return true;
                }
            case "forma":
                {
                    void V(Transform t, int d)
                    {
                        Ordenes.Dice(new string(' ', d * 2) + t.name + (t.gameObject.activeSelf ? "" : "(no)") + " [" + LayerMask.LayerToName(t.gameObject.layer) + "] " + string.Join(", ", t.GetComponents<Component>().Select(c => c.GetIl2CppType().Name)));
                        if (d < 5)
                            for (int i = 0; i < t.childCount; i++)
                                V(t.GetChild(i), d + 1);
                    }
                    V(ConstructionTools.GetRecipe(int.Parse(a[1]))._builtPrefab.transform, 0);
                    return true;
                }
            case "toma":
                {
                    var x = A(a[1]);
                    var o = new Vector3(x.X, x.Y, x.Z);
                    var h = Resources.FindObjectsOfTypeAll<Construction.ScrewStructureWireConnector>().Where(c => c.gameObject.activeInHierarchy).OrderBy(c => (c.transform.parent.position - o).sqrMagnitude).First().transform;
                    var af = h.position - h.parent.position;
                    af.y = 0;
                    if (af.sqrMagnitude < .04f)
                        af = h.parent.forward;
                    if (a.Length > 2)
                    {
                        var q = h.position + af.normalized * F(2);
                        q.y = h.position.y + .6f;
                        y.position = q;
                    }
                    LocalPlayer.SetLookRotation(Quaternion.LookRotation(h.position - LocalPlayer.MainCamTr.position));
                    Ordenes.Dice($"toma {h.position:F2} yo {LocalPlayer.MainCamTr.position:F2}");
                    return true;
                }
            case "tomagro":
                {
                    var h = Resources.FindObjectsOfTypeAll<Construction.ScrewStructureWireConnector>().Where(c => c.gameObject.activeInHierarchy && c.transform.parent.name.Contains(a[1])).Select(c => c.transform).FirstOrDefault();
                    if (h == null)
                    {
                        Ordenes.Dice("no hay " + a[1]);
                        return true;
                    }
                    var af = h.position - h.parent.position;
                    af.y = 0;
                    if (af.sqrMagnitude < .04f)
                        af = h.parent.forward;
                    if (a.Length > 2)
                    {
                        var q = h.position + af.normalized * F(2);
                        q.y = h.position.y + .6f;
                        y.position = q;
                    }
                    LocalPlayer.SetLookRotation(Quaternion.LookRotation(h.position - LocalPlayer.MainCamTr.position));
                    Ordenes.Dice($"{h.parent.name} toma {h.position:F2}");
                    return true;
                }
            case "gancho":
                {
                    var vistos = new System.Collections.Generic.HashSet<string>();
                    foreach (var c in Resources.FindObjectsOfTypeAll<Construction.ScrewStructureWireConnector>())
                    {
                        var t = c.transform;
                        if (!vistos.Add(t.parent.name))
                            continue;
                        Ordenes.Dice($"{t.parent.name} en {t.localPosition:F2} giro {t.localEulerAngles:F0} capa {LayerMask.LayerToName(t.gameObject.layer)} " + string.Join(", ", t.GetComponentsInChildren<Component>(true).Select(x => x.name + ":" + x.GetIl2CppType().Name + (x.TryCast<BoxCollider>() is BoxCollider b ? $"{b.center:F2}{b.size:F2}"
                        : x.TryCast<SphereCollider>() is SphereCollider e ? $"{e.center:F2} r{e.radius:F2}"
                        : ""))));
                    }
                    return true;
                }
            case "juego":
                {
                    Ordenes.Dice(Ponedor.Poner(int.Parse(a[1]), new Vector3(F(2), y.position.y, F(3)), F(4)));
                    return true;
                }
            case "que":
                {
                    var ca = LocalPlayer.MainCamTr;
                    foreach (var h in Physics.RaycastAll(ca.position, ca.forward, 6f).OrderBy(h => h.distance))
                    {
                        var t = h.collider.transform;
                        Ordenes.Dice($"{h.distance:F1} {h.collider.name} capa {LayerMask.LayerToName(h.collider.gameObject.layer)} gatillo {h.collider.isTrigger}");
                        while (t != null)
                        {
                            Ordenes.Dice("   " + t.name + ": " + string.Join(", ", t.GetComponents<Component>().Select(c => c.GetIl2CppType().Name)));
                            t = t.parent;
                        }
                    }
                    return true;
                }
            case "refresca":
                {
                    foreach (var g in UnityEngine.Object.FindObjectsOfType<Sons.Inventory.InWorldLayoutItemGroup>())
                        if ((g.transform.position - y.position).sqrMagnitude < 100)
                        {
                            if (a[1] == "1")
                                g.RefreshItems();
                            else if (a[1] == "2")
                                g.RefreshLayout();
                            else if (a[1] == "3")
                                g.TryAddItem(null, g._itemId, 1);
                            else if (a[1] == "4")
                                g.AddItem(default);
                            var li = g._layoutItems;
                            int on = 0, r = 0;
                            string q = "";
                            for (int i = 0; i < li.Count; i++)
                                if (li[i] != null)
                                {
                                    if (li[i].gameObject.activeInHierarchy)
                                        on++;
                                    foreach (var z in li[i].GetComponentsInChildren<Renderer>(true))
                                    {
                                        if (z.enabled && z.gameObject.activeInHierarchy)
                                            r++;
                                        if (i == 0)
                                            q += $" {z.name}:{z.gameObject.activeSelf}/{z.enabled}/{z.gameObject.layer}/{z.isVisible}";
                                    }
                                }
                            Ordenes.Dice($"{g.transform.root.name}: hay {g.GetCurrentCount()} se ven {g.GetActiveVisualCount()} piezas {li.Count} prendidas {on} dibujan {r} |{q}");
                        }
                    return true;
                }
            case "soportes":
                {
                    foreach (var g in UnityEngine.Object.FindObjectsOfType<Sons.Inventory.InWorldLayoutItemGroup>())
                        if ((g.transform.position - y.position).sqrMagnitude < 400)
                            Ordenes.Dice($"{g.transform.root.name} / {g.name}: objeto {g._itemId} hay {g.GetCurrentCount()} cabe {g.GetAvailableSpace()} {g.transform.position:F1} storage {g.Storage?.name}");
                    foreach (var c in Inge.M.L)
                        if (c.EsCinta)
                        {
                            Ordenes.Dice(Estantes.Cuenta(c, false));
                            Ordenes.Dice(Estantes.Cuenta(c, true));
                        }
                    Ordenes.Dice($"movidos {Estantes.Movio} con {Config.Soportes.Value}");
                    return true;
                }
            case "union":
                {
                    foreach (var p in Puesta.Todas)
                        if (p.A is { EsCinta: true } c)
                        {
                            var u = p.transform.Find("Union");
                            Ordenes.Dice($"{c.Num} {c.Tipo} y {c.Y:F3} viene {c.Viene?.Num} va {c.Hacia[0]?.Num} en {c.EntraEn[0]:F2} ver {p.transform.Find("Renderables").localPosition:F3} {p.transform.Find("Renderables").localEulerAngles:F1} union " + (u == null
                            ? "no"
                            : string.Join(", ", u.GetComponentsInChildren<MeshRenderer>(true).Select(r => r.name + r.bounds.center.ToString("F2") + r.bounds.size.ToString("F2") + r.sharedMaterials.Length))));
                        }
                    return true;
                }
            case "vela":
                Puesta.Vela = F(1);
                Puesta.Vidrio = F(2, 1.2f);
                foreach (var p in Puesta.Todas)
                    p.Repinta();
                return true;
            case "cuadros":
                Ordenes.Dice($"cuadros {Time.frameCount} {Time.realtimeSinceStartupAsDouble:F3}");
                return true;
            case "plano":
                {
                    var ac = LocalPlayer.GameObject.GetComponentInChildren<TheForest.Player.Actions.PlayerStructurePlaceAction>(true);
                    if (ac.InPlacementMode)
                        ac.ExitPlacementMode();
                    if (a[1] == "nada")
                        return true;
                    var f = y.forward;
                    ac.EnterPlacementMode(ConstructionTools.GetRecipe(Obra.Id(Enum.Parse<Tipo>(a[1], true))), false, false, new Vector3(-f.x, 0, -f.z).normalized);
                    return true;
                }
            case "pegado": Ordenes.Dice($"pegado {Encaje.Pegado}"); return true;
            case "partes":
                {
                    foreach (var g in UnityEngine.Object.FindObjectsOfType<Sons.Inventory.InWorldLayoutItemGroup>())
                    {
                        if ((g.transform.position - y.position).sqrMagnitude > 400)
                            continue;
                        var r = g.transform.root;
                        Ordenes.Dice($"== {r.name} activo {g.isActiveAndEnabled} padreStorage {(g.GetComponentInParent<Sons.Inventory.StructureStorage>() != null)} raizStorage {(r.GetComponentInChildren<Sons.Inventory.StructureStorage>(true) != null)}: " + string.Join(", ", r.GetComponentsInChildren<Component>(true).Where(k => k != null
                        && k.TryCast<Transform>() == null
                        && k.TryCast<Renderer>() == null
                        && k.TryCast<MeshFilter>() == null).Select(k => k.transform.name + ":" + k.GetIl2CppType().Name + (k.TryCast<Collider>() is { } q
                        ? $"[capa {k.gameObject.layer} {q.bounds.size:F1} {q.bounds.center - r.position:F1} trig {q.isTrigger} en {q.enabled && k.gameObject.activeInHierarchy}]"
                        : "")).Distinct().Take(45)));
                    }
                    return true;
                }
            case "busca":
                {
                    var q = y.position;
                    bool b = Encaje.Busca(Enum.Parse<Tipo>(a[1], true), new Vector3(F(2), q.y, F(3)), F(4), out var en, out float gi);
                    Ordenes.Dice($"{b} {en:F2} {gi:F0}");
                    return true;
                }
            case "recetas":
                foreach (var r in Resources.FindObjectsOfTypeAll<Sons.Crafting.Structures.StructureRecipe>())
                    if (r._category == Sons.Crafting.Structures.StructureRecipe.CategoryType.Utility && r._id < 21000)
                        Ordenes.Dice($"{r._id} {r.name}");
                return true;
            case "lista":
                foreach (var x in Inge.M.L)
                    Ordenes.Dice(FormattableString.Invariant($"{x.Num} {x.Tipo} ({x.X:F1},{x.Y:F1},{x.Z:F1}) giro {x.Giro:F0} red {x.Red} corriente {x.Corriente} prende {x.Prende} manda {x.Manda} {x.Como} nivel {x.Nivel:F2} da {x.Da:F0} avance {x.Avance:F2} [{string.Join(",", x.Entra)}] → [{string.Join(",", x.Sale)}] lleva {x.Lleva.Count} de {x.De?.Num}{(x.EstDe != null ? "soporte" : "")} a {string.Join("/", x.Hacia.Select((h, i) => h != null ? h.Num.ToString() : x.EstA[i] != null ? "soporte" : "-"))} grupo {x.Grupo} corte {x.Corte} pedidos {x.Va}/{x.Cola.Count} hechas {x.Hechas} señales {string.Join(",", x.Reglas.Select(g => $"{g.Que}{(g.Cumple ? "!" : "")}"))} ve {x.Enemigo}/{x.Jugador}"));
                Ordenes.Dice($"puestas {Puesta.Todas.Count} aparatos {Inge.M.L.Count} mandos {string.Join(" ", Inge.M.Mandos.Select(m => m.De + ":" + m.A + "=" + m.Prender))}");
                return true;
            case "redes":
                Ordenes.Dice($"hilos dibujados {Hilos.Hay}");
                foreach (var r in Inge.M.Redes.Values)
                    Ordenes.Dice(FormattableString.Invariant($"red {r.Id}: otros {r.DaOtro:F0} da {r.Da:F0} pide {r.Pide:F0} batería {r.Carga:F2}/{r.Cabe} falta {r.Falta}"));
                return true;
            case "alhuerto":    // alhuerto <num> <radio>: une ese aparato con lo eléctrico del huerto que haya cerca, y dice qué quedó con corriente
                {
                    var w = Pu(a[1]).GetComponent<Sons.Electricity.Wire>();
                    var o = w.transform.position;
                    foreach (var d in UnityEngine.Object.FindObjectsOfType<Sons.Electricity.ElectricDevice>())
                    {
                        if (!d.name.Contains("Agro_") || (d.transform.position - o).magnitude > F(2))
                            continue;
                        var q = d.GetComponent<Sons.Electricity.Wire>();
                        if (q == null)
                            continue;
                        if (!w.IsConnectedWithWire(q))
                        {
                            w.ConnectWith(q);
                            q.ConnectWith(w);
                            if (w.PowerGrid != null && q.PowerGrid != null && w.PowerGrid.Id != q.PowerGrid.Id)
                                Sons.Electricity.PowerGrid.MergePowerGrids(w.PowerGrid, q.PowerGrid);
                        }
                        Ordenes.Dice($"{d.name} red {q.PowerGrid?.Id}");
                    }
                    return true;
                }
            case "cable":
                {
                    var w = Pu(a[1]).GetComponent<Sons.Electricity.Wire>();
                    for (int i = 2; i < a.Length; i++)
                        w.ConnectWith(Pu(a[i]).GetComponent<Sons.Electricity.Wire>());
                    return true;
                }
            case "todos":
                {
                    var g = Quaternion.Euler(0, y.eulerAngles.y, 0);
                    for (int i = 1; i <= 31; i++)
                    {
                        int f = (i - 1) / 7, c = (i - 1) % 7;
                        Ponedor.Poner(Obra.Id((Tipo)i), y.position + g * new Vector3((c - 3) * F(1, 3), 0, 6 + f * F(2, 4)), y.eulerAngles.y + 180);
                    }
                    return true;
                }
            case "une":
                {
                    Sons.Electricity.Wire q = null;
                    foreach (var p in a.Length > 1 ? a.Skip(1).Select(Pu).ToList() : Puesta.Todas.ToList())
                    {
                        var w = p.GetComponent<Sons.Electricity.Wire>();
                        if (q != null && !w.IsConnectedWithWire(q))
                        {
                            q.ConnectWith(w);
                            w.ConnectWith(q);
                            if (q.PowerGrid != null && w.PowerGrid != null && q.PowerGrid.Id != w.PowerGrid.Id)
                                Sons.Electricity.PowerGrid.MergePowerGrids(q.PowerGrid, w.PowerGrid);
                        }
                        q = w;
                    }
                    return true;
                }
            case "formas":
                {
                    var g0 = new GameObject("MuestraFormas");
                    int c = 0;
                    foreach (int id in Recetario.Todos.Concat(new[] { 78, 640, 392, 395 }).Distinct())
                    {
                        var g = Puesta.Forma(g0.transform, id);
                        g.name = "F" + id;
                        g.transform.position = y.position + y.forward * (2 + c / 10 * 1f) + y.right * (c % 10 - 4.5f) * .8f + Vector3.up * .3f;
                        g.transform.rotation = y.rotation;
                        c++;
                    }
                    Ordenes.Dice($"{c} formas");
                    return true;
                }
            case "formasno":
                {
                    var g0 = GameObject.Find("MuestraFormas").transform;
                    for (int i = 0; i < g0.childCount; i++)
                    {
                        var h = g0.GetChild(i);
                        var r = h.GetComponentsInChildren<Renderer>();
                        int id = int.Parse(h.name[1..]);
                        if (r.Length == 0)
                        {
                            Ordenes.Dice($"{id} {Modelos.Nombre(id)} NO SE VE");
                            continue;
                        }
                        var b = r[0].bounds;
                        foreach (var z in r)
                            b.Encapsulate(z.bounds);
                        var s = b.size;
                        if (Mathf.Max(s.x, s.y, s.z) is > .75f or < .04f)
                            Ordenes.Dice($"{id} {Modelos.Nombre(id)} mide {s:F2}");
                    }
                    return true;
                }
            case "formasya":
                UnityEngine.Object.Destroy(GameObject.Find("MuestraFormas"));
                return true;
            case "bultos":
                {
                    var p = Pu(a[1]);
                    void V(Transform t, int d)
                    {
                        var r = t.GetComponent<Renderer>();
                        Ordenes.Dice(new string(' ', d * 2) + t.name + " " + t.gameObject.activeInHierarchy + " " + t.position.ToString("F2") + " " + LayerMask.LayerToName(t.gameObject.layer) + (r != null
                        ? $" DIBUJA {r.enabled} {r.isVisible} {r.bounds.size.ToString("F2")} {r.sharedMaterial?.name}"
                        : "") + " [" + string.Join(" ", t.GetComponents<Component>().Select(c => c.GetIl2CppType().Name)) + "]");
                        for (int i = 0; i < t.childCount && d < 6; i++)
                            V(t.GetChild(i), d + 1);
                    }
                    foreach (var h in p.GetComponentsInChildren<Transform>(true))
                        if (h.name == "Bulto")
                            V(h, 0);
                    return true;
                }
            case "piezas":
                {
                    void V(Transform t, int d)
                    {
                        Ordenes.Dice(new string(' ', d * 2) + t.name + " " + t.gameObject.activeSelf + " " + t.localPosition.ToString("F2") + " " + LayerMask.LayerToName(t.gameObject.layer) + " [" + string.Join(" ", t.GetComponents<Component>().Select(c => c.GetIl2CppType().Name)) + "]");
                        if (t.name == "Renderables")
                            return;
                        for (int i = 0; i < t.childCount && d < 5; i++)
                            V(t.GetChild(i), d + 1);
                    }
                    V(Pu(a[1]).transform, 0);
                    return true;
                }
            case "sale":
                {
                    var sim = Sons.Ai.Vail.VailWorldSimulation.Instance();
                    var x = A(a[2]);
                    var q = new Vector3(x.X + F(3), x.Y + .3f, x.Z + F(4));
                    var w = sim.SpawnActor(sim.GetPrefabForActorType((Sons.Ai.Vail.VailActorTypeId)int.Parse(a[1])), q, new Pathfinding.GraphMask { value = 1 }, null, Sons.Ai.Vail.State.World, 0, -1);
                    Ordenes.Dice("salió " + (w != null));
                    return true;
                }
            case "suelen":
                Sons.Gameplay.GameSetup.GameSetupManager.SetSetting(Sons.Gameplay.GameSetup.GameSetupManager.VailEnemySpawnKey, a[1] == "si");
                Sons.Ai.Vail.VailWorldSimulation.Instance()._shouldSpawnEnemies = a[1] == "si";
                return true;
            case "guardame":
                {
                    var x = A(a[1]);
                    if (Ventana.Abierta)
                        Ventana.Cerrar();
                    Ventana.Abrir(x);
                    return true;
                }
            case "clicmete":
                Ventana.PruebaMeter(A(a[1]), int.Parse(a[2]), int.Parse(a[3]));
                return true;
            case "clicsaca":
                Ventana.PruebaSacar(A(a[1]), a[2] == "s", int.Parse(a[3]), int.Parse(a[4]));
                return true;
            case "quita":
                {
                    var x = A(a[1]);
                    UnityEngine.Object.Destroy(Pu(a[1]).gameObject);
                    return true;
                }
            case "sim":
                {
                    var az = new System.Random(5);
                    double t = 0;
                    int van = 0, caen = 0, mayor = 0, oyen = 0, ok = 0, ped = 0;
                    var ecos = new System.Collections.Generic.Dictionary<uint, Eco>();
                    var ms = new System.Collections.Generic.Dictionary<uint, Motor>();
                    var cola = new System.Collections.Generic.Queue<(bool Sube, uint C, byte[] B)>();
                    bool Cae()
                    {
                        van++;
                        bool x = az.NextDouble() < .15;
                        if (x)
                            caen++;
                        return x;
                    }
                    var real = new Motor(new System.Random(9));
                    real.Leer(Inge.M.Bytes(true));
                    real.Recetas = Inge.M.Recetas;
                    bool su = true;
                    real.Cambio = () => su = true;
                    var ma = new Comun.Mando(Inge.Protocolo, (c, b) =>
                    {
                        mayor = Math.Max(mayor, b.Length);
                        if (!Cae())
                            cola.Enqueue((false, c, b));
                    })
                    {
                        AlPedir = (c, b) =>
                        {
                            var x = real.Por(BitConverter.ToUInt16(b, 0));
                            if (x == null)
                                return new byte[] { 0 };
                            x.Prende = b[2] == 1;
                            su = true;
                            ped++;
                            return new byte[] { 1 };
                        }
                    };
                    for (uint i = 1; i <= 7; i++)
                    {
                        uint c = i;
                        ms[c] = new Motor(new System.Random());
                        ecos[c] = new Eco(Inge.Protocolo, b =>
                        {
                            if (!Cae())
                                cola.Enqueue((true, c, b));
                        })
                        { AlCambiar = b => ms[c].Leer(b), AlSuceder = b => oyen++, AlRapido = b => ms[c].LeerVivo(b) };
                    }
                    int bytes = 0;
                    for (int k = 0; k < 1500; k++)
                    {
                        t += .1;
                        foreach (var x in real.L)
                            x.Corriente = true;
                        if (k < 1300)
                        {
                            real.Mover(.1f);
                            if (k % 60 == 30)
                            {
                                uint c = (uint)az.Next(1, 8);
                                var x = real.L[az.Next(real.L.Count)];
                                var b = new byte[] { (byte)x.Num, (byte)(x.Num >> 8), (byte)az.Next(2) };
                                ecos[c].Pedir(b, t, r =>
                                {
                                    if (r != null)
                                        ok++;
                                });
                            }
                        }
                        if (su)
                        {
                            su = false;
                            var b = real.Bytes(false);
                            bytes += b.Length;
                            ma.Publicar(b);
                        }
                        if (k % 10 == 0)
                            foreach (var b in real.Vivo())
                            {
                                bytes += b.Length;
                                ma.Rapido(b);
                            }
                        if (k % 100 == 50 && k < 1300)
                            ma.Contar(new byte[] { 9 });
                        ma.Paso(t);
                        foreach (var e in ecos.Values)
                            e.Paso(t);
                        while (cola.Count > 0)
                        {
                            var (s2, c, b) = cola.Dequeue();
                            if (s2)
                                ma.Llego(c, b, t);
                            else
                                ecos[c].Llego(b);
                        }
                    }
                    int ig = 0;
                    foreach (var m in ms.Values)
                        if (m.L.Count == real.L.Count
                        && m.L.Zip(real.L).All(q => q.First.Num == q.Second.Num
                        && q.First.Prende == q.Second.Prende
                        && q.First.Manda == q.Second.Manda
                        && q.First.Elige == q.Second.Elige
                        && q.First.Grupo == q.Second.Grupo
                        && q.First.Reglas.Count == q.Second.Reglas.Count
                        && Math.Abs(q.First.Nivel - q.Second.Nivel) < .003f)
                        && m.Vivo().SelectMany(q => q).SequenceEqual(real.Vivo().SelectMany(q => q)))
                            ig++;
                    Ordenes.Dice($"7 invitados: {ig} iguales; {van} paquetes, {caen} perdidos, el mayor {mayor} B, pedidos {ped} contestados {ok}, sucesos {oyen} de {13 * 7}, {bytes / 150f:F0} B/s por invitado");
                    return true;
                }
            case "carga2":
                {
                    int id = int.Parse(a[1]);
                    if (a.Length > 3)
                        Ordenes.Dice(a[2] == "da"
                        ? $"recibe {Carga.Dar(id, int.Parse(a[3]))}"
                        : $"quita {Carga.Quitar(id, int.Parse(a[3]))}");
                    Ordenes.Dice($"{id}: total {Carga.Tengo(id)} manos {LocalPlayer.Inventory.AmountOf(id)} caben {Carga.Caben(id)}");
                    return true;
                }
            case "nebula":
                {
                    var t = AppDomain.CurrentDomain.GetAssemblies().First(x => x.GetName().Name == "NebulaMenu").GetType("NebulaMenu.Cheats");
                    const System.Reflection.BindingFlags F_ = (System.Reflection.BindingFlags)60;
                    var c = t.GetMethod("Get", F_).Invoke(null, new object[] { a[1] });
                    c.GetType().GetField("On", F_).SetValue(c, a[2] == "si");
                    return true;
                }
            case "mano1":
                {
                    var inv = LocalPlayer.Inventory;
                    int id = int.Parse(a[1]);
                    var h = inv.HeldOnlyItemController;
                    var c = h?.TryCast<TheForest.Items.Special.HeldOnlyItemController>();
                    Ordenes.Dice($"{id}: hay {inv.AmountOf(id)} controla {c?.Controlling(id)} cuenta {c?.Amount} item {c?._heldItemId} infinito {c?.InfiniteHack}");
                    if (a.Length > 2)
                    {
                        if (a[2] == "n")
                            c.SetInfiniteItemsHackSetting(false);
                        else if (a[2] == "s")
                            c.SetInfiniteItemsHackSetting(true);
                        else if (a[2] == "q")
                            Ordenes.Dice($"RemoveItem {inv.RemoveItem(id, 1)}");
                        else if (a[2] == "p")
                            Ordenes.Dice($"PutDown {c.PutDown(false, false, true, null, id, 0f)}");
                        else if (a[2] == "f")
                            Ordenes.Dice($"PutDown falso {c.PutDown(true, false, true, null, id, 0f)}");
                        Ordenes.Dice($"   queda {inv.AmountOf(id)} cuenta {c?.Amount}");
                    }
                    return true;
                }
            case "activos":
                {
                    var l = Sons.Ai.Vail.VailActorManager.GetActiveActors();
                    Ordenes.Dice($"activos {l.Count}: " + string.Join(", ", Enumerable.Range(0, l.Count).Select(i => $"{(int)l[i].TypeId} a {(l[i].Position() - y.position).magnitude:F0}")));
                    return true;
                }
            case "trae":
                {
                    var x = A(a[1]);
                    var l = Sons.Ai.Vail.VailActorManager.GetActiveActors();
                    for (int i = 0; i < l.Count; i++)
                        if (Planta.EsEnemigo((int)l[i].TypeId) && !l[i].IsDead())
                        {
                            var q = l[i].Position();
                            var u = Pu(a[1]);
                            u.transform.position = q + Vector3.right * 3;
                            x.X = q.x + 3;
                            x.Y = q.y;
                            x.Z = q.z;
                            LocalPlayer.SetLookRotation(Quaternion.LookRotation(q + Vector3.up * .5f - y.position - Vector3.up * .8f));
                            Ordenes.Dice($"bobina junto a {l[i].TypeId}");
                            break;
                        }
                    return true;
                }
            case "ajeno":
                {
                    var w = Pu("Generador").GetComponent<Sons.Electricity.Wire>();
                    foreach (var d in UnityEngine.Object.FindObjectsOfType<Sons.Electricity.ElectricDevice>())
                    {
                        if (d == null
                        || d.name.Contains(Obra.Marca)
                        || a.Length > 1 && !d.name.Contains(a[1], StringComparison.OrdinalIgnoreCase))
                            continue;
                        var q = d.GetComponentInParent<Sons.Electricity.Wire>() ?? d.GetComponentInChildren<Sons.Electricity.Wire>();
                        bool u = false;
                        if (a.Length > 2 && q != null)
                        {
                            q.ConnectWith(w);
                            w.ConnectWith(q);
                            Sons.Electricity.PowerGrid.MergePowerGrids(q.PowerGrid, w.PowerGrid);
                            u = true;
                        }
                        Ordenes.Dice($"{d.name} {d.transform.position} prendido {d._isOn} unido {u}");
                    }
                    return true;
                }
            case "salva":
                if (BoltNetwork.isRunning)
                    return true;
                Sons.Save.SaveGameManager.Save(Sons.Save.SaveGameManager.GetSaveFolderForId(Sons.Save.SaveGameType.SinglePlayer, 999000001), "PRUEBA ALCE", false);
                Ordenes.Dice("guardado en el mundo de prueba");
                return true;
            case "enemigos":
                {
                    var l = Sons.Ai.Vail.VailActorManager.GetActiveActors();
                    for (int i = 0; i < l.Count; i++)
                        if (Planta.EsEnemigo((int)l[i].TypeId))
                            Ordenes.Dice($"{l[i].TypeId} vida {l[i].GetHealth():F0} muerto {l[i].IsDead()} a {(l[i].Position() - y.position).magnitude:F0} m");
                    return true;
                }
            case "matar":
                {
                    var l = Sons.Ai.Vail.VailActorManager.GetActiveActors();
                    for (int i = l.Count - 1; i >= 0; i--)
                        if (Planta.EsEnemigo((int)l[i].TypeId))
                            l[i].DamageActor(9999f, false);
                    return true;
                }
            case "linea": Ordenes.Dice(Linea.Orden(a)); return true;
            case "limpia":
                {
                    int n = 0;
                    foreach (var p in Puesta.Todas.ToArray())
                    {
                        UnityEngine.Object.Destroy(p.gameObject);
                        n++;
                    }
                    Inge.M.Vaciar();
                    Ordenes.Dice($"borré {n}");
                    return true;
                }
            case "telas": Ordenes.Dice($"telas {Modelos.Telas(a[1] == "si")}"); return true;
            case "prende":
                Ventana.Alternar(A(a[1]));
                return true;
            case "nivel":
                A(a[1]).Nivel = F(2);
                return true;
            case "mete":
                Ordenes.Dice($"entraron {Inge.M.Meter(A(a[1]), int.Parse(a[2]), int.Parse(a[3]))}");
                return true;
            case "salida":
                Inge.M.Salida_(A(a[1]), int.Parse(a[2]), int.Parse(a[3]));
                return true;
            case "elige":
                Inge.M.Elegir(A(a[1]), ushort.Parse(a[2]));
                return true;
            case "grupo":
                A(a[1]).Grupo = byte.Parse(a[2]);
                return true;
            case "regla":
                {
                    var c = A("Controlador");
                    c.Reglas.Add(new Regla { Que = Enum.Parse<Var>(a[1], true), Mayor = a[2] == ">", Valor = short.Parse(a[3]), A = Enum.Parse<Dest>(a[4], true), Prender = a[5] == "si", Contrario = a.Length < 7 });
                    return true;
                }
            case "edita":
                Ventana.Editar(int.Parse(a[1]));
                return true;
            case "senal":
                {
                    var c = A(a[1]);
                    c.Reglas.Add(new Regla { Que = Enum.Parse<Var>(a[2], true), Mayor = a[3] == ">", Valor = short.Parse(a[4]), Item = ushort.Parse(a[5]), A = Enum.Parse<Dest>(a[6], true), Prender = a[7] == "si" });
                    return true;
                }
            case "encarga":
                {
                    var c = A(a[1]);
                    int da = int.Parse(a[2]);
                    var r = Inge.M.Recetas.First(r => r.Maq == c.Tipo && r.Sale[0].Id == da);
                    Ordenes.Dice($"encarga {Inge.M.Encargar(c, 0, 0, new Pedido { Da = (ushort)da, De = (ushort)r.Entra[0].Id, N = ushort.Parse(a[3]) })}");
                    return true;
                }
            case "repite":
                Inge.M.Encargar(A(a[1]), 4, 0, new Pedido { N = 1 });
                return true;
            case "sinreglas":
                A("Controlador").Reglas.Clear();
                return true;
            case "junto":
            case "abre":
                {
                    var x = A(a[1]);
                    y.position = new Vector3(x.X, x.Y + 1.3f, x.Z) + Quaternion.Euler(0, x.Giro, 0) * Vector3.forward * 2.3f;
                    LocalPlayer.SetLookRotation(Quaternion.Euler(12, x.Giro + 180, 0));
                }
                if (a[0] == "junto")
                    return true;
                Ventana.Abrir(A(a[1]));
                if (a.Length > 2)
                    Ventana.Hoja = int.Parse(a[2]);
                return true;
            case "cierra":
                Ventana.Cerrar();
                return true;
            case "giro":
                A(a[1]).Giro = F(2);
                return true;
            case "mira":
                LocalPlayer.SetLookRotation(Quaternion.Euler(F(2), F(1), 0));
                return true;
            case "mirale":
                {
                    var x = A(a[1]);
                    var d = new Vector3(x.X, x.Y + F(2, 1), x.Z) - LocalPlayer.MainCamTr.position;
                    LocalPlayer.SetLookRotation(Quaternion.LookRotation(d));
                    return true;
                }
            case "pos":
                Ordenes.Dice($"{y.position} {y.eulerAngles.y}");
                return true;
            case "ve":
                y.position = new Vector3(F(1), F(2), F(3));
                return true;
            case "hora":
                Sons.Environment.TimeOfDayHolder.SetDirect(-1, (int)F(1), 0, 0, 0, true);
                return true;
            case "inv":
                {
                    var inv = LocalPlayer.Inventory;
                    int id = int.Parse(a[1]);
                    Ordenes.Dice($"tengo {inv.AmountOf(id)} cabe {inv.GetMaxAmountOf(id)}");
                    if (a.Length > 2)
                    {
                        int n = int.Parse(a[2]);
                        if (n > 0)
                            for (int i = 0; i < n; i++)
                                Ordenes.Dice($"+ {inv.AddItem(id, 1, true, false, null)}");
                        else
                            inv.RemoveItem(id, -n);
                        Ordenes.Dice($"tengo {inv.AmountOf(id)}");
                    }
                    return true;
                }
            case "carga":
                {
                    var d = Inge.ParaGuardar();
                    Inge.Olvidar();
                    Inge.Entrar();
                    Inge.Recibir(d);
                    Inge.Empezar();
                    Ordenes.Dice($"guardado {d.Estado.Length} letras; igual {d.Estado == Inge.ParaGuardar().Estado}");
                    return true;
                }
            case "cuerpos":
                {
                    foreach (var e in UnityEngine.Object.FindObjectsOfType<BoltEntity>())
                    {
                        if (!e.name.Contains(a[1]) || (e.transform.position - y.position).sqrMagnitude > 36)
                            continue;
                        foreach (var c in e.GetComponentsInChildren<Collider>(true))
                            Ordenes.Dice($"{e.name} / {c.name} {c.GetIl2CppType().Name} capa {LayerMask.LayerToName(c.gameObject.layer)} prende {c.enabled && c.gameObject.activeInHierarchy} hueco {c.isTrigger} de {(c.bounds.min - e.transform.position).ToString("F2")} a {(c.bounds.max - e.transform.position).ToString("F2")}");
                        break;
                    }
                    var o = LocalPlayer.MainCamTr;
                    foreach (var h in Physics.RaycastAll(o.position, o.forward, 3f, ~0, QueryTriggerInteraction.Collide).OrderBy(h => h.distance))
                        Ordenes.Dice($"rayo {h.distance:F2} {h.collider.name} de {h.collider.transform.root.name} capa {LayerMask.LayerToName(h.collider.gameObject.layer)} hueco {h.collider.isTrigger} alto {h.point.y - y.position.y:F2}");
                    var pr = UnityEngine.Object.FindObjectsOfType<Construction.PlayerRelocateScrewStructureAction>().First();
                    Ordenes.Dice($"mira desde {(pr._aimTr != null
                    ? pr._aimTr.name + " " + (pr._aimTr.position - o.position).ToString("F2")
                    : "nada")} proveedor {pr._grabberTargetProvider?.GetIl2CppType().Name}");
                    return true;
                }
            case "puede":
                {
                    foreach (var d in UnityEngine.Object.FindObjectsOfType<Sons.Crafting.Structures.ElectricDeviceScrewStructure>())
                    {
                        if ((d.transform.position - y.position).sqrMagnitude > 900)
                            continue;
                        var w = d.GetComponent<Sons.Electricity.Wire>();
                        var dv = d._device;
                        Ordenes.Dice($"{d.name} puede {d.CanBeDismantled()} prendido {dv?._isOn} cables {(w == null ? -1 : w._connectedWires == null ? -2 : w._connectedWires.Count)} receta {d._recipe?.name} capa {LayerMask.LayerToName(d.gameObject.layer)} hijo {d.transform.parent?.name}");
                    }
                    var q = Resources.FindObjectsOfTypeAll<Construction.PlayerRelocateScrewStructureAction>();
                    foreach (var p in q)
                    {
                        var t = p._targetStructure;
                        Ordenes.Dice($"accion {p.gameObject.activeInHierarchy} {p.enabled} dist {p._maxDistance} apunta {(t == null ? "nada" : t.Recipe?.name)} desarmando {p._isDismantling} lleva {p._heldScrewStructure?.HeldStructureRecipe?.name}");
                    }
                    return true;
                }
            case "levanta":
                {
                    var ac = UnityEngine.Object.FindObjectsOfType<Construction.PlayerRelocateScrewStructureAction>().First();
                    var h = Physics.OverlapSphere(y.position, a.Length > 2 ? F(2) : 6f).Select(c => c.GetComponentInParent<BoltEntity>()).Where(e => e != null && e.name.Contains(a[1])).OrderBy(e => (e.transform.position - y.position).sqrMagnitude).FirstOrDefault();
                    if (h == null)
                    {
                        Ordenes.Dice("no veo " + a[1]);
                        return true;
                    }
                    var ss = h.GetComponent<Sons.Crafting.Structures.IScrewStructure>();
                    if (!ac.CanBeDismantled(ss))
                    {
                        Ordenes.Dice("el juego no deja levantar " + h.name);
                        return true;
                    }
                    ac.SetTargetStructure(ss);
                    if (BoltNetwork.isRunning)
                        ac.OnDismantleMP(new UnityEngine.InputSystem.InputAction.CallbackContext());
                    else
                        ac.OnDismantle(new UnityEngine.InputSystem.InputAction.CallbackContext());
                    Ordenes.Dice("levanto " + h.name);
                    return true;
                }
            case "suelta":
                {
                    var pa = UnityEngine.Object.FindObjectsOfType<TheForest.Player.Actions.PlayerStructurePlaceAction>().First();
                    if (!pa.InPlacementMode)
                        return true;
                    bool va = pa._defaultPlaceOperation._HasValidPlacementTarget_k__BackingField;
                    Ordenes.Dice(va ? "se puede" : "AQUI NO SE PUEDE");
                    if (a.Length > 1)
                        pa.OnCancelPlacement();
                    else if (va)
                        pa.OnPlaceStructureNode();
                    return true;
                }
            case "pon":
                {
                    var q = y.position + y.forward * F(2, 3);
                    int id = int.Parse(a[1]);
                    Ordenes.Dice(Ponedor.Poner(id, q, y.eulerAngles.y + 180));
                    return true;
                }
            case "hay":
            case "borra":
                {
                    int n = 0;
                    foreach (var e in UnityEngine.Object.FindObjectsOfType<BoltEntity>())
                        if (e.name.Contains(a[1])
                        && e.transform.parent == null
                        && (e.transform.position - y.position).sqrMagnitude < 900)
                        {
                            n++;
                            Ordenes.Dice(FormattableString.Invariant($"{(a[0] == "borra" ? "borro" : "queda")} {e.name} a {(e.transform.position - y.position).magnitude:F1} m giro {e.transform.eulerAngles.y - y.eulerAngles.y:F0}"));
                            if (a[0] == "borra")
                                UnityEngine.Object.Destroy(e.gameObject);
                        }
                    if (n == 0)
                        Ordenes.Dice("NO QUEDA " + a[1]);
                    return true;
                }
            case "donde3":
                {
                    var hs = UnityEngine.Object.FindObjectsOfType<Construction.HeldScrewStructure>().FirstOrDefault(h => h.HeldStructure != null);
                    if (hs == null)
                    {
                        Ordenes.Dice("nada en la mano");
                        return true;
                    }
                    var c = LocalPlayer.MainCamTr;
                    var b = hs.HeldStructureBone;
                    var rs = hs.HeldStructure.GetComponentsInChildren<Renderer>();
                    var bb = rs[0].bounds;
                    foreach (var r in rs)
                        bb.Encapsulate(r.bounds);
                    string ca = "";
                    for (var t = b; t != null; t = t.parent)
                        ca = t.name + "/" + ca;
                    Ordenes.Dice(FormattableString.Invariant($"mira {c.eulerAngles.x:F0} centro {c.InverseTransformPoint(bb.center).ToString("F2")} tam {bb.size.ToString("F2")} hueso {c.InverseTransformPoint(b.position).ToString("F2")} giro {(Quaternion.Inverse(c.rotation) * b.rotation).eulerAngles.ToString("F0")} esc {b.lossyScale.x:F2} activo {hs.HeldStructure.activeInHierarchy} {rs.Length} {ca}"));
                    return true;
                }
            case "reglas":
                {
                    var db = Sons.Crafting.Structures.StructureCraftingSystem._instance._recipeDatabase._recipes;
                    var x = a.Skip(1).Select(i => Enumerable.Range(0, db.Count).Select(k => db[k]).First(r => r != null && r._id == int.Parse(i))).ToArray();
                    foreach (var pr in typeof(Sons.Crafting.Structures.StructureRecipe).GetProperties().Where(p => p.Name.StartsWith("_")))
                    {
                        try
                        {
                            var v = x.Select(r =>
                            {
                                var o = pr.GetValue(r);
                                return o is LayerMask m ? m.value.ToString("X") : o?.ToString() ?? "nulo";
                            }).ToArray();
                            if (v.Distinct().Count() > 1)
                                Ordenes.Dice(pr.Name + ": " + string.Join(" | ", v));
                        }
                        catch { }
                    }
                    return true;
                }
            case "llano":    // llano [radio]: el sitio más plano (cuadro de 4,8 m) alrededor, y qué desnivel tiene; se para ahí mirando al norte, 3 m atrás
                {
                    float r = F(1, 60), mejor = 99;
                    Vector3 donde = y.position;
                    var te = Terrain.activeTerrain;
                    var medidas = new System.Collections.Generic.List<float>();
                    float H(float x, float z) => te.SampleHeight(new Vector3(x, 0, z)) + te.transform.position.y;
                    for (float x = -r; x <= r; x += 3)
                        for (float z = -r; z <= r; z += 3)
                        {
                            float mi = 9e9f, ma = -9e9f;
                            for (int i = -1; i <= 1; i++)
                                for (int j = -1; j <= 1; j++)
                                {
                                    float h = H(y.position.x + x + i * 2.2f, y.position.z + z + j * 2.4f);
                                    mi = Mathf.Min(mi, h);
                                    ma = Mathf.Max(ma, h);
                                }
                            medidas.Add(ma - mi);
                            if (ma - mi < mejor)
                            {
                                mejor = ma - mi;
                                donde = new Vector3(y.position.x + x, ma, y.position.z + z);
                            }
                        }
                    medidas.Sort();
                    Ordenes.Dice($"más plano {donde.ToString("F1")} desnivel {mejor:F2}; la mitad del terreno tiene menos de {medidas[medidas.Count / 2]:F2}");
                    LocalPlayer.SetPosition(donde + new Vector3(0, 1.5f, a.Length > 2 ? -F(2) : -3));
                    return true;
                }
            case "desnivel":
                {
                    var te = Terrain.activeTerrain;
                    var c = y.position + Vector3.ProjectOnPlane(y.forward, Vector3.up).normalized * F(1, 3);
                    float mi = 9e9f, ma = -9e9f;
                    for (int i = -1; i <= 1; i++)
                        for (int j = -1; j <= 1; j++)
                        {
                            float h = te.SampleHeight(new Vector3(c.x + i * 2.2f, 0, c.z + j * 2.4f));
                            mi = Mathf.Min(mi, h);
                            ma = Mathf.Max(ma, h);
                        }
                    Ordenes.Dice($"desnivel {ma - mi:F2}");
                    return true;
                }
            case "vale":
                {
                    var pa = UnityEngine.Object.FindObjectsOfType<TheForest.Player.Actions.PlayerStructurePlaceAction>().First();
                    var op = pa._defaultPlaceOperation;
                    string an = "";
                    var nd = op._PreviewStructureNode_k__BackingField;
                    if (nd != null && a.Length > 1)
                    {
                        foreach (var t in nd.GetComponentsInChildren<Transform>(true))
                            if (t.name.Contains("nchor") || t.GetComponent<Collider>() != null)
                                an += $" {t.name}{t.localPosition.ToString("F2")}{LayerMask.LayerToName(t.gameObject.layer)}{(t.GetComponent<BoxCollider>() is { } bx
                                ? bx.size.ToString("F2") + bx.center.ToString("F2") + bx.isTrigger
                                : "")}";
                        Ordenes.Dice("umbral " + op._placementBoundsThreshold + " max " + op._maxPlacementRange + an);
                        foreach (var c in op._overlapCastResults)
                            if (c != null)
                                Ordenes.Dice("choca " + c.name + " " + LayerMask.LayerToName(c.gameObject.layer));
                    }
                    Ordenes.Dice($"{y.eulerAngles.y:F0} {op.Recipe?.name} vale {op._HasValidPlacementTarget_k__BackingField} se ve bien {op.ShowGhostAsValid} en {op._placementTargetRoot?.position}");
                    return true;
                }
            case "giros": return true;
            case "hilos":
                {
                    var w = UnityEngine.Object.FindObjectsOfType<Construction.ElectricWireStructure>();
                    foreach (var h in w)
                    {
                        string C(Sons.Electricity.IPowerGridWireConnector k)
                        {
                            try
                            {
                                return k == null
                                ? "nada"
                                : (k.TryCast<Component>() is { } q && q != null
                                ? q.transform.root.name + q.transform.position.ToString("F1")
                                : "roto");
                            }
                            catch (Exception e)
                            {
                                return "error " + e.GetType().Name;
                            }
                        }
                        Ordenes.Dice($"hilo {h.transform.position.ToString("F1")}: {C(h.Connector1)} <-> {C(h.Connector2)}");
                    }
                    Ordenes.Dice($"{w.Length} hilos del juego");
                    return true;
                }
            case "tirones": Tirones(F(1)).RunCoro(); return true;
            case "mano3":
                {
                    var hs = UnityEngine.Object.FindObjectsOfType<Construction.HeldScrewStructure>().FirstOrDefault(h => h.HeldStructure != null);
                    if (hs == null)
                    {
                        Ordenes.Dice("nada en la mano");
                        return true;
                    }
                    var b = hs.HeldStructureBone;
                    var c = LocalPlayer.MainCamTr;
                    var o = hs.HeldStructure.transform;
                    if (a.Length > 1)
                    {
                        var w = c.position + c.right * F(1) + c.up * F(2) + c.forward * F(3);
                        var g = c.rotation * Quaternion.Euler(F(4), F(5), F(6));
                        Mover.Cabe = F(7);
                        Mover.Sitio = b.parent.InverseTransformPoint(w);
                        Mover.Giro = (Quaternion.Inverse(b.parent.rotation) * g).eulerAngles;
                        Mover.Acomodar();
                        var r = hs.HeldStructureRecipe;
                        b.localPosition = r._relocateBonePos;
                        b.localRotation = r._relocateBoneRot;
                        b.localScale = r._relocateBoneScale;
                    }
                    Ordenes.Dice(FormattableString.Invariant($"hueso {b.name} escala {b.lossyScale.x:F2}; sitio {Mover.Sitio.ToString("F3")} giro {Mover.Giro.ToString("F1")} pieza {o.name} {o.localPosition.ToString("F2")} {o.localScale.x:F2}"));
                    return true;
                }
            case "muda":
                {
                    var db = Sons.Crafting.Structures.StructureCraftingSystem._instance._recipeDatabase._recipes;
                    for (int i = 0; i < db.Count; i++)
                    {
                        var r = db[i];
                        if (r == null)
                            continue;
                        var c = r._builtPrefab;
                        var ss = c == null ? null : c.GetComponent<Sons.Crafting.Structures.IScrewStructure>();
                        Ordenes.Dice(FormattableString.Invariant($"R {r._id} {r.name} modo {(int)r._relocateMode} item {r._relocateAnimHeldItemId} hueso {r._relocateBonePos.ToString("F2")} giro {r._relocateBoneRot.eulerAngles.ToString("F0")} esc {r._relocateBoneScale.ToString("F2")} otro {r._relocateRecipeOverride?.name} soltar {r._restrictPickupHeightWhenCancelled} ff {r._useFreeFormStructures} tipo {(ss == null ? "-" : ss.Cast<Il2CppSystem.Object>().GetIl2CppType().Name)}"));
                    }
                    return true;
                }
            case "ruidos": Ordenes.Dice(Comun.Ruidos.Estado()); return true;
            case "retratos":
                Ordenes.Dice($"{Retrato.Cuantos} a color; sin poder: {Retrato.Malos}");
                return true;
            case "filtra":
                Buscador.Que = a.Length > 1 ? a[1] : "";
                return true;
            case "clase":
                Buscador.De_ = Enum.Parse<Clase>(a[1], true);
                return true;
            case "bobina":
                Inge.Descarga(y.position + y.forward * 4 + Vector3.up * 2.3f);
                return true;
            case "guarda":
                Ordenes.Dice($"{Recetario.Todos.Length}: {string.Join(" ", Recetario.Todos.Select(i => i + ":" + Modelos.Nombre(i)))}");
                return true;
            case "faro":
                Puesta.Fuerza = F(1);
                Puesta.Olvidar();
                return true;
            case "suena":
                {
                    var ev = string.Join(" ", a.Skip(3));
                    var i = FMOD_StudioSystem._instance.PlayOneShot(ev, y.position + y.forward * F(1), F(2, 1), null);
                    string e = "-";
                    if (i.isValid())
                    {
                        i.getDescription(out var d);
                        d.getSampleLoadingState(out var q);
                        e = q.ToString();
                    }
                    Ordenes.Dice($"suena {ev}: vale {i.isValid()} muestras {e}");
                    return true;
                }
            case "tarda":
                {
                    var sw = System.Diagnostics.Stopwatch.StartNew();
                    for (int i = 0; i < 100; i++)
                    {
                        Inge.M.Pensar();
                        Planta.Paso(Inge.M, true, 0);
                    }
                    double p = sw.Elapsed.TotalMilliseconds / 100;
                    sw.Restart();
                    for (int i = 0; i < 100; i++)
                        Puesta.Cuadro(Time.time);
                    Ordenes.Dice($"medio segundo {p:F3} ms, por cuadro {sw.Elapsed.TotalMilliseconds / 100:F3} ms");
                    return true;
                }
        }
        return false;
    }

    private static Puesta Pu(string s)
    {
        var x = A(s);
        return Puesta.Todas.First(p => p.A == x);
    }
}
#endif
