// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved. No copiar, resubir ni usar para entrenar IA / Do not copy, re-upload or use to train AI.
// SOLO PARA PRUEBAS (se compila con -p:Prueba=si). Compañeros fingidos y órdenes por archivo.
#if PRUEBA
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using HarmonyLib;
using RedLoader;
using Sons.Ai.Vail;
using Sons.Gameplay.GameSetup;
using TheForest.Utils;
using UdpKit;
using UnityEngine;
namespace RescueAlert;

internal static class Prueba
{
    internal static long Ticks, TicksGui;
    internal static int Vueltas, VueltasGui;
    internal static List<(uint con, byte[] datos, bool mal)> Captura;
    private static readonly Dictionary<ulong, (Transform t, int estado, string n)> _f = new();
    private static readonly Dictionary<ulong, uint> _con = new();
    private static float _medir, _t;
    private static int _n;
    private static string Orden => Path.Combine(Application.dataPath, "..", "UserData", "Rescate_Orden.txt");

    internal static void Falsos()
    {
        foreach (var kv in _f)
        {
            var o = Otros.Buscar(kv.Key);
            if (o == null)
                Otros.Lista.Add(o = new Otro { Id = kv.Key });
            o.Visto = true;
            o.Cuerpo = kv.Value.t;
            o.Nombre = kv.Value.n;
            if (_con.TryGetValue(kv.Key, out uint cx))
                o.Conexion = cx;
            Otros.Cambio(o, kv.Value.estado);
        }
    }

    private static float F(string s) => float.Parse(s, CultureInfo.InvariantCulture);

    internal static void Paso()
    {
        if (_medir > 0f)
        {
            _medir -= Time.unscaledDeltaTime;
            _t += Time.unscaledDeltaTime;
            _n++;
            if (_medir <= 0f)
            {
                double ms = 1000.0 / System.Diagnostics.Stopwatch.Frequency;
                RLog.Msg($"[R] media {_n / _t:F1} FPS | reloj {Ticks * ms / Math.Max(1, Vueltas):F4} ms por cuadro | dibujo {TicksGui * ms / Math.Max(1, _n):F4} ms por cuadro ({VueltasGui} dibujos en {_n} cuadros)");
            }
        }
        if (Fuera != null)
        {
            if (_fueraFoto != null && Time.time > _fueraHasta - 0.4f)
            {
                ScreenCapture.CaptureScreenshot(Path.Combine(Application.dataPath, "..", "UserData", _fueraFoto + ".png"));
                _fueraFoto = null;
            }
            if (Time.time > _fueraHasta)
            {
                UnityEngine.Object.Destroy(Fuera.gameObject);
                Fuera = null;
            }
        }
        if (!File.Exists(Orden))
            return;
        string l;
        try
        {
            l = File.ReadAllText(Orden).Trim();
            File.Delete(Orden);
        }
        catch
        {
            return;
        }
        if (LocalPlayer.Stats == null)
        {
            try { Menu(l); } catch (Exception ex) { RLog.Error("[R] " + ex); }
            return;
        }
        foreach (var x in l.Split(';')) try { Una(x.Trim()); } catch (Exception ex) { RLog.Error($"[R] '{x}': {ex}"); }
        Ver(l);
    }

    // En el menú principal: "boton texto" pulsa el que tenga ese texto o esa ruta; "ranura" abre SOLO la partida llamada PRUEBA RESCATE.
    private static void Menu(string l)
    {
        var bs = UnityEngine.Object.FindObjectsOfType<UnityEngine.UI.Button>();
        int n = 0;
        foreach (var b in bs)
        {
            string ruta = "";
            for (var p = b.transform; p != null; p = p.parent)
                ruta = p.name + "/" + ruta;
            string txt = "";
            foreach (var q in b.GetComponentsInChildren<TMPro.TMP_Text>(true))
                txt += q.text + " ";
            if (l == "ranura")
            {
                if (b.name == "BlackBackground" && b.transform.parent.name.StartsWith("SavedSlot"))
                {
                    bool es = false;
                    foreach (var q in b.transform.parent.GetComponentsInChildren<TMPro.TMP_Text>(true))
                        es |= q.text != null && q.text.Trim() == "PRUEBA RESCATE";
                    if (es)
                    {
                        n++;
                        RLog.Msg("[R] ranura de prueba abierta");
                        b.onClick.Invoke();
                        return;
                    }
                }
                continue;
            }
            if (l == "botones")
            {
                RLog.Msg($"[R] botón '{txt.Trim()}' {ruta} {b.interactable}");
                continue;
            }
            string que = l.Substring(6);
            if (ruta.Contains(que) || txt.Trim() == que)
            {
                RLog.Msg($"[R] pulsado '{txt.Trim()}' {ruta}");
                b.onClick.Invoke();
                return;
            }
        }
        RLog.Msg($"[R] menú '{l}': {bs.Count} botones, sin pulsar");
    }

