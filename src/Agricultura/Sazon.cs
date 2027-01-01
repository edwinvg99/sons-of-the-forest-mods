// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// Lo que da cada comida del huerto. Los números son puntos de la barra (de 0 a 100) que de verdad suben: en «consumibles: difícil» el juego recorta
// la salud a la mitad y triplica lo malo (el hambre, la sed y la energía no las toca), así que aquí se compensa.
using System;
using System.Collections.Generic;
using RedLoader;
using Sons.Items.Core;
using TheForest.Items.Utils;
using TheForest.Utils;
using UnityEngine;
using Tipo = Sons.Items.Core.StatEffect.Types;
namespace Agricultura;

internal static class Sazon
{
    private static readonly List<(StatEffect E, float N)> _todo = new();
    private static float _prox, _menos = 1;
    private static readonly Tipo[] _t = { Tipo.Fullness, Tipo.Hydration, Tipo.Stamina, Tipo.Rest, Tipo.Health };
    private static readonly float[] _mas = { 1, 1, 1, 1, 1 };

    /// <summary>Un efecto que se ajusta solo a la dificultad de la partida.</summary>
    internal static StatEffect E(Tipo t, float n, int nivel = 0)
    {
        var e = new StatEffect { _type = t, _amount = n, _linkedToCookingBuff = nivel > 0, _cookingBuffTier = nivel };
        if (Barra(t))
        {
            _todo.Add((e, n));
            Pon(e, n);
        }
        return e;
    }

    private static bool Barra(Tipo t) =>
        t is Tipo.Fullness or Tipo.Hydration or Tipo.Stamina or Tipo.Rest or Tipo.Health;
    private static void Pon(StatEffect e, float n) =>
        e._amount = n > 0 ? n / _mas[Array.IndexOf(_t, e._type)] : n / _menos;
    // El juego recorta la estamina de toda comida según el sueño y la sed que tengas. La panela es para eso: da completo lo que dice su tarjeta.
    private static IntPtr _entera;
    private static float _pone;

    internal static void Entera(StatEffect e, float n)
    {
        bool ya = _entera != IntPtr.Zero;
        _entera = e.Pointer;
        _pone = n;
        if (ya) return;
        new HarmonyLib.Harmony("agricultura.estamina").Patch(HarmonyLib.AccessTools.Method(typeof(ItemUtils), nameof(ItemUtils.ApplyEffectsToPlayerStats), new[] { typeof(StatEffect), typeof(bool) }), prefix: new HarmonyLib.HarmonyMethod(typeof(Sazon), nameof(Antes)), postfix: new HarmonyLib.HarmonyMethod(typeof(Sazon), nameof(Despues)));
    }

    public static void Antes(StatEffect __0, out float __state)
    {
        __state = -1;
        try
        {
            if (__0 != null && __0.Pointer == _entera && LocalPlayer.Vitals != null)
                __state = LocalPlayer.Vitals.GetStamina();
        }
        catch { }
    }

    public static void Despues(float __state)
    {
        if (__state < 0)
            return;
        try
        {
            float va = Mathf.Min(100, __state + _pone);
            if (LocalPlayer.Vitals.GetStamina() < va)
                LocalPlayer.Vitals.SetStamina(va);
        }
        catch { }
    }

    /// <summary>La dificultad puede cambiar en la partida, y al invitado le llega después de entrar: se mira cada tanto.</summary>
    internal static void Mira()
    {
        float t = Time.unscaledTime;
        if (t < _prox)
            return;
        _prox = t + 3f;
        if (LocalPlayer.Transform == null || LocalPlayer.Stats == null)
            return;
        try
        {
            // el mismo número con que el juego recorta su propia comida, barra por barra
            bool cambia = false;
            for (int i = 0; i < _t.Length; i++)
            {
                float a = Sano(ItemUtils.GetSurvivalSettingConsumablePositiveInfluenceModifier(_t[i]));
                if (!Mathf.Approximately(a, _mas[i]))
                {
                    _mas[i] = a;
                    cambia = true;
                }
            }
            float b = Sano(ItemUtils.SurvivalSettingConsumableNegativeInfluenceModifier());
            if (!Mathf.Approximately(b, _menos))
            {
                _menos = b;
                cambia = true;
            }
            if (!cambia)
                return;
            foreach (var (e, n) in _todo) Pon(e, n);
            RLog.Msg($"[Agro] comida ajustada: el juego multiplica llenura {_mas[0]:0.##}, agua {_mas[1]:0.##}, energía {_mas[2]:0.##}, descanso {_mas[3]:0.##}, salud {_mas[4]:0.##}, lo malo {_menos:0.##}");
        }
        catch (Exception ex)
        {
            _prox = float.MaxValue;
            RLog.Warning("[Agro] dificultad de la comida: " + ex.Message);
        }
    }

    private static float Sano(float x) => x < .05f || x > 20f ? 1 : x;
#if PRUEBA
    internal static void Cruda(bool si)
    {
        foreach (var (e, n) in _todo) if (si)
            e._amount = n;
        else Pon(e, n);
    }
#endif
}
