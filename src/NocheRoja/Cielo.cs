// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// El cielo de la noche roja: el color, la niebla y la luna. Al terminar todo queda como el juego lo tenía.
using System;
using Comun;
using Il2CppInterop.Runtime;
using RedLoader;
using Sons.Atmosphere;
using TheForest.Utils;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
namespace NocheRoja;

internal static class Cielo
{
    private static Volume _v;
    private static float _k, _puso = -1, _prox;
    private static Fog _f;
    private static SunMoonShadowSwitcher _luces;
    private static Color _luna;
    private static bool _tomada, _roto;
    private static Color _faz;
    internal static float Fuerza =>
    _k;
    internal static float Prueba_ = -1;
    private static ColorAdjustments _c;
    internal static Color Filtro, Bruma;
    internal static float Expo = 1.2f, Ve = 230f, Luz = 2f, Ambiente = .75f, Lejos = 9000f, Grande = 46f, Alta = 22f, Brillo = .95f, HaloLuz = .3f;
    private static float _dim = 1, _diam = .5f;
    private static Color _brilla;
    private static IndirectLightingController _i;

    /// <summary>El rojo depende del filtro de color que tenga puesto cada quien: con el verde hace falta mucho más para que se note.</summary>
    private static bool Tono()
    {
        string f = null;
        try
        {
            f = Sons.Settings.GameSettingsManager.GetSetting("Graphics.ColorGrade", "Default");
        }
        catch { }
        bool verde = f == "Forage";
        if (verde == _verde && Filtro.a > 0)
            return false;
        _verde = verde;
        Filtro = verde ? new(1.35f, .70f, .60f) : new(1.25f, .80f, .74f);
        Bruma = verde ? new(700f, 18f, 10f) : new(320f, 12f, 9f);
        return true;
    }

    private static bool _verde;

    internal static void Olvidar()
    {
        _k = 0;
        Disco();
        _puso = -1;
        Luna(0);
        if (_v != null)
            UnityEngine.Object.Destroy(_v.gameObject);
        _v = null;
        _f = null;
        Zonas.Tono(1);
        _luces = null;
        _tomada = false;
    }

    /// <summary>Al atardecer del día que toca ya se nota algo; al salir la luna, todo.</summary>
    private static float Quiere()
    {
        if (Prueba_ >= 0)
            return Prueba_;
        if (LocalPlayer.IsInCaves)
            return 0;
        if (Juego.Noche != null)
            return 1;
        var m = Juego.M;
        if (m.Proxima < 0)
            return 0;
        double h = Juego.Hora();
        int dia = (int)(h / 24);
        double hoy = h - dia * 24;
        if (dia != m.Proxima || hoy < Motor.Atarde)
            return 0;
        return (float)((hoy - Motor.Atarde) / (Motor.Empieza - Motor.Atarde)) * .45f;
    }

    internal static void Paso()
    {
        Cambia();
        Disco();
    }

    private static void Cambia()
    {
        float q = Quiere() * Config.Cielo.Value;
        if (_k == q && q == 0)
        {
            if (_puso >= 0)
            {
                _puso = -1;
                Zonas.Tono(1); /* con > 0 nunca entraba: el último paso ya deja 0, y la luna del juego se quedaba cambiada */ if (_v != null)
                    _v.enabled = false;
                Luna(0);
            }
            return;
        }
        _k = Mathf.MoveTowards(_k, q, Time.unscaledDeltaTime * .16f);
        if (Time.unscaledTime > _prox && _k > 0)
        {
            _prox = Time.unscaledTime + 1f;
            Luna(_k);
            if (_c != null && Tono())
            {
                _c.colorFilter.Override(Filtro);
                _f.color.Override(Bruma);
            }
            if (_f != null)
            {
                float y = LocalPlayer.Transform.position.y;
                _f.baseHeight.Override(y + 20f);
                _f.maximumHeight.Override(y + 260f);
            }
        }
        if (Mathf.Abs(_k - _puso) < .004f && _k != q)
            return;
        if (_k == _puso)
            return;
        _puso = _k;
        try
        {
            if (_v == null)
            {
                Tono();
                var g = new GameObject("NocheRojaCielo") { hideFlags = HideFlags.HideAndDontSave };
                UnityEngine.Object.DontDestroyOnLoad(g);
                g.layer = 0;
                _v = g.AddComponent<Volume>();
                _v.isGlobal = true;
                _v.priority = 4;
                var p = ScriptableObject.CreateInstance<VolumeProfile>();
                p.hideFlags = HideFlags.HideAndDontSave;
                _v.sharedProfile = p;
                var c = p.Add(Il2CppType.Of<ColorAdjustments>(), false).Cast<ColorAdjustments>();
                c.colorFilter.Override(Filtro);
                c.saturation.Override(6f);
                c.postExposure.Override(Expo);
                _c = c;
                _f = p.Add(Il2CppType.Of<Fog>(), false).Cast<Fog>();
                _f.enabled.Override(true);
                _f.colorMode.Override(FogColorMode.ConstantColor);
                _f.color.Override(Bruma);
                _f.enableVolumetricFog.Override(false);
                _f.meanFreePath.Override(Ve);
                _f.maxFogDistance.Override(5000f);
                _i = p.Add(Il2CppType.Of<IndirectLightingController>(), false).Cast<IndirectLightingController>();
                _i.indirectDiffuseLightingMultiplier.Override(Ambiente);
                _i.reflectionLightingMultiplier.Override(Mathf.Sqrt(Ambiente));
            }
            if (!_v.enabled)
                _v.enabled = true;
            _v.weight = Mathf.SmoothStep(0, 1, _k);
            Zonas.Tono(Mathf.Pow(2, -Expo * _v.weight * .8f));
        }
        catch (Exception ex)
        {
            if (!_roto)
            {
                _roto = true;
                RLog.Error("[Noche] cielo: " + ex);
            }
        }
    }

