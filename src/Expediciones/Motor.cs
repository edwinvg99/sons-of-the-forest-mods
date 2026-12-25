// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// Las reglas de las expediciones, sin nada del juego para poder probarlas fuera de él: qué encargos salen, sus etapas, los premios, la tienda y los talentos del grupo.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
namespace Expediciones;

public enum Tipo : byte { Cargamento = 1, Caceria, Campamento, Baliza, Tesoro, Cartografia, Encargo, Caidos, Cueva, Historia }
/// <summary>Lo que se hace en una etapa. Con estas ocho se arman todos los encargos.</summary>
public enum Que : byte { Ir = 1, Buscar, Usar, Matar, Defender, Juntar, Entregar, Volver }
/// <summary>Lo que se ve en el punto.</summary>
public enum Cosa : byte { Nada, Caja, Totem, Baliza, Cavar, Bandera, Placa, Radio, Cofre, Caida, Mochila }
[Flags] public enum Extra : byte { Nada = 0, Reloj = 1, Elite = 2, Emboscada = 4, Doble = 8 }
public enum Pide : byte { Aceptar = 1, Dejar, Punto, Entregar, Comprar, Talento, Renovar, Extraer }
public enum Suceso : byte { Aceptado = 1, Etapa, Completo, Fallo, Dejado, Rango, Oleada, Premio, Talento, Emboscada, Capitulo }

public struct Punto
{
    public float X, Y, Z; /// <summary>La altura es exacta (dentro de una cueva); si no, manda el suelo.</summary>
    public bool Fijo;

    public Punto(float x, float z)
    {
        X = x;
        Y = 0;
        Z = z;
        Fijo = false;
    }

    public Punto(float x, float y, float z)
    {
        X = x;
        Y = y;
        Z = z;
        Fijo = true;
    }

    public float Dist(float x, float z) => MathF.Sqrt((X - x) * (X - x) + (Z - z) * (Z - z));
}
public struct Bando
{
    public byte Quien, N;
    public bool Jefe;

    public Bando(byte q, int n, bool jefe = false)
    {
        Quien = q;
        N = (byte)n;
        Jefe = jefe;
    }
}

public sealed class Etapa
{
    public Que Que;
    public Cosa Cosa;
    public byte Texto;
    public float Radio;
    public byte Segundos, Oleadas;
    public ushort Item;
    public ushort Meta, Lleva;
    public uint Hechos;
    public readonly List<Punto> Puntos = new();
    public readonly List<Bando> Bandos = new(); /// <summary>Para las pistas: rumbo y distancia desde un sitio conocido.</summary>
    public byte Pista;
    public ushort Desde;
    public bool Lista =>
        Que switch { Que.Usar or Que.Juntar => Cuantos(Hechos) >= Puntos.Count, Que.Entregar or Que.Matar or Que.Defender => Lleva >= Meta, _ => Hechos != 0 };

    internal static int Cuantos(uint b)
    {
        int n = 0;
        while (b != 0)
        {
            b &= b - 1;
            n++;
        }
        return n;
    }

    internal void Escribir(BinaryWriter w)
    {
        w.Write((byte)Que);
        w.Write((byte)Cosa);
        w.Write(Texto);
        w.Write(Radio);
        w.Write(Segundos);
        w.Write(Oleadas);
        w.Write(Item);
        w.Write(Meta);
        w.Write(Lleva);
        w.Write(Hechos);
        w.Write(Pista);
        w.Write(Desde);
        w.Write((byte)Puntos.Count);
        foreach (var p in Puntos)
        {
            w.Write(p.X);
            w.Write(p.Z);
            w.Write(p.Fijo);
            if (p.Fijo)
                w.Write(p.Y);
        }
        w.Write((byte)Bandos.Count);
        foreach (var b in Bandos)
        {
            w.Write(b.Quien);
            w.Write(b.N);
            w.Write(b.Jefe);
        }
    }

    internal static Etapa Leer(BinaryReader r)
    {
        var e = new Etapa { Que = (Que)r.ReadByte(), Cosa = (Cosa)r.ReadByte(), Texto = r.ReadByte(), Radio = r.ReadSingle(), Segundos = r.ReadByte(), Oleadas = r.ReadByte(), Item = r.ReadUInt16(), Meta = r.ReadUInt16(), Lleva = r.ReadUInt16(), Hechos = r.ReadUInt32(), Pista = r.ReadByte(), Desde = r.ReadUInt16() };
        int n = r.ReadByte();
        for (; n > 0; n--)
        {
            var p = new Punto(r.ReadSingle(), r.ReadSingle());
            if (p.Fijo = r.ReadBoolean())
                p.Y = r.ReadSingle();
            e.Puntos.Add(p);
        }
        n = r.ReadByte();
        for (; n > 0; n--)
            e.Bandos.Add(new Bando(r.ReadByte(), r.ReadByte(), r.ReadBoolean()));
        return e;
    }
}

