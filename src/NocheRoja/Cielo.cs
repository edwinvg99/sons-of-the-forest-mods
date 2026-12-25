// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// El cielo de la noche roja: el color, la niebla y la luna. Al terminar todo queda como el juego lo tenía.
using System;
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
    internal static float Expo = 1.2f, Ve = 230f, Luz = 2f, Ambiente = .75f;
    private static float _dim = 1;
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
        float q = Quiere() * Config.Cielo.Value;
        if (_k == q && q == 0)
        {
            if (_puso > 0)
            {
                _puso = 0;
                Zonas.Tono(1);
                if (_v != null)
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
                }
                _tomada = true;
            }
            l.color = Color.Lerp(_luna, new Color(1f, .40f, .32f), k);
            if (h != null)
            {
                h.surfaceTint = Color.Lerp(_faz, new Color(1f, .10f, .05f), k);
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

    internal static string Que() =>
        $"fuerza {_k:F2} volumen {_v != null} luz {(_luces?._moonLight == null ? "no" : _luces._moonLight.color.ToString())} faz {_luces?._moonLightHdData?.surfaceTint} dim {_luces?._moonLightHdData?.lightDimmer} int {_luces?._moonLight?.intensity}";
#endif
}
