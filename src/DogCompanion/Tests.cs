// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved. No copiar, resubir ni usar para entrenar IA / Do not copy, re-upload or use to train AI.
// Modo de pruebas (solo si existe UserData\Candy_Pruebas.txt): órdenes por archivo, fotos y mediciones.
using System;
using Sons.Items.Core;
using System.Globalization;
using System.IO;
using System.Linq;
using RedLoader;
using Sons.Ai.Vail;
using TheForest.Utils;
using UnityEngine;

namespace DogCompanion;

public partial class Compania
{
    private bool _pruebas;
    private float _proxOrden;
    private string _dir;
    private GameObject _camFuera;
    private int _cuadros;
    private string _foto;
    private Vector3 _camLocal;
    private float _miraAlto = 0.45f;
    private string _fijo;
    private float _fijoF;
    private float _medir, _suma;
    private int _n;
    private double _ticks;
    private int _nt;
    private bool _cronometro;

    partial void IniciarPruebas()
    {
        _dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "UserData"));
        _pruebas = File.Exists(Path.Combine(_dir, "Candy_Pruebas.txt"));
        if (_pruebas) RLog.Msg("[Dog] Modo de pruebas activo.");
    }

    private void LateUpdate()
    {
        if (!_pruebas || !EnMundo) return;
        if (_fijo != null && Viva) _perra.Fijar(_fijo, _fijoF);
        if (_camFuera == null) return;
        ColocarCam();
        _cuadros--;
        if (_cuadros == 5) ScreenCapture.CaptureScreenshot(Path.Combine(_dir, _foto + ".png"));
        if (_cuadros <= 0)
        {
            Destroy(_camFuera);
            _camFuera = null;
        }
    }

    private void ColocarCam()
    {
        Quaternion g = Quaternion.Euler(0f, _yaw, 0f);
        _camFuera.transform.position = _pos + g * _camLocal;
        _camFuera.transform.rotation = Quaternion.LookRotation(_pos + Vector3.up * _miraAlto - _camFuera.transform.position);
    }

    /// <summary>En el menú, con la lista de partidas abierta: abre SOLO la ranura que se llama como mi mundo de prueba. Nunca toca el botón de borrar.</summary>
    partial void OrdenMenu()
    {
        if (!_pruebas || Time.unscaledTime < _proxOrden) return;
        _proxOrden = Time.unscaledTime + 0.3f;
        string f = Path.Combine(_dir, "Candy_Orden.txt");
        if (!File.Exists(f) || File.ReadAllText(f).Trim() != "abrirprueba")
            return;
        File.Delete(f);
        var son = UnityEngine.Object.FindObjectsOfType<UnityEngine.UI.Button>().Where(b => b.name == "BlackBackground" && b.transform.parent != null && b.transform.parent.name.StartsWith("SavedSlot")
            && b.transform.parent.GetComponentsInChildren<TMPro.TMP_Text>(true).Any(t => t.text != null && t.text.Trim().Equals("PRUEBA ALCE", StringComparison.OrdinalIgnoreCase))).ToList();
        RLog.Msg($"[Dog] ranuras de prueba: {son.Count}");
        if (son.Count == 1)
            son[0].onClick.Invoke();
        else
            foreach (var b in UnityEngine.Object.FindObjectsOfType<UnityEngine.UI.Button>().Where(b => b.name == "BlackBackground"))
                RLog.Msg("[Dog] ranura: " + string.Join(" | ", b.transform.parent.GetComponentsInChildren<TMPro.TMP_Text>(true).Select(t => t.text)));
    }

    private float _camV, _camHasta, _camGiro, _camYaw, _dMax, _dMin, _salto;
    private Vector3 _antesP;

    partial void RevisarOrdenes()
    {
        if (!_pruebas) return;
        if (_camHasta > 0f)     // pasea al jugador a pie y mide cómo lo sigue
        {
            var j = LocalPlayer.Transform;
            _camYaw += _camGiro * Dt;
            Vector3 paso = Quaternion.Euler(0f, _camYaw, 0f) * Vector3.forward;
            LocalPlayer.SetPosition(Suelo(j.position + paso * _camV * Dt, 1.5f) + Vector3.up * 0.05f);
            LocalPlayer.Rigidbody.velocity = Vector3.zero;
            float d = Plano(_pos - j.position).magnitude;
            _dMax = Mathf.Max(_dMax, d);
            _dMin = Mathf.Min(_dMin, d);
            _salto = Mathf.Max(_salto, Plano(_pos - _antesP).magnitude / Dt);
            _antesP = _pos;
            if (Time.time > _camHasta)
            {
                _camHasta = 0f;
                RLog.Msg($"[Dog] media a pie {_camV} m/s: distancia {_dMin:F1} a {_dMax:F1} m, velocidad máxima de ella {_salto:F1} m/s");
            }
        }
        if (_medir > 0f)
        {
            _medir -= Time.unscaledDeltaTime;
            _suma += Time.unscaledDeltaTime;
            _n++;
            if (_medir <= 0f)
            {
                RLog.Msg($"[Dog] media {_n / _suma:F1} FPS en {_n} cuadros | mod {(_nt > 0 ? _ticks / _nt : 0):F3} ms por cuadro | viva {Viva} visible {_perra?.SeVe}");
                _cronometro = false;
            }
        }
        if (Time.unscaledTime < _proxOrden) return;
        _proxOrden = Time.unscaledTime + 0.2f;
        string f = Path.Combine(_dir, "Candy_Orden.txt");
        if (!File.Exists(f)) return;
        string[] ls;
        try
        {
            ls = File.ReadAllLines(f);
            File.Delete(f);
        }
        catch { return; }
        foreach (var l in ls)
        {
            try
            {
                Orden(l.Trim());
            }
            catch (Exception ex)
            {
                RLog.Warning($"[Dog] orden '{l}': {ex}");
            }
        }
    }

    private long _t0;

    partial void Medir(bool fin)
    {
        if (!_cronometro)
            return;
        long t = System.Diagnostics.Stopwatch.GetTimestamp();
        if (!fin)
        {
            _t0 = t;
            return;
        }
        _ticks += (t - _t0) * 1000.0 / System.Diagnostics.Stopwatch.Frequency;
        _nt++;
    }

    private static float F(string s) => float.Parse(s, CultureInfo.InvariantCulture);

    private void Orden(string l)
    {
        if (l.Length == 0) return;
        var p = l.Split(' ');
        Transform yo = LocalPlayer.Transform;
        switch (p[0])
        {
            case "accion": Accion(); break;
            case "modo": CambiarModo(); break;
            case "descansar": Descansar(); break;
            case "postura": CambiarPostura(Enum.Parse<Postura>(p[1]), p.Length > 2 ? F(p[2]) : 60f); break;
            case "fijar":
                _fijo = p.Length > 1 ? p[1] : null;
                if (p.Length > 2) _fijoF = F(p[2]);
                break;
            case "aqui":
                _pos = Suelo(yo.position + yo.rotation * new Vector3(F(p[1]), 0f, F(p[2])), 3f);
                _yaw = _yawAntes = p.Length > 3 ? yo.eulerAngles.y + F(p[3]) : _yaw;
                _vel = 0f;
                break;
            case "yo":
                LocalPlayer.SetPosition(Suelo(yo.position + yo.rotation * new Vector3(F(p[1]), 0f, F(p[2])), 3f) + Vector3.up * 0.1f);
                break;
            case "ir":
                LocalPlayer.SetPosition(Suelo(new Vector3(F(p[1]), F(p[2]), F(p[3])), 4f) + Vector3.up * 0.1f);
                LocalPlayer.Rigidbody.velocity = Vector3.zero;
                break;
            case "abre": LocalPlayer.Inventory.Open(); break;
            case "cierra": LocalPlayer.Inventory.Close(); break;
            case "calado": Calado = F(p[1]); break;
            case "hora": Sons.Environment.TimeOfDayHolder.SetDirect(-1, int.Parse(p[1]), 0, 0, 0, true); break;
            case "rueda":
                _posturaHasta = 0f;
                _paseando = false;
                break;      // elige otra pose ya
            case "vista":
                RLog.Msg($"[Dog] vista {LocalPlayer.CurrentView} controlable {Controlable} hora {Sons.Environment.TimeOfDayHolder.GetTimeOfDay().Hours}");
                break;
            case "mirar": LocalPlayer.SetLookRotation(Quaternion.Euler(F(p[1]), F(p[2]), 0f)); break;
            case "miralaA":
                {
                    var h = _pos + Vector3.up * 0.5f - _cam.transform.position;
                    LocalPlayer.SetLookRotation(Quaternion.LookRotation(h));
                    break;
                }
            case "foto": ScreenCapture.CaptureScreenshot(Path.Combine(_dir, p[1] + ".png")); break;
            case "afuera":
                if (_camFuera != null)
                    Destroy(_camFuera);
                _camFuera = new GameObject("CamPrueba");
                var c = _camFuera.AddComponent<Camera>();
                c.fieldOfView = 45f;
                c.depth = 100f;
                c.nearClipPlane = 0.05f;
                c.farClipPlane = 400f;
                c.cullingMask = -1;
                _camLocal = new Vector3(F(p[1]), F(p[2]), F(p[3]));
                _miraAlto = p.Length > 5 ? F(p[5]) : 0.45f;
                _foto = p[4];
                _cuadros = 25;
                ColocarCam();
                break;
            case "espejo":
                _espejo = p[1] == "1";
                if (!_espejo)
                {
                    Ajena.Real = null;
                    _cola.Clear();
                }
                Enviados = 0;
                Ajena.Tiron = Ajena.Desfase = 0f;
                break;
            case "invitado":
                _comoInvitado = p[1] == "1";
                if (_comoInvitado)
                {
                    Ocultar();
                    _tiene = false;
                    _clave = null;
                }
                break;
            case "guardainv": GuardarInvitado(); break;
            case "red":
                RLog.Msg($"[Dog] red: mundo {Mundo():x8} corriendo {BoltNetwork.isRunning} | {Red.Resumen} | enviados {Enviados} | tirón máx {Ajena.Tiron:F1} m/s, desfase máx {Ajena.Desfase:F2} m | ajenas {string.Join(" ; ", Ajena.Todas.Values.Select(a => a.Resumen()))}");
                Enviados = 0;
                Ajena.Tiron = Ajena.Desfase = 0f;
                break;
            case "suena": _son.Decir(Enum.Parse<Voz>(p[1])); break;
            case "sonidos":
                RLog.Msg($"[Dog] sonidos: banco {Sonidos.Contar()}| dichos {_son.Dichos} pisadas {_son.Pisadas} volumen juego {SonsSdk.SoundTools.SfxVolume:F2} fallo '{_son.Fallo}'");
                _son.Dichos = _son.Pisadas = 0;
                break;
            case "poner":
                VailWorldSimulation.InstantSpawnActor(Enum.Parse<VailActorTypeId>(p[1]), Suelo(yo.position + yo.forward * F(p[2]), 20f), Quaternion.identity, State.World, Sons.Areas.AreaMask.None, -1);
                break;
            case "actores": case "matar": case "quitar": Actores(p); break;
            case "mat":
                {
                    var m = _perra.Mats(p[1] == "pelo");
                    if (p.Length < 4)
                    {
                        RLog.Msg($"[Dog] {p[2]} = {(m.HasProperty(p[2]) ? m.GetFloat(p[2]) : float.NaN)} cola {m.renderQueue} claves {string.Join(" ", m.shaderKeywords)}");
                        break;
                    }
                    m.SetFloat(p[2], F(p[3]));
                    break;
                }
            case "sombras":     // materiales del juego que recortan por transparencia
                {
                    var d = new System.Collections.Generic.Dictionary<string, (int n, string ej)>();
                    foreach (var m in Resources.FindObjectsOfTypeAll<Material>())
                    {
                        if (m == null || m.shader == null)
                            continue;
                        string kw = string.Join(" ", m.shaderKeywords);
                        if (!kw.Contains("ALPHATEST")
                        && !m.shader.name.ToLower().Contains("hair")
                        && !m.shader.name.ToLower().Contains("fur"))
                            continue;
                        string k = m.shader.name + " | " + kw;
                        d.TryGetValue(k, out var v);
                        d[k] = (v.n + 1, m.name);
                    }
                    foreach (var k in d.OrderByDescending(x => x.Value.n))
                        RLog.Msg($"[Dog] x{k.Value.n} {k.Key} | ej {k.Value.ej}");
                    break;
                }
            case "ficha":       // propiedades de un material del juego
                foreach (var m in Resources.FindObjectsOfTypeAll<Material>())
                {
                    if (m == null || m.name != string.Join(" ", p.Skip(1)))
                        continue;
                    var sh = m.shader;
                    RLog.Msg($"[Dog] {m.name} {sh.name} cola {m.renderQueue} claves {string.Join(" ", m.shaderKeywords)}");
                    for (int i = 0; i < sh.GetPropertyCount(); i++)
                    {
                        string q = sh.GetPropertyName(i);
                        var t = sh.GetPropertyType(i).ToString();
                        RLog.Msg($"[Dog]   {q} {t} {(t == "Texture" ? (m.GetTexture(q) != null ? m.GetTexture(q).name : "-")
                        : t == "Color" ? m.GetColor(q).ToString()
                        : t == "Vector" ? m.GetVector(q).ToString()
                        : m.GetFloat(q).ToString())}");
                    }
                    break;
                }
                break;
            case "color": _perra.Mats(p[1] == "pelo").SetColor(p[2], new Color(F(p[3]), F(p[4]), F(p[5]))); break;
            case "pase": _perra.Mats(p[1] == "pelo").SetShaderPassEnabled(p[2], p[3] == "1"); break;
            case "movvec":
                _perra.Rend(true).motionVectorGenerationMode = (MotionVectorGenerationMode)int.Parse(p[1]);
                break;
            case "claro": _perra.Rend(p[1] == "pelo").enabled = p[2] == "1"; break;
            case "agua":        // lleva a jugador y perra a una orilla honda cercana
                {
                    Vector3 y0 = yo.position;
                    float mejor = 1e9f;
                    Vector3 q = y0;
                    float niv = 0f;
                    int hay = 0;
                    for (int i = 0; i < 6000; i++)
                    {
                        float an = i * 2.4f, ra = Mathf.Sqrt(i) * 7f;
                        var t = Suelo(y0 + new Vector3(Mathf.Cos(an) * ra, 40f, Mathf.Sin(an) * ra), 60f);
                        float w = NivelAgua(t);
                        if (float.IsNaN(w) || w - t.y < F(p[1]) || w - t.y > 6f)
                            continue;
                        hay++;
                        if (ra < mejor)
                        {
                            mejor = ra;
                            q = t;
                            niv = w;
                        }
                    }
                    RLog.Msg($"[Dog] agua: capas {_capaAgua:x} mar {Sons.Physics.WaterLevelSensor.GetOceanSeaLevel():F1} | {hay} puntos, el más cercano a {mejor:F0} m en {q}, superficie {niv:F1}");
                    if (hay == 0)
                        break;
                    LocalPlayer.SetPosition(new Vector3(q.x, niv + 0.3f, q.z));
                    _pos = q + Vector3.right * 4f;
                    _enAire = false;
                    break;
                }
            case "cueva": _cuevaPrueba = p[1] == "1"; break;
            case "camina":
                _camV = F(p[1]);
                _camHasta = Time.time + F(p[2]);
                _camGiro = p.Length > 3 ? F(p[3]) : 0f;
                _camYaw = yo.eulerAngles.y;
                _dMax = 0f;
                _dMin = 99f;
                _salto = 0f;
                _antesP = _pos;
                break;
            case "limpia":
                _presa = null;
                _alertaHasta = 0f;
                break;
            case "avisos":
                Config.Avisos.Value = p[1] == "1";
                _alertaHasta = 0f;
                break;
            case "volumen": Config.Volumen.Value = F(p[1]); break;
            case "medir":
                _medir = F(p[1]);
                _suma = 0f;
                _n = 0;
                _ticks = 0;
                _nt = 0;
                _cronometro = true;
                break;
            case "guardar":     // SOLO en el mundo de prueba 999000001
                if (!Environment.CommandLine.Contains("999000001")
                    || BoltNetwork.isRunning && !BoltNetwork.IsSinglePlayer)
                {
                    RLog.Warning("[Dog] no es el mundo de prueba");
                    return;
                }
                Sons.Save.SaveGameManager.Save(Sons.Save.SaveGameManager.GetSaveFolderForId(Sons.Save.SaveGameType.SinglePlayer, 999000001), "PRUEBA ALCE", false);
                break;
            case "pedir": Pedir(); break;
            case "encargo":
                RLog.Msg($"[Dog] encargo {_encargo} {(_cosa != null
                ? $"a {Plano(_cosa.transform.position - _pos).magnitude:F1} m, alto {_cosa.transform.position.y - _pos.y:F1}, quedan {_cosaHasta - Time.time:F0} s"
                : "")} dist {Plano(LocalPlayer.Transform.position - _pos).magnitude:F1} faltan {_porTraer.Count} traídos {_traidos} no alcanza {_noAlcanza} lleno {_lleno} en la boca {_idBoca} {(_enBoca != null ? _enBoca.GetComponentsInChildren<MeshRenderer>().Length + " piezas" : "-")} del otro PC: {Ajena.Bocas} fallo '{Cosas.Fallo}' aviso '{_aviso}'");
                break;
            case "cosas":       // qué se puede recoger cerca
                {
                    var sw0 = System.Diagnostics.Stopwatch.StartNew();
                    var cols = Physics.OverlapSphere(yo.position, 45f, 1 << 28, QueryTriggerInteraction.Collide);
                    double ms0 = sw0.Elapsed.TotalMilliseconds;
                    var hs = new System.Collections.Generic.HashSet<IntPtr>();
                    foreach (var c0 in cols)
                    {
                        var q = c0.GetComponentInParent<Sons.Gameplay.PickUp>();
                        if (q != null)
                            hs.Add(q.Pointer);
                    }
                    RLog.Msg($"[Dog] por capa: {cols.Length} cuerpos, {hs.Count} objetos en {ms0:F1} + {sw0.Elapsed.TotalMilliseconds - ms0:F1} ms");
                    var sw = System.Diagnostics.Stopwatch.StartNew();
                    var l3 = UnityEngine.Object.FindObjectsOfType<Sons.Gameplay.PickUp>();
                    RLog.Msg($"[Dog] {l3.Length} objetos en {sw.Elapsed.TotalMilliseconds:F1} ms");
                    foreach (var q in l3.Where(x => x != null).OrderBy(x => Vector3.Distance(x.transform.position, yo.position)).Take(p.Length > 1 ? int.Parse(p[1]) : 15))
                        RLog.Msg($"[Dog] {(Sirve(q) ? "sí" : "NO")} {q._itemId} {Cosas.Nombre(q)} a {Vector3.Distance(q.transform.position, yo.position):F1} m alto {q.transform.position.y - yo.position.y:F1} tengo {LocalPlayer.Inventory.AmountOf(q._itemId)}/{LocalPlayer.Inventory.GetMaxAmountOf(q._itemId)} flecha {Cosas.EsFlecha(q._itemId)} cuerpo {q._needsFullBodyInteraction} | {q.name} activo {q.gameObject.activeInHierarchy} enc {q.enabled} recogido {q._isCollected} des {q._isBeingDestroyed} apag {q._forceDisabled} inf {q._infinite} capa {q.gameObject.layer}");
                    RLog.Msg($"[Dog] en 45 m: {l3.Count(x => x != null && Vector3.Distance(x.transform.position, yo.position) < 45f)}, sin cuerpo en la capa: {string.Join(", ", l3.Where(x => x != null && Vector3.Distance(x.transform.position, yo.position) < 43f && !hs.Contains(x.Pointer)).Take(8).Select(x => x.name))}");
                    break;
                }
            case "mirarcosa":
                {
                    var q = UnityEngine.Object.FindObjectsOfType<Sons.Gameplay.PickUp>().Where(x => Sirve(x)
                    && (p.Length < 2 || x._itemId == int.Parse(p[1]))
                    && Vector3.Distance(x.transform.position, yo.position) > 4f).OrderBy(x => Vector3.Distance(x.transform.position, yo.position)).FirstOrDefault();
                    if (q == null)
                    {
                        RLog.Msg("[Dog] nada");
                        break;
                    }
                    LocalPlayer.SetLookRotation(Quaternion.LookRotation(q.transform.position - _cam.transform.position));
                    RLog.Msg($"[Dog] miro {q.name} {q._itemId} a {Vector3.Distance(q.transform.position, yo.position):F1} m");
                    break;
                }
            case "tira":        // deja objetos del juego alrededor: tira id cantidad distancia
                {
                    var pre = ItemDatabaseManager.ItemById(int.Parse(p[1]))?.PickupPrefab;
                    if (pre == null)
                    {
                        RLog.Msg("[Dog] sin prefab");
                        break;
                    }
                    for (int i = 0; i < int.Parse(p[2]); i++)
                    {
                        var g0 = UnityEngine.Object.Instantiate(pre.gameObject, Suelo(yo.position + Quaternion.Euler(0f, yo.eulerAngles.y + (i - 1) * 14f, 0f) * Vector3.forward * F(p[3]), 3f) + Vector3.up * 0.15f, Quaternion.Euler(80f, i * 50f, 0f));
                        g0.SetActive(true);
                    }
                    break;
                }
            case "pelaje": Config.Pelaje.Value = Perra.NombreDe(int.Parse(p[1])); break;
            case "otropelaje": CambiarPelaje(); break;
            case "collar": Config.Collar.Value = Comun.Aros.Nombres[int.Parse(p[1])]; break;
            case "fuerza": Comun.Aros.Fuerza = F(p[1]); break;
            case "nebula":   // nebula [mod]: abre la página Mods de Nebula en ese mod; "nebula cierra"
                {
                    var menu = HarmonyLib.AccessTools.TypeByName("NebulaMenu.Menu");
                    object inst = HarmonyLib.AccessTools.Field(menu, "Instance").GetValue(null);
                    if (p.Length > 1 && p[1] == "cierra")
                    {
                        HarmonyLib.AccessTools.Method(menu, "SetOpen").Invoke(inst, new object[] { false });
                        break;
                    }
                    var pags = (string[])HarmonyLib.AccessTools.Field(menu, "Pages").GetValue(null);
                    int i = Array.FindIndex(pags, x => x.ToLowerInvariant().Contains("mods"));
                    var nm = HarmonyLib.AccessTools.TypeByName("AjustesHUD.NebulaMods");
                    HarmonyLib.AccessTools.Field(nm, "_sel").SetValue(null, p.Length > 1 ? p[1] : null);
                    HarmonyLib.AccessTools.Field(nm, "_enDetalle").SetValue(null, p.Length > 1);
                    HarmonyLib.AccessTools.Method(menu, "TestOpen").Invoke(inst, new object[] { i });
                    RLog.Msg($"[Dog] nebula página {i} de {string.Join(",", pags)}");
                    break;
                }
            case "nombre": Config.Nombre.Value = l.Substring(7); break;
            case "forma":       // qué trae cada modelo de un objeto
                {
                    var d = ItemDatabaseManager.ItemById(int.Parse(p[1]));
                    foreach (var (n, q) in new[] { ("pickup", d.PickupPrefab), ("prop", d.PropPrefab), ("held", d.HeldPrefab) })
                    {
                        Cosas.Fallo = "";
                        if (q == null)
                        {
                            RLog.Msg($"[Dog] {n}: nada");
                            continue;
                        }
                        var g = Cosas.Copia(q);
                        var mr = q.GetComponentsInChildren<MeshRenderer>(true);
                        var lo = q.GetComponentInChildren<LODGroup>(true);
                        RLog.Msg($"[Dog] {n}: {q.name} activo {q.gameObject.activeSelf} renderers {mr.Length} mallas {mr.Count(x => x.GetComponent<MeshFilter>()?.sharedMesh != null)} lod {(lo != null ? lo.lodCount.ToString() : "-")} copia {(g != null ? g.GetComponentsInChildren<MeshRenderer>().Length + " piezas" : "null")} fallo '{Cosas.Fallo}'");
                        if (g != null)
                            Destroy(g);
                    }
                    var z = Cosas.DeId(int.Parse(p[1]));
                    RLog.Msg($"[Dog] DeId {(z != null)} '{Cosas.Fallo}'");
                    if (z != null)
                        Destroy(z);
                    break;
                }
            case "idioma": Comun.Idioma.Forzar(p[1]); break;
            case "estado": break;
            default: RLog.Warning("[Dog] orden desconocida " + p[0]); return;
        }
        RLog.Msg($"[Dog] '{l}' | tiene {_tiene} viva {Viva} seguir {_seguir} dist {Plano(_pos - yo.position).magnitude:F1} pos {_pos} yo {yo.position} | yo {_velYo:F1} m/s ella {_velReal:F1} aire {_enAire} postura {_posAhora}/{_postura} viene {_viniendo} alerta {Mathf.Max(0f, _alertaHasta - Time.time):F1} ({_cuantos}) nada {_nada} agua {_agua:F1} presa {(_presa.HasValue ? Plano(_presa.Value - _pos).magnitude.ToString("F1") : "-")} cansancio {_cansancio:F2} | {_perra?.Resumen()}");
    }

    private void Actores(string[] p)
    {
        var l = VailActorManager._instance?._activeActors;
        if (l == null)
            return;
        Vector3 yo = LocalPlayer.Transform.position;
        foreach (var a in Enumerable.Range(0, l.Count).Select(i => l[i]).Where(a => a != null).OrderBy(a => Vector3.Distance(a.transform.position, yo)).Take(p[0] == "actores" ? 12 : 400))
        {
            float d = Vector3.Distance(a.transform.position, yo);
            if (p[0] == "actores")
            {
                RLog.Msg($"[Dog] {a.TypeId} {a.ClassId} a {d:F0} m, muerto {a._isDead}, bravo {a.IsAngry()}");
                continue;
            }
            if (a.TypeId.ToString() != p[1] || a._isDead)
                continue;
            RLog.Msg($"[Dog] {p[0]} {a.TypeId} a {d:F1} m");
            VailActorManager._instance.KillActor(a);
            break;
        }
    }
}
