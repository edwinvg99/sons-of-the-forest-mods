// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// Las reglas de la base automática, sin nada del juego: energía, reglas del controlador, cintas, máquinas y depósitos. Se prueban aparte.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
namespace Ingenieria;
/// <summary>El orden se guarda en la partida: los nuevos van al final.</summary>
public enum Tipo : byte { Nada, Generador, Eolico, Bateria, Transformador, Fusibles, Interruptor, Controlador, Computadora, Reflector, Sensor, Sirena, Camara, Puerta, Cinta, Almacen, Trituradora, Sierra, Horno, Ensambladora, Bobina, Taladro }
/// <summary>Lo que se puede mandar. Desde GrupoA son las letras que les pone el jugador.</summary>
public enum Dest : byte { Luces, Reflectores, Bombas, Aspersores, Sirenas, Puertas, Cintas, Maquinas, Generadores, Bobinas, Otros, GrupoA, GrupoB, GrupoC, GrupoD }
/// <summary>Lo que se puede medir.</summary>
public enum Var : byte { Bateria, Noche, Hora, Enemigo, Jugador, Lluvia, Viento, Temperatura, Genera, Gasta, Deposito, Cosas }
public enum Marcha : byte { Listo, Andando, SinCorriente, Apagado, SinMaterial, Lleno, SinCombustible, SinReceta }

public sealed class Regla
{
    public Var Que;
    public bool Mayor;
    public short Valor;
    public ushort Item;
    public Dest A;
    public bool Prender = true, Contrario = true;
    public bool Cumple;
    public static bool SiNo(Var v) => v is Var.Noche or Var.Enemigo or Var.Jugador or Var.Lluvia;

    /// <summary>Con un pequeño margen para salir, así no prende y apaga sin parar cuando el valor está justo en el límite.</summary>
    public bool Mirar(float v)
    {
        if (SiNo(Que))
            return Cumple = v > .5f == Mayor;
        float m = !Cumple
        ? 0
        : Que switch { Var.Bateria or Var.Deposito => 3, Var.Hora or Var.Cosas => 0, Var.Genera or Var.Gasta => 5, Var.Viento => 4, _ => 1 };
        return Cumple = Mayor ? v > Valor - m : v < Valor + m;
    }

    public void Escribir(BinaryWriter w)
    {
        w.Write((byte)((int)Que | (Mayor ? 32 : 0) | (Prender ? 64 : 0) | (Contrario ? 128 : 0)));
        w.Write(Valor);
        w.Write(Item);
        w.Write((byte)((int)A | (Cumple ? 128 : 0)));
    }

    public static Regla Leer(BinaryReader r)
    {
        byte b = r.ReadByte();
        var x = new Regla { Que = (Var)(b & 31), Mayor = (b & 32) != 0, Prender = (b & 64) != 0, Contrario = (b & 128) != 0, Valor = r.ReadInt16(), Item = r.ReadUInt16() };
        b = r.ReadByte();
        x.A = (Dest)(b & 127);
        x.Cumple = (b & 128) != 0;
        if (x.Que > Var.Cosas || x.A > Dest.GrupoD)
            throw new InvalidDataException("regla");
        return x;
    }
}
public sealed class Receta { public Tipo Maq; public (int Id, int N)[] Entra, Sale; public float Seg; }
public struct Bulto { public ushort Item; public float En; }

