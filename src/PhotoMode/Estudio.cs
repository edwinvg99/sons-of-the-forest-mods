// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// El estudio: filtros, cielo, luz y lente. Solo cambia lo que dibuja esta pantalla: la hora, el clima y la partida siguen iguales,
// y al salir se vuelve a mostrar lo que hay de verdad en ese momento.
using System;
using System.Collections.Generic;
using RedLoader;
using Sons.Atmosphere;
using Sons.Environment;
using Sons.Settings;
using TheForest.Utils;
using TheForest.World;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using static Comun.Idioma;
namespace PhotoMode;

internal enum Tiempo { Natural, Despejado, Nublado, Llovizna, Lluvia, Aguacero, Nieve, Ventisca }
internal sealed class Perilla
{
    internal readonly string Es, En;
    internal readonly float Min, Max, Base;
    internal readonly Func<float, string> Ver;
    internal float V;
    internal bool Puesta;

    internal Perilla(string es, string en, float min, float max, float b, Func<float, string> ver = null)
    {
        Es = es;
        En = en;
        Min = min;
        Max = max;
        Base = V = b;
        Ver = ver;
    }

    internal void Pon(float v)
    {
        V = Mathf.Clamp(v, Min, Max);
        Puesta = true;
        Estudio.Sucio = true;
    }

    internal void Quita()
    {
        V = Base;
        Puesta = false;
        Estudio.Sucio = true;
    }
}
internal sealed class Filtro
{
    internal string Es, En;
    internal bool Viejo;
    internal float Expo, Contraste, Color, Calor, Tinte, Vineta, Grano, Brilla;
    internal Color Tono = UnityEngine.Color.white, Sombra = new(.5f, .5f, .5f), Luz = new(.5f, .5f, .5f), Uno, Dos;
}
internal static class Estudio
{
    private static string Cien(float v) =>
        $"{Mathf.RoundToInt(v * 100)} %";
    private static string Mas(float v) =>
    $"{Mathf.RoundToInt(v):+0;-0;0}";
    private static string Grados(float v) =>
    $"{Mathf.RoundToInt(v):+0;-0;0}°";
    internal static readonly Perilla Fuerza = new("Fuerza del filtro", "Filter strength", 0, 1, 1, Cien), Expo = new("Brillo", "Brightness", -2, 2, 0, v => v.ToString("+0.0;-0.0;0")), Contraste = new("Contraste", "Contrast", -60, 60, 0, Mas), Color_ = new("Viveza del color", "Colour vividness", -100, 100, 0, Mas), Calor = new("Frío o cálido", "Cool or warm", -70, 70, 0, Mas), Vineta = new("Bordes oscuros", "Dark edges", 0, 1, 0, Cien), Grano = new("Grano de película", "Film grain", 0, 1, 0, Cien), Brilla = new("Resplandor", "Glow", 0, 1, 0, Cien),
        Hora = new("Hora", "Time", 0, 23.98f, 12, v => $"{(int)v}:{(int)(v % 1 * 60):00}"), Sol = new("Girar el sol y la luna", "Turn the sun and moon", -180, 180, 0, Grados), Nubes = new("Nubes", "Clouds", 0, 1, 0, Cien), Niebla = new("Niebla", "Fog", 0, 1, 0, Cien), Suelo = new("Nieve en el suelo", "Snow on the ground", 0, 1, 0, Cien),
        Foco = new("Luz de estudio", "Studio light", 0, 1, 0, Cien), Lado = new("Desde dónde", "Side", -180, 180, 40, Grados), Alto = new("Altura", "Height", -30, 80, 30, Grados), Tono = new("Color de la luz", "Light colour", 0, 1, .55f, v => v < .4f ? T("Azul", "Blue")
            : v < .62f ? T("Blanca", "White")
            : v < .85f ? T("Cálida", "Warm")
            : T("Roja", "Red")), Ambiente = new("Luz del ambiente", "Ambient light", 0, 2.5f, 1, Cien),
        Borroso = new("Desenfocar el fondo", "Blur the background", 0, 1, 0, Cien), Distancia = new("Distancia enfocada", "Focus distance", .4f, 40, 3, v => $"{v:0.0} m");
    internal static readonly Perilla[] DeFiltro = { Fuerza, Expo, Contraste, Color_, Calor, Vineta, Grano, Brilla }, DeCielo = { Hora, Sol, Nubes, Niebla, Suelo }, DeLuz = { Foco, Lado, Alto, Tono, Ambiente }, DeLente = { Borroso, Distancia };

    private static IEnumerable<Perilla> Todas
    {
        get
        {
            foreach (var l in new[] { DeFiltro, DeCielo, DeLuz, DeLente })
                foreach (var p in l)
                    yield return p;
        }
    }

