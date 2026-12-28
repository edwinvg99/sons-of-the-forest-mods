// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// El motor del huerto: solo cuentas, sin nada del juego, para poder probarlo fuera de él. Fichas de cultivo, parcelas, suelo, plagas, variedades, crecimiento y guardado.
using System;
using System.Collections.Generic;
using System.IO;
namespace Agricultura;

/// <summary>Todo lo que distingue a un cultivo de otro son datos.</summary>
public sealed class Ficha
{
    public byte Id;
    public string Es, En;
    public float Dias;
    public int Min, Max;
    /// <summary>Días que aguanta el agua de una parcela llena, con clima normal.</summary>
    public float Sed = 2f;
    /// <summary>Rapidez en primavera, verano, otoño e invierno.</summary>
    public float[] Epoca = { 1.15f, 1.05f, .8f, .12f };
    /// <summary>Avance (0 a 1) en el que empieza cada etapa. La última es la madura.</summary>
    public float[] Etapas = { 0f, .18f, .5f, 1f };
    /// <summary>Los de la misma familia comparten plagas: repetirlos cansa la tierra. 1 pastos, 2 solanáceas, 3 calabazas, 4 legumbres, 5 raíces, 6 bulbos.</summary>
    public byte Familia;
    /// <summary>Nutrientes que saca de la tierra de la siembra a la cosecha. El fríjol los pone.</summary>
    public float Gasta = .3f;
    /// <summary>Entre qué acidez está a gusto.</summary>
    public float PhMin = 5.8f, PhMax = 7f;
}
/// <summary>Lo que el huerto necesita saber del mundo: 0 primavera, 1 verano, 2 otoño, 3 invierno.</summary>
public struct Clima { public int Estacion; public bool Llueve; }
public enum Clase : byte { Bancal = 0, Compostera = 1, Bidon = 2, Deposito = 3, Aspersor = 4, Bomba = 5, Control = 6, Invernadero = 7, Silo = 8, Secadero = 9, Semillero = 10, Cosechadora = 11 }
public enum Plaga : byte { Nada = 0, Hongo = 1, Pulgon = 2, Maleza = 3 }
public enum Abono : byte { Nada = 0, Compost = 1, Ceniza = 2, Hueso = 3 }

/// <summary>Cómo está un aspersor, una bomba o una cosechadora. Lo decide el anfitrión y los demás lo ven.</summary>
public enum Marcha : byte { Apagado = 0, Listo = 1, Andando = 2, SinAgua = 3, SinSilo = 4, Lleno = 5 }

/// <summary>Una parcela labrada, o un aparato del huerto (compostera, bidón, aspersor, invernadero…), que se guarda y se comparte igual.</summary>
public sealed class Parcela
{
    public ushort Num;                   // con qué número la nombran los jugadores entre sí; no se guarda
    public Clase Tipo;
    public float X, Y, Z, Giro;          // centro en el mundo y giro en grados
    public float Nx, Nz;                 // hacia dónde se inclina el suelo (normal)
    public byte Labrado;                 // golpes de azada, de 1 a Motor.Golpes
    public byte Cultivo;                 // 0: vacía
    public double Avance, Revisada;      // 0 a 1, y la hora del juego de la última cuenta
    public double Agua = .6, Salud = 1;  // 0 a 1. En el bidón, Agua es lo lleno que está
    public bool Muerta;                  // se secó: hay que limpiarla
    public double Nutri = .7, Materia = .5, Ph = 6.4;   // la tierra. En la compostera: Nutri son los restos frescos y Materia el compost hecho
    public byte Anterior, Repite;        // el último cultivo, y cuántas veces seguidas se repitió la familia
    public Plaga Plaga;
    public double Mal;   // qué la ataca y qué tan fuerte, de 0 a 1
    public ushort Genes;                 // la variedad sembrada
    public double Riesgo = -1;           // hora de la última revisión de plagas; solo la usa el anfitrión y no se guarda
    /// <summary>¿Está dentro de un invernadero? Sale de los invernaderos que hay; no se guarda.</summary>
    public bool Bajo;
    /// <summary>Lo guardado. En el silo, cuántos frutos hay de cada cultivo (del 1 al 9). En el secadero, lo mismo con lo que se está secando, y en el 0 lo ya seco. En el semillero, de a tres: cultivo y variedad en dos, y cuántas semillas.</summary>
    public byte[] Cosas;
    public bool Almacena => Tipo is Clase.Silo or Clase.Secadero or Clase.Semillero;
    /// <summary>En un aspersor, una bomba, un control o una cosechadora, el estado va donde las matas llevan el último cultivo; en el control, además, el umbral va en las repeticiones, y en la cosechadora, si vuelve a sembrar (1) o no (0).</summary>
    public Marcha Como { get => (Marcha)Anterior; set => Anterior = (byte)value; }
    public bool EsAparato => Tipo != Clase.Bancal;
    public bool Guarda => Tipo is Clase.Bidon or Clase.Deposito;
    public bool Lista => Tipo == Clase.Bancal && Labrado >= Motor.Golpes;
    public bool Madura => Cultivo != 0 && !Muerta && Avance >= 1;

    /// <summary>Copia el estado de otra, sin moverla ni cambiarle el número.</summary>
    public void Tomar(Parcela q)
    {
        Tipo = q.Tipo;
        Labrado = q.Labrado;
        Cultivo = q.Cultivo;
        Avance = q.Avance;
        Agua = q.Agua;
        Salud = q.Salud;
        Muerta = q.Muerta;
        Nutri = q.Nutri;
        Materia = q.Materia;
        Ph = q.Ph;
        Anterior = q.Anterior;
        Repite = q.Repite;
        Plaga = q.Plaga;
        Mal = q.Mal;
        Genes = q.Genes;
        Revisada = q.Revisada;
        Cosas = (byte[])q.Cosas?.Clone();
    }
}

/// <summary>Una variedad son cuatro cualidades de 0 a 5: cuánto rinde, qué tan rápido crece, cuánto aguanta el frío y cuánto las plagas. Se heredan en la semilla.</summary>
public static class Genes
{
    public const int Rinde = 0, Rapida = 1, Frio = 2, Sana = 3, Cuantos = 4, Max = 5;
    public static int De(ushort g, int i) => Math.Min(Max, g >> 3 * i & 7);
    public static ushort Con(ushort g, int i, int v) => (ushort)(g & ~(7 << 3 * i) | Math.Clamp(v, 0, Max) << 3 * i);

    public static int Suma(ushort g)
    {
        int s = 0;
        for (int i = 0; i < Cuantos; i++) s += De(g, i);
        return s;
    }

    public static ushort Limpios(ushort g)
    {
        ushort r = 0;
        for (int i = 0; i < Cuantos; i++)
            r = Con(r, i, De(g, i));
        return r;
    }
}

/// <summary>Las cuentas del huerto: cuánto ha dado cada cultivo, y cuánto se recogió cada día de las últimas dos semanas.</summary>
public sealed class Libro
{
    public const int Dias = 14, Largo = 40 + 16 + 4 + Dias * 2;
    public readonly uint[] Frutos = new uint[10];
    public uint Cosechas, Maquina, Perdidas, Secos;
    public int Dia;
    public readonly ushort[] PorDia = new ushort[Dias];
    /// <summary>Sube con cada cambio; no se guarda.</summary>
    public int Cambios { get; private set; }

    /// <summary>Corre los días: el último de la fila siempre es hoy.</summary>
    public void Hoy(double hora)
    {
        if (!(hora >= 0 && hora < 1e8))
            return;
        int d = (int)(hora / 24);
        if (d == Dia)
            return;
        int van = d - Dia;
        Dia = d;
        if (van < 0)
            return;
        for (int i = 0; i < Dias; i++)
            PorDia[i] = i + van < Dias ? PorDia[i + van] : (ushort)0;
    }

    public void Anotar(byte cultivo, int n, double hora, bool maquina)
    {
        if (cultivo < 1 || cultivo > 9 || n <= 0)
            return;
        Hoy(hora);
        Frutos[cultivo] += (uint)n;
        Cosechas++;
        if (maquina)
            Maquina += (uint)n;
        PorDia[Dias - 1] = (ushort)Math.Min(65535, PorDia[Dias - 1] + n);
        Cambios++;
    }

