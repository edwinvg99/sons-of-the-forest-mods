// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// Lo que se ve y se siente: cada jugador lo pone en su máquina a partir de lo mismo, y al terminar todo queda como el juego lo tenía.
using System;
using System.Collections.Generic;
using Comun;
using RedLoader;
using Sons.Atmosphere;
using TheForest.Utils;
using TheForest.World;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
namespace ClimaExtremo;

internal static class Efectos
{
    /// <summary>Lo que hay ahora de verdad: va detrás de lo que piden las reglas, sin saltos aunque se duerma.</summary>
    internal static Aire A = new() { Ver = Aire.VeLejos };
    internal static bool Techo, Adentro;
    internal static float Afuera = 1;
    private static bool _parche;
    private static string _roto;

    internal static void Olvidar()
    {
        try
        {
            Viento(0, true);
            Lluvia(0, true);
            Nieve(0);
            Mar(0);
            Lagos.Turno(0);
            Templa(0, true);
            Niebla(Aire.VeLejos);
            if (_v != null)
            {
                UnityEngine.Object.Destroy(_v.gameObject);
                _v = null;
                _pusoC = -1;
            }
        }
        catch { }
        Callar();
        A = new Aire { Ver = Aire.VeLejos };
        _marY.Clear();
        _fuegos = null;
        _sopla = 0;
        _sed = -1;
        Techo = Adentro = false;
        Afuera = 1;
        _pusoLluvia = 0;
    }

    /// <summary>Dos veces por segundo.</summary>
    internal static void Turno(double h, double dh)
    {
        var q = Clima.Quiere;
        float k = 1 - Mathf.Exp(-.5f / 3f);
        float I(float a, float b) => Mathf.Abs(a - b) < .0015f ? b : Mathf.Lerp(a, b, k);
        A.Viento = I(A.Viento, q.Viento);
        A.Nube = I(A.Nube, q.Nube);
        A.Nieve = I(A.Nieve, q.Nieve);
        A.Calor = I(A.Calor, q.Calor);
        A.Frio = I(A.Frio, q.Frio);
        A.Mar = I(A.Mar, q.Mar);
        A.Lago = I(A.Lago, q.Lago);
        A.Ver = Mathf.Exp(I(Mathf.Log(A.Ver), Mathf.Log(q.Ver)));
        A.Lluvia = q.Lluvia;
        A.Rayos = q.Rayos;
        A.Seco = q.Seco;
        if (!_parche)
        {
            _parche = true;
            new HarmonyLib.Harmony("climaextremo").Patch(HarmonyLib.AccessTools.Method(typeof(WeatherSystem), nameof(WeatherSystem.ShouldSnow)), postfix: new HarmonyLib.HarmonyMethod(typeof(Efectos), nameof(DebeNevar)));
        }
        Adentro = LocalPlayer.IsInCaves;
        Techo = Adentro || BajoTecho(LocalPlayer.Transform.position);
        foreach (var f in new Action[] { () => Viento(A.Viento), () =>
        {
        if (Clima.Mando)
        Lluvia(A.Lluvia);
        }, () =>
        {
        Nieve(A.Nieve);
        if (_nevaba && A.Nieve < .1f)
        {
        _nevaba = false;
        var w = WeatherSystem.Instance;
        if (w != null && w.IsSnowing && !w.IsRaining)
        w.IsSnowing = false;
        }
        else if (A.Nieve > .15f)
        _nevaba = true;
        }, () => Mar(A.Mar), () => Lagos.Turno(A.Lago), () =>
        {
        if (Clima.Mando)
        Templa(A.Calor * 13f - A.Frio * 26f);
        }, () => Sed(A.Calor), () =>
        {
        if (Clima.Mando)
        Fogatas();
        }, Suena })
            try
            {
                f();
            }
            catch (Exception ex)
            {
                var s = ex.ToString();
                if (s != _roto)
                {
                    _roto = s;
                    RLog.Error("[Clima] " + s);
                }
            }
    }

    /// <summary>Cada cuadro: la niebla y el empujón. Sin nada pasando no hace nada.</summary>
    internal static void Cuadro()
    {
        float f = Adentro ? 0 : 1;
        if (Afuera != f)
            Afuera = Mathf.MoveTowards(Afuera, f, Time.deltaTime * .7f);
        Niebla(Mathf.Exp(Mathf.Lerp(Mathf.Log(Aire.VeLejos), Mathf.Log(A.Ver), Afuera)));
    }