public sealed class Aparato
{
    public ushort Num;
    public Tipo Tipo;
    public float X, Y, Z, Giro;
    public bool Prende = true;
    public sbyte Manda = -1;
    public byte Grupo;
    public Dest A;
    public ushort Elige;
    public float Nivel, Avance;
    public readonly SortedDictionary<int, int> Entra = new(), Sale = new();
    public readonly List<Regla> Reglas = new();
    public readonly List<Bulto> Lleva = new();
    // de momento, no se guarda
    public int Red;
    public bool Corriente;
    public float Da, Viento;
    public Marcha Como;
    public bool Enemigo, Jugador;
    public byte Corte;
    public float Espera;
    public int Veta;
    public Aparato De, Hacia;
    public float EntraEn;
    public bool Activo => Manda >= 0 ? Manda == 1 : Prende;
    public bool Anda => Activo && Corriente;
    public bool EsMaquina =>
        Tipo is Tipo.Trituradora or Tipo.Sierra or Tipo.Horno or Tipo.Ensambladora or Tipo.Taladro;
    public bool Guarda =>
    EsMaquina || Tipo == Tipo.Almacen;
    public bool EsFuente =>
    Tipo is Tipo.Generador or Tipo.Eolico or Tipo.Bateria;
    /// <summary>De dónde saca una cinta.</summary>
    public SortedDictionary<int, int> Listo => Tipo == Tipo.Almacen ? Entra : Sale;
    public Dest Clase =>
        Tipo switch { Tipo.Reflector => Dest.Reflectores, Tipo.Sirena => Dest.Sirenas, Tipo.Puerta => Dest.Puertas, Tipo.Cinta => Dest.Cintas, Tipo.Generador => Dest.Generadores, Tipo.Bobina => Dest.Bobinas, _ => EsMaquina ? Dest.Maquinas : Dest.Otros };
    /// <summary>Lo que trae su propio interruptor. El almacén no usa corriente y la caja de fusibles es la que protege.</summary>
    public bool SeApaga => Tipo is not (Tipo.Nada or Tipo.Almacen or Tipo.Fusibles);
    public bool Toca(Dest d) =>
        d >= Dest.GrupoA ? Grupo == d - Dest.GrupoA + 1 : SeManda && d == Clase;

    public bool SeManda =>
    EsMaquina
    || Tipo is Tipo.Generador or Tipo.Reflector or Tipo.Sirena or Tipo.Puerta or Tipo.Cinta or Tipo.Bobina;
}
/// <summary>Una red de cables: lo que ponen y piden los aparatos del juego, más lo de aquí.</summary>
public sealed class Red { public int Id; public float DaOtro, Pide; public float Da, Carga, Cabe; public bool Falta; }
public struct Orden { public ushort De; public Dest A; public bool Prender; }

public sealed class Motor
{
    public const int MaxReglas = 10, CabeAlmacen = 300, CabeMaquina = 60, MaxAparatos = 220;
    public const float Gen = 250, Eol = 150, BatDa = 150, BatCabe = 72000, Lleno = 900f, Sube = 1.15f, Pierde = .8f, Minimo = .35f, SegTaladro = 45f;
    public const int DeVeta = 50; /// <summary>Cuánta leña gasta el generador: 1 es lo normal. Lo pone quien aloja.</summary>
    public static float Leña = 1;
    public const float LargoCinta = 2f, PorVuelta = .27f;
    public readonly List<Aparato> L = new();
    public readonly List<Orden> Mandos = new();
    public readonly Dictionary<int, Red> Redes = new();
    public List<Receta> Recetas = new();
    private ushort _sigue;
    private readonly Random _az;
    private bool _enlaza = true;
    /// <summary>Cambió algo que los demás tienen que saber.</summary>
    public Action Cambio;
    public Func<Aparato, Var, int, float> Medir = (_, _, _) => 0;
    public Motor(Random az) { _az = az; }

    public Aparato Por(ushort n)
    {
        foreach (var a in L) if (a.Num == n) return a;
        return null;
    }

    public Aparato En(Tipo t, float x, float y, float z)
    {
        foreach (var a in L)
            if (a.Tipo == t && Math.Abs(a.X - x) < .3f && Math.Abs(a.Z - z) < .3f && Math.Abs(a.Y - y) < .6f)
                return a;
        return null;
    }

    public void Vaciar()
    {
        L.Clear();
        Mandos.Clear();
        Redes.Clear();
        _sigue = 0;
        _enlaza = true;
    }

    public Aparato Poner(Tipo t, float x, float y, float z, float giro)
    {
        if (L.Count >= MaxAparatos)
            return null;
        do _sigue++; while (_sigue == 0 || Por(_sigue) != null);
        var a = new Aparato { Num = _sigue, Tipo = t, X = x, Y = y, Z = z, Giro = giro, Prende = t is not (Tipo.Sirena or Tipo.Generador), A = Dest.Luces };
        if (t == Tipo.Generador)
            a.Prende = false;
        L.Add(a);
        _enlaza = true;
        Cambio?.Invoke();
        return a;
    }

