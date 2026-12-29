// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// Las reglas del clima extremo, sin nada del juego: qué viene, cuándo, qué tan fuerte y cuánto de cada cosa hay en cada momento.
using System;
using System.Collections.Generic;
using System.IO;
namespace ClimaExtremo;

public enum Fenomeno : byte { Nada, Tormenta, Huracan, Inundacion, Sequia, Ventisca, Niebla, Vendaval }
public enum Fase : byte { Lejos, Empieza, Fuerte, Ojo, Termina, Paso }
/// <summary>Cuánto hay de cada cosa. Todo va de 0 a 1, menos el mar, que va en metros, la visibilidad y los rayos por hora del juego.</summary>
public struct Aire
{
    public float Viento, Nube, Nieve, Calor, Frio, Mar, Lago, Ver, Rayos;
    public byte Lluvia;
    public bool Seco;
    public const float VeLejos = 3000f;
}
public sealed class Evento
{
    public ushort Num;
    public Fenomeno Tipo;
    public byte Fuerza;
    public double Inicio;
    public float Dura;
    public double Fin =>
    Inicio + Dura;

    public Fase Va(double h)
    {
        if (h < Inicio)
            return Fase.Lejos;
        if (h >= Fin)
            return Fase.Paso;
        double q = (h - Inicio) / Dura;
        if (Tipo == Fenomeno.Huracan && q > Motor.Ojo0 && q < Motor.Ojo1)
            return Fase.Ojo;
        return q < Motor.Sube(Tipo) ? Fase.Empieza
        : q > 1 - Motor.Baja(Tipo) ? Fase.Termina
        : Fase.Fuerte;
    }

    public void Escribir(BinaryWriter w)
    {
        w.Write(Num);
        w.Write((byte)Tipo);
        w.Write(Fuerza);
        w.Write(Inicio);
        w.Write(Dura);
    }

    public static Evento Leer(BinaryReader r)
    {
        var e = new Evento { Num = r.ReadUInt16(), Tipo = (Fenomeno)r.ReadByte(), Fuerza = r.ReadByte(), Inicio = r.ReadDouble(), Dura = r.ReadSingle() };
        if (e.Tipo == 0
        || (byte)e.Tipo > Motor.Tipos
        || e.Fuerza is 0 or > 3
        || double.IsNaN(e.Inicio)
        || !(e.Dura > 0 && e.Dura < 1000))
            throw new InvalidDataException();
        return e;
    }
}
public sealed class Motor
{
    public const int Tipos = 7, Cuantos = 3;
    public const double Ojo0 = .44, Ojo1 = .56;
    public const byte Version = 1;
    public readonly List<Evento> Plan = new();
    public readonly ushort[] Vividos = new ushort[Tipos + 1];
    private ushort _num;
    private Fenomeno _ultimo;
    private readonly Random _az;
    /// <summary>Lo que se avisa: cuál y qué pasó con él.</summary>
    public Action<Evento, Fase> Cambia;
    public Action Cambio;
    private ushort _numFase;
    private Fase _fase;
    /// <summary>Horas entre el comienzo de uno y el del siguiente, y cuáles se permiten.</summary>
    public float CalmaMin = 48, CalmaMax = 72, Largura = 1;
    public readonly bool[] Permite = { false, true, true, true, true, true, true, true };
    public bool Pausa;
    public Motor(Random az) { _az = az; }
    //                                                 primavera verano otoño invierno
    private static readonly byte[][] Peso = { new byte[4], new byte[] { 3, 3, 3, 0 }, new byte[] { 1, 3, 3, 0 }, new byte[] { 3, 2, 2, 0 }, new byte[] { 1, 2, 0, 0 }, new byte[] { 0, 0, 1, 5 }, new byte[] { 2, 0, 3, 2 }, new byte[] { 2, 2, 3, 3 } };
    private static readonly (float Min, float Max)[] Largo = { (0, 0), (3, 5), (5, 7), (7, 10), (18, 28), (5, 8), (3, 5), (3, 5) };
    public static double Sube(Fenomeno f) =>
        f switch { Fenomeno.Inundacion => .35, Fenomeno.Sequia => .15, Fenomeno.Niebla => .25, _ => .2 };
    public static double Baja(Fenomeno f) =>
        f switch { Fenomeno.Inundacion => .35, Fenomeno.Sequia => .1, Fenomeno.Niebla => .25, _ => .2 };

    // ---------- el calendario ----------
    public void Vaciar()
    {
        Plan.Clear();
        Array.Clear(Vividos);
        _num = 0;
        _ultimo = 0;
        _numFase = 0;
        _fase = 0;
    }

