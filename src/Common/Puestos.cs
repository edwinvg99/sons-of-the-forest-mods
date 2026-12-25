// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// Dónde hay construcciones de un tipo. Que una no esté puede ser solo que no ha cargado: se olvida si pasa un rato con alguien al lado y sigue sin haber nada.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TheForest.Utils;
using UnityEngine;
namespace Comun;

internal sealed class Puestos
{
    internal readonly List<Vector3> L = new();
    private readonly Dictionary<Vector3, float> _solo = new();
    private readonly int _max;

    internal Puestos(int max = 16)
    {
        _max = max;
    }

    internal void Vaciar()
    {
        L.Clear();
        _solo.Clear();
    }

    /// <summary>Una vez por segundo, solo quien aloja. Dice si algo cambió.</summary>
    internal bool Paso(IEnumerable<Vector3> hay, float t)
    {
        bool c = false;
        var h = hay.ToList();
        foreach (var p in h)
            if (L.Count < _max && !L.Any(q => (q - p).sqrMagnitude < .6f))
            {
                L.Add(p);
                c = true;
            }
        var y = LocalPlayer.Transform;
        if (y == null)
            return c;
        for (int i = L.Count - 1; i >= 0; i--)
        {
            var p = L[i];
            if ((p - y.position).sqrMagnitude > 400f || h.Any(o => (o - p).sqrMagnitude < .6f))
            {
                _solo.Remove(p);
                continue;
            }
            if (!_solo.TryGetValue(p, out float d))
                _solo[p] = t;
            else if (t - d > 20f)
            {
                L.RemoveAt(i);
                _solo.Remove(p);
                c = true;
            }
        }
        return c;
    }

    internal float Cerca(Vector3 p)
    {
        float m = float.MaxValue;
        foreach (var q in L)
            m = Mathf.Min(m, (q - p).sqrMagnitude);
        return L.Count == 0 ? float.MaxValue : Mathf.Sqrt(m);
    }

    internal void Escribir(BinaryWriter w)
    {
        w.Write((byte)L.Count);
        foreach (var p in L)
        {
            w.Write(p.x);
            w.Write(p.y);
            w.Write(p.z);
        }
    }

    internal void Leer(BinaryReader r)
    {
        L.Clear();
        for (int n = r.ReadByte(); n > 0; n--)
            L.Add(new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle()));
    }
}