    /// <summary>Lo cambiaron de sitio: sigue siendo el mismo, con todo lo que tenía.</summary>
    public void Mudar(Aparato a, float x, float y, float z, float giro)
    {
        a.X = x;
        a.Y = y;
        a.Z = z;
        a.Giro = giro;
        a.Red = 0;
        a.Corriente = false;
        _enlaza = true;
        Cambio?.Invoke();
    }

    /// <summary>Se desarmó. Devuelve lo que tenía adentro.</summary>
    public List<(int Id, int N)> Quitar(Aparato a)
    {
        var r = new List<(int, int)>();
        foreach (var d in new[] { a.Entra, a.Sale })
            foreach (var k in d)
                r.Add((k.Key, k.Value));
        foreach (var b in a.Lleva)
            r.Add((b.Item, 1));
        L.Remove(a);
        _enlaza = true;
        Cambio?.Invoke();
        return r;
    }

    // ---------- energía ----------
    /// <summary>Lo que gasta estando prendido. Lo que solo produce o reparte no gasta.</summary>
    public static float Gasta(Tipo t) =>
        t switch { Tipo.Controlador => 5, Tipo.Computadora => 15, Tipo.Reflector => 40, Tipo.Sensor => 3, Tipo.Sirena => 25, Tipo.Camara => 8, Tipo.Puerta => 20, Tipo.Cinta => 8, Tipo.Trituradora => 90, Tipo.Sierra => 70, Tipo.Horno => 120, Tipo.Ensambladora => 80, Tipo.Bobina => 110, Tipo.Taladro => 100, _ => 0 };

    /// <summary>Reparte la energía de una red: cuánto da cada generador y batería, y si alcanza.</summary>
    public void Energia(Red r, float dt)
    {
        float da = r.DaOtro, sube = 1;
        Aparato fus = null;
        int bat = 0;
        foreach (var a in L)
        {
            if (a.Red != r.Id)
                continue;
            if (a.Tipo == Tipo.Transformador)
            {
                if (a.Activo)
                    sube = Sube;
            }
            else if (a.Tipo == Tipo.Fusibles)
                fus ??= a;
            else if (a.Tipo == Tipo.Bateria && a.Activo)
                bat++;
        }
        foreach (var a in L)
        {
            if (a.Red != r.Id)
                continue;
            if (a.Tipo == Tipo.Eolico)
            {
                a.Da = a.Activo ? Eol * Math.Clamp(a.Viento, 0, 1) * sube : 0;
                da += a.Da;
            }
            else if (a.Tipo == Tipo.Generador)
            {
                bool va = a.Activo && a.Nivel > 0;
                a.Da = va ? Gen * sube : 0;
                if (va)
                {
                    float uso = Leña * Math.Clamp((r.Pide - r.DaOtro) / Gen, Minimo, 1);
                    a.Nivel = Math.Max(0, a.Nivel - dt * uso / Lleno);
                    if (a.Nivel <= 0)
                        Cambio?.Invoke();
                }
                a.Como = !a.Activo ? Marcha.Apagado : a.Nivel > 0 ? Marcha.Andando : Marcha.SinCombustible;
                da += a.Da;
            }
        }
        float falta = r.Pide - da, pone = 0;
        r.Carga = r.Cabe = 0;
        foreach (var a in L)
        {
            if (a.Red != r.Id || a.Tipo != Tipo.Bateria)
                continue;
            a.Da = 0;
            if (!a.Activo)
                continue;
            if (falta > 0)
            {
                float x = Math.Min(Math.Min(falta - pone, BatDa), a.Nivel * BatCabe / Math.Max(dt, .01f));
                if (x > 0)
                {
                    a.Da = x;
                    pone += x;
                    a.Nivel = Math.Max(0, a.Nivel - x * dt / BatCabe);
                }
            }
            else if (falta < 0 && a.Nivel < 1)
                a.Nivel = Math.Min(1, a.Nivel + Math.Min(-falta / bat, BatDa) * Pierde * dt / BatCabe);
            r.Carga += a.Nivel;
            r.Cabe += 1;
        }
        r.Da = da + pone;
        r.Falta = r.Pide > r.Da + .5f;
        if (fus != null)       // en vez de quedarse todo a oscuras, va soltando lo menos importante y lo devuelve cuando alcanza
        {
            fus.Espera += dt;
            if (r.Falta && fus.Corte < Cortes.Length && fus.Espera > 1.5f)
            {
                fus.Corte++;
                fus.Espera = 0;
                Cambio?.Invoke();
            }
            else if (!r.Falta && fus.Corte > 0 && fus.Espera > 15f)
            {
                fus.Corte--;
                fus.Espera = 0;
                Cambio?.Invoke();
            }
        }
    }