    private static Color C(float r, float g, float b) => new(r, g, b);
    internal static readonly Filtro[] Filtros =
    {
        new() { Es = "Ninguno", En = "None", Uno = C(.45f, .5f, .6f), Dos = C(.45f, .5f, .6f) },
        new() { Es = "Cine", En = "Cinema", Contraste = 14, Color = -6, Sombra = C(.36f, .52f, .60f), Luz = C(.62f, .52f, .40f), Vineta = .24f, Uno = C(.10f, .36f, .45f), Dos = C(.95f, .62f, .32f) },
        new() { Es = "Atardecer", En = "Golden hour", Expo = .15f, Contraste = 8, Color = 12, Calor = 34, Tinte = 4, Brilla = .25f, Uno = C(.85f, .38f, .18f), Dos = C(1f, .82f, .42f) },
        new() { Es = "Hielo", En = "Ice", Contraste = 10, Color = -18, Calor = -38, Expo = .1f, Uno = C(.20f, .42f, .72f), Dos = C(.82f, .94f, 1f) },
        new() { Es = "Blanco y negro", En = "Black & white", Contraste = 18, Color = -100, Uno = C(.1f, .1f, .1f), Dos = C(.92f, .92f, .92f) },
        new() { Es = "Cine negro", En = "Noir", Contraste = 46, Color = -100, Expo = -.15f, Vineta = .45f, Grano = .45f, Uno = C(.02f, .02f, .02f), Dos = C(.70f, .70f, .70f) },
        new() { Es = "Sepia", En = "Sepia", Viejo = true, Contraste = 6, Vineta = .28f, Grano = .2f, Uno = C(.28f, .18f, .10f), Dos = C(.90f, .74f, .50f) },
        new() { Es = "Foto vieja", En = "Old photo", Contraste = -16, Color = -32, Calor = 16, Tinte = 6, Expo = .2f, Sombra = C(.50f, .46f, .58f), Luz = C(.60f, .55f, .42f), Vineta = .35f, Grano = .55f, Uno = C(.42f, .36f, .46f), Dos = C(.88f, .80f, .60f) },
        new() { Es = "Terror", En = "Horror", Contraste = 26, Color = -48, Calor = -14, Tinte = -14, Expo = -.45f, Vineta = .48f, Grano = .35f, Uno = C(.04f, .10f, .08f), Dos = C(.45f, .62f, .52f) },
        new() { Es = "Sangre", En = "Blood", Contraste = 24, Color = -22, Tono = C(1.22f, .66f, .60f), Expo = -.1f, Vineta = .42f, Uno = C(.16f, .01f, .02f), Dos = C(.92f, .22f, .20f) },
        new() { Es = "Sueño", En = "Dream", Contraste = -12, Color = 6, Expo = .45f, Calor = -8, Tinte = 16, Sombra = C(.54f, .45f, .68f), Luz = C(.64f, .50f, .62f), Brilla = .65f, Uno = C(.62f, .50f, .86f), Dos = C(1f, .82f, .90f) },
        new() { Es = "Vivo", En = "Vivid", Contraste = 16, Color = 34, Uno = C(.10f, .55f, .30f), Dos = C(.25f, .65f, 1f) },
    };
    internal static int Elegido;
    internal static Tiempo Clima;
    internal static bool Congelado, Franjas, Guia, Sucio;
    internal static bool Solo =>
    !BoltNetwork.isRunning;

    // ---------- recordar lo último ----------
    private static (float V, bool P)[] _memo;
    private static int _memoF;
    private static Tiempo _memoC;
    private static bool _memoB;
    internal static bool HayMemo =>
    _memo != null && !Tocado;

    internal static bool Tocado
    {
        get
        {
            if (Elegido != 0 || Clima != 0 || Congelado || Franjas || Lindo)
                return true;
            foreach (var p in Todas)
                if (p.Puesta)
                    return true;
            return false;
        }
    }

    private static void Guardar()
    {
        if (!Tocado)
            return;
        var l = new List<(float, bool)>();
        foreach (var p in Todas)
            l.Add((p.V, p.Puesta));
        _memo = l.ToArray();
        _memoF = Elegido;
        _memoC = Clima;
        _memoB = Franjas;
    }

    internal static void Repetir()
    {
        if (_memo == null)
            return;
        int i = 0;
        foreach (var p in Todas)
        {
            (p.V, p.Puesta) = _memo[i++];
        }
        Elegido = _memoF;
        Franjas = _memoB;
        Pon(_memoC);
        Sucio = true;
    }

    internal static void Limpiar()
    {
        foreach (var p in Todas)
            p.Quita();
        Elegido = 0;
        Franjas = Guia = false;
        Congelar(false);
        Embellecer(false);
        Pon(Tiempo.Natural);
        Sucio = true;
    }

    // ---------- entrar y salir ----------
    private static bool _va;
    private static ColorAdjustments _bC;
    private static float _bExpo, _bCon, _bSat, _bTemp, _bTint, _bVin, _bGra, _bBri, _bInd = 1, _bRef = 1;
    private static Color _bFil = Color.white, _bSom = C(.5f, .5f, .5f), _bLuz = C(.5f, .5f, .5f);
    private static float _bBal;

