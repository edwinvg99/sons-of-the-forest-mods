// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// Las reglas de la noche roja, sin nada del juego para poder probarlas fuera de él: cuándo toca, las oleadas, las tumbas malditas, los jefes, el botín y los encantamientos.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
namespace NocheRoja;

public enum Jefe : byte { Nadie, Ponzona, Relampago, Llamadora, Brasa, Devorador }
public enum Encanto : byte { Nada, Veneno, Rayo, Segador, Fuego, Sangre, /* solo en flechas: */ Explosion, Hielo }
/// <summary>Espera: la tregua antes de una oleada. Pelea: hay enemigos por salir o vivos.</summary>
public enum Paso : byte { Espera = 1, Pelea }
public enum Suceso : byte { Aviso = 1, Atardecer, Empieza, Oleada, SaleJefe, CaeJefe, Ganada, Amanecio, Aplazada, TumbaAbre, TumbaGanada, TumbaPierde }
public enum Pide : byte { Profanar = 1, Llamar, Golpe, Viste, Explota }
public enum Estado : byte { Dormida, Peleando, Vacia }

public sealed class Tumba
{
    public ushort Num;
    public float X, Z;
    public byte Calaveras, Estilo;
    public Estado Estado;
    public double Vuelve;

    internal void Escribir(BinaryWriter w)
    {
        w.Write(Num);
        w.Write(X);
        w.Write(Z);
        w.Write(Calaveras);
        w.Write(Estilo);
        w.Write((byte)Estado);
        w.Write(Vuelve);
    }

    internal static Tumba Leer(BinaryReader r) =>
        new() { Num = r.ReadUInt16(), X = r.ReadSingle(), Z = r.ReadSingle(), Calaveras = r.ReadByte(), Estilo = r.ReadByte(), Estado = (Estado)r.ReadByte(), Vuelve = r.ReadDouble() };
}
/// <summary>Una pelea: la de la noche (Tumba = 0) o la de una tumba.</summary>
public sealed class Batalla
{
    public ushort Num, Tumba;
    public float X, Z;
    public byte Oleada, Oleadas, Nivel;
    public Jefe Jefe;
    public Paso Paso = Paso.Espera;
    public float Reloj;
    public byte Vivos;
    public bool JefeFuera;
    public float Solos;
    /// <summary>Los que faltan por salir en esta oleada. Solo lo sabe quien aloja.</summary>
    public readonly Queue<byte> Faltan = new(); /// <summary>De dónde salen.</summary>
    public readonly List<(float X, float Z)> Fosas = new();
    public bool EsNoche =>
    Tumba == 0;
    public bool Ultima =>
    Oleada >= Oleadas;
    public int Quedan =>
    Vivos + PorSalir; /// <summary>Los que faltan, según contó quien aloja.</summary>
    public byte Pendientes;
    public int PorSalir => Math.Max(Faltan.Count, (int)Pendientes);

    internal void Escribir(BinaryWriter w)
    {
        w.Write(Num);
        w.Write(Tumba);
        w.Write(X);
        w.Write(Z);
        w.Write(Oleada);
        w.Write(Oleadas);
        w.Write(Nivel);
        w.Write((byte)Jefe);
        w.Write((byte)Paso);
        w.Write(Reloj);
        w.Write(Vivos);
        w.Write((byte)Math.Min(255, PorSalir));
        w.Write(JefeFuera);
        w.Write((byte)Fosas.Count);
        foreach (var f in Fosas)
        {
            w.Write(f.X);
            w.Write(f.Z);
        }
    }

    internal static Batalla Leer(BinaryReader r)
    {
        var b = new Batalla { Num = r.ReadUInt16(), Tumba = r.ReadUInt16(), X = r.ReadSingle(), Z = r.ReadSingle(), Oleada = r.ReadByte(), Oleadas = r.ReadByte(), Nivel = r.ReadByte(), Jefe = (Jefe)r.ReadByte(), Paso = (Paso)r.ReadByte(), Reloj = r.ReadSingle(), Vivos = r.ReadByte(), Pendientes = r.ReadByte(), JefeFuera = r.ReadBoolean() };
        for (int n = r.ReadByte(); n > 0; n--)
            b.Fosas.Add((r.ReadSingle(), r.ReadSingle()));
        return b;
    }
}
/// <summary>Lo que queda al ganar: cada jugador lo abre una vez y saca lo suyo.</summary>
public sealed class Cofre
{
    public ushort Num;
    public float X, Z; /// <summary>0 es el de la noche roja; 1 a 3, las calaveras de la tumba.</summary>
    public byte Clase, Nivel;
    public Jefe Jefe;
    public double Vence; /// <summary>La altura exacta donde quedó, casi siempre un piso construido. Sin número, se busca el suelo libre más cercano.</summary>
    public float Y = float.NaN;

