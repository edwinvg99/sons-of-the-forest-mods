// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// Las reglas de la base automática, sin nada del juego: energía, reglas del controlador, cintas, máquinas y depósitos. Se prueban aparte.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
namespace Ingenieria;
/// <summary>El orden se guarda en la partida: los nuevos van al final.</summary>
public enum Tipo : byte { Nada, Generador, Eolico, Bateria, Transformador, Fusibles, Interruptor, Controlador, Computadora, Reflector, Sensor, Sirena, Camara, Puerta, Cinta, Almacen, Trituradora, Sierra, Horno, Ensambladora, Bobina, Taladro, Poste, PosteDoble, PosteBajo, PosteBajoDoble, Farol, FarolBajo, CurvaD, CurvaI, Clasificador, Bodega, Estante, Repisa, Palanca, Boton, Compuerta, CamaraPared, CamaraMini }
/// <summary>Lo que se puede mandar. Desde GrupoA son las letras que les pone el jugador.</summary>
public enum Dest : byte { Luces, Reflectores, Bombas, Aspersores, Sirenas, Puertas, Cintas, Maquinas, Generadores, Bobinas, Otros, GrupoA, GrupoB, GrupoC, GrupoD, GrupoE, GrupoF, GrupoG, GrupoH }
/// <summary>Lo que se puede medir. Desde Llenura es lo que mide de sí mismo un almacén o una máquina para dar su señal.</summary>
public enum Var : byte { Bateria, Noche, Hora, Enemigo, Jugador, Lluvia, Viento, Temperatura, Genera, Gasta, Deposito, Cosas, Llenura, Dentro, Trabaja, Termino }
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
    public static bool SiNo(Var v) =>
        v is Var.Noche or Var.Enemigo or Var.Jugador or Var.Lluvia or Var.Trabaja or Var.Termino;

    /// <summary>Con un pequeño margen para salir, así no prende y apaga sin parar cuando el valor está justo en el límite.</summary>
    public bool Mirar(float v)
    {
        if (SiNo(Que))
            return Cumple = v > .5f == Mayor;
        float m = !Cumple
        ? 0
        : Que switch { Var.Bateria or Var.Deposito or Var.Llenura => 3, Var.Dentro => Valor / 10, Var.Hora or Var.Cosas => 0, Var.Genera or Var.Gasta => 5, Var.Viento => 4, _ => 1 };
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
        if (x.Que > Var.Termino || x.A > Dest.GrupoH)
            throw new InvalidDataException("regla");
        return x;
    }
}
/// <summary>Un encargo a una máquina: qué hace (por su producto y su primer material, que no cambian si otro mod agrega recetas) y cuántos.</summary>
public struct Pedido { public ushort Da, De, N; }
public sealed class Receta { public Tipo Maq; public (int Id, int N)[] Entra, Sale; public float Seg; }
/// <summary>En: por dónde va, de 0 a 1. Sal: en el clasificador, por cuál salida (0 al frente, 1 derecha, 2 izquierda).</summary>
public struct Bulto { public ushort Item; public float En; public byte Sal; }
/// <summary>Un soporte del propio juego (troncos, piedras, palos): las cintas sacan y meten sin que el motor sepa nada del juego.</summary>
public interface IEstante
{
    bool Vive { get; }
    IEnumerable<int> Hay();
    int Cabe(int id);
    bool Toma(int id);
    bool Mete(int id);
}
public struct Punta { public float X, Z, Dx, Dz; }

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
    public readonly List<Pedido> Cola = new();
    public bool Repite;
    public byte Va;
    public ushort Hechas;
    public readonly List<Bulto> Lleva = new();
    public bool Mejora;
    /// <summary>La cinta va al contrario de como se puso.</summary>
    public bool Reves;
    /// <summary>Alguien la levantó: guarda lo suyo, pero en su sitio ya no hay nada. No se une a nadie, no trabaja ni ocupa lugar.</summary>
    public bool Fuera;
    // de momento, no se guarda
    public int Red;
    public bool Corriente;
    public float Da, Viento;
    public Marcha Como;
    public bool Enemigo, Jugador;
    public byte Corte;
    public float Espera;
    public int Veta;
    public Receta Haz;
    public Aparato De, Viene;
    public readonly Aparato[] Hacia = new Aparato[3];
    public readonly float[] EntraEn = new float[3];
    public IEstante EstDe;
    public readonly IEstante[] EstA = new IEstante[3];
    public byte Turno;
    public int Ultimo;
    public bool Activo => Manda >= 0 ? Manda == 1 : Prende;
    public bool Anda => Activo && Corriente;
    public bool EsMaquina =>
        Tipo is Tipo.Trituradora or Tipo.Sierra or Tipo.Horno or Tipo.Ensambladora or Tipo.Taladro;
    public bool Guarda =>
    EsMaquina || EsAlmacen;
    public bool EsRepisa =>
    Tipo is Tipo.Bodega or Tipo.Estante or Tipo.Repisa;
    public bool EsAlmacen =>
    Tipo == Tipo.Almacen || EsRepisa;
    public bool EsCinta =>
    Tipo is Tipo.Cinta or Tipo.CurvaD or Tipo.CurvaI or Tipo.Clasificador or Tipo.Compuerta;
    public bool EsMando =>
    Tipo is Tipo.Palanca or Tipo.Boton;
    public bool EsCamara =>
    Tipo is Tipo.Camara or Tipo.CamaraPared or Tipo.CamaraMini;
    public bool EsPoste =>
    Tipo is >= Tipo.Poste and <= Tipo.PosteBajoDoble;
    public bool EsFarol =>
    Tipo is Tipo.Farol or Tipo.FarolBajo;
    public int Salidas =>
    Tipo == Tipo.Clasificador ? 3 : 1;
    public bool EsFuente =>
    Tipo is Tipo.Generador or Tipo.Eolico or Tipo.Bateria;
    /// <summary>Puede dar señales: avisa a la red cómo está y eso prende o apaga a otros.</summary>
    public bool DaSeñal =>
        EsAlmacen || EsMaquina;
    public bool HacePedidos =>
    EsMaquina && Tipo != Tipo.Taladro;
    public bool Termino =>
    Cola.Count > 0 && Va >= Cola.Count;
    /// <summary>De dónde saca una cinta.</summary>
    public SortedDictionary<int, int> Listo => EsAlmacen ? Entra : Sale;
    public Dest Clase =>
        Tipo switch { Tipo.Reflector => Dest.Reflectores, Tipo.Sirena => Dest.Sirenas, Tipo.Puerta => Dest.Puertas, Tipo.Farol or Tipo.FarolBajo => Dest.Luces, Tipo.Cinta or Tipo.CurvaD or Tipo.CurvaI or Tipo.Clasificador or Tipo.Compuerta => Dest.Cintas, Tipo.Generador => Dest.Generadores, Tipo.Bobina => Dest.Bobinas, _ => EsMaquina ? Dest.Maquinas : Dest.Otros };
    /// <summary>Lo que trae su propio interruptor. El almacén no usa corriente y la caja de fusibles es la que protege.</summary>
    public bool SeApaga => !EsAlmacen && !EsPoste && Tipo is not (Tipo.Nada or Tipo.Fusibles);
    public bool Toca(Dest d) =>
        d >= Dest.GrupoA ? Grupo == d - Dest.GrupoA + 1 : SeManda && d == Clase;

    public bool SeManda =>
    EsMaquina
    || EsCinta
    || EsFarol
    || Tipo is Tipo.Generador or Tipo.Reflector or Tipo.Sirena or Tipo.Puerta or Tipo.Bobina;
}
/// <summary>Una red de cables: lo que ponen y piden los aparatos del juego, más lo de aquí.</summary>
public sealed class Red { public int Id; public float DaOtro, Pide; public float Da, Carga, Cabe; public bool Falta; }
public struct Orden { public ushort De; public Dest A; public bool Prender; }

