// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// Los rayos, los árboles que caen y la hierba que se prende. Dónde pasa lo decide quien aloja; verlo, oírlo y dolerse es cosa de cada uno.
using System;
using System.Collections.Generic;
using System.Linq;
using Comun;
using DigitalRuby.ThunderAndLightning;
using RedLoader;
using Sons.Gameplay;
using Sons.Gameplay.TreeCutting;
using TheForest.Utils;
using TheForest.World;
using UnityEngine;
namespace ClimaExtremo;

internal static class Rayos
{
    internal static int Cayeron, Tumbados;
    internal static Vector3 Ultimo;
    private static double _van, _caen, _arden;
    private static readonly List<(float T, Action F)> _luego = new();
    private static float _apaga;
    private static ushort _evento;
    private static int _tope;

    internal static void Olvidar()
    {
        _luego.Clear();
        _libre = 0;
        _van = _caen = _arden = 0;
        _evento = 0;
        _apaga = 0;
        _calla = 0;
        Bocina.Calla();
    }

    private static void Luego(float s, Action f) => _luego.Add((Time.unscaledTime + s, f));
    /// <summary>El del juego sale con pocos quiebres y sin ramas, y de lejos parecen rayas rectas.</summary>
    internal static int Quiebres = 8;
    internal static float Rama = .35f, Caos = .16f, Halo = .5f;

    private static void Ramas(LightningBoltPrefabScript s)
    {
        s.Generations = Quiebres;
        s.Forkedness = Rama;
        s.ChaosFactor = Caos;
        s.ChaosFactorForks = Caos * 1.3f;
        s.GlowIntensity = Halo;
        s.GlowWidthMultiplier = 5f;
    }

    internal static void Paso(float t)
    {
        Bocinas(t);
        if (_apaga > 0 && t > _apaga)
        {
            _apaga = 0;
            try
            {
                WeatherSystem.Instance?.TurnOffLightning();
            }
            catch { }
        }
        for (int i = _luego.Count - 1; i >= 0; i--)
            if (t >= _luego[i].T)
            {
                var f = _luego[i].F;
                _luego.RemoveAt(i);
                try
                {
                    f();
                }
                catch (Exception ex)
                {
                    RLog.Warning("[Clima] " + ex.Message);
                }
            }
    }

    // ---------- lo que decide quien aloja ----------
    internal static void Turno(double dh)
    {
        var a = Efectos.A;
        var e = Clima.Ahora;
        if (e != null && e.Num != _evento)
        {
            _evento = e.Num;
            _tope = Mathf.RoundToInt((5 + 5 * e.Fuerza) * Config.CuantosArboles.Value);
        }
        if (e == null || dh <= 0)
            return;
        if (a.Rayos > 0)
        {
            _van += a.Rayos * dh;
            if (_van >= 1)
            {
                _van -= 1 + UnityEngine.Random.value * .6 - .3;
                if (_van > 2)
                    _van = 0;
                Escoger();
            }
        }
        if (a.Viento > .72f && Clima.Tumba)
        {
            _caen += dh * (a.Viento - .6f) * 9 * Config.CuantosArboles.Value;
            if (_caen >= 1)
            {
                _caen = UnityEngine.Random.value * .4;
                if (_tope > 0)
                    Tumbar();
            }
        }
        if (a.Calor > .5f)
        {
            _arden += dh * a.Calor * .28;
            if (_arden >= 1)
            {
                _arden = UnityEngine.Random.value * .4;
                Incendio();
            }
        }
    }

    internal static Vector3 Alguien()
    {
        RedMod.Jugadores(Clima.Gente);
        return Clima.Gente.Count == 0
        ? LocalPlayer.Transform.position
        : Clima.Gente[UnityEngine.Random.Range(0, Clima.Gente.Count)];
    }