    public void Perdio()
    {
        Perdidas++;
        Cambios++;
    }

    public void Seco(int n)
    {
        Secos += (uint)n;
        Cambios++;
    }

    public void Vaciar()
    {
        Array.Clear(Frutos);
        Array.Clear(PorDia);
        Cosechas = Maquina = Perdidas = Secos = 0;
        Dia = 0;
        Cambios++;
    }

    public void Escribir(BinaryWriter w)
    {
        foreach (var f in Frutos)
            w.Write(f);
        w.Write(Cosechas);
        w.Write(Maquina);
        w.Write(Perdidas);
        w.Write(Secos);
        w.Write(Dia);
        foreach (var d in PorDia)
            w.Write(d);
    }

    public void Leer(BinaryReader r)
    {
        for (int i = 0; i < Frutos.Length; i++)
            Frutos[i] = r.ReadUInt32();
        Cosechas = r.ReadUInt32();
        Maquina = r.ReadUInt32();
        Perdidas = r.ReadUInt32();
        Secos = r.ReadUInt32();
        Dia = r.ReadInt32();
        for (int i = 0; i < Dias; i++)
            PorDia[i] = r.ReadUInt16();
    }
}

public sealed class Motor
{
    public const float Lado = 1.5f, Paso = 1.55f;
    public const byte Golpes = 3, Version = 5;
    public const int Tope = 400;
    public static readonly Ficha[] Fichas = {
        new() { Id = 1, Es = "Maíz", En = "Corn", Dias = 3f, Min = 3, Max = 6, Sed = 2.2f, Familia = 1, Gasta = .36f },
        new() { Id = 2, Es = "Papa", En = "Potato", Dias = 2.5f, Min = 4, Max = 7, Sed = 2.6f, Epoca = new[] { 1.1f, .95f, 1f, .55f }, Familia = 2, Gasta = .26f, PhMin = 4.8f, PhMax = 6.3f },
        new() { Id = 3, Es = "Tomate", En = "Tomato", Dias = 3f, Min = 5, Max = 8, Sed = 1.6f, Epoca = new[] { 1.05f, 1.2f, .7f, .08f }, Familia = 2, Gasta = .34f, PhMin = 5.9f },
        new() { Id = 4, Es = "Ahuyama", En = "Pumpkin", Dias = 4.5f, Min = 2, Max = 3, Sed = 2f, Epoca = new[] { 1f, 1.1f, 1.1f, .1f }, Familia = 3, Gasta = .34f },
        new() { Id = 5, Es = "Caña", En = "Sugarcane", Dias = 5f, Min = 5, Max = 7, Sed = 1.8f, Epoca = new[] { 1.05f, 1.25f, .75f, .06f }, Familia = 1, Gasta = .4f, PhMin = 5.4f, PhMax = 7.5f },
        new() { Id = 6, Es = "Fríjol", En = "Beans", Dias = 2.6f, Min = 4, Max = 7, Sed = 2.2f, Epoca = new[] { 1.1f, 1.1f, .85f, .08f }, Familia = 4, Gasta = -.3f, PhMin = 5.9f, PhMax = 7.3f },
        new() { Id = 7, Es = "Zanahoria", En = "Carrot", Dias = 2.2f, Min = 4, Max = 6, Sed = 2.4f, Epoca = new[] { 1.1f, .8f, 1.15f, .45f }, Familia = 5, Gasta = .18f },
        new() { Id = 8, Es = "Ají", En = "Chili pepper", Dias = 3.2f, Min = 5, Max = 8, Sed = 2.5f, Epoca = new[] { .95f, 1.25f, .7f, .05f }, Familia = 2, Gasta = .26f, PhMin = 5.9f },
        new() { Id = 9, Es = "Cebolla", En = "Onion", Dias = 2.8f, Min = 3, Max = 6, Sed = 2.8f, Epoca = new[] { 1.1f, .85f, 1.1f, .6f }, Familia = 6, Gasta = .2f, PhMin = 5.9f, PhMax = 7.2f } };
    public static Ficha De(byte id) => id >= 1 && id <= Fichas.Length ? Fichas[id - 1] : null;
    /// <summary>Cuánto más rápido se seca la tierra en cada estación.</summary>
    public static readonly float[] Seca = { .9f, 1.5f, .8f, .45f };
    public const double LluviaLlena = 2.5, DiasSinAgua = 3.5, DiasSanar = 1.2, Poca = .2, Cansada = .3, Vecina = 2.4;

    public readonly List<Parcela> Parcelas = new();
    private readonly Dictionary<ushort, Parcela> _num = new();
    private ushort _ultimo;
    /// <summary>Multiplica la rapidez de crecimiento.</summary>
    public double Ritmo = 1;
    /// <summary>Si es falso, la tierra nunca se seca.</summary>
    public bool ConSed = true;
    /// <summary>Si es falso, la tierra no se cansa ni importa la acidez.</summary>
    public bool ConSuelo = true;
    public bool ConPlagas = true;
    /// <summary>Si es falso, los aspersores riegan sin gastar agua de ningún lado.</summary>
    public bool ConDeposito = true;
    /// <summary>Cuánto ha dado el huerto.</summary>
    public readonly Libro Libro = new();
    private string _futuro;              // un huerto guardado por una versión más nueva: no se toca y se vuelve a guardar igual
    public bool DeOtraVersion => _futuro != null;

    public Parcela Agregar(Parcela p, ushort num = 0)
    {
        if (p.Almacena)
            p.Cosas = Limpias(p.Tipo, p.Cosas);
        if (num == 0)
        {
            do _ultimo++; while (_ultimo == 0 || _num.ContainsKey(_ultimo));
            num = _ultimo;
        }
        p.Num = num;
        _num[num] = p;
        Parcelas.Add(p);
        if (p.Tipo == Clase.Invernadero)
            Techos();
        else
            p.Bajo = Techada(p.X, p.Y, p.Z);
        return p;
    }

    public void Quitar(Parcela p)
    {
        Parcelas.Remove(p);
        _num.Remove(p.Num);
        if (p.Tipo == Clase.Invernadero) Techos();
    }

    /// <summary>Lo cambiaron de sitio: sigue siendo el mismo, con todo lo que tenía.</summary>
    public void Mudar(Parcela p, float x, float y, float z, float giro)
    {
        p.X = x;
        p.Y = y;
        p.Z = z;
        p.Giro = giro;
        if (p.Tipo == Clase.Invernadero)
            Techos();
        else
            p.Bajo = Techada(x, y, z);
    }

    public Parcela PorNum(ushort n) => _num.TryGetValue(n, out var p) ? p : null;

    public void Vaciar()
    {
        Parcelas.Clear();
        _num.Clear();
        Libro.Vaciar();
    }

    /// <summary>De 0 (recién sembrada) a 3 (madura); -1 si no hay nada que mostrar.</summary>
    public static int Etapa(Parcela p)
    {
        var f = De(p.Cultivo);
        if (f == null)
            return -1;
        int e = 0;
        while (e + 1 < f.Etapas.Length && p.Avance >= f.Etapas[e + 1] - 1e-9)
            e++;
        return e;
    }

    /// <summary>Cuánto lleva dentro de su etapa, de 0 a 1.</summary>
    public static float Dentro(Parcela p)
    {
        var f = De(p.Cultivo);
        int e = Etapa(p);
        if (e < 0 || e + 1 >= f.Etapas.Length)
            return 1f;
        return (float)Math.Clamp((p.Avance - f.Etapas[e]) / (f.Etapas[e + 1] - f.Etapas[e]), 0, 1);
    }

    // ---------- la tierra ----------
    /// <summary>La tierra virgen no es igual en todas partes: cambia de a poco de un sitio a otro, y siempre igual en el mismo sitio.</summary>
    public static (double Nutri, double Materia, double Ph) Natural(float x, float z) =>
        (.55 + .3 * Ruido(x, z, 11), .35 + .3 * Ruido(x, z, 23), 5.2 + 2.1 * Ruido(x, z, 37));