    internal static void Entrar()
    {
        foreach (var p in Todas)
        {
            p.V = p.Base;
            p.Puesta = false;
        }
        Elegido = 0;
        Clima = Tiempo.Natural;
        Congelado = Franjas = Guia = false;
        _va = true;
        Sucio = false;
        _cielo = null;
        _pusoHora = _pusoSol = _pusoNieve = false;
        _forzado = false;
        Hora.V = HoraReal();
        // Los filtros se suman a lo que ya tiene puesto el juego (su filtro de color, la noche roja...), no lo reemplazan.
        try
        {
            var s = VolumeManager.instance.stack;
            TC De<TC>() where TC : VolumeComponent => s.GetComponent(Il2CppInterop.Runtime.Il2CppType.Of<TC>())?.TryCast<TC>();
            var c = De<ColorAdjustments>();
            if (c != null)
            {
                _bExpo = c.postExposure.value;
                _bCon = c.contrast.value;
                _bSat = c.saturation.value;
                _bFil = c.colorFilter.value;
            }
            var w = De<WhiteBalance>();
            if (w != null)
            {
                _bTemp = w.temperature.value;
                _bTint = w.tint.value;
            }
            var v = De<Vignette>();
            if (v != null)
                _bVin = v.intensity.value;
            var g = De<FilmGrain>();
            if (g != null)
                _bGra = g.intensity.value;
            var b = De<Bloom>();
            if (b != null)
                _bBri = b.intensity.value;
            var t = De<SplitToning>();
            if (t != null)
            {
                _bSom = t.shadows.value;
                _bLuz = t.highlights.value;
                _bBal = t.balance.value;
            }
            var i = De<IndirectLightingController>();
            if (i != null)
            {
                _bInd = i.indirectDiffuseLightingMultiplier.value;
                _bRef = i.reflectionLightingMultiplier.value;
            }
        }
        catch (Exception ex) { RLog.Warning("[Photo] base: " + ex.Message); }
    }

    internal static void Salir()
    {
        if (!_va)
            return;
        _va = false;
        Guardar();
        void H(Action f)
        {
            try
            {
                f();
            }
            catch (Exception ex)
            {
                RLog.Warning("[Photo] leave: " + ex.Message);
            }
        }
        H(() => Embellecer(false));
        H(() =>
        {
            if (Congelado)
                Congelar(false);
        });
        H(() =>
        {
            if (_v != null)
            {
                UnityEngine.Object.Destroy(_v.gameObject);
                UnityEngine.Object.Destroy(_perfil);
                _v = null;
                _perfil = null;
            }
        });
        H(() =>
        {
            if (_foco != null)
                UnityEngine.Object.Destroy(_foco);
            _foco = null;
        });
        Clima = Tiempo.Natural;
        H(() =>
        {
            if (_forzado)
                Efectos();
        });
        H(SolDeVuelta);
        H(() => Estrellas(true));
        H(() =>
        {
            if (_lluvia != null)
                _lluvia.position = _lluviaEn;
            _lluvia = null;
        });
        H(NieveDeVuelta);
        H(HoraDeVuelta);
        _cielo = null;
    }

    // ---------- cada cuadro, justo antes de dibujar ----------
    private static float _prox;

    internal static void Cuadro(Vector3 ojo, float yaw, Vector3 yo)
    {
        if (!_va)
            return;
        if (Sucio)
        {
            Sucio = false;
            Pantalla();
            if (NieveQue > 0)
                Nevar();
            else
                NieveDeVuelta();
            if (!Hora.Puesta && !Sol.Puesta)
                HoraDeVuelta();
        }
        if (Hora.Puesta || Sol.Puesta)
            Girar();
        if (Cubre > .3f)
            Estrellas(false);
        Sombra();
        if (_lluvia != null)
            _lluvia.position = ojo;
        Alumbrar(ojo, yaw, yo);
        float t = Time.unscaledTime;
        if (t < _prox)
            return;
        _prox = t + .4f;
        if (_forzado || Clima != 0)
            Efectos();
        if (_pusoNieve)
            Nevar();
    }

    // ---------- filtros y lente ----------
    private static Volume _v;
    private static VolumeProfile _perfil;
    private static ColorAdjustments _c;
    private static WhiteBalance _w;
    private static Vignette _vi;
    private static FilmGrain _g;
    private static Bloom _b;
    private static SplitToning _s;
    private static DepthOfField _d;
    private static Fog _f;
    private static IndirectLightingController _i;
    private static TC Agrega<TC>() where TC : VolumeComponent =>
        _perfil.Add(Il2CppInterop.Runtime.Il2CppType.Of<TC>(), false).Cast<TC>();