    internal static float Suelo(float x, float z)
    {
        var t = Terrain.activeTerrain;
        return t == null ? 0 : t.SampleHeight(new Vector3(x, 0, z)) + t.transform.position.y;
    }

    private static void Escoger()
    {
        var p = Alguien();
        float a = UnityEngine.Random.value * 6.283f, r = UnityEngine.Random.value < .38f
        ? UnityEngine.Random.Range(12f, 75f)
        : UnityEngine.Random.Range(90f, 420f);
        var q = new Vector3(p.x + Mathf.Cos(a) * r, 0, p.z + Mathf.Sin(a) * r);
        q.y = Suelo(q.x, q.z);
        Mandar(q);
    }

    /// <summary>Lo recibe el pararrayos si hay uno cerca; si no, el árbol más próximo; si no, el suelo.</summary>
    internal static void Mandar(Vector3 q)
    {
        int k = Rayo.Pararrayos(q.x, q.z, Clima.Pararrayos.L.Select(v => (v.x, v.z)).ToList());
        byte que = 0;
        if (k >= 0)
        {
            q = Clima.Pararrayos.L[k] + Vector3.up * Obra.AltoRayos;
            que = 1;
        }
        else if ((q - LocalPlayer.Transform.position).sqrMagnitude < 90f * 90f)
        {
            var t = Arbol(q, 16f, 0, 0);
            if (t != null)
            {
                q = t.transform.position;
                que = 2;
                if (Clima.Tumba && _tope > 0)
                {
                    _tope--;
                    var d = t.transform.position - LocalPlayer.Transform.position;
                    Luego(.25f, () => Cae(t, d));
                }
            }
        }
        Cayeron++;
        Clima.Contar(w =>
        {
            w.Write((byte)4);
            w.Write(q.x);
            w.Write(q.y);
            w.Write(q.z);
            w.Write(que);
        });
        if (que == 1)
            return;
        Matar(q);
        if (que == 2 && Efectos.A.Lluvia < 3)
            Clima.Contar(w =>
            {
                w.Write((byte)5);
                w.Write(q.x);
                w.Write(q.y);
                w.Write(q.z);
                w.Write(6f);
            });
    }

    private static void Matar(Vector3 q)
    {
        try
        {
            var l = Sons.Ai.Vail.VailActorManager.GetActiveActors();
            for (int i = l.Count - 1; i >= 0; i--)
            {
                var x = l[i];
                if (x == null || x.IsDead() || (x.Position() - q).sqrMagnitude > 25f)
                    continue;
                int id = (int)x.TypeId;
                if (id is 9 or 10)
                    continue;
                x.DamageActor(120f, false);
            }
        }
        catch (Exception ex)
        {
            RLog.Warning("[Clima] rayo: " + ex.Message);
        }
    }

    // ---------- árboles ----------
    /// <summary>Lo que hay alrededor de un punto. Buscarlo por todo el mundo congela el juego unos 60 ms.</summary>
    internal static List<C> Cerca<C>(Vector3 q, float r) where C : Component
    {
        var l = new List<C>();
        var ya = new HashSet<IntPtr>();
        foreach (var c in Physics.OverlapSphere(q, r, ~LayerMask.GetMask("Terrain"), QueryTriggerInteraction.Collide))
        {
            var x = c.GetComponentInParent<C>();
            if (x != null && ya.Add(x.Pointer))
                l.Add(x);
        }
        return l;
    }

    /// <summary>El árbol en pie más cercano a un punto, a más de «lejos» de cualquier jugador y, si se pide, sin nada construido alrededor.</summary>
    private static TreeSwapper Arbol(Vector3 q, float radio, float lejos, float libre)
    {
        TreeSwapper m = null;
        float d = radio * radio;
        foreach (var t in Cerca<TreeSwapper>(q, radio + 3f))
        {
            if (t == null || t._isSwapped || !t.isActiveAndEnabled)
                continue;
            var p = t.transform.position;
            float x = (p - q).sqrMagnitude;
            if (x >= d)
                continue;
            if (lejos > 0)
            {
                bool mal = false;
                foreach (var g in Clima.Gente)
                    if ((g - p).sqrMagnitude < lejos * lejos)
                        mal = true;
                if (mal)
                    continue;
            }
            d = x;
            m = t;
        }
        return m != null && (libre <= 0 && Config.SobreLaBase.Value || !Construido(m.transform.position, Mathf.Max(libre, 20f)))
            ? m
            : null;
    }