    public static readonly Dest[] Cortes = { Dest.Maquinas, Dest.Bobinas, Dest.Cintas, Dest.Reflectores, Dest.Aspersores, Dest.Bombas };

    // ---------- controlador, interruptores y fusibles ----------
    /// <summary>De arriba hacia abajo: si dos reglas mandan lo mismo, gana la de más abajo. El interruptor apagado gana a las reglas, y los fusibles a todos.</summary>
    public void Pensar()
    {
        var van = new Dictionary<(int, Dest), Orden>();
        bool cambio = false;
        foreach (var c in L)
            if (c.Tipo == Tipo.Controlador && c.Corriente && c.Prende && c.Red != 0)
                foreach (var g in c.Reglas)
                {
                    bool antes = g.Cumple, si = g.Mirar(Medir(c, g.Que, g.Item));
                    if (antes != si)
                        cambio = true;
                    if (si)
                        van[(c.Red, g.A)] = new Orden { De = c.Num, A = g.A, Prender = g.Prender };
                    else if (g.Contrario)
                        van[(c.Red, g.A)] = new Orden { De = c.Num, A = g.A, Prender = !g.Prender };
                }
        foreach (var c in L)
            if (c.Tipo == Tipo.Interruptor && !c.Prende && c.Red != 0)
                van[(c.Red, c.A)] = new Orden { De = c.Num, A = c.A, Prender = false };
        foreach (var c in L)
            if (c.Tipo == Tipo.Fusibles && c.Corte > 0 && c.Red != 0)
                for (int i = 0; i < c.Corte; i++)
                    van[(c.Red, Cortes[i])] = new Orden { De = c.Num, A = Cortes[i], Prender = false };
        foreach (var a in L)
        {
            sbyte m = -1;
            if (a.Red != 0
            && (a.SeManda || a.Grupo > 0 && a.Tipo is not (Tipo.Controlador or Tipo.Interruptor or Tipo.Fusibles)))
            {
                if (a.SeManda && van.TryGetValue((a.Red, a.Clase), out var x))
                    m = (sbyte)(x.Prender ? 1 : 0);
                if (a.Grupo > 0
                && van.TryGetValue((a.Red, Dest.GrupoA + a.Grupo - 1), out x)
                && !(m == 0
                && Por(van.TryGetValue((a.Red, a.Clase), out var y) ? y.De : (ushort)0)?.Tipo is Tipo.Fusibles))
                    m = (sbyte)(x.Prender ? 1 : 0);
            }
            if (a.Manda != m)
            {
                a.Manda = m;
                cambio = true;
            }
        }
        var l = van.Values.OrderBy(m => m.De).ThenBy(m => m.A).ToList();
        if (l.Count != Mandos.Count
        || !l.Select(m => (m.De, m.A, m.Prender)).SequenceEqual(Mandos.Select(m => (m.De, m.A, m.Prender))))
        {
            Mandos.Clear();
            Mandos.AddRange(l);
            cambio = true;
        }
        if (cambio)
            Cambio?.Invoke();
    }

    // ---------- cintas y máquinas ----------
    public static int Suma(SortedDictionary<int, int> d)
    {
        int n = 0;
        foreach (var v in d.Values) n += v;
        return n;
    }

    private static void Mas(SortedDictionary<int, int> d, int id, int n)
    {
        d.TryGetValue(id, out int v);
        v += n;
        if (v <= 0)
            d.Remove(id);
        else
            d[id] = v;
    }

    /// <summary>Cuánto de un objeto le cabe. A una máquina solo le entra lo que sabe usar, y sin que un material tape a los otros.</summary>
    public int Cabe(Aparato a, int id)
    {
        if (a.Tipo == Tipo.Almacen)
            return Math.Max(0, CabeAlmacen - Suma(a.Entra));
        if (!a.EsMaquina || a.Tipo == Tipo.Taladro)
            return 0;
        int usa = 0, clases = 1;
        foreach (var r in Suyas(a))
            foreach (var (i, n) in r.Entra) if (i == id)
            {
                usa = Math.Max(usa, n);
                clases = Math.Max(clases, r.Entra.Length);
            }
        if (usa == 0)
            return 0;
        a.Entra.TryGetValue(id, out int hay);
        return Math.Max(0, Math.Max(usa * 2, CabeMaquina / clases) - hay);
    }