    /// <summary>En el paso de la física: la cámara del juego se calcula con ese paso, y empujar en cada cuadro la hacía temblar.</summary>
    internal static void Fisico()
    {
        if (Clima.Activo && LocalPlayer.Transform != null && (A.Viento > .45f || A.Nieve > .3f))
            try
            {
                Soplar();
                Empujon();
                if (Clima.Mando)
#if PRUEBA
                    Comun.Reloj.Mide("arrastre", () => Danos.Fisico(_sopla, Time.fixedDeltaTime));
#else
            Danos.Fisico(_sopla, Time.fixedDeltaTime);
#endif
            }
            catch (Exception ex)
            {
                var x = ex.ToString();
                if (x != _roto)
                {
                    _roto = x;
                    RLog.Error("[Clima] " + x);
                }
            }
        else
        {
            if (_sopla > 0)
                Danos.Posar();
            _sopla = 0;
        }
    }

    // ---------- techo ----------
    private static int _tapa;

    internal static bool BajoTecho(Vector3 p)
    {
        if (_tapa == 0)
            _tapa = ~LayerMask.GetMask("Player", "LocalPlayer", "Ignore Raycast", "Water", "PickUp", "Grab", "Character", "ImpactDetect", "Pusher", "Camera", "Tree", "TreeCollider", "Held");
        return Physics.Raycast(p + Vector3.up * 1.9f, Vector3.up, out var h, 30f, _tapa, QueryTriggerInteraction.Ignore)
        && !(h.collider is TerrainCollider)
        && h.collider.GetComponentInParent<Sons.Gameplay.TreeCutting.TreeSwapper>() == null;
    }

    // ---------- viento ----------
    private static float _pusoViento = -1;

    private static void Viento(float v, bool ya = false)
    {
        if (v < .02f)
        {
            if (_pusoViento >= 0)
            {
                _pusoViento = -1;
                WindManager.Unlock();
                WindManager.SetStormIntensityMultiplier(1f);
            }
            return;
        }
        if (ya || Mathf.Abs(v - _pusoViento) < .01f)
            return;
        _pusoViento = v;
        WindManager.SetAndLockIntensity(v);
    }

    private static float _rafaga, _sopla, _proxRafaga;
    internal static float Racha =>
    _sopla;

    internal static Vector3 Sopla
    {
        get
        {
            var w = WeatherSystem.Instance;
            var d = w == null ? Vector3.right : w._windDirection;
            d.y = 0;
            return d.sqrMagnitude < .01f ? Vector3.right : d.normalized;
        }
    }

    /// <summary>Las ráfagas empujan al aire libre; con nieve honda se camina más despacio.</summary>
    private static void Soplar()
    {
        float t = Time.time;
        if (Time.timeScale <= 0)
            return;
        if (t > _proxRafaga)
        {
            bool h = A.Viento > .85f;
            _proxRafaga = t + UnityEngine.Random.Range(1.6f, 4.5f) + (h ? .9f : 0);
            _rafaga = UnityEngine.Random.Range(h ? .5f : .25f, 1f);
            Danos.Rafaga();
        }
        _sopla = Mathf.MoveTowards(_sopla, _rafaga * Mathf.Clamp01((_proxRafaga - t) * .8f), Time.fixedDeltaTime * 1.3f);
    }

    private static void Empujon()
    {
        if (Techo || Time.timeScale <= 0)
            return;
        var rb = LocalPlayer.Rigidbody;
        var f = LocalPlayer.FpCharacter;
        if (rb == null || f == null || rb.isKinematic || LocalPlayer.IsInInventory)
            return;
        float dt = Time.fixedDeltaTime;
        float r = _sopla;
        var v = rb.velocity;
        v.y = 0;
        bool anda = v.sqrMagnitude > .6f;
        var paso = Vector3.zero;
        if (Config.Empuja.Value && A.Viento > .45f)
            paso += Sopla * ((A.Viento - .35f) * r * Fuerza * Config.Fuerza.Value * (A.Viento > .85f ? 1.45f : 1f) * (f.IsCrouchActive ? anda ? .35f : 0 : anda ? 1 : .55f));
        if (A.Nieve > .3f && anda && f.Grounded)
            paso -= v * (A.Nieve * Arrastre);
        if (paso.sqrMagnitude < .0025f)
            return;
        float l = paso.magnitude;
        if (rb.SweepTest(paso / l, out var h, .25f + l * dt, QueryTriggerInteraction.Ignore)
        && h.normal.y < .55f)
            return;
        rb.position += paso * dt;      // el juego corrige la velocidad en cada paso; la posición no
    }