    private static double Ruido(float x, float z, int s)
    {
        double u = x / 28.0, v = z / 28.0;
        int i = (int)Math.Floor(u), j = (int)Math.Floor(v);
        u -= i;
        v -= j;
        u = u * u * (3 - 2 * u);
        v = v * v * (3 - 2 * v);
        double H(int a, int b)
        {
            unchecked
            {
                uint h = (uint)a * 374761393u + (uint)b * 668265263u + (uint)s * 2246822519u;
                h = (h ^ h >> 13) * 1274126177u;
                h ^= h >> 16;
                return (h & 0xFFFF) / 65535.0;
            }
        }
        return (H(i, j) * (1 - u) + H(i + 1, j) * u) * (1 - v) + (H(i, j + 1) * (1 - u) + H(i + 1, j + 1) * u) * v;
    }

    public static void Virgen(Parcela p) => (p.Nutri, p.Materia, p.Ph) = Natural(p.X, p.Z);

    /// <summary>Qué tan a gusto está con la acidez: 1 es bien.</summary>
    public static double Acidez(Ficha f, double ph)
    {
        double d = ph < f.PhMin ? f.PhMin - ph : ph > f.PhMax ? ph - f.PhMax : 0;
        return 1 - .35 * Math.Min(1, d / 1.2);
    }

    /// <summary>Con qué rapidez crece por la tierra que tiene: 1 es lo normal.</summary>
    public double Tierra(Ficha f, Parcela p) =>
        !ConSuelo ? 1 : (p.Nutri >= Cansada ? 1 : .45 + .55 * p.Nutri / Cansada) * Acidez(f, p.Ph);

    /// <summary>Cuánto da por la tierra que tiene: 1 es lo normal, y hasta 1.2 si está muy bien abonada.</summary>
    public double Fertil(Ficha f, Parcela p) =>
        !ConSuelo
        ? 1
        : (.6 + .4 * Math.Min(1, p.Nutri / .32) + .2 * Math.Clamp((p.Nutri - .55) / .3, 0, 1)) * Acidez(f, p.Ph);

    public static double Epoca(Ficha f, int estacion, ushort genes)
    {
        double v = f.Epoca[estacion & 3];
        return v < .7 ? v + (.7 - v) * .12 * Genes.De(genes, Genes.Frio) : v;
    }

    /// <summary>Con qué rapidez crece ahora mismo por la época, el agua y la variedad: 1 es lo normal.</summary>
    public static double Rapidez(Ficha f, double agua, int estacion, ushort genes = 0) =>
        Epoca(f, estacion, genes) * (1 + .05 * Genes.De(genes, Genes.Rapida)) * (agua >= Poca ? 1 : .2 + .8 * agua / Poca);

    /// <summary>Pone al día una parcela según las horas del juego que pasaron. Da igual si pasaron de a poco o de golpe (al dormir, al estar lejos).</summary>
    public void Crecer(Parcela p, double hora, Clima c)
    {
        if (p.Bajo)
        {
            c.Estacion = 0;
            c.Llueve = false;
        }     // en el invernadero siempre es primavera y no llueve
        double van = hora - p.Revisada;
        p.Revisada = hora;
        if (van <= 0 || double.IsNaN(van))
            return;
        if (van > 24 * 60)
            van = 24 * 60;     // si alguien atrasa el reloj, no se pierde lo crecido
        if (p.Tipo != Clase.Bancal)
        {
            Aparato(p, van, c);
            return;
        }
        var f = De(p.Cultivo);
        int e = c.Estacion & 3;
        if (!ConPlagas && p.Plaga != 0)
        {
            p.Plaga = 0;
            p.Mal = 0;
        }
        double cambio = c.Llueve ? 1 / LluviaLlena : -Seca[e] / 24 / (f?.Sed ?? 3f);
        if (!ConSed)
        {
            p.Agua = 1;
            cambio = 0;
        }
        while (van > 0)
        {
            double t = Math.Min(van, .5), d = t / 24;
            van -= t;
            double antes = p.Agua;
            p.Agua = Math.Clamp(antes + cambio * t * (cambio > 0
            ? 1
            : (ConSuelo ? 1.3 - .6 * p.Materia : 1) * (p.Plaga == Plaga.Maleza ? 1 + .3 * p.Mal : 1)), 0, 1);
            double medio = (antes + p.Agua) / 2;
            if (ConSuelo)
            {
                double s = d * Ritmo;
                p.Materia = Math.Max(0, p.Materia - .006 * s);
                double sube = .05 * p.Materia * s;
                if (p.Cultivo == 0 && p.Nutri < .6)
                    sube += .05 * s;
                if (p.Plaga == Plaga.Maleza)
                    sube -= .04 * p.Mal * s;
                p.Nutri = Math.Clamp(p.Nutri + sube, 0, 1);
            }     // la materia orgánica alimenta de a poco, y la tierra en descanso se recupera sola
            if (p.Plaga != 0 && !p.Muerta)
                Enferma(p, d, e, medio);
            if (f == null || p.Muerta)
                continue;
            bool mal = p.Plaga is Plaga.Hongo or Plaga.Pulgon && p.Mal > .15;
            if (p.Avance < 1)
            {
                double a = Math.Min(1 - p.Avance, d / f.Dias * Ritmo * Rapidez(f, medio, e, p.Genes) * Tierra(f, p) * (p.Plaga != 0 ? 1 - .4 * p.Mal : 1));
                p.Avance += a;
                if (1 - p.Avance < 1e-12)
                    p.Avance = 1;
                if (ConSuelo)
                    p.Nutri = Math.Clamp(p.Nutri - a * f.Gasta * (f.Gasta > 0 ? 1 + .08 * p.Repite : 1), 0, 1);
            }
            if (p.Agua <= 0)
                p.Salud -= d / DiasSinAgua * (p.Avance >= 1 ? .5 : 1);
            if (mal)
                p.Salud -= d * .35 * p.Mal;
            else if (p.Agua > 0 && medio > Poca)
                p.Salud = Math.Min(1, p.Salud + d / DiasSanar);
            if (p.Salud <= 0)
            {
                p.Salud = 0;
                p.Muerta = true;
                Libro.Perdio();
                if (p.Plaga != Plaga.Maleza)
                {
                    p.Plaga = 0;
                    p.Mal = 0;
                }
            }
        }
    }

    /// <summary>Cómo avanza sola una plaga. El hongo se va si la tierra se seca un poco; al pulgón lo mata el frío; la maleza solo crece.</summary>
    private static void Enferma(Parcela p, double d, int estacion, double agua)
    {
        double sana = 1 - .12 * Genes.De(p.Genes, Genes.Sana), v = p.Plaga switch { Plaga.Hongo => agua < .5 ? -.4 : (agua > .85 ? .5 : .25) * sana, Plaga.Pulgon => estacion == 3 ? -.6 : .35 * sana, _ => estacion == 3 ? 0 : .3 };
        p.Mal = Math.Min(1, p.Mal + v * d);
        if (p.Mal <= 0)
        {
            p.Mal = 0;
            p.Plaga = 0;
        }
    }

