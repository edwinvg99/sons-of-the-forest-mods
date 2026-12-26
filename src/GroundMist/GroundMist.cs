// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved. No copiar, resubir ni usar para entrenar IA / Do not copy, re-upload or use to train AI.
// Lo que toca el juego: junta quién se mueve, le pasa los datos al hilo que calcula y pone en pantalla lo que él devuelve.
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading;
using AdvancedTerrainGrass;
using Sons.Environment;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using RedLoader;
using Sons.Ai.Vail;
using Sons.Atmosphere;
using TheForest.Utils;
using TheForest.World;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
namespace GroundMist;

internal static class Neblina
{
    internal static bool Lista;
    private static bool _fallo;
    private static Campo _c;
    private static readonly Entrada _e = new();
    private static GameObject _g;
    private static Mesh _m;
    private static Material _mat;
    private static Texture2D _t;
    private static MeshRenderer _r;
    private static Il2CppStructArray<Vector3> _v, _nn;
    private static float _fuerza, _prox, _proxT, _sx = 100, _sz = 100, _vx, _vz, _mar = -1000, _soplo;
    private static float _dt;
    private static int _cal;
    private static float _alc;
    private static bool _primera;
    private static float _cx, _cy, _cz;
    private static bool Dentro => LocalPlayer.IsInWorld && LocalPlayer.MainCam != null && LocalPlayer.Transform != null;

    // ---------- el hilo que calcula ----------
    private static Thread _h;
    private static readonly AutoResetEvent _ya = new(false);
    private static volatile bool _ocupado, _hecho, _fin;
    private static volatile Campo _suyo;
    private static bool _todo;
    internal static double Tarda;
    private static volatile string _malo;

    private static void Trabaja()
    {
        while (true)
        {
            _ya.WaitOne();
            if (_fin)
                return;
            long a = System.Diagnostics.Stopwatch.GetTimestamp();
            try
            {
                _suyo?.Paso(_e, _todo);
            }
            catch (Exception ex)
            {
                _malo = ex.ToString();
            }
            Tarda = Tarda * .95 + (System.Diagnostics.Stopwatch.GetTimestamp() - a) * 1000.0 / System.Diagnostics.Stopwatch.Frequency * .05;
            _hecho = true;
            _ocupado = false;
        }
    }

    internal static void Salir()
    {
        for (int i = 0; i < 200 && _ocupado; i++)
            Thread.Sleep(1);
        try
        {
            Quitar();
        }
        catch { }
        _c = null;
        _suyo = null;
        _hecho = false;
        _fuerza = 0;
        _de.Clear();
        _marca.Clear();
    }

    private static void Quitar()
    {
        if (_g != null)
            UnityEngine.Object.Destroy(_g);
        if (_m != null)
            UnityEngine.Object.Destroy(_m);
        if (_t != null)
            UnityEngine.Object.Destroy(_t);
        if (_mat != null)
            UnityEngine.Object.Destroy(_mat);
        _g = null;
        _m = null;
        _t = null;
        _mat = null;
        _r = null;
    }

    internal static void Cuadro()
    {
        if (!Lista || _fallo) return;
        try
        {
            if (!Dentro) return;
#if PRUEBA
            Corre();
#endif
            float t = Time.unscaledTime;
            if (t >= _prox)
            {
                _prox = t + .5f;
                Mirar();
            }
#if PRUEBA
            if (AppDomain.CurrentDomain.GetData("sin_neblina") != null)
            {
                if (_r != null) _r.enabled = false;
                return;
            }
#endif
            float dt = Time.deltaTime;
            if (dt > 0)
                _fuerza = Mathf.MoveTowards(_fuerza, _quiere, dt * .25f);
            bool ver = _fuerza > .01f && !LocalPlayer.IsInCaves && !Comun.Escena.Hay;
            if (_r != null && _r.enabled != ver)
            {
                _r.enabled = ver;
                if (ver)
                    _primera = true;
            }
            if (!ver)
                return;
            if (_ocupado)
            {
                _dt += dt;
                return;
            }
            if (_malo != null)
            {
                _fallo = true;
                RLog.Error("[GroundMist] " + _malo);
                Quitar();
                return;
            }
            if (_c == null || _cal != Config.Calidad.Value || Mathf.Abs(_alc - Config.Alcance.Value) > 1f)
            {
                if (!Armar())
                {
                    _prox = t + 2f;
                    _fuerza = 0;
                    return;
                }
            }
            else if (_hecho && _suyo == _c)
            {
                _hecho = false;
                Poner();
            }
            _dt += dt;
            if (dt <= 0 || _dt < .016f)
                return;
            Juntar(_dt);
            _dt = 0;
            _todo = _primera;
            _primera = false;
            _ocupado = true;
            _suyo = _c;
            _ya.Set();
        }
        catch (Exception ex)
        {
            _fallo = true;
            RLog.Error("[GroundMist] disabled: " + ex);
            try { Quitar(); } catch { }
        }
    }

