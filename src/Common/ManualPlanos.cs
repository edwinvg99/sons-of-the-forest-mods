// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// Lo que cuesta cada construcción, leído del propio plano, para que la guía nunca quede vieja.
using System;
using System.Collections.Generic;
using System.Linq;
namespace Comun;

internal static class ManualPlanos
{
    internal static (int, int)[] Cuesta(int id)
    {
        var l = new List<(int, int)>();
        foreach (var r in Planos.Lista)
        {
            if (r == null || r._id != id)
                continue;
            for (int i = 0; i < r._ingredients.Count; i++)
                l.Add((r._ingredients[i].ItemId, r._ingredients[i].Count));
            break;
        }
        return l.ToArray();
    }
}