    /// <summary>¿Le cae una plaga? Lo decide solo el anfitrión, con reglas: hongo si está encharcada, pulgón si se repite la familia, las dos se pegan de las parcelas vecinas, y maleza en cualquier tierra labrada.</summary>
    public Plaga Revisar(Parcela p, double hora, Clima c, Random azar)
    {
        if (p.Bajo)
            c.Estacion = 0;
        double van = p.Riesgo < 0 ? 0 : Math.Min(48, hora - p.Riesgo) / 24 * Ritmo;
        p.Riesgo = hora;
        if (!(van > 0) || !ConPlagas || !p.Lista || p.Plaga != 0 || p.Muerta)
            return 0;
        var f = De(p.Cultivo);
        bool frio = (c.Estacion & 3) == 3;
        double hongo = 0, pulgon = 0, maleza = frio ? 0 : f == null ? .10 : .05;
        if (f != null)
        {
            if (p.Agua > .95 && ConSed) hongo = frio ? .15 : .35;
            if (!frio) pulgon = .12 * p.Repite;
            foreach (var q in Parcelas)
            {
                if (q.Mal < .3
                || q == p
                || q.Plaga is not (Plaga.Hongo or Plaga.Pulgon)
                || MathF.Abs(q.X - p.X) > Vecina
                || MathF.Abs(q.Z - p.Z) > Vecina
                || MathF.Abs(q.Y - p.Y) > 2f)
                    continue;
                if (q.Plaga == Plaga.Hongo)
                {
                    if (p.Agua > .5)
                        hongo += .25;
                }
                else if (De(q.Cultivo)?.Familia == f.Familia && !frio)
                    pulgon += .3;
            }
            double sana = 1 - .15 * Genes.De(p.Genes, Genes.Sana);
            hongo *= sana;
            pulgon *= sana;
        }
        double todo = hongo + pulgon + maleza;
        if (todo <= 0 || azar.NextDouble() >= 1 - Math.Exp(-todo * van))
            return 0;
        double r = azar.NextDouble() * todo;
        p.Plaga = r < hongo ? Plaga.Hongo : r < hongo + pulgon ? Plaga.Pulgon : Plaga.Maleza;
        p.Mal = .12;
        return p.Plaga;
    }

    // ---------- aparatos ----------
    /// <summary>Cuánto le cabe a la compostera en puntos de restos, cuántas dosis salen de una llena, y cuántos riegos guardan un bidón y un depósito.</summary>
    public const int Restos = 40, Dosis = 8, Riegos = 24, RiegosDeposito = 120;
    public static int Llenos(Clase t) =>
    t == Clase.Deposito ? RiegosDeposito : t == Clase.Bidon ? Riegos : 0;
    private static double Pizca(int caben) =>
        caben / 500.0;     // lo guardado viaja en un byte: sin esto, al cargar se perdería un riego por el redondeo
    private static readonly double[] Pudre = { .35, .5, .35, .14 };

    private void Aparato(Parcela p, double van, Clima c)
    {
        if (p.Tipo == Clase.Compostera)
        {
            double d = Math.Min(p.Nutri, van / 24 * Ritmo * Pudre[c.Estacion & 3]);
            p.Nutri -= d;
            p.Materia = Math.Min(1, p.Materia + d);
        }
        else if (p.Tipo == Clase.Secadero)
        {
            int n = Crudo(p);
            if (n == 0)
            {
                p.Avance = 0;
                return;
            }
            if (c.Llueve)
                return;
            p.Avance += van / 24 * Ritmo * Orea[c.Estacion & 3];
            if (p.Avance < 1 - 1e-9)
                return;     // con lluvia no se seca nada
            p.Cosas[0] = (byte)Math.Min(255, p.Cosas[0] + n);
            Array.Clear(p.Cosas, 1, 9);
            p.Avance = 0;
            Libro.Seco(n);
        }
        else if (p.Guarda && c.Llueve)
            p.Agua = Math.Min(1, p.Agua + van / (p.Tipo == Clase.Bidon ? 16 : 20));     // el depósito tiene la boca más ancha
    }

    public static int Listas(Parcela p) =>
        p.Tipo == Clase.Compostera ? (int)Math.Floor(p.Materia * Dosis + Pizca(Dosis)) : 0;

    public static int Cabe(Parcela p) =>
        p.Tipo == Clase.Compostera
        ? Math.Max(0, (int)Math.Floor((1 - p.Nutri - p.Materia) * Restos + 1e-6))
        : 0;

    public static int Quedan(Parcela p)
    {
        int n = Llenos(p.Tipo);
        return n == 0 ? 0 : (int)Math.Floor(p.Agua * n + Pizca(n));
    }

    public bool Echar(Parcela p, int puntos)
    {
        if (p.Tipo != Clase.Compostera || puntos < 1 || puntos > Cabe(p))
            return false;
        p.Nutri = Math.Min(1, p.Nutri + puntos / (double)Restos);
        return true;
    }

    public int Sacar(Parcela p)
    {
        int n = Listas(p);
        if (n > 0)
            p.Materia = Math.Max(0, p.Materia - n / (double)Dosis);
        return n;
    }

    /// <summary>Saca de un bidón o un depósito (o le echa) hasta esos riegos; dice cuántos fueron.</summary>
    public int Tomar(Parcela p, int riegos)
    {
        int n = Math.Min(riegos, Quedan(p));
        if (n > 0)
            p.Agua = Math.Max(0, p.Agua - n / (double)Llenos(p.Tipo));
        return n;
    }

    public int Verter(Parcela p, int riegos)
    {
        int hasta = Llenos(p.Tipo);
        if (hasta == 0)
            return 0;
        int n = Math.Min(riegos, (int)Math.Ceiling((1 - p.Agua) * hasta - Pizca(hasta)));
        if (n > 0)
            p.Agua = Math.Min(1, p.Agua + n / (double)hasta);
        return Math.Max(0, n);
    }

    // ---------- silo, secadero, semillero y cosechadora ----------
    /// <summary>Cuántos frutos le caben al silo, cuántas tajadas al secadero, y cuántas variedades al semillero, con hasta cuántas semillas de cada una.</summary>
    public const int CabeSilo = 160, SiloViejo = 240 /* lo que cabía antes: un silo ya lleno no pierde nada */, CabeSecadero = 16, Variedades = 24, PorVariedad = 99;
    /// <summary>Qué parte de una tanda se seca por día en cada estación.</summary>
    public static readonly double[] Orea = { .8, 1.2, .7, .35 };
    /// <summary>Cuántas porciones secas salen de un fruto. La caña no se seca: es puro jugo.</summary>
    public static int Porciones(byte c) => c == 4 ? 3 : c == 5 || c < 1 || c > 9 ? 0 : 1;

    private static int Crudo(Parcela p)
    {
        int n = 0;
        for (byte c = 1; c <= 9; c++)
            n += p.Cosas[c] * Porciones(c);
        return n;
    }

    /// <summary>Cuánto hay dentro: frutos en el silo, porciones en el secadero, semillas en el semillero.</summary>
    public static int Dentro_(Parcela p)
    {
        if (!p.Almacena)
            return 0;
        if (p.Tipo == Clase.Secadero)
            return Crudo(p) + p.Cosas[0];
        int n = 0;
        if (p.Tipo == Clase.Silo)
            for (int i = 1; i <= 9; i++)
                n += p.Cosas[i];
        else
            for (int i = 2; i < p.Cosas.Length; i += 3)
                n += p.Cosas[i];
        return n;
    }

    public static int Libre(Parcela p) =>
        p.Tipo == Clase.Silo ? Math.Max(0, CabeSilo - Dentro_(p))
        : p.Tipo == Clase.Secadero ? CabeSecadero - Dentro_(p)
        : 0;

    /// <summary>Las variedades que hay en un semillero.</summary>
    public static IEnumerable<(byte Cultivo, ushort Genes, int N)> Lotes(Parcela p)
    {
        var c = p.Tipo == Clase.Semillero ? p.Cosas : null;
        if (c != null)
            for (int i = 0; i + 2 < c.Length; i += 3)
                yield return ((byte)(c[i] >> 4), (ushort)((c[i] & 15) << 8 | c[i + 1]), c[i + 2]);
    }

    private static int Lote(byte[] c, byte cultivo, ushort g)
    {
        byte a = (byte)(cultivo << 4 | g >> 8 & 15), b = (byte)g;
        for (int i = 0; i + 2 < c.Length; i += 3)
            if (c[i] == a && c[i + 1] == b)
                return i;
        return -1;
    }