    /// <summary>La luz de la luna y el color con que se ve en el cielo. Se busca una sola vez, al entrar: buscar en la escena es lento.</summary>
    internal static void Buscar()
    {
        try
        {
            _luces = UnityEngine.Object.FindObjectOfType<SunMoonShadowSwitcher>(true);
        }
        catch { }
    }

    private static bool Gigante => Config.Luna.Value;

    private static void Luna(float k)
    {
        try
        {
            var l = _luces == null ? null : _luces._moonLight;
            if (l == null)
                return;
            var h = _luces._moonLightHdData;
            if (!_tomada)
            {
                if (k <= 0)
                    return;
                _luna = l.color;
                if (h != null)
                {
                    _faz = h.surfaceTint;
                    _dim = h.lightDimmer;
                    _diam = h.angularDiameter;
                    _brilla = h.flareTint;
                }
                _tomada = true;
            }
            l.color = Color.Lerp(_luna, new Color(1f, .40f, .32f), k);
            if (h != null)
            {
                bool ida = k > 0 && Gigante;
                h.surfaceTint = ida ? Color.black : Color.Lerp(_faz, new Color(1f, .10f, .05f), k);
                h.flareTint = ida ? Color.black : _brilla;
                h.lightDimmer = Mathf.Lerp(_dim, _dim * Luz, k);
            }
            if (k <= 0)
                _tomada = false;
        }
        catch (Exception ex)
        {
            if (!_roto)
            {
                _roto = true;
                RLog.Warning("[Noche] luna: " + ex.Message);
            }
        }
    }

    // ---------- la luna gigante ----------
    // Capa 2: el juego no dibuja la capa normal a más de 150 m; la 2 no tiene límite.
    // La del juego se esconde y en su lugar va un disco con el mapa lunar de la NASA: sale de donde está la luna, crece y baja hasta asomarse detrás de los árboles. Son dos cuadros sin luz propia: no cuesta.
    private static GameObject _disco, _halo;
    private static Material _md, _mh;
    private static bool _sinLuna;

    private static void Disco()
    {
        bool hay = _k > .01f && Gigante && _luces != null && _luces._moonLightHdData != null && !_sinLuna;
        if (!hay)
        {
            if (_disco != null && _disco.activeSelf)
            {
                _disco.SetActive(false);
                _halo.SetActive(false);
            }
            return;
        }
        if (_disco == null && !Crear())
        {
            _sinLuna = true;
            return;
        }
        if (!_disco.activeSelf)
        {
            _disco.SetActive(true);
            _halo.SetActive(true);
        }
        var cam = LocalPlayer.MainCam;
        if (cam == null)
            return;
        float k = Mathf.SmoothStep(0, 1, _k);
        var d = -_luces._moonLightHdData.transform.forward;
        float alto = Mathf.Asin(Mathf.Clamp(d.y, -1, 1)) * Mathf.Rad2Deg, giro = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
        float baja = Mathf.Clamp(Alta + (alto - 40) * .25f, Alta - 6, Alta + 8);
        var q = Quaternion.Euler(-Mathf.Lerp(alto, baja, k), giro, 0);
        float lejos = Mathf.Min(cam.farClipPlane * .9f, Lejos), t = 2 * lejos * Mathf.Tan(Mathf.Lerp(_diam, Grande, k) * .5f * Mathf.Deg2Rad);
        var y = cam.transform.position;
        var a = _disco.transform;
        a.rotation = q;
        a.position = y + q * Vector3.forward * lejos;
        a.localScale = new Vector3(t, t, 1);
        a = _halo.transform;
        a.rotation = q;
        a.position = y + q * Vector3.forward * (lejos * 1.02f);
        a.localScale = new Vector3(t * 2.7f, t * 2.7f, 1);
        float luz = Mathf.Lerp(.35f, 1f, k);
        float b = Brillo * luz, o = HaloLuz * k;
        _md.SetColor("_UnlitColor", new Color(b, b, b, 1));
        _mh.SetColor("_UnlitColor", new Color(o, o * .05f, o * .03f, 1));
    }