    private static void Pantalla()
    {
        if (_v == null)
        {
            var o = new GameObject("ModoFotoEstudio") { hideFlags = HideFlags.HideAndDontSave };
            UnityEngine.Object.DontDestroyOnLoad(o);
            _v = o.AddComponent<Volume>();
            _v.isGlobal = true;
            _v.priority = 6000;
            _perfil = ScriptableObject.CreateInstance<VolumeProfile>();
            _perfil.hideFlags = HideFlags.HideAndDontSave;
            _v.sharedProfile = _perfil;
            _c = Agrega<ColorAdjustments>();
            _w = Agrega<WhiteBalance>();
            _vi = Agrega<Vignette>();
            _g = Agrega<FilmGrain>();
            _b = Agrega<Bloom>();
            _s = Agrega<SplitToning>();
            _d = Agrega<DepthOfField>();
            _f = Agrega<Fog>();
            _i = Agrega<IndirectLightingController>();
            _n = Agrega<VolumetricClouds>();
            _ps = Agrega<PhysicallyBasedSky>();
            _mx = Agrega<ChannelMixer>();
        }
        Nublar();
        {
            var fi = Filtros[Elegido];
            float kk = Fuerza.V;
            _mx.active = fi.Viejo && kk > 0;
            if (_mx.active)
            {
                void M(ClampedFloatParameter p, float yo, float mezcla) => p.Override(Mathf.Lerp(yo, mezcla, kk));
                M(_mx.redOutRedIn, 100, 39);
                M(_mx.redOutGreenIn, 0, 72);
                M(_mx.redOutBlueIn, 0, 14);
                M(_mx.greenOutRedIn, 0, 29);
                M(_mx.greenOutGreenIn, 100, 57);
                M(_mx.greenOutBlueIn, 0, 11);
                M(_mx.blueOutRedIn, 0, 18);
                M(_mx.blueOutGreenIn, 0, 36);
                M(_mx.blueOutBlueIn, 100, 7);
            }
        }      // sepia: la saturación se aplica al final y borraría el tono
        var aire = Aire;
        float bruma = Mathf.Max(Niebla.V, Niebla.Puesta ? 0 : aire.Bruma);
        var q = Filtros[Elegido];
        float k = Fuerza.V;
        float expo = q.Expo * k + Expo.V + aire.Expo, con = q.Contraste * k + Contraste.V, sat = q.Color * k + Color_.V - (Clima > Tiempo.Despejado ? 30 * aire.Nube : 0), cal = q.Calor * k + Calor.V + Frio, tin = q.Tinte * k, vin = Mathf.Clamp01(Mathf.Max(_bVin, q.Vineta * k + Vineta.V * .7f)), gra = Mathf.Clamp01(_bGra + q.Grano * k + Grano.V), bri = Mathf.Clamp01(_bBri + (q.Brilla * k + Brilla.V) * .75f);
        bool f = Elegido != 0 && k > 0;
        _c.active = f || expo != 0 || con != 0 || sat != 0;
        _c.postExposure.Override(_bExpo + expo);
        _c.contrast.Override(Mathf.Clamp(_bCon + con, -100, 100));
        _c.saturation.Override(Mathf.Clamp(_bSat + sat, -100, 100));
        _c.colorFilter.Override(_bFil * Color.Lerp(Color.white, q.Tono, k));
        _w.active = cal != 0 || tin != 0;
        _w.temperature.Override(Mathf.Clamp(_bTemp + cal, -100, 100));
        _w.tint.Override(Mathf.Clamp(_bTint + tin, -100, 100));
        _vi.active = vin > _bVin;
        _vi.intensity.Override(vin);
        _vi.smoothness.Override(.45f);
        _vi.color.Override(Color.black);
        _g.active = gra > _bGra;
        _g.type.Override(FilmGrainLookup.Medium2);
        _g.intensity.Override(gra);
        _g.response.Override(.55f);
        _b.active = bri > _bBri;
        _b.intensity.Override(bri);
        _b.scatter.Override(.78f);
        _s.active = f && (q.Sombra != C(.5f, .5f, .5f) || q.Luz != C(.5f, .5f, .5f));
        _s.shadows.Override(Color.Lerp(_bSom, q.Sombra, k));
        _s.highlights.Override(Color.Lerp(_bLuz, q.Luz, k));
        _s.balance.Override(_bBal);
        float d = Distancia.V, a = Borroso.V;
        _d.active = a > .01f;
        _d.focusMode.Override(DepthOfFieldMode.Manual);
        _d.nearFocusStart.Override(0);
        _d.nearFocusEnd.Override(d * Mathf.Lerp(.35f, .72f, a));
        _d.farFocusStart.Override(d * Mathf.Lerp(2.2f, 1.25f, a));
        _d.farFocusEnd.Override(d * Mathf.Lerp(30f, 3.2f, Mathf.Sqrt(a)));
        _d.m_FarMaxBlur.Override(Mathf.Lerp(3, 14, a));
        _d.m_NearMaxBlur.Override(Mathf.Lerp(2, 7, a));
        _f.active = bruma > .01f;
        if (_f.active)
        {
            float y = LocalPlayer.Transform.position.y;
            _f.enabled.Override(true);
            _f.colorMode.Override(FogColorMode.SkyColor);
            _f.enableVolumetricFog.Override(false);
            _f.tint.Override(Clima > Tiempo.Despejado ? new Color(.88f, 1f, .94f) : new Color(.86f, 1.02f, .80f));
            _f.meanFreePath.Override(Mathf.Exp(Mathf.Lerp(Mathf.Log(900), Mathf.Log(9), bruma)));
            _f.maxFogDistance.Override(5000);
            _f.baseHeight.Override(y + 25);
            _f.maximumHeight.Override(y + 300);
        }
        _i.active = Ambiente.Puesta;
        _i.indirectDiffuseLightingMultiplier.Override(_bInd * Ambiente.V);
        _i.reflectionLightingMultiplier.Override(_bRef * Mathf.Sqrt(Ambiente.V));
    }

