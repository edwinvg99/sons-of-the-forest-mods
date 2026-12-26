// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// La guía del huerto también sale en la guía de todos los mods (F4), con los mismos temas de la bolsa.
using Comun;
using System.Linq;
using static Comun.Idioma;
namespace Agricultura;

internal static class Ayuda
{
    internal static void Crear()
    {
        Accesos_();
        Manual.Crear("Agricultura", () => T("Huerto", "Farming"), Bolsa.TemasGuia, Bolsa.ParaManual);
    }

    private static void Accesos_()
    {
        Comun.Accesos.Crear("Agricultura", "usar", () => T("Sembrar, regar y cosechar", "Plant, water and harvest"), null, Config.TeclaUsar, UnityEngine.KeyCode.E, UnityEngine.KeyCode.E, aqui: true);
        Comun.Accesos.Crear("Agricultura", "bolsa", () => T("Cambiar de semilla o abrir la bolsa", "Switch seed or open the pouch"), null, Config.TeclaBolsa, UnityEngine.KeyCode.R, UnityEngine.KeyCode.R, aqui: true);
    }
}
public partial class Bolsa
{
    internal static string[] TemasGuia() => Titulos();

    internal static void ParaManual(int tema, Hojas p)
    {
        int antes = _tema;
        try
        {
            _tema = tema;
            ArmarGuia();
            foreach (var r in _renglones)
                p.P(r.Titulo, r.Texto, r.Icono, r.Tecla, r.Hecho, r.Pide?.Select(x => (x.Id, x.N)).ToArray());
            if (_pie.Length > 0)
                p.P(_pie);
        }
        finally
        {
            _tema = antes;
            _renglones.Clear();
            _proxCuenta = 0;
        }
    }
}