/// <summary>Un encargo del tablero o ya aceptado.</summary>
public sealed class Encargo
{
    public ushort Num;
    public Tipo Tipo;
    public byte Estrellas, Capitulo, Etapa;
    public Extra Extras;
    public ushort Lugar;
    public double Vence; /// <summary>Segundos que quedan si va contra el reloj; 0 es sin límite.</summary>
    public float Quedan;
    public readonly List<Etapa> Etapas = new();
    public Etapa Ahora =>
    Etapa < Etapas.Count ? Etapas[Etapa] : null;

    internal void Escribir(BinaryWriter w)
    {
        w.Write(Num);
        w.Write((byte)Tipo);
        w.Write(Estrellas);
        w.Write(Capitulo);
        w.Write(Etapa);
        w.Write((byte)Extras);
        w.Write(Lugar);
        w.Write(Vence);
        w.Write(Quedan);
        w.Write((byte)Etapas.Count);
        foreach (var e in Etapas)
            e.Escribir(w);
    }

    internal static Encargo Leer(BinaryReader r)
    {
        var m = new Encargo { Num = r.ReadUInt16(), Tipo = (Tipo)r.ReadByte(), Estrellas = r.ReadByte(), Capitulo = r.ReadByte(), Etapa = r.ReadByte(), Extras = (Extra)r.ReadByte(), Lugar = r.ReadUInt16(), Vence = r.ReadDouble(), Quedan = r.ReadSingle() };
        for (int n = r.ReadByte(); n > 0; n--)
            m.Etapas.Add(Expediciones.Etapa.Leer(r));
        return m;
    }
}

public sealed class Lugar
{
    public float X, Y, Z;
    public string Nombre; /// <summary>0 al aire libre, 1 cueva (con entrada).</summary>
    public byte Clase;
    public float Ex, Ey, Ez;
}
public struct Cosita
{
    public ushort Id;
    public byte N;

    public Cosita(int id, int n)
    {
        Id = (ushort)id;
        N = (byte)n;
    }
}
public sealed class Articulo
{
    public ushort Id;
    public byte N, Precio, Rango;

    public Articulo(int id, int n, int precio, int rango)
    {
        Id = (ushort)id;
        N = (byte)n;
        Precio = (byte)precio;
        Rango = (byte)rango;
    }
}

/// <summary>Lo que el juego le da a las reglas.</summary>
public interface IMundo
{
    double Hora();
    int Jugadores(); /// <summary>¿Se puede llegar y hay suelo firme, sin agua, y lejos de la base?</summary>
    bool Sirve(float x, float z);
    bool Item(int id);
    (float X, float Z)? Tablero();
}

public sealed class Motor
{
    public const int Version = 1, MaxActivas = 2, Talentos = 6, NivelMax = 3, Rangos = 10, Capitulos = 5;
    private readonly IMundo _m;
    private readonly Random _az;
    public readonly List<Lugar> Lugares;
    public int Fama, Fichas, Completas, Fallidas, Capitulo;
    public readonly byte[] Nivel = new byte[Talentos];
    public readonly ushort[] PorTipo = new ushort[12];
    public readonly List<Encargo> Ofertas = new(), Activas = new();
    private ushort _num;
    private double _prox = -1;
    public byte CuantasOfertas = 5;
    public bool ConEnemigos = true;
    /// <summary>Qué pasó: el suceso, el encargo y un dato. Se cuenta a todos.</summary>
    public Action<Suceso, Encargo, int> Avisa;
    public Action<Encargo, List<Cosita>> Premia;
    public Action Cambio;
    /// <summary>La extracción se paga con fichas; terminada la historia, es gratis.</summary>
    public int CuestaExtraer => Capitulo >= Capitulos ? 0 : 3;
    public const int CuestaRenovar = 2;

    public Motor(IMundo m, List<Lugar> l, Random az)
    {
        _m = m;
        Lugares = l;
        _az = az;
    }

    // ---------- rangos ----------
    /// <summary>Fama que pide cada rango: 0, 100, 250, 450...</summary>
    public static int Pide(int rango) =>
        rango <= 1 ? 0 : 25 * (rango - 1) * (rango + 2);

    public int Rango
    {
        get
        {
            int r = 1;
            while (r < Rangos && Fama >= Pide(r + 1))
                r++;
            return r;
        }
    }

    public int MaxEstrellas => Math.Min(5, 1 + Rango / 2);
    public static int CuestaTalento(int nivel) =>
        6 + nivel * 8;
    public static int RangoTalento(int nivel) =>
    1 + nivel * 3;

    /// <summary>Las fichas que da un encargo.</summary>
    public static int Paga(Encargo e)
    {
        double p = 2 + e.Estrellas * 2 + (e.Tipo is Tipo.Baliza or Tipo.Cueva or Tipo.Caceria ? e.Estrellas : 0);
        if (e.Tipo == Tipo.Encargo)
            p = 1 + e.Estrellas;
        if ((e.Extras & Extra.Reloj) != 0)
            p *= 1.4;
        if ((e.Extras & Extra.Elite) != 0)
            p *= 1.3;
        if ((e.Extras & Extra.Emboscada) != 0)
            p *= 1.2;
        if (e.Tipo == Tipo.Historia)
            p = 12 + e.Capitulo * 4;
        return (int)Math.Round(p);
    }