    internal void Escribir(BinaryWriter w)
    {
        w.Write(Num);
        w.Write(X);
        w.Write(Z);
        w.Write(Clase);
        w.Write(Nivel);
        w.Write((byte)Jefe);
        w.Write(Vence);
    }

    internal static Cofre Leer(BinaryReader r) =>
        new() { Num = r.ReadUInt16(), X = r.ReadSingle(), Z = r.ReadSingle(), Clase = r.ReadByte(), Nivel = r.ReadByte(), Jefe = (Jefe)r.ReadByte(), Vence = r.ReadDouble() };
}
public struct Cosita
{
    public ushort Id;
    public ushort N;

    public Cosita(int id, int n)
    {
        Id = (ushort)id;
        N = (ushort)n;
    }
}

/// <summary>Lo que el juego le da a las reglas.</summary>
public interface IMundo
{
    /// <summary>Horas de juego desde el primer día.</summary>
    double Hora(); /// <summary>Dónde está cada jugador vivo y al aire libre.</summary>
    IReadOnlyList<(float X, float Z)> Jugadores();
    int Cuantos();
    (float X, float Z)? Altar(float x, float z, float radio); /// <summary>¿Hay suelo firme, sin agua ni construcciones?</summary>
    bool Sirve(float x, float z, float libre);
    bool Item(int id); /// <summary>Un hueco para el cofre al lado de quien esté parado ahí, aunque sea sobre una plataforma. Null si no hay.</summary>
    (float X, float Y, float Z)? Junto(float x, float z) => null;
}

public sealed class Motor
{
    public const int Version = 1, MaxBatallas = 3, NivelMax = 3;
    public const double Empieza = 20.5, Acaba = 5.5, Avisa_ = 7, Atarde = 18.5;
    private readonly IMundo _m;
    private readonly Random _az;
    // ---------- ajustes de quien aloja ----------
    public bool ConNoches = true, ConTumbas = true;
    public int Cada = 5, CuantasTumbas = 12, DiasTumba = 6;
    public float Dificultad = 1f;
    // ---------- estado ----------
    /// <summary>Noches rojas aguantadas.</summary>
    public int Nivel, Perdidas, Saqueadas, Jefes; /// <summary>El día (contado desde cero) en cuya noche toca.</summary>
    public int Proxima = -1;
    private byte _dicho;
    public readonly List<Batalla> Batallas = new();
    public readonly List<Tumba> Tumbas = new();
    public readonly List<Cofre> Cofres = new();
    private ushort _num;
    private Jefe _ultimo;
    public Action<Suceso, Batalla, int> Avisa;
    public Action Cambio; /// <summary>La pelea terminó: hay que quitar lo que quede de ella.</summary>
    public Action<Batalla, bool> Termina;

    public Motor(IMundo m, Random az)
    {
        _m = m;
        _az = az;
    }

    public void Vaciar()
    {
        Nivel = Perdidas = Saqueadas = Jefes = 0;
        Proxima = -1;
        _dicho = 0;
        _num = 0;
        _ultimo = 0;
        Batallas.Clear();
        Tumbas.Clear();
        Cofres.Clear();
    }

    private ushort Num()
    {
        if (++_num == 0) _num = 1;
        return _num;
    }

    public Batalla Noche =>
        Batallas.Find(b => b.EsNoche);

    public static bool DeNoche(double h)
    {
        h %= 24;
        return h >= Empieza || h < Acaba;
    }

    // ---------- los enemigos ----------
    // de menos a más: los del mundo abierto, los pintados y los pesados, y los de las cuevas
    public static readonly byte[][] Gente = { new byte[] { 28, 29, 13, 14, 15 }, new byte[] { 12, 25, 26, 27, 43 }, new byte[] { 41, 30, 53, 52, 54 }, new byte[] { 18, 19, 11, 38 } };