    // ---------- la hora: el juego reparte la hora entre quienes la muestran; aquí se les da otra solo a los del cielo ----------
    private static readonly HashSet<string> _quienes = new() { "DirectionalLightRotation", "PostEffectsTimeOfDay", "ReflectionProbeTimeOfDay", "ReflectionProbeTimeOfDayComplex", "SimpleStars", "CloudManager", "CrestOceanTimeOfDay" };
    private static List<TimeOfDayBehaviour> _cielo;
    private static List<DirectionalLightRotation> _astros;
    private static bool _pusoHora;

    internal static float HoraReal()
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

    private static void Girar()
    {
        Buscar();
        var real = TimeOfDayHolder.GetTimeOfDay();
        float h = Hora.Puesta ? Hora.V : real.Hours + real.Minutes / 60f + real.Seconds / 3600f;
        int s = Mathf.RoundToInt(h * 3600);
        var t = new TimeOfDay(real.Days, s / 3600 % 24, s / 60 % 60, s % 60, 0);
        _pusoHora = true;
        foreach (var b in _cielo)
            if (b != null)
                b.UpdateTime(t, t);
        if (Sol.V != 0)
            foreach (var a in _astros)
                if (a != null)
                {
                    var x = a._target == null ? a.transform : a._target;
                    x.rotation = Quaternion.AngleAxis(Sol.V, Vector3.up) * x.rotation;
                }
    }

    private static void HoraDeVuelta()
    {
        if (!_pusoHora)
            return;
        _pusoHora = false;
        var t = TimeOfDayHolder.GetTimeOfDay();
        if (_cielo != null)
            foreach (var b in _cielo)
                if (b != null)
                    b.UpdateTime(t, t);
    }

    // ---------- lluvia y nieve: solo las gotas y los copos; para el juego sigue el clima de verdad ----------
    private static bool _forzado;
    private static Transform _lluvia;
    private static Vector3 _lluviaEn;

    internal static void Pon(Tiempo c)
    {
        Clima = c;
        _forzado = _forzado || c != 0;
        Sucio = true;
        _prox = 0;
    }

    private static void Efectos()
    {
        var w = WeatherSystem.Instance;
        var r = WeatherSystem.GetRainTypes();
        if (w == null || r == null)
            return;
        RainEffectController q = null, q2 = null;
        if (Clima == Tiempo.Natural)
        {
            _forzado = false;
            int n = (int)w.CurrentRainType;
            bool nieva = w.IsSnowing;
            if (w.IsRaining || nieva)
                q = n switch { 1 => nieva ? r.SnowLight : r.RainLight, 2 => nieva ? r.SnowMedium : r.RainMedium, 3 => nieva ? r.SnowHeavy : r.RainHeavy, _ => null };
        }
        else
            q = Clima switch { Tiempo.Llovizna => r.RainLight, Tiempo.Lluvia => r.RainMedium, Tiempo.Aguacero => r.RainHeavy, Tiempo.Nieve => r.SnowMedium, Tiempo.Ventisca => r.SnowHeavy, _ => null };
        if (Clima == Tiempo.Aguacero)
            q2 = r.RainMedium;
        else if (Clima == Tiempo.Ventisca)
            q2 = r.SnowMedium;      // con una sola casi no se nota en una foto
        foreach (var x in new[] { r.RainLight, r.RainMedium, r.RainHeavy, r.SnowLight, r.SnowMedium, r.SnowHeavy })
        {
            if (x == null || x == q || x == q2 || !x._effectIsActive)
                continue;
            x.SetActive(false);
            if ((Congelado || Clima != 0) && x._rainParticles != null)
                foreach (var p in x._rainParticles)
                    if (p != null)
                        p.Clear(true);
        }
        if (Clima != 0 && q != null && _lluvia == null)
        {
            _lluvia = r.transform;
            _lluviaEn = _lluvia.position;
        }
        foreach (var x in new[] { q, q2 })
        {
            if (x == null || x._effectIsActive)
                continue;
            if (!r.gameObject.activeSelf)
                r.gameObject.SetActive(true);
            x.SetActive(true);
            if (Clima != 0)
                Caer(x);
        }
    }

    /// <summary>Caen desde muy arriba: se adelantan unos segundos para que ya estén en la foto, aunque el mundo esté quieto.</summary>
    private static void Caer(RainEffectController q)
    {
        if (q._rainParticles == null)
            return;
        foreach (var p in q._rainParticles)
            if (p != null)
            {
                p.Simulate(6, true, true);
                p.Play(true);
            }
    }

