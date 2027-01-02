// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// Música y ambiente propios (carpeta «sonidos» de cada mod). Lo largo se lee del disco poco a poco, sin cargarlo entero, y cada capa sube y baja suave.
using System; using System.Collections.Generic; using System.IO; using FMODCustom; using RedLoader; using SonsSdk; using TheForest.Utils; using UnityEngine;
namespace Comun;
internal static class Musica
{
    private sealed class Capa { internal string N; internal Sound S; internal Channel C; internal float V, Q, Ritmo = .5f, Sobra; internal bool Abierta, Mala; }
    private static readonly Dictionary<string, Capa> _c = new(); private static readonly Dictionary<string, Sound> _g = new(); private static FMODCustom.System _sis; private static string _mod, _dir; private static bool _mala, _pausa; internal static float Volumen = 1; internal static int Golpes;
    internal static void Inicia(string mod) { _mod = mod; _dir = Path.Combine(Path.GetFullPath(Path.Combine(Application.dataPath, "..")), "Mods", mod, "sonidos"); }
    /// <summary>Hasta dónde debe llegar una capa y qué tan rápido (volumen por segundo).</summary>
    internal static void Fondo(string n, float quiere, float ritmo = .35f) { if (!_c.TryGetValue(n, out var c)) { if (quiere <= 0) return; _c[n] = c = new Capa { N = n }; } c.Q = quiere; c.Ritmo = ritmo; }
    /// <summary>Va con el volumen de efectos y no con el de la música: es ambiente, y mucha gente juega con la música casi apagada. Cada mod tiene además el suyo.</summary>
    private static float Bus() { try { return SoundTools.MasterVolume * SoundTools.SfxVolume; } catch { return 1; } }
    internal static void Paso(float dt)
    {
        if (_mala || _c.Count == 0) return; bool pausa = Time.timeScale <= 0; float bus = pausa ? 0 : Bus() * Volumen; try
        {
            foreach (var c in _c.Values)
            {
                if (c.Mala) continue; if (pausa != _pausa && c.C != null) c.C.setPaused(pausa); if (pausa) continue; c.V = Mathf.MoveTowards(c.V, c.Q, c.Ritmo * dt); if (c.V <= 0 && c.Q <= 0) { if (c.S != null && (c.Sobra += dt) > 4f) Suelta(c); else if (c.C != null) c.C.setVolume(0); continue; } c.Sobra = 0;
                if (c.S == null) { if (Sistema() == null) return; var r = _sis.createStream(Path.Combine(_dir, c.N + ".ogg"), MODE.LOOP_NORMAL | MODE._2D | MODE.CREATESTREAM | MODE.NONBLOCKING, out c.S); if (r != RESULT.OK) { c.Mala = true; RLog.Warning($"[{_mod}] {c.N}: {r}"); continue; } }
                if (c.C == null) { c.V = Mathf.Min(c.V, .02f); if (c.S.getOpenState(out var e, out _, out _, out _) != RESULT.OK || e == OPENSTATE.ERROR) { c.Mala = true; RLog.Warning($"[{_mod}] {c.N}: no abre"); continue; } if (e != OPENSTATE.READY) continue; c.C = SoundTools.PlaySound(c.S, 0f, 1f); c.C.setLoopCount(-1); c.C.setPriority(20); }
                c.C.setVolume(c.V * bus);
            }
            _pausa = pausa;
        }
        catch (Exception ex) { _mala = true; RLog.Warning($"[{_mod}] música: {ex.Message}"); }
    }
    private static FMODCustom.System Sistema() { if (_sis != null) return _sis; var s = Corto("golpe1"); if (s == null) { _mala = true; return null; } s.getSystemObject(out _sis); return _sis; }
    private static Sound Corto(string n) { if (_g.TryGetValue(n, out var s)) return s; var f = Path.Combine(_dir, n + ".ogg"); s = File.Exists(f) ? SoundTools.RegisterSound(_mod + "_" + n, f, true) : null; if (s == null) RLog.Warning($"[{_mod}] falta {n}.ogg"); return _g[n] = s; }
    /// <summary>Un sonido suelto. Sin sitio suena por igual en los dos oídos; con sitio, viene de allá.</summary>
    internal static void Golpe(string n, float v, Vector3? donde = null, float tono = 1f, float? vol = null)
    {
        float de = vol ?? Volumen; if (_mala || de <= 0 || Time.timeScale <= 0) return; try { var s = Corto(n); if (s == null) return; v *= de * Bus(); var y = LocalPlayer.MainCamTr.position; var p = donde ?? y; var c = SoundTools.PlaySound(s, p, 120f, v, tono); if (donde == null) c.set3DLevel(0f); else c.set3DMinMaxDistance(6f, 120f); Golpes++; } catch (Exception ex) { _mala = true; RLog.Warning($"[{_mod}] {n}: {ex.Message}"); }
    }
    private static void Suelta(Capa c) { try { c.C?.stop(); c.S?.release(); } catch { } c.C = null; c.S = null; c.V = 0; c.Sobra = 0; }
    internal static void Calla() { foreach (var c in _c.Values) Suelta(c); _c.Clear(); _pausa = false; }
    internal static string Estado() { var b = new System.Text.StringBuilder(); foreach (var c in _c.Values) { bool toca = false; uint ms = 0; float au = 0; if (c.C != null) { c.C.isPlaying(out toca); c.C.getPosition(out ms, TIMEUNIT.MS); c.C.getAudibility(out au); } b.Append($"{c.N} {c.V:F2}->{c.Q:F2} {(toca ? "toca" : "no")} {ms / 1000f:F1}s oye {au:F2} | "); } return b + $"golpes {Golpes} mala {_mala}"; }
}
