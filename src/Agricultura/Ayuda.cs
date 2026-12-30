// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// La guía del huerto también sale en la guía de todos los mods (F4), con los mismos temas de la bolsa.
using Comun;
using System;
using System.Collections.Generic;
using System.Linq;
using static Comun.Idioma;
namespace Agricultura;

internal static class Ayuda
{
    internal static void Crear()
    {
        Accesos_();
        Manual.Crear("Agricultura", () => T("Huerto", "Farming"), Bolsa.TemasGuia, Bolsa.ParaManual);
        ParaQue.Crear("Agricultura", Cuenta);
    }

    /// <summary>Lo que dice el letrero de la mochila de cada cosa del huerto.</summary>
    private static (int, List<(string, string)>) Cuenta(int id)
    {
        var o = Objetos.De(id);
        if (!Huerto.Activo || o == null && id != Arepa.Id)
            return (0, null);
        var l = new List<(string, string)>();
        if (o != null)
            l.Add((T("Para qué sirve", "What it is for"), T(o.DeEs, o.DeEn)));
        if (id == Arepa.Id)
            l.Add((T("Qué hacer con ella", "What to do with it"), T("Se come así, pero asada en cualquier fuego alimenta más.", "Eat it as is, but grilled on any fire it feeds you more.")));
        if (id == Objetos.Maiz)
            l.Add((T("En la mochila", "In your backpack"), ParaQue.Suma(new[] { (id, 2) }) + "  →  " + ParaQue.Nombre(Arepa.Id)));
        if (id == Objetos.Cana)
            l.Add((T("En la mochila", "In your backpack"), ParaQue.Suma(new[] { (id, 3) }) + "  →  " + ParaQue.Nombre(Objetos.Panela)));
        var r = Recetas.ParaGuia().Where(x => x.De.Any(d => d.Item1 == id)).ToList();
        if (r.Count > 0)
            l.Add((T("En la olla, con agua, sobre un fuego", "In the cooking pot, with water, over a fire"), string.Join("\n", r.Select(x => ParaQue.Suma(x.De) + "  →  " + T(x.Es, x.En)))));
        return (id is Objetos.Medidor or Objetos.Rociador ? 3
        : id == Objetos.Regadera ? 2
        : id == Objetos.Bolsa ? 0
        : 4, l);
    }

    private static void Accesos_()
    {
        Comun.Accesos.Crear("Agricultura", "ventana", () => T("Bolsa de cultivo y estado del huerto", "Seed bag and garden status"), () =>
        {
            if (Huerto.Activo)
                Bolsa.Abrir();
        });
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
