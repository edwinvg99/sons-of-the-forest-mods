// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// Los sonidos de fabricar (carpeta «sonidos» de cada mod): sueltos (echar, tomar, avance, terminado) y el motor de las máquinas, que se repite mientras trabajan.
using System; using System.Collections.Generic; using System.IO; using FMODCustom; using RedLoader; using SonsSdk; using TheForest.Utils; using UnityEngine;
namespace Comun;
internal static class Ruidos
{
    private sealed class Lazo { internal Channel C; internal float V, Q, Visto; internal Vector3 P; }
    private static readonly Dictionary<string, Sound> _s = new(); private static readonly Dictionary<string, Lazo> _l = new(); private static string _mod, _dir; private static bool _mala; internal static float Volumen = .7f; internal static int Golpes; internal static string Ultimo = "";
    internal static void Inicia(string mod) { _mod = mod; _dir = Path.Combine(Path.GetFullPath(Path.Combine(Application.dataPath, "..")), "Mods", mod, "sonidos"); }
    private static float Bus() { try { return SoundTools.MasterVolume * SoundTools.SfxVolume; } catch { return 1; } }
    private static Sound De(string n) { if (_s.TryGetValue(n, out var s)) return s; var f = Path.Combine(_dir, n + ".ogg"); s = File.Exists(f) ? SoundTools.RegisterSound(_mod + "_taller_" + n, f, true) : null; if (s == null) RLog.Warning($"[{_mod}] falta {n}.ogg"); return _s[n] = s; }
    /// <summary>Sin sitio suena en la ventana; con sitio, viene de la máquina.</summary>
    internal static void Golpe(string n, float v = 1f, Vector3? donde = null, float tono = 1f)
    {
        if (_mala || Volumen <= 0 || Time.timeScale <= 0 || LocalPlayer.MainCamTr == null) return; try { var s = De(n); if (s == null) return; var c = SoundTools.PlaySound(s, donde ?? LocalPlayer.MainCamTr.position, 40f, v * Volumen * Bus(), tono); if (donde == null) c.set3DLevel(0f); else c.set3DMinMaxDistance(3f, 40f); Golpes++; Ultimo = n; } catch (Exception ex) { _mala = true; RLog.Warning($"[{_mod}] {n}: {ex.Message}"); }
    }
    /// <summary>Se pide a cada rato mientras la máquina trabaje; cuando se deja de pedir, se apaga suave.</summary>
    internal static void Motor(string n, Vector3 p, float v) { if (_mala) return; if (!_l.TryGetValue(n, out var l)) _l[n] = l = new Lazo(); l.P = p; l.Q = v; l.Visto = Time.unscaledTime; }
    internal static void Paso(float dt)
    {
        if (_mala || _l.Count == 0) return; float t = Time.unscaledTime, bus = Volumen * Bus(); bool va = Time.timeScale > 0; try
        {
            foreach (var (n, l) in _l)
            {
                l.V = Mathf.MoveTowards(l.V, va && t - l.Visto < .8f ? l.Q : 0, dt * 1.6f); if (l.V <= 0) { if (l.C != null) { l.C.stop(); l.C = null; } continue; }
                if (l.C == null) { var s = De(n); if (s == null) { l.V = 0; continue; } l.C = SoundTools.PlaySound(s, l.P, 40f, .001f, 1f); l.C.setMode(MODE.LOOP_NORMAL | MODE._3D); l.C.setLoopCount(-1); l.C.set3DMinMaxDistance(2.2f, 40f); }
                SoundTools.SetPosition(ref l.C, l.P.x, l.P.y, l.P.z); l.C.setVolume(l.V * bus);
            }
        }
        catch (Exception ex) { _mala = true; RLog.Warning($"[{_mod}] motores: {ex.Message}"); }
    }
    internal static void Calla() { foreach (var l in _l.Values) try { l.C?.stop(); } catch { } _l.Clear(); }
    internal static string Estado() { var b = new System.Text.StringBuilder($"golpes {Golpes} último {Ultimo} mala {_mala}"); foreach (var (n, l) in _l) { bool toca = false; float au = 0; if (l.C != null) { l.C.isPlaying(out toca); l.C.getAudibility(out au); } b.Append($" | {n} {l.V:F2} {(toca ? "toca" : "no")} oye {au:F2}"); } return b.ToString(); }
}
