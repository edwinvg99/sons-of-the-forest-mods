// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// La red eléctrica del juego y lo que pasa alrededor: lo que se genera, lo que se gasta, y lo que ven los sensores.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Comun;
using RedLoader;
using Sons.Electricity;
using TheForest.Utils;
using TheForest.World;
using UnityEngine;
namespace Ingenieria;

internal static class Planta
{
    internal static float Viento;

    internal static Vector3 Sopla
    {
        get
        {
            var w = WeatherSystem.Instance;
            var d = w == null ? Vector3.right : w._windDirection;
            d.y = 0;
            return d.sqrMagnitude < .01f ? Vector3.right : d.normalized;
        }
    }

    private static readonly Dictionary<int, PowerGrid> _g = new();
    private static readonly Dictionary<IntPtr, (ElectricDevice D, bool Antes)> _toque = new();
    private static float[] Clima =>
    AppDomain.CurrentDomain.GetData("edwingg.clima") as float[];
    private static float _proxAlto;

    internal static void Olvidar()
    {
        foreach (var x in _toque.Values)
            try
            {
                if (x.D != null)
                    x.D.ToggleState(x.Antes);
            }
            catch { }
        _toque.Clear();
        _g.Clear();
        _huella = 0;
        _hechos.Clear();
        _donde.Clear();
        Hilos.Olvidar();
    }

    /// <summary>Los aparatos pegados se unen solos con un cable corto que se ve; de un grupo a otro hace falta el cable del juego. Cada quien lo arma en su lado, igual que hace el juego con los cables.</summary>
    internal const float Pegado = 3.2f, VeSensor = 22f, VeBobina = 7f;
    private static int _huella;
    private static float _proxPega;
    private static readonly HashSet<(ushort, ushort)> _hechos = new();
    private static readonly Dictionary<ushort, (float, float)> _donde = new();

    private static void Pegar()
    {
        int h = 17;
        foreach (var p in Puesta.Todas)
            if (p != null && p.A != null)
                h = ((h * 31 + p.A.Num) * 31 + (int)(p.A.X * 8)) * 31 + (int)(p.A.Z * 8);
        float t = Time.unscaledTime;
        bool nuevo = h != _huella;
        if (nuevo)
            _hechos.RemoveWhere(x => !Puesta.Todas.Any(p => p != null && p.A != null && p.A.Num == x.Item1)
            || !Puesta.Todas.Any(p => p != null && p.A != null && p.A.Num == x.Item2));
        if (nuevo)
            foreach (var p in Puesta.Todas)
                if (p != null && p.A != null)
                {
                    var q = (p.A.X, p.A.Z);
                    if (_donde.TryGetValue(p.A.Num, out var v) && v != q)
                    {
                        ushort n = p.A.Num;
                        _hechos.RemoveWhere(x => x.Item1 == n || x.Item2 == n);
                    }
                    _donde[p.A.Num] = q;
                }
        if (!nuevo && t < _proxPega)
            return;
        _huella = h;
        _proxPega = t + 6f;
        var l = Puesta.Todas.Where(p => p != null && p.A != null && p.Hilo != null && p.Grid != null).ToArray();
        var pares = new List<(float D, int I, int J)>();
        for (int i = 0; i < l.Length; i++)
            for (int j = i + 1; j < l.Length; j++)
            {
                float x = l[i].A.X - l[j].A.X, z = l[i].A.Z - l[j].A.Z, q2 = x * x + z * z;
                if (q2 > 400)
                    continue;
                float al = Motor.Junta(l[i].Tipo, l[j].Tipo);
                if (q2 > al * al
                || Mathf.Abs(l[i].A.Y - l[j].A.Y) > (al > Pegado ? 5f : l[i].A.EsCamara || l[j].A.EsCamara ? 3.4f : 2f))
                    continue;
                var a = l[i].Hilo;
                var b = l[j].Hilo;
                var par = (l[i].A.Num, l[j].A.Num);
                if (_hechos.Contains(par) || !a.IsConnectedWithWire(b))
                {
                    _hechos.Add(par);
                    pares.Add(((x * x + z * z) * (Obra.Puntas(l[i].Tipo) != null && Obra.Puntas(l[j].Tipo) != null ? .05f : 1), i, j));
                }
                else
                    pares.Add((-1, i, j));     // con el cable del juego puesto a mano no se dibuja otro
                if (!nuevo && a.PowerGrid is { } ga && b.PowerGrid is { } gb && ga.Id == gb.Id)
                    continue;
                try
                {
                    if (!a.IsConnectedWithWire(b))
                    {
                        a.ConnectWith(b);
                        b.ConnectWith(a);
                    }
                    if (a.PowerGrid != null && b.PowerGrid != null && a.PowerGrid.Id != b.PowerGrid.Id)
                        PowerGrid.MergePowerGrids(a.PowerGrid, b.PowerGrid);
                }
                catch (Exception ex)
                {
                    RLog.Warning("[Inge] pegar: " + ex.Message);
                }
            }
        // de todas las uniones se dibujan las más cortas que alcanzan para unirlos a todos
        pares.Sort((p, q) => p.D.CompareTo(q.D));
        var jefe = new int[l.Length];
        for (int i = 0; i < jefe.Length; i++)
            jefe[i] = i;
        int De(int i)
        {
            while (jefe[i] != i)
                i = jefe[i] = jefe[jefe[i]];
            return i;
        }
        var ver = new List<(Puesta, Puesta)>();
        foreach (var (d, i, j) in pares)
        {
            int p = De(i), q = De(j);
            if (p == q)
                continue;
            jefe[p] = q;
            if (d >= 0)
                ver.Add((l[i], l[j]));
        }
        Hilos.Poner(ver);
    }

