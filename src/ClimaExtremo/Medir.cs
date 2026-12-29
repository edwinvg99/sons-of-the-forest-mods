#if PRUEBA
// Solo de prueba: graba cada cuadro (cuánto duró, dónde quedó la cámara, cuánto gastó el mod y si se limpió la memoria).
using System;
using System.Diagnostics;
using System.Linq;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;
using TheForest.Utils;
using Comun;
namespace ClimaExtremo;

internal static class Medir
{
    private static StringBuilder _b;
    private static float _hasta, _t0;
    private static string _como;
    private static Construction.CookingFireNew _copia;
    internal static bool SinNieve, SinTurno, SinCuadro;
    internal static double Gasto, GastoTurno;
    internal static readonly Stopwatch R = new();

    internal static void Empezar(string como, float s)
    {
        _como = como;
        _b = new StringBuilder(1 << 20);
        _t0 = Time.unscaledTime;
        _hasta = _t0 + s;
    }

    internal static void Cuadro()
    {
        if (_b == null || Event.current.type != EventType.Repaint)
            return;
        float t = Time.unscaledTime;
        var c = LocalPlayer.MainCamTr.position;
        var p = LocalPlayer.Rigidbody.position;
        var v = LocalPlayer.Transform.position;
        _b.Append(string.Format(CultureInfo.InvariantCulture, "{0:F4},{1:F3},{2:F4},{3:F4},{4:F4},{5:F4},{6:F4},{7:F4},{8:F4},{9:F3},{10:F3},{11},{12},{13:F3}\n", t - _t0, Time.unscaledDeltaTime * 1000, c.x, c.y, c.z, p.x, p.z, v.x, v.z, Gasto, GastoTurno, GC.CollectionCount(0), GC.CollectionCount(1), Efectos.Racha));
        Gasto = GastoTurno = 0;
        if (t > _hasta)
        {
            File.WriteAllText(Path.Combine(MelonDir, "clima_" + _como + ".csv"), _b.ToString());
            _b = null;
            Ordenes.Dice("medido " + _como);
        }
    }

    private static string MelonDir =>
        Path.Combine(AppContext.BaseDirectory.Length > 0 ? Directory.GetCurrentDirectory() : ".", "UserData");