    public static int DaFama(Encargo e) =>
        e.Tipo == Tipo.Historia
        ? 60 + 30 * e.Capitulo
        : (e.Tipo == Tipo.Encargo ? 8 : 18) + 14 * e.Estrellas + Etapa.Cuantos((uint)e.Extras) * 8;

    // ---------- el tablero ----------
    /// <summary>Cada cierto tiempo. dt son segundos de verdad desde la vez anterior.</summary>
    public void Paso(float dt)
    {
        double h = _m.Hora();
        bool c = false;
        if (_prox < 0 || h > _prox || _prox > h + 40)
        {
            _prox = h + 24;
            c |= Ofertas.RemoveAll(o => o.Capitulo == 0) > 0;
        }
        c |= Ofertas.RemoveAll(o => o.Capitulo == 0 && h > o.Vence) > 0;
        if (Capitulo < Capitulos
        && Rango >= (Capitulo + 1) * 2 - 1
        && !Ofertas.Any(o => o.Capitulo > 0)
        && !Activas.Any(o => o.Capitulo > 0))
        {
            var n = Historia(Capitulo + 1);
            if (n != null)
            {
                Ofertas.Insert(0, n);
                c = true;
            }
        }
        for (int v = 0; v < 2 && Ofertas.Count(o => o.Capitulo == 0) < CuantasOfertas; v++)
        {
            var n = Nuevo();
            if (n == null)
                break;
            Ofertas.Add(n);
            c = true;
        }
        for (int i = Activas.Count - 1; i >= 0; i--)
        {
            var e = Activas[i];
            if (e.Quedan <= 0)
                continue;
            e.Quedan -= dt;
            if (e.Quedan <= 0)
            {
                e.Quedan = 0;
                Falla(e);
                c = true;
            }
        }
        if (c) Cambio?.Invoke();
    }

    private Encargo Falla(Encargo e)
    {
        Activas.Remove(e);
        Fallidas++;
        Avisa?.Invoke(Suceso.Fallo, e, 0);
        return e;
    }

    /// <summary>Se perdió: dejaron sola la señal.</summary>
    public void Perder(Encargo e)
    {
        if (!Activas.Contains(e)) return;
        Falla(e);
        Cambio?.Invoke();
    }

    private static readonly Tipo[] _comunes = { Tipo.Cargamento, Tipo.Caceria, Tipo.Campamento, Tipo.Baliza, Tipo.Tesoro, Tipo.Cartografia, Tipo.Encargo, Tipo.Caidos, Tipo.Cueva };

    public Encargo Nuevo()
    {
        for (int v = 0; v < 12; v++)
        {
            var t = _comunes[_az.Next(_comunes.Length)];
            if (Ofertas.Count(o => o.Tipo == t) + Activas.Count(o => o.Tipo == t) >= (v > 7 ? 2 : 1)
            || t is Tipo.Baliza or Tipo.Cueva && Rango < 2
            || !ConEnemigos && t is Tipo.Caceria or Tipo.Campamento or Tipo.Baliza && !ConEnemigos)
                continue;
            int es = Math.Max(1, MaxEstrellas - (int)(_az.NextDouble() * _az.NextDouble() * MaxEstrellas * 1.2));
            var x = Extra.Nada;
            if (t != Tipo.Encargo)
            {
                if (Rango >= 2 && _az.Next(5) == 0)
                    x |= Extra.Doble;
                if (Rango >= 3 && t is Tipo.Cargamento or Tipo.Cartografia or Tipo.Caidos && _az.Next(4) == 0)
                    x |= Extra.Reloj;
                if (Rango >= 4 && t is Tipo.Caceria or Tipo.Campamento or Tipo.Baliza && _az.Next(4) == 0)
                    x |= Extra.Elite;
                if (Rango >= 3 && t is Tipo.Cargamento or Tipo.Tesoro or Tipo.Cueva or Tipo.Caidos && _az.Next(4) == 0)
                    x |= Extra.Emboscada;
            }
            var e = Hacer(t, es, x);
            if (e != null) return e;
        }
        return null;
    }

    /// <summary>Uno de un tipo y dificultad dados. Null si no se encontró un sitio bueno.</summary>
    public Encargo Hacer(Tipo t, int estrellas, Extra x)
    {
        var e = new Encargo { Tipo = t, Estrellas = (byte)estrellas, Extras = x, Vence = _m.Hora() + 30 + _az.Next(30) };
        if (t == Tipo.Encargo)
        {
            if (!Pedido(e))
                return null;
        }
        else
        {
            int l = Sitio(t == Tipo.Cueva ? (byte)1 : (byte)0, estrellas);
            if (l < 0)
                return null;
            e.Lugar = (ushort)l;
            if (!Armar(e, Lugares[l]))
                return null;
            if (!ConEnemigos)
            {
                e.Extras &= ~Extra.Emboscada;
                e.Etapas.RemoveAll(q => q.Que == Que.Matar);
            }
            if ((x & Extra.Elite) != 0)
                Refuerza(e);
        }
        if ((x & Extra.Reloj) != 0) e.Quedan = 0;
        e.Num = ++_num == 0 ? ++_num : _num;
        return e;
    }