    internal static float Fuerza = 2.6f, Arrastre = .38f;

    // ---------- lluvia y nieve ----------
    private static int _pusoLluvia;
    private static bool _seco;
    private static float _proxLluvia;

    private static void Lluvia(int q, bool ya = false)
    {
        var w = WeatherSystem.Instance;
        if (w == null)
            return;
        bool seco = A.Seco && !ya;
        if (seco != _seco)
        {
            _seco = seco;
            w.SetRainBlocked(seco);
            if (seco && w.IsRaining)
                w.StopRaining();
        }
        if (seco)
            return;
        if (q == 0)
        {
            if (_pusoLluvia > 0)
            {
                _pusoLluvia = 0;
                w.StopRaining();
                w.SetTargetStormFactor(0);
            }
            return;
        }
        float t = Time.unscaledTime;
        if (_pusoLluvia != q || t > _proxLluvia && !w.IsRaining)
        {
            _pusoLluvia = q;
            _proxLluvia = t + 6f;
            w.StartRaining((WeatherSystem.RainType)q);
        }
        w.SetTargetStormFactor(Mathf.Max(.4f, A.Nube));
    }

    public static void DebeNevar(ref bool __result)
    {
        if (A.Nieve > .15f) __result = true;
    }

    private static SnowProfile _nieve;
    private static bool _nevo, _nevaba;

    /// <summary>La línea de la nieve baja hasta la costa y vuelve a subir.</summary>
    private static void Nieve(float n)
    {
#if PRUEBA
        if (Medir.SinNieve) return;
#endif
        var s = SnowHeightManager.Instance;
        if (s == null)
            return;
        if (n < .01f)
        {
            if (_nevo)
            {
                _nevo = false;
                s._forceEditProfile = false;
                s._forceUpdate = true;
            }
            return;
        }
        var de = s._isWinter ? s._winterSnowProfile : s._defaultSnowProfile;
        if (de == null)
            return;
        _nieve ??= new SnowProfile();
        float k = Mathf.SmoothStep(0, 1, n);
        _nieve._snowHeight = Mathf.Lerp(de._snowHeight, Mathf.Min(de._snowHeight, 6f), k);
        _nieve._snowAmount = Mathf.Max(de._snowAmount, 1f);
        _nieve._fadeRange = Mathf.Lerp(de._fadeRange, 14f, k);
        s._editSnowProfile = _nieve;
        s._forceEditProfile = true;
        s._forceUpdate = true;
        _nevo = true;
    }

    // ---------- el mar ----------
    private static readonly Dictionary<int, (Crest.OceanRenderer O, float Y)> _marY = new();
    private static float _marPuesto, _proxMar;

    private static void Mar(float m)
    {
        if (m < .01f)
            m = 0;
        float t = Time.unscaledTime;
        if (m == _marPuesto && (m == 0 || t < _proxMar))
            return;
        if (_marY.Count == 0)
            Mares();
        if (t > _proxMar)
        {
            _proxMar = t + 10f;
            Mio(Crest.OceanRenderer.Instance);
        }
        _marPuesto = m;
        foreach (var (o, y) in _marY.Values)
        {
            if (o == null)
                continue;
            var p = o.transform.position;
            if (Mathf.Abs(p.y - y - m) < .004f)
                continue;
            p.y = y + m;
            o.transform.position = p;
            o._hasCachedSeaLevel = false;
        }
        Sons.Physics.WaterLevelSensor._cachedOceanSeaLevel = float.NaN;
    }

    private static void Mio(Crest.OceanRenderer o)
    {
        if (o != null && !_marY.ContainsKey(o.GetInstanceID()))
            _marY[o.GetInstanceID()] = (o, o.transform.position.y);
    }

    private static void Mares()
    {
        foreach (var o in UnityEngine.Object.FindObjectsOfType<Crest.OceanRenderer>())
            Mio(o);
    }

    internal static float NivelDelMar
    {
        get
        {
            foreach (var (o, y) in _marY.Values) if (o != null)
                return y + _marPuesto;
            return 14f;
        }
    }

