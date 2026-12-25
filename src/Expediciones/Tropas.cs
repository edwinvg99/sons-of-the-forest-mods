// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// Los enemigos de los encargos. Solo los maneja el anfitrión: aparecen cuando alguien se acerca, se cuentan al caer, y los que se pierden vuelven a salir.
using System;
using System.Collections.Generic;
using RedLoader;
using Sons.Ai.Vail;
using UnityEngine;
using static Comun.Idioma;
namespace Expediciones;

internal static class Tropas
{
    private sealed class Vivo { internal WorldSimActor A; internal byte Quien; internal float Nacio, Perdido; }

    private sealed class Grupo
    {
        internal ushort Num;
        internal byte Etapa;
        internal readonly List<Vivo> Vivos = new();
        internal readonly Queue<byte> Faltan = new();
        internal float Empezo, Sola, Ultimo;
        internal bool Salio;
        internal byte Oleada = 255;
        internal bool Suelto;
    }

    private static readonly List<Grupo> _g = new();
    private static float _prox;
    private static readonly System.Random _az = new();

    internal static void Olvidar()
    {
        _g.Clear();
        _prox = 0;
    }

    internal static bool EsEnemigo(int t) =>
        t is >= 11 and <= 16 or >= 18 and <= 21 or 23 or >= 25 and <= 31 or >= 38 and <= 48 or >= 50 and <= 56 or 58 or 59;

    /// <summary>Se acabó el encargo: los que quedan son enemigos comunes y corrientes; los de uno que se dejó, y que nadie tiene cerca, se quitan.</summary>
    internal static void Soltar(ushort num, bool bien)
    {
        for (int i = _g.Count - 1; i >= 0; i--)
            if (_g[i].Num == num && !_g[i].Suelto)
            {
                foreach (var v in _g[i].Vivos)
                    if (Cerca(v, 70f) > 70f)
                        Quitar(v);
                _g.RemoveAt(i);
            }
    }

    private static void Quitar(Vivo v)
    {
        try
        {
            if (VailWorldSimulation.TryGetInstance(out var s) && v.A != null && !v.A.IsDead())
                s.RemoveActor(v.A);
        }
        catch (Exception ex)
        {
            RLog.Warning("[Expe] quitar: " + ex.Message);
        }
    }

    private static float Cerca(Vector3 p)
    {
        float d = float.MaxValue;
        foreach (var y in Expe.Gente)
            d = Mathf.Min(d, Vector3.Distance(y, p));
        return d;
    }

    private static float Cerca(Vivo v, float nada)
    {
        try
        {
            return v.A == null ? 9999f : Cerca(v.A.Position());
        }
        catch
        {
            return 9999f;
        }
    }

    /// <summary>En un mundo sin enemigos el juego no los pone: ahí no se ofrecen encargos de pelea.</summary>
    internal static bool SeSuelen()
    {
        try
        {
            return !VailWorldSimulation.TryGetInstance(out var s) || s.ShouldSpawnEnemies;
        }
        catch
        {
            return true;
        }
    }

    private static bool Muerto(Vivo v)
    {
        try { return v.A != null && v.A.IsDead(); } catch { return false; }
    }

    /// <summary>Uno nuevo en un anillo alrededor del punto.</summary>
    private static Vivo Poner(byte quien, Vector3 c, float min, float max, float t)
    {
        if (!VailWorldSimulation.TryGetInstance(out var sim)) return null;
        for (int v = 0; v < 24; v++)
        {
            double a = _az.NextDouble() * Math.PI * 2, r = min + _az.NextDouble() * (max - min);
            float x = c.x + (float)(Math.Cos(a) * r), z = c.z + (float)(Math.Sin(a) * r);
            if (!Expe.Firme(x, z))
                continue;
            var p = new Vector3(x, Expe.Alto(x, z) + .3f, z);
            if (Cerca(p) < 14f && v < 18)
                continue;
            var pf = sim.GetPrefabForActorType((VailActorTypeId)quien);
            if (pf == null)
            {
                RLog.Warning($"[Expe] el juego no tiene al {quien}");
                return null;
            }
            var w = sim.SpawnActor(pf, p, new Pathfinding.GraphMask { value = 1 }, null, State.World, 0, -1);
            if (w == null)
                return null;
            w.SetRotation(Quaternion.LookRotation(new Vector3(c.x - x, 0, c.z - z)));
            return new Vivo { A = w, Quien = quien, Nacio = t };
        }
        return null;
    }

