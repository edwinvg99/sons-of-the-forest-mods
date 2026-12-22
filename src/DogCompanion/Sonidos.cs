// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved. No copiar, resubir ni usar para entrenar IA / Do not copy, re-upload or use to train AI.
// La voz de Candy: ladridos, gruñidos, jadeo, quejidos y aullido (grabaciones de BigSoundBank.com, CC0), y las pisadas del juego muy suaves.
using System;
using System.Collections.Generic;
using System.IO;
using FMODCustom;
using RedLoader;
using SonsSdk;
using TheForest.Utils;
using UnityEngine;
using Random = UnityEngine.Random;

namespace DogCompanion;

internal enum Voz { Ladrido, Grunido, Jadeo, Quejido, Aullido }

internal class Sonidos
{
    private static readonly Dictionary<Voz, List<string>> Banco = new();
    private static bool _cargado;
    private Channel _canal;
    private float _fin;
    private readonly List<(float t, Voz v)> _cola = new();
    internal int Dichos, Pisadas;
    internal string Fallo = "";
    internal Action<Voz> AlHablar;

    internal Sonidos() => Cargar();

    private static void Cargar()
    {
        if (_cargado) return;
        _cargado = true;
        foreach (Voz v in Enum.GetValues(typeof(Voz))) Banco[v] = new();
        string dir = Path.Combine(Perra.Carpeta, "Sonidos");
        if (!Directory.Exists(dir)) return;
        int n = 0;
        foreach (var f in Directory.GetFiles(dir, "*.wav"))
        {
            string s = Path.GetFileNameWithoutExtension(f), id = "Candy_" + s;
            foreach (Voz v in Enum.GetValues(typeof(Voz)))
                if (s.StartsWith(v.ToString()))
                    try
                    {
                        SoundTools.RegisterSound(id, f, true);
                        Banco[v].Add(id);
                        n++;
                    }
                    catch (Exception ex)
                    {
                        RLog.Warning($"[Dog] sound {s}: {ex.Message}");
                    }
        }
        RLog.Msg($"[Dog] {n} sounds.");
    }

    private static float Vol => Config.Volumen.Value;
    internal bool Hablando => _canal != null && Time.time < _fin;

    /// <summary>Programa un sonido para dentro de un momento.</summary>
    internal void Decir(Voz v, float espera = 0f)
    {
        if (_cola.Count < 6) _cola.Add((Time.time + espera, v));
    }

    internal void Ladrar(int veces, float espera = 0f)
    {
        for (int i = 0; i < veces; i++)
            Decir(Voz.Ladrido, espera + i * Random.Range(0.38f, 0.55f));
    }

    internal void Callar() => _cola.Clear();

    internal void Paso(Vector3 boca)
    {
        if (_canal != null)
        {
            if (Time.time > _fin)
                _canal = null;
            else
            {
                var c = _canal;
                SoundTools.SetPosition(ref c, boca.x, boca.y, boca.z);
            }
        }
        for (int i = 0; i < _cola.Count; i++)
            if (Time.time >= _cola[i].t)
            {
                var v = _cola[i].v;
                _cola.RemoveAt(i--);
                Sonar(v, boca);
            }
    }

    private void Sonar(Voz v, Vector3 p)
    {
        AlHablar?.Invoke(v);
        var l = Banco[v];
        if (l.Count == 0 || Vol < 0.01f) return;
        (float vol, float cerca, float lejos, float dura) = v switch { Voz.Ladrido => (0.75f, 5f, 90f, 0.5f), Voz.Grunido => (0.6f, 3f, 30f, 2.4f), Voz.Jadeo => (0.3f, 1.5f, 12f, 2.4f), Voz.Aullido => (0.55f, 6f, 90f, 2.6f), _ => (0.35f, 2f, 18f, 0.4f) };
        if ((LocalPlayer.Transform.position - p).sqrMagnitude > lejos * lejos) return;
        try
        {
            _canal = SoundTools.PlaySound(l[Random.Range(0, l.Count)], p, lejos, vol * Vol * SoundTools.SfxVolume, Random.Range(0.96f, 1.05f));
            _canal.set3DMinMaxDistance(cerca, lejos);
            _fin = Time.time + dura;
            Dichos++;
        }
        catch (Exception ex)
        {
            if (Fallo.Length == 0)
            {
                Fallo = ex.Message;
                RLog.Warning("[Dog] sound: " + ex.Message);
            }
        }
    }

    internal void Pisar(Vector3 p, float v)
    {
        if (Vol < 0.01f || v < 1.2f || (LocalPlayer.Transform.position - p).sqrMagnitude > 14f * 14f) return;
        try
        {
            var s = FMOD_StudioSystem._instance;
            if (s == null)
                return;
            float q = Mathf.Lerp(0.05f, 0.14f, Mathf.InverseLerp(1.2f, 8f, v)) * Vol;
            var i = s.PlayOneShot("event:/SotF Events/Ambient/Animals/Moose/moose_foots_walk", p, q, null);
            if (i.isValid())
            {
                i.setVolume(q);
                i.setPitch(Random.Range(1.45f, 1.7f));
            }
            Pisadas++;
        }
        catch (Exception ex)
        {
            if (Fallo.Length == 0)
            {
                Fallo = ex.Message;
                RLog.Warning("[Dog] footstep: " + ex.Message);
            }
        }
    }

#if PRUEBA
    internal static string Contar()
    {
        string s = "";
        foreach (var k in Banco)
            s += $"{k.Key} {k.Value.Count} ";
        return s;
    }
#endif
}
