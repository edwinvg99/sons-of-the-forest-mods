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
        PasoRuta();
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
            case "trineo": Sonda(p); break;
            case "engancha": AccionTrineo(p.Length > 1); break;
            case "atras_trineo":      // pone la sonda detrás del último
                {
                    Vector3 q = _carga.Punta(_pos, _yaw) - Quaternion.Euler(0f, _yaw, 0f) * Vector3.forward * F(p[1]);
                    q = Suelo(q, 3f);
                    q += Vector3.up * 0.1f;
                    var qr = Quaternion.Euler(0f, _yaw + F(p[2]), 0f);
                    _sonda._rigidbody.position = q;
                    _sonda._rigidbody.rotation = qr;
                    _sonda._rigidbody.velocity = Vector3.zero;
                    _sonda.transform.SetPositionAndRotation(q, qr);
                    break;
                }
            case "falsos":      // tres trineos para el caballo del "otro jugador"
                for (uint i = 0; i < 3; i++)
                {
                    Sonda(new[] { "trineo", "crear", (10 + i * 5).ToString() });
                    Sonda(new[] { "trineo", "llenar", "8" });
                    Convoy.Falsos[101 + i] = _sonda;
                }
                break;
            case "seguir":
                _seguir = p[1] == "1";
                _hogar = _pos;
                break;
            case "alejar":
                Guardarlo();
                _proxRevision = Time.time + F(p[1]);
                break;
            case "limpia":
                _carga.SoltarTodos();
                foreach (var x in UnityEngine.Object.FindObjectsOfType<Sons.Gameplay.LogSledController>())
                    if ((x.transform.position - _pos).magnitude < 300f)
                        UnityEngine.Object.Destroy(x.gameObject);
                Convoy.Falsos.Clear();
                break;
            case "rompe": UnityEngine.Object.Destroy(_carga.L[int.Parse(p[1])].T.gameObject); break;
            case "fantrineo":
                _fanIds = new ulong[p.Length - 1];
                {
                    var l3 = System.Linq.Enumerable.ToList(System.Linq.Enumerable.OrderBy(System.Linq.Enumerable.Where(UnityEngine.Object.FindObjectsOfType<Sons.Gameplay.LogSledController>(), x => !Convoy.Ocupados.Contains(x.Pointer)), x => (x.transform.position - _pos).sqrMagnitude));
                    for (int i = 0; i < _fanIds.Length; i++)
                        _fanIds[i] = Convoy.IdDe(l3[int.Parse(p[i + 1])]);
                    RLog.Msg("[RideableHorse] fantasma jala " + string.Join(" ", _fanIds));
                }
                break;
            case "robar":
                Ajeno.Recibir(Red.IdaYVuelta(new EstadoCaballo { Dueno = 1, Sec = 1, Existe = true, Pos = _pos + Vector3.right * 6f, Nombre = "X", Trineos = _carga.Datos(_pos) }));
                break;
            case "guardarmp":   // SOLO la copia temporal alojada
                if (!BoltNetwork.isServer
                    || !System.IO.Directory.Exists(Sons.Save.SaveGameManager.GetSaveFolderForId(Sons.Save.SaveGameType.Multiplayer, 999000111)))
                {
                    RLog.Warning("[RideableHorse] no es la copia");
                    return;
                }
                Sons.Save.SaveGameManager.Save(Sons.Save.SaveGameManager.GetSaveFolderForId(Sons.Save.SaveGameType.Multiplayer, 999000111), "PRUEBA RESCATE", false);
                break;
            case "multitud":    // N jugadores a caballo, cada uno con tres trineos
                _multi = int.Parse(p[1]);
                _sinTri = p.Length > 2;
                if (!_sinTri && Convoy.Falsos.Count == 0)
                    for (uint i = 0; i < _multi * 3; i++)
                    {
                        Sonda(new[] { "trineo", "crear", (12 + i * 2).ToString() });
                        Sonda(new[] { "trineo", "llenar", "8" });
                        Convoy.Falsos[1000 + i] = _sonda;
                    }
                break;
            case "costo":
                _coHasta = Time.time + F(p[1]);
                _coN = 0;
                _coMs = 0;
                break;
            case "ruta":
                _rutaHasta = Time.time + F(p[1]);
                _rutaG = p.Length > 2 && p[2] == "1";
                _rm = new float[8];
                _rn = 0;
                break;
            case "carga":
                RLog.Msg($"[RideableHorse] carga {_carga.L.Count}: " + string.Join(" | ", System.Linq.Enumerable.Select(_carga.L, t => $"pos {t.Pos} real {(t.T.position - t.Pos).magnitude:F3} m inclin {t.Pitch:F0}/{t.Roll:F0} vel {t.Vel:F1} largo {t.Largo:F2} atorado {t.Atorado:F1} id {t.Id}")) + $" troncos {_carga.Troncos} peso {_peso:F2} aguante {Aguante:F2} cerca {_trineoCerca != null} volver {_volver.Count} · ajenos: " + string.Join(" ", System.Linq.Enumerable.Select(Ajeno.Todos.Values, a => $"{a.Nombre}:{a.Carga.L.Count}[{string.Join(" ", System.Linq.Enumerable.Select(a.Carga.L, t => t.Pos + " real " + (t.T.position - t.Pos).magnitude.ToString("F3")))}]")));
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
        if (_multi > 0 && _fanV > 0f && ya >= _proxFan) for (int k = 0; k < _multi; k++)
        {
            float R = 14f + k * 7f, A = _fanA * _fanR / R + k;
            Func<float, Vector3> P = a => Suelo(_fanC + new Vector3(Mathf.Sin(a) * R, 0f, Mathf.Cos(a) * R), 3f);
            var q0 = P(A);
            var tt = new DatoTrineo[3];
            for (int i = 0; i < 3; i++)
            {
                float b = A - (4.1f + i * 4.4f) / R;
                tt[i] = new DatoTrineo { Id = (ulong)(1000 + k * 3 + i), Rel = P(b) - q0, Yaw = b * Mathf.Rad2Deg + 90f };
            }
            _colaFan.Add((ya + Random.Range(0.06f, 0.14f), Red.IdaYVuelta(new EstadoCaballo { Dueno = (ulong)(200 + k), Trineos = _sinTri ? Convoy.Ninguno : tt, Sec = (ushort)(_fanSec + 1), Existe = true, Montado = true, Pos = q0, Yaw = A * Mathf.Rad2Deg + 90f, Vel = _fanV, Energia = 80f, Nombre = "J" + k, Pelaje = (byte)(k % 6) })));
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
        _colaFan.Add((ya + Random.Range(0.06f, 0.14f), Red.IdaYVuelta(new EstadoCaballo { Dueno = 99, Trineos = FanTri(a0), Sec = ++_fanSec, Existe = true, Montado = true, Pos = a0, Yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, Pitch = Mathf.Clamp(-Mathf.Atan2(d.y, Plano(d).magnitude) * Mathf.Rad2Deg, -32f, 32f), Vel = _fanV, Energia = 80f, Nombre = "Canela", Pelaje = 5 })));
    }

    // ---------------------------------------------------------------- trineo de troncos
    private float _rutaHasta, _rutaMs;
    private bool _rutaG;
    private float[] _rm = new float[8];
    private int _rn;
    private Vector3 _rutaMeta;

    /// <summary>Maneja solo por el bosque y mide: qué tan lejos queda el trineo, si se hunde, si brinca.</summary>
    private void PasoRuta()
    {
        if (_rutaHasta <= 0f) return;
        if (Time.time > _rutaHasta)
        {
            _rutaHasta = 0f;
            _usarPrueba = true;
            _ejePrueba = Vector2.zero;
            RLog.Msg($"[RideableHorse] ruta: cuadros {_rn}, separación máx {_rm[0]:F2} m, hundido/levantado máx {_rm[1]:F2} m, brinco máx {_rm[2]:F2} m, giro máx {_rm[3]:F0} °/s, dentro de algo {_rm[4] * 100f / Mathf.Max(1, _rn):F1} %, código {_rm[5] / Mathf.Max(1, _rn):F3} ms, vel máx {_rm[6]:F1}");
            return;
        }
        _usarPrueba = true;
        _galopePrueba = _rutaG;
        if ((_rutaMeta - _pos).magnitude < 8f
        || Random.value < 0.002f
        || _rutaMeta == Vector3.zero
        || (Mathf.Abs(_velReal) < 0.3f && Random.value < 0.02f))
            _rutaMeta = _pos + new Vector3(Random.Range(-60f, 60f), 0f, Random.Range(-60f, 60f));
        float obj = Mathf.Atan2(_rutaMeta.x - _pos.x, _rutaMeta.z - _pos.z) * Mathf.Rad2Deg, d = Mathf.DeltaAngle(_yaw, obj);
        if (Bloqueado(Quaternion.Euler(0f, _yaw, 0f) * Vector3.forward, 3f, out _))
            d = 90f;
        _ejePrueba = new Vector2(Mathf.Clamp(d / 20f, -1f, 1f), 1f);
    }

    private readonly Dictionary<IntPtr, (Vector3, float)> _ra = new();

    private void MedirRuta(float ms)
    {
        if (_rutaHasta <= 0f || Time.time > _rutaHasta)
            return;
        _rn++;
        _rm[5] += ms;
        _rm[6] = Mathf.Max(_rm[6], _velReal);
        Vector3 h = _pos - Quaternion.Euler(0f, _yaw, 0f) * Vector3.forward * 1.25f;
        foreach (var t in _carga.L)
        {
            _rm[0] = Mathf.Max(_rm[0], Plano(h - t.Pos).magnitude);
            if (AlturaSuelo(t.Pos, out float y))
                _rm[1] = Mathf.Max(_rm[1], Mathf.Abs(y - t.Pos.y));
            if (_ra.TryGetValue(t.C.Pointer, out var a))
            {
                _rm[2] = Mathf.Max(_rm[2], (t.Pos - a.Item1).magnitude);
                _rm[3] = Mathf.Max(_rm[3], Mathf.Abs(Mathf.DeltaAngle(a.Item2, t.Yaw)) / Dt);
            }
            _ra[t.C.Pointer] = (t.Pos, t.Yaw);
            if (Physics.CheckSphere(t.Pos + Vector3.up * 0.9f, 0.35f, _mascara, QueryTriggerInteraction.Ignore))
                _rm[4]++;
            h = t.Pos - t.Rot * Vector3.forward * 1.5f;
        }
    }

    private Sons.Gameplay.LogSledController _sonda;

    private void Sonda(string[] p)
    {
        if (p[1] == "crear")
        {
            var recs = Sons.Crafting.Structures.ScrewStructureManager._instance._database.Recipes;
            for (int i = 0; i < recs.Count; i++)
            {
                var r = recs[i];
                var pre = r.CompletedStructurePrefab;
                if (pre == null || pre.GetComponentInChildren<Sons.Gameplay.LogSledController>(true) == null)
                    continue;
                Vector3 d = Suelo(LocalPlayer.Transform.position + Plano(LocalPlayer.Transform.forward).normalized * (p.Length > 2 ? F(p[2]) : 5f), 3f) + Vector3.up * 0.3f;
                RLog.Msg($"[RideableHorse] trineo receta {r.Id} '{r.Name}' '{r.DisplayName}' prefab {pre.name} bolt {r.BoltPrefabId}");
                GameObject g = BoltNetwork.isRunning
                    ? BoltNetwork.Instantiate(pre, d, LocalPlayer.Transform.rotation).gameObject
                    : UnityEngine.Object.Instantiate(pre, d, LocalPlayer.Transform.rotation);
                {
                    var be = g.GetComponent<BoltEntity>();
                    RLog.Msg($"[RideableHorse] creado {g.name} entidad {(be != null
                    ? be.isAttached + " " + be.prefabId.Value + " " + (be.isAttached ? be.networkId.Packed : 0)
                    : "no")}");
                }
                g.SetActive(true);
                g.GetComponentInChildren<Sons.Crafting.Structures.ScrewStructureWithStorageMobile>(true)?.SetRecipe(r);
                _sonda = g.GetComponentInChildren<Sons.Gameplay.LogSledController>(true);
                break;
            }
        }
        if (_sonda == null || p[1] == "cerca")
        {
            float m = 1e9f;
            foreach (var x in UnityEngine.Object.FindObjectsOfType<Sons.Gameplay.LogSledController>())
            {
                float q = (x.transform.position - LocalPlayer.Transform.position).magnitude;
                RLog.Msg($"[RideableHorse] trineo {x.name} a {q:F1} m");
                if (q < m)
                {
                    m = q;
                    _sonda = x;
                }
            }
        }
        if (_sonda == null)
        {
            RLog.Msg("[RideableHorse] sin trineo");
            return;
        }
        var c = _sonda;
        var rb = c._rigidbody;
        if (p[1] == "llenar")
        {
            var g = p.Length > 3 && p[3] == "piedra" ? c._stonesLayoutItemGroup
            : p.Length > 3 && p[3] == "roca" ? c._rocksLayoutItemGroup
            : c._logsLayoutItemGroup;
            int n = 0;
            for (int i = 0; i < int.Parse(p[2]); i++)
                if (g.TryAddItem(null, g.ItemId, 1))
                    n++;
            g.RefreshItems();
            RLog.Msg($"[RideableHorse] trineo +{n}: {g.GetCurrentCount()}/{g.MaxAmount}");
        }
        if (p[1] == "ver")
        {
            var sb = new StringBuilder();
            void Baja(Transform t, int n)
            {
                Vector3 l = c.transform.InverseTransformPoint(t.position);
                sb.Append(' ', n * 2).Append($"{t.name} L{t.gameObject.layer} {(t.gameObject.activeSelf ? "" : "(apagado) ")}pos {l.ToString("F2")} rot {(Quaternion.Inverse(c.transform.rotation) * t.rotation).eulerAngles.ToString("F0")} |");
                foreach (var k in t.GetComponents<Component>())
                {
                    if (k == null)
                        continue;
                    string y = k.GetIl2CppType().Name;
                    if (y == "Transform")
                        continue;
                    sb.Append(' ').Append(y);
                    var col = k.TryCast<Collider>();
                    if (col != null)
                        sb.Append($"[{(col.isTrigger ? "gatillo " : "")}{(col.enabled ? "" : "apagado ")}c {c.transform.InverseTransformPoint(col.bounds.center).ToString("F2")} t {col.bounds.size.ToString("F2")}]");
                    var mf = k.TryCast<MeshFilter>();
                    if (mf != null && mf.sharedMesh != null)
                        sb.Append($"[{mf.sharedMesh.name} {mf.sharedMesh.bounds.size.ToString("F2")}]");
                }
                sb.AppendLine();
                if (n < 9) for (int i = 0; i < t.childCount; i++) Baja(t.GetChild(i), n + 1);
            }
            Baja(c.transform, 0);
            File.WriteAllText(Path.Combine(_dir, "RideableHorse_Trineo.txt"), sb.ToString());
        }
        if (p[1] == "suave") { rb.isKinematic = p[2] == "1"; }
        var e = c.GetBoltEntity();
        var ss = c._screwStructure;
        RLog.Msg($"[RideableHorse] trineo raíz {c.transform.root.name} obj {c.name} pos {c.transform.position} rot {c.transform.eulerAngles} | masa {rb.mass} kin {rb.isKinematic} grav {rb.useGravity} drag {rb.drag}/{rb.angularDrag} vel {rb.velocity.magnitude:F2} dormido {rb.IsSleeping()} res {rb.constraints} | troncos {c._logsLayoutItemGroup?.GetCurrentCount()}/{c._logsLayoutItemGroup?.MaxAmount} (item {c._logsLayoutItemGroup?.ItemId}) piedras {c._stonesLayoutItemGroup?.GetCurrentCount()}/{c._stonesLayoutItemGroup?.MaxAmount} rocas {c._rocksLayoutItemGroup?.GetCurrentCount()}/{c._rocksLayoutItemGroup?.MaxAmount} lleno {c.GetStorageFullFactor():F2} | conectado yo {c.IsLocalPlayerConnected()} otro {c.IsPlayerConnected()} proxy {c.IsClientProxy} volcado {c.IsFlipped()} | entidad {(e != null && e.isAttached ? e.networkId.Packed.ToString() : "-")} | jugador en {c.transform.InverseTransformPoint(c.PlayerAttachPoint.position).ToString("F2")} pivote {c.transform.InverseTransformPoint(c.PushPivot.position).ToString("F2")} capas suelo {(int)c.GetGroundCollisionMask():x}");
    }

    private ulong[] _fanIds = Array.Empty<ulong>();

    private DatoTrineo[] FanTri(Vector3 cab)
    {
        var t = new DatoTrineo[_fanIds.Length];
        for (int i = 0; i < t.Length; i++)
        {
            float a = _fanA - (4.1f + i * 4.4f) / _fanR;
            Vector3 q = Suelo(_fanC + new Vector3(Mathf.Sin(a) * _fanR, 0f, Mathf.Cos(a) * _fanR - _fanR), 3f);
            t[i] = new DatoTrineo { Id = _fanIds[i], Rel = q - cab, Yaw = a * Mathf.Rad2Deg + 90f };
        }
        return t;
    }

    private bool _sinTri;
    private int _multi, _coN;
    private float _coHasta;
    private double _coMs;
    private readonly System.Diagnostics.Stopwatch _coR = new();

    partial void Costo(bool empieza)
    {
        if (_coHasta <= 0f)
            return;
        if (empieza)
        {
            _coR.Restart();
            return;
        }
        _coMs += _coR.Elapsed.TotalMilliseconds;
        _coN++;
        if (Time.time > _coHasta)
        {
            RLog.Msg($"[RideableHorse] costo {_coMs / _coN * 2:F3} ms por cuadro, {_coN / 2} cuadros, {Ajeno.Todos.Count} ajenos, FPS {1f / Time.smoothDeltaTime:F0}");
            _coHasta = 0f;
        }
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