    // ---------- nubes ----------
    /// <summary>Qué tanto cubre el cielo, cuánta bruma lleva y cuánto sol deja pasar cada clima.</summary>
    private static (float Nube, float Bruma, float Sol, float Expo) Aire =>
        Clima switch { Tiempo.Despejado => (0, 0, 1, 0), Tiempo.Nublado => (.72f, .05f, .55f, .15f), Tiempo.Llovizna => (.66f, .10f, .55f, .15f), Tiempo.Lluvia => (.80f, .18f, .42f, .45f), Tiempo.Aguacero => (.92f, .25f, .34f, 1.15f), Tiempo.Nieve => (.74f, .20f, .55f, .3f), Tiempo.Ventisca => (.92f, .46f, .40f, 1.15f), _ => (-1, 0, 1, 0) };
    private static float Frio =>
    Clima switch { Tiempo.Nublado or Tiempo.Llovizna => -10, Tiempo.Lluvia => -16, Tiempo.Aguacero => -20, Tiempo.Nieve => -16, Tiempo.Ventisca => -22, _ => 0 };
    private static float Cubre =>
        Nubes.Puesta ? Nubes.V : Aire.Nube;
    private static VolumetricClouds _n;
    private static PhysicallyBasedSky _ps;
    private static ChannelMixer _mx;
    private static SunMoonShadowSwitcher _luces;
    private static bool _pusoSol;

    private static void Nublar()
    {
        float v = Cubre;
        _ps.active = v > .3f;
        if (_ps.active)
            _ps.spaceEmissionMultiplier.Override(0);      // con el cielo cubierto no hay estrellas
        Estrellas(v <= .3f);
        _n.active = v >= 0;
        if (v < 0)
            return;
        _n.enable.Override(v > .02f);
        _n.cloudControl.Override(VolumetricClouds.CloudControl.Simple);
        _n.cloudPreset.Override(VolumetricClouds.CloudPresets.Custom);
        _n.densityMultiplier.Override(Mathf.Lerp(.12f, .55f, v));
        _n.shapeFactor.Override(Mathf.Lerp(.97f, .50f, Mathf.Sqrt(v)));
        _n.erosionFactor.Override(Mathf.Lerp(.85f, .45f, v));
    }

    private static void Buscar()
    {
        if (_cielo == null)
        {
            _cielo = new();
            _astros = new();
            foreach (var b in UnityEngine.Object.FindObjectsOfType<TimeOfDayBehaviour>())
            {
                string n = b.GetIl2CppType().Name;
                if (!_quienes.Contains(n))
                    continue;
                _cielo.Add(b);
                var r = b.TryCast<DirectionalLightRotation>();
                if (r != null)
                    _astros.Add(r);
            }
        }
    }

    private static readonly List<Renderer> _estrellas = new();

    /// <summary>Las estrellas son un objeto que se dibuja por encima de las nubes: con el cielo cubierto se esconden.</summary>
    private static void Estrellas(bool ver)
    {
        if (ver)
        {
            foreach (var g in _estrellas)
                if (g != null)
                    g.forceRenderingOff = false;
            _estrellas.Clear();
            return;
        }
        if (_estrellas.Count > 0)
            return;
        Buscar();
        foreach (var b in _cielo)
        {
            var x = b == null ? null : b.TryCast<SimpleStars>();
            if (x == null || x._starTransform == null)
                continue;
            foreach (var r in x._starTransform.GetComponentsInChildren<Renderer>(true))
            {
                r.forceRenderingOff = true;
                _estrellas.Add(r);
            }
        }      // se apaga el dibujo y no el objeto, que lo maneja el juego
    }

    /// <summary>El juego vuelve a calcular la fuerza del sol en cada cuadro; aquí solo se baja para dibujar.</summary>
    private static void Sombra()
    {
        float k = Nubes.Puesta ? Mathf.Lerp(1, .12f, Mathf.Clamp01((Nubes.V - .45f) / .55f)) : Aire.Sol;
        if (k >= .999f)
        {
            SolDeVuelta();
            return;
        }
        if (_luces == null)
            _luces = UnityEngine.Object.FindObjectOfType<SunMoonShadowSwitcher>(true);
        if (_luces == null)
            return;
        _pusoSol = true;
        if (_luces._sunLightHdData != null)
            _luces._sunLightHdData.lightDimmer = _luces._sunLightDimmer * k;
        if (_luces._moonLightHdData != null)
            _luces._moonLightHdData.lightDimmer = _luces._moonLightDimmer * k;
    }

    private static void SolDeVuelta()
    {
        if (!_pusoSol)
            return;
        _pusoSol = false;
        if (_luces == null)
            return;
        if (_luces._sunLightHdData != null)
            _luces._sunLightHdData.lightDimmer = _luces._sunLightDimmer;
        if (_luces._moonLightHdData != null)
            _luces._moonLightHdData.lightDimmer = _luces._moonLightDimmer;
    }

    // ---------- nieve en el suelo ----------
    private static SnowProfile _nieve, _nieveAntes;
    private static bool _pusoNieve, _nieveForzada;
    private static float NieveQue =>
    Suelo.Puesta ? Suelo.V : Clima is Tiempo.Nieve or Tiempo.Ventisca ? 1 : 0;

