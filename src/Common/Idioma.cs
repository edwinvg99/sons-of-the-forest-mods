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
    /// <summary>Solo en pruebas: avisa una vez de cada texto que no tenga su línea en chino.</summary>
    [System.Diagnostics.Conditional("PRUEBA")]
    private static void Falta(string en)
    {
        if (Chino && !string.IsNullOrWhiteSpace(en) && !EnChino.ContainsKey(en) && _faltan.Add(en))
            RedLoader.RLog.Msg("[ZH falta] " + typeof(Idioma).Assembly.GetName().Name + ": " + en);
    }

    private static readonly System.Collections.Generic.HashSet<string> _faltan = new();

    /// <summary>El texto en el idioma del juego.</summary>
    internal static string T(string es, string en)
    {
        var s = Chino && en != null && EnChino.TryGetValue(en, out var z) ? z : Espanol ? es : en;
        Falta(en);
        if (Apunta && s != null)
            _par[s] = (es, en);
        return s;
    }

    private static System.Collections.Generic.Dictionary<string, string> _enChino;

    /// <summary>El chino va en zh.txt, un texto por línea: inglés, tabulador, chino. Solo se lee si el juego está en chino.</summary>
    private static System.Collections.Generic.Dictionary<string, string> EnChino
    {
        get
        {
            if (_enChino != null) return _enChino;
            var d = new System.Collections.Generic.Dictionary<string, string>();
            foreach (var n in new[] { "zh.comun", "zh.mod" })
                try
                {
                    using var s = typeof(Idioma).Assembly.GetManifestResourceStream(n);
                    if (s == null)
                        continue;
                    using var r = new System.IO.StreamReader(s);
                    string l;
                    while ((l = r.ReadLine()) != null)
                    {
                        int i = l.IndexOf('\t');
                        if (i > 0)
                            d[l[..i]] = l[(i + 1)..];
                    }
                }
                catch { }
            return _enChino = d;
        }
    }

    /// <summary>Lo nuevo va también en chino.</summary>
    internal static string T(string es, string en, string zh) => Chino ? zh : T(es, en);
    private static bool _zh;
    private static float _mirarZh = -1f;

    internal static bool Chino
    {
        get
        {
            if (Time.unscaledTime < _mirarZh)
                return _zh;
            _mirarZh = Time.unscaledTime + 2f;
            try
            {
                _zh = LocalizationSettings.SelectedLocale?.Identifier.Code.StartsWith("zh", StringComparison.OrdinalIgnoreCase) == true;
            }
            catch { }
            return _zh;
        }
    }

    /// <summary>Mientras esté prendido, recuerda cada texto en los dos idiomas: así los nombres que el juego guarda al entrar se pueden volver a escribir si cambian el idioma.</summary>
    internal static bool Apunta;
    private static readonly System.Collections.Generic.Dictionary<string, (string Es, string En)> _par = new();
    internal static string Pasa(string s) => s != null && _par.TryGetValue(s, out var p) ? T(p.Es, p.En) : s;
    private static readonly System.Collections.Generic.Dictionary<string, string> Tildes = new() { ["Otono"] = "Otoño", ["Dia"] = "Día", ["dia"] = "día" };

    /// <summary>El nombre de una opción como se le muestra al jugador: SiempreAtardecer es «Siempre atardecer».</summary>
    internal static string Legible(string s)
    {
        switch (s)
        {
            case "Warm":
                return T("Cálida", s);
            case "Neutral":
                return T("Neutra", s);
            case "Cool":
                return T("Fría", s);
            case "Rare":
                return T("Poco", s);
            case "Off":
                return T("Nada", s);
            case "Light":
                return T("Leve", s);
            case "Severe":
                return T("Fuerte", s);
            case "Often":
                return T("Seguido", s);
            case "Normal":
                return T("Normal", s);
        }
        var b = new System.Text.StringBuilder();
        for (int i = 0; i < s.Length; i++)
        {
            if (i > 0 && char.IsUpper(s[i]))
                b.Append(' ').Append(char.ToLower(s[i]));
            else
                b.Append(s[i]);
        }
        var p = b.ToString().Split(' ');
        for (int i = 0; i < p.Length; i++)
            if (Tildes.TryGetValue(p[i], out var t))
                p[i] = t;
        return string.Join(" ", p);
    }

    internal static string Codigo
    {
        get
        {
            _mirar = -1f;
            try
            {
                return LocalizationSettings.SelectedLocale?.Identifier.Code;
            }
            catch
            {
                return null;
            }
        }
    }
}
