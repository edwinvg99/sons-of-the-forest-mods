// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// Generadores, baterías, controladores con reglas, cintas y máquinas, sobre la electricidad del propio juego e iguales para todos los jugadores.
using System;
using System.Linq;
using Comun;
using Il2CppInterop.Runtime.Injection;
using RedLoader;
using SonsSdk;
using TheForest.Utils;
using UnityEngine;
namespace Ingenieria;

public class IngenieriaMod : SonsMod
{
    public IngenieriaMod()
    {
#if PRUEBA
        OnUpdateCallback = () =>
        {
            Ordenes.Paso("Ingenieria", Prueba.Orden);
            Reloj.Mide("paso", Inge.Paso);
        };
#else
        OnUpdateCallback = Inge.Paso;
#endif
    }

    protected override void OnSdkInitialized()
    {
        ClassInjector.RegisterTypeInIl2Cpp<Pantalla>();
        ClassInjector.RegisterTypeInIl2Cpp<Puesta>();
        Config.Init();
        AjustesPropios.Crear(this, typeof(Config));
        Ayuda.Crear();
        Ruidos.Inicia("Ingenieria");
        Comun.Interruptor.Crear("Ingenieria", () =>
        {
            Bocina.Calla();
            Ruidos.Calla();
            Ventana.Olvidar();
            Puesta.Olvidar();
            Camaras.Olvidar();
            Planta.Olvidar();
        });
        Inge.Canal.Registrar();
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
                Inge.Entrar();
            }
            else
                Planos.Fuera();
        }
        else
        {
            Inge.Olvidar();
            Mundo.Otra();
        }
    }

    protected override void OnGameStart() => Inge.Empezar();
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

    internal static bool Orden(string[] a)
    {
        var y = LocalPlayer.Transform;
        float F(int i, float d = 0) => a.Length > i ? Ordenes.F(a[i]) : d;
        switch (a[0])
        {
            // obra Tipo adelante derecha [giro]
            case "obra":
                {
                    var g = Quaternion.Euler(0, y.eulerAngles.y, 0);
                    Ordenes.Dice(Ponedor.Poner(Obra.Id(Enum.Parse<Tipo>(a[1], true)), y.position + g * new Vector3(F(3), 0, F(2)), y.eulerAngles.y + F(4, 180)));
                    return true;
                }
            case "en":
                {
                    Ordenes.Dice(Ponedor.Poner(Obra.Id(Enum.Parse<Tipo>(a[1], true)), new Vector3(F(2), y.position.y, F(3)), F(4)));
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
            case "recetas":
                foreach (var r in Resources.FindObjectsOfTypeAll<Sons.Crafting.Structures.StructureRecipe>())
                    if (r._category == Sons.Crafting.Structures.StructureRecipe.CategoryType.Utility && r._id < 21000)
                        Ordenes.Dice($"{r._id} {r.name}");
                return true;
            case "lista":
                foreach (var x in Inge.M.L)
                    Ordenes.Dice(FormattableString.Invariant($"{x.Num} {x.Tipo} ({x.X:F1},{x.Y:F1},{x.Z:F1}) giro {x.Giro:F0} red {x.Red} corriente {x.Corriente} prende {x.Prende} manda {x.Manda} {x.Como} nivel {x.Nivel:F2} da {x.Da:F0} avance {x.Avance:F2} [{string.Join(",", x.Entra)}] → [{string.Join(",", x.Sale)}] lleva {x.Lleva.Count} de {x.De?.Num} a {x.Hacia?.Num} grupo {x.Grupo} corte {x.Corte} ve {x.Enemigo}/{x.Jugador}"));
                Ordenes.Dice($"puestas {Puesta.Todas.Count} aparatos {Inge.M.L.Count} mandos {string.Join(" ", Inge.M.Mandos.Select(m => m.De + ":" + m.A + "=" + m.Prender))}");
                return true;
            case "redes":
                Ordenes.Dice($"hilos dibujados {Hilos.Hay}");
                foreach (var r in Inge.M.Redes.Values)
                    Ordenes.Dice(FormattableString.Invariant($"red {r.Id}: otros {r.DaOtro:F0} da {r.Da:F0} pide {r.Pide:F0} batería {r.Carga:F2}/{r.Cabe} falta {r.Falta}"));
                return true;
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
                    for (int i = 1; i <= 21; i++)
                    {
                        int f = (i - 1) / 7, c = (i - 1) % 7;
                        Ponedor.Poner(Obra.Id((Tipo)i), y.position + g * new Vector3((c - 3) * F(1, 3), 0, 6 + f * F(2, 4)), y.eulerAngles.y + 180);
                    }
                    return true;
                }
            case "une":
                {
                    Sons.Electricity.Wire q = null;
                    foreach (var p in Puesta.Todas)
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
            case "prende":
                Ventana.Alternar(A(a[1]));
                return true;
            case "nivel":
                A(a[1]).Nivel = F(2);
                return true;
            case "mete":
                Ordenes.Dice($"entraron {Inge.M.Meter(A(a[1]), int.Parse(a[2]), int.Parse(a[3]))}");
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
            case "ruidos": Ordenes.Dice(Comun.Ruidos.Estado()); return true;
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
