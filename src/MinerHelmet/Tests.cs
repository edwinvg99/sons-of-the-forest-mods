// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved. No copiar, resubir ni usar para entrenar IA / Do not copy, re-upload or use to train AI.
// SOLO PARA PRUEBAS (se compila con -p:Prueba=si). Órdenes por archivo: UserData/Casco_Orden.txt, separadas por ;
#if PRUEBA
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using RedLoader;
using Sons.Multiplayer.Client;
using TheForest.Utils;
using UdpKit;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;
namespace MinerHelmet;

internal static class Prueba
{
    internal static long Ticks;
    internal static int Vueltas;
    internal static List<(uint con, byte[] datos, bool mal)> Captura;
    private static string U(string n) =>
        Path.Combine(Application.dataPath, "..", "UserData", n);
    private static float F(string s) =>
    float.Parse(s, CultureInfo.InvariantCulture);
    private static float _medir, _t;
    private static int _n;
    private static GameObject _cam;
    private static Vector3 _camL;
    private static string _foto;
    private static int _cuadros;
    private static Transform _objetivo;
    private static float _alto;
    private static readonly Dictionary<ulong, (Transform cuerpo, Transform cabeza, uint con)> _f = new();
    private static Light _luzJuego;

    internal static void Falsos()
    {
        foreach (var k in _f)
        {
            var o = Minero.Buscar(k.Key);
            if (o == null)
                Minero.Otros.Add(o = new Otro { Id = k.Key });
            o.Visto = true;
            o.Conexion = k.Value.con;
            o.Cabeza = k.Value.cabeza;
        }
    }

    internal static void Paso()
    {
        if (_medir > 0f)
        {
            _medir -= Time.unscaledDeltaTime;
            _t += Time.unscaledDeltaTime;
            _n++;
            if (_medir <= 0f)
                RLog.Msg($"[C] media {_n / _t:F1} FPS | {Ticks * 1000.0 / System.Diagnostics.Stopwatch.Frequency / Math.Max(1, Vueltas):F4} ms por cuadro");
        }
        if (_cam != null)
        {
            if (_objetivo != null)
            {
                _cam.transform.position = _objetivo.TransformPoint(_camL);
                _cam.transform.LookAt(_objetivo.position + Vector3.up * _alto);
            }
            if (--_cuadros == 4)
                ScreenCapture.CaptureScreenshot(_foto);
            if (_cuadros <= 0)
            {
                UnityEngine.Object.Destroy(_cam);
                _cam = null;
            }
        }
        if (Time.time < _fijoHasta)
        {
            LocalPlayer.SetPosition(_fijo);
            LocalPlayer.Rigidbody.velocity = Vector3.zero;
        }
        if (!File.Exists(U("Casco_Orden.txt")))
            return;
        string l;
        try
        {
            l = File.ReadAllText(U("Casco_Orden.txt")).Trim();
            File.Delete(U("Casco_Orden.txt"));
        }
        catch
        {
            return;
        }
        foreach (var x in l.Split(';')) try { Una(x.Trim()); } catch (Exception ex) { RLog.Error($"[C] '{x}': {ex}"); }
    }

