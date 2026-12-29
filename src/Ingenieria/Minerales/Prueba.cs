// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// Órdenes de prueba de los minerales: van detrás de «min».
using System;
using System.Collections.Generic;
using System.Linq;
using Comun;
using Il2CppInterop.Runtime.Injection;
using RedLoader;
using SonsSdk;
using SonsSdk.Attributes;
using TheForest.Utils;
using UnityEngine;
namespace Minerales;
#if PRUEBA
internal static class Prueba
{
    private static Horno H(int n) =>
        Minas.M.HornoDe((ushort)n);
    private static Puesta P(bool f) =>
    Puesta.Todas.Where(p => p != null && p.Funde == f).OrderBy(p => (p.transform.position - LocalPlayer.Transform.position).sqrMagnitude).FirstOrDefault();

    internal static bool Orden(string[] a)
    {
        var y = LocalPlayer.Transform;
        float F(int i, float d = 0) => a.Length > i ? Ordenes.F(a[i]) : d;
        int N(int i, int d = 0) => a.Length > i ? int.Parse(a[i]) : d;
        var m = Minas.M;
        switch (a[0])
        {
            case "obra":
                {
                    var g = Quaternion.Euler(0, y.eulerAngles.y, 0);
                    Ordenes.Dice(Ponedor.Poner(a[1] == "f" ? Obra.Fundidora : Obra.Yunque, y.position + g * new Vector3(F(3), 0, F(2)), y.eulerAngles.y + F(4, 180)));
                    return true;
                }
            case "vetas":
                {
                    var l = new List<Veta>();
                    m.Cerca(y.position.x, y.position.z, F(1, 120), l);
                    foreach (var v in l.OrderBy(v => (v.X - y.position.x) * (v.X - y.position.x) + (v.Z - y.position.z) * (v.Z - y.position.z)).Take(12))
                        Ordenes.Dice(FormattableString.Invariant($"{v.Celda} {v.De} forma {v.Forma} en {v.X:F1} {v.Z:F1} quedan {v.Quedan}, a {Math.Sqrt((v.X - y.position.x) * (v.X - y.position.x) + (v.Z - y.position.z) * (v.Z - y.position.z)):F0} m"));
                    Ordenes.Dice($"{l.Count} cerca, {Vetas.Hay.Count} puestas, semilla {m.Semilla}");
                    return true;
                }
            case "censo":
                {
                    var sw = System.Diagnostics.Stopwatch.StartNew();
                    var c = new Dictionary<Mineral, int>();
                    var ej = new Dictionary<Mineral, Veta>();
                    int n = 0;
                    for (int i = 0; i < 10000; i++)
                    {
                        var v = m.En(i);
                        if (v == null)
                            continue;
                        n++;
                        c[v.De] = c.GetValueOrDefault(v.De) + 1;
                        if (!ej.TryGetValue(v.De, out var o)
                        || (v.X - y.position.x) * (v.X - y.position.x) + (v.Z - y.position.z) * (v.Z - y.position.z) < (o.X - y.position.x) * (o.X - y.position.x) + (o.Z - y.position.z) * (o.Z - y.position.z))
                            ej[v.De] = v;
                    }
                    Ordenes.Dice($"{n} vetas en {sw.Elapsed.TotalMilliseconds:F0} ms: " + string.Join(", ", c.OrderBy(q => q.Key).Select(q => $"{q.Key} {q.Value}")));
                    foreach (var (k, v) in ej.OrderBy(q => q.Key)) Ordenes.Dice(FormattableString.Invariant($"{k} más cerca: {v.Celda} en {v.X:F1} {v.Z:F1}, alto {Vetas.Medir(v.X, v.Z).Alto:F0} pend {Vetas.Medir(v.X, v.Z).Pend:F0}"));
                    return true;
                }
            case "veta":
                {
                    var v = m.En(N(1));
                    var t = Terrain.activeTerrain;
                    float d = F(2, 2.6f);
                    var n = t.terrainData.GetInterpolatedNormal((v.X - t.transform.position.x) / t.terrainData.size.x, (v.Z - t.transform.position.z) / t.terrainData.size.z);
                    var baja = new Vector3(n.x, 0, n.z).normalized;
                    float px = v.X + baja.x * d, pz = v.Z + baja.z * d;
                    y.position = new Vector3(px, t.SampleHeight(new Vector3(px, 0, pz)) + t.transform.position.y + 1.3f, pz);
                    Mira(new Vector3(v.X, t.SampleHeight(new Vector3(v.X, 0, v.Z)) + t.transform.position.y + .35f, v.Z));
                    Ordenes.Dice($"junto a {v.De}, quedan {v.Quedan}");
                    return true;
                }
            case "mirav":
                {
                    var v = Vetas.Hay[N(1)];
                    Mira(v.Centro);
                    return true;
                }
            case "golpe":
                {
                    var v = Vetas.Mirada(3.1f);
                    if (v == null)
                    {
                        Ordenes.Dice("nada delante");
                        return true;
                    }
                    int antes = Cosas.Tengo(Motor.Item(v.V.De));
                    for (int i = 0; i < N(2, 1); i++)
                        Minas.Golpear(v, N(1), v.Centro);
                    Ordenes.Dice($"{v.V.De}: quedan {v.V.Quedan}, tenía {antes}, tengo {Cosas.Tengo(Motor.Item(v.V.De))}");
                    return true;
                }
            case "da": Cosas.Dar(N(1), N(2)); return true;
            case "letrero": Ordenes.Dice($"{ParaQue.Viendo} {ParaQue.Texto_}"); return true;
            case "quita":
                {
                    int n = 0;
                    var o = new Vector3(F(1), 0, F(2));
                    foreach (var p in Puesta.Todas.ToArray())
                    {
                        if (p == null)
                            continue;
                        var q = p.transform.position;
                        q.y = 0;
                        if ((q - o).magnitude > F(3, 1))
                            continue;
                        if (p.Funde
                        && m.HornoEn(p.transform.position.x, p.transform.position.y, p.transform.position.z) is { } h)
                            m.QuitarHorno(h);
                        UnityEngine.Object.Destroy(p.gameObject);
                        n++;
                    }
                    Ordenes.Dice($"quité {n}");
                    return true;
                }
            case "hornos":
                foreach (var h in m.Hornos)
                    Ordenes.Dice(FormattableString.Invariant($"{h.Num} en {h.X:F1} {h.Y:F1} {h.Z:F1} fuego {h.Fuego:F0} avance {h.Avance:F2} arde {h.Arde} crudo {string.Join(",", h.Crudo)} listo {string.Join(",", h.Listo)}"));
                return true;
            case "mete":
                Ventana.PMeter(H(N(1)), N(2), N(3));
                return true;
            case "saca":
                Ventana.PSacar(H(N(1)), N(2), N(3));
                return true;
            case "corre":
                for (float s = 0; s < F(1); s += .5f)
                    m.Fundir(.5f);
                return true;
            case "abre":
                {
                    var p = P(a[1] == "f");
                    y.position = p.transform.position + p.transform.forward * F(3, 2.2f) + Vector3.up * 1.25f;
                    Mira(p.transform.position + Vector3.up * .8f);
                    if (a.Length > 2)
                        Ventana.Hoja = N(2);
                    if (a.Length < 5)
                        Ventana.Abrir(p);
                    return true;
                }
            case "cierra":
                Ventana.Cerrar();
                return true;
            case "forja":
                Ordenes.Dice($"{Ventana.PForjar(N(1), Enum.Parse<Metal>(a[2], true))}");
                return true;
            case "regala":
                Forja.Forjar(N(1), Enum.Parse<Metal>(a[2], true));
                return true;
            case "umbral":
                foreach (var tc in UnityEngine.Object.FindObjectsOfType<Sons.Gameplay.TreeCutting.TreeCutManager>())
                    tc._breakThreshold = F(1);
                return true;
            case "sin":
                {
                    int id = N(1);
                    Forja.Mias.Remove(id);
                    Forja.Aplicar(id);
                    Forja.Repintar(0);
                    return true;
                }
            case "fabrica":
                Ordenes.Dice($"{Ventana.PFabricar(N(1))}");
                return true;
            case "armas":
                foreach (int id in Forja.Todas)
                {
                    var d = Sons.Items.Core.ItemDatabaseManager.ItemById(id).MeleeWeaponData;
                    Ordenes.Dice(FormattableString.Invariant($"{id} {Modelos.Nombre(id)} daño {d.Damage:F1} suelo {d.GroundSmashDamage:F1} carga {d.ChargeAttackDamage:F1} vel {d.SwingSpeed:F2} cansado {d.SwingSpeedTired:F2} {Forja.Lleva(id)}"));
                }
                return true;
            case "llevo":
                {
                    foreach (var c in y.root.GetComponentsInChildren<Sons.Weapon.HeldControllerBase>(false))
                    {
                        Ordenes.Dice($"{c.GetIl2CppType().FullName} item {c.GetItemId()} : {string.Join(" < ", Padres(c.GetIl2CppType()))}");
                        var g = c.TryCast<Sons.Weapon.GenericMeleeWeaponController>();
                        if (g != null)
                            Ordenes.Dice(FormattableString.Invariant($"   vel {g._currentSwingSpeed:F2} árbol cada {g._treeHitFrequency} máx {g._treeMaxSwingHits} tala ×{g.GetTreeCutDamageMultiplier():F2} puede {g._canChopTrees} datos {g._meleeWeaponData?.SwingSpeed:F2} {g._meleeWeaponData?.SwingSpeedTired:F2} animador {string.Join(",", y.root.GetComponentsInChildren<Animator>(false).SelectMany(q => q.parameters.Where(w => w.name.Contains("peed")
                            && w.type == AnimatorControllerParameterType.Float
                            && q.GetFloat(w.name) != 0).Select(w => w.name + "=" + q.GetFloat(w.name).ToString("F2"))).Take(12))}"));
                        foreach (var r in c.GetComponentsInChildren<Renderer>())
                            Ordenes.Dice($"   {r.name}: {string.Join(", ", r.sharedMaterials.Select(q => q == null ? "-" : q.name + (q.HasProperty("_GoldAmount") ? " [baño]" : "")))}");
                    }
                    return true;
                }
            case "mat":
                {
                    foreach (var c in y.root.GetComponentsInChildren<Sons.Weapon.HeldControllerBase>(false))
                        foreach (var r in c.GetComponentsInChildren<Renderer>())
                        {
                            var x = r.sharedMaterial;
                            if (x == null || !x.HasProperty("_GoldAmount"))
                                continue;
                            var sh = x.shader;
                            Ordenes.Dice($"{x.name}: {sh.name} palabras {string.Join(" ", x.shaderKeywords)}");
                            for (int i = 0; i < sh.GetPropertyCount(); i++)
                            {
                                var n = sh.GetPropertyName(i);
                                var t = sh.GetPropertyType(i);
                                Ordenes.Dice($"  {n} {t} " + (t == UnityEngine.Rendering.ShaderPropertyType.Texture ? x.GetTexture(n)?.name
                                : t is UnityEngine.Rendering.ShaderPropertyType.Color or UnityEngine.Rendering.ShaderPropertyType.Vector ? x.GetVector(n).ToString()
                                : x.GetFloat(n).ToString()));
                            }
                            return true;
                        }
                    return true;
                }
            case "pon":
                {
                    foreach (var c in y.root.GetComponentsInChildren<Sons.Weapon.HeldControllerBase>(false))
                        foreach (var r in c.GetComponentsInChildren<Renderer>())
                            foreach (var x in r.sharedMaterials)
                                if (x != null && x.HasProperty("_GoldAmount"))
                                {
                                    if (a.Length > 4)
                                        x.SetColor(a[1], new Color(F(2), F(3), F(4)));
                                    else
                                        x.SetFloat(a[1], F(2));
                                }
                    return true;
                }
            case "manta":
                {
                    var ra = y.Find("InventorySystem");
                    foreach (var g in ra.GetComponentsInChildren<Sons.Inventory.InventoryLayoutItemGroup>(true))
                        if (g._itemId >= Motor.Carbon && g._itemId <= Motor.Oro)
                        {
                            Ordenes.Dice($"{g._itemId} {g.name} en {g.transform.localPosition:F2} visible {g.gameObject.activeInHierarchy} puestos {g._layoutItems.Count} padre {g.transform.parent.name}");
                            foreach (var it in g._layoutItems)
                            {
                                Ordenes.Dice($"   {it.name} activo {it.gameObject.activeSelf}: " + string.Join(", ", it.GetComponentsInChildren<Transform>(true).Select(t => t.name + (t.gameObject.activeSelf ? "" : "(no)") + (t.GetComponent<MeshRenderer>() is MeshRenderer r
                                ? $"[{r.enabled} {r.GetComponent<MeshFilter>()?.sharedMesh?.name} {r.sharedMaterial?.name} {r.bounds.size:F2}]"
                                : "") + (t.GetComponent<VistaCosa>() != null ? "[vista]" : ""))));
                                break;
                            }
                        }
                    return true;
                }
            case "capas":
                {
                    for (int i = 0; i < 32; i++)
                        if (LayerMask.LayerToName(i) != "")
                            Ordenes.Dice($"{i} {LayerMask.LayerToName(i)}");
                    return true;
                }
            case "dia":
                Ordenes.Dice($"día {m.Dia}");
                if (a.Length > 1)
                    m.Amanece(m.Dia + N(1));
                return true;
            case "copia":
                {
                    var b = m.Bytes(true);
                    var o = new Motor { Medir = Vetas.Medir };
                    o.Leer(b);
                    Ordenes.Dice($"{b.Length} B, igual {o.Bytes(true).SequenceEqual(b)}");
                    return true;
                }
            case "arbol":
                {
                    var l = new Dictionary<IntPtr, Collider>();
                    foreach (var c in Physics.OverlapSphere(y.position, 45f))
                        if (c.bounds.size.y > 3f && c.bounds.size.x < 2.5f)
                            l[c.transform.Pointer] = c;
                    var o = l.Values.OrderBy(q => (q.transform.position - y.position).sqrMagnitude).ToList();
                    foreach (var c in o.Take(6))
                        Ordenes.Dice(FormattableString.Invariant($"{c.name} [{c.tag} capa {c.gameObject.layer}] < {c.transform.parent?.name} en {c.transform.position.x:F1} {c.transform.position.y:F1} {c.transform.position.z:F1} radio {c.bounds.extents.x:F2} alto {c.bounds.size.y:F1}"));
                    if (a.Length > 1 && o.Count > N(3))
                    {
                        var c = o[N(3)];
                        var q = c.transform.position;
                        var d = (y.position - q);
                        d.y = 0;
                        d = d.normalized;
                        var p = q + d * F(1);
                        y.position = new Vector3(p.x, Terrain.activeTerrain.SampleHeight(p) + Terrain.activeTerrain.transform.position.y + 1.3f, p.z);
                        Mira(q + Vector3.up * F(2, 1f));
                    }
                    return true;
                }
            case "tocones":
                foreach (var tc in UnityEngine.Object.FindObjectsOfType<Sons.Gameplay.TreeCutting.TreeCutManager>())
                {
                    var gr = tc.GetGrid();
                    Ordenes.Dice(FormattableString.Invariant($"árbol en {tc.transform.position.x:F1} {tc.transform.position.z:F1} umbral {tc._breakThreshold} roto {tc._broken} máx {tc._maxSwingHits} último {tc._lastHitSourceMaxSwingHits} cada {tc._lastHitSourceFrequency} quitado {gr?._removedPercent:F1} %"));
                }
                return true;
            case "tarda":
                {
                    var sw = System.Diagnostics.Stopwatch.StartNew();
                    for (int i = 0; i < 100; i++)
                    {
                        Vetas.Mirada(4f);
                    }
                    double p1 = sw.Elapsed.TotalMilliseconds / 100;
                    sw.Restart();
                    for (int i = 0; i < 200; i++)
                        Minas.Paso();
                    Ordenes.Dice($"mirada {p1:F4} ms, paso {sw.Elapsed.TotalMilliseconds / 200:F4} ms, vetas {Vetas.Hay.Count}");
                    return true;
                }
            case "salva":
                if (BoltNetwork.isRunning)
                    return true;
                Sons.Save.SaveGameManager.Save(Sons.Save.SaveGameManager.GetSaveFolderForId(Sons.Save.SaveGameType.SinglePlayer, 999000001), "PRUEBA ALCE", false);
                Ordenes.Dice("guardado en el mundo de prueba");
                return true;
            case "sim":
                Simular();
                return true;
            case "tono":
                Forja.Metalico = F(1);
                Forja.Pulido = F(2);
                Forja.RepintarTodo();
                return true;
        }
        return false;
    }

    private static IEnumerable<string> Padres(Il2CppSystem.Type t)
    {
        while (t != null && t.Name != "MonoBehaviour")
        {
            yield return t.Name;
            t = t.BaseType;
        }
    }

    private static void Mira(Vector3 p) =>
        LocalPlayer.SetLookRotation(Quaternion.LookRotation(p - (LocalPlayer.Transform.position + Vector3.up * .78f)));

    /// <summary>Siete invitados de mentira con una conexión malísima: pican, funden y se cuentan las armas; al final todos deben ver lo mismo.</summary>
    private static void Simular()
    {
        var az = new System.Random(4);
        double t = 0;
        int van = 0, caen = 0, mayor = 0, ok = 0, ped = 0, oyen = 0, suce = 0;
        long bytes = 0;
        bool Cae()
        {
            van++;
            bool x = az.NextDouble() < .15;
            if (x)
                caen++;
            return x;
        }
        var real = new Motor { Medir = Vetas.Medir };
        real.Leer(Minas.M.Bytes(true));
        bool su = true;
        real.Cambio = () => su = true;
        for (int i = 0; i < 3; i++)
            real.PonerHorno(5000 + i * 3, 0, 0);
        var vs = new List<Veta>();
        real.Cerca(LocalPlayer.Transform.position.x, LocalPlayer.Transform.position.z, 300, vs);
        var cola = new Queue<(bool Sube, uint C, byte[] B)>();
        var ecos = new Dictionary<uint, Eco>();
        var ms = new Dictionary<uint, Motor>();
        Mando ma = null;
        long dados = 0, llegados = 0;
        ma = new Mando(Minas.Protocolo, (c, b) =>
        {
            mayor = Math.Max(mayor, b.Length);
            bytes += b.Length;
            if (!Cae())
                cola.Enqueue((false, c, b));
        })
        {
            AlPedir = (c, b) =>
            {
                switch (b[0])
                {
                    case 1:
                        {
                            int s = real.Golpe(c, BitConverter.ToUInt16(b, 1), 663, Metal.Diamante, out var de);
                            if (s > 0)
                                dados += s;
                            if (s != -2)
                            {
                                suce++;
                                ma.Contar(new byte[] { 1 });
                            }
                            return new[] { (byte)(sbyte)s, (byte)de };
                        }
                    case 2:
                        return BitConverter.GetBytes(real.Meter(real.Hornos[b[1]], BitConverter.ToUInt16(b, 2), b[4]));
                    default:
                        real.Armas[c] = new() { [431] = b[1] };
                        su = true;
                        return new byte[] { 1 };
                }
            }
        };
        for (uint i = 1; i <= 7; i++)
        {
            uint c = i;
            ms[c] = new Motor { Medir = Vetas.Medir, Yo = c };
            ecos[c] = new Eco(Minas.Protocolo, b =>
            {
                if (!Cae())
                    cola.Enqueue((true, c, b));
            })
            { AlCambiar = b => ms[c].Leer(b), AlSuceder = _ => oyen++ };
        }
        for (int k = 0; k < 1500; k++)
        {
            t += .1;
            if (k is > 60 and < 1300)
            {
                real.Fundir(.1f);
                if (k % 9 == 0)
                {
                    uint c = (uint)az.Next(1, 8);
                    ped++;
                    byte[] b;
                    switch (az.Next(3))
                    {
                        case 0 when vs.Count > 0:
                            {
                                var v = vs[az.Next(Math.Min(12, vs.Count))];
                                b = new byte[] { 1, (byte)v.Celda, (byte)(v.Celda >> 8) };
                                ecos[c].Pedir(b, t, r =>
                                {
                                    if (r != null)
                                    {
                                        ok++;
                                        if ((sbyte)r[0] > 0)
                                            llegados += (sbyte)r[0];
                                    }
                                });
                                break;
                            }
                        case 1:
                            {
                                int id = az.Next(2) == 0 ? Motor.HierroCrudo : Motor.Carbon;
                                b = new byte[] { 2, (byte)az.Next(3), (byte)id, (byte)(id >> 8), (byte)az.Next(1, 9) };
                                ecos[c].Pedir(b, t, r =>
                                {
                                    if (r != null)
                                        ok++;
                                });
                                break;
                            }
                        default:
                            ecos[c].Pedir(new byte[] { 3, (byte)az.Next(1, 6) }, t, r =>
                            {
                                if (r != null)
                                    ok++;
                            });
                            break;
                    }
                }
            }
            if (k == 1301)
                su = true;
            if (su)
            {
                su = false;
                ma.Publicar(real.Bytes(false));
            }
            ma.Paso(t);
            foreach (var e in ecos.Values)
                e.Paso(t);
            while (cola.Count > 0)
            {
                var (s, c, b) = cola.Dequeue();
                if (s)
                    ma.Llego(c, b, t);
                else
                    ecos[c].Llego(b);
            }
        }
        foreach (var m in ms.Values.Take(1))
        {
            Ordenes.Dice("real " + Convert.ToHexString(real.Bytes(false)));
            Ordenes.Dice("uno  " + Convert.ToHexString(m.Bytes(false)));
        }
        int ig = ms.Values.Count(m => m.Bytes(false).SequenceEqual(real.Bytes(false))
        && vs.All(v => m.En(v.Celda)?.Quedan == real.QuedanA(m.Yo, v.Celda)));
        Ordenes.Dice($"7 invitados: {ig} iguales; {van} paquetes, {caen} perdidos, el mayor {mayor} B; pedidos {ped} contestados {ok}; sucesos {oyen} de {suce * 7}; minerales dados {dados}, llegaron {llegados}; {bytes / 150 / 7} B/s por invitado");
    }
}
#endif