    private static bool Crear()
    {
        try
        {
            using var s = typeof(Cielo).Assembly.GetManifestResourceStream("luna.jpg");
            if (s == null)
                return false;
            var b = new byte[s.Length];
            for (int n = 0, r; n < b.Length && (r = s.Read(b, n, b.Length - n)) > 0; n += r) { }
            var t = new Texture2D(2, 2, TextureFormat.RGB24, true) { name = "NocheRojaLuna", hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp, anisoLevel = 1 };
            if (!ImageConversion.LoadImage(t, b, true))
                return false;
            _md = new Material(Zonas.Suma(Color.white, 1f, 0)) { name = "NocheRojaLuna", hideFlags = HideFlags.HideAndDontSave, renderQueue = 2999 };
            _mh = new Material(Zonas.Suma(Color.white, 1f, 2)) { name = "NocheRojaHalo", hideFlags = HideFlags.HideAndDontSave, renderQueue = 2998 };
            foreach (var m in new[] { _md, _mh })
            {
                m.DisableKeyword("_ENABLE_FOG_ON_TRANSPARENT");
                m.DisableKeyword("_EMISSIVE_COLOR_MAP");
                m.SetColor("_EmissiveColor", Color.black);
                m.SetFloat("_AlphaRemapMin", 0);
                m.SetFloat("_AlphaRemapMax", 1);
            }
            _mh.SetTexture("_UnlitColorMap", _mh.GetTexture("_EmissiveColorMap"));
            _md.SetTexture("_UnlitColorMap", t); // sin neblina no existe la versión del material con brillo propio: la imagen va en el color
            _halo = Modelos.Pieza(null, "NocheRojaHalo", Modelos.Cuadro, _mh, Vector3.zero, Quaternion.identity, Vector3.one);
            _disco = Modelos.Pieza(null, "NocheRojaLuna", Modelos.Cuadro, _md, Vector3.zero, Quaternion.identity, Vector3.one);
            foreach (var g in new[] { _halo, _disco })
            {
                g.layer = 2;
                g.hideFlags = HideFlags.HideAndDontSave;
                UnityEngine.Object.DontDestroyOnLoad(g);
                var r = g.GetComponent<MeshRenderer>();
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false; /* a 9 km no hay sondas de luz: el motor se perdía buscándolas, 40 ms por cuadro cada uno (de 62 a 11 FPS) */ r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
                r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            }
            return true;
        }
        catch (Exception ex)
        {
            RLog.Warning("[Noche] luna gigante: " + ex.Message);
            return false;
        }
    }
#if PRUEBA
    internal static void Retono()
    {
        if (_c == null)
            return;
        _c.colorFilter.Override(Filtro);
        _c.postExposure.Override(Expo);
        _f.color.Override(Bruma);
        _f.meanFreePath.Override(Ve);
        _i.indirectDiffuseLightingMultiplier.Override(Ambiente);
        _i.reflectionLightingMultiplier.Override(Mathf.Sqrt(Ambiente));
        Zonas.Tono(Mathf.Pow(2, -Expo * .8f));
    }

    internal static void Sondas(bool si)
    {
        foreach (var g in new[] { _halo, _disco })
            if (g != null)
                g.GetComponent<MeshRenderer>().lightProbeUsage = si
                ? UnityEngine.Rendering.LightProbeUsage.BlendProbes
                : UnityEngine.Rendering.LightProbeUsage.Off;
    }

    internal static string QueLuna() =>
        $"tam {Grande} alta {Alta} brillo {Brillo} halo {HaloLuz} k {_k} hay {_disco != null} lejos {LocalPlayer.MainCam?.farClipPlane} sin {_sinLuna} capas {string.Join(",", System.Linq.Enumerable.Select(System.Linq.Enumerable.Range(0, 32), i =>
        {
            try
            {
                return LocalPlayer.MainCam.layerCullDistances[i].ToString("F0");
            }
            catch
            {
                return "?";
            }
        }))} mascara {LocalPlayer.MainCam.cullingMask:X} activa {_disco?.activeInHierarchy} vis {_disco?.GetComponent<MeshRenderer>().isVisible} pos {_disco?.transform.position} esc {_disco?.transform.localScale} tex {_md?.GetTexture("_UnlitColorMap")?.width} col {_md?.GetColor("_EmissiveColor")} pases {_md?.GetShaderPassEnabled("ForwardOnly")}";

    internal static void MiraLuna(float baja)
    {
        RLog.Msg("[NocheRoja] " + Que());
        if (_luces == null)
            Buscar();
        var l = _luces;
        if (_disco == null || !_disco.activeSelf)
        {
            if (l == null)
                return;
            var g = Quaternion.LookRotation(-l._moonLightHdData.transform.forward).eulerAngles;
            LocalPlayer.SetLookRotation(Quaternion.Euler(g.x, g.y, 0));
            return;
        }
        var q = _disco.transform.rotation.eulerAngles;
        LocalPlayer.SetLookRotation(Quaternion.Euler(q.x + baja, q.y, 0));
    }

    internal static string Que() =>
        $"fuerza {_k:F2} volumen {_v != null} luz {(_luces?._moonLight == null ? "no" : _luces._moonLight.color.ToString())} faz {_luces?._moonLightHdData?.surfaceTint} dim {_luces?._moonLightHdData?.lightDimmer} int {_luces?._moonLight?.intensity}";
#endif
}