    internal static bool Orden(string[] a)
    {
        switch (a[0])
        {
            case "mide":
                Empezar(a[1], Ordenes.F(a[2]));
                return true;
            case "pinta":
                Lagos.Pinta(new Color(Ordenes.F(a[1]), Ordenes.F(a[2]), Ordenes.F(a[3]), Ordenes.F(a[4])), int.Parse(a[5]));
                return true;
            case "capa":
                Lagos.Capa(a[1] == "si", a[2] == "si", a.Length > 3 ? a[3] : null);
                return true;
            case "topelago":
                Config.LagoMaximo.Value = Ordenes.F(a[1]);
                return true;
            case "listalagos":
                foreach (var s in Lagos.Lista(LocalPlayer.Transform.position, 3))
                    Ordenes.Dice(s);
                return true;
            case "palos":
                {
                    int n = 0;
                    foreach (var id in new[] { 392, 393, 640 })
                    {
                        var pf = Sons.Items.Core.ItemDatabaseManager.ItemById(id)?.PickupPrefab;
                        if (pf == null)
                            continue;
                        for (int i = 0; i < 2; i++)
                        {
                            UnityEngine.Object.Instantiate(pf.gameObject, LocalPlayer.Transform.position + LocalPlayer.Transform.forward * (3 + i) + LocalPlayer.Transform.right * (n - 2) + Vector3.up, Quaternion.identity);
                            n++;
                        }
                    }
                    Ordenes.Dice("sueltos " + n);
                    return true;
                }
            case "cuerpos":
                {
                    foreach (var r in UnityEngine.Object.FindObjectsOfType<Rigidbody>())
                        if ((r.position - LocalPlayer.Transform.position).magnitude < 7)
                            Ordenes.Dice($"{r.transform.root.name}/{r.name} capa {LayerMask.LayerToName(r.gameObject.layer)} kin {r.isKinematic} {r.mass}kg dorm {r.IsSleeping()} col {string.Join(",", r.GetComponentsInChildren<Collider>().Select(c => LayerMask.LayerToName(c.gameObject.layer) + (c.isTrigger ? "*" : "")))} comp {string.Join(",", r.GetComponents<Component>().Select(c => c.GetIl2CppType().Name))}");
                    return true;
                }
            case "donde":
                Ordenes.Dice(Danos.Donde());
                return true;
            case "tinta":
                foreach (var s in Lagos.Tinta(LocalPlayer.Transform.position))
                    Ordenes.Dice(s);
                return true;
            case "vivos":
                Ordenes.Dice(Danos.Vivos());
                return true;
            case "relojes":
                Ordenes.Dice(Reloj.Cuenta());
                return true;
            case "arrastra":
                Config.Arrastra.Value = a[1] == "si";
                Danos.Rafaga();
                return true;
            case "sinnieve":
                SinNieve = a[1] == "si";
                return true;
            case "sinturno":
                SinTurno = a[1] == "si";
                return true;
            case "empuja":
                Config.Empuja.Value = a[1] == "si";
                return true;
            case "fuegos":
                Ordenes.Dice($"fogatas anotadas {Efectos.Fuegos}, mares {Efectos.Mareas}, buscando {UnityEngine.Object.FindObjectsOfType<Construction.CookingFireNew>().Length}, apagadas {Efectos.Apagadas}");
                return true;
            case "compara":
                {
                    var y = LocalPlayer.Transform.position;
                    float d = Ordenes.F(a[1]);
                    var w = Stopwatch.StartNew();
                    var l = UnityEngine.Object.FindObjectsOfType<Sons.Gameplay.TreeCutting.TreeSwapper>();
                    double t1 = w.Elapsed.TotalMilliseconds;
                    int n1 = 0;
                    foreach (var t in l)
                        if ((t.transform.position - y).magnitude < d)
                            n1++;
                    w.Restart();
                    var h = new System.Collections.Generic.HashSet<IntPtr>();
                    foreach (var c in Physics.OverlapSphere(y, d, ~LayerMask.GetMask("Terrain"), QueryTriggerInteraction.Collide))
                    {
                        var t = c.GetComponentInParent<Sons.Gameplay.TreeCutting.TreeSwapper>();
                        if (t != null && (t.transform.position - y).magnitude < d)
                            h.Add(t.Pointer);
                    }
                    double t2 = w.Elapsed.TotalMilliseconds;
                    w.Restart();
                    var b = UnityEngine.Object.FindObjectsOfType<Sons.Gameplay.BurnableFoliage>();
                    double t3 = w.Elapsed.TotalMilliseconds;
                    int n3 = 0;
                    foreach (var x in b)
                        if ((x.transform.position - y).magnitude < d)
                            n3++;
                    w.Restart();
                    var hb = new System.Collections.Generic.HashSet<IntPtr>();
                    foreach (var c in Physics.OverlapSphere(y, d, ~LayerMask.GetMask("Terrain"), QueryTriggerInteraction.Collide))
                    {
                        var x = c.GetComponentInParent<Sons.Gameplay.BurnableFoliage>();
                        if (x != null)
                            hb.Add(x.Pointer);
                    }
                    Ordenes.Dice($"a {d} m: árboles {n1} ({t1:F1} ms) cerca {h.Count} ({t2:F1} ms) | arbustos {n3} ({t3:F1} ms) cerca {hb.Count} ({w.Elapsed.TotalMilliseconds:F1} ms)");
                    return true;
                }
            case "arbustos":
                {
                    var y = LocalPlayer.Transform.position;
                    var l = new System.Collections.Generic.List<Sons.Gameplay.BurnableFoliage>();
                    foreach (var b in UnityEngine.Object.FindObjectsOfType<Sons.Gameplay.BurnableFoliage>())
                        l.Add(b);
                    l.Sort((p, q) => (p.transform.position - y).sqrMagnitude.CompareTo((q.transform.position - y).sqrMagnitude));
                    Ordenes.Dice($"arbustos {l.Count}");
                    for (int i = 0; i < Math.Min(6, l.Count); i++)
                    {
                        var b = l[i];
                        var c = b.GetComponentInChildren<Collider>(true);
                        Ordenes.Dice($"  {b.name} {b.transform.position} a {(b.transform.position - y).magnitude:F0} choca {(c == null ? "no" : c.name + " " + c.enabled + " " + c.gameObject.activeInHierarchy)} padre {b.transform.parent?.name}");
                    }
                    return true;
                }
            case "fogata":
                {
                    var f = UnityEngine.Object.FindObjectsOfType<Construction.CookingFireNew>()[0];
                    var g = UnityEngine.Object.Instantiate(f.gameObject, LocalPlayer.Transform.position + LocalPlayer.Transform.forward * 3, Quaternion.identity);
                    _copia = g.GetComponentInChildren<Construction.CookingFireNew>();
                    _copia.SetLitStatus(true);
                    Ordenes.Dice($"copia puesta, prendida {_copia.IsLit}, techo {Efectos.BajoTecho(_copia.transform.position)}, anotadas {Efectos.Fuegos}");
                    return true;
                }
            case "copia":
                Ordenes.Dice(_copia == null
                ? "ya no está"
                : $"copia prendida {_copia.IsLit} infinita {_copia._infinitePutOut} activa {_copia.isActiveAndEnabled} techo {Efectos.BajoTecho(_copia.transform.position)} mando {Clima.Mando} viento {Efectos.A.Viento}, apagadas {Efectos.Apagadas}, anotadas {Efectos.Fuegos}");
                return true;
            case "apaga":
                _copia.SetLitStatus(false);
                Ordenes.Dice($"tras apagar: {_copia.IsLit}");
                return true;
            case "finita":
                _copia._infinitePutOut = false;
                return true;
            case "quita":
                UnityEngine.Object.Destroy(_copia.transform.root.gameObject);
                return true;
            case "interpola":
                Ordenes.Dice($"interpolación {LocalPlayer.Rigidbody.interpolation} paso {Time.fixedDeltaTime}");
                return true;
        }
        return false;
    }
}
#endif