    /// <summary>Los que salen en una oleada. «fuerza» junta las noches aguantadas o las calaveras; con más jugadores salen más.</summary>
    public static List<byte> Oleada(int fuerza, int oleada, int jugadores, float dif, Random az)
    {
        double n = (2.4 + oleada * 1.1 + fuerza * .75) * (1 + .45 * (Math.Max(1, jugadores) - 1)) * dif;
        int c = Math.Clamp((int)Math.Round(n), 2, 28);
        var l = new List<byte>();
        double sube = fuerza * .16 + oleada * .10;
        for (int i = 0; i < c; i++)
        {
            double r = az.NextDouble();
            int g = r < sube * .22 - .10 ? 3 : r < sube * .45 - .05 ? 2 : r < .25 + sube * .8 ? 1 : 0;
            var q = Gente[g];
            l.Add(q[az.Next(q.Length)]);
        }
        return l;
    }

    /// <summary>Quién encarna a cada jefe.</summary>
    public static byte Cuerpo(Jefe j) =>
        j switch { Jefe.Ponzona => 11, Jefe.Relampago => 12, Jefe.Llamadora => 27, Jefe.Brasa => 30, Jefe.Devorador => 38, _ => 28 };
    public static float VidaJefe(int fuerza, int jugadores, float dif) =>
        (3.0f + .55f * fuerza) * (1 + .6f * (Math.Max(1, jugadores) - 1)) * (.6f + .4f * dif);

    private Jefe OtroJefe()
    {
        Jefe j;
        do j = (Jefe)_az.Next(1, 6); while (j == _ultimo);
        return _ultimo = j;
    }

    // ---------- el paso ----------
    /// <summary>Una vez por segundo, solo quien aloja. «vivos» dice cuántos enemigos siguen en pie de cada pelea.</summary>
    public void Turno(float dt, Func<Batalla, int> vivos)
    {
        double h = _m.Hora();
        int dia = (int)Math.Floor(h / 24);
        double hoy = h - dia * 24;
        Calendario(dia, hoy);
        foreach (var b in Batallas.ToArray())
            Pelear(b, dt, vivos(b));
        Poblar(h);
        if (Cofres.RemoveAll(c => h > c.Vence) > 0)
            Cambio?.Invoke();
    }

    private void Calendario(int dia, double hoy)
    {
        if (!ConNoches)
        {
            if (Proxima != -1)
            {
                Proxima = -1;
                _dicho = 0;
                Cambio?.Invoke();
            }
            return;
        }
        if (Proxima < 0 || Proxima > dia + Math.Max(Cada, 1))
        {
            Proxima = dia + Math.Max(1, Cada - (Nivel == 0 && Perdidas == 0 ? 2 : 0));
            _dicho = 0;
            Cambio?.Invoke();
        }
        // si se durmió o se saltó el tiempo y ya pasó de largo, queda para la noche siguiente
        if (Noche == null && (dia > Proxima + 1 || dia == Proxima + 1 && hoy >= Acaba))
        {
            Proxima = dia + (hoy >= Acaba ? 0 : -1);
            _dicho = 0;
            Cambio?.Invoke();
        }
        if (Noche != null)
            return;
        bool es = dia == Proxima;
        if (es && _dicho < 1 && hoy >= Avisa_ && hoy < Atarde)
        {
            _dicho = 1;
            Avisa?.Invoke(Suceso.Aviso, null, Nivel + 1);
            Cambio?.Invoke();
        }
        if (es && _dicho < 2 && hoy >= Atarde && hoy < Empieza)
        {
            _dicho = 2;
            Avisa?.Invoke(Suceso.Atardecer, null, Nivel + 1);
            Cambio?.Invoke();
        }
        if (es && hoy >= Empieza || dia == Proxima + 1 && hoy < Acaba - 1.5) Empezar();
    }

    private double _otra;

