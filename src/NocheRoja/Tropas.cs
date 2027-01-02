// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// Los enemigos de una pelea y los poderes de los jefes. Solo los maneja quien aloja; el juego se los muestra a los demás.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Comun;
using Il2CppInterop.Runtime;
using RedLoader;
using Sons.Ai.Vail;
using Sons.Ai.Vail.StimuliTypes;
using Sons.Gameplay;
using Sons.StatSystem;
using TheForest.Utils;
using UnityEngine;
namespace NocheRoja;

internal static class Tropas
{
    internal sealed class Vivo
    {
        internal WorldSimActor A;
        internal VailActor R;
        internal byte Quien;
        internal float Nacio, Perdido, Empuja, Lejos, ProxCuerpo, Vida = 1, Salud = 1, Fuera;
        internal bool Jefe, Vestido;
    }

    private sealed class Grupo
    {
        internal Batalla B;
        internal readonly List<Vivo> V = new();
        internal float Ultimo, Poder, ProxVuelta, Empezo, Accion;
        internal bool Marcan;
        internal int Turno;
        internal byte Oleada;
    }

    private static readonly List<Grupo> _g = new();
    private static float _prox;
    private static readonly System.Random _az = Juego.Az;
    private static float _calma;

    internal static void Olvidar()
    {
        _g.Clear();
        _bravos.Clear();
        _tipo.Clear();
        _planes.Clear();
        _prox = 0;
        _calma = 0;
    }

    internal static bool EsEnemigo(int t) =>
    t is >= 11 and <= 16 or >= 18 and <= 21 or 23 or >= 25 and <= 31 or >= 38 and <= 48 or >= 50 and <= 56 or 58 or 59;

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

    /// <summary>Hay pelea, o acaba de terminar.</summary>
    internal static bool Pelea => Juego.Activo && (Juego.M.Batallas.Count > 0 || Time.unscaledTime < _calma);
    private static Grupo De(Batalla b) =>
        _g.Find(x => x.B == b);
    internal static int Vivos(Batalla b) =>
    De(b)?.V.Count ?? 0;

    internal static void Abre(Batalla b)
    {
        if (De(b) == null)
            _g.Add(new Grupo { B = b, Ultimo = Time.unscaledTime, Empezo = Time.unscaledTime, Accion = Time.unscaledTime });
    }

    internal static float Cerca(Vector3 p, out Vector3 quien)
    {
        float d = float.MaxValue;
        quien = default;
        foreach (var y in Juego.Gente)
        {
            float x = (y - p).sqrMagnitude;
            if (x < d)
            {
                d = x;
                quien = y;
            }
        }
        return d == float.MaxValue ? 9999f : Mathf.Sqrt(d);
    }

    private static Vector3 Pos(Vivo v)
    {
        try
        {
            if (v.R != null)
                return v.R.Position();
            if (v.A != null)
                return v.A.Position();
        }
        catch { }
        return new Vector3(0, -9999, 0);
    }