    /// <summary>Lo que venga de un guardado o de la red queda siempre dentro de lo posible.</summary>
    public static byte[] Limpias(Clase t, byte[] c)
    {
        if (t == Clase.Semillero)
        {
            var l = new List<byte>();
            if (c != null)
                for (int i = 0; i + 2 < c.Length && l.Count < Variedades * 3; i += 3)
                {
                    byte cu = (byte)(c[i] >> 4);
                    ushort g = Genes.Limpios((ushort)((c[i] & 15) << 8 | c[i + 1]));
                    if (cu < 1 || cu > 9 || c[i + 2] == 0 || Lote(l.ToArray(), cu, g) >= 0)
                        continue;
                    l.Add((byte)(cu << 4 | g >> 8));
                    l.Add((byte)g);
                    l.Add((byte)Math.Min(PorVariedad, (int)c[i + 2]));
                }
            return l.ToArray();
        }
        var r = new byte[10];
        if (c != null)
            Array.Copy(c, r, Math.Min(10, c.Length));
        int queda = t == Clase.Silo ? SiloViejo : CabeSecadero;
        if (t == Clase.Silo)
            r[0] = 0;
        else
            r[5] = 0;
        for (byte i = 0; i < 10; i++)
        {
            int peso = t == Clase.Silo || i == 0 ? 1 : Math.Max(1, Porciones(i));
            r[i] = (byte)Math.Min(r[i], queda / peso);
            queda -= r[i] * peso;
        }
        return r;
    }

    /// <summary>Guarda hasta esa cantidad; dice cuánto cupo. En el semillero importa la variedad.</summary>
    public int Meter(Parcela p, byte cultivo, int n, ushort genes = 0)
    {
        if (!p.Almacena || n <= 0 || cultivo < 1 || cultivo > 9) return 0;
        genes = Genes.Limpios(genes);
        if (p.Tipo == Clase.Silo)
        {
            n = Math.Min(n, Libre(p));
            if (n > 0)
                p.Cosas[cultivo] += (byte)n;
            return Math.Max(0, n);
        }
        if (p.Tipo == Clase.Secadero)
        {
            int k = Porciones(cultivo);
            if (k == 0)
                return 0;
            int hay = Crudo(p);
            n = Math.Min(n, Libre(p) / k);
            if (n <= 0)
                return 0;
            p.Avance = p.Avance * hay / (hay + n * k);
            p.Cosas[cultivo] += (byte)n;
            return n;
        }     // lo recién puesto atrasa un poco la tanda
        int i = Lote(p.Cosas, cultivo, genes);
        if (i < 0)
        {
            if (p.Cosas.Length >= Variedades * 3)
                return 0;
            var c = new byte[p.Cosas.Length + 3];
            p.Cosas.CopyTo(c, 0);
            i = p.Cosas.Length;
            c[i] = (byte)(cultivo << 4 | genes >> 8 & 15);
            c[i + 1] = (byte)genes;
            p.Cosas = c;
        }
        n = Math.Min(n, PorVariedad - p.Cosas[i + 2]);
        p.Cosas[i + 2] += (byte)n;
        return n;
    }

    /// <summary>Saca hasta esa cantidad; dice cuánto salió. En el secadero, el cultivo 0 es lo ya seco.</summary>
    public int Retirar(Parcela p, byte cultivo, int n, ushort genes = 0)
    {
        if (!p.Almacena || n <= 0 || cultivo > 9 || cultivo == 0 && p.Tipo != Clase.Secadero)
            return 0;
        if (p.Tipo != Clase.Semillero)
        {
            n = Math.Min(n, p.Cosas[cultivo]);
            p.Cosas[cultivo] -= (byte)n;
            return n;
        }
        int i = Lote(p.Cosas, cultivo, Genes.Limpios(genes));
        if (i < 0)
            return 0;
        n = Math.Min(n, p.Cosas[i + 2]);
        p.Cosas[i + 2] -= (byte)n;
        if (p.Cosas[i + 2] == 0)
        {
            var c = new byte[p.Cosas.Length - 3];
            Array.Copy(p.Cosas, c, i);
            Array.Copy(p.Cosas, i + 3, c, i, c.Length - i);
            p.Cosas = c;
        }
        return n;
    }

    internal Parcela Donde(Parcela a, Clase t, Func<Parcela, bool> sirve)
    {
        Parcela r = null;
        float mejor = Tubo * Tubo;
        foreach (var p in Parcelas)
        {
            if (p.Tipo != t || MathF.Abs(p.Y - a.Y) > 8f || sirve != null && !sirve(p))
                continue;
            float x = p.X - a.X, z = p.Z - a.Z, d = x * x + z * z;
            if (d < mejor)
            {
                mejor = d;
                r = p;
            }
        }
        return r;
    }

    /// <summary>El silo más cercano a una cosechadora, tenga campo o no.</summary>
    public Parcela SiloDe(Parcela a) => Donde(a, Clase.Silo, null);

    /// <summary>Lo más que puede dar esa mata.</summary>
    public int Tope_(Parcela p)
    {
        var f = De(p.Cultivo);
        return f == null
        ? 0
        : (int)Math.Ceiling(f.Max * Fertil(f, p) * (1 + .06 * Genes.De(p.Genes, Genes.Rinde)));
    }

    /// <summary>Un turno de una cosechadora con corriente: recoge unas pocas matas maduras y las lleva al silo. Si está puesta para resembrar, usa una de las semillas que salieron; las demás van al semillero más cercano, si hay. Sin dónde guardar no toca nada. Dice si quedaron más.</summary>
    public bool Recoger(Parcela a, bool corriente, int cuantas, double hora, Random azar, Action<Parcela> cambio)
    {
        bool mas = false;
        var como = Marcha.Apagado;
        if (corriente)
        {
            como = SiloDe(a) == null ? Marcha.SinSilo : Marcha.Listo;
            int van = 0;
            if (como == Marcha.Listo) for (int i = 0; i < Parcelas.Count; i++)
            {
                var p = Parcelas[i];
                if (!p.Lista || !p.Madura || !Cerca(p, a, Moja) || MathF.Abs(p.Y - a.Y) > 3f)
                    continue;
                if (van >= cuantas)
                {
                    mas = true;
                    break;
                }
                int tope = Tope_(p);
                var s = Donde(a, Clase.Silo, q => Libre(q) >= tope);
                if (s == null)
                {
                    como = Marcha.Lleno;
                    continue;
                }     // otra mata más pequeña quizás sí cabe
                byte cu = p.Cultivo;
                var (n, sem, g) = Cosechar(p, azar);
                Meter(s, cu, n);
                Libro.Anotar(cu, n, hora, true);
                cambio(s);
                van++;
                if (como != Marcha.Lleno)
                    como = Marcha.Andando;
                if (a.Repite == 1 && sem > 0 && Sembrar(p, cu, hora, g))
                    sem--;
                if (sem > 0)
                {
                    var b = Donde(a, Clase.Semillero, q => Lote(q.Cosas, cu, g) is var l
                    && (l < 0 ? q.Cosas.Length < Variedades * 3 : q.Cosas[l + 2] < PorVariedad));
                    if (b != null)
                    {
                        Meter(b, cu, sem, g);
                        cambio(b);
                    }
                }
                cambio(p);
            }
        }
        if (a.Como != como)
        {
            a.Como = como;
            cambio(a);
        }
        return mas;
    }

    // ---------- riego con tuberías e invernadero ----------
    /// <summary>Hasta dónde moja un aspersor; hasta dónde le llega la tubería de un bidón o un depósito; hasta dónde manda agua una bomba; y hasta dónde manda un control. En metros.</summary>
    public const float Moja = 6f, Tubo = 16f, Empuja = 40f, Manda = 16f;
    /// <summary>Riegos por hora del juego que saca una bomba, y los umbrales que se escogen en el control.</summary>
    public const double PorHora = 30;
    public static readonly double[] Umbrales = { .3, .5, .7 };
    /// <summary>Medio ancho, medio largo y alto por dentro de un invernadero.</summary>
    public const float InvX = 2.45f, InvZ = 2.75f, InvAlto = 3f;

    private static bool Cerca(Parcela a, Parcela b, float d)
    {
        float x = a.X - b.X, z = a.Z - b.Z;
        return x * x + z * z < d * d && MathF.Abs(a.Y - b.Y) < 8f;
    }