    /// <summary>Donde esté más gente junta; o el altar, si alguien anda cerca.</summary>
    private bool Empezar()
    {
        double h = _m.Hora();
        if (h < _otra)
            return false;
        _otra = h + .1;
        var g = _m.Jugadores();
        if (g.Count == 0)
            return false;
        (float X, float Z) c = g[0];
        int mejor = -1;
        foreach (var p in g)
        {
            int n = g.Count(q => Lejos(p.X, p.Z, q.X, q.Z) < 90);
            if (n > mejor)
            {
                mejor = n;
                c = p;
            }
        }
        var al = _m.Altar(c.X, c.Z, 120);
        if (al != null)
            c = al.Value;
        var b = new Batalla { Num = Num(), X = c.X, Z = c.Z, Nivel = (byte)Math.Min(200, Nivel), Oleadas = (byte)Math.Min(6, 3 + Nivel / 2), Jefe = OtroJefe(), Reloj = 20 };
        Fosas(b, Math.Min(10, 6 + Nivel / 2), 24, 40);
        if (b.Fosas.Count < 2)
            return false;
        Batallas.Add(b);
        Cofres.RemoveAll(x => x.Clase == 0);
        Avisa?.Invoke(Suceso.Empieza, b, Nivel + 1);
        Cambio?.Invoke();
        return true;
    }

    private void Fosas(Batalla b, int n, float de, float a)
    {
        for (int i = 0; i < 240 && b.Fosas.Count < n; i++)
        {
            double an = _az.NextDouble() * 6.283, r = de + (a - de) * _az.NextDouble() + i * .06;
            float x = b.X + (float)(Math.Cos(an) * r), z = b.Z + (float)(Math.Sin(an) * r);
            if (b.Fosas.Any(f => Lejos(f.X, f.Z, x, z) < 7) || !_m.Sirve(x, z, 3f))
                continue;
            b.Fosas.Add((x, z));
        }
    }

    public static double Lejos(float x, float z, float a, float b) => Math.Sqrt((x - a) * (x - a) + (z - b) * (z - b));

    private void Pelear(Batalla b, float dt, int vivos)
    {
        if (!Batallas.Contains(b))
            return;
        if (b.EsNoche && !DeNoche(_m.Hora()))
        {
            Perdidas++;
            Cerrar(b, false);
            Avisa?.Invoke(Suceso.Amanecio, b, 0);
            return;
        }
        bool cambia = b.Vivos != Math.Min(255, vivos);
        b.Vivos = (byte)Math.Min(255, vivos);
        bool hay = _m.Jugadores().Any(p => Lejos(p.X, p.Z, b.X, b.Z) < (b.EsNoche ? 160 : 70));
        b.Solos = hay ? 0 : b.Solos + dt;
        if (!b.EsNoche && b.Solos > 25)
        {
            var t = Tumbas.Find(x => x.Num == b.Tumba);
            if (t != null)
                t.Estado = Estado.Dormida;
            Cerrar(b, false);
            Avisa?.Invoke(Suceso.TumbaPierde, b, 0);
            return;
        }
        if (b.EsNoche && b.Solos > 40 && b.Paso == Paso.Espera)
        {
            var g = _m.Jugadores();
            if (g.Count > 0)
            {
                b.X = g[0].X;
                b.Z = g[0].Z;
                b.Fosas.Clear();
                Fosas(b, Math.Min(10, 6 + Nivel / 2), 24, 40);
                b.Solos = 0;
                b.Reloj = 12;
                cambia = true;
            }
        }   // se fueron lejos: los alcanza donde estén
        if (b.Paso == Paso.Espera)
        {
            b.Reloj -= dt;
            if (b.Reloj > 0)
            {
                if (cambia)
                    Cambio?.Invoke();
                return;
            }
            b.Oleada++;
            b.Paso = Paso.Pelea;
            b.Reloj = 0;
            int f = Fuerza(b);
            foreach (byte q in Oleada(f, b.Oleada, _m.Cuantos(), Dificultad * (b.Ultima && b.Jefe != 0 ? .7f : 1f), _az))
                b.Faltan.Enqueue(q);
            b.JefeFuera = false;
            Avisa?.Invoke(b.Ultima && b.Jefe != 0 ? Suceso.SaleJefe : Suceso.Oleada, b, b.Oleada);
            Cambio?.Invoke();
            return;
        }
        b.Reloj += dt;
        if (cambia)
            Cambio?.Invoke();
        if (vivos > 0 || b.Faltan.Count > 0 || b.Ultima && b.Jefe != 0 && !b.JefeFuera)
            return;
        if (!b.Ultima)
        {
            b.Paso = Paso.Espera;
            b.Reloj = b.EsNoche ? 14 : 8;
            Cambio?.Invoke();
            return;
        }
        double h = _m.Hora();
        if (b.EsNoche)
        {
            Nivel++;
            Cofres.Add(Cerca(new Cofre { Num = Num(), X = b.X, Z = b.Z, Clase = 0, Nivel = (byte)Math.Min(200, Nivel), Jefe = b.Jefe, Vence = h + 48 }));
            Cerrar(b, true);
            Avisa?.Invoke(Suceso.Ganada, b, Nivel);
            return;
        }
        var m = Tumbas.Find(x => x.Num == b.Tumba);
        Saqueadas++;
        if (m != null)
        {
            m.Estado = Estado.Vacia;
            m.Vuelve = h + 24 * Math.Max(1, DiasTumba);
        }
        Cofres.Add(new Cofre { Num = Num(), X = b.X, Z = b.Z, Clase = m?.Calaveras ?? 1, Nivel = (byte)Math.Min(200, Nivel), Jefe = b.Jefe, Vence = h + 48 });
        Cerrar(b, true);
        Avisa?.Invoke(Suceso.TumbaGanada, b, m?.Calaveras ?? 1);
    }

