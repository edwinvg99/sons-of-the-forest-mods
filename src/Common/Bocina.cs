// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// La sirena: un sonido propio (modelos/sirena.wav). Los del juego dependen del banco de sonidos que esté cargado, y a 14 metros no se oían.
using System;
using System.IO;
using RedLoader;
using SonsSdk;
using TheForest.Utils;
using UnityEngine;
namespace Comun;

internal static class Bocina
{
    internal const float Alcance = 260f, Dura = 2.9f;
    private static FMODCustom.Channel _c;
    private static bool _lista, _falta;
    private static float _sigue;
    private static string _id;

    /// <summary>Se llama cada medio segundo mientras alguna suene. «donde» es la más cercana.</summary>
    internal static void Suena(string mod, Vector3 donde, float volumen)
    {
        float t = Time.unscaledTime;
        var y = LocalPlayer.Transform.position;
        float d = Vector3.Distance(donde, y);
        if (_falta || volumen <= 0 || d > Alcance || Time.timeScale == 0)
        {
            Calla();
            return;
        }
        var s = d > 8f ? y + (donde - y).normalized * 8f : donde;
        float v = Mathf.Clamp(1.05f - d / Alcance, .12f, 1f);
        v = v * v * volumen * SoundTools.SfxVolume;
        try
        {
            if (_c != null && t < _sigue)
            {
                SoundTools.SetPosition(ref _c, s.x, s.y, s.z);
                _c.setVolume(v);
                return;
            }
            if (!_lista)
            {
                var f = Path.Combine(Path.GetFullPath(Path.Combine(Application.dataPath, "..")), "Mods", mod, "modelos", "sirena.wav");
                if (!File.Exists(f))
                {
                    _falta = true;
                    RLog.Warning($"[{mod}] falta sirena.wav");
                    return;
                }
                SoundTools.RegisterSound(_id = mod + "_sirena", f, true);
                _lista = true;
            }
            _c = SoundTools.PlaySound(_id, s, 300f, v, 1f);
            _c.set3DMinMaxDistance(10f, 300f);
            _sigue = t + Dura;
        }
        catch (Exception ex)
        {
            _falta = true;
            RLog.Warning($"[{mod}] sirena: {ex.Message}");
        }
    }

    internal static void Calla()
    {
        if (_c == null) return;
        try { _c.stop(); } catch { }
        _c = null;
        _sigue = 0;
    }
}