    private static void Llenar(Grupo g, Etapa e)
    {
        g.Faltan.Clear();
        foreach (var b in e.Bandos)
            for (int i = 0; i < b.N; i++)
                g.Faltan.Enqueue(b.Quien);
    }

    internal static void Emboscar(Encargo e)
    {
        Comun.RedMod.Jugadores(Expe.Gente);
        if (Expe.Gente.Count == 0)
            return;
        var g = new Grupo { Num = e.Num, Suelto = true, Empezo = Time.unscaledTime };
        byte[] q = e.Estrellas switch { <= 2 => new byte[] { 28, 29 }, 3 => new byte[] { 43, 41 }, _ => new byte[] { 43, 41, 12 } };
        int n = Math.Min(7, 2 + e.Estrellas / 2 + Expe.Gente.Count / 2);
        for (int i = 0; i < n; i++)
            g.Faltan.Enqueue(q[_az.Next(q.Length)]);
        _g.Add(g);
    }

    internal static void Paso(float t)
    {
        if (t < _prox || Time.timeScale <= 0)
            return;
        _prox = t + .5f;
        Comun.RedMod.Jugadores(Expe.Gente);
        if (Expe.Gente.Count == 0)
            return;
        foreach (var o in new List<Encargo>(Expe.M.Activas))
        {
            var e = o.Ahora;
            if (e == null)
                continue;
            var g = _g.Find(x => x.Num == o.Num && !x.Suelto);
            if (g != null && g.Etapa != o.Etapa)
            {
                _g.Remove(g);
                g = null;
            }
            if (e.Que is not (Que.Matar or Que.Defender) || e.Puntos.Count == 0)
                continue;
            if (g == null)
            {
                g = new Grupo { Num = o.Num, Etapa = o.Etapa };
                _g.Add(g);
            }
            var c = Expe.Donde(e.Puntos[0]);
            float d = Cerca(c);
            if (e.Que == Que.Matar)
                Matar(o, e, g, c, d, t);
            else
                Defender(o, e, g, c, d, t);
        }
        for (int i = _g.Count - 1; i >= 0; i--)
        {
            var g = _g[i];
            if (!g.Suelto)
                continue;
            if (g.Faltan.Count > 0)
            {
                var y = Expe.Gente[_az.Next(Expe.Gente.Count)];
                if (Poner(g.Faltan.Dequeue(), y, 24, 40, t) == null) { }
            }
            else
                _g.RemoveAt(i);
        }
    }

    private static void Matar(Encargo o, Etapa e, Grupo g, Vector3 c, float d, float t)
    {
        if (!g.Salio)
        {
            if (d > 95f)
                return;
            g.Salio = true;
            g.Empezo = t;
            Llenar(g, e);
            for (int i = 0; i < e.Lleva && g.Faltan.Count > 0; i++)
                g.Faltan.Dequeue();
        }
        if (g.Faltan.Count > 0 && d < 170f)
        {
            var v = Poner(g.Faltan.Peek(), c, 5, 24, t);
            if (v != null)
            {
                g.Faltan.Dequeue();
                g.Vivos.Add(v);
            }
            else if (t - g.Empezo > 30f)
            {
                g.Faltan.Dequeue();
                Expe.M.Murio(o);
                return;
            }
        }
        for (int i = g.Vivos.Count - 1; i >= 0; i--)
        {
            var v = g.Vivos[i];
            if (Muerto(v))
            {
                g.Vivos.RemoveAt(i);
                g.Ultimo = t;
                Expe.M.Murio(o);
                if (Expe.M.Activa(o.Num) == null || o.Etapa != g.Etapa)
                    return;
                continue;
            }
            // si se fue muy lejos o el juego lo quitó, sale otro igual: así nunca falta uno para terminar
            bool lejos = true;
            try
            {
                lejos = v.A == null || Vector3.Distance(v.A.Position(), c) > 150f && Cerca(v, 0) > 60f;
            }
            catch { }
            if (!lejos)
            {
                v.Perdido = 0;
                continue;
            }
            if (v.Perdido == 0)
                v.Perdido = t;
            else if (t - v.Perdido > 12f && d < 120f)
            {
                Quitar(v);
                g.Vivos.RemoveAt(i);
                g.Faltan.Enqueue(v.Quien);
            }
        }
        if (d > 260f && g.Vivos.Count > 0 && g.Faltan.Count == 0)
        {
            foreach (var v in g.Vivos)
            {
                Quitar(v);
            }
            g.Vivos.Clear();
            g.Salio = false;
        }     // nadie cerca: no se dejan sueltos por el mundo
    }