    /// <summary>El cofre de la noche sale al lado de quien terminó más cerca de la pelea: así no queda en la orilla si la base está sobre el agua.</summary>
    private Cofre Cerca(Cofre c)
    {
        double m = 160;
        (float X, float Z)? q = null;
        foreach (var p in _m.Jugadores())
        {
            double d = Lejos(p.X, p.Z, c.X, c.Z);
            if (d < m)
            {
                m = d;
                q = p;
            }
        }
        if (q == null)
            return c;
        c.X = q.Value.X;
        c.Z = q.Value.Z;
        if (_m.Junto(c.X, c.Z) is { } j)
        {
            c.X = j.X;
            c.Y = j.Y;
            c.Z = j.Z;
        }
        return c;
    }

    public static int Fuerza(Batalla b) =>
        b.EsNoche ? b.Nivel : FuerzaTumba(b.Nivel);
    private static int FuerzaTumba(int c) =>
    c switch { 1 => 0, 2 => 2, _ => 4 };

    private void Cerrar(Batalla b, bool gana)
    {
        Batallas.Remove(b);
        if (b.EsNoche)
        {
            double h = _m.Hora();
            int dia = (int)Math.Floor(h / 24), noche = h - dia * 24 < 12 ? dia - 1 : dia;
            Proxima = noche + Math.Max(1, Cada);
            _dicho = 0;
        }
        Termina?.Invoke(b, gana);
        Cambio?.Invoke();
    }

    /// <summary>El jefe salió o cayó; lo cuenta quien pone los enemigos.</summary>
    public void JefeAfuera(Batalla b)
    {
        b.JefeFuera = true;
        Cambio?.Invoke();
    }

    public void CayoJefe(Batalla b)
    {
        Jefes++;
        Avisa?.Invoke(Suceso.CaeJefe, b, (int)b.Jefe);
    }

    // ---------- las tumbas ----------
    private double _proxTumba;
    public const float Media = 2000f;

    /// <summary>Se ponen de a una, lejos entre sí y de donde haya gente o un altar.</summary>
    private void Poblar(double h)
    {
        if (!ConTumbas)
        {
            if (Tumbas.RemoveAll(t => t.Estado != Estado.Peleando) > 0)
                Cambio?.Invoke();
            return;
        }
        if (Tumbas.RemoveAll(t => t.Estado == Estado.Vacia && h > t.Vuelve) > 0)
            Cambio?.Invoke();
        int sobran = Tumbas.Count - CuantasTumbas;
        if (sobran > 0)
        {
            var q = Tumbas.FindLast(t => t.Estado == Estado.Dormida);
            if (q != null)
            {
                Tumbas.Remove(q);
                Cambio?.Invoke();
            }
            return;
        }
        if (Tumbas.Count >= CuantasTumbas)
            return;
        var g = _m.Jugadores();
        for (int i = 0; i < 24; i++)
        {
            float x = (float)(_az.NextDouble() * 2 - 1) * Media, z = (float)(_az.NextDouble() * 2 - 1) * Media;
            if (Tumbas.Any(t => Lejos(t.X, t.Z, x, z) < 260)
            || g.Any(p => Lejos(p.X, p.Z, x, z) < 150)
            || _m.Altar(x, z, 200) != null
            || !_m.Sirve(x, z, 6f))
                continue;
            Tumbas.Add(new Tumba { Num = Num(), X = x, Z = z, Calaveras = Toca(), Estilo = (byte)_az.Next(4) });
            Cambio?.Invoke();
            return;
        }
    }