    public IEnumerable<Receta> Suyas(Aparato a)
    {
        int k = 0;
        foreach (var r in Recetas)
            if (r.Maq == a.Tipo)
            {
                k++;
                if (a.Tipo != Tipo.Ensambladora || a.Elige == k)
                    yield return r;
            }
    }

    private static bool Alcanza(Aparato a, Receta r)
    {
        foreach (var (i, n) in r.Entra) if (!a.Entra.TryGetValue(i, out int h) || h < n)
            return false;
        return true;
    }

    private void Enlazar()
    {
        _enlaza = false;
        foreach (var c in L)
        {
            if (c.Tipo != Tipo.Cinta)
                continue;
            double g = c.Giro * Math.PI / 180;
            float fx = (float)Math.Sin(g), fz = (float)Math.Cos(g);
            Aparato h = null, d = null;
            float mh = 9, md = 9, en = 0;
            foreach (var o in L)
            {
                if (o == c || Math.Abs(o.Y - c.Y) > 1.3f)
                    continue;
                float hx = o.X - (c.X + fx), hz = o.Z - (c.Z + fz), tx = o.X - (c.X - fx), tz = o.Z - (c.Z - fz);
                if (o.Guarda)
                {
                    float q = (float)Math.Sqrt(hx * hx + hz * hz);
                    if (q < 1.3f && q < mh && o.Tipo != Tipo.Taladro)
                    {
                        mh = q;
                        h = o;
                        en = 0;
                    }
                    q = (float)Math.Sqrt(tx * tx + tz * tz);
                    if (q < 1.3f && q < md)
                    {
                        md = q;
                        d = o;
                    }
                }
                else if (o.Tipo == Tipo.Cinta)
                {
                    double g2 = o.Giro * Math.PI / 180;
                    float ox = (float)Math.Sin(g2), oz = (float)Math.Cos(g2);
                    if (ox * fx + oz * fz < -.6f)
                        continue;
                    float s = Math.Clamp(-(hx * ox + hz * oz), -1, .8f), px = hx + ox * s, pz = hz + oz * s, q = (float)Math.Sqrt(px * px + pz * pz);
                    if (q < .75f && q + .2f < mh)
                    {
                        mh = q + .2f;
                        h = o;
                        en = (s + 1) / 2;
                    }
                }
            }
            c.Hacia = h;
            c.De = d == h ? null : d;
            c.EntraEn = en;
        }
    }

    private static bool Hueco(Aparato c, float en)
    {
        foreach (var b in c.Lleva)
            if (Math.Abs(b.En - en) < PorVuelta - .02f)
                return false;
        return c.Lleva.Count < 4;
    }

    public void Mover(float dt)
    {
        if (_enlaza) Enlazar();
        foreach (var a in L)
        {
            if (a.Tipo == Tipo.Cinta)
            {
                a.Como = !a.Activo ? Marcha.Apagado : !a.Corriente ? Marcha.SinCorriente : Marcha.Andando;
                if (a.Como != Marcha.Andando)
                    continue;
                float paso = dt * 1.1f / LargoCinta, tope = 1.0001f;
                a.Lleva.Sort((p, q) => q.En.CompareTo(p.En));
                bool quieto = false;
                for (int i = 0; i < a.Lleva.Count; i++)
                {
                    var b = a.Lleva[i];
                    float n = Math.Min(b.En + paso, Math.Max(b.En, tope));
                    if (n >= 1)
                    {
                        var h = a.Hacia;
                        if (h != null && (h.Tipo == Tipo.Cinta ? Hueco(h, a.EntraEn) : Cabe(h, b.Item) > 0))
                        {
                            if (h.Tipo == Tipo.Cinta)
                                h.Lleva.Add(new Bulto { Item = b.Item, En = a.EntraEn });
                            else
                                Mas(h.Entra, b.Item, 1);
                            a.Lleva.RemoveAt(i--);
                            continue;
                        }
                        n = 1;
                        quieto = true;
                    }
                    b.En = n;
                    a.Lleva[i] = b;
                    tope = n - PorVuelta;
                }
                if (quieto && a.Lleva.Count >= 4)
                    a.Como = Marcha.Lleno;
                if (a.De != null && Hueco(a, 0) && a.De.Listo.Count > 0)
                {
                    int k = Sacar(a, a.De);
                    if (k != 0)
                    {
                        Mas(a.De.Listo, k, -1);
                        a.Lleva.Add(new Bulto { Item = (ushort)k, En = 0 });
                    }
                }
            }
            else if (a.EsMaquina) Trabajar(a, dt);
        }
    }