    private static void Nevar()
    {
        var s = SnowHeightManager.Instance;
        if (s == null)
            return;
        var de = s._isWinter ? s._winterSnowProfile : s._defaultSnowProfile;
        if (de == null)
            return;
        if (!_pusoNieve)
        {
            _pusoNieve = true;
            _nieveAntes = s._editSnowProfile;
            _nieveForzada = s._forceEditProfile;
            _nieve ??= new SnowProfile();
        }
        float k = Mathf.SmoothStep(0, 1, NieveQue);
        _nieve._snowHeight = Mathf.Lerp(de._snowHeight, Mathf.Min(de._snowHeight, 6), k);
        _nieve._snowAmount = Mathf.Max(de._snowAmount, 1);
        _nieve._fadeRange = Mathf.Lerp(de._fadeRange, 14, k);
        s._editSnowProfile = _nieve;
        s._forceEditProfile = true;
        s._forceUpdate = true;
    }

    private static void NieveDeVuelta()
    {
        if (!_pusoNieve)
            return;
        _pusoNieve = false;
        var s = SnowHeightManager.Instance;
        if (s == null)
            return;
        s._editSnowProfile = _nieveAntes;
        s._forceEditProfile = _nieveForzada;
        if (!_nieveForzada)
            s.ApplyProfile(SnowProfile.Lerp(s._defaultSnowProfile, s._winterSnowProfile, s._currentWinterFactor));
        s._forceUpdate = true;
    }      // el juego solo la repinta al cambiar la estación

    // ---------- los gráficos: al máximo solo mientras dura la foto ----------
    private static readonly (string Clave, string Alto)[] _altos = { ("DrawDistance", "Ultra"), ("AmbientOcclusionQuality", "Ultra"), ("ShadowQuality", "Ultra"), ("FogQuality", "HIGH"), ("TerrainParallaxDistance", "HIGH"), ("BillboardQuality", "HIGH"), ("AnisotropicQuality", "ON"), ("TerrainAnisoLevel", "HIGH"), ("GrassQuality", "HIGH"), ("CloudType", "HIGH"), ("WaterQuality", "HIGH") };
    private static readonly string[] _prende = { "MicroShadowing", "ContactShadows", "ScreenSpaceReflection" };
    internal static bool Lindo;
    private static readonly List<(string, string)> _antesT = new();
    private static readonly List<(string, bool)> _antesB = new();

    /// <summary>El juego guarda en disco lo que se cambia: los ajustes del jugador se anotan aparte y vuelven al salir, o al abrir el juego si se cerró a mitad de una foto.</summary>
    internal static void Embellecer(bool si)
    {
        if (si == Lindo) return;
        Lindo = si;
        if (si)
        {
            _antesT.Clear();
            _antesB.Clear();
            foreach (var (k, v) in _altos)
            {
                string c = "Graphics." + k, a = GameSettingsManager.GetSetting(c, "");
                if (string.IsNullOrEmpty(a) || a == v)
                    continue;
                _antesT.Add((c, a));
            }
            foreach (var k in _prende)
            {
                string c = "Graphics." + k;
                if (GameSettingsManager.GetSetting(c, true))
                    continue;
                _antesB.Add((c, false));
            }
            var l = new List<string>();
            foreach (var (c, a) in _antesT) l.Add(c + "=" + a);
            foreach (var (c, _) in _antesB) l.Add(c + "=no");
            System.IO.File.WriteAllLines(Respaldo, l);
            foreach (var (c, _) in _antesT) GameSettingsManager.SetSetting(c, Array.Find(_altos, x => "Graphics." + x.Clave == c).Alto);
            foreach (var (c, _) in _antesB) GameSettingsManager.SetSetting(c, true);
        }
        else Recuperar();
    }

    private static string Respaldo =>
        System.IO.Path.Combine(Application.dataPath, "..", "UserData", "PhotoMode_graphics.txt");

    /// <summary>Devuelve los gráficos anotados, si hay. Se llama al salir de la foto y al abrir el juego.</summary>
    internal static void Recuperar()
    {
        try
        {
            if (!System.IO.File.Exists(Respaldo))
                return;
            foreach (var x in System.IO.File.ReadAllLines(Respaldo))
            {
                int i = x.IndexOf('=');
                if (i < 1)
                    continue;
                string c = x.Substring(0, i), v = x.Substring(i + 1);
                if (v == "no")
                    GameSettingsManager.SetSetting(c, false);
                else
                    GameSettingsManager.SetSetting(c, v);
            }
            GameSettingsManager.Save();
            System.IO.File.Delete(Respaldo);
        }
        catch (Exception ex) { RLog.Warning("[Photo] graphics: " + ex.Message); }
    }

    // ---------- la luz de estudio ----------
    private static GameObject _foco;
    private static HDAdditionalLightData _hd;