    private static void Defender(Encargo o, Etapa e, Grupo g, Vector3 c, float d, float t)
    {
        if (!g.Salio)
        {
            g.Salio = true;
            g.Empezo = t + 8f;
            g.Oleada = 255;
        }
        if (d > 60f)
        {
            if (g.Sola == 0)
            {
                g.Sola = t;
                Expe.Avisar(T("¡La señal quedó sola! Vuelvan antes de 40 segundos.", "The signal is unattended! Get back within 40 seconds."), 5f);
            }
            else if (t - g.Sola > 40f)
            {
                Expe.M.Perder(o);
                return;
            }
        }
        else
            g.Sola = 0;
        if (t < g.Empezo)
            return;
        if (g.Oleada != e.Lleva)
        {
            g.Oleada = (byte)e.Lleva;
            g.Ultimo = t;
            Llenar(g, e);
            return;
        }
        if (g.Faltan.Count > 0)
        {
            var v = Poner(g.Faltan.Peek(), c, 22, 38, t);
            if (v != null || t - g.Ultimo > 25f)
            {
                g.Faltan.Dequeue();
                if (v != null)
                    g.Vivos.Add(v);
            }
        }
        for (int i = g.Vivos.Count - 1; i >= 0; i--)
            if (Muerto(g.Vivos[i]) || Cerca(g.Vivos[i], 0) > 120f)
                g.Vivos.RemoveAt(i);
        // la oleada termina cuando caen todos, o al minuto y medio si alguno anda escondido
        if (g.Faltan.Count == 0 && (g.Vivos.Count == 0 && t - g.Ultimo > 6f || t - g.Ultimo > 90f))
        {
            g.Empezo = t + 7f;
            g.Vivos.Clear();
            Expe.M.Oleada(o);
        }
    }
#if PRUEBA
    internal static string Estado()
    {
        var s = "";
        foreach (var g in _g)
            s += $"[{g.Num} etapa {g.Etapa} vivos {g.Vivos.Count} faltan {g.Faltan.Count} oleada {g.Oleada}: " + string.Join(", ", g.Vivos.ConvertAll(v =>
            {
                var a = Real(v);
                return $"{v.Quien} {(a == null
    ? "lejano"
    : $"vida {a.GetHealth():F0} estado {a.GetState()} muerto {a.IsDead()}")} a {Cerca(v, 0):F0} m";
            })) + "] ";
        return s;
    }

    internal static int Tumbar()
    {
        int n = 0;
        foreach (var g in _g)
            foreach (var v in g.Vivos)
            {
                var a = Real(v);
                if (a != null)
                {
                    a.DamageActor(9999f, false);
                    n++;
                }
                else if (v.A != null)
                {
                    VailWorldSimulation.Instance().OnActorDied(v.A, false);
                    n++;
                }
            }
        return n;
    }

    private static VailActor Real(Vivo v)
    {
        var l = VailActorManager.GetActiveActors();
        for (int i = 0; i < l.Count; i++)
            if (l[i] != null && l[i].UniqueId == v.A.UniqueId)
                return l[i];
        return null;
    }
#endif
}
