// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// Los talentos del grupo, sobre el cuerpo de cada jugador. Se guarda lo que traía el juego y se devuelve al salir.
using System;
using RedLoader;
using TheForest.Utils;
using UnityEngine;
namespace Expediciones;

internal static class Talentos
{
    private static FirstPersonCharacter _p;
    private static float _cansa, _camina, _corre, _lado, _sed = -1, _hambre = -1;
    private static bool _parche, _roto;
    private static int _puesto0 = -1, _puesto1 = -1;
    private static int N(int i) => Expe.Activo ? Expe.M.Nivel[i] : 0;
    internal static float Busca => 1f - .2f * N(5);

    internal static void Olvidar()
    {
        try
        {
            if (_p != null)
            {
                _p._runStaminaCostPerSec = _cansa;
                _p._walkSpeed = _camina;
                _p._runSpeed = _corre;
                _p._strafeSpeed = _lado;
            }
        }
        catch { }
        _p = null;
        _sed = _hambre = -1;
        _puesto0 = _puesto1 = -1;
    }

    /// <summary>Una vez por segundo.</summary>
    internal static void Paso()
    {
        try
        {
            if (!_parche)
            {
                _parche = true;
                new HarmonyLib.Harmony("expediciones.cuero").Patch(HarmonyLib.AccessTools.Method(typeof(Vitals), nameof(Vitals.ApplyDamage)), new HarmonyLib.HarmonyMethod(typeof(Talentos), nameof(AlHerir)));
            }
            var f = LocalPlayer.FpCharacter;
            if (f == null)
                return;
            if (_p != f)
            {
                _p = f;
                _cansa = f._runStaminaCostPerSec;
                _camina = f._walkSpeed;
                _corre = f._runSpeed;
                _lado = f._strafeSpeed;
                _puesto0 = _puesto1 = -1;
            }
            if (_puesto0 != N(0))
            {
                _puesto0 = N(0);
                f._runStaminaCostPerSec = _cansa * (1 - .15f * _puesto0);
            }
            if (_puesto1 != N(1) && !f._movementSlowIsActive)
            {
                _puesto1 = N(1);
                float k = 1 + .04f * _puesto1;
                f._walkSpeed = _camina * k;
                f._runSpeed = _corre * k;
                f._strafeSpeed = _lado * k;
            }
            var v = LocalPlayer.Vitals;
            if (v == null || N(2) == 0)
            {
                _sed = _hambre = -1;
                return;
            }
            float s = v.GetHydration(), h = v.GetFullness(), q = .12f * N(2);
            if (_sed > s && _sed - s < 2f)
                v.SetHydration(s += (_sed - s) * q);
            if (_hambre > h && _hambre - h < 2f)
                v.SetFullness(h += (_hambre - h) * q);
            _sed = s;
            _hambre = h;
        }
        catch (Exception ex)
        {
            if (!_roto)
            {
                _roto = true;
                RLog.Error("[Expe] talentos: " + ex);
            }
        }
    }

    public static void AlHerir(ref float __0)
    {
        int n = N(3);
        if (n > 0 && __0 > 0) __0 *= 1 - .06f * n;
    }
}
