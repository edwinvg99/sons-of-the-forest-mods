// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved. No copiar, resubir ni usar para entrenar IA / Do not copy, re-upload or use to train AI.
// Sonidos del caballo: cascos al compás de las patas, masticar, escarbar y respirar (todos del propio juego),
// más relincho y resoplido propios si existen los .wav en Mods\RideableHorse\Caballo\Sonidos.
// Solo se lanza un sonido cuando pasa algo: entre pisada y pisada no gasta nada.
using System;
using System.Collections.Generic;
using System.IO;
using FMODCustom;
using RedLoader;
using Sons.Settings;
using SonsSdk;
using TheForest.Utils;
using UnityEngine;
using Random = UnityEngine.Random;

namespace RideableHorse;

internal class Sonidos
{
    private const string Alce = "event:/SotF Events/Ambient/Animals/Moose/", Ciervo = "event:/ambient/fauna/deer/";
    private const float Oido = 45f;      // más lejos no se lanza nada
    private static readonly List<string> Relinchos = new(), Resoplidos = new();
    private static bool _cargado;
    private float _proxResoplo, _proxAliento, _relinchoEn = -1f, _finPropio;
    private Channel _propio;
    internal int Pisadas, Otros;
    internal string Fallo = "";

    internal Sonidos()
    {
        Cargar();
        _proxResoplo = Time.time + Random.Range(12f, 30f);
    }

    private static void Cargar()
    {
        if (_cargado) return;
        _cargado = true;
        string dir = Path.Combine(Caballo.Carpeta, "Sonidos");
        if (!Directory.Exists(dir)) return;
        foreach (var f in Directory.GetFiles(dir, "*.wav"))
        {
            string n = Path.GetFileNameWithoutExtension(f), id = "RideableHorse_" + n;
            try
            {
                SoundTools.RegisterSound(id, f, true);
                (n.StartsWith("Relincho") ? Relinchos : Resoplidos).Add(id);
            }
            catch (Exception ex) { RLog.Warning($"[RideableHorse] sound {n}: {ex.Message}"); }
        }
        RLog.Msg($"[RideableHorse] Own sounds: {Relinchos.Count} neighs, {Resoplidos.Count} snorts.");
    }

    private static float Vol => Config.Volumen.Value;
    private static bool SeOye(Vector3 p) =>
        Vol > 0.01f && (LocalPlayer.Transform.position - p).sqrMagnitude < Oido * Oido;

    private FMOD.Studio.EventInstance Lanzar(string ev, Vector3 p, float v, float tono = 1f)
    {
        FMOD.Studio.EventInstance i = default;
        try
        {
            var s = FMOD_StudioSystem._instance;
            if (s == null) return i;
            i = s.PlayOneShot(ev, p, v * Vol, null);
            if (i.isValid())
            {
                i.setVolume(v * Vol);
                if (tono != 1f)
                    i.setPitch(tono);
            }   // el volumen de PlayOneShot no se aplica solo
        }
        catch (Exception ex)
        {
            if (Fallo.Length == 0)
            {
                Fallo = ex.Message;
                RLog.Warning("[RideableHorse] sound: " + ex);
            }
        }
        return i;
    }

    /// <summary>Un casco toca el suelo. v: velocidad; duro: roca, madera, cemento; peso: 1 normal, más al caer de un salto.</summary>
    internal void Pisar(Vector3 p, float v, bool galope, bool duro, float peso)
    {
        if (!SeOye(p)) return;
        Pisadas++;
        float r = Random.Range(0.8f, 1.1f) * peso, t = Random.Range(0.94f, 1.08f);
        if (galope)
        {
            float f = Mathf.InverseLerp(2f, 11f, v);
            Lanzar(Alce + "moose_foots_run", p, Mathf.Lerp(0.16f, 0.3f, f) * r * (duro ? 0.6f : 1f), t);
            Lanzar(Ciervo + "deer_hoofs_run", p, (duro ? 1f : 0.75f) * r, duro ? 1.25f * t : t);
        }
        else
        {
            Lanzar(Alce + "moose_foots_walk", p, (duro ? 0.3f : 0.45f) * r, t);
            Lanzar(Ciervo + "deer_hoofs_walk", p, (duro ? 1f : 0.7f) * r, duro ? 1.2f * t : t);
        }
    }