    /// <summary>Qué toma la cinta: lo que se le eligió; si no se le eligió nada, lo que le sirva a donde va.</summary>
    private int Sacar(Aparato c, Aparato de)
    {
        if (c.Elige != 0)
            return de.Listo.ContainsKey(c.Elige) ? c.Elige : 0;
        var f = c;
        for (int i = 0; i < 40 && f.Hacia != null && f.Hacia.Tipo == Tipo.Cinta; i++)
            f = f.Hacia;
        var h = f.Hacia;
        if (h == null || h.Tipo == Tipo.Cinta)
            return de.Listo.Count > 0 && h != null ? de.Listo.Keys.First() : 0;
        foreach (var k in de.Listo.Keys)
            if (Cabe(h, k) > c.Lleva.Count(b => b.Item == k))
                return k;
        return 0;
    }

    private void Trabajar(Aparato a, float dt)
    {
        if (!a.Activo)
        {
            a.Como = Marcha.Apagado;
            return;
        }
        if (Suma(a.Sale) >= CabeMaquina)
        {
            a.Como = Marcha.Lleno;
            return;
        }
        if (a.Tipo == Tipo.Taladro)
        {
            if (!a.Corriente)
            {
                a.Como = Marcha.SinCorriente;
                return;
            }
            a.Como = Marcha.Andando;
            a.Avance += dt / SegTaladro;
            if (a.Avance >= 1)
            {
                a.Avance = 0;
                Mas(a.Sale, a.Veta != 0 && _az.Next(100) < DeVeta ? a.Veta : _az.Next(4) == 0 ? 640 : 476, 1);
            }
            return;
        }
        if (a.Tipo == Tipo.Ensambladora && !Suyas(a).Any())
        {
            a.Como = Marcha.SinReceta;
            return;
        }
        Receta r = null;
        foreach (var x in Suyas(a))
            if (Alcanza(a, x))
            {
                r = x;
                break;
            }
        if (r == null)
        {
            a.Como = Marcha.SinMaterial;
            a.Avance = 0;
            return;
        }
        if (!a.Corriente)
        {
            a.Como = Marcha.SinCorriente;
            return;
        }
        a.Como = Marcha.Andando;
        a.Avance += dt / r.Seg;
        if (a.Avance < 1)
            return;
        a.Avance = 0;
        foreach (var (i, n) in r.Entra) Mas(a.Entra, i, -n);
        foreach (var (i, n) in r.Sale) Mas(a.Sale, i, n);
    }

    // ---------- lo que hace un jugador ----------
    /// <summary>Mete hasta n. Devuelve cuántos entraron.</summary>
    public int Meter(Aparato a, int id, int n)
    {
        n = Math.Min(n, Cabe(a, id));
        if (n <= 0)
            return 0;
        Mas(a.Entra, id, n);
        return n;
    }

    public int Sacar(Aparato a, bool salida, int id, int n)
    {
        var d = salida ? a.Sale : a.Entra;
        if (!d.TryGetValue(id, out int h))
            return 0;
        n = Math.Min(n, h);
        if (n <= 0)
            return 0;
        Mas(d, id, -n);
        return n;
    }

    /// <summary>Leña y licor. Devuelve cuántos gastó.</summary>
    public int Cargar(Aparato a, int id, int n)
    {
        float c = Combustible(id);
        if (a.Tipo != Tipo.Generador || c <= 0)
            return 0;
        int k = 0;
        while (k < n && a.Nivel < .999f && a.Nivel + c <= 1.02f)
        {
            a.Nivel = Math.Min(1, a.Nivel + c);
            k++;
        }
        if (k > 0)
            Cambio?.Invoke();
        return k;
    }