    /// <summary>Con refuerzos hay la mitad más de enemigos.</summary>
    private static void Refuerza(Encargo e)
    {
        foreach (var g in e.Etapas)
        {
            for (int i = 0; i < g.Bandos.Count; i++)
                if (!g.Bandos[i].Jefe)
                    g.Bandos[i] = new Bando(g.Bandos[i].Quien, Math.Min((g.Bandos[i].N * 3 + 1) / 2, g.Bandos[i].N + Math.Max(0, 14 - g.Bandos.Sum(b => b.N))));
            if (g.Que == Que.Matar)
                g.Meta = (ushort)g.Bandos.Sum(b => b.N);
        }
    }

    /// <summary>Un sitio: mientras más estrellas, más lejos del tablero.</summary>
    private int Sitio(byte clase, int estrellas, int menos = -1)
    {
        var b = _m.Tablero();
        int mejor = -1;
        double nota = double.MaxValue;
        float quiero = 250 + estrellas * 220;
        for (int v = 0; v < 24; v++)
        {
            int i = _az.Next(Lugares.Count);
            var l = Lugares[i];
            if (l.Clase != clase
            || i == menos
            || Ofertas.Any(o => o.Lugar == i && o.Tipo != Tipo.Encargo)
            || Activas.Any(o => o.Lugar == i && o.Tipo != Tipo.Encargo))
                continue;
            if (clase == 0 && !_m.Sirve(l.X, l.Z))
                continue;
            double d = b == null
            ? 0
            : Math.Abs(Math.Sqrt((l.X - b.Value.X) * (l.X - b.Value.X) + (l.Z - b.Value.Z) * (l.Z - b.Value.Z)) - quiero);
            d += _az.NextDouble() * 200;
            if (d < nota)
            {
                nota = d;
                mejor = i;
            }
        }
        return mejor;
    }

    private bool Cerca(float x, float z, float min, float max, out Punto p)
    {
        for (int v = 0; v < 40; v++)
        {
            double a = _az.NextDouble() * Math.PI * 2, r = min + _az.NextDouble() * (max - min);
            float px = x + (float)(Math.Cos(a) * r), pz = z + (float)(Math.Sin(a) * r);
            if (_m.Sirve(px, pz))
            {
                p = new Punto(px, pz);
                return true;
            }
        }
        p = default;
        return false;
    }

    private int Gente(int de) => Math.Min(12, (int)Math.Round(de * (1 + .45 * (Math.Max(1, _m.Jugadores()) - 1))));
    private static Etapa Volver() => new() { Que = Que.Volver, Radio = 8, Meta = 1 };

    // ---------- quiénes ----------
    // Los números son los del juego: 28 y 29 caníbales comunes, 30 grande, 43 pintado y 41 sin cara, 14 Danny, 12 Carl, 15 Billy, 11 Dedos, 19 Gemelos, 40 John, 58 Piernas, 59 Hueco, 16 Máscara dorada, 18 bebé, 50 Brazos
    private void Tropa(Etapa e, int estrellas, int cuantos, bool jefe)
    {
        byte[] c = estrellas switch { 1 => new byte[] { 28, 29 }, 2 => new byte[] { 28, 29, 43, 41 }, 3 => new byte[] { 43, 41, 14, 12 }, 4 => new byte[] { 43, 41, 12, 11, 15 }, _ => new byte[] { 12, 11, 19, 15, 40 } };
        cuantos = Gente(cuantos);
        var n = new SortedDictionary<byte, int>();
        for (int i = 0; i < cuantos; i++)
        {
            var q = c[_az.Next(c.Length)];
            n[q] = n.GetValueOrDefault(q) + 1;
        }
        foreach (var k in n)
            e.Bandos.Add(new Bando(k.Key, k.Value));
        if (jefe)
            e.Bandos.Add(new Bando(Jefe(estrellas), 1, true));
        e.Meta = (ushort)e.Bandos.Sum(b => b.N);
    }

    private byte Jefe(int estrellas)
    {
        byte[] c = estrellas switch { 1 => new byte[] { 30 }, 2 => new byte[] { 11, 30 }, 3 => new byte[] { 40, 19 }, 4 => new byte[] { 58, 59 }, _ => new byte[] { 59, 58, 16 } };
        return c[_az.Next(c.Length)];
    }