    internal static bool VerEnFoto;
    internal static Camera Fuera;
    private static float _fueraHasta;
    private static string _fueraFoto;

    private static void Ver(string l)
    {
        var s = LocalPlayer.Stats;
        var v = s._vitals;
        RLog.Msg($"[R] '{l}' vida {v.GetHealth():F1} agua {v.GetHydration():F1} comida {v.GetFullness():F1} energía {v.GetStamina():F1} tope {v.GetVitality():F1}/{v.Stamina._max:F0} | dying {s._dyingState} healing {s._healing} murio {v._hasDied} vista {LocalPlayer.CurrentView} | caído {Yo.Caido} {Yo.DeQue} protegido {Yo.Protegido} {Yo.ProteccionQueda:F1} | sed {Yo.Sed} hambre {Yo.Hambre} quedan {Yo.Quedan:F0} s quita {Yo.QuitaVida} | umbrales del juego {v.ThirstSettings?.ThirstyNotificationThreshold} {v._hungryNotificationThreshold} por golpe {s._dehydrationDamagePerTick} {s._starvationDamagePerTick} x{s._hardSettingStatsDamageMultiplier} cada {s._gameSecondsBetweenStatDamageTicks} falta {s._timeUntilNextStatDamageTick:F0} | atado {Yo.Atado} {(LocalPlayer.Entity != null && BoltNetwork.isRunning
            ? LocalPlayer.Entity.GetState<IPlayerState>().TiedUpState
            : -1)} | red {BoltNetwork.isRunning} solo {(BoltNetwork.isRunning ? BoltNetwork.IsSinglePlayer : true)} mi id {Comun.Jugadores.MiId():x} dios {Sons.Settings.Cheats.GodModeEnabled} mundo {GameSetupManager.GetPlayersGodModeSetting()}");
    }

    private static void Una(string l)
    {
        if (l == "")
            return;
        var a = l.Split(' ');
        var s = LocalPlayer.Stats;
        var v = s._vitals;
        var yo = LocalPlayer.Transform;
        switch (a[0])
        {
            case "agua": v.SetHydration(F(a[1])); break;
            case "comida": v.SetFullness(F(a[1])); break;
            case "vida": v.SetHealth(F(a[1])); break;
            case "energia": v.SetStamina(F(a[1])); break;
            case "descanso": v.SetRest(F(a[1])); break;
            case "golpe":
                s.Hit(F(a[1]), true, (ImpactType)(a.Length > 2 ? int.Parse(a[2]) : 0), 1f, false, yo.position + yo.forward, false, false);
                break;
            case "fuego": s.HitFire(); break;
            case "veneno": s.HitPoison(); break;
            case "prisa":
                {
                    var x = s._mpRespawnTimerGui;
                    x._autoRespawnTimer = Time.time - x._startTime + 3f;
                    break;
                }
            case "tick": s._timeUntilNextStatDamageTick = 0f; break;
            case "revivir": s.HealedMp(false); break;
            case "dano": GameSetupManager.SetPlayerStatsDamageSetting(int.Parse(a[1])); break;
            case "poner":
                VailWorldSimulation.InstantSpawnActor(Enum.Parse<VailActorTypeId>(a[1]), yo.position + yo.forward * F(2 < a.Length ? a[2] : "3"), Quaternion.identity, State.World, Sons.Areas.AreaMask.None, -1);
                break;
            case "otro":   // otro id estado metrosDelante metrosLado nombre
                {
                    ulong id = ulong.Parse(a[1]);
                    Transform t = _f.TryGetValue(id, out var h) && h.t != null ? h.t : new GameObject("falso").transform;
                    var c = Camera.main.transform;
                    var d = c.forward;
                    d.y = 0f;
                    d.Normalize();
                    var q = yo.position + d * F(a[3]) + Vector3.Cross(Vector3.up, d) * F(a[4]);
                    if (Physics.Raycast(q + Vector3.up * 200f, Vector3.down, out var hit, 500f, 1 << 26))
                        q.y = hit.point.y;
                    t.position = q;
                    _f[id] = (t, int.Parse(a[2]), string.Join(' ', a[5..]));
                    break;
                }
            case "estado":
                {
                    ulong id = ulong.Parse(a[1]);
                    var h = _f[id];
                    _f[id] = (h.t, int.Parse(a[2]), h.n);
                    break;
                }
            case "fuera":   // fuera id foto : desde el jugador, mirando al compañero fingido
                {
                    if (Fuera != null)
                        UnityEngine.Object.Destroy(Fuera.gameObject);
                    Fuera = new GameObject("CamPrueba").AddComponent<Camera>();
                    Fuera.fieldOfView = 70f;
                    Fuera.depth = 100f;
                    Fuera.nearClipPlane = 0.05f;
                    Fuera.farClipPlane = 3000f;
                    Fuera.transform.position = yo.position + Vector3.up * (a.Length > 3 ? F(a[3]) : 2f);
                    var m = _f[ulong.Parse(a[1])].t.position;
                    m.y = Fuera.transform.position.y + (a.Length > 4 ? F(a[4]) : 3f);
                    Fuera.transform.LookAt(m);
                    _fueraFoto = a[2];
                    _fueraHasta = Time.time + 1.2f;
                    break;
                }
            case "enfoto": VerEnFoto = a[1] == "1"; break;
            case "nadie": _f.Clear(); break;
            case "paquete":
                Red.Llego(byte.Parse(a[2]), byte.Parse(a[3]), byte.Parse(a[4]), ulong.Parse(a[1]), null, false);
                break;
            case "llega":   // llega conexion id tipo a b : un invitado me manda algo (paso por los bytes de verdad) y se cuenta qué reparto
                {
                    Captura = new();
                    Red.Aviso.AlAnfitrion(byte.Parse(a[3]), byte.Parse(a[4]), byte.Parse(a[5]), ulong.Parse(a[2]));
                    var d = Captura[0];
                    Captura.Clear();
                    var q = new UdpPacket((Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<byte>)d.datos);
                    q.ReadUShort();
                    q.ReadByte();
                    q.ReadInt();
                    Red.Aviso.Leer(q, uint.Parse(a[1]), false);
                    foreach (var c in Captura)
                    {
                        var z = new UdpPacket((Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<byte>)c.datos);
                        z.ReadUShort();
                        z.ReadByte();
                        z.ReadUInt();
                        z.ReadInt();
                        z.ReadByte();
                        byte t1 = z.ReadByte(), a1 = z.ReadByte(), b1 = z.ReadByte();
                        RLog.Msg($"[R]    reparto a {c.con}: tipo {t1} {a1} {b1} de {Comun.Jugadores.LeerFirma(z)} {c.datos.Length} bytes desborda {c.mal}");
                    }
                    RLog.Msg("[R] red: " + Red.Resumen);
                    Captura = null;
                    break;
                }
            case "capta":
                if (a[1] == "1")
                    Captura = new();
                else
                {
                    foreach (var c in Captura)
                        RLog.Msg($"[R]    salió a {c.con}: tipo {c.datos[12]} {c.datos[13]} {c.datos[14]}");
                    Captura = null;
                }
                break;
            case "con": _con[ulong.Parse(a[1])] = uint.Parse(a[2]); break;
            case "mira": LocalPlayer.Transform.rotation = Quaternion.Euler(0f, F(a[1]), 0f); break;
            case "idioma": Comun.Idioma.Forzar(a[1]); break;
            case "foto":
                ScreenCapture.CaptureScreenshot(Path.Combine(Application.dataPath, "..", "UserData", a[1] + ".png"));
                break;
            case "media":
                _medir = F(a[1]);
                _t = 0f;
                _n = 0;
                Ticks = TicksGui = 0;
                Vueltas = VueltasGui = 0;
                break;
            case "botones":
                foreach (var b in UnityEngine.Object.FindObjectsOfType<UnityEngine.UI.Button>())
                    RLog.Msg("[R] botón " + b.name);
                break;
        }
    }
}
#endif