public sealed class Motor
{
    public const int MaxReglas = 10, MaxSeñales = 4, MaxPedidos = 8, MaxGrupo = 8, CabeAlmacen = 300, CabeEstante = 150, CabeRepisa = 450, CabeBodega = 900, CabeMaquina = 60, MaxAparatos = 300;
    public const float Gen = 250, Eol = 150, BatDa = 150, BatCabe = 72000, Lleno = 900f, Sube = 1.15f, Pierde = .8f, Minimo = .35f, SegTaladro = 45f;
    public const int DeVeta = 50, DeVetaPunta = 75;
    public const float PierdeCobre = .95f, Rapido = 1.5f, GastaMas = 1.4f;
    public const int Cobre = 21906, Hierro = 21907, Oro = 21908, Carbon = 21901, Diamante = 21905, Acero = 21909; /// <summary>Cuánta leña gasta el generador: 1 es lo normal. Lo pone quien aloja.</summary>
    public static float Leña = 1;
    public const float LargoCinta = 2f, Separa = .54f, MedioCurva = .7f; /// <summary>De la mitad de la pieza a su punta: por ahí entra y sale lo que lleva. Las máquinas van montadas sobre su propio pedazo de cinta.</summary>
    public static float Medio(Tipo t) =>
        t switch { Tipo.Cinta => 1, Tipo.Trituradora => .6f, Tipo.Sierra => .75f, Tipo.Horno => .65f, Tipo.Ensambladora => .7f, Tipo.Taladro => .8f, _ => MedioCurva };
    /// <summary>La mitad de lo que ocupa en el piso, de lado y de fondo.</summary>
    public static (float X, float Z) Mitad(Tipo t) =>
        t switch { Tipo.Almacen => (.60f, .375f), Tipo.Estante => (.47f, .31f), Tipo.Repisa => (.93f, .31f), Tipo.Bodega => (1.40f, .31f), Tipo.Trituradora => (.58f, .6f), Tipo.Sierra => (.58f, .75f), Tipo.Horno => (.56f, .65f), Tipo.Ensambladora => (.76f, .7f), Tipo.Taladro => (.65f, .65f), _ => (.5f, .5f) };
    /// <summary>Cuántas cosas se ven en las repisas: no es un dibujo por objeto.</summary>
    public static int Huecos(Tipo t) => t switch { Tipo.Estante => 6, Tipo.Repisa => 12, Tipo.Bodega => 24, _ => 0 };
    public static float Largo(Tipo t) =>
        t switch { Tipo.Cinta => LargoCinta, Tipo.Clasificador => 1.05f, Tipo.Compuerta => 2 * MedioCurva, Tipo.Trituradora or Tipo.Sierra or Tipo.Horno or Tipo.Ensambladora => 2 * Medio(t), Tipo.Taladro => .5f, _ => 1.1f };
    private static float Hueca(Tipo t) =>
    Separa / Largo(t);
    public static int Tope(Tipo t) =>
    t switch { Tipo.Almacen => CabeAlmacen, Tipo.Estante => CabeEstante, Tipo.Repisa => CabeRepisa, Tipo.Bodega => CabeBodega, _ => CabeMaquina };
    /// <summary>Hasta dónde se une un poste con otro (manda el que menos llega) y con un aparato.</summary>
    public const float AlPoste = 5f;
    public static float Alcance(Tipo t) =>
    t switch { Tipo.Poste or Tipo.PosteBajoDoble => 14, Tipo.PosteDoble => 20, Tipo.PosteBajo => 9, Tipo.Farol => 12, _ => 3.2f };
    private static bool Palo(Tipo t) =>
    t is >= Tipo.Poste and <= Tipo.Farol;

    public static float Junta(Tipo a, Tipo b) =>
    Palo(a) && Palo(b) ? Math.Min(Alcance(a), Alcance(b))
    : Palo(a) || Palo(b) ? AlPoste
    : a == Tipo.FarolBajo && b == Tipo.FarolBajo ? 7
    : 3.2f;

    // ---------- las puntas de las cintas, ya en el mundo ----------
    private static Punta En_(Aparato c, float x, float z, float dx, float dz)
    {
        double g = c.Giro * Math.PI / 180;
        float s = (float)Math.Sin(g), k = (float)Math.Cos(g);
        return new Punta { X = c.X + x * k + z * s, Z = c.Z - x * s + z * k, Dx = dx * k + dz * s, Dz = -dx * s + dz * k };
    }

    /// <summary>Por dónde entra y hacia dónde va lo que entra.</summary>
    public static Punta Entrada(Aparato c) =>
        c.Reves ? Al_reves(Fin(c, 0)) : Ini(c);

    private static Punta Al_reves(Punta p)
    {
        p.Dx = -p.Dx;
        p.Dz = -p.Dz;
        return p;
    }

    private static Punta Ini(Aparato c) =>
    En_(c, 0, -Medio(c.Tipo), 0, 1);
    /// <summary>0 es la de siempre; el clasificador tiene además 1 (derecha) y 2 (izquierda).</summary>
    public static Punta Salida(Aparato c, int k) =>
        !c.Reves ? Fin(c, k) : k == 0 ? Al_reves(Ini(c)) : Fin(c, 3 - k);