    public bool Techada(float x, float y, float z)
    {
        foreach (var i in Parcelas)
        {
            if (i.Tipo != Clase.Invernadero || y < i.Y - 1.2f || y > i.Y + InvAlto)
                continue;
            var (lx, lz) = Local(i, x, z);
            if (MathF.Abs(lx) < InvX && MathF.Abs(lz) < InvZ)
                return true;
        }
        return false;
    }

    private void Techos()
    {
        foreach (var p in Parcelas)
            p.Bajo = p.Tipo != Clase.Invernadero && Techada(p.X, p.Y, p.Z);
    }

    /// <summary>De dónde toma agua un aspersor: del bidón o depósito más cercano que tenga.</summary>
    public Parcela Fuente(Parcela a, bool conAgua = true)
    {
        Parcela r = null;
        float mejor = Tubo * Tubo;
        foreach (var p in Parcelas)
        {
            if (!p.Guarda || conAgua && p.Agua <= 1e-9 || MathF.Abs(p.Y - a.Y) > 8f)
                continue;
            float x = p.X - a.X, z = p.Z - a.Z, d = x * x + z * z;
            if (d < mejor)
            {
                mejor = d;
                r = p;
            }
        }
        return r;
    }

    /// <summary>El control encendido que manda sobre este aspersor: el más cercano.</summary>
    public Parcela ControlDe(Parcela a)
    {
        Parcela r = null;
        float mejor = Manda * Manda;
        foreach (var p in Parcelas)
        {
            if (p.Tipo != Clase.Control || p.Como == Marcha.Apagado || MathF.Abs(p.Y - a.Y) > 8f)
                continue;
            float x = p.X - a.X, z = p.Z - a.Z, d = x * x + z * z;
            if (d < mejor)
            {
                mejor = d;
                r = p;
            }
        }
        return r;
    }

    public static double Umbral(Parcela control) => Umbrales[Math.Min(Umbrales.Length - 1, (int)control.Repite)];

    /// <summary>Un turno de un aspersor con corriente. Solo, moja todo hasta dejarlo encharcado; con un control cerca, riega apenas lo que baja del umbral y se detiene a tiempo. Riega pocas parcelas por turno y dice si quedaron más.</summary>
    public bool Aspersar(Parcela a, bool corriente, int cuantas, Action<Parcela> cambio)
    {
        bool mas = false;
        var como = Marcha.Apagado;
        if (corriente)
        {
            var c = ControlDe(a);
            double bajo = c != null ? Umbral(c) : .7, hasta = c != null ? .85 : 1;
            Parcela f = null;
            bool busco = false;
            como = Marcha.Listo;
            int van = 0;
            foreach (var p in Parcelas)
            {
                if (!p.Lista || p.Agua >= bajo || p.Muerta || !Cerca(p, a, Moja) || MathF.Abs(p.Y - a.Y) > 3f)
                    continue;
                if (van >= cuantas)
                {
                    mas = true;
                    break;
                }
                if (ConDeposito)
                {
                    if (!busco || f != null && f.Agua <= 1e-9)
                    {
                        f = Fuente(a);
                        busco = true;
                    }
                    if (f == null)
                    {
                        como = Marcha.SinAgua;
                        break;
                    }
                    f.Agua = Math.Max(0, f.Agua - (hasta - p.Agua) / Llenos(f.Tipo));
                    cambio(f);
                }
                p.Agua = hasta;
                van++;
                como = Marcha.Andando;
                cambio(p);
            }
            if (como == Marcha.Listo && ConDeposito && Fuente(a) == null) como = Marcha.SinAgua;
        }
        if (a.Como != como)
        {
            a.Como = como;
            cambio(a);
        }
        return mas;
    }

    /// <summary>Un turno de una bomba: reparte lo que alcanzó a sacar entre lo que tenga cerca, empezando por lo más vacío. Dice cuántos riegos movió; de un pozo no pasa del tope.</summary>
    public double Bombear(Parcela b, bool corriente, bool hayAgua, double horas, Action<Parcela> cambio, double tope = double.MaxValue)
    {
        var como = !corriente ? Marcha.Apagado : !hayAgua ? Marcha.SinAgua : Marcha.Listo;
        double saco = como == Marcha.Listo ? Math.Min(tope, PorHora * Math.Clamp(horas, 0, 24)) : 0, echo = 0;
        if (como == Marcha.Listo) for (int vuelta = 0; vuelta < 8; vuelta++)
        {
            Parcela q = null;
            foreach (var p in Parcelas)
                if (p.Guarda && p.Agua < .995 && Cerca(p, b, Empuja) && (q == null || p.Agua < q.Agua))
                    q = p;
            if (q == null)
                break;
            como = Marcha.Andando;
            if (saco <= 1e-9)
                break;
            double n = Math.Min(saco, (1 - q.Agua) * Llenos(q.Tipo));
            q.Agua = Math.Min(1, q.Agua + n / Llenos(q.Tipo));
            saco -= n;
            echo += n;
            cambio(q);
        }
        if (b.Como != como)
        {
            b.Como = como;
            cambio(b);
        }
        return echo;
    }

    /// <summary>Lo que ve un control de riego a su alrededor.</summary>
    public (int Parcelas, double Seca, int Enfermas, int Riegos, int Aspersores) Zona(Parcela c)
    {
        int n = 0, mal = 0, agua = 0, asp = 0;
        double seca = 1;
        foreach (var p in Parcelas)
        {
            if (p == c || !Cerca(p, c, Manda))
                continue;
            if (p.Guarda)
                agua += Quedan(p);
            else if (p.Tipo == Clase.Aspersor)
                asp++;
            else if (p.Lista)
            {
                n++;
                if (p.Agua < seca)
                    seca = p.Agua;
                if (p.Plaga != 0 || p.Muerta)
                    mal++;
            }
        }
        return (n, seca, mal, agua, asp);
    }

    /// <summary>¿Al cosechar, esta mata se cruzaría con otra variedad que tiene al lado?</summary>
    public bool SeCruza(Parcela p)
    {
        if (p.Cultivo == 0 || p.Muerta)
            return false;
        foreach (var q in Parcelas)
            if (Pareja(p, q))
                return true;
        return false;
    }

    private static bool Pareja(Parcela p, Parcela q) =>
        q != p
        && q.Cultivo == p.Cultivo
        && q.Tipo == 0
        && !q.Muerta
        && q.Avance >= .5
        && q.Genes != p.Genes
        && MathF.Abs(q.X - p.X) < Vecina
        && MathF.Abs(q.Z - p.Z) < Vecina;

    /// <summary>El punto visto desde la parcela: X a lo ancho y Z a lo largo.</summary>
    public static (float X, float Z) Local(Parcela p, float x, float z)
    {
        float a = p.Giro * MathF.PI / 180f, c = MathF.Cos(a), s = MathF.Sin(a), dx = x - p.X, dz = z - p.Z;
        return (dx * c - dz * s, dx * s + dz * c);
    }

    private static (float X, float Z) Mundo(Parcela p, float lx, float lz)
    {
        float a = p.Giro * MathF.PI / 180f, c = MathF.Cos(a), s = MathF.Sin(a);
        return (p.X + lx * c + lz * s, p.Z - lx * s + lz * c);
    }

    public Parcela En(float x, float z, float y, float extra = 0f)
    {
        Parcela r = null;
        float mejor = Lado / 2 + extra;
        foreach (var p in Parcelas)
        {
            if (p.Tipo != Clase.Bancal
            || MathF.Abs(p.X - x) > 2f
            || MathF.Abs(p.Z - z) > 2f
            || MathF.Abs(p.Y - y) > 1.5f)
                continue;
            var (lx, lz) = Local(p, x, z);
            float d = MathF.Max(MathF.Abs(lx), MathF.Abs(lz));
            if (d <= mejor)
            {
                mejor = d;
                r = p;
            }
        }
        return r;
    }

    /// <summary>El aparato de esa clase que está ahí.</summary>
    public Parcela AparatoEn(Clase t, float x, float y, float z)
    {
        foreach (var p in Parcelas)
            if (p.Tipo == t && MathF.Abs(p.X - x) < .4f && MathF.Abs(p.Z - z) < .4f && MathF.Abs(p.Y - y) < .6f)
                return p;
        return null;
    }