    // ---------- niebla ----------
    private static Volume _v;
    private static Fog _f;
    private static WhiteBalance _b;
    private static ColorAdjustments _c;
    private static float _pusoC = -1;
    private static float _pusoVe = Aire.VeLejos;

    private static void Niebla(float ve)
    {
        if (ve > 2600f)
        {
            if (_pusoVe < Aire.VeLejos)
            {
                _pusoVe = Aire.VeLejos;
                if (_v != null)
                    _v.enabled = false;
            }
            return;
        }
        if (_v == null)
        {
            var g = new GameObject("ClimaExtremoNiebla");
            UnityEngine.Object.DontDestroyOnLoad(g);
            g.hideFlags = HideFlags.HideAndDontSave;
            g.layer = 0;
            _v = g.AddComponent<Volume>();
            _v.isGlobal = true;
            _v.priority = 3;
            var p = ScriptableObject.CreateInstance<VolumeProfile>();
            p.hideFlags = HideFlags.HideAndDontSave;
            _v.sharedProfile = p;
            _f = p.Add(Il2CppInterop.Runtime.Il2CppType.Of<Fog>(), false).Cast<Fog>();
            _f.enabled.Override(true);
            _f.colorMode.Override(FogColorMode.SkyColor);
            _f.enableVolumetricFog.Override(false);
            _b = p.Add(Il2CppInterop.Runtime.Il2CppType.Of<WhiteBalance>(), false).Cast<WhiteBalance>();
            _c = p.Add(Il2CppInterop.Runtime.Il2CppType.Of<ColorAdjustments>(), false).Cast<ColorAdjustments>();
            _pusoVe = 0;
        }
        if (!_v.enabled)
            _v.enabled = true;
        float ca = A.Calor * Afuera;
        if (Mathf.Abs(ca - _pusoC) > .01f)
        {
            _pusoC = ca;
            _b.temperature.Override(30f * ca);
            _b.tint.Override(-4f * ca);
            _c.colorFilter.Override(Color.Lerp(Color.white, new Color(1.06f, .97f, .80f), ca));
            _c.saturation.Override(-14f * ca);
            _b.active = _c.active = ca > .01f;
        }
        if (Mathf.Abs(ve - _pusoVe) < _pusoVe * .004f)
            return;
        _pusoVe = ve;
        var y = LocalPlayer.Transform.position.y;
        _f.meanFreePath.Override(ve * .42f);
        _f.maxFogDistance.Override(5000f);
        _f.baseHeight.Override(y + 25f);
        _f.maximumHeight.Override(y + (Clima.Ahora?.Tipo == Fenomeno.Niebla ? 90f : 420f));
        _f.tint.Override(Tinte());
    }

    internal static Color Prueba_ = Color.clear;

    private static Color Tinte()
    {
        if (Prueba_.a > 0)
            return Prueba_;
        if (A.Calor > .05f)
            return Color.Lerp(new Color(.86f, 1.02f, .80f), new Color(1.12f, .92f, .58f), A.Calor);
        return A.Nieve > .2f ? new Color(1.02f, 1.12f, .98f) : new Color(.86f, 1.02f, .80f);
    }

    // ---------- temperatura y sed ----------
    private static float _base = float.NaN, _pusoT = float.NaN;

    private static void Templa(float d, bool ya = false)
    {
        var t = TemperatureManager.Instance;
        if (t == null)
            return;
        float v = t._currentAmbientTemperature;
        if (Mathf.Abs(d) < .3f)
        {
            if (!float.IsNaN(_pusoT))
            {
                if (Mathf.Abs(v - _pusoT) < .05f)
                    t.SetFromHost(_base);
                _pusoT = _base = float.NaN;
            }
            return;
        }
        if (ya)
            return;
        if (float.IsNaN(_pusoT) || Mathf.Abs(v - _pusoT) > .05f)
            _base = v;
        _pusoT = _base + d;
        t.SetFromHost(_pusoT);      // si el juego la cambió, esa es la nueva de partida
    }

    private static float _sed = -1;

    private static void Sed(float c)
    {
        var v = LocalPlayer.Vitals;
        if (c < .1f || v == null)
        {
            _sed = -1;
            return;
        }
        float s = v.GetHydration();
        if (_sed > s && _sed - s < 2f)
            v.SetHydration(s = Mathf.Max(0, s - (_sed - s) * (Techo ? .5f : 1.1f) * c));
        _sed = s;
    }