    public Evento Actual(double h)
    {
        foreach (var e in Plan) if (h >= e.Inicio && h < e.Fin) return e;
        return null;
    }

    public Evento Proximo(double h)
    {
        foreach (var e in Plan) if (h < e.Inicio) return e;
        return null;
    }

    private Fenomeno Escoger(int estacion)
    {
        int total = 0;
        for (int i = 1; i <= Tipos; i++)
            if (Permite[i] && (Fenomeno)i != _ultimo)
                total += Peso[i][estacion & 3];
        if (total == 0)
        {
            for (int i = 1; i <= Tipos; i++)
                if (Permite[i] && Peso[i][estacion & 3] > 0)
                    return (Fenomeno)i;
            return 0;
        }
        int n = _az.Next(total);
        for (int i = 1; i <= Tipos; i++)
            if (Permite[i] && (Fenomeno)i != _ultimo)
            {
                n -= Peso[i][estacion & 3];
                if (n < 0)
                    return (Fenomeno)i;
            }
        return 0;
    }

    private Evento Nuevo(Fenomeno f, int fuerza, double inicio)
    {
        var (a, b) = Largo[(int)f];
        if (++_num == 0)
            _num = 1;
        return new Evento { Num = _num, Tipo = f, Fuerza = (byte)Math.Clamp(fuerza, 1, 3), Inicio = inicio, Dura = (float)(a + _az.NextDouble() * (b - a)) * Largura };
    }

    /// <summary>Con planes viejos o si cambian los ajustes: nada dura más de la cuenta ni deja un hueco más largo que el permitido.</summary>
    public bool Ajustar(double h, bool actual = false)
    {
        bool toco = false;
        for (int i = 0; i < Plan.Count; i++)
        {
            var e = Plan[i];
            var (a, b) = Largo[(int)e.Tipo];
            float lo = a * Largura, hi = b * Largura;
            if ((actual || e.Inicio > h) && e.Dura > hi + .01f)
            {
                e.Dura = hi;
                toco = true;
            }
            else if (e.Inicio > h && e.Dura < lo - .01f)
            {
                e.Dura = lo;
                toco = true;
            }
            if (e.Inicio < h + 3.5)
                continue;
            double tope = i == 0 ? h + CalmaMax
            : Plan[i - 1].Tipo == Fenomeno.Sequia ? Math.Max(Plan[i - 1].Fin + 12, h + 4)
            : Math.Max(Math.Max(Plan[i - 1].Inicio + CalmaMax, Plan[i - 1].Fin + 6), h + 4);
            if (e.Inicio > tope + .01)
            {
                e.Inicio = tope - _az.NextDouble() * (i == 0 ? CalmaMax - CalmaMin : 0);
                toco = true;
            }
        }
        for (int i = 1; i < Plan.Count; i++)
            if (Plan[i].Inicio < Plan[i - 1].Fin + 4)
            {
                Plan[i].Inicio = Plan[i - 1].Fin + 4;
                toco = true;
            }
        return toco;
    }

    private double Cuando(double h)
    {
        double r = _az.NextDouble(), hueco = CalmaMin + r * Math.Max(0, CalmaMax - CalmaMin);
        if (Plan.Count == 0)
            return h + CalmaMin * .4 + r * Math.Max(1, CalmaMax - CalmaMin * .4);
        var u = Plan[^1];
        return Math.Max(h + 2, u.Tipo == Fenomeno.Sequia ? u.Fin + 5 + r * 6 : Math.Max(u.Inicio + hueco, u.Fin + 6));
    }