    /// <summary>Dos veces por segundo. Solo mira las redes donde hay algo de este mod.</summary>
    internal static void Paso(Motor m, bool mando, float dt)
    {
        var w = WeatherSystem.Instance;
        float c = Clima is { Length: > 1 } k ? k[0] : 0;
        Viento = Mathf.Clamp(Mathf.Max(w == null ? .2f : w._windIntensity * .9f, c), .12f, 1f);
        Pegar();
        Hilos.Paso();
        _g.Clear();
        foreach (var p in Puesta.Todas)
        {
            if (p == null || p.A == null)
                continue;
            var g = p.Grid;
            if (g == null)
            {
                if (mando)
                {
                    p.A.Red = 0;
                    p.A.Corriente = false;
                }
                continue;
            }
            int id = g.Id + 1;
            if (id <= 0)
                id = 0x40000000 - id;
            p.A.Red = id;
            if (!_g.ContainsKey(id))
                _g[id] = g;
        }
        var mias = new Dictionary<IntPtr, Puesta>();
        foreach (var p in Puesta.Todas)
            if (p != null && p.A != null)
            {
                if (p.Dev != null)
                {
                    mias[p.Dev.Pointer] = p;
                    float ga = p.A.EsFarol && !p.Alumbra ? 0
                    : p.A.Activo ? Motor.Gasta(p.A) * (p.A.EsMaquina && p.A.Como is not (Marcha.Andando or Marcha.SinCorriente)
                    || p.Tipo == Tipo.Bobina && !p.A.Enemigo
                    ? .15f
                    : 1f)
                    : 0;
                    if (Mathf.Abs(p.Dev._powerDrain - ga) > .1f)
                        p.Dev._powerDrain = ga;
                }
                if (p.Gen != null)
                    mias[p.Gen.Pointer] = p;
            }
        foreach (var (id, g) in _g)
        {
            if (!m.Redes.TryGetValue(id, out var r))
                m.Redes[id] = r = new Red { Id = id };
            r.DaOtro = r.Pide = 0;
            var l = g._powerGenerators;
            if (l != null)
                for (int i = 0; i < l.Count; i++)
                    if (l[i] != null && !mias.ContainsKey(l[i].Pointer))
                        r.DaOtro += l[i].CurrentPowerOutput;
            var d = g._devices;
            if (d != null)
                for (int i = 0; i < d.Count; i++)
                    if (d[i] != null && d[i]._isOn)
                        r.Pide += d[i]._powerDrain;
            if (mando)
                m.Energia(r, dt);
            else
            {
                r.Da = r.DaOtro;
                r.Carga = r.Cabe = 0;
                foreach (var a in m.L)
                    if (a.Red == id)
                    {
                        if (a.Tipo == Tipo.Bateria)
                        {
                            r.Carga += a.Nivel;
                            r.Cabe++;
                            a.Da = 0;
                        }
                        else if (a.EsFuente)
                        {
                            a.Da = Invitado(m, a);
                            r.Da += a.Da;
                        }
                    }
                DeLejos(m, r);
            }
        }
        foreach (var a in m.L)
        {
            if (!mando)
                continue;
            a.Viento = Viento;
            if (a.Red == 0 || !m.Redes.TryGetValue(a.Red, out var r))
                continue;
            a.Corriente = r.Da > .5f && !r.Falta;
        }
        foreach (var p in Puesta.Todas)
            if (p != null && p.Gen != null && p.A != null)
            {
                float da = mando ? p.A.Da : Invitado(m, p.A);
                if (Mathf.Abs(p.Gen._currentPowerOutput - da) > .4f)
                {
                    p.Gen._maximumPowerOutput = Mathf.Max(da, 1f);
                    p.Gen._currentPowerOutput = da;
                }
            }
        foreach (var id in m.Redes.Keys.ToArray())
            if (!_g.ContainsKey(id))
                m.Redes.Remove(id);
        if (mando)
            Vigilar(m);
        Mandar(m);
    }

