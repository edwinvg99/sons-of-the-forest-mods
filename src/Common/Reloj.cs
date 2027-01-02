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
    private static readonly Dictionary<string, long> _by = new(), _mj = new();
    private static int _gc;

    internal static void Mide(string n, System.Action f)
    {
        long a = Stopwatch.GetTimestamp(), by = System.GC.GetAllocatedBytesForCurrentThread();
        int gc = System.GC.CollectionCount(0);
        long mj = Il2CppSystem.GC.GetTotalMemory(false);
        try
        {
            f();
        }
        finally
        {
            double ms = (Stopwatch.GetTimestamp() - a) * 1000.0 / Stopwatch.Frequency;
            _l.TryGetValue(n, out var v);
            if (ms > 3)
                RedLoader.RLog.Msg($"[NocheRoja] TIRON {n} {ms:F1} ms limpieza {System.GC.CollectionCount(0) - gc}");
            _l[n] = (v.Ms + ms, System.Math.Max(v.Peor, ms));
            mj = Il2CppSystem.GC.GetTotalMemory(false) - mj;
            if (mj > 0)
            {
                _mj.TryGetValue(n, out var z);
                _mj[n] = z + mj;
            }
            _by.TryGetValue(n, out var w);
            _by[n] = w + System.GC.GetAllocatedBytesForCurrentThread() - by;
        }
    }

    internal static string Cuenta()
    {
        int c = System.Math.Max(1, Time.frameCount - _desde);
        string s = $"en {c} cuadros: " + string.Join(", ", _l.Select(x => $"{x.Key} {x.Value.Ms / c:F4} ms (peor {x.Value.Peor:F2}, {(_by.TryGetValue(x.Key, out var q) ? q : 0) / c} bytes, juego {(_mj.TryGetValue(x.Key, out var qq) ? qq : 0) / c})")) + $" · limpiezas {System.GC.CollectionCount(0) - _gc}";
        _by.Clear();
        _mj.Clear();
        _gc = System.GC.CollectionCount(0);
        _l.Clear();
        _desde = Time.frameCount;
        return s;
    }
}
#endif