    /// <summary>Lo que va pasando. La estación dice qué puede venir después; si cambia, lo que todavía no se ha anunciado se vuelve a escoger.</summary>
    public void Paso(double h, int estacion)
    {
        bool toco = false;
        for (int i = Plan.Count - 1; i >= 0; i--)
        {
            var e = Plan[i];
            if (h >= e.Fin)
            {
                Vividos[(int)e.Tipo]++;
                if (_numFase == e.Num)
                {
                    Cambia?.Invoke(e, Fase.Paso);
                    _numFase = 0;
                    _fase = 0;
                }
                Plan.RemoveAt(i);
                toco = true;
            }
        }
        if (Pausa)
        {
            if (Plan.Count > 0)
            {
                var va = Actual(h);
                foreach (var e in Plan)
                    if (e != va)
                        e.Inicio = Math.Max(e.Inicio, h + 6);
                toco |= Plan.RemoveAll(e => e != va && e.Inicio <= h + 6.0001) > 0;
            }
        }
        else
        {
            for (int i = Plan.Count - 1; i >= 0; i--)
            {
                var e = Plan[i];
                if (e.Inicio > h + 12 && (!Permite[(int)e.Tipo] || Peso[(int)e.Tipo][estacion & 3] == 0)
                || e.Inicio > h && !Permite[(int)e.Tipo]
                || e.Inicio > h + 1000)
                {
                    Plan.RemoveAt(i);
                    toco = true;
                }
            }
            while (Plan.Count < Cuantos)
            {
                if (Plan.Count > 0)
                    _ultimo = Plan[^1].Tipo;
                var f = Escoger(estacion);
                if (f == 0)
                    break;
                double a = _az.NextDouble();
                Plan.Add(Nuevo(f, a < .45 ? 1 : a < .83 ? 2 : 3, Cuando(h)));
                _ultimo = f;
                toco = true;
            }
            toco |= Ajustar(h);
        }
        var x = Actual(h);
        if (x != null)
        {
            var v = x.Va(h);
            if (x.Num != _numFase || v != _fase)
            {
                bool nuevo = x.Num != _numFase;
                _numFase = x.Num;
                _fase = v;
                if (nuevo && v != Fase.Empieza)
                    Cambia?.Invoke(x, Fase.Empieza);
                Cambia?.Invoke(x, v);
            }
        }
        if (toco) Cambio?.Invoke();
    }

    /// <summary>Empieza ya. Lo que estuviera pasando se corta y lo demás se corre.</summary>
    public Evento Lanzar(Fenomeno f, int fuerza, double h, float dura = 0)
    {
        if (f == 0)
            return null;
        var va = Actual(h);
        if (va != null)
        {
            Plan.Remove(va);
            Cambia?.Invoke(va, Fase.Paso);
            _numFase = 0;
            _fase = 0;
        }
        var e = Nuevo(f, fuerza, h);
        if (dura > 0)
            e.Dura = dura;
        double corre = 0;
        foreach (var p in Plan)
            if (p.Inicio < e.Fin + 6)
                corre = Math.Max(corre, e.Fin + 6 - p.Inicio);
        foreach (var p in Plan)
            p.Inicio += corre;
        Plan.Insert(0, e);
        while (Plan.Count > Cuantos)
            Plan.RemoveAt(Plan.Count - 1);
        Cambio?.Invoke();
        return e;
    }

    public bool Cortar(double h)
    {
        var va = Actual(h);
        if (va == null)
            return false;
        Plan.Remove(va);
        Cambia?.Invoke(va, Fase.Paso);
        _numFase = 0;
        _fase = 0;
        Cambio?.Invoke();
        return true;
    }

    // ---------- cuánto hay de cada cosa ----------
    private static float Suave(double x)
    {
        x = Math.Clamp(x, 0, 1);
        return (float)(x * x * (3 - 2 * x));
    }

    /// <summary>De 0 a 1: sube, se queda y baja.</summary>
    public static float Curva(Evento e, double h)
    {
        if (e == null || h < e.Inicio || h >= e.Fin)
            return 0;
        double q = (h - e.Inicio) / e.Dura;
        return Math.Min(Suave(q / Sube(e.Tipo)), Suave((1 - q) / Baja(e.Tipo)));
    }

    public static float Calma(Evento e, double h)
    {
        if (e == null || e.Tipo != Fenomeno.Huracan)
            return 0;
        double q = (h - e.Inicio) / e.Dura;
        return Math.Min(Suave((q - Ojo0 + .04) / .06), Suave((Ojo1 + .04 - q) / .06));
    }

    private static float Entre(float a, float b, float k) => a + (b - a) * k;