    /// <summary>De cada seis: tres de una, dos de dos y una de tres calaveras.</summary>
    private byte Toca()
    {
        int n = Tumbas.Count + 1;
        double[] q = { .45, .33, .22 };
        int mejor = 1;
        double falta = double.MinValue;
        for (int c = 1; c <= 3; c++)
        {
            double f = q[c - 1] * n - Tumbas.Count(t => t.Calaveras == c);
            if (f > falta)
            {
                falta = f;
                mejor = c;
            }
        }
        return (byte)mejor;
    }

    public int? Hacer(Pide q, int a)
    {
        switch (q)
        {
            case Pide.Profanar:
                {
                    var t = Tumbas.Find(x => x.Num == a);
                    if (t == null || t.Estado != Estado.Dormida || Batallas.Count >= MaxBatallas)
                        return null;
                    var b = new Batalla { Num = Num(), Tumba = t.Num, X = t.X, Z = t.Z, Nivel = t.Calaveras, Oleadas = (byte)(t.Calaveras + 1), Jefe = t.Calaveras == 3 ? OtroJefe() : 0, Reloj = 4 };
                    Fosas(b, 3 + t.Calaveras, 9, 20);
                    if (b.Fosas.Count == 0)
                        b.Fosas.Add((t.X + 6, t.Z));
                    t.Estado = Estado.Peleando;
                    Batallas.Add(b);
                    Avisa?.Invoke(Suceso.TumbaAbre, b, t.Calaveras);
                    Cambio?.Invoke();
                    return t.Calaveras;
                }
            case Pide.Llamar:
                {
                    if (!ConNoches || Noche != null)
                        return null;
                    double h = _m.Hora();
                    int dia = (int)Math.Floor(h / 24);
                    double hoy = h - dia * 24;
                    if (hoy < Acaba - 1.5)
                        dia--;
                    if (Proxima == dia)
                        return null;
                    Proxima = dia;
                    _dicho = 0;
                    Cambio?.Invoke();
                    return dia;
                }
        }
        return null;
    }

    // ---------- almas, reliquias y botín ----------
    public static int Alma(byte quien) =>
        Gente[3].Contains(quien) ? 3 : Gente[2].Contains(quien) ? 2 : 1;
    public static int AlmasCofre(int clase, int nivel) =>
    clase switch { 0 => 15 + 5 * Math.Min(nivel, 12), 1 => 6, 2 => 12, _ => 22 };
    /// <summary>De qué arma es cada munición. Lo primero que se busca es lo que sirve para las armas que ya tiene.</summary>
    public static readonly (ushort Arma, ushort Balas, byte N)[] Balas = { (355, 362, 14), (386, 362, 12), (358, 364, 8), (358, 363, 6), (361, 387, 9), (353, 369, 5), (365, 368, 6), (360, 373, 8), (443, 618, 8), (459, 476, 12) };
    private static readonly (ushort Id, byte N, byte Desde)[] Tira = { (381, 2, 1), (388, 2, 1), (417, 1, 2), (440, 3, 1), (382, 2, 3), (420, 1, 3) }, Cura = { (437, 2, 1), (455, 1, 1), (456, 1, 2), (461, 1, 1), (462, 1, 3), (439, 2, 1), (441, 2, 1) }, Cuero = { (494, 2, 1), (519, 3, 1), (593, 2, 2), (554, 2, 3), (727, 1, 3) };
    /// <summary>Accesorios. «De» es el arma sin la que no sirve; las armas nunca salen de un cofre: esas se encuentran jugando.</summary>
    public static readonly (ushort Id, byte Desde, ushort De)[] Mejoras = { (378, 1, 0), (375, 1, 0), (376, 1, 355), (346, 1, 358), (350, 2, 0), (374, 2, 0), (377, 2, 0), (383, 3, 0), (384, 3, 0), (470, 3, 0) };

