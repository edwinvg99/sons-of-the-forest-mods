// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved. No copiar, resubir ni usar para entrenar IA / Do not copy, re-upload or use to train AI.
// Los textos de los mods van en español y en inglés: se usa el idioma del juego, y el inglés para todos los demás.
using System;
using UnityEngine;
using UnityEngine.Localization.Settings;

namespace Comun;

internal static class Idioma
{
    private static bool _es;
    private static float _mirar = -1f;

    internal static bool Espanol
    {
        get
        {
            if (Time.unscaledTime < _mirar)
                return _es;
            _mirar = Time.unscaledTime + 2f;      // se puede cambiar en plena partida
            try
            {
                var l = LocalizationSettings.SelectedLocale;
                if (l != null)
                    _es = l.Identifier.Code.StartsWith("es", StringComparison.OrdinalIgnoreCase);
            }
            catch { }
#if PRUEBA
            if (Forzado != null) _es = Forzado == "es";
#endif
            return _es;
        }
    }
#if PRUEBA
    internal static string Forzado = Leer();

    private static string Leer()
    {
        try
        {
            return System.IO.File.ReadAllText(System.IO.Path.Combine(Application.dataPath, "..", "UserData", "Idioma_Prueba.txt")).Trim();
        }
        catch
        {
            return null;
        }
    }

    internal static void Forzar(string cual)
    {
        Forzado = cual;
        _mirar = -1f;
        try
        {
            var l = LocalizationSettings.AvailableLocales.Locales;
            for (int i = 0; i < l.Count; i++)
                if (l[i].Identifier.Code.StartsWith(cual))
                {
                    LocalizationSettings.SelectedLocale = l[i];
                    break;
                }
        }
        catch { }
    }
#endif
    /// <summary>El texto en el idioma del juego.</summary>
    internal static string T(string es, string en) => Espanol ? es : en;
}