    /// <summary>Lo que queman otros mods míos (el carbón de Minerales): objeto y cuánto llena.</summary>
    public static readonly Dictionary<int, float> Otros = new();
    public static float Combustible(int id) =>
        id switch { 392 => .01f, 395 => .035f, 78 => .16f, 414 => .1f, 390 => .0005f, _ => Otros.TryGetValue(id, out var c) ? c : 0 };

    public void Elegir(Aparato a, ushort k)
    {
        if (a.Elige == k)
            return;
        if (a.Tipo == Tipo.Ensambladora)
        {
            foreach (var x in a.Entra.ToList())
            {
                Mas(a.Sale, x.Key, x.Value);
            }
            a.Entra.Clear();
            a.Avance = 0;
        }
        a.Elige = k;
        Cambio?.Invoke();
    }

    public void Enlaces() => _enlaza = true;

    // ---------- guardar y compartir ----------
    private static void Cosas(BinaryWriter w, SortedDictionary<int, int> d)
    {
        w.Write((byte)Math.Min(d.Count, 255));
        int k = 0;
        foreach (var x in d)
        {
            if (k++ >= 255)
                break;
            w.Write((ushort)x.Key);
            w.Write((ushort)Math.Min(x.Value, 65535));
        }
    }

    private static void Cosas(BinaryReader r, SortedDictionary<int, int> d)
    {
        d.Clear();
        for (int n = r.ReadByte(); n > 0; n--)
        {
            int k = r.ReadUInt16(), v = r.ReadUInt16();
            if (v > 0)
                d[k] = v;
        }
    }

    /// <summary>«todo» es para guardar: con lo que hay adentro. A los invitados les va sin eso y lo piden al abrir cada uno.</summary>
    public byte[] Bytes(bool todo)
    {
        var m = new MemoryStream();
        var w = new BinaryWriter(m);
        w.Write((byte)1);
        w.Write(todo);
        w.Write(_sigue);
        w.Write((ushort)L.Count);
        foreach (var a in L)
        {
            w.Write(a.Num);
            w.Write((byte)a.Tipo);
            w.Write(a.X);
            w.Write(a.Y);
            w.Write(a.Z);
            w.Write((ushort)(((a.Giro % 360 + 360) % 360) * 100));
            w.Write((byte)((a.Prende ? 1 : 0) | (a.Manda + 1) << 1 | a.Grupo << 3));
            w.Write((byte)a.A);
            w.Write(a.Elige);
            w.Write((ushort)(Math.Clamp(a.Nivel, 0, 1) * 65535));
            w.Write((byte)(a.Corte | a.Reglas.Count << 4));
            foreach (var g in a.Reglas)
                g.Escribir(w);
            if (todo)
            {
                w.Write(a.Avance);
                Cosas(w, a.Entra);
                Cosas(w, a.Sale);
                w.Write((byte)a.Lleva.Count);
                foreach (var b in a.Lleva)
                {
                    w.Write(b.Item);
                    w.Write((byte)(Math.Clamp(b.En, 0, 1) * 250));
                }
            }
        }
        w.Write((byte)Math.Min(255, Mandos.Count));
        foreach (var x in Mandos.Take(255))
        {
            w.Write(x.De);
            w.Write((byte)((int)x.A | (x.Prender ? 128 : 0)));
        }
        return m.ToArray();
    }