    private static Punta Fin(Aparato c, int k) =>
    c.Tipo == Tipo.Cinta || c.EsMaquina ? En_(c, 0, Medio(c.Tipo), 0, 1)
    : c.Tipo == Tipo.CurvaD || c.Tipo == Tipo.Clasificador && k == 1 ? En_(c, MedioCurva, 0, 1, 0)
    : c.Tipo == Tipo.CurvaI || k == 2 ? En_(c, -MedioCurva, 0, -1, 0)
    : En_(c, 0, MedioCurva, 0, 1);

    /// <summary>Por dónde va un bulto, visto desde la propia pieza: de lado, hacia adelante y cuánto ha girado.</summary>
    public static (float X, float Z, float Gira) Camino(Tipo t, float en, int sal, bool reves = false)
    {
        if (reves)
        {
            if (t is Tipo.CurvaD or Tipo.CurvaI)
            {
                var (a, b, c) = Camino(t, 1 - en, 0);
                return (a, b, c + 180);
            }
            var (x, z, g) = Camino(t, en, sal);
            return (-x, -z, g + 180);
        }
        if (t == Tipo.Taladro)
            return (0, .3f + .5f * en, 0);
        if (t is Tipo.Cinta or Tipo.Trituradora or Tipo.Sierra or Tipo.Horno or Tipo.Ensambladora)
            return (0, Medio(t) * (2 * en - 1), 0);
        if (t is Tipo.CurvaD or Tipo.CurvaI)
        {
            float l = t == Tipo.CurvaD ? 1 : -1;
            double w = Math.Clamp(en, 0, 1) * Math.PI / 2;
            return (l * MedioCurva * (1 - (float)Math.Cos(w)), MedioCurva * ((float)Math.Sin(w) - 1), l * 90 * en);
        }
        float p = (en - .5f) * 2 * MedioCurva;
        return en <= .5f || sal == 0 ? (0, p, 0) : (sal == 1 ? p : -p, 0, sal == 1 ? 90 : -90);
    }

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
        var a = new Aparato { Num = _sigue, Tipo = t, X = x, Y = y, Z = z, Giro = giro, Prende = t is not (Tipo.Sirena or Tipo.Generador or Tipo.Boton), A = t is Tipo.Palanca or Tipo.Boton ? Dest.GrupoA : Dest.Luces, Grupo = (byte)(t == Tipo.Compuerta ? 1 : 0), Elige = (ushort)(t == Tipo.Boton ? 5 : 0) };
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
        a.Reves = false;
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
        if (a.EsCinta)
            foreach (var b in a.Lleva)
                r.Add((b.Item, 1));
        if (a.Mejora && CuestaMejora(a.Tipo) is { } cu)
            foreach (var (i, n) in cu) r.Add((i, n));
        L.Remove(a);
        _enlaza = true;
        Cambio?.Invoke();
        return r;
    }

    // ---------- energía ----------
    /// <summary>Lo que gasta estando prendido. Lo que solo produce o reparte no gasta.</summary>
    public static float Gasta(Tipo t) =>
        t switch { Tipo.Controlador => 5, Tipo.Computadora => 15, Tipo.Reflector => 40, Tipo.Sensor => 3, Tipo.Sirena => 25, Tipo.Camara or Tipo.CamaraPared => 8, Tipo.CamaraMini => 4, Tipo.Puerta => 20, Tipo.Cinta => 8, Tipo.CurvaD or Tipo.CurvaI => 6, Tipo.Clasificador => 12, Tipo.Compuerta => 8, Tipo.Farol => 15, Tipo.FarolBajo => 8, Tipo.Trituradora => 90, Tipo.Sierra => 70, Tipo.Horno => 120, Tipo.Ensambladora => 80, Tipo.Bobina => 110, Tipo.Taladro => 100, _ => 0 };
    /// <summary>Lo que gasta este, con su mejora: las de acero trabajan más rápido y piden más corriente.</summary>
    public static int Vista(Aparato a) =>
        a.EsCamara ? Math.Min(a.Elige >> 11 & 3, 2) : 0; /// <summary>La vista nocturna y la infrarroja de las cámaras gastan más.</summary>
    public static float Gasta(Aparato a) =>
        (Vista(a) switch { 1 => 6, 2 => 14, _ => 0 }) + Gasta(a.Tipo) * (a.Mejora && a.EsMaquina && a.Tipo != Tipo.Taladro ? GastaMas : 1);
    public static float Rapidez(Aparato a) =>
    a.Mejora && a.EsMaquina && a.Tipo != Tipo.Taladro ? Rapido : 1;
    public static float Seg(Aparato a, Receta r) =>
    (a.Tipo == Tipo.Taladro ? SegTaladro : r?.Seg ?? 10) / Rapidez(a);
    /// <summary>Qué cuesta mejorarlo; nada si no se puede. Se paga una vez y vuelve al desarmarlo.</summary>
    public static (int Id, int N)[] CuestaMejora(Tipo t) =>
        t switch { Tipo.Bateria => new[] { (Cobre, 12), (Oro, 2) }, Tipo.Taladro => new[] { (Diamante, 2), (Acero, 3) }, Tipo.Trituradora or Tipo.Sierra or Tipo.Horno or Tipo.Ensambladora => new[] { (Acero, 5), (416, 1) }, _ => null };

    public bool Mejorar(Aparato a)
    {
        if (a.Mejora || CuestaMejora(a.Tipo) == null)
            return false;
        a.Mejora = true;
        Cambio?.Invoke();
        return true;
    }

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
                a.Nivel = Math.Min(1, a.Nivel + Math.Min(-falta / bat, BatDa) * (a.Mejora ? PierdeCobre : Pierde) * dt / BatCabe);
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
        // la palanca arriba y el botón sin pulsar son lo más débil: cualquier señal los cambia. La palanca abajo, en cambio, manda sobre todo
        foreach (var c in L)
            if (c.Tipo == Tipo.Boton && !c.Prende && c.Red != 0)
                van[(c.Red, c.A)] = new Orden { De = c.Num, A = c.A, Prender = false };
        foreach (var c in L)
            if (c.Tipo == Tipo.Palanca && c.Prende && c.Red != 0)
                van[(c.Red, c.A)] = new Orden { De = c.Num, A = c.A, Prender = true };
        // las señales de almacenes y máquinas: la que se cumple gana a la de otro que solo dice lo contrario
        for (int v = 0; v < 2; v++)
            foreach (var c in L)
                if (c.Reglas.Count > 0 && c.DaSeñal)
                    foreach (var g in c.Reglas)
                    {
                        if (v == 0)
                        {
                            bool antes = g.Cumple;
                            if (antes != g.Mirar(Propio(c, g.Que, g.Item)))
                                cambio = true;
                        }
                        if (c.Red != 0 && (v == 0 ? !g.Cumple && g.Contrario : g.Cumple))
                            van[(c.Red, g.A)] = new Orden { De = c.Num, A = g.A, Prender = g.Cumple == g.Prender };
                    }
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
            if (c.Tipo == Tipo.Boton && c.Prende && c.Red != 0)
                van[(c.Red, c.A)] = new Orden { De = c.Num, A = c.A, Prender = true };
        foreach (var c in L)
            if (c.Tipo is Tipo.Interruptor or Tipo.Palanca && !c.Prende && c.Red != 0)
                van[(c.Red, c.A)] = new Orden { De = c.Num, A = c.A, Prender = false };
        foreach (var c in L)
            if (c.Tipo == Tipo.Fusibles && c.Corte > 0 && c.Red != 0)
                for (int i = 0; i < c.Corte; i++)
                    van[(c.Red, Cortes[i])] = new Orden { De = c.Num, A = Cortes[i], Prender = false };
        foreach (var a in L)
        {
            sbyte m = -1;
            if (a.Red != 0
            && (a.SeManda
            || a.Grupo > 0 && !a.EsMando && a.Tipo is not (Tipo.Controlador or Tipo.Interruptor or Tipo.Fusibles)))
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

    /// <summary>Lo que un almacén o una máquina sabe de sí mismo. En la máquina cuenta lo que ya hizo.</summary>
    public static float Propio(Aparato a, Var v, int item)
    {
        var d = a.Listo;
        switch (v)
        {
            case Var.Llenura:
                return Suma(d) * 100 / Tope(a.Tipo);
            case Var.Dentro:
                if (item == 0)
                    return Suma(d);
                return d.TryGetValue(item, out int n) ? n : 0;
            case Var.Trabaja:
                return a.Como == Marcha.Andando ? 1 : 0;
            case Var.Termino:
                return a.Termino ? 1 : 0;
            default:
                return 0;
        }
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
        if (a.EsAlmacen)
            return a.Elige != 0 && a.Elige != id ? 0 : Math.Max(0, Tope(a.Tipo) - Suma(a.Entra));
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
        if (a.Cola.Count > 0)
        {
            var p = a.Cola[a.Va];
            var r = De(a, p);
            int tandas = (p.N - a.Hechas + r.Sale[0].N - 1) / r.Sale[0].N;
            return Math.Max(0, Math.Min(Math.Max(usa * 2, 12), usa * tandas) - hay);
        }
        return Math.Max(0, Math.Max(usa * 2, CabeMaquina / clases) - hay);     // con pedidos solo trae lo que falta para cumplirlos
    }

    public Receta De(Aparato a, Pedido p)
    {
        foreach (var r in Recetas)
            if (r.Maq == a.Tipo && r.Sale[0].Id == p.Da && r.Entra[0].Id == p.De)
                return r;
        foreach (var r in Recetas)
            if (r.Maq == a.Tipo && r.Sale[0].Id == p.Da)
                return r;
        return null;
    }     // si la receta cambió de materiales, el pedido viejo sigue valiendo

    /// <summary>Lo que ya viene en la cinta cuando la máquina cambió de tarea: si le sirve a otro pedido se guarda; si no le sirve a ninguno, pasa derecho a la salida. Así la línea nunca se tranca.</summary>
    private int Recibe(Aparato a, int id)
    {
        int c = Cabe(a, id);
        if (c > 0 || !a.HacePedidos)
            return c;
        int usa = 0;
        if (a.Cola.Count > 0)
        {
            foreach (var p in a.Cola)
                if (De(a, p) is { } r)
                    foreach (var (i, n) in r.Entra) if (i == id)
                        usa = Math.Max(usa, n);
        }
        else
            foreach (var r in Suyas(a))
                foreach (var (i, n) in r.Entra) if (i == id)
                    return 0;
        if (usa > 0)
        {
            a.Entra.TryGetValue(id, out int hay);
            return Math.Max(0, Math.Max(usa * 2, 12) + 8 - hay);
        }
        return Conoce(a, id) && Suma(a.Sale) < CabeMaquina ? -1 : 0;
    }

    private bool Conoce(Aparato a, int id)
    {
        foreach (var r in Recetas)
            if (r.Maq == a.Tipo)
                foreach (var (i, _) in r.Entra) if (i == id)
                    return true;
        return false;
    }

    public IEnumerable<Receta> Suyas(Aparato a)
    {
        if (a.Cola.Count > 0)
        {
            if (a.Va < a.Cola.Count && De(a, a.Cola[a.Va]) is { } u)
                yield return u;
            yield break;
        }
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

    /// <summary>Sube cada vez que se rehace la línea.</summary>
    public int Vuelta;

    public void Repasa()
    {
        if (_enlaza) Enlazar();
    }

    private void Enlazar()
    {
        _enlaza = false;
        foreach (var c in L) if (c.EsCinta)
        {
            if (c.Fuera)
            {
                c.De = null;
                for (int k = 0; k < 3; k++)
                {
                    c.Hacia[k] = null;
                    c.EntraEn[k] = 0;
                }
                continue;
            }
            c.De = Junto(c, Entrada(c), true, out _);
            for (int k = 0; k < 3; k++)
            {
                c.Hacia[k] = null;
                c.EntraEn[k] = 0;
                if (k < c.Salidas)
                    c.Hacia[k] = Junto(c, Salida(c, k), false, out c.EntraEn[k]);
            }
            if (c.De != null && Array.IndexOf(c.Hacia, c.De) >= 0)
                c.De = null;
        }
        foreach (var c in L)
            c.Viene = null;
        foreach (var c in L)
            if (c.EsCinta)
                for (int k = 0; k < c.Salidas; k++)
                    if (c.Hacia[k] is { EsCinta: true, Viene: null } h && c.EntraEn[k] < .1f)
                        h.Viene = c;
        Vuelta++;
        Enlazado?.Invoke();
    }

    /// <summary>Se avisa cuando cambió qué toca a qué: ahí se buscan los soportes del juego.</summary>
    public Action Enlazado;

    /// <summary>Lo que hay junto a una punta: atrás, de dónde sacar; adelante, dónde dejar o a qué cinta pasar.</summary>
    private Aparato Junto(Aparato c, Punta p, bool atras, out float en)
    {
        Aparato r = null;
        float m = 9;
        en = 0;
        foreach (var o in L)
        {
            if (o == c || o.Fuera || Math.Abs(o.Y - c.Y) > 1.3f)
                continue;
            float x = o.X - p.X, z = o.Z - p.Z;
            if (o.Guarda)
            {
                if (!atras && o.Tipo == Tipo.Taladro)
                    continue;
                if (Toca(p, o, atras, out _, out _, out float q) && q < m)
                {
                    m = q;
                    r = o;
                    en = 0;
                }
            }
            else if (o.EsCinta && !atras)
            {
                var e = Entrada(o);
                if (o.Tipo == Tipo.Cinta)
                {
                    if (e.Dx * p.Dx + e.Dz * p.Dz < -.6f)
                        continue;
                    float s = Math.Clamp(-(x * e.Dx + z * e.Dz), -1, .8f), px = x + e.Dx * s, pz = z + e.Dz * s, q = (float)Math.Sqrt(px * px + pz * pz);
                    if (q < .75f && q + .2f < m)
                    {
                        m = q + .2f;
                        r = o;
                        en = (s + 1) / 2;
                    }
                }
                else
                {
                    if (e.Dx * p.Dx + e.Dz * p.Dz < .3f)
                        continue;
                    float px = e.X - p.X, pz = e.Z - p.Z, q = (float)Math.Sqrt(px * px + pz * pz);
                    if (q < .6f && q + .2f < m)
                    {
                        m = q + .2f;
                        r = o;
                        en = 0;
                    }
                }
            }
        }
        return r;
    }

    /// <summary>¿Esta punta está en la boca propia de la máquina? Ahí la cinta sigue derecho y no hace falta nada más.</summary>
    public static bool EnBoca(Punta p, Aparato o, bool atras)
    {
        if (!o.EsMaquina || !atras && o.Tipo == Tipo.Taladro)
            return false;
        var e = atras ? Salida(o, 0) : Entrada(o);
        return (e.X - p.X) * (e.X - p.X) + (e.Z - p.Z) * (e.Z - p.Z) < .12f && e.Dx * p.Dx + e.Dz * p.Dz > .9f;
    }

    /// <summary>Si la punta alcanza a un almacén o a una máquina: en qué sitio de su cara (y mirando hacia adentro) y qué tan buena es la unión. De frente gana; de lado también vale, si queda cerca.</summary>
    public static bool Toca(Punta p, Aparato o, bool atras, out Punta cara, out float lejos, out float nota)
    {
        cara = default;
        lejos = 0;
        nota = 9;
        if (EnBoca(p, o, atras))
        {
            nota = .1f;
            return true;
        }
        var (hx, hz) = Mitad(o.Tipo);
        double g = o.Giro * Math.PI / 180;
        float s = (float)Math.Sin(g), k = (float)Math.Cos(g), x = p.X - o.X, z = p.Z - o.Z, l = atras ? -1 : 1, lx = x * k - z * s, lz = x * s + z * k, dx = (p.Dx * k - p.Dz * s) * l, dz = (p.Dx * s + p.Dz * k) * l, qx, qz, nx = 0, nz = 0;
        float tx = Math.Abs(dx) < .001f ? Math.Abs(lx) < hx ? -99 : 99 : (-Math.Sign(dx) * hx - lx) / dx, tz = Math.Abs(dz) < .001f ? Math.Abs(lz) < hz ? -99 : 99 : (-Math.Sign(dz) * hz - lz) / dz, t = Math.Max(tx, tz);
        qx = lx + dx * t;
        qz = lz + dz * t;
        if (t > -.6f && t < .9f && Math.Abs(qx) < hx + .02f && Math.Abs(qz) < hz + .02f)
        {
            if (tx > tz)
                nx = Math.Sign(dx);
            else
                nz = Math.Sign(dz);
            lejos = Math.Max(0, t);
            nota = .5f + lejos;
        }
        else
        {
            qx = Math.Clamp(lx, -hx, hx);
            qz = Math.Clamp(lz, -hz, hz);
            lejos = (float)Math.Sqrt((lx - qx) * (lx - qx) + (lz - qz) * (lz - qz));
            if (lejos >= .8f)
                return false;
            if (hx - Math.Abs(qx) < hz - Math.Abs(qz))
                nx = -Math.Sign(qx);
            else
                nz = -Math.Sign(qz);
            nota = .9f + lejos;
        }
        cara = new Punta { X = o.X + qx * k + qz * s, Z = o.Z - qx * s + qz * k, Dx = nx * k + nz * s, Dz = -nx * s + nz * k };
        return true;
    }

    private static bool Hueco(Aparato c, float en)
    {
        if (c.Tipo == Tipo.Clasificador)
        {
            foreach (var b in c.Lleva)
                if (b.En < .5f)
                    return false;
            return c.Lleva.Count < 2;
        }
        float s = Hueca(c.Tipo);
        foreach (var b in c.Lleva)
            if (Math.Abs(b.En - en) < s - .02f)
                return false;
        return c.Lleva.Count < (c.Tipo == Tipo.Cinta ? 4 : 2);
    }

    /// <summary>¿Por esta salida puede irse ahora mismo?</summary>
    private bool Pasa(Aparato c, int k, int id)
    {
        var h = c.Hacia[k];
        if (h == null)
            return c.EstA[k] is { Vive: true } e && e.Cabe(id) > 0;
        return h.EsCinta
        ? Hueco(h, c.EntraEn[k]) && (h.Elige == 0 || h.Tipo == Tipo.Clasificador || h.Elige == id)
        : Recibe(h, id) != 0;
    }

    private void Deja(Aparato c, int k, int id)
    {
        var h = c.Hacia[k];
        if (h == null)
            c.EstA[k].Mete(id);
        else if (h.EsCinta)
            h.Lleva.Add(new Bulto { Item = (ushort)id, En = c.EntraEn[k] });
        else
            Mas(h.EsMaquina && Recibe(h, id) < 0 ? h.Sale : h.Entra, id, 1);
    }

    /// <summary>La salida que le toca en el clasificador: lo elegido sigue derecho y lo demás se va por los lados; sin elegir nada, reparte por turnos. -1 si ahora no hay por dónde.</summary>
    private int Escoge(Aparato c, int id)
    {
        if (c.Elige != 0 && c.Elige == id)
            return Pasa(c, 0, id) ? 0 : -1;
        for (int i = 1; i <= 3; i++)
        {
            int k = (c.Turno + i) % 3;
            if (c.Elige != 0 && k == 0 || !Pasa(c, k, id))
                continue;
            c.Turno = (byte)k;
            return k;
        }
        return -1;
    }

    /// <summary>Hasta dónde llega un bulto con la compuerta cerrada.</summary>
    public const float Espera_ = .24f;

    /// <summary>El botón: da paso unos segundos y se suelta solo. Pulsarlo otra vez vuelve a contar.</summary>
    public void Pulsar(Aparato a)
    {
        a.Prende = true;
        a.Nivel = 1;
        Pensar();
        Cambio?.Invoke();
    }

    public void Mover(float dt)
    {
        if (_enlaza) Enlazar();
        foreach (var a in L)
        {
            if (a.Fuera) continue;
            if (a.EsCinta)
            {
                bool tapa = a.Tipo == Tipo.Compuerta && !a.Activo;
                a.Como = !a.Activo && !tapa ? Marcha.Apagado : !a.Corriente ? Marcha.SinCorriente : Marcha.Andando;
                if (a.Como != Marcha.Andando)
                    continue;
                float paso = dt * 1.1f / Largo(a.Tipo), tope = 1.0001f, sep = Hueca(a.Tipo);
                bool quieto = false, cla = a.Tipo == Tipo.Clasificador;
                if (a.Lleva.Count > 1)
                    a.Lleva.Sort((p, q) => q.En.CompareTo(p.En));
                for (int i = 0; i < a.Lleva.Count; i++)
                {
                    var b = a.Lleva[i];
                    float n = Math.Min(b.En + paso, Math.Max(b.En, tope));
                    if (cla && b.En < .5f && n >= .5f)
                    {
                        int k = i > 0 ? -1 : Escoge(a, b.Item);
                        if (k < 0)
                        {
                            n = .4999f;
                            quieto = true;
                        }
                        else
                            b.Sal = (byte)k;
                    }
                    if (tapa && b.En <= Espera_ + .0001f && n > Espera_)
                    {
                        n = Espera_;
                        quieto = true;
                    }     // la lámina abajo: espera de este lado
                    if (n >= 1)
                    {
                        if (Pasa(a, b.Sal, b.Item))
                        {
                            Deja(a, b.Sal, b.Item);
                            a.Lleva.RemoveAt(i--);
                            continue;
                        }
                        n = 1;
                        quieto = true;
                    }
                    b.En = n;
                    a.Lleva[i] = b;
                    tope = cla ? 1.0001f : n - sep;
                }
                if (quieto && !tapa && a.Lleva.Count >= (a.Tipo == Tipo.Cinta ? 4 : 2))
                    a.Como = Marcha.Lleno;
                if (!Hueco(a, 0))
                    continue;
                if (a.De != null)
                {
                    if (a.De.Listo.Count == 0)
                        continue;
                    int k = Sacar(a, a.De.Listo.Keys);
                    if (k != 0)
                    {
                        Mas(a.De.Listo, k, -1);
                        a.Lleva.Add(new Bulto { Item = (ushort)k });
                    }
                }
                else if (a.EstDe is { Vive: true } e)
                {
                    a.Espera -= dt;
                    if (a.Espera > 0)
                        continue;
                    int k = Sacar(a, e.Hay());
                    if (k != 0 && e.Toma(k))
                        a.Lleva.Add(new Bulto { Item = (ushort)k });
                    else
                        a.Espera = 1;
                }
            }
            else if (a.Tipo == Tipo.Boton && a.Prende)
            {
                a.Nivel -= dt / Math.Max(1, (int)a.Elige);
                if (a.Nivel <= 0)
                {
                    a.Nivel = 0;
                    a.Prende = false;
                    Pensar();
                    Cambio?.Invoke();
                }
            }
            else if (a.EsMaquina)
            {
                a.Haz = null;
                Trabajar(a, dt);
                Enseña(a);
            }
        }
    }

    /// <summary>Qué toma la cinta: lo que se le eligió; si no se le eligió nada, lo que le sirva a donde va.</summary>
    private int Sacar(Aparato c, IEnumerable<int> hay)
    {
        int pri = 0;
        foreach (var k in hay)
        {
            if (!(c.Elige == 0 || c.Tipo == Tipo.Clasificador || c.Elige == k)
            || !(c.Elige == k && c.Tipo != Tipo.Clasificador && TieneSalida(c) && !AMaquina(c) || Sirve(c, k, 0)))
                continue;
            if (k > c.Ultimo)
            {
                c.Ultimo = k;
                return k;
            }
            if (pri == 0)
                pri = k;
        }
        return c.Ultimo = pri;
    }     // va turnando lo que hay: así no saca primero todos los troncos y después lo demás

    private static bool AMaquina(Aparato c)
    {
        for (int n = 0; n < 60; n++)
        {
            var h = c.Hacia[0];
            if (h == null || c.Tipo == Tipo.Clasificador)
                return false;
            if (!h.EsCinta)
                return h.EsMaquina;
            c = h;
        }
        return false;
    }

    private static bool TieneSalida(Aparato c) => c.Hacia[0] != null || c.EstA[0] != null;

    /// <summary>Sigue la línea hasta el final: ¿alguien recibe esto?</summary>
    private bool Sirve(Aparato c, int id, int van)
    {
        for (int n = 0; n < 60; n++)
        {
            foreach (var b in c.Lleva)
                if (b.Item == id)
                    van++;
            if (c.Tipo == Tipo.Clasificador)
            {
                for (int k = 0; k < 3; k++)
                    if (c.Elige == 0 || (c.Elige == id) == (k == 0))
                        if (Llega(c, k, id, van))
                            return true;
                return false;
            }
            var h = c.Hacia[0];
            if (h == null || !h.EsCinta)
                return Llega(c, 0, id, van);
            if (h.Elige != 0 && h.Tipo != Tipo.Clasificador && h.Elige != id)
                return false;
            c = h;
        }
        return true;     // da vueltas: que siga
    }

    private int _hondo;

    private bool Llega(Aparato c, int k, int id, int van)
    {
        var h = c.Hacia[k];
        if (h == null)
            return c.EstA[k] is { Vive: true } e && e.Cabe(id) > van;
        if (!h.EsCinta)
            return Cabe(h, id) > van;
        if (_hondo > 6)
            return true;
        _hondo++;
        try
        {
            return (h.Elige == 0 || h.Tipo == Tipo.Clasificador || h.Elige == id) && Sirve(h, id, van);
        }
        finally
        {
            _hondo--;
        }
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
                Mas(a.Sale, a.Veta != 0 && _az.Next(100) < (a.Mejora ? DeVetaPunta : DeVeta) ? a.Veta
                : _az.Next(4) == 0 ? 640
                : 476, 1);
            }
            return;
        }
        while (a.Cola.Count > 0 && a.Va < a.Cola.Count && De(a, a.Cola[a.Va]) == null)
            a.Va++;
        if (a.Termino)
        {
            a.Como = Marcha.Listo;
            a.Avance = 0;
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
        a.Haz = r;
        if (!a.Corriente)
        {
            a.Como = Marcha.SinCorriente;
            return;
        }
        a.Como = Marcha.Andando;
        a.Avance += dt * Rapidez(a) / r.Seg;
        if (a.Avance < 1)
            return;
        a.Avance = 0;
        foreach (var (i, n) in r.Entra) Mas(a.Entra, i, -n);
        foreach (var (i, n) in r.Sale) Mas(a.Sale, i, n);
        if (a.Cola.Count > 0 && (a.Hechas += (ushort)r.Sale[0].N) >= a.Cola[a.Va].N)
        {
            a.Hechas = 0;
            if (++a.Va >= a.Cola.Count && a.Repite)
                a.Va = 0;
            Cambio?.Invoke();
        }
    }

    /// <summary>Lo que se ve pasar por la máquina: entra el material, se trabaja en la mitad y sale el producto. Es solo para la vista.</summary>
    private static void Enseña(Aparato a)
    {
        a.Lleva.Clear();
        void Va(int id, float en) => a.Lleva.Add(new Bulto { Item = (ushort)id, En = en });
        int fuera = 0, dentro = 0;
        foreach (var k in a.Sale.Keys)
        {
            fuera = k;
            break;
        }
        foreach (var k in a.Entra.Keys)
        {
            dentro = k;
            break;
        }
        if (a.Tipo == Tipo.Taladro)
        {
            if (fuera != 0)
                Va(fuera, 1);
            return;
        }
        if (a.Haz != null)
        {
            if (a.Avance < .5f)
                Va(a.Haz.Entra[0].Id, a.Avance);
            else if (fuera == 0)
                Va(a.Haz.Sale[0].Id, a.Avance);
        }
        else if (dentro != 0)
            Va(dentro, .1f);
        if (fuera != 0)
            Va(fuera, 1);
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

    /// <summary>La cinta empieza a andar al contrario: ella sola, o toda la línea que sigue y que viene, hasta la primera máquina, almacén o cruce. Lo que lleva encima se devuelve. Dice cuántas cambió.</summary>
    public int Invertir(Aparato a, bool linea)
    {
        if (!a.EsCinta)
            return 0;
        Repasa();
        var l = new List<Aparato> { a };
        if (linea)
            for (int i = 0; i < l.Count; i++)
                foreach (var o in L)
                    if (o.EsCinta
                    && !o.Fuera
                    && !l.Contains(o)
                    && (l[i].Hacia[0] == o && l[i].EntraEn[0] < .1f || o.Hacia[0] == l[i] && o.EntraEn[0] < .1f))
                        l.Add(o);
        foreach (var c in l)
        {
            c.Reves = !c.Reves;
            for (int i = 0; i < c.Lleva.Count; i++)
            {
                var b = c.Lleva[i];
                b.En = Math.Clamp(1 - b.En, 0, 1);
                b.Sal = 0;
                c.Lleva[i] = b;
            }
        }
        _enlaza = true;
        Cambio?.Invoke();
        return l.Count;
    }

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

    /// <summary>Lo que un jugador le cambia a la lista de pedidos. 0 agrega, 1 quita, 2 cambia cuántos, 3 sube, 4 repetir o no, 5 desde el comienzo, 6 borra todo.</summary>
    public bool Encargar(Aparato a, byte op, int i, Pedido p)
    {
        if (!a.HacePedidos) return false;
        bool en = i >= 0 && i < a.Cola.Count;
        int hace = a.Va;
        switch (op)
        {
            case 0:
                if (a.Cola.Count >= MaxPedidos || p.N == 0 || De(a, p) == null) return false;
                a.Cola.Add(p);
                break;
            case 1:
                if (!en)
                    return false;
                a.Cola.RemoveAt(i);
                if (i < a.Va)
                    a.Va--;
                else if (i == a.Va)
                {
                    a.Hechas = 0;
                    a.Avance = 0;
                }
                break;
            case 2:
                if (!en || p.N == 0)
                    return false;
                var q = a.Cola[i];
                q.N = p.N;
                a.Cola[i] = q;
                if (i == a.Va && a.Hechas >= q.N)
                {
                    a.Hechas = 0;
                    a.Va++;
                }
                break;
            case 3:
                if (!en || i == 0)
                    return false;
                (a.Cola[i - 1], a.Cola[i]) = (a.Cola[i], a.Cola[i - 1]);
                if (i == a.Va || i - 1 == a.Va)
                {
                    a.Hechas = 0;
                    a.Avance = 0;
                }
                break;
            case 4:
                a.Repite = p.N != 0;
                break;
            case 5:
                a.Va = 0;
                a.Hechas = 0;
                a.Avance = 0;
                break;
            case 6:
                a.Cola.Clear();
                a.Va = 0;
                a.Hechas = 0;
                a.Avance = 0;
                break;
            default:
                return false;
        }
        if (a.Cola.Count == 0)
        {
            a.Va = 0;
            a.Hechas = 0;
        }
        else if (a.Va >= a.Cola.Count && a.Repite) a.Va = 0;
        if (a.Cola.Count > 0 || a.Tipo == Tipo.Ensambladora)
            foreach (var x in a.Entra.ToList())
            {
                bool sirve = false;
                if (a.Cola.Count > 0)
                {
                    foreach (var o in a.Cola)
                        if (De(a, o) is { } r)
                            foreach (var (id, _) in r.Entra) sirve |= id == x.Key;
                }
                else
                    foreach (var r in Suyas(a))
                        foreach (var (id, _) in r.Entra) sirve |= id == x.Key;
                if (!sirve)
                {
                    Mas(a.Sale, x.Key, x.Value);
                    a.Entra.Remove(x.Key);
                }
            }     // lo que ya no le sirve a ningún pedido sale
        Cambio?.Invoke();
        return true;
    }

    public void Enlaces() => _enlaza = true;

    // ---------- guardar y compartir ----------
    private static byte Pone(Tipo t, Bulto b)
    {
        float e = Math.Clamp(b.En, 0, 1);
        return t == Tipo.Clasificador
        ? (byte)(Math.Min((int)(e * 80), 80) + b.Sal * 83)
        : (byte)(e * 250);
    }

    private static Bulto Lee(Tipo t, ushort item, byte b) =>
        t == Tipo.Clasificador
        ? new Bulto { Item = item, En = Math.Min(b % 83 / 80f, 1), Sal = (byte)Math.Min(b / 83, 2) }
        : new Bulto { Item = item, En = b / 250f };

    /// <summary>En la estantería, Lleva es solo lo que se ve en las repisas: de cada cosa, qué parte de la estantería ocupa. No son objetos de más.</summary>

    public void Muestra(Aparato a)
    {
        a.Lleva.Clear();
        foreach (var x in a.Entra.OrderByDescending(x => x.Value).Take(Huecos(a.Tipo)))
            a.Lleva.Add(new Bulto { Item = (ushort)x.Key, En = Math.Clamp(x.Value / (float)Tope(a.Tipo), .004f, 1f) });
    }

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
        w.Write((byte)3);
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
            w.Write((byte)((a.Prende ? 1 : 0) | (a.Manda + 1) << 1 | a.Grupo << 3 | (a.Mejora ? 128 : 0)));
            w.Write((byte)a.A);
            w.Write(a.Elige);
            w.Write((ushort)(Math.Clamp(a.Nivel, 0, 1) * 65535));
            w.Write((byte)(a.Corte | (a.Reves ? 8 : 0) | a.Reglas.Count << 4));
            foreach (var g in a.Reglas)
                g.Escribir(w);
            if (a.EsMaquina)
            {
                w.Write((byte)(a.Cola.Count | (a.Repite ? 128 : 0)));
                if (a.Cola.Count > 0)
                {
                    w.Write(a.Va);
                    w.Write(a.Hechas);
                    foreach (var p in a.Cola)
                    {
                        w.Write(p.Da);
                        w.Write(p.De);
                        w.Write(p.N);
                    }
                }
            }
            if (todo)
            {
                w.Write(a.Avance);
                Cosas(w, a.Entra);
                Cosas(w, a.Sale);
                w.Write((byte)a.Lleva.Count);
                foreach (var b in a.Lleva)
                {
                    w.Write(b.Item);
                    w.Write(Pone(a.Tipo, b));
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
            byte ve = r.ReadByte();
            if (ve is < 1 or > 3)
                return false;
            bool todo = r.ReadBoolean();
            ushort sigue = r.ReadUInt16();
            var l = new List<Aparato>();
            for (int n = r.ReadUInt16(); n > 0; n--)
            {
                ushort num = r.ReadUInt16();
                var t = (Tipo)r.ReadByte();
                if (t == 0 || t > Tipo.CamaraMini)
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
                a.Grupo = (byte)(f >> 3 & 15);
                a.Mejora = (f & 128) != 0 && CuestaMejora(t) != null;
                a.A = (Dest)r.ReadByte();
                a.Elige = r.ReadUInt16();
                if (ve < 3 && t == Tipo.Ensambladora && a.Elige > 16)
                    a.Elige = (ushort)(a.Elige switch { 17 => 21, 18 => 7, _ => a.Elige - 2 });
                a.Nivel = r.ReadUInt16() / 65535f;
                f = r.ReadByte();
                a.Corte = (byte)(f & 7);
                a.Reves = (f & 8) != 0 && a.EsCinta;
                a.Reglas.Clear();
                for (int k = f >> 4; k > 0; k--)
                    a.Reglas.Add(Regla.Leer(r));
                a.Cola.Clear();
                a.Va = 0;
                a.Hechas = 0;
                a.Repite = false;
                if (ve > 1 && a.EsMaquina)
                {
                    f = r.ReadByte();
                    a.Repite = f > 127;
                    f &= 127;
                    if (f > MaxPedidos)
                        return false;
                    if (f > 0)
                    {
                        a.Va = Math.Min(r.ReadByte(), f);
                        a.Hechas = r.ReadUInt16();
                        while (f-- > 0)
                            a.Cola.Add(new Pedido { Da = r.ReadUInt16(), De = r.ReadUInt16(), N = r.ReadUInt16() });
                    }
                }
                if (todo)
                {
                    a.Avance = r.ReadSingle();
                    Cosas(r, a.Entra);
                    Cosas(r, a.Sale);
                    a.Lleva.Clear();
                    for (int k = r.ReadByte(); k > 0; k--)
                        a.Lleva.Add(Lee(t, r.ReadUInt16(), r.ReadByte()));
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
            foreach (var n in l)
                if (Por(n.Num) is { Fuera: true } v && v.X == n.X && v.Z == n.Z)
                    n.Fuera = true;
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
            w.Write((byte)((int)a.Como | (a.Cola.Count > 0 ? 8 : 0) | (a.Corriente ? 16 : 0) | (a.Enemigo ? 32 : 0) | (a.Jugador ? 64 : 0) | (a.Lleva.Count > 0 ? 128 : 0)));
            w.Write((byte)Math.Round(Math.Clamp(a.EsMaquina ? a.Avance : a.Nivel, 0, 1) * 255));
            if (a.Cola.Count > 0)
            {
                w.Write(a.Va);
                w.Write(a.Hechas);
            }
            if (a.Lleva.Count > 0)
            {
                w.Write((byte)a.Lleva.Count);
                foreach (var b in a.Lleva)
                {
                    w.Write(b.Item);
                    w.Write(Pone(a.Tipo, b));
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
                if ((f & 8) != 0)
                {
                    byte va = r.ReadByte();
                    ushort he = r.ReadUInt16();
                    if (a != null)
                    {
                        a.Va = (byte)Math.Min(va, a.Cola.Count);
                        a.Hechas = he;
                    }
                }
                if (a != null)
                {
                    a.Como = (Marcha)(f & 7);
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
                    var x = Lee(a?.Tipo ?? Tipo.Cinta, r.ReadUInt16(), r.ReadByte());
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

    /// <summary>Todo lo guardado en los almacenes de la misma red que «c», o a menos de 30 metros.</summary>
    public byte[] Total(Aparato c)
    {
        var d = new SortedDictionary<int, int>();
        foreach (var a in L)
            if (a.EsAlmacen
            && (a.Red == c.Red && c.Red != 0 || (a.X - c.X) * (a.X - c.X) + (a.Z - c.Z) * (a.Z - c.Z) < 900))
                foreach (var x in a.Entra)
                    Mas(d, x.Key, x.Value);
        var m = new MemoryStream();
        Cosas(new BinaryWriter(m), d);
        return m.ToArray();
    }

    public static SortedDictionary<int, int> LeerTotal(byte[] b)
    {
        var d = new SortedDictionary<int, int>();
        try
        {
            if (b != null)
                Cosas(new BinaryReader(new MemoryStream(b)), d);
        }
        catch (EndOfStreamException) { }
        return d;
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