    private static int _obra;

    internal static bool Construido(Vector3 p, float r)
    {
        foreach (var c in Physics.OverlapSphere(p, r, ~LayerMask.GetMask("Terrain"), QueryTriggerInteraction.Ignore))
            if (c.GetComponentInParent<Construction.Structure>() != null
            || c.GetComponentInParent<Sons.Crafting.Structures.ScrewStructure>() != null
            || c.GetComponentInParent<Construction.StructureElement>() != null)
            {
                _obra++;
                return true;
            }
        return false;
    }

    internal static bool Tumbar()
    {
        var p = Alguien();
        float a = UnityEngine.Random.value * 6.283f, r = UnityEngine.Random.Range(18f, 48f);
        var t = Arbol(p + new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r), 14f, 13f, Config.SobreLaBase.Value ? 0 : 20f);
        if (t == null)
            return false;
        _tope--;
        Cae(t, Efectos.Sopla);
        return true;
    }

    private static float _libre;

    /// <summary>De a uno: partirse en troncos cuesta unos 45 ms, y varios juntos tumban los cuadros por segundo.</summary>
    internal static void Cae(TreeSwapper t, Vector3 d)
    {
        float y = Time.unscaledTime, w = _libre - y;
        _libre = Mathf.Max(y, _libre) + 6f;
        if (w > 0)
        {
            if (w < 60f)
                Luego(w, () => Tirar(t, d));
            else
                _libre -= 6f;
        }
        else
            Tirar(t, d);
    }

    private static void Tirar(TreeSwapper t, Vector3 d)
    {
        if (t == null || t._isSwapped) return;
        d.y = 0;
#if PRUEBA
        Comun.Reloj.Mide("cortar", () => t.InstantCutForceFall(d.sqrMagnitude < .01f ? Vector3.right : d.normalized));
#else
        t.InstantCutForceFall(d.sqrMagnitude < .01f ? Vector3.right : d.normalized);
#endif
        Tumbados++;
        var p = Ultimo = t.transform.position;
        if (Clima.Mando && Config.SobreLaBase.Value)
            Luego(3.6f, () =>
            {
#if PRUEBA
                Comun.Reloj.Mide("arbol encima", () => Danos.Arbol(p, d));
#else
        Danos.Arbol(p, d);
#endif
            });
    }

    // ---------- fuego ----------
    private static void Incendio()
    {
        var p = Alguien();
        float a = UnityEngine.Random.value * 6.283f, r = UnityEngine.Random.Range(18f, 55f);
        var q = p + new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r);
        q.y = Suelo(q.x, q.z);
        Clima.Contar(w =>
        {
            w.Write((byte)5);
            w.Write(q.x);
            w.Write(q.y);
            w.Write(q.z);
            w.Write(16f);
        });
    }

    /// <summary>Se prende la hierba alta y los arbustos, de adentro hacia afuera.</summary>
    internal static void Prende(Vector3 q, float r)
    {
        if ((q - LocalPlayer.Transform.position).sqrMagnitude > 130f * 130f)
            return;
        int n = 0;
        foreach (var b in Cerca<BurnableFoliage>(q, r + 3f))
        {
            if (b == null || b.IsBurning)
                continue;
            float d = Vector3.Distance(b.transform.position, q);
            if (d > r || n >= 14)
                continue;
            n++;
            var c = b;
            Luego(.3f + d * .55f, () =>
            {
                if (c != null && !c.IsBurning)
                {
                    c.Burn();
                    Quemados++;
                }
            });
        }
    }

    internal static int Quemados;

    // ---------- verlo y oírlo ----------
    internal static void Cae(Vector3 p, byte que)
    {
        var w = WeatherSystem.Instance;
        var y = LocalPlayer.Transform;
        if (w == null || y == null || Efectos.Adentro)
            return;
        float d = Vector3.Distance(p, y.position);
        var g = w._lightningRoot;
        if (g != null)
        {
            var s = g.GetComponentInChildren<LightningBoltPrefabScript>(true);
            if (s != null && s.Source != null)
            {
                float an = Mathf.Clamp(d * .006f, .10f, 5f);
                s.TrunkWidthRange = new RangeOfFloats { Minimum = an * .7f, Maximum = an * 1.3f };
                Ramas(s);
            }
            g.transform.position = p;
            g.SetActive(true);
            if (s != null && s.Source != null)
            {
                foreach (var x in s.GetComponentsInChildren<LightningStrikeDynamicPosition>(true))
                    x.enabled = false;
                s.Source.transform.position = p + new Vector3(UnityEngine.Random.Range(-60f, 60f), 260f, UnityEngine.Random.Range(-60f, 60f));
                s.Destination.transform.position = p;
                s.Trigger();
            }
            foreach (var x in g.GetComponentsInChildren<Animation>(true))
            {
                x.Stop();
                x.Play();
            }
            _apaga = Time.unscaledTime + 1.6f;
        }
        Luego((float)Rayo.Tarda(d), () => Sonar(d < 160
            ? "event:/SotF Events/Ambient/Thunder/thunder_close"
            : "event:/SotF Events/Ambient/Thunder/thunder_distant", d < 160
            ? y.position + (p - y.position).normalized * Mathf.Min(d, 12f) + Vector3.up * 6f
            : y.position + (p - y.position).normalized * 20f + Vector3.up * 10f, Mathf.Clamp(1.15f - d / 600f, .35f, 1f)));
        float da = que == 1 ? 0 : Rayo.Dano(d, Efectos.Techo);
        if (da > 0)
        {
            LocalPlayer.Vitals?.ApplyDamage(da);
            Vista.Cartel(Comun.Idioma.T("Te alcanzó un rayo", "You were struck by lightning"), Comun.Idioma.T("Busca un techo o arma un pararrayos.", "Get under a roof or build a lightning rod."), true);
        }
        if (d < 45f)
            Vista.Destello(1 - d / 45f);
    }

    internal static void Sonar(string ev, Vector3 p, float v)
    {
        try
        {
            var s = FMOD_StudioSystem._instance;
            if (s == null)
                return;
            var i = s.PlayOneShot(ev, p, v, null);
            if (i.isValid())
                i.setVolume(v * Config.Volumen.Value);
        }
        catch { }
    }

    /// <summary>La sirena de la base: se oye desde cualquier sirena construida.</summary>
    internal static void Sirena()
    {
        if (Clima.Sirenas.L.Count > 0) _calla = Time.unscaledTime + 9f;
    }

    private static float _calla, _proxBocina;

    private static void Bocinas(float t)
    {
        if (_calla <= 0 || t < _proxBocina)
            return;
        _proxBocina = t + .4f;
        if (t > _calla)
        {
            _calla = 0;
            Bocina.Calla();
            return;
        }
        var y = LocalPlayer.Transform.position;
        Vector3 m = default;
        float d = float.MaxValue;
        foreach (var s in Clima.Sirenas.L)
        {
            float x = (s - y).sqrMagnitude;
            if (x < d)
            {
                d = x;
                m = s;
            }
        }
        if (d < float.MaxValue)
            Bocina.Suena("ClimaExtremo", m + Vector3.up * 3f, Config.Volumen.Value);
    }
}