    /// <summary>Si hay una parcela al lado, la nueva se alinea con ella; así salen surcos parejos.</summary>
    public (float X, float Z, float Giro) Acomodar(float x, float z, float y, float giro)
    {
        Parcela q = null;
        float mejor = 4f * 4f;
        foreach (var p in Parcelas)
        {
            if (p.Tipo != Clase.Bancal)
                continue;
            float d = (p.X - x) * (p.X - x) + (p.Z - z) * (p.Z - z);
            if (d < mejor && MathF.Abs(p.Y - y) < 1.5f)
            {
                mejor = d;
                q = p;
            }
        }
        if (q == null)
            return (x, z, giro);
        var (lx, lz) = Local(q, x, z);
        if (MathF.Max(MathF.Abs(lx), MathF.Abs(lz)) > 1.5f * Paso)
            return (x, z, q.Giro);     // algo más lejos: queda donde cayó el golpe, pero paralela
        var m = Mundo(q, MathF.Round(lx / Paso) * Paso, MathF.Round(lz / Paso) * Paso);
        return (m.X, m.Z, q.Giro);
    }

    /// <summary>¿Se monta sobre otra parcela? Compara los dos cuadrados girados.</summary>
    public bool Choca(float x, float z, float y, float giro)
    {
        var n = new Parcela { X = x, Z = z, Giro = giro };
        foreach (var p in Parcelas)
        {
            if (p.Tipo != Clase.Bancal)
                continue;
            float dx = p.X - x, dz = p.Z - z;
            if (dx * dx + dz * dz > 2f * Lado * Lado || MathF.Abs(p.Y - y) > 1.5f)
                continue;
            if (!Separadas(n, p) && !Separadas(p, n))
                return true;
        }
        return false;
    }

    private static bool Separadas(Parcela a, Parcela b)
    {
        float x0 = 9, x1 = -9, z0 = 9, z1 = -9;
        const float h = Lado / 2 - .02f;
        for (int i = 0; i < 4; i++)
        {
            var m = Mundo(b, (i & 1) == 0 ? -h : h, (i & 2) == 0 ? -h : h);
            var (lx, lz) = Local(a, m.X, m.Z);
            x0 = MathF.Min(x0, lx);
            x1 = MathF.Max(x1, lx);
            z0 = MathF.Min(z0, lz);
            z1 = MathF.Max(z1, lz);
        }
        return x0 > h || x1 < -h || z0 > h || z1 < -h;
    }

    // ---------- lo que hace el jugador ----------
    /// <summary>¿Sembrar esto aquí repite la familia de lo último que hubo?</summary>
    public static bool SeRepite(Parcela p, byte cultivo) =>
        De(p.Anterior) is { } a && De(cultivo) is { } f && a.Familia == f.Familia;

    public bool Sembrar(Parcela p, byte cultivo, double hora, ushort genes = 0)
    {
        if (!p.Lista || p.Cultivo != 0 || De(cultivo) == null)
            return false;
        p.Repite = SeRepite(p, cultivo) ? (byte)Math.Min(5, p.Repite + 1) : (byte)0;
        p.Cultivo = cultivo;
        p.Genes = Genes.Limpios(genes);
        p.Avance = 0;
        p.Salud = 1;
        p.Muerta = false;
        p.Revisada = hora;
        return true;
    }

    /// <summary>Recoge una parcela madura y la deja lista para sembrar otra vez. Una mata descuidada o en tierra cansada da menos. Las semillas heredan la variedad, y a veces la mejoran.</summary>
    public (int Frutos, int Semillas, ushort Genes) Cosechar(Parcela p, Random azar)
    {
        if (!p.Madura)
            return (0, 0, 0);
        var f = De(p.Cultivo);
        double s = p.Salud, k = (.35 + .65 * s) * Fertil(f, p) * (1 + .06 * Genes.De(p.Genes, Genes.Rinde));
        var g = Heredar(p, f, azar);
        int n = Math.Max(1, (int)Math.Round(azar.Next(f.Min, f.Max + 1) * k));
        if (ConSuelo)
        {
            p.Materia = Math.Max(0, p.Materia - .04);
            p.Ph = Math.Max(4.2, p.Ph - .1);
        }
        Limpiar(p);
        return (n, 1 + (azar.NextDouble() < .6 * s ? 1 : 0), g);
    }

    /// <summary>La variedad de las semillas: la de la mata; si al lado hay otra variedad del mismo cultivo, se cruzan y cada cualidad sale de una de las dos. Una mata bien cuidada puede mejorar una; una descuidada, empeorarla.</summary>
    private ushort Heredar(Parcela p, Ficha f, Random azar)
    {
        ushort g = p.Genes;
        Parcela otra = null;
        int hay = 0;
        foreach (var q in Parcelas)
            if (Pareja(p, q) && azar.Next(++hay) == 0)
                otra = q;
        if (otra != null)
            for (int i = 0; i < Genes.Cuantos; i++)
                if (azar.Next(2) == 0)
                    g = Genes.Con(g, i, Genes.De(otra.Genes, i));
        int cual = azar.Next(Genes.Cuantos);
        double sube = p.Salud > .9 ? !ConSuelo || p.Nutri > .4 && Acidez(f, p.Ph) >= 1 ? .4 : .2 : .05;
        if (azar.NextDouble() < sube)
            g = Genes.Con(g, cual, Genes.De(g, cual) + 1);
        else if (p.Salud < .4 && azar.NextDouble() < .3)
            g = Genes.Con(g, cual, Genes.De(g, cual) - 1);
        return g;
    }

    /// <summary>Saca lo sembrado y deja la tierra labrada. Una mata seca se queda como abono.</summary>
    public void Limpiar(Parcela p)
    {
        if (p.Cultivo != 0 && p.Avance > .3)
            p.Anterior = p.Cultivo;
        if (p.Muerta && ConSuelo)
            p.Materia = Math.Min(1, p.Materia + .05);
        p.Cultivo = 0;
        p.Avance = 0;
        p.Salud = 1;
        p.Muerta = false;
        p.Genes = 0;
        if (p.Plaga != Plaga.Maleza)
        {
            p.Plaga = 0;
            p.Mal = 0;
        }
    }

    public bool Regar(Parcela p)
    {
        if (!p.Lista || p.Agua > .92) return false;
        p.Agua = 1;
        return true;
    }

    /// <summary>¿Serviría de algo echarle este abono?</summary>
    public bool Sirve(Parcela p, Abono a) =>
        ConSuelo
        && p.Lista
        && !p.Muerta
        && a switch { Abono.Compost => p.Nutri < .95 || p.Materia < .95, Abono.Ceniza => p.Ph < 7.9, Abono.Hueso => p.Nutri < .95, _ => false };

    /// <summary>¿Quemaría las matas?</summary>
    public static bool Quema(Parcela p, Abono a) => a == Abono.Hueso && p.Cultivo != 0 && p.Nutri > .62;

    public bool Abonar(Parcela p, Abono a)
    {
        if (!Sirve(p, a)) return false;
        switch (a)
        {
            case Abono.Compost:
                p.Nutri = Math.Min(1, p.Nutri + .35);
                p.Materia = Math.Min(1, p.Materia + .22);
                p.Ph += (6.6 - p.Ph) * .3;
                break;     // mejora todo, pero hay que esperarlo
            case Abono.Ceniza:
                p.Nutri = Math.Min(1, p.Nutri + .06);
                p.Ph = Math.Min(8.4, p.Ph + .6);
                break;     // quita la acidez; de más, la pasa al otro lado
            case Abono.Hueso:
                {
                    double n = p.Nutri + .5;
                    if (p.Cultivo != 0 && n > 1.12)
                    {
                        p.Salud = Math.Max(.05, p.Salud - (n - 1) * 1.2);
                    }
                    p.Nutri = Math.Min(1, n);
                    break;
                }     // el más fuerte; de más, quema
        }
        return true;
    }

