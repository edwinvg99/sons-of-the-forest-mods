// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// Lo que una cámara puede decir de lo que enfoca. Cada mod entrega lo suyo: dónde está, qué es, cómo va y de qué color se dice.
using System;
using System.Collections.Generic;
using RedLoader;
using UnityEngine;
namespace Comun;

internal static class Visor
{
    private const string Lista = "edwingg.visor";

    /// <summary>«da» recibe el centro y el radio, y devuelve {sitio, nombre, estado, color} por cada cosa, y al final su foto y de qué color se tiñe, si la tiene.</summary>
    internal static void Crear(string id, Func<Vector3, float, List<object[]>> da)
    {
        var d = AppDomain.CurrentDomain;
        if (d.GetData(Lista) is not List<object[]> l)
            d.SetData(Lista, l = new List<object[]>());
        l.RemoveAll(x => (string)x[0] == id);
        l.Add(new object[] { id, da });
    }

    internal static List<(Vector3 P, string N, string D, Color C, Texture F, Color? Tinte)> Cerca(Vector3 p, float r)
    {
        var s = new List<(Vector3, string, string, Color, Texture, Color?)>();
        if (AppDomain.CurrentDomain.GetData(Lista) is List<object[]> l)
            foreach (var x in l)
                try
                {
                    foreach (var o in ((Func<Vector3, float, List<object[]>>)x[1])(p, r))
                        s.Add(((Vector3)o[0], (string)o[1], (string)o[2], (Color)o[3], o.Length > 4 ? o[4] as Texture : null, o.Length > 5 ? o[5] as Color? : null));
                }
                catch (Exception ex)
                {
                    RLog.Warning($"[{x[0]}] camera: {ex.Message}");
                }
        return s;
    }
}