    private static void Alumbrar(Vector3 ojo, float yaw, Vector3 yo)
    {
        if (Foco.V < .005f)
        {
            if (_foco != null && _foco.activeSelf) _foco.SetActive(false);
            return;
        }
        if (_foco == null)
        {
            _foco = new GameObject("ModoFotoLuz") { hideFlags = HideFlags.HideAndDontSave };
            UnityEngine.Object.DontDestroyOnLoad(_foco);
            _hd = GameObjectExtension.AddHDLight(_foco, HDLightTypeAndShape.ConeSpot);
            _hd.EnableShadows(true);
            _hd.affectsVolumetric = false;
            _hd.SetRange(14);
            _hd.SetSpotAngle(48, 0);
        }
        if (!_foco.activeSelf)
            _foco.SetActive(true);
        var hacia = Quaternion.Euler(-Alto.V, yaw + 180 + Lado.V, 0) * Vector3.forward;
        var blanco = yo + Vector3.down * .35f;
        _foco.transform.SetPositionAndRotation(blanco + hacia * 2.8f, Quaternion.LookRotation(-hacia));
        float n = Tono.V;
        var azul = new Color(.35f, .55f, 1f);
        var cal = new Color(1f, .70f, .42f);
        var rojo = new Color(1f, .16f, .10f);
        _hd.SetColor(n < .5f ? Color.Lerp(azul, Color.white, n * 2)
            : n < .75f ? Color.Lerp(Color.white, cal, (n - .5f) * 4)
            : Color.Lerp(cal, rojo, (n - .75f) * 4));
        _hd.SetIntensity(Mathf.Exp(Mathf.Lerp(Mathf.Log(FocoMin), Mathf.Log(FocoMax), Foco.V)), LightUnit.Candela);
    }

    internal static float FocoMin = 700, FocoMax = 3000000;

    // ---------- el mundo quieto (solo cuando se juega sin nadie más) ----------
    private static float _ritmo = 1;

    internal static void Congelar(bool si)
    {
        if (si == Congelado || si && !Solo)
            return;
        Congelado = si;
        if (si)
        {
            _ritmo = Time.timeScale;
            Time.timeScale = 0;
        }
        else if (Time.timeScale == 0)
            Time.timeScale = _ritmo > 0 ? _ritmo : 1;
        Sucio = true;
    }
#if PRUEBA
    /// <summary>Todo lo que este mod podría dejar cambiado, para comparar antes y después.</summary>
    internal static void Lluvias()
    {
        var r = WeatherSystem.GetRainTypes();
        RLog.Msg($"[F] grupo {r.name} act {r.gameObject.activeInHierarchy} en {r.transform.position} padre {r.transform.parent?.name} cam {Camera.main.transform.position}");
        {
            string cs = "";
            foreach (var c in r.gameObject.GetComponents<MonoBehaviour>())
                cs += c.GetIl2CppType().Name + " ";
            CloudManager.TryGetInstance(out var m);
            RLog.Msg($"[F] comp {cs} · nube actual {m._currentCloudStormFactor:F2} meta {m._cloudStormFactor:F2} fija {m._lockedCloudStormFactor:F2} cubre {m.CloudOvercastCurrent:F2}/{m.CloudOvercastTarget:F2} perfil {m._currentCloudProfile}>{m._nextCloudProfile} {m._currentCloudProfileFactor:F2} luz {m._currentLighting:F2}/{m._lightingTarget:F2} directa {m._currentDirectLight:F2}/{m._directLightTarget:F2} estado {m._cloudState} moja {WeatherSystem.Instance._wetnessCurrent:F2}");
        }
        foreach (var x in new[] { r.RainHeavy, r.SnowHeavy })
            if (x != null)
            {
                RLog.Msg($"[F] {x.name} act {x.gameObject.activeInHierarchy} efecto {x._effectIsActive} n {x._rainParticles?.Count} en {x.transform.position}");
                if (x._rainParticles != null)
                    foreach (var p in x._rainParticles)
                        if (p != null)
                            RLog.Msg($"[F]   {p.name} act {p.gameObject.activeInHierarchy} suena {p.isPlaying} emite {p.isEmitting} hay {p.particleCount} capa {p.gameObject.layer} en {p.transform.position}");
            }
    }

    internal static void Dice()
    {
        var w = WeatherSystem.Instance;
        var r = WeatherSystem.GetRainTypes();
        CloudManager.TryGetInstance(out var m);
        var s = SnowHeightManager.Instance;
        var l = new List<string>();
        foreach (var x in new[] { r.RainLight, r.RainMedium, r.RainHeavy, r.SnowLight, r.SnowMedium, r.SnowHeavy })
            l.Add(x._effectIsActive ? "1" : "0");
        string sol = "";
        foreach (var a in UnityEngine.Object.FindObjectsOfType<DirectionalLightRotation>())
            sol += $" {a.name}{(a._target == null ? a.transform : a._target).eulerAngles}";
        RLog.Msg($"[F] real {HoraReal():F2} llueve {w.IsRaining} nieva {w.IsSnowing} tipo {w.CurrentRainType} gotas {string.Join("", l)} nube {m._currentCloudStormFactor:F2}/{m._cloudStormFactor:F2} fija {m._lockedCloudStormFactor:F2} nieve {s._forceEditProfile} {s.CurrentSnowHeight:F0} ritmo {Time.timeScale} volumen {_v != null} foco {_foco != null}{sol}");
    }
#endif
}