    /// <summary>Quien no aloja no calcula: si allá hay corriente, aquí la fuente da lo que se pida.</summary>
    /// <summary>En el PC del invitado la planta no se calcula: lo que ponen las baterías y si algo se queda sin luz se saca de lo que manda quien aloja.</summary>
    private static void DeLejos(Motor m, Red r)
    {
        bool luz = false;
        int bat = 0;
        float sube = 1;
        foreach (var a in m.L)
            if (a.Red == r.Id)
            {
                luz |= a.Corriente;
                if (a.Tipo == Tipo.Bateria && a.Activo)
                    bat++;
                if (a.Tipo == Tipo.Transformador && a.Activo)
                    sube = Motor.Sube;
            }
        r.Da = r.DaOtro + (r.Da - r.DaOtro) * sube;
        float falta = r.Pide - r.Da;
        r.Falta = !luz && falta > .5f;
        if (!luz || falta <= .5f || bat == 0)
            return;
        foreach (var a in m.L)
            if (a.Red == r.Id && a.Tipo == Tipo.Bateria && a.Activo)
                a.Da = falta / bat;
        r.Da = r.Pide;
    }

    private static float Invitado(Motor m, Aparato a) =>
        a.Tipo switch { Tipo.Eolico => a.Activo ? Motor.DelViento(Viento) : 0, Tipo.Generador => a.Activo && a.Nivel > 0 ? Motor.Gen : 0, Tipo.Bateria => a.Activo && a.Nivel > 0 ? Motor.BatDa : 0, _ => 0 };

    // ---------- los aparatos del juego y los de otros mods ----------
    private static Dest Clase(ElectricDevice d)
    {
        var n = d.name;
        if (n.Contains("bomba", StringComparison.OrdinalIgnoreCase))
            return Dest.Bombas;
        if (n.Contains("aspersor", StringComparison.OrdinalIgnoreCase))
            return Dest.Aspersores;
        if (n.Contains("Spotlight", StringComparison.OrdinalIgnoreCase))
            return Dest.Reflectores;
        return d.TryCast<ElectricLight>() != null ? Dest.Luces : Dest.Otros;
    }

