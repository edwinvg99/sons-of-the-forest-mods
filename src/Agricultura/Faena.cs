// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// Qué le toca hacer a Kelvin en el huerto: solo cuentas, sin nada del juego, para poder probarlo fuera de él.
using System;
using System.Collections.Generic;
using System.Globalization;
namespace Agricultura;

/// <summary>Lo que se le puede encargar.</summary>
public enum Tarea : byte { Todo = 0, Regar = 1, Cuidar = 2, Cosechar = 3, Sembrar = 4 }
/// <summary>Lo que hizo falta para terminar.</summary>
[Flags] public enum Falta : byte { Nada = 0, Agua = 1, Silo = 2, Semillas = 4, Camino = 8, Epoca = 16 }

/// <summary>Un encargo: qué hacer, alrededor de dónde, y si es una vez o hasta nueva orden. Lo lleva solo el anfitrión.</summary>
public sealed class Faena
{
    /// <summary>Hasta dónde trabaja alrededor de donde se le dio la orden, y cuántos frutos deja en el suelo si no hay silo.</summary>
    public const float Radio = 40f;
    public const int EnElSuelo = 40, Tareas = 5;
    private readonly Motor _m;
    private readonly Random _azar;
    public readonly Tarea Que;
    public readonly bool Siempre;
    public readonly float X, Y, Z;
    public int Regadas, Cuidadas, Frutos, Sembradas, Sueltos;
    public Falta Falta;
    /// <summary>¿Hay un río o un lago cerca de esa parcela?</summary>
    public Func<Parcela, bool> Rio = _ => false; /// <summary>Avisa que algo cambió, y que quedaron frutos en el suelo.</summary>
    public Action<Parcela> Cambio = _ => { };
    public Action<Parcela, byte, int> AlSuelo = (_, _, _) => { };
    private readonly Dictionary<ushort, double> _mano = new(), _fuera = new();

    public Faena(Motor m, Tarea que, bool siempre, float x, float y, float z, Random azar)
    {
        _m = m;
        Que = que;
        Siempre = siempre;
        X = x;
        Y = y;
        Z = z;
        _azar = azar;
    }

    public bool Hizo => Regadas + Cuidadas + Frutos + Sembradas > 0;

    private bool Toca(Tarea t) => Que == Tarea.Todo || Que == t;
    private static bool Pasa(Dictionary<ushort, double> d, ushort n, double hora) =>
        !d.TryGetValue(n, out double h) || hora >= h || hora < h - 100;

    /// <summary>¿De dónde saca el agua? De un bidón o depósito a menos de 16 m, o de un río cercano.</summary>
    private bool Agua(Parcela p, bool gasta)
    {
        if (!_m.ConDeposito)
            return true;
        var f = _m.Fuente(p);
        if (f != null && Motor.Quedan(f) > 0)
        {
            if (gasta)
            {
                _m.Tomar(f, 1);
                Cambio(f);
            }
            return true;
        }
        return Rio(p);
    }

    /// <summary>La semilla que conviene: del armario más cercano, de un cultivo que se dé en esta época y que no repita la familia; entre esas, la mejor variedad.</summary>
    private (Parcela De, byte Cultivo, ushort Genes)? Semilla(Parcela p, Clima c)
    {
        var s = _m.Donde(p, Clase.Semillero, q => q.Cosas.Length > 0);
        if (s == null)
        {
            Falta |= Falta.Semillas;
            return null;
        }
        double mejor = -1;
        (Parcela, byte, ushort)? r = null;
        int est = p.Bajo ? 0 : c.Estacion & 3;
        foreach (var (cu, g, n) in Motor.Lotes(s))
        {
            var f = Motor.De(cu);
            if (f == null || n == 0 || Motor.Epoca(f, est, g) < .4)
                continue;
            double v = Genes.Suma(g) + Math.Min(n, 99) / 100.0 + (Motor.SeRepite(p, cu) ? 0 : 100) + (_m.ConSuelo ? 30 * Motor.Acidez(f, p.Ph) : 0);
            if (v > mejor)
            {
                mejor = v;
                r = (s, cu, g);
            }
        }
        if (r == null) Falta |= Falta.Epoca;
        return r;
    }

    /// <summary>Lo primero que necesita esa parcela y que Kelvin sí puede hacer. Null es que nada.</summary>
    public Que? Necesita(Parcela p, double hora, Clima c)
    {
        if (!p.Lista || !Pasa(_fuera, p.Num, hora))
            return null;
        if (p.Muerta)
            return Que is Tarea.Todo or Tarea.Cuidar or Tarea.Sembrar ? Agricultura.Que.Limpiar : null;
        if (p.Madura && Toca(Tarea.Cosechar))
        {
            int tope = _m.Tope_(p);
            if (_m.Donde(p, Clase.Silo, q => Motor.Libre(q) >= tope) != null || Sueltos + tope <= EnElSuelo)
                return Agricultura.Que.Cosechar;
            Falta |= Falta.Silo;
        }
        if (p.Plaga == Plaga.Maleza && (Toca(Tarea.Cuidar) || Que == Tarea.Sembrar && p.Cultivo == 0))
            return Agricultura.Que.Desyerbar;
        if (p.Plaga is Plaga.Hongo or Plaga.Pulgon && Toca(Tarea.Cuidar) && Pasa(_mano, p.Num, hora))
            return Agricultura.Que.Tratar;
        if (Toca(Tarea.Regar)
            && _m.ConSed
            && p.Cultivo != 0
            && !p.Madura
            && p.Agua < (Siempre || Que == Tarea.Todo ? .5 : .75)
            && !(c.Llueve && !p.Bajo))
        {
            if (Agua(p, false))
                return Agricultura.Que.Regar;
            Falta |= Falta.Agua;
        }
        if (Toca(Tarea.Sembrar) && p.Cultivo == 0 && Semilla(p, c) != null) return Agricultura.Que.Sembrar;
        return null;
    }

