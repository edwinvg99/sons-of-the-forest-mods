// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved. No copiar, resubir ni usar para entrenar IA / Do not copy, re-upload or use to train AI.
// Modo de pruebas (solo al compilar con -p:Prueba=si): órdenes por archivo, fotos y mediciones.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using RedLoader;
using TheForest.Utils;
using UnityEngine;
using Random = UnityEngine.Random;

namespace RideableHorse;

public partial class Montura
{
    private bool _pruebas;
    private float _proxOrden;
    private string _dir;

    partial void IniciarPruebas()
    {
        _dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "UserData"));
        _pruebas = true;
        if (_pruebas) RLog.Msg("[RideableHorse] Modo de pruebas activo.");
    }

    /// <summary>En el menú principal: "botones" los lista y "pulsa N" pulsa uno, para probar sin quitarle la pantalla a nadie.</summary>
    partial void OrdenesMenu()
    {
        if (Time.unscaledTime < _proxOrden) return;
        _proxOrden = Time.unscaledTime + 0.2f;
        string f = Path.Combine(_dir, "RideableHorse_Orden.txt");
        if (!File.Exists(f)) return;
        string l;
        try
        {
            l = File.ReadAllText(f).Trim();
            File.Delete(f);
        }
        catch { return; }
        if (l.StartsWith("foto "))
        {
            ScreenCapture.CaptureScreenshot(Path.Combine(_dir, l.Substring(5) + ".png"));
            return;
        }
        int i = 0;
        int cual = l.StartsWith("pulsa ") ? int.Parse(l.Substring(6)) : -1;
        foreach (var b in UnityEngine.Object.FindObjectsOfType<UnityEngine.UI.Button>())
        {
            string ruta = b.name;
            for (var t = b.transform.parent; t != null && ruta.Length < 90; t = t.parent)
                ruta = t.name + "/" + ruta;
            string txt = "";
            foreach (var c in b.GetComponentsInChildren<TMPro.TMP_Text>()) txt += c.text + " ";
            if (cual < 0)
                RLog.Msg($"[RideableHorse] botón {i} '{txt.Trim()}' {ruta} {(b.interactable ? "" : "(apagado)")}");
            else if (cual == i)
            {
                RLog.Msg($"[RideableHorse] botón pulsado {i} '{txt.Trim()}' {ruta}");
                b.onClick.Invoke();
                return;
            }
            i++;
        }
    }

    partial void RevisarOrdenes()
    {
        if (!_pruebas) return;
        PasoFuera();
        PasoFantasma();
        if (_pruebaChoque > 0)
        {
            _pruebaChoque--;
            _paseando = false;
            _estadoHasta = Time.time + 2f;
            _vel = 0f;
            LocalPlayer.Rigidbody.velocity = -(Quaternion.Euler(0f, _yaw, 0f) * Vector3.right) * 3f;
            if (_pruebaChoque == 0)
                RLog.Msg($"[RideableHorse] choque: distancia lateral final {Vector3.Dot(LocalPlayer.Transform.position - _pos, Quaternion.Euler(0f, _yaw, 0f) * Vector3.right):F2}");
        }
        if (Time.unscaledTime < _proxOrden) return;
        _proxOrden = Time.unscaledTime + 0.2f;
        string f = Path.Combine(_dir, "RideableHorse_Orden.txt");
        if (!File.Exists(f)) return;
        string[] lineas;
        try
        {
            lineas = File.ReadAllLines(f);
            File.Delete(f);
        }
        catch { return; }
        foreach (var l in lineas)
        {
            try
            {
                Orden(l.Trim());
            }
            catch (Exception ex)
            {
                RLog.Warning($"[RideableHorse] orden '{l}': {ex}");
            }
        }
    }

    private static float F(string s) => float.Parse(s, CultureInfo.InvariantCulture);

    private float _malMia, _malAjena, _malPas;

    partial void MedirSilla()
    {
        if (_detras != 0 && Ajeno.Todos.TryGetValue(_detras, out var d))
            _malMia = Mathf.Max(_malMia, Mathf.Abs(Desvio(_piernas.Muslo, d.Cab.Lomo, d.Pos, d.Pitch, d.Yaw) - 0.48f));
        if (!_montado || !Vivo)
            return;
        foreach (var x in Pasajero.Todos.Values)
            if (x.Va)
                _malPas = Mathf.Max(_malPas, x.Desvio(_espina, _pos, _pitch, _yaw));
        _malMia = Mathf.Max(_malMia, Desvio(_piernas.Muslo, _espina, _pos, _pitch, _yaw));
        foreach (var o in Ajeno.Todos.Values)
            if (o.Montado)
                _malAjena = Mathf.Max(_malAjena, o.Desvio());
    }

    internal static float Desvio(Transform muslo, Transform lomo, Vector3 pos, float pitch, float yaw)
    {
        if (muslo == null || lomo == null) return 0f;
        return Mathf.Abs((Quaternion.Inverse(Quaternion.Euler(pitch, yaw, 0f)) * ((muslo.position + muslo.parent.Find("RightUpLeg").position) * 0.5f - lomo.TransformPoint(HuecoSilla))).z);
    }

    internal static string SobreSilla(Transform muslo, Transform lomo, Vector3 pos, float pitch, float yaw)
    {
        if (muslo == null || lomo == null) return "-";
        Vector3 m = (muslo.position + muslo.parent.Find("RightUpLeg").position) * 0.5f;
        return (Quaternion.Inverse(Quaternion.Euler(pitch, yaw, 0f)) * (m - lomo.TransformPoint(HuecoSilla))).ToString("F3");
    }

    private void Orden(string l)
    {
        if (l.Length == 0) return;
        var p = l.Split(' ');
        switch (p[0])
        {
            case "accion": Accion(); break;
            case "modo": CambiarModo(); break;
            case "espejo":
                _espejo = p[1] == "1" ? 1 : 0;
                Enviados = 0;
                break;
            case "invitado":
                _comoInvitado = p[1] == "1";
                _tiene = _tiene && p.Length < 3;
                if (p.Length > 2)
                {
                    _cab?.Mostrar(false);
                    _t = null;
                    _clave = null;
                }
                break;
            case "red":
                {
                    var yo = LocalPlayer.Entity;
                    var enc = yo != null && BoltNetwork.isRunning ? BoltNetwork.FindEntity(yo.networkId) : null;
                    RLog.Msg($"[RideableHorse] red: servidor {BoltNetwork.isServer} cliente {BoltNetwork.isClient} mi entidad {(yo != null ? yo.networkId.Packed : 0)} encontrada {enc != null && enc.Pointer == yo.Pointer}");
                }
                RLog.Msg($"[RideableHorse] red: mundo {Mundo():x8} corriendo {BoltNetwork.isRunning} | {Red.Resumen} | perdidos {PaquetePerdido.Cuantos} | enviados {Enviados} | tirón máx {Ajeno.Tiron:F1} m/s, desfase máx {Ajeno.Desfase:F2} m | ajenos {string.Join(" ; ", System.Linq.Enumerable.Select(Ajeno.Todos.Values, a => a.Resumen()))}");
                Enviados = 0;
                Ajeno.Tiron = Ajeno.Desfase = 0f;
                break;
            case "guardainv": GuardarInvitado(); break;
            case "muneco":
                {
                    var pre = Bolt.PrefabDatabase.Find(BoltPrefabs.PlayerNetwork);
                    RLog.Msg("[RideableHorse] muneco: " + (pre == null ? "sin prefab" : pre.name));
                    if (pre == null)
                        break;
                    var g = UnityEngine.Object.Instantiate(pre, _pos, Quaternion.identity);
                    var cs = g.GetComponentInChildren<Sons.Multiplayer.Client.CoopPlayerRemoteSetup>(true);
                    var an = cs != null ? cs._playerAnimator : null;
                    RLog.Msg($"[RideableHorse] muneco: remoto {cs != null}, animador {(an != null ? an.name : "-")}, cadera {(an != null && an.transform.Find("Root/Hips/LeftUpLeg/LeftLeg/LeftFoot") != null)}, raíz {(an != null ? an.transform.root.name : "-")}");
                    if (an != null) Ajeno.Muneco = an;
                    g.SetActive(true);
                    break;
                }
            case "cadera":
                {
                    void Ver(string q, Transform raiz, Animator an)
                    {
                        var c = an.transform.Find("Root/Hips");
                        var a = c.Find("LeftUpLeg");
                        var b = c.Find("RightUpLeg");
                        RLog.Msg($"[RideableHorse] cadera {q}: hueso {raiz.InverseTransformPoint(c.position).ToString("F3")} muslos {raiz.InverseTransformPoint((a.position + b.position) * 0.5f).ToString("F3")} yaw raíz {raiz.eulerAngles.y:F0} yaw animador {an.transform.eulerAngles.y:F0} caballo {_yaw:F0}");
                    }
                    RLog.Msg($"[RideableHorse] cadera, peor desvío adelante/atrás: mía {_malMia:F3} ajena {_malAjena:F3}");
                    _malMia = _malAjena = 0f;
                    RLog.Msg($"[RideableHorse] cadera sobre la silla (pendiente {_pitch:F0}): mía {SobreSilla(_piernas.Muslo, _espina, _pos, _pitch, _yaw)} · ajena {string.Join(" ", System.Linq.Enumerable.Select(Ajeno.Todos.Values, o => o.SobreSilla()))}");
                    Ver("mía", LocalPlayer.Transform, LocalPlayer.Animator);
                    if (Ajeno.Muneco != null)
                        Ver("ajena", Ajeno.Muneco.transform.root, Ajeno.Muneco);
                    break;
                }
            case "nomuneco":
                if (Ajeno.Muneco != null)
                {
                    UnityEngine.Object.Destroy(Ajeno.Muneco.transform.root.gameObject);
                    Ajeno.Muneco = null;
                }
                break;
            case "suena":
                RLog.Msg("[RideableHorse] suena " + (p[1] == "relincho" || p[1] == "resoplido"
                ? _son.ProbarPropio(p[1] == "relincho", Cabeza)
                : _son.Probar(p[1], _pos)));
                break;
            case "duro":
                for (int i = 0; i < 4000; i++)
                {
                    float an = i * 2.4f, ra = 3f + i * 0.02f;
                    var q = LocalPlayer.Transform.position + new Vector3(Mathf.Cos(an) * ra, 30f, Mathf.Sin(an) * ra);
                    if (!Physics.Raycast(q, Vector3.down, out RaycastHit hh, 60f, _mascara, QueryTriggerInteraction.Ignore)
                        || hh.normal.y < 0.95f
                        || hh.collider.TryCast<TerrainCollider>() != null)
                        continue;
                    if (hh.collider.bounds.size.x < 2.5f
                        || hh.collider.bounds.size.z < 2.5f
                        || Mathf.Abs(hh.point.y - LocalPlayer.Transform.position.y) > 6f)
                        continue;
                    _pos = hh.point;
                    _hogar = _pos;
                    _enAire = false;
                    RLog.Msg($"[RideableHorse] duro: {hh.collider.name} en {hh.point}");
                    break;
                }
                break;
            case "sonidos":
                RLog.Msg($"[RideableHorse] sonidos: pisadas {_son.Pisadas}, otros {_son.Otros}, suelo duro {_sueloDuro}, energía {_energia:F0}, fallo '{_son.Fallo}'");
                _son.Pisadas = _son.Otros = 0;
                break;
            case "montar": Montar(); break;
            case "bajar": Bajar(); break;
            case "manejar":
                _usarPrueba = true;
                _ejePrueba = new Vector2(F(p[1]), F(p[2]));
                _galopePrueba = p.Length > 3 && p[3] == "1";
                break;
            case "saltar": _saltoPrueba = true; break;
            case "teclado": _usarPrueba = false; break;
            case "asiento":
                _alturaSilla = F(p[1]);
                _atrasSilla = F(p[2]);
                break;
            case "pose":
                _fijoClip = p.Length > 1 ? p[1] : null;
                if (p.Length > 2) _fijoV = F(p[2]);
                break;
            case "materiales": Materiales(); break;
            case "foto": ScreenCapture.CaptureScreenshot(Path.Combine(_dir, p[1] + ".png")); break;
            case "mirar": LocalPlayer.SetLookRotation(Quaternion.Euler(F(p[1]), F(p[2]), 0f)); break;
            case "yo":
                LocalPlayer.SetPosition(Suelo(LocalPlayer.Transform.position + LocalPlayer.Transform.rotation * new Vector3(F(p[1]), 0f, F(p[2])), 3f) + Vector3.up * 0.1f);
                break;
            case "clips": RLog.Msg("[RideableHorse] clips " + _cab.Resumen()); break;
            case "alces":       // cómo están los alces del juego: con su inteligencia y moviéndose
                {
                    var l2 = Sons.Ai.Vail.VailActorManager._instance?._activeActors;
                    int n = 0;
                    for (int i = 0; l2 != null && i < l2.Count; i++)
                    {
                        var a = l2[i];
                        if (a == null || a.TypeId != Sons.Ai.Vail.VailActorTypeId.Moose) continue;
                        n++;
                        RLog.Msg($"[RideableHorse] salvaje {a.UniqueId} en {a.transform.position} a {Vector3.Distance(a.transform.position, LocalPlayer.Transform.position):F1} m, muerto {a._isDead}, vida {a.GetHealth():F0}");
                    }
                    RLog.Msg($"[RideableHorse] alces activos {n}, parches sobre VailActor: {ParchesAlce()}");
                    break;
                }
            case "salvaje":
                Sons.Ai.Vail.VailWorldSimulation.InstantSpawnActor(Sons.Ai.Vail.VailActorTypeId.Moose, Suelo(LocalPlayer.Transform.position + LocalPlayer.Transform.forward * F(p[1]), 20f), Quaternion.identity, Sons.Ai.Vail.State.World, Sons.Areas.AreaMask.None, -1);
                break;
            case "ir":
                _pos = Suelo(LocalPlayer.Transform.position + new Vector3(F(p[1]), 0f, F(p[2])), 60f);
                _enAire = false;
                break;
            case "guardar":     // SOLO en el mundo de prueba 999000001
                {
                    if (!Environment.CommandLine.Contains("999000001") || BoltNetwork.isRunning)
                    {
                        RLog.Warning("[RideableHorse] no es el mundo de prueba");
                        return;
                    }
                    Sons.Save.SaveGameManager.Save(Sons.Save.SaveGameManager.GetSaveFolderForId(Sons.Save.SaveGameType.SinglePlayer, 999000001), "PRUEBA ALCE", false);
                    break;
                }
            case "girar": _yaw = F(p[1]); break;
            case "afuera": Afuera(F(p[1]), F(p[2]), F(p[3]), p[4]); break;
            case "teleyo": LocalPlayer.SetPosition(new Vector3(F(p[1]), F(p[2]), F(p[3]))); break;
            case "huesos": Volcar(); break;
            case "abierto": Abierto(); break;
            case "activar": Config.Activado.Value = p[1] == "1"; break;
            case "comps":
                foreach (var c in LocalPlayer.Animator.GetComponents<Component>())
                    RLog.Msg("[RideableHorse] comp " + c.GetIl2CppType().Name);
                break;
            case "cadena":
                {
                    var sb = new StringBuilder();
                    for (Transform t = _cam.transform; t != null; t = t.parent)
                        sb.Append($"{t.name}{t.localPosition}{(t.position - _asientoAntes)} < ");
                    RLog.Msg("[RideableHorse] cadena cam: " + sb);
                    sb.Clear();
                    for (Transform t = _piernas.Muslo; t != null; t = t.parent)
                        sb.Append($"{t.name}{t.localPosition}{(t.position - _asientoAntes)} < ");
                    RLog.Msg($"[RideableHorse] cadena cuerpo: {sb} | rb interp {LocalPlayer.Rigidbody.interpolation} kin {LocalPlayer.Rigidbody.isKinematic}");
                    break;
                }
            case "tope":        // qué hay delante que lo frena
                {
                    Vector3 d = Quaternion.Euler(0f, _yaw, 0f) * Vector3.forward;
                    if (Physics.SphereCast(_pos + Vector3.up * 1.35f, 0.45f, d, out RaycastHit h, 3f, _mascara, QueryTriggerInteraction.Ignore))
                        RLog.Msg($"[RideableHorse] tope {h.collider.name} < {(h.collider.transform.parent != null ? h.collider.transform.parent.name : "-")} capa {h.collider.gameObject.layer} dist {h.distance:F2} normal {h.normal} tam {h.collider.bounds.size}");
                    if (AlturaSuelo(_pos + d * 0.7f, out float y)) RLog.Msg($"[RideableHorse] escalón {y - _pos.y:F2}");
                    break;
                }
            case "choque":      // ¿el jugador atraviesa al caballo?
                {
                    _pruebaChoque = 150;
                    LocalPlayer.SetPosition(_pos + Quaternion.Euler(0f, _yaw, 0f) * Vector3.right * 2f + Vector3.up * 0.1f);
                    break;
                }
            case "aros": Config.Aros.Value = Comun.Aros.Nombres[int.Parse(p[1])]; break;
            case "fuerza": Comun.Aros.Fuerza = F(p[1]); break;
            case "idioma": Comun.Idioma.Forzar(p[1]); break;
            case "pelaje": Config.Pelaje.Value = Config.Pelajes[int.Parse(p[1])]; break;
            case "otropelaje": CambiarPelaje(); break;
            case "mat":
                {
                    var m = _cab.MatPrueba(p[1] == "crin");
                    RLog.Msg($"[RideableHorse] {m.shader.name} {p[2]} existe {m.HasProperty(p[2])}");
                    if (p.Length == 4)
                        m.SetFloat(p[2], F(p[3]));
                    else if (p.Length > 5)
                        m.SetColor(p[2], new Color(F(p[3]), F(p[4]), F(p[5])));
                    break;
                }
            case "fantasma":
                _fanV = F(p[1]);
                _fanR = p.Length > 2 ? F(p[2]) : 12f;
                _fanC = LocalPlayer.Transform.position;
                _fanA = 0f;
                if (_fanV <= 0f)
                    Ajeno.QuitarTodos();
                break;
            case "pasajero":
                _pasPrueba = p[1] == "1";
                Pasajero.Muneco = _pasPrueba ? Ajeno.Muneco : null;
                if (_pasPrueba)
                    Ajeno.Muneco = null;
                break;
            case "frente":
                if (_detras != 0)
                    LocalPlayer.SetLookRotation(Quaternion.Euler(F(p[1]), Ajeno.Todos[_detras].Yaw + (p.Length > 2 ? F(p[2]) : 0f), 0f));
                break;      // mirar hacia donde va el caballo ajeno
            case "grupa": _grupa = new Vector3(0f, F(p[1]), F(p[2])); break;
            case "atras":
                RLog.Msg($"[RideableHorse] detrás de {_detras}, sobre la silla {(_detras != 0
                ? SobreSilla(_piernas.Muslo, Ajeno.Todos[_detras].Cab.Lomo, Ajeno.Todos[_detras].Pos, Ajeno.Todos[_detras].Pitch, Ajeno.Todos[_detras].Yaw)
                : "-")} | peor desvío: jinete/yo {_malMia:F3} pasajero {_malPas:F3} | peor salto {_saltoYo:F1} m/s | pasajeros {string.Join(" ; ", System.Linq.Enumerable.Select(Pasajero.Todos.Values, x => x.Resumen(_espina, _pos, _pitch, _yaw)))}");
                _saltoYo = _malMia = _malPas = 0f;
                break;
            case "estado": break;
            default: RLog.Warning("[RideableHorse] orden desconocida " + p[0]); return;
        }
        RLog.Msg($"[RideableHorse] orden '{l}' | tiene {_tiene} real {Vivo} fuera {_fuera} montado {_montado} seguir {_seguir} pos {_pos} yaw {_yaw:F0} vel {_velReal:F1} aire {_enAire} | yo {LocalPlayer.Transform.position} ojos {(_cam != null ? _cam.transform.position.ToString() : "-")} suelo {LocalPlayer.FpCharacter.Grounded} agua {LocalPlayer.InWater}");
    }

    // un caballo de otro jugador, inventado: da vueltas y manda sus paquetes con retraso y pérdidas, como por internet
    private float _fanV, _fanR, _fanA, _proxFan, _proxPas, _saltoYo;
    private Vector3 _fanC, _yoAntesP;
    private ushort _fanSec;
    private bool _pasPrueba;
    private readonly List<(float t, EstadoCaballo e)> _colaFan = new();

    private void PasoFantasma()
    {
        float ya = Time.time;
        Vector3 y = LocalPlayer.Transform.position;
        if (_detras != 0)
            _saltoYo = Mathf.Max(_saltoYo, Plano(y - _yoAntesP).magnitude / Dt);
        _yoAntesP = y;
        if (_pasPrueba && ya > _proxPas)
        {
            _proxPas = ya + 1f;
            Ajeno.Recibir(Red.IdaYVuelta(new EstadoCaballo { Dueno = 98, Sec = ++_fanSec, Detras = MiId() }));
        }
        for (int i = 0; i < _colaFan.Count; i++)
            if (ya >= _colaFan[i].t)
            {
                Ajeno.Recibir(_colaFan[i].e);
                _colaFan.RemoveAt(i--);
            }
        if (_fanV <= 0f)
            return;
        _fanA += _fanV / _fanR * Dt;
        if (ya < _proxFan)
            return;
        _proxFan = ya + 1f / 12f;
        if (Random.value < 1f / 12f)
            return;
        Vector3 En(float a) => Suelo(_fanC + new Vector3(Mathf.Sin(a) * _fanR, 0f, Mathf.Cos(a) * _fanR - _fanR), 3f);
        Vector3 a0 = En(_fanA), a1 = En(_fanA + 1.1f / _fanR), a2 = En(_fanA - 1.1f / _fanR);
        Vector3 d = a1 - a2;
        _colaFan.Add((ya + Random.Range(0.06f, 0.14f), Red.IdaYVuelta(new EstadoCaballo { Dueno = 99, Sec = ++_fanSec, Existe = true, Montado = true, Pos = a0, Yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, Pitch = Mathf.Clamp(-Mathf.Atan2(d.y, Plano(d).magnitude) * Mathf.Rad2Deg, -32f, 32f), Vel = _fanV, Energia = 80f, Nombre = "Canela", Pelaje = 5 })));
    }

    private static string ParchesAlce()
    {
        var sb = new StringBuilder();
        foreach (var m in HarmonyLib.Harmony.GetAllPatchedMethods())
            if (m.DeclaringType == typeof(Sons.Ai.Vail.VailActor))
                foreach (var o in HarmonyLib.Harmony.GetPatchInfo(m).Owners)
                    sb.Append($"{m.Name}<{o}> ");
        return sb.Length == 0 ? "ninguno" : sb.ToString();
    }

    private string _fijoClip;
    private int _pruebaChoque;

    /// <summary>Lleva a jugador y montura a un claro llano y despejado del bosque.</summary>
    private void Abierto()
    {
        Vector3 yo = LocalPlayer.Transform.position;
        float mejor = 1e9f;
        Vector3 p = yo;
        for (int i = 0; i < 500; i++)
        {
            Vector3 c = Suelo(yo + new Vector3(Random.Range(-220f, 220f), 60f, Random.Range(-220f, 220f)), 60f);
            float peor = 0f;
            int choques = 0;
            for (int k = 0; k < 12; k++)
            {
                Vector3 d = Quaternion.Euler(0f, k * 30f, 0f) * Vector3.forward;
                if (Physics.SphereCast(c + Vector3.up * 2f, 0.6f, d, out _, 28f, _mascara, QueryTriggerInteraction.Ignore))
                    choques++;
                peor = Mathf.Max(peor, Mathf.Abs(Suelo(c + d * 18f + Vector3.up * 5f, 20f).y - c.y));
            }
            if (c.y < 5f) continue;
            float n = peor + choques * 2f;
            if (n < mejor)
            {
                mejor = n;
                p = c;
            }
        }
        if (_montado) Bajar();
        LocalPlayer.SetPosition(p + Vector3.up * 0.2f);
        _pos = _hogar = p + Vector3.right * 2.5f;
        _enAire = false;
        RLog.Msg($"[RideableHorse] claro en {p}, nota {mejor:F1}");
    }

    private void Materiales()
    {
        foreach (var c in LocalPlayer.GameObject.GetComponentsInChildren<Collider>())
            if (!c.isTrigger && c.enabled)
                RLog.Msg($"[RideableHorse] jugador {c.name} capa {c.gameObject.layer} {LayerMask.LayerToName(c.gameObject.layer)} choca con: " + string.Join(" ", System.Linq.Enumerable.Where(System.Linq.Enumerable.Range(0, 32), x => !Physics.GetIgnoreLayerCollision(x, c.gameObject.layer))));
        var d = new System.Collections.Generic.Dictionary<string, int>();
        foreach (var o in Resources.FindObjectsOfTypeAll<Material>())
        {
            if (o == null || o.shader == null || o.shader.name != "HDRP/Lit") continue;
            string k = string.Join(" ", o.shaderKeywords);
            d.TryGetValue(k, out int n);
            d[k] = n + 1;
        }
        foreach (var k in d) RLog.Msg($"[RideableHorse] HDRP/Lit x{k.Value}: {k.Key}");
    }

    private float _fijoV;
    // cámara externa por unos cuadros para ver al jinete desde fuera
    private GameObject _camFuera;
    private int _cuadrosFuera;
    private string _fotoFuera;

    private void Afuera(float x, float y, float z, string nombre)
    {
        if (_camFuera != null) Destroy(_camFuera);
        _camFuera = new GameObject("CamPrueba");
        var c = _camFuera.AddComponent<Camera>();
        c.fieldOfView = 55f;
        c.depth = 100f;
        c.nearClipPlane = 0.05f;
        c.farClipPlane = 400f;
        c.cullingMask = -1;
        Vector3 _pos = this._pos;
        float _yaw = this._yaw;
        if (Ajeno.Todos.TryGetValue(_detras, out var aj))
        {
            _pos = aj.Pos;
            _yaw = aj.Yaw;
            _camFuera.transform.SetParent(aj.Cab.Raiz.transform, true);
        }
        else if (_montado)
            _camFuera.transform.SetParent(_t, true);
        Quaternion g = Quaternion.Euler(0f, _yaw, 0f);
        _camFuera.transform.position = _pos + g * new Vector3(x, y, z);
        _camFuera.transform.rotation = Quaternion.LookRotation(_pos + g * new Vector3(0f, 1.6f, 0f) - _camFuera.transform.position);
        _cuadrosFuera = 25;
        _fotoFuera = nombre;
    }

    private void PasoFuera()
    {
        if (_camFuera == null) return;
        _cuadrosFuera--;
        if (_cuadrosFuera == 5) ScreenCapture.CaptureScreenshot(Path.Combine(_dir, _fotoFuera + ".png"));
        if (_cuadrosFuera <= 0)
        {
            Destroy(_camFuera);
            _camFuera = null;
        }
    }

    private void Volcar()
    {
        var sb = new StringBuilder();
        var an = LocalPlayer.Animator;
        sb.AppendLine("== JUGADOR humano=" + an.isHuman + " objeto=" + an.name);
        Arbol(an.transform, 0, sb, LocalPlayer.Transform);
        sb.AppendLine("== PARAMETROS JUGADOR");
        foreach (var q in an.parameters) sb.AppendLine(q.name + ":" + q.type);
        File.WriteAllText(Path.Combine(_dir, "RideableHorse_Huesos.txt"), sb.ToString());
    }

    private static void Arbol(Transform t, int n, StringBuilder sb, Transform raiz)
    {
        if (n > 14) return;
        Vector3 l = raiz.InverseTransformPoint(t.position);
        sb.Append(' ', n).Append(t.name).Append("  ").Append($"({l.x:F2},{l.y:F2},{l.z:F2})").AppendLine();
        for (int i = 0; i < t.childCount; i++) Arbol(t.GetChild(i), n + 1, sb, raiz);
    }
}