    private static void Mandar(Motor m)
    {
        var van = new Dictionary<IntPtr, (ElectricDevice D, bool Si)>();
        foreach (var x in m.Mandos)
        {
            if (x.A is not (Dest.Luces or Dest.Bombas or Dest.Aspersores or Dest.Reflectores or Dest.Otros))
                continue;
            var de = m.Por(x.De);
            if (de == null || !_g.TryGetValue(de.Red, out var g) || g._devices == null)
                continue;
            for (int i = 0; i < g._devices.Count; i++)
            {
                var d = g._devices[i];
                if (d == null || d.name.Contains(Obra.Marca) || Clase(d) != x.A)
                    continue;
                van[d.Pointer] = (d, x.Prender);
            }
        }
        foreach (var (p, v) in van)
        {
            if (!_toque.ContainsKey(p))
                _toque[p] = (v.D, v.D._isOn);
            if (v.D._isOn != v.Si)
            {
                v.D.ToggleState(v.Si);
                Cambiados++;
            }
        }
        foreach (var p in _toque.Keys.ToArray())
            if (!van.ContainsKey(p))
            {
                var x = _toque[p];
                _toque.Remove(p);
                if (x.D != null && x.D._isOn != x.Antes)
                    x.D.ToggleState(x.Antes);
            }     // al soltarlo vuelve a como estaba
    }

    internal static int Cambiados;

    // ---------- lo que se mide ----------
    private static float _proxVe;

    private static void Vigilar(Motor m)
    {
        float t = Time.unscaledTime;
        if (t < _proxVe)
            return;
        _proxVe = t + 1f;
        Vector3[] en = null;
        foreach (var a in m.L)
        {
            if (a.Tipo == Tipo.Taladro && a.Veta == 0 && t > _proxAlto)
            {
                try
                {
                    if (AppDomain.CurrentDomain.GetData("edwingg.vetas") is Func<float, float, float, int> f)
                        a.Veta = f(a.X, a.Y, a.Z);
                }
                catch { }
            }
            if (a.Tipo is not (Tipo.Sensor or Tipo.Bobina))
                continue;
            if (!a.Anda)
            {
                a.Enemigo = a.Jugador = false;
                continue;
            }
            en ??= Enemigos();
            var p = new Vector3(a.X, a.Y, a.Z);
            float r = a.Tipo == Tipo.Sensor ? VeSensor : VeBobina;
            a.Enemigo = en.Any(e => (e - p).sqrMagnitude < r * r);
            a.Jugador = Inge.Gente.Any(g => (g - p).sqrMagnitude < 36f);
            if (a.Tipo == Tipo.Bobina && a.Enemigo)
                Inge.Descarga(p + Vector3.up * 2.3f);
        }
        if (t > _proxAlto) _proxAlto = t + 5f;
    }

    internal static bool EsEnemigo(int t) =>
        t is >= 11 and <= 16 or >= 18 and <= 21 or 23 or >= 25 and <= 31 or >= 38 and <= 48 or >= 50 and <= 56 or 58 or 59;

    private static Vector3[] Enemigos()
    {
        var r = new List<Vector3>();
        try
        {
            var l = Sons.Ai.Vail.VailActorManager.GetActiveActors();
            if (l != null)
                for (int i = 0; i < l.Count; i++)
                {
                    var a = l[i];
                    if (a != null && EsEnemigo((int)a.TypeId) && !a.IsDead())
                        r.Add(a.Position());
                }
        }
        catch { }
        return r.ToArray();
    }

