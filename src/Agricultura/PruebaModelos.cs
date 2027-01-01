// SOLO PARA PRUEBAS (-p:Prueba=si). Qué modelos trae el juego y cómo son.
#if PRUEBA
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Sons.Items.Core;
using TheForest.Utils;
using UnityEngine;
namespace Agricultura;

internal static partial class Prueba
{
    private static RenderTexture _rt;
    private static readonly List<GameObject> _vitrina = new();

    private static string Camino(Transform t)
    {
        string r = t.name;
        for (int i = 0; i < 5 && t.parent != null; i++)
        {
            t = t.parent;
            r = t.name + "/" + r;
        }
        return r;
    }

    private static void Fila(int i, int n, float paso, out Vector3 p, out Quaternion q)
    {
        var c = LocalPlayer.Transform;
        var f = c.forward;
        f.y = 0;
        f.Normalize();
        var d = Vector3.Cross(Vector3.up, f);
        p = c.position + f * 1.35f + d * ((i - (n - 1) / 2f) * paso) + Vector3.up * .55f;
        q = Quaternion.LookRotation(-f);
    }

    private static bool Modelos(string[] a)
    {
        switch (a[0])
        {
            case "objetosjuego":
                {
                    var l = new List<string>();
                    foreach (var d in Resources.FindObjectsOfTypeAll<ItemData>())
                        l.Add($"{d._id};{d.name};{d._type};{d._maxAmount};{d._consumeAnimationType};{d._pickupPrefab?.name};{d._heldPrefab?.name};{d._uiData?._title}");
                    File.WriteAllLines(U("objetosjuego.txt"), l.OrderBy(x => int.Parse(x.Split(';')[0])));
                    Dice($"objetos {l.Count}");
                    return true;
                }
            case "modelosjuego":
                {
                    var h = new Dictionary<string, (Vector3 T, int V, string M, string C, int N)>();
                    foreach (var r in Resources.FindObjectsOfTypeAll<MeshRenderer>())
                    {
                        var f = r.GetComponent<MeshFilter>();
                        var m = f == null ? null : f.sharedMesh;
                        if (m == null || m.name.StartsWith("Combined"))
                            continue;
                        var k = m.name;
                        if (h.TryGetValue(k, out var x))
                        {
                            h[k] = (x.T, x.V, x.M, x.C, x.N + 1);
                            continue;
                        }
                        var e = r.transform.lossyScale;
                        h[k] = (Vector3.Scale(m.bounds.size, e), m.vertexCount, r.sharedMaterial?.name, Camino(r.transform), 1);
                    }
                    string z = a.Length > 1 ? a[1] : "a";
                    File.WriteAllLines(U($"mallas_{z}.txt"), h.OrderBy(x => x.Key).Select(x => $"{x.Key};{x.Value.T.x:F2};{x.Value.T.y:F2};{x.Value.T.z:F2};{x.Value.V};{x.Value.N};{x.Value.M};{x.Value.C}"));
                    Dice($"mallas {h.Count}");
                    return true;
                }
            case "latas": Dice(Latas.Estado + " | " + Latas.Letrero()); return true;
            case "latear":
                Latas.Guardar();
                Dice(Latas.Estado);
                return true;
            case "latacal":
                Latas.CorreP = new Vector3(F(a[1]), F(a[2]), F(a[3]));
                Latas.CorreE = F(a[4]);
                return true;
            case "cucal":
                Latas.CuGiro = new Vector3(F(a[1]), F(a[2]), F(a[3]));
                Latas.CuCorre = new Vector3(F(a[4]), F(a[5]), F(a[6]));
                Latas.CuE = F(a[7]);
                return true;
            case "sirve":
                Fogon.Todos[0].Fuegos[0]._cookingSystem.CookingSurface.GetCookingPot.OnRecipeNodeInteraction();
                return true;
            case "repisa":      // repisa <z> <paso> <ids...>: latas de verdad en fila sobre el mesón del fogón
                {
                    Modelos(new[] { "vitrinafuera" });
                    var fo = Fogon.Todos[0].transform;
                    int n = a.Length - 3;
                    for (int i = 0; i < n; i++)
                    {
                        var d = ItemDatabaseManager.ItemById(int.Parse(a[i + 3]));
                        var p = fo.TransformPoint(new Vector3((i - (n - 1) / 2f) * F(a[2]), 1.3f, F(a[1])));
                        var g = UnityEngine.Object.Instantiate(d._pickupPrefab.gameObject, p, fo.rotation * Quaternion.Euler(0, 0, 0));
                        foreach (var b in g.GetComponentsInChildren<Rigidbody>(true))
                            b.isKinematic = true;
                        g.SetActive(true);
                        foreach (var b in g.GetComponentsInChildren<MonoBehaviour>(true))
                            if (b.GetIl2CppType().Name.Contains("LinkUi"))
                                b.enabled = false;
                        _vitrina.Add(g);
                    }
                    return true;
                }
            case "repisabaja":      // las apoya: y del mesón, giro
                foreach (var g in _vitrina)
                {
                    g.transform.rotation = Fogon.Todos[0].transform.rotation * Quaternion.Euler(F(a[2]), F(a[3]), F(a[4]));
                    MeshRenderer r = null;
                    foreach (var x in g.GetComponentsInChildren<MeshRenderer>())
                        if (x.enabled)
                        {
                            r = x;
                            break;
                        }
                    if (r == null)
                    {
                        Dice("sin pieza visible");
                        continue;
                    }
                    var p = g.transform.position;
                    p.y += Fogon.Todos[0].transform.TransformPoint(new Vector3(0, F(a[1]), 0)).y - r.bounds.min.y;
                    g.transform.position = p;
                    Dice($"{g.name} {r.bounds.size.ToString("F2")}");
                }
                return true;
            case "idioma": Comun.Idioma.Forzar(a[1]); return true;
            case "limpia1":
                {
                    var c = LocalPlayer.MainCam;
                    _rt = new RenderTexture(3840, 2160, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                    c.targetTexture = _rt;
                    return true;
                }
            case "limpia2":
                {
                    var c = LocalPlayer.MainCam;
                    var ant = RenderTexture.active;
                    RenderTexture.active = _rt;
                    var t = new Texture2D(3840, 2160, TextureFormat.RGB24, false);
                    t.ReadPixels(new Rect(0, 0, 3840, 2160), 0, 0);
                    RenderTexture.active = ant;
                    c.targetTexture = null;
                    File.WriteAllBytes(U(a[1]), ImageConversion.EncodeToPNG(t));
                    return true;
                }
            case "latadar":
                foreach (var x in Latas.Todas)
                    if (a.Length < 2 || x.Clave.ToLower() == a[1])
                        LocalPlayer.Inventory.AddItem(x.Id, a.Length > 2 ? int.Parse(a[2]) : 1);
                return true;
            case "heldarbol":
                {
                    var d = ItemDatabaseManager.ItemById(int.Parse(a[1]));
                    void R(Transform t, int n)
                    {
                        string c = "";
                        foreach (var x in t.GetComponents<Component>())
                            if (x != null && x.GetIl2CppType().Name is var q && q != "Transform")
                                c += q + " ";
                        Dice($"{new string('.', n)}{t.name} {t.localPosition.ToString("F3")} {t.localEulerAngles.ToString("F0")} e{t.localScale.x:F2}: {c}");
                        for (int i = 0; i < t.childCount; i++)
                            R(t.GetChild(i), n + 1);
                    }
                    R(a.Length > 2 ? d._pickupPrefab : d._heldPrefab, 0);
                    return true;
                }
            case "enmanomallas":
                foreach (var r in LocalPlayer.Transform.root.GetComponentsInChildren<Renderer>())
                {
                    if (!r.enabled)
                        continue;
                    var mm = r.GetComponent<MeshFilter>()?.sharedMesh ?? r.TryCast<SkinnedMeshRenderer>()?.sharedMesh;
                    if ((r.transform.position - LocalPlayer.MainCamTr.position).sqrMagnitude < 1f)
                        Dice($"{Camino(r.transform)} malla {mm?.name} mat {r.sharedMaterial?.name}");
                }
                return true;
            case "vitrinafuera":
                foreach (var g in _vitrina)
                    if (g != null)
                        UnityEngine.Object.Destroy(g);
                _vitrina.Clear();
                return true;
            case "vitrina":     // vitrina <paso> <id de objeto o nombre de malla>...
                {
                    Modelos(new[] { "vitrinafuera" });
                    int n = a.Length - 2;
                    MeshRenderer[] todos = null;
                    for (int i = 0; i < n; i++)
                    {
                        Fila(i, n, F(a[1]), out var p, out var q);
                        var s = a[i + 2];
                        GameObject g = null;
                        if (int.TryParse(s, out int id))
                        {
                            var d = ItemDatabaseManager.ItemById(id);
                            if (d?._pickupPrefab == null)
                            {
                                Dice("sin pieza " + s);
                                continue;
                            }
                            g = UnityEngine.Object.Instantiate(d._pickupPrefab.gameObject, p, q);
                            g.SetActive(true);
                            foreach (var b in g.GetComponentsInChildren<Rigidbody>(true))
                                b.isKinematic = true;
                        }
                        else
                        {
                            todos ??= Resources.FindObjectsOfTypeAll<MeshRenderer>().ToArray();
                            var r = todos.FirstOrDefault(x => x.GetComponent<MeshFilter>()?.sharedMesh?.name == s);
                            if (r == null)
                            {
                                Dice("no está " + s);
                                continue;
                            }
                            g = new GameObject("v_" + s);
                            g.AddComponent<MeshFilter>().sharedMesh = r.GetComponent<MeshFilter>().sharedMesh;
                            g.AddComponent<MeshRenderer>().sharedMaterials = r.sharedMaterials;
                            g.transform.SetPositionAndRotation(p, q);
                            g.transform.localScale = r.transform.lossyScale;
                        }
                        g.name = "v_" + s;
                        _vitrina.Add(g);
                    }
                    Dice($"vitrina {_vitrina.Count} de {n}");
                    return true;
                }
            case "vitrinadice":
                foreach (var g in _vitrina)
                    if (g != null)
                        foreach (var r in g.GetComponentsInChildren<Renderer>(true))
                        {
                            var m = r.GetComponent<MeshFilter>()?.sharedMesh;
                            string mts = "";
                            foreach (var x in r.sharedMaterials)
                                if (x != null)
                                    mts += x.name + "=" + x.shader.name + ",";
                            Dice($"{g.name}/{r.name} prendido {r.enabled && r.gameObject.activeInHierarchy} malla {m?.name} v {m?.vertexCount} legible {m?.isReadable} tam {m?.bounds.size.ToString("F3")} centro {m?.bounds.center.ToString("F3")} e {r.transform.lossyScale.x:F2} giro {r.transform.eulerAngles.ToString("F0")} mat {mts}");
                        }
                return true;
            case "empaque":     // empaque <n en la vitrina>: saca las texturas y las caras con su UV
                {
                    var g = _vitrina[int.Parse(a[1])];
                    var r = g.GetComponentsInChildren<MeshRenderer>().First(x => x.enabled && x.GetComponent<MeshFilter>()?.sharedMesh != null);
                    var m = r.GetComponent<MeshFilter>().sharedMesh;
                    int k = 0;
                    foreach (var mt in r.sharedMaterials)
                    {
                        foreach (var pn in mt.GetTexturePropertyNames())
                        {
                            var t = mt.GetTexture(pn);
                            if (t == null || t.TryCast<Texture2D>() == null)
                                continue;
                            Dice($"{mt.name} {pn} {t.name} {t.width}x{t.height}");
                            if (pn != "_BaseColorMap" && pn != "_MainTex")
                                continue;
                            var rt = RenderTexture.GetTemporary(1024, 1024, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                            Graphics.Blit(t, rt);
                            var ant = RenderTexture.active;
                            RenderTexture.active = rt;
                            var o = new Texture2D(1024, 1024, TextureFormat.RGBA32, false);
                            o.ReadPixels(new Rect(0, 0, 1024, 1024), 0, 0);
                            o.Apply();
                            RenderTexture.active = ant;
                            RenderTexture.ReleaseTemporary(rt);
                            File.WriteAllBytes(U($"emp_{g.name}_{k}{pn}.png"), ImageConversion.EncodeToPNG(o).ToArray());
                        }
                        k++;
                    }
                    if (m.isReadable)
                    {
                        var v = m.vertices;
                        var w = m.uv;
                        using var s = new StreamWriter(U($"emp_{g.name}.obj"));
                        for (int i = 0; i < v.Length; i++)
                            s.WriteLine(FormattableString.Invariant($"v {v[i].x} {v[i].y} {v[i].z}"));
                        for (int i = 0; i < w.Length; i++)
                            s.WriteLine(FormattableString.Invariant($"vt {w[i].x} {w[i].y}"));
                        for (int sub = 0; sub < m.subMeshCount; sub++)
                        {
                            s.WriteLine("g s" + sub);
                            var t = m.GetTriangles(sub);
                            for (int i = 0; i < t.Length; i += 3)
                                s.WriteLine($"f {t[i] + 1}/{t[i] + 1} {t[i + 1] + 1}/{t[i + 1] + 1} {t[i + 2] + 1}/{t[i + 2] + 1}");
                        }
                    }
                    Dice($"empaque {g.name} {m.name} legible {m.isReadable} partes {m.subMeshCount}");
                    return true;
                }
        }
        return false;
    }
}
#endif
