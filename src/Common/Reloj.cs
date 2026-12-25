#if PRUEBA
// Solo en pruebas: cuánto gasta cada parte del mod por cuadro.
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using UnityEngine;
namespace Comun;

internal static class Reloj
{
    private static readonly Dictionary<string, (double Ms, double Peor)> _l = new();
    private static int _desde;

    internal static void Mide(string n, System.Action f)
    {
        long a = Stopwatch.GetTimestamp();
        try
        {
            f();
        }
        finally
        {
            double ms = (Stopwatch.GetTimestamp() - a) * 1000.0 / Stopwatch.Frequency;
            _l.TryGetValue(n, out var v);
            _l[n] = (v.Ms + ms, System.Math.Max(v.Peor, ms));
        }
    }

    internal static string Cuenta()
    {
        int c = System.Math.Max(1, Time.frameCount - _desde);
        string s = $"en {c} cuadros: " + string.Join(", ", _l.Select(x => $"{x.Key} {x.Value.Ms / c:F4} ms (peor {x.Value.Peor:F2})"));
        _l.Clear();
        _desde = Time.frameCount;
        return s;
    }
}
#endif