    internal static float Medir(Motor m, Aparato c, Var v, int item)
    {
        m.Redes.TryGetValue(c.Red, out var r);
        switch (v)
        {
            case Var.Bateria:
                return r == null || r.Cabe < .5f ? 100 : r.Carga / r.Cabe * 100;
            case Var.Genera:
                return r?.Da ?? 0;
            case Var.Gasta:
                return r?.Pide ?? 0;
            case Var.Hora:
                return Hora;
            case Var.Noche:
                return Hora is < 6 or >= 19 ? 1 : 0;
            case Var.Enemigo:
                return m.L.Any(a => a.Tipo == Tipo.Sensor && a.Red == c.Red && a.Enemigo) ? 1 : 0;
            case Var.Jugador:
                return m.L.Any(a => a.Tipo == Tipo.Sensor && a.Red == c.Red && a.Jugador) ? 1 : 0;
            case Var.Lluvia:
                {
                    var w = WeatherSystem.Instance;
                    return w != null && w.IsRaining ? 1 : 0;
                }
            case Var.Viento:
                return Viento * 100;
            case Var.Temperatura:
                try
                {
                    return Sons.Atmosphere.TemperatureManager.Instance._currentAmbientTemperature;
                }
                catch
                {
                    return 15;
                }
            case Var.Deposito:
                return Agua(new Vector3(c.X, c.Y, c.Z));
            default:
                {
                    int n = 0;
                    foreach (var a in m.L)
                        if (a.EsAlmacen && Cerca(a, c))
                        {
                            if (item == 0)
                                n += Motor.Suma(a.Entra);
                            else if (a.Entra.TryGetValue(item, out int k))
                                n += k;
                        }
                    return n;
                }
        }
    }

    internal static bool Oscuro => Hora is < 6.5f or >= 17.7f;
    internal static bool Cerca(Aparato a, Aparato c) =>
        a.Red == c.Red && c.Red != 0 || (a.X - c.X) * (a.X - c.X) + (a.Z - c.Z) * (a.Z - c.Z) < 900;

    internal static float Hora
    {
        get
        {
            try
            {
                var t = Sons.Environment.TimeOfDayHolder.GetTimeOfDay();
                return t.Hours + t.Minutes / 60f;
            }
            catch
            {
                return 12;
            }
        }
    }

    /// <summary>El agua de los depósitos y bidones del mod de agricultura a 40 metros. Sin ese mod, 100.</summary>
    private static bool _busco;
    private static Func<IEnumerable<(Vector3 P, float V)>> _agua;

    private static float Agua(Vector3 p)
    {
        if (!_busco)
        {
            _busco = true;
            try
            {
                var a = AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(x => x.GetName().Name == "Agricultura");
                if (a != null)
                {
                    const BindingFlags F = BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
                    var ap = a.GetType("Agricultura.Aparato");
                    var todos = ap.GetField("Todos", F);
                    var pp = ap.GetField("P", F);
                    var pa = a.GetType("Agricultura.Parcela");
                    MemberInfo ag = (MemberInfo)pa.GetField("Agua", F) ?? pa.GetProperty("Agua", F), gu = (MemberInfo)pa.GetProperty("Guarda", F) ?? pa.GetField("Guarda", F);
                    object V(MemberInfo i, object o) => i is FieldInfo f ? f.GetValue(o) : ((PropertyInfo)i).GetValue(o);
                    _agua = () =>
                    {
                        var l = new List<(Vector3, float)>();
                        foreach (var o in (System.Collections.IEnumerable)todos.GetValue(null))
                        {
                            var c = o as Component;
                            var d = pp.GetValue(o);
                            if (c != null && d != null && V(gu, d) is true)
                                l.Add((c.transform.position, Convert.ToSingle(V(ag, d))));
                        }
                        return l;
                    };
                }
            }
            catch (Exception ex)
            {
                RLog.Warning("[Inge] depósitos: " + ex.Message);
            }
        }
        if (_agua == null)
            return 100;
        float s = 0;
        int n = 0;
        try
        {
            foreach (var (q, v) in _agua()) if ((q - p).sqrMagnitude < 1600)
            {
                s += v;
                n++;
            }
        }
        catch (Exception ex)
        {
            RLog.Warning("[Inge] depósitos: " + ex.Message);
            _agua = null;
        }
        return n == 0 ? 100 : s / n * 100;
    }
}
