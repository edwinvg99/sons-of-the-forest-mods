// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved. No copiar, resubir ni usar para entrenar IA / Do not copy, re-upload or use to train AI.
using System;
using System.Runtime.InteropServices;
using Il2CppInterop.Common;
using RedLoader;
using RedLoader.Unity.IL2CPP.Hook;
using Sons.Ai.Vail;

namespace NocheRoja;

/// <summary>El juego pregunta cientos de veces por cuadro si un enemigo puede hacer algo. Harmony crea dos objetos en cada pregunta,
/// y al limpiarlos el juego se detenía de 7 a 15 ms cada pocos segundos. Aquí se contesta con punteros, sin crear nada.</summary>
internal static unsafe class Enganche
{
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate byte Correr(IntPtr grupo, IntPtr actor, byte sigue, IntPtr metodo);
    private static Correr _mio, _suyo;
    private static INativeDetour _gancho;

    /// <summary>Falso si no se pudo: entonces se usa el parche de siempre.</summary>
    internal static bool Poner()
    {
        if (_gancho != null) return true;
        try
        {
            if (HarmonyLib.Harmony.GetPatchInfo(typeof(Group).GetMethod(nameof(Group.Run))) != null)
                return false;     // otro mod llegó antes: dos enganches distintos chocan
            var campo = Il2CppInteropUtils.GetIl2CppMethodInfoPointerFieldForGeneratedMethod(typeof(Group).GetMethod(nameof(Group.Run)));
            if (campo == null)
                return false;
            var info = (IntPtr)campo.GetValue(null);
            if (info == IntPtr.Zero) return false;
            _mio = Contesta;
            _gancho = INativeDetour.CreateAndApply(*(IntPtr*)info, _mio, out _suyo);
            return _suyo != null;
        }
        catch (Exception ex)
        {
            RLog.Warning("[NocheRoja] enganche: " + ex.Message);
            return false;
        }
    }
#if PRUEBA
    private static HarmonyLib.Harmony _viejo;

    /// <summary>Para medir uno contra otro. Nunca los dos a la vez: chocan y el juego se cierra.</summary>
    internal static void Cambia(bool nuevo)
    {
        if (nuevo)
        {
            if (_viejo == null) return;
            _viejo.UnpatchSelf();
            _viejo = null;
            _gancho.Apply();
        }
        else
        {
            if (_viejo != null)
                return;
            _gancho.Undo();
            _viejo = new("nocheroja.viejo");
            _viejo.Patch(typeof(Group).GetMethod(nameof(Group.Run)), prefix: new HarmonyLib.HarmonyMethod(typeof(Tropas), nameof(Tropas.AntesDeElegir)));
        }
    }
#endif
    private static byte Contesta(IntPtr grupo, IntPtr actor, byte sigue, IntPtr metodo) =>
        Tropas.Niega(grupo, actor) ? (byte)0 : _suyo(grupo, actor, sigue, metodo);
}