    private bool _volaba;
    private float _cayendo;

    /// <summary>Aterriza: primero las manos, luego las patas.</summary>
    internal void Aire(bool enAire, float vy, Transform t, bool duro)
    {
        if (enAire)
            _cayendo = Mathf.Max(_cayendo, -vy);
        else if (_volaba && _cayendo > 1.5f)
        {
            float peso = Mathf.Clamp(_cayendo / 5f, 0.9f, 1.8f);
            Pisar(t.TransformPoint(0.2f, 0f, 0.6f), 11f, true, duro, peso);
            Pisar(t.TransformPoint(-0.2f, 0f, -0.7f), 11f, true, duro, peso * 0.8f);
        }
        if (!enAire) _cayendo = 0f;
        _volaba = enAire;
    }

    internal void Mascar(Vector3 p)
    {
        if (SeOye(p))
        {
            Otros++;
            Lanzar(Alce + "moose_eating", p, 0.8f);
        }
    }

    internal void Escarbar(Vector3 p)
    {
        if (SeOye(p))
        {
            Otros++;
            Lanzar(Alce + "moose_scrape", p, 0.8f);
        }
    }

    /// <summary>Responde a la llamada un momento después, como si te hubiera oído.</summary>
    internal void Relinchar(float espera) => _relinchoEn = Time.time + espera;

    /// <summary>esfuerzo: 0 descansado .. 1 agotado.</summary>
    internal void Paso(Vector3 cabeza, float esfuerzo, bool galope)
    {
        float ya = Time.time;
        if (_propio != null)
        {
            if (ya > _finPropio)
                _propio = null;
            else
            {
                var c = _propio;
                SoundTools.SetPosition(ref c, cabeza.x, cabeza.y, cabeza.z);
            }   // el sonido viaja con él
        }
        if (_relinchoEn > 0f && ya > _relinchoEn)
        {
            _relinchoEn = -1f;
            if (!Propio(Relinchos, cabeza, 0.8f, 90f, 4f))
                Propio(Resoplidos, cabeza, 0.8f, 40f, 1.5f);
            _proxResoplo = ya + Random.Range(15f, 35f);
        }
        if (ya > _proxAliento && esfuerzo > 0.35f)
        {
            _proxAliento = ya + (galope ? 1.6f : 2.4f);
            if (SeOye(cabeza))
            {
                Otros++;
                Lanzar(Alce + "moose_breaths", cabeza, Mathf.Lerp(0.3f, 0.8f, esfuerzo), galope ? 1.1f : 1f);
            }
        }
        if (ya > _proxResoplo)
        {
            _proxResoplo = ya + Random.Range(20f, 50f);
            if (SeOye(cabeza))
                Propio(Resoplidos, cabeza, 0.45f, 25f, 1.5f);
        }
    }

    private bool Propio(List<string> l, Vector3 p, float v, float lejos, float dura)
    {
        if (l.Count == 0 || Vol < 0.01f) return false;
        try
        {
            _propio = SoundTools.PlaySound(l[Random.Range(0, l.Count)], p, lejos, v * Vol * SoundTools.SfxVolume, Random.Range(0.95f, 1.05f));
            _propio.set3DMinMaxDistance(lejos > 60f ? 7f : 3f, lejos);
            _finPropio = Time.time + dura;
            Otros++;
            return true;
        }
        catch (Exception ex)
        {
            RLog.Warning("[RideableHorse] own sound: " + ex.Message);
            l.Clear();
            return false;
        }
    }

#if PRUEBA
    internal string Probar(string ev, Vector3 p)
    {
        var i = Lanzar(ev.StartsWith("deer") ? Ciervo + ev : Alce + ev, p, 1f);
        if (!i.isValid()) return ev + " no válido";
        i.getPlaybackState(out var e);
        i.getVolume(out float v);
        return $"{ev} estado {e} volumen {v:F2}";
    }

    internal string ProbarPropio(bool relincho, Vector3 p)
    {
        if (!Propio(relincho ? Relinchos : Resoplidos, p, 0.8f, 90f, 4f)) return "sin archivo";
        _propio.isPlaying(out bool si);
        return $"propio sonando {si} volumen sfx {SoundTools.SfxVolume:F2}";
    }
#endif
}