    private static bool Muerto(Vivo v)
    {
        try { return v.A == null || v.A.IsDead(); } catch { return true; }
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
            RLog.Warning("[Noche] quitar: " + ex.Message);
        }
    }

    private static VailActor Real(Vivo v)
    {
        if (v.R != null)
            return v.R;
        var l = VailActorManager.GetActiveActors();
        if (l == null || v.A == null)
            return null;
        int id = v.A.UniqueId;
        for (int i = 0; i < l.Count; i++)
            if (l[i] != null && l[i].UniqueId == id)
                return v.R = l[i];
        return null;
    }

    /// <summary>El juego deja activos pocos de cada tipo; a los demás los mueve como puntos que nadie ve. A estos se les da cuerpo siempre.</summary>
    private static VailActor Despertar(Vivo v, float t)
    {
        if (t < v.ProxCuerpo || t - v.Nacio < .5f || Cerca(Pos(v), out _) > 110f)
            return null;
        v.ProxCuerpo = t + 1.5f;
        try
        {
            if (!VailWorldSimulation.TryGetInstance(out var s))
                return null;
            Cuerpos++;
            return v.R = s.ConvertToRealActor(v.A, s.GetPrefabForActorType((VailActorTypeId)v.Quien));
        }
        catch (Exception ex)
        {
            if (!_dicho)
            {
                _dicho = true;
                RLog.Warning("[Noche] cuerpo: " + ex);
            }
            return null;
        }
    }

    internal static int Cuerpos;

    /// <summary>Al ganar, los que quedan son enemigos comunes. Al amanecer la luz los consume; si se abandonó la tumba, se quitan.</summary>
    internal static void Termina(Batalla b, bool gana)
    {
        var g = De(b);
        _calma = Time.unscaledTime + 8f;
        if (g == null)
            return;
        _g.Remove(g);
        foreach (var v in g.V)
        {
            if (Muerto(v))
                continue;
            var r = Real(v);
            if (!gana && b.EsNoche && r != null && Cerca(Pos(v), out _) < 90f)
                try
                {
                    r.AddStatusEffect(StatusEffectType.Burning, 6f);
                    r.DamageActor(99999f, false);
                    continue;
                }
                catch { }
            Quitar(v);
        }
    }

    /// <summary>Al guardar en plena pelea se anotan, y al volver se quitan: la oleada empieza de nuevo.</summary>
    internal static string Lista() =>
        string.Join(";", _g.SelectMany(g => g.V).Where(v => !Muerto(v)).Select(v => v.A.UniqueId));

    internal static void Limpiar(string s)
    {
        if (string.IsNullOrEmpty(s) || !VailWorldSimulation.TryGetInstance(out var sim))
            return;
        var ids = new HashSet<int>(s.Split(';').Select(x => int.TryParse(x, out int n) ? n : -1));
        int k = 0;
        for (int i = sim._actors.Count - 1; i >= 0; i--)
        {
            var a = sim._actors[i];
            if (a != null && ids.Contains(a.UniqueId) && EsEnemigo((int)a.TypeId))
            {
                sim.RemoveActor(a);
                k++;
            }
        }
        RLog.Msg($"[Noche] quité {k} de {ids.Count} enemigos de la pelea guardada");
    }

    // ---------- salir ----------
    private static Vivo Poner(byte quien, Batalla b, float t, Vector3? fijo = null)
    {
        if (!VailWorldSimulation.TryGetInstance(out var sim))
            return null;
        var pf = sim.GetPrefabForActorType((VailActorTypeId)quien);
        if (pf == null)
        {
            RLog.Warning($"[Noche] el juego no tiene al {quien}");
            return null;
        }
        for (int v = 0; v < 20; v++)
        {
            Vector3 p;
            if (fijo != null)
                p = fijo.Value;
            else if (b.Fosas.Count > 0 && v < 14)
            {
                var f = b.Fosas[_az.Next(b.Fosas.Count)];
                p = Juego.Donde(f.X, f.Z, .7f);
            }
            else
            {
                double a = _az.NextDouble() * 6.283, r = 14 + _az.NextDouble() * 14;
                float x = b.X + (float)(Math.Cos(a) * r), z = b.Z + (float)(Math.Sin(a) * r);
                if (!Juego.Firme(x, z))
                    continue;
                p = new Vector3(x, Juego.Alto(x, z), z);
            }
            if (v < 10 && Cerca(p, out _) < 5f)
                continue;
            var w = sim.SpawnActor(pf, p + Vector3.up * .25f, new Pathfinding.GraphMask { value = 1 }, null, (Modo & 1) != 0 ? State.Combat : State.World, 0, -1);
            if (w == null)
                return null;
            Cerca(p, out var q);
            var d = q - p;
            d.y = 0;
            if (d.sqrMagnitude > .01f)
                w.SetRotation(Quaternion.LookRotation(d));
            Juego.Contar(o =>
            {
                o.Write((byte)3);
                o.Write((byte)Clase.Sale);
                o.Write(p.x);
                o.Write(p.y);
                o.Write(p.z);
                o.Write(1.2f);
                o.Write(0f);
                o.Write(1f);
                o.Write(0f);
            });
            return new Vivo { A = w, Quien = quien, Nacio = t };
        }
        return null;
    }

    internal static void Paso(float t)
    {
        if (t < _prox || Time.timeScale <= 0)
            return;
        _prox = t + .5f;
        Venenos(t);
        _bravos.Clear();
        if (Juego.M.Batallas.Count == 0)
            return;
        Cuidar();
        foreach (var b in Juego.M.Batallas.ToArray())
        {
            var g = De(b);
            if (g == null)
            {
                Abre(b);
                g = De(b);
            }
            Una(b, g, t);
        }
        JefeAviso();
        UltimosAviso();
    }

    private static void Una(Batalla b, Grupo g, float t)
    {
        if (b.Oleada != g.Oleada)
        {
            g.Oleada = b.Oleada;
            g.Ultimo = g.Empezo = g.Accion = t;
            g.Marcan = false;
        }
        int total = _g.Sum(x => x.V.Count);
        if (b.Paso == global::NocheRoja.Paso.Pelea && total < Config.Tope.Value)
        {
            if (b.Ultima && b.Jefe != 0 && !b.JefeFuera)
            {
                var v = Poner(Motor.Cuerpo(b.Jefe), b, t);
                if (v != null)
                {
                    v.Jefe = true;
                    g.V.Add(v);
                    g.Poder = t + 9f;
                    Juego.M.JefeAfuera(b);
                }
                else if (t - g.Ultimo > 20f)
                    Juego.M.JefeAfuera(b);
            }
            else if (b.Faltan.Count > 0)
            {
                var v = Poner(b.Faltan.Peek(), b, t);
                if (v != null)
                {
                    b.Faltan.Dequeue();
                    g.V.Add(v);
                }
                else if (t - g.Ultimo > 40f)
                    b.Faltan.Dequeue();
            }
        }
        // ya no falta nadie por salir: cuando quedan pocos, o nadie cae ni recibe daño en un rato, se señalan a todos y vienen más rápido
        bool fin = Final(b);
        if (fin && t - g.Empezo > 10f && (g.V.Count <= 3 || t - g.Accion > 20f)) g.Marcan = true;
        for (int i = g.V.Count - 1; i >= 0; i--)
        {
            var v = g.V[i];
            if (Muerto(v))
            {
                g.V.RemoveAt(i);
                g.Ultimo = g.Accion = t;
                if (v.Jefe)
                {
                    Juego.DaAlmas(10);
                    Juego.M.CayoJefe(b);
                }
                else
                    Juego.DaAlmas(Motor.Alma(v.Quien));
                continue;
            }
            var r = Real(v) ?? Despertar(v, t);
            var p = Pos(v);
            float d = Cerca(p, out var q);
            if (v.Jefe && r != null)
            {
                if (!v.Vestido)
                    Vestir(v, r, b);
                else if (d < 45f && t > g.Poder)
                    Poder(b, g, v, r, p, q, t);
            }
            // lejos de todos o caído del mapa: sale otro igual, para que nunca falte uno para terminar
            if (d > (b.EsNoche ? 130f : 90f) || p.y < -500f)
            {
                if (v.Perdido == 0)
                    v.Perdido = t;
                else if (t - v.Perdido > 10f)
                {
                    Quitar(v);
                    g.V.RemoveAt(i);
                    if (v.Jefe)
                        b.JefeFuera = false;
                    else
                        b.Faltan.Enqueue(v.Quien);
                }
                continue;
            }
            v.Perdido = 0;
            if (v.Vida < 1 && r != null)
            {
                var h = r._statsManager?.GetStatsManager()?.GetStat(Il2CppType.Of<HealthStat>());
                if (h != null)
                {
                    h.SetCurrentValue(h.GetMax() * Mathf.Max(.05f, v.Vida));
                    v.Salud = v.Vida;
                    v.Vida = 1;
                }
            }
            if (r != null && (!v.Jefe || v.Vestido))
            {
                float s = Mathf.Clamp01(r.GetHealth() / Mathf.Max(1, r.GetMaxHealth()));
                if (s < v.Salud - .004f)
                    g.Accion = t;
                v.Salud = s;
            }
            if (d < (v.Jefe ? 30f : 20f))
                v.Lejos = 0;
            else if (v.Lejos == 0)
                v.Lejos = t;
            else if (t - v.Lejos > (v.Jefe ? 12f : g.Marcan ? 3f : 7f) && t > g.ProxVuelta)
            {
                g.ProxVuelta = t + 1.5f;
                if (Acercar(b, g, v, r, q, t))
                    continue;
            }
            // el que no logra llegar se va, para que la oleada no se trabe. Quien los tiene encima, aunque esté encerrado, no se libra de ellos
            if ((q.x - p.x) * (q.x - p.x) + (q.z - p.z) * (q.z - p.z) < 144f)
                v.Fuera = 0;
            else if (v.Fuera == 0)
                v.Fuera = t;
            else if (fin && !v.Jefe && t - v.Nacio > 6f)
            {
                float tope = g.V.Count <= 3 ? 30f : 60f;
                if (t - v.Fuera > tope && t - g.Accion > tope)
                {
                    Marca(Clase.Sale, p, 1.2f, 0, 1, 0);
                    Quitar(v);
                    g.V.RemoveAt(i);
                    Idos++;
                    continue;
                }
            }
            if (r != null && t - v.Nacio > 1.5f && (g.Marcan || v.Jefe && v.Vestido)) Bravo(r, d);
            if (t > v.Empuja && t - v.Nacio > 1.2f && d > 5f)
            {
                v.Empuja = t + (g.Marcan ? 1.2f : 2.5f);
                Azuzar(v, r, q);
            }
        }
        // los últimos a veces se esconden: pasado un rato sin que caiga nadie, la oleada termina
        if (b.Paso == global::NocheRoja.Paso.Pelea
            && b.Faltan.Count == 0
            && g.V.Count is > 0 and <= 3
            && !g.V.Any(v => v.Jefe)
            && t - g.Accion > 70f)
        {
            foreach (var v in g.V)
                Quitar(v);
            g.V.Clear();
            g.Ultimo = t;
        }
    }

    // ---------- los últimos y el jefe no se escapan ----------
    private static readonly Dictionary<IntPtr, bool> _bravos = new();
    private static readonly string[] _maniobra = { "Taunt", "Stalk", "Curious", "Cautious", "Watch Enemy", "Alert Others", "Back Away", "Circle", "Idle Face" };
    private static readonly Dictionary<IntPtr, byte> _tipo = new();
    private static readonly string[] _huye = { "Eat ", "Tree", "Flee", "Leave Combat", "Disengage", "Hide", "Increase Distance", "Back Away", "Step Back", "Lost Enemy", "Lost Sight", "Onto Rock", "Watch Enemy", "Circle", "Retreat", "Run Away", "Drag", "Cautious", "Taunt", "Mourn", "Dance", "Head Home", "Effigy", "Rescue", "Stalk", "Run Behind", "Steal", "Curious", "Alert Others", "Command Others", "Distant Yell", "Idle", "Explore", "the Muddy", "Knock On", "Noise", "React to Body" }, _vaya = { "Run To Attack", "Heavy Run To Attack", "Run To Enemy", "Run To Belly Attack", "Run Attack Frank", "Move Closer", "Move To Enemy", "Flank or Approach Enemy", "Flank Enemy Run", "Run To Fight", "Flank Enemy" }, _pegue = { "Attack", "Attack Lunge", "Jump Attack" };

    /// <summary>1 si es escaparse o perder tiempo (comerse a un caído, treparse, esconderse), 2 si es pelear, 3 si es rodear: solo se le deja a quien no tiene otra forma de acercarse.</summary>
    private static byte Tipo(Group g)
    {
        if (g == null)
            return 1;
        if (_tipo.TryGetValue(g.Pointer, out byte v))
            return v;
        string n = g.Name() ?? "";
        return _tipo[g.Pointer] = (byte)(!n.StartsWith("Cross ")
        && !n.StartsWith("Scary ")
        && _huye.Any(x => n.Contains(x, StringComparison.OrdinalIgnoreCase))
        ? _maniobra.Any(x => n.Contains(x, StringComparison.OrdinalIgnoreCase)) ? 3 : 1
        : 2);
    }

    /// <summary>El juego elige qué hace cada enemigo; a estos se les niega lo que los aleja, y elige otra cosa.</summary>
    internal static bool Niega(IntPtr grupo, IntPtr actor)
    {
        try
        {
            if (_bravos.Count == 0 || !_bravos.TryGetValue(actor, out bool va))
                return false;
            if (!_tipo.TryGetValue(grupo, out byte q))
                q = Tipo(grupo == IntPtr.Zero ? null : new Group(grupo));
            if (q == 2 || q == 3 && !va)
                return false;
            Negados++;
            return true;
        }
        catch
        {
            return false;
        }
    }

    public static bool AntesDeElegir(Group __instance, VailActor actor, ref bool __result)
    {
        if (actor == null || !Niega(__instance.Pointer, actor.Pointer))
            return true;
        __result = false;
        return false;
    }

    internal static int Negados;
    private static readonly Dictionary<IntPtr, (Group[] Pega, Group[] Va)> _planes = new();

    /// <summary>Si está distraído, se le manda acercarse o pegar.</summary>
    private static void Bravo(VailActor r, float d)
    {
        try
        {
            var c = r._controller;
            if (c == null)
                return;
            if (!_planes.TryGetValue(c.Pointer, out var s))
            {
                var l = c.GetStateSet(State.Combat)?.GetGroups();
                var todos = new Dictionary<string, Group>();
                for (int i = 0; l != null && i < l.Count; i++)
                {
                    var q = l[i]?.GetGroup();
                    if (q != null)
                        todos[q.Name() ?? ""] = q;
                }
                Group[] De(string[] n) => n.Where(todos.ContainsKey).Select(x => todos[x]).ToArray();
                _planes[c.Pointer] = s = (De(_pegue), De(_vaya));
            }
            _bravos[r.Pointer] = s.Va.Length > 0;
            var g = r.GetActiveGroup();
            if (g != null && Tipo(g) == 2) return;
            foreach (var q in d < 6f ? s.Pega.Concat(s.Va) : s.Va.Concat(s.Pega)) if (r.TryRunGroup(q)) return;
        }
        catch (Exception ex)
        {
            if (!_dicho)
            {
                _dicho = true;
                RLog.Warning("[Noche] bravo: " + ex);
            }
        }
    }

    private static bool Final(Batalla b) =>
        b.Paso == global::NocheRoja.Paso.Pelea
        && b.Faltan.Count == 0
        && !(b.Ultima && b.Jefe != 0 && !b.JefeFuera);

    internal static int Idos;
    internal static bool SinVuelta;

    /// <summary>Dónde están los últimos, dos veces por segundo. Empieza como un aviso del jefe de ninguna pelea: una versión anterior lo deja pasar.</summary>
    private static void UltimosAviso()
    {
        foreach (var g in _g)
        {
            if (!g.Marcan || g.V.Count == 0 || !Final(g.B))
                continue;
            var m = new MemoryStream();
            var w = new BinaryWriter(m);
            w.Write((byte)200);
            w.Write((ushort)0);
            w.Write(0UL);
            w.Write((ushort)0);
            w.Write(g.B.Num);
            w.Write(g.B.Oleada);
            int n = Math.Min(8, g.V.Count);
            w.Write((byte)n);
            for (int i = 0; i < n; i++)
            {
                var v = g.V[i];
                var p = Pos(v);
                w.Write(v.R == null ? 0UL : IdRed(v.R));
                w.Write(p.x);
                w.Write(p.y);
                w.Write(p.z);
                w.Write(v.Jefe);
            }
            var b = m.ToArray();
            Juego.Red.Mando?.Rapido(b);
            Vista.JefeRapido(b);
        }
    }

    /// <summary>Que vaya por el jugador más cercano, sin miedo.</summary>
    internal static int Modo = 10;

    internal static void Azuzar(Vivo v, VailActor r, Vector3 q)
    {
        try
        {
            if (VailWorldSimulation.TryGetInstance(out var s))
                s.OnPlayerSighted(v.A, q, 40f);
            v.A.SetDestination(q, false);
            if (r == null)
                return;
            var j = VailActorManager._instance == null ? null : Mira(r, q);
            if (j != null)
            {
                r.AddToLastSeenStimuli(j);
                if ((Modo & 8) != 0)
                {
                    var en = r.GetMemoryInfluence(Il2CppType.Of<Sons.Ai.Vail.Influences.AngerInfluence>(), j);
                    if (en != null)
                        en.SetCurrentValue(en.GetMax());
                    var mi = r.GetMemoryInfluence(Il2CppType.Of<Sons.Ai.Vail.Influences.FearInfluence>(), j);
                    if (mi != null)
                        mi.SetCurrentValue(0);
                    var se = r.GetMemoryInfluence(Il2CppType.Of<Sons.Ai.Vail.Influences.SentimentInfluence>(), j);
                    if (se != null)
                        se.SetCurrentValue(-100);
                    r._gameSettingsAngerMultiplier = 4f;
                }
                if ((Modo & 2) != 0 && !r.IsInCombatAwareState())
                    r.SetCurrentState(State.Combat, false);
                if ((Modo & 4) != 0)
                    r.SetActiveStimuli(j.Cast<IStimuli>());
            }
        }
        catch (Exception ex)
        {
            if (!_dicho)
            {
                _dicho = true;
                RLog.Warning("[Noche] azuzar: " + ex);
            }
        }
    }

    private static bool _dicho;
    private static MonoBehaviourStimuli Mira(VailActor r, Vector3 q) =>
    r.GetClosestValidStimuliInRange(q, 6f, Il2CppType.Of<PlayerStimuli>());

    /// <summary>El que se queda rondando lejos se hunde y sale de la tierra más cerca, con la vida que llevaba.</summary>
    private static bool Acercar(Batalla b, Grupo g, Vivo v, VailActor r, Vector3 q, float t)
    {
        if (SinVuelta)
            return false;
        float vida = v.Salud, hay = Vector3.Distance(Pos(v), q);
        for (int i = 0; i < 48; i++)
        {
            double a = _az.NextDouble() * 6.283, d = i < 24 ? 10 + _az.NextDouble() * 7 : 17 + _az.NextDouble() * 12;
            if (i >= 24 && d > hay - 6)
                continue;
            float x = q.x + (float)(Math.Cos(a) * d), z = q.z + (float)(Math.Sin(a) * d), y = Juego.Alto(x, z);
            if (!Juego.Firme(x, z)
            || Mathf.Abs(y - q.y) > 7f
            || Cerca(new Vector3(x, y, z), out _) < 8f
            || Juego.Construido(new Vector3(x, y, z), 1.6f))
                continue;
            var p = Pos(v);
            var n = Poner(v.Quien, b, t, new Vector3(x, y, z));
            if (n == null)
                return false;
            Marca(Clase.Sale, p, 1.2f, 0, 1, 0);
            Quitar(v);
            v.A = n.A;
            v.R = null;
            v.Vestido = false;
            v.Nacio = t;
            v.Lejos = 0;
            v.Vida = vida;
            v.Empuja = 0;
            Vueltas++;
            return true;
        }
        return false;
    }

    internal static int Vueltas;

    // ---------- los jefes ----------
    private static void Vestir(Vivo v, VailActor r, Batalla b)
    {
        v.Vestido = true;
        try
        {
            var h = r._statsManager?.GetStatsManager()?.GetStat(Il2CppType.Of<HealthStat>());
            if (h != null)
            {
                float k = Motor.VidaJefe(Motor.Fuerza(b), Juego.Gente.Count, Juego.M.Dificultad), max = Mathf.Max(h.GetMax(), 60f) * k;
                h.SetMax(max);
                h.SetCurrentValue(max);
            }
            r.SetScaleMult(Talla(b.Jefe));
            if (b.Jefe == Jefe.Relampago)
            {
                var an = r.GetComponentInChildren<Animator>();
                if (an != null)
                    an.speed = 1.2f;
            }
            RLog.Msg($"[Noche] sale {b.Jefe} con {r.GetHealth():F0} de vida");
        }
        catch (Exception ex) { RLog.Warning("[Noche] jefe: " + ex.Message); }
    }

    internal static float Talla(Jefe j) =>
        j switch { Jefe.Devorador => 1.35f, Jefe.Brasa => 1.25f, Jefe.Relampago => 1.12f, _ => 1.3f };

    private static void Marca(Clase c, Vector3 p, float radio, float aviso, float dura, float dano) =>
        Juego.Contar(w =>
        {
            w.Write((byte)3);
            w.Write((byte)c);
            w.Write(p.x);
            w.Write(p.y);
            w.Write(p.z);
            w.Write(radio);
            w.Write(aviso);
            w.Write(dura);
            w.Write(dano);
        });

    private static Vector3 Suelo(Vector3 p)
    {
        p.y = Physics.Raycast(p + Vector3.up * 1.5f, Vector3.down, out var h, 6f, LayerMask.GetMask("Terrain", "Default", "Prop"), QueryTriggerInteraction.Ignore)
        ? h.point.y
        : Juego.Alto(p.x, p.z);
        return p;
    }

    private static void Poder(Batalla b, Grupo g, Vivo v, VailActor r, Vector3 p, Vector3 q, float t)
    {
        g.Turno++;
        float bravo = r.GetHealth() < r.GetMaxHealth() * .4f ? .7f : 1f, k = .8f + .2f * Juego.M.Dificultad;
        var cerca = Juego.Gente.Where(y => (y - p).sqrMagnitude < 45f * 45f).ToList();
        Vector3 Junto(Vector3 y, float d)
        {
            double a = _az.NextDouble() * 6.283;
            return Suelo(y + new Vector3((float)Math.Cos(a) * d, 0, (float)Math.Sin(a) * d));
        }
        switch (b.Jefe)
        {
            case Jefe.Ponzona:
                foreach (var y in cerca)
                    Marca(Clase.Veneno, Suelo(y), 3.6f, 1.6f, 7f, 5f * k);
                g.Poder = t + 11f * bravo;
                break;
            case Jefe.Relampago:
                foreach (var y in cerca)
                {
                    Marca(Clase.Rayo, Suelo(y), 2.8f, 1.5f, .3f, 26f * k);
                    Marca(Clase.Rayo, Junto(y, 4.5f), 2.8f, 2.1f, .3f, 26f * k);
                    if (bravo < 1)
                        Marca(Clase.Rayo, Junto(y, 6f), 2.8f, 2.6f, .3f, 26f * k);
                }
                g.Poder = t + 9f * bravo;
                break;
            case Jefe.Llamadora:
                {
                    int n = Math.Min(2 + Juego.Gente.Count / 2, Config.Tope.Value - g.V.Count);
                    byte[] quien = { 28, 29, 43 };
                    for (int i = 0; i < n; i++)
                        b.Faltan.Enqueue(quien[_az.Next(3)]);
                    Marca(Clase.Grito, p, 9f, 0, 1f, 0);
                    g.Poder = t + 17f * bravo;
                    break;
                }
            case Jefe.Brasa:
                foreach (var y in cerca)
                {
                    Marca(Clase.Fuego, Suelo(y), 3.0f, 1.5f, 6f, 9f * k);
                    Marca(Clase.Fuego, Junto(y, 5f), 2.6f, 2.0f, 6f, 9f * k);
                }
                g.Poder = t + 11f * bravo;
                break;
            case Jefe.Devorador:
                if ((q - p).sqrMagnitude < 81f)
                {
                    Marca(Clase.Golpe, Suelo(p), 6.5f, 1.7f, .3f, 32f * k);
                    g.Poder = t + 9f * bravo;
                }
                else
                    g.Poder = t + 1f;
                break;
        }
    }

    /// <summary>El Devorador se cura con cada golpe que acierta.</summary>
    public static void AlMorder(VailActor __instance)
    {
        try
        {
            if (!Juego.Mando || _g.Count == 0)
                return;
            foreach (var g in _g)
                foreach (var v in g.V)
                    if (v.Jefe && g.B.Jefe == Jefe.Devorador && v.R != null && v.R.Pointer == __instance.Pointer)
                    {
                        var h = v.R._statsManager.GetStatsManager().GetStat(Il2CppType.Of<HealthStat>());
                        h.SetCurrentValue(Mathf.Min(h.GetMax(), h._currentValue + h.GetMax() * .04f));
                    }
        }
        catch { }
    }

    /// <summary>La vida del jefe y cuál es, dos veces por segundo.</summary>
    private static void JefeAviso()
    {
        foreach (var g in _g)
            foreach (var v in g.V)
                if (v.Jefe && v.Vestido && v.R != null)
                {
                    var m = new MemoryStream();
                    var w = new BinaryWriter(m);
                    w.Write((byte)g.B.Jefe);
                    w.Write(g.B.Num);
                    w.Write(IdRed(v.R));
                    w.Write((ushort)(Mathf.Clamp01(v.R.GetHealth() / Mathf.Max(1, v.R.GetMaxHealth())) * 60000));
                    var b = m.ToArray();
                    Juego.Red.Mando?.Rapido(b);
                    Vista.JefeRapido(b);
                }
    }

    internal static ulong IdRed(VailActor a)
    {
        if (!BoltNetwork.isRunning)
            return (ulong)(uint)a.GetInstanceID();
        var n = a._actorNetworked;
        if (n == null)
            return 0;
        var e = n.entity;
        return e != null && e.isAttached ? e.networkId.Packed : 0;
    }

    internal static VailActor PorRed(ulong id)
    {
        if (id == 0)
            return null;
        var l = VailActorManager.GetActiveActors();
        if (l != null)
            for (int i = 0; i < l.Count; i++)
                if (l[i] != null && IdRed(l[i]) == id)
                    return l[i];
        return null;
    }

    internal static bool EsJefe(VailActor a)
    {
        if ((int)a.TypeId is 45 or 46 or 47 or 48)
            return true;
        foreach (var g in _g)
            foreach (var v in g.V)
                if (v.Jefe && v.R != null && v.R.Pointer == a.Pointer)
                    return true;
        return false;
    }

    // ---------- daño por turnos (veneno y fuego de las armas) ----------
    private sealed class Mal
    {
        internal VailActor A;
        internal float PorVez, Prox;
        internal int Veces;
        internal Encanto E;
    }

    private static readonly List<Mal> _mal = new();
    private static readonly List<(VailActor A, Animator An, float Hasta)> _frio = new();

    /// <summary>Congelado: se mueve despacio un rato.</summary>
    internal static void Congela(VailActor a, float dura, float ritmo)
    {
        if (EsJefe(a))
            ritmo = Mathf.Lerp(ritmo, 1f, .6f);
        int i = _frio.FindIndex(x => x.A == a);
        if (i >= 0)
        {
            _frio[i] = (a, _frio[i].An, Time.unscaledTime + dura);
            return;
        }
        var an = a.GetComponentInChildren<Animator>();
        if (an == null)
            return;
        an.speed *= ritmo;
        _ritmo[an.GetInstanceID()] = ritmo;
        _frio.Add((a, an, Time.unscaledTime + dura));
    }

    private static readonly Dictionary<int, float> _ritmo = new();

    private static void Deshiela(float t)
    {
        for (int i = _frio.Count - 1; i >= 0; i--)
        {
            var (a, an, h) = _frio[i];
            if (a != null && an != null && t < h && !a._isDead)
                continue;
            _frio.RemoveAt(i);
            if (an != null && _ritmo.Remove(an.GetInstanceID(), out float r))
                an.speed /= r;
        }
    }

    internal static void Enferma(VailActor a, Encanto e, float total, float dura)
    {
        int n = Mathf.Max(1, Mathf.RoundToInt(dura));
        var m = _mal.Find(x => x.A == a && x.E == e);
        if (m == null)
            _mal.Add(m = new Mal { A = a, E = e, Prox = Time.unscaledTime + 1f });
        m.PorVez = Mathf.Max(m.PorVez, total / n);
        m.Veces = n;
    }

    private static void Venenos(float t)
    {
        Deshiela(t);
        for (int i = _mal.Count - 1; i >= 0; i--)
        {
            var m = _mal[i];
            if (m.A == null || m.A._isDead || m.Veces <= 0)
            {
                _mal.RemoveAt(i);
                continue;
            }
            if (t < m.Prox)
                continue;
            m.Prox = t + 1f;
            m.Veces--;
            try
            {
                m.A.DamageActor(m.PorVez, false);
            }
            catch { }
        }
    }

    // ---------- lo que se protege ----------
    private static bool Guarda =>
        Juego.Mando && Pelea && !Config.Rompen.Value;

    public static void PuedeRomper(IImpactData impactData, ref bool __result)
    {
        try
        {
            if (__result && Guarda && impactData != null && !impactData.IsPlayer)
            {
                __result = false;
                Salvadas++;
            }
        }
        catch { }
    }

    public static bool AntesDeRomper(IImpactData impactData)
    {
        try
        {
            if (Guarda && impactData != null && !impactData.IsPlayer)
            {
                Salvadas++;
                return false;
            }
        }
        catch { }
        return true;
    }

    internal static int Salvadas;
    private static float _proxCuida;

    private static void Cuidar()
    {
        float t = Time.unscaledTime;
        if (!Config.Cuida.Value || t < _proxCuida)
            return;
        _proxCuida = t + .5f;
        var l = VailActorManager.GetActiveActors();
        if (l == null)
            return;
        for (int i = 0; i < l.Count; i++)
        {
            var a = l[i];
            if (a == null || a._isDead || (int)a.TypeId is not (9 or 10))
                continue;
            var h = a._statsManager?.GetStatsManager()?.GetStat(Il2CppType.Of<HealthStat>());
            if (h != null && h._currentValue < h.GetMax() * .9f)
                h.SetCurrentValue(h.GetMax());
        }
    }