    // ---------- cómo se arma cada encargo ----------
    private bool Armar(Encargo e, Lugar l)
    {
        int s = e.Estrellas;
        var E = e.Etapas;
        Punto p;
        switch (e.Tipo)
        {
            case Tipo.Cargamento:
                if (!Cerca(l.X, l.Z, 10, 70, out p))
                    return false;
                {
                    var b = new Etapa { Que = Que.Buscar, Cosa = Cosa.Caja, Radio = 110, Meta = 1 };
                    b.Puntos.Add(p);
                    E.Add(b);
                }
                if (s >= 2)
                {
                    var g = new Etapa { Que = Que.Matar, Cosa = Cosa.Caja, Radio = 45, Texto = 1 };
                    g.Puntos.Add(p);
                    Tropa(g, s, 1 + s, false);
                    E.Add(g);
                }
                {
                    var u = new Etapa { Que = Que.Usar, Cosa = Cosa.Caja, Radio = 3, Segundos = 4, Meta = 1 };
                    u.Puntos.Add(p);
                    E.Add(u);
                }
                E.Add(Volver());
                return true;
            case Tipo.Caceria:
                if (!Cerca(l.X, l.Z, 0, 60, out p))
                    return false;
                {
                    var b = new Etapa { Que = Que.Ir, Radio = 60, Meta = 1 };
                    b.Puntos.Add(p);
                    E.Add(b);
                    var g = new Etapa { Que = Que.Matar, Radio = 60, Texto = 2 };
                    g.Puntos.Add(p);
                    if (s >= 3)
                        Tropa(g, s - 2, s - 1, true);
                    else
                        Tropa(g, 1, 0, false);
                    if (s < 3)
                    {
                        g.Bandos.Clear();
                        g.Bandos.Add(new Bando(Jefe(s), 1, true));
                        g.Meta = 1;
                    }
                    else
                    {
                        g.Bandos.RemoveAll(x => x.Jefe);
                        g.Bandos.Add(new Bando(Jefe(s), 1, true));
                        g.Meta = (ushort)g.Bandos.Sum(x => x.N);
                    }
                    E.Add(g);
                }
                E.Add(Volver());
                return true;
            case Tipo.Campamento:
                if (!Cerca(l.X, l.Z, 0, 50, out p))
                    return false;
                {
                    var g = new Etapa { Que = Que.Matar, Cosa = Cosa.Totem, Radio = 50, Texto = 3 };
                    g.Puntos.Add(p);
                    Tropa(g, s, 3 + s, s >= 2);
                    E.Add(g);
                    var u = new Etapa { Que = Que.Usar, Cosa = Cosa.Totem, Radio = 3, Segundos = 5, Texto = 1, Meta = 1 };
                    u.Puntos.Add(p);
                    E.Add(u);
                }
                E.Add(Volver());
                return true;
            case Tipo.Baliza:
                if (!Cerca(l.X, l.Z, 0, 60, out p))
                    return false;
                {
                    var u = new Etapa { Que = Que.Usar, Cosa = Cosa.Baliza, Radio = 3, Segundos = 6, Texto = 2, Meta = 1 };
                    u.Puntos.Add(p);
                    E.Add(u);
                    var d = new Etapa { Que = Que.Defender, Cosa = Cosa.Baliza, Radio = 40, Oleadas = (byte)Math.Min(5, 1 + s) };
                    d.Puntos.Add(p);
                    Tropa(d, s, 2 + s / 2, false);
                    d.Meta = d.Oleadas;
                    E.Add(d);
                    if (!Cerca(p.X, p.Z, 6, 16, out var q))
                        q = p;
                    var c = new Etapa { Que = Que.Usar, Cosa = Cosa.Caida, Radio = 3, Segundos = 3, Texto = 3, Meta = 1 };
                    c.Puntos.Add(q);
                    E.Add(c);
                }
                return true;
            case Tipo.Tesoro:
                {
                    float x = l.X, z = l.Z;
                    int de = e.Lugar;
                    int n = Math.Min(4, 1 + (s + 1) / 2);
                    for (int i = 0; i < n; i++)
                    {
                        if (!Cerca(x, z, 50, 90 + s * 25, out p))
                            return false;
                        bool fin = i == n - 1;
                        var b = new Etapa { Que = Que.Buscar, Radio = 0, Meta = 1, Pista = (byte)(i + 1), Desde = (ushort)de, Cosa = fin ? Cosa.Cavar : Cosa.Mochila };
                        b.Puntos.Add(new Punto(x, z));
                        b.Puntos.Add(p);
                        E.Add(b);
                        x = p.X;
                        z = p.Z;
                    }
                    var c = new Etapa { Que = Que.Usar, Cosa = Cosa.Cavar, Radio = 3, Segundos = 8, Texto = 4, Meta = 1 };
                    c.Puntos.Add(new Punto(x, z));
                    E.Add(c);
                    return true;
                }
            case Tipo.Cartografia:
                {
                    var j = new Etapa { Que = Que.Juntar, Cosa = Cosa.Bandera, Radio = 4, Segundos = 3, Texto = 1 };
                    int n = Math.Min(7, 2 + s);
                    for (int v = 0; v < n * 4 && j.Puntos.Count < n; v++)
                        if (Cerca(l.X, l.Z, 30, 160 + s * 70, out p) && j.Puntos.All(o => o.Dist(p.X, p.Z) > 70))
                            j.Puntos.Add(p);
                    if (j.Puntos.Count < 2)
                        return false;
                    j.Meta = (ushort)j.Puntos.Count;
                    E.Add(j);
                    E.Add(Volver());
                    return true;
                }
            case Tipo.Caidos:
                {
                    var j = new Etapa { Que = Que.Juntar, Cosa = Cosa.Placa, Radio = 90, Segundos = 2, Texto = 2 };
                    int n = Math.Min(8, 2 + s);
                    for (int v = 0; v < n * 5 && j.Puntos.Count < n; v++)
                        if (Cerca(l.X, l.Z, 5, 85, out p) && j.Puntos.All(o => o.Dist(p.X, p.Z) > 14))
                            j.Puntos.Add(p);
                    if (j.Puntos.Count < 2)
                        return false;
                    j.Meta = (ushort)j.Puntos.Count;
                    E.Add(j);
                    if (s >= 3)
                    {
                        var g = new Etapa { Que = Que.Matar, Radio = 60, Texto = 1 };
                        g.Puntos.Add(j.Puntos[^1]);
                        Tropa(g, s, s, false);
                        E.Add(g);
                    }
                    E.Add(Volver());
                    return true;
                }
            case Tipo.Cueva:
                {
                    var b = new Etapa { Que = Que.Ir, Radio = 14, Meta = 1, Texto = 1 };
                    b.Puntos.Add(new Punto(l.Ex, l.Ey, l.Ez));
                    E.Add(b);
                    var u = new Etapa { Que = Que.Usar, Cosa = Cosa.Radio, Radio = 3, Segundos = 5, Texto = 5, Meta = 1 };
                    u.Puntos.Add(new Punto(l.X, l.Y, l.Z));
                    E.Add(u);
                }
                E.Add(Volver());
                return true;
        }
        return false;
    }