    public bool EnZona(Parcela p)
    {
        float x = p.X - X, z = p.Z - Z;
        return p.Tipo == Clase.Bancal && x * x + z * z <= Radio * Radio && MathF.Abs(p.Y - Y) < 12f;
    }

    /// <summary>La parcela con trabajo más cercana a ese punto.</summary>
    public Parcela Siguiente(float x, float z, double hora, Clima c)
    {
        Falta &= Falta.Camino;
        Parcela r = null;
        float mejor = float.MaxValue;
        foreach (var p in _m.Parcelas)
        {
            if (!EnZona(p))
                continue;
            float a = p.X - x, b = p.Z - z, d = a * a + b * b;
            if (Necesita(p, hora, c) != null && d < mejor)
            {
                mejor = d;
                r = p;
            }
        }
        return r;
    }

    /// <summary>No pudo llegar: la deja para más tarde.</summary>
    public void Saltar(Parcela p, double hora)
    {
        _fuera[p.Num] = hora + 3;
        Falta |= Falta.Camino;
    }

    /// <summary>Hace lo primero que necesita esa parcela. Dice qué fue.</summary>
    public Que? Hacer(Parcela p, double hora, Clima c)
    {
        _m.Crecer(p, hora, c);
        var q = Necesita(p, hora, c);
        switch (q)
        {
            case Agricultura.Que.Limpiar:
                _m.Limpiar(p);
                Cuidadas++;
                break;
            case Agricultura.Que.Desyerbar:
                _m.Desyerbar(p);
                Cuidadas++;
                break;
            case Agricultura.Que.Tratar:
                _m.AMano(p);
                _mano[p.Num] = hora + 1.5;
                Cuidadas++;
                break;
            case Agricultura.Que.Regar:
                Agua(p, true);
                p.Agua = Math.Max(p.Agua, .9);
                Regadas++;
                break;     // sin encharcar
            case Agricultura.Que.Cosechar:
                {
                    int tope = _m.Tope_(p);
                    byte cu = p.Cultivo;
                    var silo = _m.Donde(p, Clase.Silo, x => Motor.Libre(x) >= tope);
                    var (n, sem, g) = _m.Cosechar(p, _azar);
                    _m.Libro.Anotar(cu, n, hora, false);
                    Frutos += n;
                    if (silo != null)
                    {
                        _m.Meter(silo, cu, n);
                        Cambio(silo);
                    }
                    else
                    {
                        Sueltos += n;
                        AlSuelo(p, cu, n);
                    }
                    int cabe = sem;
                    var arm = _m.Donde(p, Clase.Semillero, null);
                    if (arm != null)
                    {
                        sem -= _m.Meter(arm, cu, sem, g);
                        if (sem < cabe)
                            Cambio(arm);
                    }
                    else
                        _m.Sembrar(p, cu, hora, g);
                    break;     // sin armario donde guardar la semilla, vuelve a sembrar lo mismo
                }
            case Agricultura.Que.Sembrar:
                {
                    var s = Semilla(p, c);
                    if (s is not { } l || !_m.Sembrar(p, l.Cultivo, hora, l.Genes))
                        return null;
                    _m.Retirar(l.De, l.Cultivo, 1, l.Genes);
                    Cambio(l.De);
                    Sembradas++;
                    break;
                }
            default: return null;
        }
        Cambio(p);
        return q;
    }

    // ---------- guardado: "tarea|siempre|x|y|z" ----------
    public string Guardar() =>
        string.Create(CultureInfo.InvariantCulture, $"{(int)Que}|{(Siempre ? 1 : 0)}|{X:F1}|{Y:F1}|{Z:F1}");

    public static Faena Leer(Motor m, string s, Random azar)
    {
        var a = (s ?? "").Split('|');
        if (a.Length != 5 || !byte.TryParse(a[0], out byte q) || q >= Tareas)
            return null;
        var f = new float[3];
        for (int i = 0; i < 3; i++)
            if (!float.TryParse(a[i + 2], NumberStyles.Float, CultureInfo.InvariantCulture, out f[i])
            || !(MathF.Abs(f[i]) < 20000))
                return null;
        return new Faena(m, (Tarea)q, a[1] == "1", f[0], f[1], f[2], azar);
    }
}