    // ---------- dos veces por segundo ----------
    private static Vector3 _del = Vector3.up;
    private static float _quiere, _rx, _rz, _lx, _lz, _proxL;
    private static readonly List<Light> _soles = new();

    /// <summary>De qué lado alumbra el sol o la luna.</summary>
    private static void Sol()
    {
        float t = Time.unscaledTime;
        if (t > _proxL)
        {
            _proxL = t + 20f;
            _soles.Clear();
            foreach (var l in UnityEngine.Object.FindObjectsOfType<Light>())
                if (l.type == LightType.Directional)
                    _soles.Add(l);
        }
        Light m = null;
        foreach (var l in _soles)
            if (l != null && l.isActiveAndEnabled && (m == null || l.intensity > m.intensity))
                m = l;
        if (m == null)
        {
            _lx = _lz = 0;
            return;
        }
        var d = -m.transform.forward;
        _del = d;
        float b = 1f / Mathf.Max(.35f, d.y + .35f);
        _dia = Mathf.MoveTowards(_dia, m.intensity < 60f ? 0 : Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.05f, .45f, d.y)), .06f);
        _lx = Mathf.Clamp(d.x * b, -1, 1);
        _lz = Mathf.Clamp(d.z * b, -1, 1);
    }

    private static void Mirar()
    {
        if (!Config.Activada.Value)
        {
            _quiere = 0;
            return;
        }
        float k = 1, h = Hora();
        var w = WeatherSystem.Instance;
        _roja = AppDomain.CurrentDomain.GetData("noche_roja") is float ro ? Mathf.Clamp01(ro) : 0;
        Ataque();
        bool moja = w != null && w.IsRaining || SeasonsManager.ActiveSeason == SeasonsManager.Season.Winter;
        float siempre = moja || Time.time < _ataca ? 1 : _roja;      // lluvia, nieve, ataque o luna roja: a cualquier hora
        if (!Config.TodoElDia.Value)
            k = Mathf.Max(siempre, h < 12f || h > 17f ? 1 : h < 13.5f ? (13.5f - h) / 1.5f : h > 16f ? h - 16f : 0);      // el sol de la tarde la deshace
        _pasto = Pasto();
        Sol();
        var v = WindManager._instance;
        if (v != null && v._windZone != null)
        {
            var d = v._windZone.transform.forward;
            d.y = 0;
            d.Normalize();
            float s = Mathf.Clamp(v._windZone.windMain, 0, 3);
            _soplo = s;
            float m = .22f + s * .55f;
            _vx = d.x * m;
            _vz = d.z * m;
        }
        else
        {
            _vx = .3f;
            _vz = .12f;
        }
        float ho = h, noche = ho < 5 || ho > 21 ? 1 : ho < 8 ? (8 - ho) / 3 : ho > 18 ? (ho - 18) / 3 : 0;
        _carga = 1f + .35f * noche + .35f * _roja;
        if (_mat != null)
            _mat.SetColor("_BaseColor", Color.Lerp(Color.Lerp(Penumbra, Tono, Mathf.Sqrt(_dia)), Color.Lerp(Rojo, RojoDia, Mathf.Sqrt(_dia)), _roja));      // de noche y con la luna roja se carga más
        _quiere = k * Mathf.Max(.6f * siempre, 1f - Mathf.Clamp01((_soplo - 1.2f) * .5f));
        var mar = Crest.OceanRenderer.Instance;
        _mar = mar != null ? mar.transform.position.y : -1000;
    }

    private static float _ataca = -100, _proxQ;
    private static int _van;

    /// <summary>Tres enemigos o más peleando cerca son un ataque. Al invitado no le llega el estado de los enemigos: a él le basta con tenerlos encima.</summary>
    private static void Ataque()
    {
        float t = Time.time;
        if (_ataca > t + 60f)
            _ataca = _proxQ = 0;
        if (t < _proxQ && t > _proxQ - 5f)
            return;
        _proxQ = t + 1.5f;
        _van = 0;
        bool inv = BoltNetwork.isClient;
        float r = inv ? 25f * 25f : 50f * 50f;
        var y = LocalPlayer.Transform.position;
        try
        {
            var l = VailActorManager.GetActiveActors();
            if (l != null)
                for (int i = 0; i < l.Count; i++)
                {
                    var a = l[i];
                    if (a == null
                    || a.ClassId is not (VailActorClassId.Cannibal or VailActorClassId.Creepy)
                    || (a.transform.position - y).sqrMagnitude > r
                    || a.IsDead()
                    || !inv && !a.IsInCombatAwareState())
                        continue;
                    _van++;
                }
        }
        catch { }
        if (_van >= 3) _ataca = t + 40f;
    }

    private static float Hora()
    {
        try
        {
            var t = TimeOfDayHolder.GetTimeOfDay();
            return t.Hours + t.Minutes / 60f;
        }
        catch
        {
            return 12;
        }
    }

    // ---------- quién se mueve ----------
    private static readonly Dictionary<int, (Vector3 P, float Vy, float T)> _de = new();
    private static readonly List<Transform> _actores = new();
    private static float _proxA;

    private static void Juntar(float dt)
    {
        var cam = LocalPlayer.MainCamTr.position;
        _e.Ex = cam.x;
        _e.Ey = cam.y;
        _e.Ez = cam.z;
        _cx = cam.x;
        _cy = cam.y;
        _cz = cam.z;
        _e.Dt = dt;
        _sx += _vx * dt;
        _sz += _vz * dt;
        _e.Sx = _sx;
        _e.Sz = _sz;
        _rx += _vx * 5f * dt;
        _rz += _vz * 5f * dt;
        _e.Rx = _rx;
        _e.Rz = _rz;
        _e.Viento = Mathf.Clamp(.35f + _soplo, .35f, 1.6f);
        _e.Noche = 1 - _dia;
        _e.Roja = _roja;
        _e.Dx = _del.x;
        _e.Dy = _del.y;
        _e.Dz = _del.z;
        _e.Lx = _lx;
        _e.Lz = _lz;
        _e.Densidad = Config.Densidad.Value * _fuerza * _carga;
        _e.Altura = Alto;
        _e.Mar = _mar;
        _e.Toca = Config.Remolinos.Value;
        _e.N = _e.Ng = 0;
        Techos(cam);
        if (!_e.Toca) return;
        float t = Time.time;
        if (t > _proxA || t < _proxA - 5)
        {
            _proxA = t + .5f;
            _actores.Clear();
            try
            {
                var l = VailActorManager.GetActiveActors();
                if (l != null)
                    for (int i = 0; i < l.Count && _actores.Count < (_cal == 1 ? 5 : 20); i++)
                    {
                        var a = l[i];
                        if (a == null)
                            continue;
                        var tr = a.transform;
                        if ((tr.position - cam).sqrMagnitude < 170f)
                            _actores.Add(tr);
                    }
                var ju = BoltNetwork.isRunning ? PlayerTracker.Instance?.AllPlayerEntities : null;
                if (ju != null)
                    for (int i = 0; i < ju.Count; i++)
                    {
                        var j = ju[i];
                        if (j == null || !j.isAttached || j.isOwner)
                            continue;
                        var tr = j.transform;
                        if ((tr.position - cam).sqrMagnitude < 170f)
                            _actores.Add(tr);
                    }
            }
            catch { }
            if (_de.Count > 60)
                _de.Clear();
        }
        Uno(LocalPlayer.Transform, dt, t, true);
        if (_cal > 1)
            Mano(dt, t);
        foreach (var a in _actores)
            if (a != null)
                Uno(a, dt, t, false);
    }

    private static void Uno(Transform tr, float dt, float t, bool yo)
    {
        if (_e.N >= _e.M.Length)
            return;
        int id = tr.GetInstanceID();
        var p = tr.position;
        if (!_de.TryGetValue(id, out var a) || t - a.T > .5f)
        {
            _de[id] = (p, 0, t);
            return;
        }
        var v = (p - a.P) / Mathf.Max(.001f, t - a.T);
        if (v.sqrMagnitude > 900f)
        {
            _de[id] = (p, 0, t);
            return;
        }
        float pies = p.y - _c.Alto(p.x, p.z);
        float f = Mathf.Clamp01(1.25f - Mathf.Max(0, pies - .2f) / (1.1f * Alto + .2f));
        float s = new Vector2(v.x, v.z).magnitude;
        _e.M[_e.N++] = new Movil { X = p.x, Z = p.z, Vx = v.x, Vz = v.z, R = s > 9f ? 1.15f : .82f, F = f };
        if (a.Vy < -2.6f && v.y > -.8f && f > .3f && _e.Ng < _e.G.Length)
        {
            _e.G[_e.Ng++] = new Golpe { X = p.x, Z = p.z, R = 1.35f, F = Mathf.Clamp(-a.Vy * .8f, 2.2f, 7f) };
            Saltos++;
        }
        else if (yo && a.Vy < 1f && v.y > 2.4f && f > .5f && _e.Ng < _e.G.Length)
            _e.G[_e.Ng++] = new Golpe { X = p.x, Z = p.z, R = .8f, F = 2f };
        _de[id] = (p, Mathf.Lerp(a.Vy, v.y, .7f), t);
    }

    internal static int Saltos, Tajos;
    // un golpe con el hacha, la lanza o la mano también corta la neblina
    private static Transform _mano;
    private static Vector3 _manoP;
    private static float _manoT, _manoB;

    private static void Mano(float dt, float t)
    {
        if (_mano == null)
        {
            if (t < _manoB)
                return;
            _manoB = t + 20f;
            foreach (var h in LocalPlayer.GameObject.GetComponentsInChildren<Transform>())
                if (h.name.EndsWith("RightHand", StringComparison.OrdinalIgnoreCase)
                || h.name.EndsWith("Hand_R", StringComparison.OrdinalIgnoreCase))
                {
                    _mano = h;
                    break;
                }
            if (_mano == null)
                return;
        }
        var yo = LocalPlayer.Transform;
        var p = _mano.position - yo.position;
        float d = t - _manoT;
        var v = d > 0 && d < .3f ? (p - _manoP) / d : Vector3.zero;
        _manoP = p;
        _manoT = t;
        float s = v.magnitude;
        if (s < 3.2f || s > 40f || _e.N >= _e.M.Length)
            return;
        var q = yo.position + p + yo.forward * .7f;
        float pies = q.y - _c.Alto(q.x, q.z), f = Mathf.Clamp01(1.5f - Mathf.Max(0, pies - .5f) / (1.2f * Alto));
        if (f <= .05f)
            return;
        Tajos++;
        var u = v * 1.5f;
        _e.M[_e.N++] = new Movil { X = q.x, Z = q.z, Vx = Mathf.Clamp(u.x, -9, 9), Vz = Mathf.Clamp(u.z, -9, 9), R = .5f, F = f };
    }

    // ---------- bajo techo no hay neblina ----------
    private static readonly Dictionary<int, (int I, int J, float T)> _marca = new();
    private static int _tv;
    private static int _capas;

    private static void Techos(Vector3 c)
    {
        if (_capas == 0)
            _capas = ~LayerMask.GetMask("Player", "LocalPlayer", "Ignore Raycast", "Water", "PickUp", "Grab", "Character", "ImpactDetect", "Pusher", "Camera", "Tree", "TreeCollider", "Held", "Terrain");
        const int N = Campo.Nt;
        int ci = Mathf.FloorToInt(c.x), cj = Mathf.FloorToInt(c.z);
        float t = Time.time;
        int rayos = 0;
        for (int n = 0; n < 40 && rayos < 5; n++)
        {
            _tv = (_tv + 787) % (N * N);
            int di = _tv % N - N / 2, dj = _tv / N - N / 2;
            int i = ci + di, j = cj + dj, a = ((i % N) + N) % N, b = ((j % N) + N) % N, o = b * N + a;
            if (_marca.TryGetValue(o, out var m) && m.I == i && m.J == j && t - m.T < 12f && t >= m.T)
                continue;
            rayos++;
            _marca[o] = (i, j, t);
            float x = i + .5f, z = j + .5f, y = _c.Alto(x, z);
            bool tapa = Physics.Raycast(new Vector3(x, y + 1.3f, z), Vector3.up, out var h, 14f, _capas, QueryTriggerInteraction.Ignore)
            && h.collider.GetComponentInParent<Construction.StructureElement>() != null;
            _c.Techo[o] = tapa ? 1f : 0f;
        }
    }

    // ---------- malla, dibujo y material ----------
    private static bool Armar()
    {
        Quitar();
        _cal = Config.Calidad.Value;
        _alc = Config.Alcance.Value;
        var (te, cu, ca) = _cal switch { 1 => (96, 32, 3), 3 => (192, 64, 6), _ => (136, 46, 4) };
        var c = new Campo(_cal, te, cu, ca, _alc);
        if (!Alturas(c))
            return false;
        _marca.Clear();
        _m = new Mesh { name = "Neblina", hideFlags = HideFlags.HideAndDontSave, indexFormat = IndexFormat.UInt32 };
        _m.MarkDynamic();
        int S = cu + 1, tot = c.Vl * ca;
        _v = new Il2CppStructArray<Vector3>(tot);
        var nn = _nn = new Il2CppStructArray<Vector3>(tot);
        var tg = new Il2CppStructArray<Vector4>(tot);
        var uv = new Il2CppStructArray<Vector2>(tot);
        var ix = new Il2CppStructArray<int>(cu * cu * 6 * ca);
        int q = 0;
        for (int k = 0; k < ca; k++)
            for (int j = 0; j < S; j++)
                for (int i = 0; i < S; i++)
                {
                    int o = k * c.Vl + j * S + i;
                    nn[o] = Vector3.up;
                    tg[o] = new Vector4(1, 0, 0, 1);
                    uv[o] = new Vector2((k + Mathf.Clamp(i / (float)cu, .5f / te, 1f - .5f / te)) / ca, j / (float)cu);
                    if (i < cu && j < cu)
                    {
                        ix[q++] = o;
                        ix[q++] = o + S;
                        ix[q++] = o + 1;
                        ix[q++] = o + 1;
                        ix[q++] = o + S;
                        ix[q++] = o + S + 1;
                    }
                }
        _m.vertices = _v;
        _m.normals = nn;
        _m.tangents = tg;
        _m.uv = uv;
        _m.triangles = ix;
        _m.bounds = new Bounds(Vector3.zero, Vector3.one * 20000f);
        _t = new Texture2D(te * ca, te, TextureFormat.RGBA32, false, false) { name = "Neblina", hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, anisoLevel = 0 };
        _mat = Material_();
        _mat.SetTexture("_BaseColorMap", _t);
        _g = new GameObject("Neblina") { hideFlags = HideFlags.HideAndDontSave };
        UnityEngine.Object.DontDestroyOnLoad(_g);
        _g.AddComponent<MeshFilter>().sharedMesh = _m;
        _r = _g.AddComponent<MeshRenderer>();
        _r.sharedMaterial = _mat;
        _r.shadowCastingMode = ShadowCastingMode.Off;
        _r.receiveShadows = true;
        _r.lightProbeUsage = LightProbeUsage.Off;
        _r.reflectionProbeUsage = ReflectionProbeUsage.Off;
        _r.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
        _r.allowOcclusionWhenDynamic = false;
        _r.enabled = false;
        _c = c;
        _hecho = false;
        _primera = true;
        if (_h == null)
        {
            _h = new Thread(Trabaja) { IsBackground = true, Name = "GroundMist", Priority = System.Threading.ThreadPriority.BelowNormal };
            _h.Start();
        }
        return true;
    }

    /// <summary>Con el pasto en alto la neblina sube para asomar por encima; con el pasto en bajo va por los tobillos.</summary>
    private static float _pasto = 1;
    private static float Alto =>
    Config.Altura.Value * _pasto;

    private static float Pasto()
    {
        try
        {
            return Sons.Settings.GameSettingsManager.GetSetting("Graphics.GrassQuality", "HIGH").ToUpperInvariant() switch { "OFF" => 1.1f, "ULTRA LOW" => 1.1f, "LOW" => 1.35f, "MEDIUM" => 2.1f, _ => 2.7f };
        }
        catch
        {
            return 1.8f;
        }
    }

    internal static Color Tono = new(.35f, .385f, .435f, 1f), Penumbra = new(4.6f, 5.2f, 6f, 1f), Rojo = new(56f, 10f, 8f, 1f), RojoDia = new(.42f, .15f, .13f, 1f);
    private static float _dia = 1;
    private static float _roja, _carga = 1;
    internal static int Clase;     // 0: recibe la luz de verdad; 1: solo la luz del ambiente

    /// <summary>Los materiales de humo del propio juego: traen el borde suave contra árboles, casas y personas.</summary>
    private static Material Material_()
    {
        var sh = Shader.Find(Clase == 0
            ? "Sons/Particles/UberParticlesLitNoNormalMap"
            : "Sons/Particles/UberParticlesUnlit");
        if (sh == null)
            throw new Exception("smoke shader not found");
        var m = new Material(sh) { name = "Neblina", hideFlags = HideFlags.HideAndDontSave };
        m.SetColor("_BaseColor", Tono);
        foreach (var (k, v) in new[] { ("_SurfaceType", 1f), ("_BlendMode", 0f), ("_ZWrite", 0f), ("_TransparentZWrite", 0f), ("_EnableFogOnTransparent", 1f), ("_Smoothness", 0f), ("_Occlusion", 1f), ("_AlphaCutoff", .002f), ("_AlphaCutoffEnable", 1f), ("_EnableSoftParticles", 1f), ("_SoftParticleNear", 0f), ("_SoftParticleFar", .4f), ("_EnableAmbientLighting", 1f), ("_SrcBlend", 1f), ("_DstBlend", 10f), ("_AlphaSrcBlend", 1f), ("_AlphaDstBlend", 10f), ("_CullMode", 0f), ("_CullModeForward", 0f), ("_TransparentCullMode", 0f), ("_ZTestDepthEqualForOpaque", 4f), ("_ZTestTransparent", 4f) }) if (m.HasProperty(k))
            m.SetFloat(k, v);
        if (m.HasProperty("_Specular"))
            m.SetColor("_Specular", Color.black);
        foreach (var k in m.shaderKeywords)
            m.DisableKeyword(k);
        foreach (var k in Clase == 0
        ? new[] { "_ALPHATEST_ON", "_DISABLE_DECALS", "_DISABLE_SSR_TRANSPARENT", "_ENABLE_FOG_ON_TRANSPARENT", "_SURFACE_TYPE_TRANSPARENT" }
        : new[] { "_ENABLE_FOG_ON_TRANSPARENT", "_SURFACE_TYPE_TRANSPARENT" })
            m.EnableKeyword(k);
        m.SetOverrideTag("RenderType", "Transparent");
        m.renderQueue = 3000;
        foreach (var p in new[] { "TransparentDepthPrepass", "TransparentDepthPostpass", "TransparentBackface", "MOTIONVECTORS", "DepthOnly", "DepthForwardOnly", "ShadowCaster" })
            m.SetShaderPassEnabled(p, false);      // si escribe profundidad, la capa de arriba, aunque esté vacía, tapa a las de abajo
        return m;
    }

    private static unsafe void Poner()
    {
        fixed (float* a = _c.V) Buffer.MemoryCopy(a, (void*)(_v.Pointer + 4 * IntPtr.Size), _c.V.Length * 4L, _c.V.Length * 4L);
        _m.SetVertices(_v, 0, _v.Length, MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices | MeshUpdateFlags.DontResetBoneBounds);
#if PRUEBA
        if (_solo >= 0)
        {
            int T = _c.T, L = _c.L;
            for (int y = 0; y < T; y++)
                for (int x = 0; x < T * L; x++)
                    _c.Px[(y * T * L + x) * 4 + 3] = (byte)(x / T == _solo ? _soloA : 0);
        }
#endif
        if (_c.Nn != null)
        {
            fixed (float* a = _c.Nn) Buffer.MemoryCopy(a, (void*)(_nn.Pointer + 4 * IntPtr.Size), _c.Nn.Length * 4L, _c.Nn.Length * 4L);
            _m.SetNormals(_nn, 0, _nn.Length, MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices | MeshUpdateFlags.DontResetBoneBounds);
        }
        fixed (byte* p = _c.Px) _t.LoadRawTextureData((IntPtr)p, _c.Px.Length);
        _t.Apply(false, false);
        _m.bounds = new Bounds(new Vector3(_cx, _cy, _cz), new Vector3(_alc * 2, 120f, _alc * 2));
    }

    /// <summary>Las alturas del terreno ya las tiene en memoria el pasto del juego: se leen de ahí mismo, sin copiarlas.</summary>
    private static Il2CppStructArray<float> _th;
    private static float[] _alt;
    private static GCHandle _fija;

    private static unsafe bool Alturas(Campo c)
    {
        var t = Terrain.activeTerrain;
        if (t == null)
            return false;
        var td = t.terrainData;
        var o = t.transform.position;
        var s = td.size;
        int n = td.heightmapResolution;
        float paso = s.x / (n - 1);
        var gm = GrassManager._instance;
        _th = gm == null ? null : gm.TerrainHeights;
        if (_th != null && _th.Length == n * n)
        {
            float* a = (float*)(_th.Pointer + 4 * IntPtr.Size);
            foreach (bool gira in new[] { false, true })
                foreach (float k in new[] { s.y, 1f })
                {
                    float er = 0;
                    for (int q = 0; q < 24; q++)
                    {
                        int i = (int)((.2f + .6f * (q * .381966f % 1f)) * n), j = (int)((.2f + .6f * (q * .618034f % 1f)) * n);
                        er += Mathf.Abs((gira ? a[i * n + j] : a[j * n + i]) * k - t.SampleHeight(new Vector3(o.x + i * paso, 0, o.z + j * paso)));
                    }
                    if (er / 24 > 1f)
                        continue;
                    c.Terreno(a, n, gira, k, o.y, o.x, o.z, paso);
                    return true;
                }
        }
        if (_alt == null)
        {
            const int M = 1025;
            float p = s.x / (M - 1);
            _alt = new float[M * M];
            for (int j = 0; j < M; j++)
                for (int i = 0; i < M; i++)
                    _alt[j * M + i] = t.SampleHeight(new Vector3(o.x + i * p, 0, o.z + j * p));
            _fija = GCHandle.Alloc(_alt, GCHandleType.Pinned);
            RLog.Msg("[GroundMist] terrain sampled");
        }
        c.Terreno((float*)_fija.AddrOfPinnedObject(), 1025, false, 1f, o.y, o.x, o.z, s.x / 1024f);
        return true;
    }