    /// <summary>Lo que saca un jugador de un cofre. «tiene» dice si ya lleva esa arma o ese accesorio.</summary>
    public static List<Cosita> Botin(int clase, int nivel, Func<int, bool> tiene, Func<int, bool> existe, Random az)
    {
        int g = clase == 0 ? Math.Min(3, 1 + (nivel + 1) / 2) : clase;
        double k = clase == 0 ? 1.1 + .12 * Math.Min(nivel, 10) : .8 + .3 * clase;
        var r = new Dictionary<ushort, int>();
        void Mete(int id, double n)
        {
            if (!existe(id))
                return;
            r.TryGetValue((ushort)id, out int v);
            r[(ushort)id] = v + Math.Max(1, (int)Math.Round(n));
        }
        var ba = Balas.Where(b => existe(b.Balas)).ToList();
        var mias = ba.Where(b => tiene(b.Arma)).ToList();
        for (int i = 0; i < 1 + g; i++)
        {
            var de = mias.Count > 0 && (i < g || az.NextDouble() < .6) ? mias : ba;
            if (de.Count == 0)
                break;
            var b = de[az.Next(de.Count)];
            mias.Remove(b);
            ba.Remove(b);
            Mete(b.Balas, b.N * k * (.8 + .4 * az.NextDouble()));
        }
        void De((ushort Id, byte N, byte Desde)[] l, int n)
        {
            var q = l.Where(x => x.Desde <= g && existe(x.Id)).ToList();
            for (int i = 0; i < n && q.Count > 0; i++)
            {
                var x = q[az.Next(q.Count)];
                q.Remove(x);
                Mete(x.Id, x.N * (.75 + .25 * g));
            }
        }
        De(Tira, g == 1 ? 1 : 2);
        De(Cura, g);
        De(Cuero, g - 1 + (clase == 0 ? 1 : 0));
        // un accesorio que no tenga, primero los que sirven para sus armas; si ya no falta ninguno, más munición
        if (az.NextDouble() < g switch { 1 => .3, 2 => .6, _ => 1 })
        {
            var q = Mejoras.Where(x => x.Desde <= g && existe(x.Id) && !tiene(x.Id)).ToList();
            var util = q.Where(x => x.De == 0 || tiene(x.De)).ToList();
            if (util.Count > 0)
                q = util;
            if (q.Count > 0)
                Mete(q[az.Next(q.Count)].Id, 1);
            else
            {
                var b = Balas.Where(y => existe(y.Balas) && tiene(y.Arma)).ToList();
                if (b.Count > 0)
                {
                    var y = b[az.Next(b.Count)];
                    Mete(y.Balas, y.N * 1.6);
                }
                else
                    De(Tira, 1);
            }
        }
        return r.Select(x => new Cosita(x.Key, x.Value)).ToList();
    }

    // ---------- encantamientos ----------
    public static Encanto De(Jefe j) =>
        (Encanto)(byte)j;
    public static Jefe De(Encanto e) =>
    (Jefe)(byte)e;
    public static (int Almas, int Reliquias) Cuesta(int nivel) =>
    nivel switch { 1 => (15, 1), 2 => (35, 2), _ => (70, 3) };

    /// <summary>Lo que hace cada nivel. Vida: lo que se recupera por golpe o la parte de vida con la que remata.</summary>
    public static (float Dano, float Dura, float Vida, int Saltos) Hace(Encanto e, int n)
    {
        n = Math.Clamp(n, 1, 3);
        return e switch { Encanto.Veneno => (new[] { 14f, 26f, 42f }[n - 1], 5f, 0, 0), Encanto.Rayo => (new[] { 12f, 20f, 30f }[n - 1], .8f, 0, n), Encanto.Segador => (0, 0, new[] { .12f, .18f, .25f }[n - 1], 0), Encanto.Fuego => (new[] { 8f, 14f, 22f }[n - 1], new[] { 3f, 5f, 7f }[n - 1], 0, 0), Encanto.Sangre => (0, 0, new[] { 2f, 3.5f, 5f }[n - 1], 0), Encanto.Explosion => (40f, 0, 3.5f, 0), Encanto.Hielo => (8f, 5f, .45f, 0), _ => (0, 0, 0, 0) };
    }

