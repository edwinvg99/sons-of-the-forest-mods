// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// La cámara de la mochila no baja lo suficiente para ver la manta: el juego la frena justo donde terminan sus propias mantas.
// Aquí sigue al cursor cuando va hacia la manta, abajo a la izquierda, y vuelve sola cuando se aleja. No toca los ajustes de la cámara del juego.
using System;
using HarmonyLib;
using RedLoader;
using Sons.Inventory;
using UnityEngine;
namespace ExtraMat;

internal static class Vista
{
    // Metros en la mochila (X a la derecha, Z hacia adelante). Se usa el sitio del cursor sobre las mantas y no el de la pantalla: así mover la cámara no cambia la cuenta y la vista no tiembla.
    private const float LadoNada = -.25f, LadoTodo = -.50f, BajoNada = .80f, BajoTodo = .50f;
    private const float Ventaja = .45f, Margen = .14f, Suave = .22f, Costado = -.85f;    // cuánto se ve más abajo del cursor; y a qué lado va la cámara, porque en el centro la tapa el cuerpo del personaje
    private static Transform _raiz, _enfoque;
    private static float _fondo;
    private static bool _usa, _movida;
    private static Vector3 _baja, _velocidad, _sumado;

#if PRUEBA
    private static readonly System.Diagnostics.Stopwatch _reloj = new();
    private static int _veces;

    internal static string Medida()
    {
        var s = $"vista: {_reloj.Elapsed.TotalMilliseconds * 1000 / Math.Max(1, _veces):F1} millonésimas por cuadro en {_veces} cuadros";
        _reloj.Reset();
        _veces = 0;
        return s;
    }
#endif
    internal static void Parche()
    {
        var m = AccessTools.Method(typeof(InventoryCameraController), "ApplyCameraPan");
        if (m == null)
        {
            RLog.Error("[ExtraMat] The game camera changed; the mat may be out of view.");
            return;
        }
        new HarmonyLib.Harmony("extramat.vista").Patch(m, prefix: new HarmonyMethod(typeof(Vista), nameof(Antes)), postfix: new HarmonyMethod(typeof(Vista), nameof(Despues)));
    }

    /// <summary>Cuántos paneles hay que alcanzar. Con cero, la cámara queda exactamente como la del juego.</summary>
    internal static void Preparar(Transform inventario, int paneles)
    {
        _raiz = inventario;
        Hasta(paneles);
        Reiniciar();
    }

    internal static void Hasta(int paneles)
    {
        _usa = paneles > 0;
        _fondo = Reparto.Arriba - Reparto.Paso * paneles - Margen;
    }

    /// <summary>Al abrir la mochila el juego vuelve a colocar la cámara.</summary>
    internal static void Reiniciar()
    {
        _movida = false;
        _baja = _velocidad = _sumado = Vector3.zero;
    }

    /// <summary>El juego llama a esto en cada cuadro con la mochila abierta. Primero se quita lo sumado, para que calcule como siempre.</summary>
    internal static void Antes(InventoryCameraController __instance)
    {
        if (!_movida) return;
        try
        {
            _enfoque = __instance._panTarget;
            _enfoque.localPosition -= _sumado;
        }
        catch (Exception ex)
        {
            Apagar(ex);
        }
    }

    /// <summary>Después se suma lo que falta para ver la manta con el zoom que tenga cada jugador.</summary>
    internal static void Despues(InventoryCameraController __instance)
    {
        if (!_usa) return;
#if PRUEBA
        _veces++;
        _reloj.Start();
#endif
        try
        {
            if (_raiz == null)
            {
                _usa = _movida = false;
                return;
            }
            var cursor = _raiz.InverseTransformPoint(__instance._inventoryCursorController._cursorTransform.position);
            float k = Mathf.InverseLerp(LadoNada, LadoTodo, cursor.x) * Mathf.InverseLerp(BajoNada, BajoTodo, cursor.z);
            if (k <= 0 && !_movida)
                return;
            var meta = Vector3.zero;
            _enfoque = __instance._panTarget;
            if (k > 0)
            {
                var d = _raiz.InverseTransformDirection(__instance._camera.ViewportPointToRay(new Vector3(.5f, 0, 0)).direction);
                var desde = _raiz.InverseTransformPoint(_enfoque.position);
                float falta = d.y < -.2f ? desde.z - d.z * desde.y / d.y - Mathf.Max(_fondo, cursor.z - Ventaja) : 0;    // desde lo último que se ve abajo sin ayuda hasta donde debe verse
                if (falta > 0) meta = new Vector3(Mathf.Min(0, Costado - desde.x), 0, -falta) * k;
            }
            _baja = Vector3.SmoothDamp(_baja, meta, ref _velocidad, Suave, 10f, Time.unscaledDeltaTime);
            if (k <= 0 && _baja.sqrMagnitude < .000001f)
            {
                Reiniciar();
                return;
            }
            _sumado = _enfoque.parent.InverseTransformVector(_raiz.TransformVector(_baja));
            _enfoque.localPosition += _sumado;
            _movida = true;
        }
        catch (Exception ex) { Apagar(ex); }
#if PRUEBA
        finally { _reloj.Stop(); }
#endif
    }

    private static void Apagar(Exception ex)
    {
        _usa = _movida = false;
        RLog.Error("[ExtraMat] " + ex);
    }
}