    // ---------- fogatas ----------
    private static float _proxFogata;

    /// <summary>El viento fuerte con lluvia, o el agua, apagan lo que esté encendido sin techo.</summary>
    private static void Fogatas()
    {
        float t = Time.unscaledTime;
        if (t < _proxFogata)
            return;
        _proxFogata = t + 9f;
        bool sopla = A.Viento > .7f || A.Nieve > .7f;
        if (!sopla && _marPuesto < .3f && A.Lago < .2f)
            return;
        float mar = NivelDelMar;
        if (_fuegos == null)
            Anotar();
        _fuegos.RemoveAll(f => f == null);
        foreach (var f in _fuegos)
        {
            if (!f.IsLit || !f.gameObject.activeInHierarchy || f._infinitePutOut)
                continue;
            var p = f.transform.position;
            if (p.y < mar - .1f && p.y > mar - 12f
            || Lagos.Cubre(p)
            || sopla && UnityEngine.Random.value < .5f && !BajoTecho(p))
            {
                f.SetLitStatus(false);
                Apagadas++;
            }
        }
    }

    private static List<Construction.CookingFireNew> _fuegos;
    private static bool _parcheF;

    /// <summary>Buscar las fogatas por todo el mundo congela el juego unos 60 ms: se hace una vez al cargar y después cada una se anota al aparecer.</summary>
    internal static void Anotar()
    {
        if (!_parcheF)
        {
            _parcheF = true;
            var h = new HarmonyLib.Harmony("climaextremo.fuegos"); /* el juego deja el componente apagado: OnEnable no avisa */ foreach (var n in new[] { "Awake", "SetLitStatus" })
                h.Patch(HarmonyLib.AccessTools.Method(typeof(Construction.CookingFireNew), n), postfix: new HarmonyLib.HarmonyMethod(typeof(Efectos), nameof(FuegoNuevo)));
        }
        _fuegos = new();
        foreach (var f in UnityEngine.Object.FindObjectsOfType<Construction.CookingFireNew>())
            _fuegos.Add(f);
        if (_marY.Count == 0)
            Mares();
    }

    public static void FuegoNuevo(Construction.CookingFireNew __instance)
    {
        if (_fuegos != null && !_fuegos.Exists(f => f != null && f.Pointer == __instance.Pointer))
            _fuegos.Add(__instance);
    }

    internal static int Mareas =>
        _marY.Count;
    internal static int Fuegos =>
    _fuegos?.Count ?? -1;
    internal static int Apagadas;

    // ---------- sonido ----------
    private static FMOD.Studio.EventInstance _son;
    private static bool _suena;
    private static float _proxSon;
    internal static string Oye = "event:/SotF Events/Ambient/Wind/IntenseWind";
    private const string OyeOtro = "event:/SotF Events/Ambient/Wind/wind_open_snow";
    private const float Suave = .22f; // ese viento viene grabado muy alto: sin esto satura y tapa todo lo demás

    private static void Suena()
    {
        float v = Mathf.Clamp01((A.Viento - .4f) / .6f) * Config.Volumen.Value * Suave * (Adentro ? 0 : Techo ? .35f : 1f);
        if (v < .005f)
        {
            Callar();
            return;
        }
        var p = LocalPlayer.Transform.position;
        float t = Time.unscaledTime;
        if (_suena && _son.isValid())
        {
            _son.getPlaybackState(out var e);
            if (e != FMOD.Studio.PLAYBACK_STATE.STOPPED)
            {
                _son.setVolume(v);
                _son.set3DAttributes(FMODUnity.RuntimeUtils.To3DAttributes(p + Vector3.up * 3f));
                return;
            }
        }
        if (t < _proxSon)
            return;
        _proxSon = t + 1.5f;
        var s = FMOD_StudioSystem._instance;
        if (s == null)
            return;
        _son = s.PlayOneShot(Oye, p + Vector3.up * 3f, v, null);
        _suena = _son.isValid();
        if (_suena)
            _son.setVolume(v);
        else
            Oye = OyeOtro;
    }

    private static void Callar()
    {
        if (!_suena)
            return;
        _suena = false;
        try
        {
            if (_son.isValid())
                _son.stop(FMOD.Studio.STOP_MODE.ALLOWFADEOUT);
        }
        catch { }
    }
}
