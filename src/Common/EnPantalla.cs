// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// «Textos en pantalla»: cada mod puede callar sus avisos, letreros y marcas para jugar más realista. Las ventanas que uno abre no cambian. El panel tiene además uno para todos.
using System;
using System.Collections.Generic;
using System.Linq;
using RedLoader;
using static Comun.Idioma;
namespace Comun;

internal static class EnPantalla
{
    private const string Lista = "edwingg.textos";
    private static ConfigEntry<bool> _e;
    /// <summary>Este mod puede escribir en la pantalla.</summary>
    internal static bool Si => _e == null || _e.Value;

    internal static ConfigEntry<bool> Crear(ConfigCategory c)
    {
        _e = c.CreateEntry("textos_en_pantalla", true, T("Textos en pantalla", "On-screen text"), T("Avisos, letreros, teclas y marcas. Apágalo para jugar más realista: todo sigue funcionando igual.", "Notices, labels, keys and markers. Turn it off for a more realistic game: everything keeps working the same."));
        var d = AppDomain.CurrentDomain;
        if (d.GetData(Lista) is not List<ConfigEntry<bool>> l)
            d.SetData(Lista, l = new List<ConfigEntry<bool>>());
        l.Add(_e);
        return _e;
    }

    private static List<ConfigEntry<bool>> Todos =>
        AppDomain.CurrentDomain.GetData(Lista) as List<ConfigEntry<bool>> ?? new();
    /// <summary>Alguno de los mods todavía escribe.</summary>
    internal static bool Alguno => Todos.Count == 0 || Todos.Any(x => x.Value);

    internal static void Poner(bool si)
    {
        foreach (var x in Todos)
            if (x.Value != si)
            {
                x.Value = si;
                try
                {
                    x.Category.SaveToFile(false);
                }
                catch (Exception ex)
                {
                    RLog.Warning("[Panel] text: " + ex.Message);
                }
            }
    }
}