    /// <summary>Lo que pueden pedir en la base: número del objeto, cuántos por estrella y si es de la agricultura.</summary>
    internal static readonly (ushort Id, byte N, bool Huerto)[] Pedidos = { (392, 12, false), (640, 10, false), (403, 2, false), (415, 4, false), (405, 5, false), (484, 14, false), (397, 6, false), (465, 5, false), (419, 1, false), (433, 2, false), (21702, 4, true), (21707, 4, true), (21708, 4, true), (21711, 4, true), (21712, 4, true), (21714, 3, true) };

    private bool Pedido(Encargo e)
    {
        var l = Pedidos.Where(p => _m.Item(p.Id)).ToList();
        if (l.Count == 0)
            return false;
        int n = 1 + e.Estrellas / 3;
        for (int i = 0; i < n && l.Count > 0; i++)
        {
            var q = l[_az.Next(l.Count)];
            l.Remove(q);
            e.Etapas.Add(new Etapa { Que = Que.Entregar, Item = q.Id, Meta = (ushort)Math.Max(1, q.N * (1 + e.Estrellas) / 2), Radio = 8 });
        }
        return true;
    }

    // ---------- la historia ----------
    internal Encargo Historia(int c)
    {
        int s = Math.Min(5, c + 1);
        var e = new Encargo { Tipo = Tipo.Historia, Capitulo = (byte)c, Estrellas = (byte)s, Vence = double.MaxValue };
        int i = Sitio(c == 4 ? (byte)1 : (byte)0, s);
        if (i < 0)
            return null;
        e.Lugar = (ushort)i;
        var l = Lugares[i];
        var E = e.Etapas;
        Punto p;
        void Une(Tipo t)
        {
            var x = new Encargo { Tipo = t, Estrellas = (byte)s, Lugar = e.Lugar };
            if (Armar(x, l))
                E.AddRange(x.Etapas.Where(y => y.Que != Que.Volver));
        }
        switch (c)
        {
            case 1:
                if (!Cerca(l.X, l.Z, 10, 60, out p))
                    return null;
                {
                    var b = new Etapa { Que = Que.Buscar, Cosa = Cosa.Radio, Radio = 100, Meta = 1 };
                    b.Puntos.Add(p);
                    E.Add(b);
                    var u = new Etapa { Que = Que.Usar, Cosa = Cosa.Radio, Radio = 3, Segundos = 6, Texto = 6, Meta = 1 };
                    u.Puntos.Add(p);
                    E.Add(u);
                    var d = new Etapa { Que = Que.Defender, Cosa = Cosa.Radio, Radio = 40, Oleadas = 2, Meta = 2 };
                    d.Puntos.Add(p);
                    Tropa(d, 1, 3, false);
                    d.Meta = 2;
                    E.Add(d);
                }
                break;
            case 2:
                Une(Tipo.Caidos);
                Une(Tipo.Caceria);
                break;
            case 3:
                Une(Tipo.Tesoro);
                break;
            case 4:
                Une(Tipo.Cueva);
                break;
            case 5:
                Une(Tipo.Campamento);
                Une(Tipo.Baliza);
                if (E.Count > 4)
                {
                    var d = E.First(x => x.Que == Que.Defender);
                    d.Oleadas = 5;
                    d.Meta = 5;
                }
                break;
        }
        if (E.Count == 0 || c == 2 && E.Count < 3 || c == 5 && E.Count < 5)
            return null;
        E.Add(Volver());
        e.Num = ++_num == 0 ? ++_num : _num;
        return e;
    }

    // ---------- lo que piden los jugadores ----------
    public Encargo Activa(ushort n) => Activas.Find(x => x.Num == n);