#if PRUEBA
    internal static bool Orden(string[] a)
    {
        switch (a[0])
        {
            case "estado":
                Comun.Ordenes.Dice($"hora {Hora():F1} llueve {WeatherSystem.Instance?.IsRaining} {SeasonsManager.ActiveSeason} atacan {_van} ataque {Time.time < _ataca} roja {_roja:F1} fuerza {_fuerza:F2} quiere {_quiere:F2} ve {_r?.enabled} tarda {Tarda:F2} ms vivo {_c?.Vivo:F2} móviles {_e.N} saltos {Saltos} tajos {Tajos} viento {_soplo:F2} ({_vx:F2},{_vz:F2}) mar {_mar:F1} pies {LocalPlayer.Transform.position.y - _c.Alto(LocalPlayer.Transform.position.x, LocalPlayer.Transform.position.z):F2} suave-alto {_c.Suave(_e.Ex, _e.Ez) - _c.Alto(_e.Ex, _e.Ez):F2} máx alfa {Max()} falló {_fallo}");
                return true;
            case "pon":
                switch (a[1])
                {
                    case "act":
                        Config.Activada.Value = a[2] == "1";
                        _prox = 0;
                        if (a[2] == "1")
                        {
                            Mirar();
                            _fuerza = _quiere;
                        }
                        else
                            _fuerza = 0;
                        break;
                    case "den":
                        Config.Densidad.Value = Comun.Ordenes.F(a[2]);
                        break;
                    case "alt":
                        Config.Altura.Value = Comun.Ordenes.F(a[2]);
                        break;
                    case "cal":
                        Config.Calidad.Value = int.Parse(a[2]);
                        break;
                    case "alc":
                        Config.Alcance.Value = Comun.Ordenes.F(a[2]);
                        break;
                    case "rem":
                        Config.Remolinos.Value = a[2] == "1";
                        break;
                    case "todo":
                        Config.TodoElDia.Value = a[2] == "1";
                        break;
                }
                return true;
            case "mat":
                {
                    if (a[1] == "color")
                    {
                        Tono = Rojo = new Color(Comun.Ordenes.F(a[2]), Comun.Ordenes.F(a[3]), Comun.Ordenes.F(a[4]), 1);
                        _mat.SetColor("_BaseColor", Tono);
                    }
                    else if (a.Length > 4)
                        _mat.SetVector(a[1], new Vector4(Comun.Ordenes.F(a[2]), Comun.Ordenes.F(a[3]), Comun.Ordenes.F(a[4]), a.Length > 5 ? Comun.Ordenes.F(a[5]) : 0));
                    else
                        _mat.SetFloat(a[1], Comun.Ordenes.F(a[2]));
                    return true;
                }
            case "props":
                foreach (var s in Resources.FindObjectsOfTypeAll<Shader>())
                    if (s.name.Contains(a[1]))
                    {
                        var b = new System.Text.StringBuilder();
                        for (int i = 0; i < s.GetPropertyCount(); i++)
                        {
                            b.Append(s.GetPropertyName(i)).Append(':').Append(s.GetPropertyType(i));
                            if (s.GetPropertyType(i) is ShaderPropertyType.Float or ShaderPropertyType.Range)
                                b.Append('=').Append(s.GetPropertyDefaultFloatValue(i));
                            b.Append(' ');
                        }
                        Comun.Ordenes.Dice($"PROPS {s.name}: {b}");
                        foreach (var m in Resources.FindObjectsOfTypeAll<Material>())
                            if (m.shader == s)
                                Comun.Ordenes.Dice($"   usa {m.name} cola {m.renderQueue}: {string.Join(" ", m.shaderKeywords)}");
                    }
                return true;
            case "clase":
                Clase = int.Parse(a[1]);
                _cal = -1;
                return true;
            case "valores":
                foreach (var m in Resources.FindObjectsOfTypeAll<Material>())
                    if (Array.IndexOf(a, m.name) > 0)
                    {
                        var b = new System.Text.StringBuilder();
                        var s = m.shader;
                        for (int i = 0; i < s.GetPropertyCount(); i++)
                        {
                            var n = s.GetPropertyName(i);
                            var q = s.GetPropertyType(i);
                            if (n.StartsWith("_Stencil"))
                                continue;
                            b.Append(n).Append('=').Append(q == ShaderPropertyType.Texture ? m.GetTexture(n)?.name
                            : q is ShaderPropertyType.Color or ShaderPropertyType.Vector ? m.GetVector(n).ToString()
                            : m.GetFloat(n).ToString("0.###")).Append(' ');
                        }
                        Comun.Ordenes.Dice($"VAL {m.name}: {b}");
                    }
                return true;
            case "malla":
                {
                    var q = _m.vertices;
                    Comun.Ordenes.Dice($"vértices {_m.vertexCount} índices {_m.GetIndexCount(0)} legible {_m.isReadable} v0 {q[0]} v500 {q[500]} mío {_c.V[0]:F1} {_c.V[1]:F1} {_c.V[2]:F1} límites {_r.bounds} visible {_r.isVisible} activo {_g.activeInHierarchy} capa {_g.layer} máscara {LocalPlayer.MainCam.cullingMask} prende {_r.enabled} apaga {_r.forceRenderingOff} material {_r.sharedMaterial?.name} px {_t.GetPixel(10, 64)} {_t.width}x{_t.height} fs {_g.GetComponent<MeshFilter>().sharedMesh?.name}");
                    return true;
                }
            case "aj":
                typeof(Campo).GetField(a[1], System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic).SetValue(null, Comun.Ordenes.F(a[2]));
                return true;
            case "guarda":
                System.IO.File.WriteAllBytes(a[1], _c.Px);
                var qq = new byte[_c.Techo.Length];
                for (int i = 0; i < qq.Length; i++)
                    qq[i] = (byte)(_c.Techo[i] * 255);
                System.IO.File.WriteAllBytes(a[1] + ".techo", qq);
                return true;
            case "claves":
                Comun.Ordenes.Dice($"claves {string.Join(" ", _mat.shaderKeywords)} pases {_mat.passCount}");
                foreach (var m in Resources.FindObjectsOfTypeAll<Material>())
                    if (m.shader != null
                    && m.shader.name == "Sons/HDRPLit"
                    && m.IsKeywordEnabled("_SURFACE_TYPE_TRANSPARENT"))
                        Comun.Ordenes.Dice($"otro {m.name}: {string.Join(" ", m.shaderKeywords)}");
                return true;
            case "clave":
                foreach (var x in a[1..])
                    if (x[0] == '+')
                        _mat.EnableKeyword(x[1..]);
                    else
                        _mat.DisableKeyword(x[1..]);
                return true;
            case "opaco": _r.sharedMaterial = a[1] == "1" ? new Material(Shader.Find("HDRP/Lit")) : _mat; return true;
            case "corre":
                _cx0 = Comun.Ordenes.F(a[1]);
                _cx1 = Time.time + Comun.Ordenes.F(a[2]);
                return true;
            case "manos":
                Comun.Ordenes.Dice("mano " + _mano?.name);
                foreach (var h in LocalPlayer.GameObject.GetComponentsInChildren<Transform>())
                    if (h.name.ToLower().Contains("hand"))
                        Comun.Ordenes.Dice(h.name);
                return true;
            case "solo":
                _solo = int.Parse(a[1]);
                _soloA = a.Length > 2 ? int.Parse(a[2]) : 255;
                _primera = true;
                return true;
            case "pases":
                for (int i = 0; i < _mat.passCount; i++)
                    Comun.Ordenes.Dice($"pase {i} {_mat.GetPassName(i)} {_mat.GetShaderPassEnabled(_mat.GetPassName(i))}");
                return true;
            case "techo":
                {
                    var y1 = LocalPlayer.Transform;
                    var c1 = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    c1.transform.position = y1.position + y1.forward * 5f + Vector3.up * 3f;
                    c1.transform.localScale = new Vector3(6f, .15f, 6f);
                    c1.AddComponent<Construction.StructureElement>();
                    return true;
                }
            case "tapados":
                {
                    int n = 0;
                    foreach (var x in _c.Techo)
                        if (x > .5f)
                            n++;
                    Comun.Ordenes.Dice($"casillas bajo techo {n} de {_c.Techo.Length}");
                    return true;
                }
            case "sol":
                foreach (var l in _soles)
                    if (l != null)
                        Comun.Ordenes.Dice($"{l.name} {l.isActiveAndEnabled} int {l.intensity:F3} lux {l.GetComponent<HDAdditionalLightData>()?.intensity:F3} y {-l.transform.forward.y:F2} col {l.color} dim {l.GetComponent<HDAdditionalLightData>()?.lightDimmer:F2}");
                Comun.Ordenes.Dice($"hora {Hora():F2} dia {_dia:F2} pasto {Pasto():F2} roja {_roja:F2} carga {_carga:F2}");
                return true;
            case "sombras": _r.receiveShadows = a[1] == "1"; return true;
            case "sombreadores":
                foreach (var s in Resources.FindObjectsOfTypeAll<Shader>())
                {
                    string n = s.name;
                    if (System.Text.RegularExpressions.Regex.IsMatch(n, "(?i)partic|fog|smoke|mist|soft|unlit|volum|vfx|dust|cloud"))
                        Comun.Ordenes.Dice("sombreador " + n);
                }
                return true;
            case "lanza":
                {
                    var y = LocalPlayer.Transform;
                    LocalPlayer.Rigidbody.velocity = y.forward * Comun.Ordenes.F(a[1]) + Vector3.up * Comun.Ordenes.F(a[2]);
                    return true;
                }
        }
        return false;
    }

    private static int _solo = -1, _soloA = 255;
    private static float _cx0, _cx1;

    internal static void Corre()
    {
        if (Time.time < _cx1)
        {
            var y = LocalPlayer.Transform;
            var v = y.forward * _cx0;
            v.y = LocalPlayer.Rigidbody.velocity.y;
            LocalPlayer.Rigidbody.velocity = v;
        }
    }

    private static int Max()
    {
        int m = 0;
        if (_c != null)
            for (int i = 3; i < _c.Px.Length; i += 4)
                if (_c.Px[i] > m)
                    m = _c.Px[i];
        return m;
    }
#endif
}
