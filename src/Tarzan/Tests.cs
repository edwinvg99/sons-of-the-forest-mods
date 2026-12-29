// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
#if PRUEBA
using System;
using System.Collections.Generic;
using System.Linq;
using Comun;
using Sons.Gameplay.TreeCutting;
using TheForest.Utils;
using UnityEngine;
namespace Tarzan;

internal static partial class Prueba
{
    private static string Camino(Transform t)
    {
        string s = t.name;
        for (int i = 0; i < 4 && t.parent != null; i++)
        {
            t = t.parent;
            s = t.name + "/" + s;
        }
        return s;
    }

    internal static bool Orden(string[] a)
    {
        var y = LocalPlayer.Transform;
        switch (a[0])
        {
            case "tecla":
                Mono.Tecla();
                return true;
            case "vel":
                {
                    var v = LocalPlayer.Rigidbody.velocity;
                    v.y = 0;
                    Ordenes.Dice($"vel {v.magnitude:F2} corriendo {LocalPlayer.FpCharacter._isRunning} base {LocalPlayer.FpCharacter._runSpeed:F2} camina {LocalPlayer.FpCharacter._walkSpeed:F2} estado {Mono.E} manos {LocalPlayer.Inventory.RightHandItem?._itemID}");
                    return true;
                }
            case "pon":
                {
                    var e = Config.Category.GetEntry(a[1]);
                    if (e is RedLoader.ConfigEntry<bool> b)
                        b.Value = a[2] == "si";
                    else if (e is RedLoader.ConfigEntry<float> f)
                        f.Value = Ordenes.F(a[2]);
                    return true;
                }
            case "eje":
                Mono.Usa = true;
                Mono.Eje = new Vector2(Ordenes.F(a[1]), Ordenes.F(a[2]));
                Mono.Corre = a.Length > 3;
                return true;
            case "manos":
                Mono.Usa = false;
                return true;
            case "brinca":
                Mono.Usa = true;
                Mono.Brinca = true;
                return true;
            case "estado":
                Ordenes.Dice($"{Mono.E} h {Mono.H:F1} de {Mono.A?.Tope:F1} {Mono.A?.T?.name} ang {Mono.Ang * 57.3f:F0} meta {Mono.Meta?.T?.name} a {(Mono.Meta != null ? (Mono.Meta.Pie - y.position).magnitude : 0):F0} m h {Mono.HMeta:F1} | cerca {Arbol.Cerca.Count} especies {Especie.Cuantas} saltos {Mono.Saltos} largo {Mono.MasLejos:F1} racha {Mono.Racha} | {y.position} mira {y.eulerAngles.y:F0} energía {LocalPlayer.Vitals.GetStamina():F0} vida {LocalPlayer.Vitals.GetHealth():F0} {Mono.Porque}");
                return true;
            case "apunta":
                {
                    Arbol m = null;
                    float d = 1e9f;
                    foreach (var t in Arbol.Cerca)
                    {
                        float x = (t.Pie - y.position).magnitude;
                        if (t != Mono.A && x > Ordenes.F(a[1]) && x < d)
                        {
                            d = x;
                            m = t;
                        }
                    }
                    if (m == null)
                    {
                        Ordenes.Dice("ninguno");
                        return true;
                    }
                    var v = m.Centro(Mathf.Clamp(y.position.y - m.Pie.y + (a.Length > 2 ? Ordenes.F(a[2]) : 0) + 1.5f, 1, m.Tope), out _) - LocalPlayer.MainCamTr.position;
                    LocalPlayer.SetLookRotation(Quaternion.LookRotation(v));
                    return true;
                }
            case "huesitos": Ordenes.Dice(Postura.Huesos(LocalPlayer.Animator.transform)); return true;
            case "mats":
                foreach (var r in Mono.A.T.GetComponentsInChildren<Renderer>(true))
                    Ordenes.Dice($"{r.name} {r.enabled} {r.GetIl2CppType().Name} " + string.Join(", ", r.sharedMaterials.Select(m => m == null ? "-" : m.name + "<" + m.shader.name + ">")));
                foreach (var m in Mono.A.T.GetComponentsInChildren<Renderer>(true).SelectMany(r => r.sharedMaterials).Distinct().Take(6))
                {
                    string s = m.name + ": ";
                    for (int i = 0; i < m.shader.GetPropertyCount(); i++)
                        s += m.shader.GetPropertyName(i) + " ";
                    Ordenes.Dice(s);
                }
                return true;
            case "fuera":
                if (a.Length < 4)
                    Cuerpo.Fuera = null;
                else
                    Cuerpo.Fuera = new Vector4(Ordenes.F(a[1]), Ordenes.F(a[2]), Ordenes.F(a[3]), a.Length > 4 ? Ordenes.F(a[4]) : 1.1f);
                return true;
            case "congela": Mono.Congela = Ordenes.F(a[1]); return true;
            case "red": Ordenes.Dice(Red.Resumen); return true;
            case "modo":
                if (Mono.E != Estado.Fuera) Mono.Salir();
                if (a[1] == "si") Mono.Entrar();
                return true;
            case "arboles":
                foreach (var t in Arbol.Cerca)
                {
                    var v = t.Pie - y.position;
                    float dy = v.y;
                    v.y = 0;
                    float h = Mathf.Clamp(-dy, .3f, t.Tope - 1.2f), g = Mono.Lado(t, h + 1, y.position);
                    Mono.Porque = null;
                    bool ok = Mono.Despejado(y.position, Mono.Puesto(t, h, g));
                    Ordenes.Dice($"{t.T.name} a {v.magnitude:F1} m rumbo {Mathf.Atan2(v.x, v.z) * 57.3f:F0} base {dy:F1} tope {t.Tope:F0} despejado {ok} {Mono.Porque}");
                }
                {
                    foreach (var c in Physics.OverlapSphere(y.position + Vector3.down * 4, 25, LayerMask.GetMask("BasicTrigger"), QueryTriggerInteraction.Collide))
                        if (c.CompareTag("Tree") && Especie.De(c) == null)
                            Ordenes.Dice($"sin medidas: {c.name} a {(c.transform.position - y.position).magnitude:F0}");
                }
                return true;
            case "tubos":
                {
                    var ya = new HashSet<string>();
                    foreach (var c in Physics.OverlapSphere(y.position + Vector3.down * 4, 60, LayerMask.GetMask("BasicTrigger"), QueryTriggerInteraction.Collide))
                    {
                        if (!c.CompareTag("Tree"))
                            continue;
                        var n = c.name[..c.name.IndexOf("LOD")];
                        if (!ya.Add(n))
                            continue;
                        string s = n + " esc " + c.transform.lossyScale.x.ToString("F2") + ": ";
                        foreach (var k in c.GetComponentsInChildren<CapsuleCollider>(true))
                            s += $"{k.name}/{LayerMask.LayerToName(k.gameObject.layer)} r {k.radius:F2} alto {k.height:F1} centro {c.transform.InverseTransformPoint(k.transform.TransformPoint(k.center)):F2} | ";
                        foreach (var r in c.GetComponentsInChildren<MeshRenderer>(true))
                        {
                            s += $"malla {r.name} alto {r.localBounds.max.y:F1} ";
                            break;
                        }
                        var e = Especie.De(c.name);
                        if (e != null)
                            for (int i = 0; i < e.Anillo.Count; i += 4)
                                s += $"{i * .5f:F0}m:{e.Anillo[i].y:F2} ";
                        Ordenes.Dice(s);
                    }
                    return true;
                }
            case "otro":
                Cuerpo.ComoOtro = a[1] == "si";
                return true;
            case "tala":
                Mono.A.T.InstantCutForceFall(new Vector3(1, 0, 0));
                return true;
            case "sonidos":
                foreach (var x in Sonido.Sonaron) Ordenes.Dice($"{x.Key} {x.Value}");
                return true;
            case "vacia":
                LocalPlayer.Inventory.HeldOnlyItemController.TryCast<TheForest.Items.Special.HeldOnlyItemController>().DropAll();
                return true;
            case "rama":
                {
                    foreach (var r in Mono.A.T.GetComponentsInChildren<Renderer>(true))
                    {
                        var l = r.sharedMaterials;
                        for (int i = 0; i < l.Length; i++)
                        {
                            if (l[i] == null || !l[i].HasProperty(a[1]))
                                continue;
                            var b = new MaterialPropertyBlock();
                            if (a.Length > 2)
                            {
                                b.SetFloat(a[1], Ordenes.F(a[2]));
                                r.SetPropertyBlock(b, i);
                            }
                            else
                                r.SetPropertyBlock(null, i);
                            Ordenes.Dice($"{r.name} {i} {l[i].name} {a[1]} era {l[i].GetFloat(a[1])}");
                        }
                    }
                    return true;
                }
            case "teclas":
                Accesos.MirarJuego();
                foreach (var k in new[] { KeyCode.T, KeyCode.Z, KeyCode.X, KeyCode.V, KeyCode.P, KeyCode.G, KeyCode.CapsLock, KeyCode.LeftAlt, KeyCode.H, KeyCode.N, KeyCode.Mouse3, KeyCode.Mouse4, KeyCode.F6, KeyCode.F7, KeyCode.F9, KeyCode.Semicolon, KeyCode.Comma, KeyCode.Period })
                    Ordenes.Dice($"{k}: {Accesos.DelJuego(k) ?? "libre"}");
                return true;
            case "cuerpo":
                {
                    var c = LocalPlayer.MainCamTr;
                    var f = LocalPlayer.FpCharacter;
                    Ordenes.Dice($"cam {c.position - y.position} padre {c.parent.name}/{c.parent.parent?.name} corre {f._runSpeed} camina {f._walkSpeed} mult {f.RunSpeedMultiplier} manos {LocalPlayer.Inventory.RightHandItem?._itemID} {LocalPlayer.Inventory.LeftHandItem?._itemID}");
                    return true;
                }
            case "capas":
                {
                    var c = new SortedDictionary<string, int>();
                    foreach (var g in Physics.OverlapSphere(y.position, Ordenes.F(a[1]), ~0, QueryTriggerInteraction.Collide))
                    {
                        string k = $"{LayerMask.LayerToName(g.gameObject.layer)}|{g.tag}|{g.GetIl2CppType().Name}|{g.isTrigger}";
                        c.TryGetValue(k, out int n);
                        c[k] = n + 1;
                    }
                    foreach (var k in c)
                        Ordenes.Dice($"{k.Value} {k.Key}");
                    return true;
                }
            case "troncos":
                {
                    var sw = System.Diagnostics.Stopwatch.StartNew();
                    var l = UnityEngine.Object.FindObjectsOfType<TreeSwapper>();
                    Ordenes.Dice($"{l.Length} TreeSwapper {sw.Elapsed.TotalMilliseconds:F1} ms");
                    foreach (var t in l.OrderBy(t => (t.transform.position - y.position).sqrMagnitude).Take(int.Parse(a[1])))
                    {
                        Ordenes.Dice($"{Camino(t.transform)} d {(t.transform.position - y.position).magnitude:F1} esc {t.transform.lossyScale.x:F2} rot {t.transform.eulerAngles}");
                        foreach (var c in t.GetComponentsInChildren<Collider>(true))
                            Ordenes.Dice($"   {c.name} {c.GetIl2CppType().Name} {LayerMask.LayerToName(c.gameObject.layer)} tag {c.tag} activo {c.enabled && c.gameObject.activeInHierarchy} disp {c.isTrigger} min {(c.bounds.min - t.transform.position).ToString("F1")} max {(c.bounds.max - t.transform.position).ToString("F1")}");
                        foreach (var m in t.GetComponentsInChildren<MonoBehaviour>(true).Take(9))
                            Ordenes.Dice("   comp " + m.name + " " + m.GetIl2CppType().Name);
                    }
                    return true;
                }
            case "tipos":
                {
                    var c = new SortedDictionary<string, (int N, float D, float C, float E0, float E1, float R)>();
                    foreach (var t in UnityEngine.Object.FindObjectsOfType<TreeSwapper>())
                    {
                        string k = t.name.Split('(')[0];
                        float d = (t.transform.position - y.position).magnitude, e = t.transform.lossyScale.x;
                        if (!c.TryGetValue(k, out var v))
                            v = (0, 0, 1e9f, 9, 0, 0);
                        c[k] = (v.N + 1, Mathf.Max(v.D, d), Mathf.Min(v.C, d), Mathf.Min(v.E0, e), Mathf.Max(v.E1, e), Mathf.Max(v.R, Vector3.Angle(Vector3.up, t.transform.up)));
                    }
                    foreach (var v in c)
                        Ordenes.Dice($"{v.Key} n {v.Value.N} de {v.Value.C:F0} a {v.Value.D:F0} m, escala {v.Value.E0:F2}-{v.Value.E1:F2} inclina {v.Value.R:F1}");
                    return true;
                }
            case "mapa":
                System.IO.File.WriteAllLines(System.IO.Path.Combine(Application.dataPath, "..", "UserData", "mapa_arboles.txt"), UnityEngine.Object.FindObjectsOfType<TreeSwapper>().Select(t => FormattableString.Invariant($"{t.name.Split('(')[0]};{t.transform.position.x:F2};{t.transform.position.y:F2};{t.transform.position.z:F2};{t.transform.lossyScale.x:F2}")));
                return true;
            case "anillos":
                foreach (var d in Resources.FindObjectsOfTypeAll<Sons.Ai.Vail.StimuliTypes.TreeStimuliData>())
                {
                    string s = d.name.Replace("StimuliData", "") + " anillos " + d._treeRings.Count + ": ";
                    for (float h = 0; h < 45; h += 2)
                    {
                        d.SnapPositionToTreeRing(new Vector3(5, h, 0), Vector3.zero, 1, Quaternion.identity, 0, out var q, out var g, out bool top);
                        s += $"{h:F0}:{new Vector2(q.x, q.z).magnitude:F2}({q.x:F2},{q.z:F2}){(top ? "^" : "")} ";
                        if (top)
                            break;
                    }
                    Ordenes.Dice(s);
                }
                return true;
            case "rayo":
                {
                    var c = LocalPlayer.MainCamTr;
                    foreach (var h in Physics.RaycastAll(c.position, c.forward, Ordenes.F(a[1]), ~0, QueryTriggerInteraction.Collide).OrderBy(h => h.distance))
                        Ordenes.Dice($"{h.distance:F1} {Camino(h.collider.transform)} {LayerMask.LayerToName(h.collider.gameObject.layer)} {h.collider.tag} {h.collider.isTrigger}");
                    return true;
                }
            case "huesos":
                {
                    void B(Transform t, int n)
                    {
                        Ordenes.Dice(new string(' ', n) + t.name + " " + t.localPosition.ToString("F2"));
                        if (n < int.Parse(a[1]))
                            for (int i = 0; i < t.childCount; i++)
                                B(t.GetChild(i), n + 1);
                    }
                    B(LocalPlayer.Animator.transform, 0);
                    return true;
                }
        }
        return false;
    }
}
#endif