#if PRUEBA
    private static string Animo(VailActor a)
    {
        try
        {
            var j = Mira(a, LocalPlayer.Transform.position);
            string V(Il2CppSystem.Type t) => a.GetMemoryInfluence(t, j)?._currentValue.ToString("F0") ?? "-";
            return $"enojo {V(Il2CppType.Of<Sons.Ai.Vail.Influences.AngerInfluence>())} miedo {V(Il2CppType.Of<Sons.Ai.Vail.Influences.FearInfluence>())} trato {V(Il2CppType.Of<Sons.Ai.Vail.Influences.SentimentInfluence>())}";
        }
        catch (Exception ex)
        {
            return ex.Message;
        }
    }

    internal static string Estado()
    {
        var s = "";
        foreach (var g in _g)
            s += $"[{g.B.Num} oleada {g.B.Oleada}/{g.B.Oleadas} {g.B.Paso} faltan {g.B.Faltan.Count}: " + string.Join(", ", g.V.ConvertAll(v =>
            {
                var a = Real(v);
                float d = Cerca(Pos(v), out _);
                return $"{(v.Jefe ? "JEFE " : "")}{(VailActorTypeId)v.Quien} {(a == null
    ? "lejano"
    : $"vida {a.GetHealth():F0}/{a.GetMaxHealth():F0} {a.GetState()?.ToString()} {Animo(a)}")} a {d:F0} m";
            })) + "] ";
        return s;
    }

    internal static int Tumbar(bool jefe)
    {
        int n = 0;
        foreach (var g in _g)
            foreach (var v in g.V)
            {
                if (v.Jefe && !jefe)
                    continue;
                var a = Real(v);
                if (a != null)
                    a.DamageActor(99999f, false);
                else
                    VailWorldSimulation.Instance().OnActorDied(v.A, false);
                n++;
            }
        return n;
    }

    internal static int Deja(int n)
    {
        int hay = _g.Sum(g => g.V.Count(v => !v.Jefe));
        foreach (var g in _g)
        {
            g.B.Faltan.Clear();
            foreach (var v in g.V)
            {
                if (hay <= n || v.Jefe)
                    continue;
                var a = Real(v);
                if (a != null)
                    a.DamageActor(99999f, false);
                else
                    VailWorldSimulation.Instance().OnActorDied(v.A, false);
                hay--;
            }
        }
        return hay;
    }

    /// <summary>Como si se hubieran quedado trabados: a esa distancia, a la espalda.</summary>
    /// <summary>Prueba: mira al enemigo que está a esa distancia o más (el jefe primero), con el punto de mira un poco abajo.</summary>
    internal static void Encara(float min, float baja)
    {
        var y = LocalPlayer.MainCamTr.position;
        Vector3? q = null;
        float m = 1e9f;
        foreach (var g in _g)
            foreach (var v in g.V)
            {
                var a = Real(v);
                if (a == null)
                    continue;
                float d = Vector3.Distance(a.transform.position, y);
                if (d < min)
                    continue;
                if (v.Jefe)
                    d -= 1000;
                if (d < m)
                {
                    m = d;
                    q = a.transform.position;
                }
            }
        if (q != null)
            LocalPlayer.SetLookRotation(Quaternion.LookRotation(q.Value + Vector3.up * baja - y));
    }

    /// <summary>Prueba: pone a los enemigos en abanico delante de la cámara, mirando al jugador.</summary>
    internal static void Coloca(float d, float abre, float giro)
    {
        var y = LocalPlayer.Transform.position;
        var f = LocalPlayer.MainCamTr.forward;
        float base_ = Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg + giro;
        int n = 0, i = 0;
        foreach (var g in _g)
            foreach (var v in g.V)
                if (Real(v) != null)
                    n++;
        foreach (var g in _g)
            foreach (var v in g.V)
            {
                var a = Real(v);
                if (a == null)
                    continue;
                float t = n < 2 ? 0 : i / (n - 1f) - .5f, r = d * (v.Jefe ? .8f : 1 + (i % 2) * .28f);
                if (v.Jefe)
                    t = 0;
                i++;
                var p = y + Quaternion.Euler(0, base_ + t * abre, 0) * Vector3.forward * r;
                p.y = Juego.Alto(p.x, p.z);
                a.SnapToNavMesh(p, 0);
                a.SetPositionAndRotation(p, Quaternion.LookRotation(new Vector3(y.x - p.x, 0, y.z - p.z)), true);
            }
    }

    /// <summary>Prueba: el primero a Planta_ metros y el resto en el coro (giro, distancia), quietos en su sitio y mirando al jugador; los cuerpos de jefe, con la talla del jefe.</summary>
    internal static float Planta_, PlantaGiro;
    internal static readonly List<(byte Quien, float Giro, float D)> Coro = new();

    internal static void Planta()
    {
        var y = LocalPlayer.Transform.position;
        var libres = new List<(byte Quien, float Giro, float D)>(Coro);
        foreach (var g in _g)
            foreach (var v in g.V)
            {
                var a = Real(v);
                if (a == null || a._isDead)
                    continue;
                int n = libres.FindIndex(x => x.Quien == v.Quien);
                if (n < 0)
                    continue;
                var (_, giro, d) = libres[n];
                libres.RemoveAt(n);
                if (!v.Vestido)
                {
                    v.Vestido = true;
                    foreach (Jefe j in Enum.GetValues(typeof(Jefe)))
                        if ((int)j > 0 && Motor.Cuerpo(j) == v.Quien)
                            a.SetScaleMult(Talla(j));
                }
                var p = y + Quaternion.Euler(0, PlantaGiro + giro, 0) * Vector3.forward * d;
                p.y = Juego.Alto(p.x, p.z);
                a.SetPositionAndRotation(p, Quaternion.LookRotation(new Vector3(y.x - p.x, 0, y.z - p.z)), true);
            }
    }

    internal static void Clavar(float d)
    {
        var y = LocalPlayer.Transform;
        int i = 0;
        foreach (var g in _g)
            foreach (var v in g.V)
            {
                var a = Real(v);
                if (a == null)
                    continue;
                var p = y.position + Quaternion.Euler(0, 150 + 25 * i++, 0) * Vector3.forward * d;
                p.y = Juego.Alto(p.x, p.z);
                a.transform.position = p;
            }
    }

    internal static string QueHace(VailActor a)
    {
        try
        {
            return a?.GetActiveGroup()?.Name() ?? "-";
        }
        catch (Exception ex)
        {
            return ex.Message;
        }
    }

    internal static void Grupos()
    {
        foreach (var g in _g)
            foreach (var v in g.V)
            {
                var a = Real(v);
                if (a == null)
                    continue;
                var s = new List<string>();
                var set = a._controller.GetStateSet(State.Combat);
                var l = set.GetGroups();
                for (int i = 0; i < l.Count; i++)
                {
                    var q = l[i].GetGroup();
                    if (q == null)
                        continue;
                    float n = -1;
                    try
                    {
                        n = StateSet.CalculateGroupScore(a, q);
                    }
                    catch { }
                    s.Add($"{q.Name()}:{q.GetPriority()}:{n:F0}{(a.GroupInCooldown(q) ? "*" : "")}{(q.IsSequenceOnly ? "s" : "")}");
                }
                RLog.Msg($"[Grupos] {(VailActorTypeId)v.Quien} hace {QueHace(a)} | {string.Join(" ", s)}");
            }
    }

    internal static void Nombres()
    {
        var s = VailWorldSimulation.Instance();
        foreach (byte q in Motor.Gente.SelectMany(x => x).Distinct())
        {
            var a = s.GetPrefabForActorType((VailActorTypeId)q);
            if (a == null)
                continue;
            var l = a._controller.GetStateSet(State.Combat)?.GetGroups();
            var n = new List<string>();
            for (int i = 0; l != null && i < l.Count; i++)
            {
                var g = l[i].GetGroup();
                if (g != null)
                    n.Add(g.Name() + (Tipo(g) == 1 ? "(-)" : ""));
            }
            RLog.Msg($"[Nombres] {q} {(VailActorTypeId)q}: {string.Join(" / ", n)}");
        }
    }

    internal static void Corre(string que)
    {
        foreach (var g in _g)
            foreach (var v in g.V)
            {
                var a = Real(v);
                if (a == null)
                    continue;
                var l = a._controller.GetStateSet(State.Combat).GetGroups();
                for (int i = 0; i < l.Count; i++)
                {
                    var q = l[i].GetGroup();
                    if (q != null && q.Name() == que)
                    {
                        Ordenes.Dice($"{(VailActorTypeId)v.Quien} {q.Name()}: {a.TryRunGroup(q)}");
                        break;
                    }
                }
            }
    }

    internal static string Tiempos() =>
        string.Join(" ", _g.Select(g => $"[{g.B.Num} oleada {g.B.Oleada} {g.B.Paso} vivos {g.V.Count} marcan {g.Marcan} sin daño {Time.unscaledTime - g.Accion:F0} s, idos {Idos}, vueltas {Vueltas}, negados {Negados}: {string.Join(", ", g.V.Select(v => $"{(v.Jefe ? "JEFE " : "")}{v.Quien} a {Cerca(Pos(v), out _):F0} m salud {v.Salud:F2} {QueHace(v.R)}"))}]"));
    internal static List<Vivo> Todos() =>
        _g.SelectMany(g => g.V).ToList();
    internal static VailActor R(Vivo v) =>
    Real(v);

    internal static void PoderYa()
    {
        foreach (var g in _g)
            g.Poder = 0;
    }
#endif
}
