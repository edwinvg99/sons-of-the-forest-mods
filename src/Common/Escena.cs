// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// Mientras el juego muestra una escena (el helicóptero de la llegada, un final) no se pinta nada encima.
using Sons.Cutscenes;
using UnityEngine;
namespace Comun;

internal static class Escena
{
    private static float _prox;
    private static bool _hay;

    internal static bool Hay
    {
        get
        {
            float t = Time.unscaledTime;
            if (t >= _prox || t < _prox - 1f)
            {
                _prox = t + .3f;
                try
                {
                    _hay = CutsceneManager.IsCutscenePlaying();
                }
                catch
                {
                    _hay = false;
                }
            }
            return _hay;
        }
    }
}