    /// <summary>Lo hace el anfitrión. Devuelve null si no se puede; si no, un número (para comprar, cuántos se dan).</summary>
    public int? Hacer(Pide q, ushort num, int a, int b)
    {
        switch (q)
        {
            case Expediciones.Pide.Aceptar:
                {
                    var o = Ofertas.Find(x => x.Num == num);
                    if (o == null || Activas.Count >= MaxActivas)
                        return null;
                    Ofertas.Remove(o);
                    if ((o.Extras & Extra.Reloj) != 0)
                        o.Quedan = 480 + 180 * o.Estrellas;
                    Activas.Add(o);
                    Avisa?.Invoke(Suceso.Aceptado, o, 0);
                    break;
                }
            case Expediciones.Pide.Dejar:
                {
                    var o = Activa(num);
                    if (o == null)
                        return null;
                    Activas.Remove(o);
                    Avisa?.Invoke(Suceso.Dejado, o, 0);
                    break;
                }
            case Expediciones.Pide.Punto:
                {
                    var o = Activa(num);
                    var e = o?.Ahora;
                    if (e == null
                    || o.Etapa != a
                    || e.Que is Que.Matar or Que.Defender or Que.Entregar
                    || b < 0
                    || b >= Math.Max(1, e.Puntos.Count)
                    || (e.Hechos >> b & 1) != 0)
                        return null;
                    e.Hechos |= 1u << b;
                    e.Lleva = (ushort)Etapa.Cuantos(e.Hechos);
                    Revisa(o);
                    break;
                }
            case Expediciones.Pide.Entregar:
                {
                    var o = Activa(num);
                    var e = o?.Ahora;
                    if (e == null || o.Etapa != a || e.Que != Que.Entregar || b <= 0)
                        return null;
                    int k = Math.Min(b, e.Meta - e.Lleva);
                    if (k <= 0)
                        return null;
                    e.Lleva += (ushort)k;
                    Revisa(o);
                    Cambio?.Invoke();
                    return k;
                }
            case Expediciones.Pide.Comprar:
                {
                    if (a < 0 || a >= Tienda.Length)
                        return null;
                    var t = Tienda[a];
                    if (Rango < t.Rango || Fichas < t.Precio || !_m.Item(t.Id))
                        return null;
                    Fichas -= t.Precio;
                    Cambio?.Invoke();
                    return t.N;
                }
            case Expediciones.Pide.Talento:
                {
                    if (a < 0
                    || a >= Talentos
                    || Nivel[a] >= NivelMax
                    || Fichas < CuestaTalento(Nivel[a])
                    || Rango < RangoTalento(Nivel[a]))
                        return null;
                    Fichas -= CuestaTalento(Nivel[a]);
                    Nivel[a]++;
                    Avisa?.Invoke(Suceso.Talento, null, a);
                    break;
                }
            case Expediciones.Pide.Renovar:
                {
                    if (Fichas < CuestaRenovar)
                        return null;
                    Fichas -= CuestaRenovar;
                    Ofertas.RemoveAll(o => o.Capitulo == 0);
                    for (int i = 0; i < CuantasOfertas; i++)
                    {
                        var n = Nuevo();
                        if (n != null)
                            Ofertas.Add(n);
                    }
                    break;
                }
            case Expediciones.Pide.Extraer:
                {
                    if (Fichas < CuestaExtraer) return null;
                    Fichas -= CuestaExtraer;
                    break;
                }
            default: return null;
        }
        Cambio?.Invoke();
        return 0;
    }

    /// <summary>Cayó un enemigo de una etapa de matar.</summary>
    public void Murio(Encargo o)
    {
        var e = o.Ahora;
        if (e == null || e.Que != Que.Matar || e.Lleva >= e.Meta)
            return;
        e.Lleva++;
        Revisa(o);
        Cambio?.Invoke();
    }

    /// <summary>Aguantaron una oleada.</summary>
    public void Oleada(Encargo o)
    {
        var e = o.Ahora;
        if (e == null || e.Que != Que.Defender || e.Lleva >= e.Meta)
            return;
        e.Lleva++;
        Avisa?.Invoke(Suceso.Oleada, o, e.Lleva);
        Revisa(o);
        Cambio?.Invoke();
    }

    private void Revisa(Encargo o)
    {
        if (!o.Ahora.Lista)
            return;
        o.Etapa++;
        if (o.Etapa < o.Etapas.Count)
        {
            Avisa?.Invoke(Suceso.Etapa, o, o.Etapa);
            if (o.Ahora.Que == Que.Volver && (o.Extras & Extra.Emboscada) != 0)
                Avisa?.Invoke(Suceso.Emboscada, o, 0);
            return;
        }
        Activas.Remove(o);
        Completas++;
        PorTipo[(int)o.Tipo]++;
        int r = Rango;
        Fama += DaFama(o);
        int f = Paga(o);
        Fichas = Math.Min(999, Fichas + f);
        if (o.Capitulo > 0)
        {
            Capitulo = Math.Max(Capitulo, o.Capitulo);
            Avisa?.Invoke(Suceso.Capitulo, o, o.Capitulo);
        }
        Avisa?.Invoke(Suceso.Completo, o, f);
        Premia?.Invoke(o, Botin(o));
        for (int i = r + 1; i <= Rango; i++)
            Avisa?.Invoke(Suceso.Rango, o, i);
        if ((o.Extras & Extra.Emboscada) != 0 && !o.Etapas.Any(x => x.Que == Que.Volver))
            Avisa?.Invoke(Suceso.Emboscada, o, 0);     // los que no terminan en el tablero: sale al acabar, de camino a casa
    }