    // ---------- en qué se gastan las almas que sobran ----------
    public const int PrecioReliquia = 60, Refuerzos = 5;
    public static int CuestaRefuerzo(int nivel) =>
    nivel switch { 1 => 20, 2 => 40, 3 => 70, 4 => 110, _ => 160 }; /// <summary>Por cuánto se multiplica el daño del arma. Va aparte del encanto.</summary>
    public static float Refuerzo(int nivel) => 1f + .06f * Math.Clamp(nivel, 0, Refuerzos);
    /// <summary>Flechas hechizadas: lo que cuestan diez. Pegan como un encanto de nivel II mientras duren.</summary>
    public const int Lote = 10, TopeFlechas = 200;
    public static int CuestaFlechas(Encanto e) =>
    e switch { Encanto.Sangre => 5, Encanto.Veneno or Encanto.Fuego or Encanto.Hielo => 6, Encanto.Rayo => 8, Encanto.Segador => 10, Encanto.Explosion => 12, _ => 0 };
    /// <summary>La tienda del altar: munición, medicinas, explosivos y materiales.</summary>
    public static readonly (ushort Id, byte N, byte Precio)[] Tienda = { (362, 14, 12), (363, 6, 12), (364, 8, 12), (387, 9, 15), (369, 5, 12), (368, 6, 12), (373, 8, 12), (618, 8, 8), (476, 12, 12), (437, 3, 12), (439, 2, 8), (554, 1, 40), (381, 2, 25), (388, 2, 15), (417, 1, 25), (420, 1, 45), (419, 3, 10), (403, 2, 10), (416, 2, 15), (418, 3, 12) };

    // ---------- guardar y compartir ----------
    public byte[] Bytes()
    {
        var m = new MemoryStream();
        var w = new BinaryWriter(m);
        w.Write((byte)Version);
        w.Write(Nivel);
        w.Write(Perdidas);
        w.Write(Saqueadas);
        w.Write(Jefes);
        w.Write(Proxima);
        w.Write(_dicho);
        w.Write(_num);
        w.Write((byte)_ultimo);
        w.Write(ConNoches);
        w.Write((byte)Batallas.Count);
        foreach (var b in Batallas)
            b.Escribir(w);
        w.Write((byte)Tumbas.Count);
        foreach (var t in Tumbas)
            t.Escribir(w);
        w.Write((byte)Cofres.Count);
        foreach (var c in Cofres)
            c.Escribir(w);
        foreach (var c in Cofres)
            w.Write(c.Y);
        return m.ToArray();
    }

    public bool Leer(byte[] d)
    {
        var r = new BinaryReader(new MemoryStream(d));
        if (r.ReadByte() != Version)
            return false;
        Vaciar();
        Nivel = r.ReadInt32();
        Perdidas = r.ReadInt32();
        Saqueadas = r.ReadInt32();
        Jefes = r.ReadInt32();
        Proxima = r.ReadInt32();
        _dicho = r.ReadByte();
        _num = r.ReadUInt16();
        _ultimo = (Jefe)r.ReadByte();
        ConNoches = r.ReadBoolean();
        for (int n = r.ReadByte(); n > 0; n--)
            Batallas.Add(Batalla.Leer(r));
        for (int n = r.ReadByte(); n > 0; n--)
            Tumbas.Add(Tumba.Leer(r));
        for (int n = r.ReadByte(); n > 0; n--)
            Cofres.Add(Cofre.Leer(r));
        if (r.BaseStream.Length - r.BaseStream.Position >= 4 * Cofres.Count)
            foreach (var c in Cofres)
                c.Y = r.ReadSingle();
        return true;
    }

    /// <summary>Al cargar en plena pelea se repite la oleada en curso: los enemigos de antes se quitan.</summary>
    public void Retomar()
    {
        foreach (var b in Batallas)
        {
            if (b.Paso == Paso.Pelea)
            {
                b.Paso = Paso.Espera;
                b.Oleada--;
            }
            b.Reloj = 15;
            b.Vivos = 0;
            b.JefeFuera = false;
            b.Faltan.Clear();
            b.Pendientes = 0;
        }
    }
}