    public bool Leer(byte[] b)
    {
        var viejo = L.ToDictionary(a => a.Num);
        try
        {
            var r = new BinaryReader(new MemoryStream(b));
            if (r.ReadByte() != 1)
                return false;
            bool todo = r.ReadBoolean();
            ushort sigue = r.ReadUInt16();
            var l = new List<Aparato>();
            for (int n = r.ReadUInt16(); n > 0; n--)
            {
                ushort num = r.ReadUInt16();
                var t = (Tipo)r.ReadByte();
                if (t == 0 || t > Tipo.Taladro)
                    return false;
                if (todo || !viejo.TryGetValue(num, out var a) || a.Tipo != t)
                    a = new Aparato { Num = num, Tipo = t };
                a.X = r.ReadSingle();
                a.Y = r.ReadSingle();
                a.Z = r.ReadSingle();
                a.Giro = r.ReadUInt16() / 100f;
                byte f = r.ReadByte();
                a.Prende = (f & 1) != 0;
                a.Manda = (sbyte)((f >> 1 & 3) - 1);
                a.Grupo = (byte)(f >> 3);
                a.A = (Dest)r.ReadByte();
                a.Elige = r.ReadUInt16();
                a.Nivel = r.ReadUInt16() / 65535f;
                f = r.ReadByte();
                a.Corte = (byte)(f & 15);
                a.Reglas.Clear();
                for (int k = f >> 4; k > 0; k--)
                    a.Reglas.Add(Regla.Leer(r));
                if (todo)
                {
                    a.Avance = r.ReadSingle();
                    Cosas(r, a.Entra);
                    Cosas(r, a.Sale);
                    a.Lleva.Clear();
                    for (int k = r.ReadByte(); k > 0; k--)
                        a.Lleva.Add(new Bulto { Item = r.ReadUInt16(), En = r.ReadByte() / 250f });
                }
                l.Add(a);
            }
            var ma = new List<Orden>();
            for (int n = r.ReadByte(); n > 0; n--)
            {
                ushort de = r.ReadUInt16();
                byte f = r.ReadByte();
                ma.Add(new Orden { De = de, A = (Dest)(f & 127), Prender = (f & 128) != 0 });
            }
            L.Clear();
            L.AddRange(l);
            Mandos.Clear();
            Mandos.AddRange(ma);
            _sigue = sigue;
            _enlaza = true;
            return true;
        }
        catch (Exception e) when (e is EndOfStreamException or InvalidDataException) { return false; }
    }

    /// <summary>Lo que cambia a cada rato, por tandas que caben en un paquete: marcha, nivel y lo que va en las cintas.</summary>
    public List<byte[]> Vivo(int max = 420)
    {
        var l = new List<byte[]>();
        MemoryStream m = null;
        BinaryWriter w = null;
        foreach (var a in L)
        {
            if (m == null || m.Length > max)
            {
                if (m != null)
                    l.Add(m.ToArray());
                m = new MemoryStream();
                w = new BinaryWriter(m);
            }
            w.Write(a.Num);
            w.Write((byte)((int)a.Como | (a.Corriente ? 16 : 0) | (a.Enemigo ? 32 : 0) | (a.Jugador ? 64 : 0) | (a.Lleva.Count > 0 ? 128 : 0)));
            w.Write((byte)Math.Round(Math.Clamp(a.EsMaquina ? a.Avance : a.Nivel, 0, 1) * 255));
            if (a.Lleva.Count > 0)
            {
                w.Write((byte)a.Lleva.Count);
                foreach (var b in a.Lleva)
                {
                    w.Write(b.Item);
                    w.Write((byte)(Math.Clamp(b.En, 0, 1) * 250));
                }
            }
        }
        if (m != null && m.Length > 0) l.Add(m.ToArray());
        return l;
    }

    public void LeerVivo(byte[] b)
    {
        try
        {
            var s = new MemoryStream(b);
            var r = new BinaryReader(s);
            while (s.Position < s.Length)
            {
                var a = Por(r.ReadUInt16());
                byte f = r.ReadByte(), v = r.ReadByte();
                if (a != null)
                {
                    a.Como = (Marcha)(f & 15);
                    a.Corriente = (f & 16) != 0;
                    a.Enemigo = (f & 32) != 0;
                    a.Jugador = (f & 64) != 0;
                    if (a.EsMaquina)
                        a.Avance = v / 255f;
                    else
                        a.Nivel = v / 255f;
                    a.Lleva.Clear();
                }
                if ((f & 128) == 0)
                    continue;
                for (int n = r.ReadByte(); n > 0; n--)
                {
                    var x = new Bulto { Item = r.ReadUInt16(), En = r.ReadByte() / 250f };
                    a?.Lleva.Add(x);
                }
            }
        }
        catch (EndOfStreamException) { }
    }

    public byte[] Contenido(Aparato a)
    {
        var m = new MemoryStream();
        var w = new BinaryWriter(m);
        Cosas(w, a.Entra);
        Cosas(w, a.Sale);
        return m.ToArray();
    }

    public static void LeerContenido(Aparato a, byte[] b)
    {
        try
        {
            var r = new BinaryReader(new MemoryStream(b));
            Cosas(r, a.Entra);
            Cosas(r, a.Sale);
        }
        catch (EndOfStreamException) { }
    }
}