    // ---------- premios y tienda ----------
    internal static readonly (ushort Id, byte N, byte Desde)[] Premios = { (403, 1, 1), (415, 3, 1), (419, 1, 1), (437, 1, 1), (438, 1, 1), (414, 2, 1), (362, 8, 1), (364, 4, 2), (363, 3, 2), (418, 2, 2), (416, 1, 2), (381, 1, 2), (390, 3, 2), (440, 2, 3), (634, 1, 3), (661, 1, 3), (517, 1, 3), (439, 2, 1), (434, 1, 1), (527, 1, 1), (373, 4, 2), (368, 4, 2), (635, 1, 2), (387, 5, 3), (554, 2, 3), (553, 1, 4), (420, 1, 4) };

    private List<Cosita> Botin(Encargo o)
    {
        var l = Premios.Where(p => p.Desde <= o.Estrellas && _m.Item(p.Id)).ToList();
        var s = new List<Cosita>();
        if (l.Count == 0)
            return s;
        int n = 2 + o.Estrellas / 2 + (Nivel[4] > 0 ? 1 : 0) + (o.Capitulo > 0 ? 3 : 0);
        if (o.Tipo == Tipo.Encargo)
            n = 1 + o.Estrellas / 2;
        if (o.Tipo is Tipo.Tesoro or Tipo.Baliza)
            n++;
        double k = ((o.Extras & Extra.Doble) != 0 ? 2 : 1) * (1 + .2 * Nivel[4]);
        for (int i = 0; i < n && l.Count > 0; i++)
        {
            var q = l[_az.Next(l.Count)];
            l.Remove(q);
            s.Add(new Cosita(q.Id, Math.Max(1, (int)Math.Round(q.N * k * (.8 + .15 * o.Estrellas)))));
        }
        return s;
    }

    public static readonly Articulo[] Tienda = { new(403, 2, 2, 1), new(415, 6, 2, 1), new(419, 2, 2, 1), new(437, 2, 3, 1), new(438, 2, 2, 1), new(362, 16, 3, 1), new(418, 4, 3, 2), new(416, 3, 3, 2), new(364, 10, 4, 2), new(363, 8, 4, 2), new(390, 6, 4, 3), new(381, 3, 4, 3), new(517, 1, 5, 3), new(634, 1, 5, 4), new(661, 2, 5, 4), new(373, 6, 4, 3), new(635, 2, 3, 2), new(387, 10, 6, 5), new(440, 4, 6, 5), new(554, 3, 7, 5), new(420, 1, 8, 6), new(553, 2, 9, 7) };

    // ---------- guardar y mandar ----------
    public byte[] Bytes()
    {
        var m = new MemoryStream();
        var w = new BinaryWriter(m);
        w.Write((byte)Version);
        w.Write(Fama);
        w.Write(Fichas);
        w.Write(Completas);
        w.Write(Fallidas);
        w.Write((byte)Capitulo);
        w.Write(Nivel);
        foreach (var n in PorTipo)
            w.Write(n);
        w.Write(_num);
        w.Write(_prox);
        w.Write((byte)Ofertas.Count);
        foreach (var o in Ofertas)
            o.Escribir(w);
        w.Write((byte)Activas.Count);
        foreach (var o in Activas)
            o.Escribir(w);
        return m.ToArray();
    }

    /// <summary>Verdadero si se entendió. Si no, queda como estaba.</summary>
    public bool Leer(byte[] b)
    {
        try
        {
            var r = new BinaryReader(new MemoryStream(b));
            if (r.ReadByte() != Version)
                return false;
            int fama = r.ReadInt32(), fichas = r.ReadInt32(), co = r.ReadInt32(), fa = r.ReadInt32();
            int ca = r.ReadByte();
            var ni = r.ReadBytes(Talentos);
            var pt = new ushort[PorTipo.Length];
            for (int i = 0; i < pt.Length; i++)
                pt[i] = r.ReadUInt16();
            ushort num = r.ReadUInt16();
            double prox = r.ReadDouble();
            var of = new List<Encargo>();
            for (int n = r.ReadByte(); n > 0; n--)
                of.Add(Encargo.Leer(r));
            var ac = new List<Encargo>();
            for (int n = r.ReadByte(); n > 0; n--)
                ac.Add(Encargo.Leer(r));
            if (ni.Length < Talentos)
                return false;
            Fama = fama;
            Fichas = fichas;
            Completas = co;
            Fallidas = fa;
            Capitulo = ca;
            ni.CopyTo(Nivel, 0);
            pt.CopyTo(PorTipo, 0);
            _num = num;
            _prox = prox;
            Ofertas.Clear();
            Ofertas.AddRange(of);
            Activas.Clear();
            Activas.AddRange(ac);
            return true;
        }
        catch (Exception) { return false; }
    }

    public void Vaciar()
    {
        Fama = Fichas = Completas = Fallidas = Capitulo = 0;
        Array.Clear(Nivel, 0, Nivel.Length);
        Array.Clear(PorTipo, 0, PorTipo.Length);
        Ofertas.Clear();
        Activas.Clear();
        _prox = -1;
    }
}