    /// <summary>El remedio de cebolla es para el hongo y el de ají para el pulgón. El que no es no hace nada, y no se gasta.</summary>
    public bool Tratar(Parcela p, Plaga remedio)
    {
        if (p.Tipo != 0 || p.Plaga != remedio || remedio is not (Plaga.Hongo or Plaga.Pulgon))
            return false;
        p.Mal -= .75;
        if (p.Mal <= .1)
        {
            p.Mal = 0;
            p.Plaga = 0;
        }
        return true;
    }

    /// <summary>Quitar bichos y hojas manchadas a mano, sin remedio: sirve la mitad.</summary>
    public bool AMano(Parcela p)
    {
        if (p.Tipo != 0 || p.Plaga is not (Plaga.Hongo or Plaga.Pulgon))
            return false;
        p.Mal -= .4;
        if (p.Mal <= .1)
        {
            p.Mal = 0;
            p.Plaga = 0;
        }
        return true;
    }

    public bool Desyerbar(Parcela p)
    {
        if (p.Plaga != Plaga.Maleza)
            return false;
        p.Plaga = 0;
        p.Mal = 0;
        if (ConSuelo)
            p.Materia = Math.Min(1, p.Materia + .01);
        return true;
    }

    // ---------- guardado: versión, hora del juego, cuántas, 32 bytes por parcela (los que almacenan llevan además lo suyo) y las cuentas. Lo mismo viaja entre los jugadores ----------
    public const int Largo = 32;
    private static int LargoDe(byte v) => v >= 3 ? Largo : v == 2 ? 23 : 20;
    /// <summary>Cuántos bytes ocupa.</summary>
    public static int Ocupa(Parcela p) => Largo + (p.Almacena ? 1 + (p.Cosas?.Length ?? 0) : 0);
    private static byte B(double x) => (byte)Math.Round(Math.Clamp(x, 0, 1) * 255);

    public static void Escribir(BinaryWriter w, Parcela p)
    {
        w.Write(p.X);
        w.Write(p.Y);
        w.Write(p.Z);
        float g = p.Giro % 360f;
        if (g < 0)
            g += 360f;
        w.Write((ushort)Math.Min(65535, Math.Round(g / 360f * 65535f)));
        w.Write((sbyte)Math.Clamp(Math.Round(p.Nx * 127), -127, 127));
        w.Write((sbyte)Math.Clamp(Math.Round(p.Nz * 127), -127, 127));
        w.Write(p.Labrado);
        w.Write(p.Cultivo);
        w.Write(p.Avance >= 1 ? (ushort)65535 : (ushort)Math.Min(65534, Math.Round(p.Avance * 65535)));
        w.Write(B(p.Agua));
        w.Write(p.Salud > 0 ? Math.Max((byte)1, B(p.Salud)) : (byte)0);
        w.Write((byte)(p.Muerta ? 1 : 0));
        w.Write((byte)p.Tipo);
        w.Write(B(p.Nutri));
        w.Write(B(p.Materia));
        w.Write(B((p.Ph - 3) / 6));
        w.Write(p.Anterior);
        w.Write((byte)(p.Repite & 15 | (byte)p.Plaga << 4));
        w.Write(p.Plaga != 0 ? Math.Max((byte)1, B(p.Mal)) : (byte)0);
        w.Write(p.Genes);
        if (p.Almacena)
        {
            w.Write((byte)(p.Cosas?.Length ?? 0));
            if (p.Cosas != null)
                w.Write(p.Cosas);
        }
    }

    /// <summary>null si lo que viene no puede ser una parcela.</summary>
    public static Parcela Leer(BinaryReader r, byte version)
    {
        var p = new Parcela { X = r.ReadSingle(), Y = r.ReadSingle(), Z = r.ReadSingle(), Giro = r.ReadUInt16() / 65535f * 360f, Nx = r.ReadSByte() / 127f, Nz = r.ReadSByte() / 127f, Labrado = r.ReadByte(), Cultivo = r.ReadByte(), Avance = r.ReadUInt16() / 65535.0 };
        if (version >= 2)
        {
            p.Agua = r.ReadByte() / 255.0;
            p.Salud = r.ReadByte() / 255.0;
            p.Muerta = (r.ReadByte() & 1) != 0;
        }
        if (version >= 3)
        {
            p.Tipo = (Clase)r.ReadByte();
            p.Nutri = r.ReadByte() / 255.0;
            p.Materia = r.ReadByte() / 255.0;
            p.Ph = 3 + r.ReadByte() / 255.0 * 6;
            p.Anterior = r.ReadByte();
            byte m = r.ReadByte();
            p.Repite = (byte)Math.Min(5, m & 15);
            p.Plaga = (Plaga)(m >> 4);
            p.Mal = r.ReadByte() / 255.0;
            p.Genes = Genes.Limpios(r.ReadUInt16());
            if (p.Tipo > (version >= 5 ? Clase.Cosechadora : Clase.Invernadero))
                return null;
            if (p.Almacena)
            {
                int k = r.ReadByte();
                var c = r.ReadBytes(k);
                if (c.Length < k)
                    throw new EndOfStreamException();
                p.Cosas = Limpias(p.Tipo, c);
            }
            if (p.Plaga > Plaga.Maleza)
                p.Plaga = 0;
            if (p.Plaga == 0)
                p.Mal = 0;
        }
        if (!(MathF.Abs(p.X) < 20000 && MathF.Abs(p.Z) < 20000 && MathF.Abs(p.Y) < 5000)
            || p.Labrado < 1
            || p.Labrado > Golpes
            || p.Nx * p.Nx + p.Nz * p.Nz > .9f)
            return null;
        if (p.Cultivo != 0 && (De(p.Cultivo) == null || p.Tipo != 0))
        {
            p.Cultivo = 0;
            p.Avance = 0;
            p.Muerta = false;
        }
        if (version < 3)
            Virgen(p);
        return p;
    }

    public string Guardar(double hora, Clima c)
    {
        if (_futuro != null)
            return _futuro;
        var m = new MemoryStream();
        var w = new BinaryWriter(m);
        w.Write(Version);
        w.Write(hora);
        w.Write((ushort)Parcelas.Count);
        foreach (var p in Parcelas)
        {
            Crecer(p, hora, c);
            Escribir(w, p);
        }
        Libro.Hoy(hora);
        Libro.Escribir(w);
        return Convert.ToBase64String(m.ToArray());
    }

    /// <summary>Lee lo guardado. Si viene dañado, rescata las parcelas que se puedan leer.</summary>
    public string Cargar(string s, double hora)
    {
        Vaciar();
        _futuro = null;
        if (string.IsNullOrEmpty(s))
            return "vacío";
        byte[] b;
        try
        {
            b = Convert.FromBase64String(s);
        }
        catch
        {
            return "dañado: no es texto válido";
        }
        if (b.Length < 11)
            return "dañado: muy corto";
        if (b[0] > Version)
        {
            _futuro = s;
            return $"es de una versión más nueva ({b[0]}); no lo toco";
        }
        int largo = LargoDe(b[0]);
        var r = new BinaryReader(new MemoryStream(b));
        byte v = r.ReadByte();
        double antes = r.ReadDouble();
        int n = r.ReadUInt16(), malas = 0;
        bool horaMala = double.IsNaN(antes) || double.IsInfinity(antes) || antes < 0 || antes > hora + 1;
        for (int i = 0; i < n && Parcelas.Count < Tope; i++)
        {
            if (b.Length - r.BaseStream.Position < largo)
            {
                malas += n - i;
                break;
            }
            Parcela p;
            try
            {
                p = Leer(r, v);
            }
            catch (EndOfStreamException)
            {
                malas += n - i;
                break;
            }
            if (p == null)
            {
                malas++;
                continue;
            }
            p.Revisada = horaMala ? hora : antes;
            Agregar(p);
        }
        if (v >= 5 && b.Length - r.BaseStream.Position >= Libro.Largo)
        {
            Libro.Leer(r);
            if (horaMala)
                Libro.Dia = (int)(hora / 24);
        }
        return malas == 0 ? "bien" : $"dañado: {malas} parcelas no se pudieron leer";
    }
}