    public static Aire Medir(Evento e, double h)
    {
        var a = new Aire { Ver = Aire.VeLejos };
        float n = Curva(e, h);
        if (n <= 0)
            return a;
        float f = e.Fuerza / 3f;   // .33 .67 1
        float Ve(float m) => (float)Math.Exp(Entre((float)Math.Log(Aire.VeLejos), (float)Math.Log(m), n));     // de lejos a cerca, parejo a la vista
        byte Cae(int m) => (byte)(n < .12f ? 0 : Math.Clamp((int)Math.Ceiling(m * n), 1, 3));
        switch (e.Tipo)
        {
            case Fenomeno.Tormenta:
                a.Viento = n * (.35f + .25f * f);
                a.Nube = Math.Min(1, n * 1.6f);
                a.Lluvia = Cae(1 + e.Fuerza);
                a.Rayos = n < .3f ? 0 : n * (14 + 26 * f);
                a.Ver = Ve(420);
                break;
            case Fenomeno.Huracan:
                {
                    float c = Calma(e, h), q = n * (1 - .88f * c);
                    a.Viento = q * (.8f + .4f * f);
                    a.Nube = Math.Min(1, n * 2f) * (1 - .8f * c);
                    a.Lluvia = c > .5f ? (byte)0 : Cae(3);
                    a.Rayos = q < .5f ? 0 : 6 * q;
                    a.Mar = n * (.6f + 1.2f * f);
                    a.Lago = n * (.15f + .25f * f);
                    a.Ver = Entre(Ve(160 - 60 * f), 900, c);
                    a.Frio = .2f * q;
                    break;
                }
            case Fenomeno.Inundacion:
                a.Nube = Math.Min(1, n * 2f);
                a.Lluvia = Cae(2 + e.Fuerza / 2);
                a.Mar = n * (.6f + 2.9f * f);
                a.Lago = n * (.4f + .6f * f);
                a.Viento = .25f * n;
                a.Ver = Ve(500);
                break;
            case Fenomeno.Sequia:
                a.Seco = true;
                a.Calor = n * (.4f + .6f * f);
                a.Ver = Ve(1100 - 350 * f);
                a.Viento = .12f * n;
                break;
            case Fenomeno.Ventisca:
                a.Nieve = n;
                a.Lluvia = Cae(3);
                a.Nube = Math.Min(1, n * 1.6f);
                a.Viento = n * (.45f + .4f * f);
                a.Frio = n * (.5f + .5f * f);
                a.Ver = Ve(70 - 48 * f);
                break;
            case Fenomeno.Niebla:
                a.Ver = Ve(34 - 22 * f);
                a.Nube = .5f * n;
                a.Frio = .15f * n;
                break;
            case Fenomeno.Vendaval:
                a.Viento = n * (.65f + .35f * f);
                a.Nube = .6f * n;
                a.Ver = Ve(1500);
                break;
        }
        return a;
    }

    // ---------- guardar y compartir ----------
    public void Escribir(BinaryWriter w)
    {
        w.Write(Version);
        w.Write(_num);
        w.Write((byte)_ultimo);
        w.Write((byte)Plan.Count);
        foreach (var e in Plan)
            e.Escribir(w);
        for (int i = 1; i <= Tipos; i++)
            w.Write(Vividos[i]);
    }

    public byte[] Bytes()
    {
        var m = new MemoryStream();
        var w = new BinaryWriter(m);
        Escribir(w);
        return m.ToArray();
    }

    /// <summary>Si no se entiende, todo queda como estaba.</summary>
    public bool Leer(byte[] b)
    {
        try
        {
            var r = new BinaryReader(new MemoryStream(b));
            if (r.ReadByte() != Version)
                return false;
            ushort n = r.ReadUInt16();
            byte u = r.ReadByte();
            int c = r.ReadByte();
            if (c > 16 || u > Tipos)
                return false;
            var l = new List<Evento>();
            for (; c > 0; c--)
                l.Add(Evento.Leer(r));
            var v = new ushort[Tipos + 1];
            for (int i = 1; i <= Tipos; i++)
                v[i] = r.ReadUInt16();
            _num = n;
            _ultimo = (Fenomeno)u;
            Plan.Clear();
            Plan.AddRange(l);
            Array.Copy(v, Vividos, v.Length);
            return true;
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException) { return false; }
    }
}
/// <summary>Dónde cae un rayo: lo alto lo llama, y un pararrayos cercano lo recibe por todos.</summary>
public static class Rayo
{
    public const float Cuida = 45f;

    /// <summary>El pararrayos que lo recibe, o -1.</summary>
    public static int Pararrayos(float x, float z, IReadOnlyList<(float X, float Z)> l)
    {
        int k = -1;
        float m = Cuida * Cuida;
        for (int i = 0; i < l.Count; i++)
        {
            float a = l[i].X - x, b = l[i].Z - z, d = a * a + b * b;
            if (d < m)
            {
                m = d;
                k = i;
            }
        }
        return k;
    }

    /// <summary>Lo que duele según la distancia, bajo techo o al aire.</summary>
    public static float Dano(float d, bool techo) => d > 6 || techo ? 0 : d < 1.5f ? 70 : 70 * (1 - (d - 1.5f) / 4.5f);
    public static double Tarda(float d) => Math.Min(9, d / 340.0);
}