    private static void Una(string l)
    {
        if (l == "") return;
        var a = l.Split(' ');
        var yo = LocalPlayer.Transform;
        switch (a[0])
        {
            case "toque": Minero.Toque(); break;
            case "ponerse": Minero.Ponerse(a[1] == "1"); break;
            case "pos":
                Casco.Lugar = new(F(a[1]), F(a[2]), F(a[3]));
                Otra();
                break;
            case "rot":
                Casco.Giro = new(F(a[1]), F(a[2]), F(a[3]));
                Otra();
                break;
            case "talla":
                Casco.Talla = F(a[1]);
                Otra();
                break;
            case "base":
                Luz.Base = F(a[1]);
                Minero.Mio?.Lampara.Repasar();
                foreach (var o in Minero.Otros)
                    o.Casco?.Lampara.Repasar();
                break;
            case "fuerza":
                Config.Fuerza.Value = F(a[1]);
                break;
            case "alcance":
                Config.Alcance.Value = F(a[1]);
                break;
            case "apertura":
                Config.Apertura.Value = F(a[1]);
                break;
            case "tono":
                Config.Color.Value = (Tono)int.Parse(a[1]);
                break;
            case "cuevas":
                Config.Cuevas.Value = a[1] == "1";
                break;
            case "idioma":
                Comun.Idioma.Forzar(a[1]);
                break;
            case "mira": yo.rotation = Quaternion.Euler(0f, F(a[1]), 0f); break;
            case "ir":
                LocalPlayer.SetPosition(new Vector3(F(a[1]), F(a[2]), F(a[3])));
                LocalPlayer.Rigidbody.velocity = Vector3.zero;
                break;
            case "sano":
                {
                    var v = LocalPlayer.Stats._vitals;
                    v.SetHydration(100f);
                    v.SetFullness(100f);
                    v.SetHealth(100f);
                    v.SetRest(100f);
                    v.SetStamina(100f);
                    break;
                }
            case "entrar":      // entrar x y z segundos: activa la cueva de ese punto y sostiene al jugador ahí mientras carga
                {
                    _fijo = new(F(a[1]), F(a[2]), F(a[3]));
                    _fijoHasta = Time.time + F(a[4]);
                    var m = Sons.Areas.CaveEntranceManager._caveSystems;
                    Sons.Areas.CaveSystem cs = null;
                    foreach (var x in m)
                        if (x.name.Contains(a[5]))
                            cs = x;
                    RLog.Msg($"[C] cuevas {string.Join(",", Enumerable.Range(0, m.Count).Select(i => m[i].name + ":" + m[i]._areaId))} → {cs?.name}");
                    if (cs != null)
                    {
                        foreach (var e in cs._entrances)
                        {
                            e.OnCaveEnter(LocalPlayer.GameObject);
                            break;
                        }
                    }
                    break;
                }
            case "consola": TheForest.DebugConsole.Instance.SendCommand(string.Join(" ", a.Skip(1))); break;
            case "foto": ScreenCapture.CaptureScreenshot(a[1]); break;
            case "media":
                _medir = F(a[1]);
                _t = 0f;
                _n = 0;
                Ticks = 0;
                Vueltas = 0;
                break;
            case "afuera":      // afuera yo|muneco x y z foto [alto] [fov]
                _objetivo = a[1] == "yo" ? yo : a[1] == "muneco" ? _f[1].cuerpo : _f[ulong.Parse(a[1])].cuerpo;
                _camL = new(F(a[2]), F(a[3]), F(a[4]));
                _foto = a[5];
                _alto = a.Length > 6 ? F(a[6]) : 1.6f;
                if (_cam != null)
                    UnityEngine.Object.Destroy(_cam);
                _cam = new GameObject("CamPrueba");
                var c = _cam.AddComponent<Camera>();
                c.fieldOfView = a.Length > 7 ? F(a[7]) : 40f;
                c.depth = 100f;
                c.nearClipPlane = .05f;
                c.farClipPlane = 400f;
                _cuadros = 30;
                break;
            case "ver":
                foreach (var r in yo.root.GetComponentsInChildren<Renderer>(true))
                    if (r.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly
                    || a[1] == "0" && _vistos.Contains(r.Pointer))
                    {
                        if (a[1] == "1")
                        {
                            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                            _vistos.Add(r.Pointer);
                        }
                    }
                if (a[1] == "0")
                {
                    foreach (var r in yo.root.GetComponentsInChildren<Renderer>(true))
                        if (_vistos.Contains(r.Pointer))
                            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;
                    _vistos.Clear();
                }
                break;
            case "muneco":
                {
                    var g = UnityEngine.Object.Instantiate(Bolt.PrefabDatabase.Find(BoltPrefabs.PlayerNetwork), yo.position + yo.forward * F(a[1]), Quaternion.LookRotation(-yo.forward));
                    g.SetActive(true);
                    var cs = g.GetComponentInChildren<CoopPlayerRemoteSetup>(true);
                    var an = cs != null ? cs._playerAnimator : g.GetComponentInChildren<Animator>(true);
                    _f[1] = (g.transform, Minero.Cabeza(an), 77u);
                    RLog.Msg($"[C] muñeco {(an != null)} cabeza {_f[1].cabeza?.name}");
                    Lista(g.transform);
                    break;
                }
            case "pelos":
                {
                    int n = 0;
                    foreach (var x in _f[1].cuerpo.GetComponentsInChildren<Renderer>(true))
                        if (x.name.IndexOf("hair", StringComparison.OrdinalIgnoreCase) >= 0
                        || x.name.IndexOf("head", StringComparison.OrdinalIgnoreCase) >= 0)
                            RLog.Msg($"[C] pelo {n++} {Ruta(x.transform)} {x.gameObject.activeInHierarchy}");
                    break;
                }
            case "cara":
                foreach (var x in _f[1].cuerpo.GetComponentsInChildren<Transform>(true))
                    if (x.name.EndsWith("Head") && x.name.Length > 4 && x.GetComponentInChildren<Renderer>(true) != null)
                    {
                        x.gameObject.SetActive(x.name == a[1]);
                        if (x.name == a[1])
                            foreach (var y in x.GetComponentsInChildren<Transform>(true))
                                y.gameObject.SetActive(true);
                    }
                break;
            case "raza":
                {
                    var rs = (a[2] == "yo" ? yo.root : _f[1].cuerpo).GetComponentInChildren<Sons.Wearable.Race.PlayerRaceSystem>(true);
                    RLog.Msg($"[C] razas {string.Join(",", Enum.GetNames(typeof(Sons.Wearable.Race.PlayerRace.Race)))} era {rs._race}");
                    rs.ApplyRace((Sons.Wearable.Race.PlayerRace.Race)int.Parse(a[1]));
                    break;
                }
            case "amigo":      // amigo id delante lado rumbo raza estado
                {
                    var p = yo.position + yo.forward * F(a[2]) + yo.right * F(a[3]);
                    if (Physics.Raycast(p + Vector3.up * 1.5f, Vector3.down, out var h, 8f, ~(1 << 18 | 1 << 15), QueryTriggerInteraction.Ignore))
                        p = h.point;
                    var g = UnityEngine.Object.Instantiate(Bolt.PrefabDatabase.Find(BoltPrefabs.PlayerNetwork), p, Quaternion.Euler(0f, yo.eulerAngles.y + F(a[4]), 0f));
                    g.SetActive(true);
                    ulong id = ulong.Parse(a[1]);
                    g.GetComponentInChildren<Sons.Wearable.Race.PlayerRaceSystem>(true).ApplyRace((Sons.Wearable.Race.PlayerRace.Race)int.Parse(a[5]));
                    foreach (var b in g.GetComponentsInChildren<Rigidbody>(true)) b.isKinematic = true;
                    _f[id] = (g.transform, Minero.Cabeza(g.GetComponentInChildren<CoopPlayerRemoteSetup>(true)._playerAnimator), 70u + (uint)id);
                    Minero.Llego(id, byte.Parse(a[6]));
                    break;
                }
            case "mueve":
                {
                    var q = _f[ulong.Parse(a[1])].cuerpo;
                    q.position += yo.forward * F(a[2]) + yo.right * F(a[3]) + Vector3.up * F(a[4]);
                    q.rotation = Quaternion.Euler(0f, q.eulerAngles.y + F(a[5]), 0f);
                    break;
                }
            case "cabeceo":
                {
                    var c2 = _f[ulong.Parse(a[1])].cabeza;
                    c2.localRotation *= Quaternion.Euler(F(a[2]), F(a[3]), 0f);
                    break;
                }
            case "borra":
                foreach (var x in _f)
                    UnityEngine.Object.Destroy(x.Value.cuerpo.gameObject);
                _f.Clear();
                break;
            case "suyo": Minero.Llego(1, byte.Parse(a[1])); break;
            case "yendo": _f.Clear(); break;
            case "partes": Lista(yo.root); break;
            case "huesos":
                {
                    var h = Minero.Cabeza(LocalPlayer.Animator);
                    RLog.Msg($"[C] cabeza {Ruta(h)} | derecha {yo.InverseTransformDirection(h.right)} arriba {yo.InverseTransformDirection(h.up)} frente {yo.InverseTransformDirection(h.forward)} | pos {yo.InverseTransformPoint(h.position)} cámara {yo.InverseTransformPoint(LocalPlayer.MainCamTr.position)} escala {h.lossyScale}");
                    for (int i = 0; i < h.childCount; i++)
                        RLog.Msg("[C]   hijo " + h.GetChild(i).name + " " + h.GetChild(i).localPosition);
                    break;
                }
            case "luz":
                RLog.Msg("[C] mía: " + (Minero.Mio?.Lampara.Datos ?? "-"));
                foreach (var x in Resources.FindObjectsOfTypeAll<Light>())
                    if (x.type == LightType.Spot && x.transform.root.name.Contains("Player")
                    || x.name.IndexOf("flash", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        var hd = x.GetComponent<HDAdditionalLightData>();
                        RLog.Msg($"[C] {Ruta(x.transform)} act {x.isActiveAndEnabled} int {x.intensity} hd {hd?.intensity} {hd?.lightUnit} rango {x.range} áng {x.spotAngle}/{hd?.innerSpotPercent} sombras {x.shadows} cookie {x.cookie?.name} temp {x.colorTemperature} vol {hd?.volumetricDimmer} capa {x.cullingMask}");
                    }
                break;
            case "teclas":
                {
                    var u = new SortedSet<string>();
                    foreach (var m in Resources.FindObjectsOfTypeAll<UnityEngine.InputSystem.InputActionAsset>())
                        foreach (var mp in m.actionMaps)
                            foreach (var b in mp.bindings)
                            {
                                string q = b.effectivePath;
                                if (q != null && q.StartsWith("<Keyboard>/"))
                                    u.Add(q.Substring(11) + "=" + mp.name + "." + b.action);
                            }
                    RLog.Msg("[C] teclas " + string.Join(" ", u));
                    break;
                }
            case "red":      // el camino entero de un paquete, sin mandarlo
                {
                    Captura = new();
                    Red.Olvidar();
                    void Llega(byte e, ulong de, uint con)
                    {
                        Captura.Clear();
                        Red.Estado.A(con, e, de);
                        var d = Captura[0];
                        Captura.Clear();
                        var q = new UdpPacket(d.datos);
                        q.ReadUShort();
                        q.ReadByte();
                        q.ReadUInt();
                        q.ReadInt();
                        Red.Estado.Leer(q, con, false);
                        RLog.Msg($"[C] llega {e} de {con} (mal {d.mal}) → {string.Join(" ", Captura.Select(x => x.con + ":" + x.datos.Length + "b"))} | {Red.Resumen} | {Estado()}");
                    }
                    Llega(Red.Hola, 5, 77);
                    Llega(3, 999, 77);
                    Llega(Red.Hola, 6, 88);
                    Llega(1, 6, 88);
                    Llega(0, 1, 77);
                    int n0 = 0;
                    Captura = new();
                    for (uint i = 0; i < 40; i++)
                    {
                        Red.Llego(Red.Hola, 1000 + i, 200 + i, false);
                        Red.Llego(3, 1000 + i, 200 + i, false);
                    }
                    n0 = Captura.Count;
                    Captura.Clear();
                    Red.Llego(1, 1007, 207, false);
                    RLog.Msg($"[C] 40 invitados: al entrar salieron {n0}, un cambio reparte {Captura.Count} | {Minero.Otros.Count} otros");
                    Captura = null;
                    Red.Olvidar();
                    break;
                }
            case "estado":
                RLog.Msg($"[C] puesto {Minero.Puesto} encendido {Minero.Encendido} cueva {LocalPlayer.IsInCaves} pos {yo.position} rumbo {yo.eulerAngles.y:F0} | {Estado()} | {Red.Resumen} | casco {(Minero.Mio != null ? Ruta(Minero.Mio.T) : "-")} | {Minero.Mio?.Lampara.Datos}");
                break;
            default: RLog.Msg("[C] ? " + l); break;
        }
    }

    private static Vector3 _fijo;
    private static float _fijoHasta = -1f;
    private static readonly HashSet<IntPtr> _vistos = new();
    private static string Estado() =>
        "otros " + string.Join(" ", Minero.Otros.Select(o => $"{o.Id}:{o.Puesto}/{o.Encendido}/{o.Tono}/casco {(o.Casco != null)}"));

    private static void Otra()
    {
        Minero.Mio?.Acomodar();
        foreach (var o in Minero.Otros) o.Casco?.Acomodar();
    }

    private static string Ruta(Transform t)
    {
        string s = "";
        for (; t != null; t = t.parent)
            s = t.name + "/" + s;
        return s;
    }

    private static void Lista(Transform t)
    {
        foreach (var r in t.GetComponentsInChildren<Renderer>(true))
            if (r.enabled && r.gameObject.activeInHierarchy)
                RLog.Msg($"[C] parte {r.name} < {r.transform.parent?.name} {r.shadowCastingMode} capa {r.gameObject.layer} centro {r.bounds.center - t.position} tam {r.bounds.size}");
    }
}
#endif
