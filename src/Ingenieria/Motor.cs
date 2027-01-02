// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// Las reglas de la base automática, sin nada del juego: energía, reglas del controlador, cintas, máquinas y depósitos. Se prueban aparte.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
namespace Ingenieria;
/// <summary>El orden se guarda en la partida: los nuevos van al final.</summary>
public enum Tipo : byte { Nada, Generador, Eolico, Bateria, Transformador, Fusibles, Interruptor, Controlador, Computadora, Reflector, Sensor, Sirena, Camara, Puerta, Cinta, Almacen, Trituradora, Sierra, Horno, Ensambladora, Bobina, Taladro, Poste, PosteDoble, PosteBajo, PosteBajoDoble, Farol, FarolBajo, CurvaD, CurvaI, Clasificador, Bodega, Estante, Repisa, Palanca, Boton, Compuerta, CamaraPared, CamaraMini, Fundidora, Yunque }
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
    /// <summary>La segunda condición («y además»): solo cuentan Que, Mayor, Valor e Item.</summary>
    public Regla Y;
    /// <summary>En la hora, Item es hasta qué hora (más uno): con él, la regla va de Valor a esa hora, aunque pase por la medianoche.</summary>
    public bool Horario => Que == Var.Hora && Item != 0;
    private bool _ya;

    /// <summary>Con un pequeño margen para salir, así no prende y apaga sin parar cuando el valor está justo en el límite.</summary>
    private bool Sola(float v)
    {
        if (SiNo(Que))
            return v > .5f == Mayor;
        if (Horario)
        {
            float a = Valor, b = Item - 1;
            return (a == b || (a < b ? v >= a && v < b : v >= a || v < b)) == Mayor;
        }
        float m = !_ya
            ? 0
            : Que switch { Var.Bateria or Var.Deposito or Var.Llenura => 3, Var.Dentro => Valor / 10, Var.Hora or Var.Cosas => 0, Var.Genera or Var.Gasta => 5, Var.Viento => 4, _ => 1 };
        return _ya = Mayor ? v > Valor - m : v < Valor + m;
    }

    public bool Mirar(float v) => Cumple = Sola(v);

    public bool Mirar(Func<Var, int, float> mide)
    {
        bool x = Sola(mide(Que, Item));
        if (Y != null)
            x &= Y.Mirar(mide(Y.Que, Y.Item));
        return Cumple = x;
    }

    public Regla Copia() =>
        new() { Que = Que, Mayor = Mayor, Valor = Valor, Item = Item, A = A, Prender = Prender, Contrario = Contrario, Cumple = Cumple, _ya = _ya, Y = Y?.Copia() };

    /// <summary>Cuál manda ahora entre las de un mismo destino: la última que se cumple y, si no se cumple ninguna, la última que dice «si no, lo contrario». -1 si ninguna dice nada.</summary>
    public static int Manda(List<Regla> l, Dest d)
    {
        int r = -1;
        for (int i = 0; i < l.Count; i++)
            if (l[i].A == d && (l[i].Cumple || l[i].Contrario && (r < 0 || !l[r].Cumple)))
                r = i;
        return r;
    }

    public void Escribir(BinaryWriter w)
    {
        w.Write((byte)((int)Que | (Mayor ? 32 : 0) | (Prender ? 64 : 0) | (Contrario ? 128 : 0)));
        w.Write(Valor);
        w.Write(Item);
        w.Write((byte)((int)A | (Y != null ? 32 : 0) | (Cumple ? 128 : 0)));
        if (Y != null)
        {
            w.Write((byte)((int)Y.Que | (Y.Mayor ? 32 : 0)));
            w.Write(Y.Valor);
            w.Write(Y.Item);
        }
    }

    public static Regla Leer(BinaryReader r)
    {
        byte b = r.ReadByte();
        var x = new Regla { Que = (Var)(b & 31), Mayor = (b & 32) != 0, Prender = (b & 64) != 0, Contrario = (b & 128) != 0, Valor = r.ReadInt16(), Item = r.ReadUInt16() };
        b = r.ReadByte();
        x.A = (Dest)(b & 31);
        x._ya = x.Cumple = (b & 128) != 0;
        if ((b & 32) != 0)
        {
            byte c = r.ReadByte();
            x.Y = new Regla { Que = (Var)(c & 31), Mayor = (c & 32) != 0, Valor = r.ReadInt16(), Item = r.ReadUInt16() };
        }
        if (x.Que > Var.Termino || x.A > Dest.GrupoH || x.Y != null && x.Y.Que > Var.Termino)
            throw new InvalidDataException("regla");
        return x;
    }
}
/// <summary>Un encargo a una máquina: qué hace (por su producto y su primer material, que no cambian si otro mod agrega recetas) y cuántos.</summary>
public struct Pedido { public ushort Da, De, N; }
public sealed class Receta { public Tipo Maq; public (int Id, int N)[] Entra, Sale; public float Seg; }
/// <summary>En: por dónde va, de 0 a 1. Sal: en el clasificador, por cuál salida (0 al frente, 1 derecha, 2 izquierda).</summary>
public struct Bulto
{
    public ushort Item;
    public float En; /// <summary>En el clasificador: por qué boca sale, y por cuál entró (0 es la de siempre; si no, la boca más uno).</summary>
    public byte Sal, Por;
}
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
    /// <summary>En el clasificador: qué cosas salen por cada boca. Vacía es «lo demás».</summary>
    public readonly List<ushort>[] Para = { new(), new(), new(), new() };
    public bool Aparta =>
    Para[0].Count + Para[1].Count + Para[2].Count + Para[3].Count > 0;

    /// <summary>Al voltear la pieza, cada boca cambia de número: lo elegido se queda del lado donde estaba.</summary>
    public void Voltea()
    {
        Reves = !Reves;
        (Para[0], Para[3]) = (Para[3], Para[0]);
        (Para[1], Para[2]) = (Para[2], Para[1]);
    }

    /// <summary>Con qué línea está pegado: 0 es suelto. Los del mismo número se mueven juntos.</summary>
    public byte Linea;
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
    public readonly Aparato[] Hacia = new Aparato[4];
    public readonly float[] EntraEn = new float[4];
    public IEstante EstDe;
    public readonly IEstante[] EstA = new IEstante[4]; /// <summary>El hueco que hay hasta la pieza que sigue: lo que lleva encima lo cruza andando.</summary>
    public readonly float[] Falta = new float[4];
    public readonly byte[] EntraPor = new byte[4]; /// <summary>El clasificador tiene cuatro bocas: 0 a 2 son las salidas de siempre y 3 la entrada. Aquí, un bit por cada una que hoy hace de entrada; DeBoca es la principal.</summary>
    public byte Bocas = 8, DeBoca = 3, Ult = 3;
    public readonly Aparato[] DeLado = new Aparato[4];
    public readonly List<Aparato> Llegan = new();
    public bool Mete(int k) =>
    (Bocas >> k & 1) != 0; /// <summary>Cuándo salió lo último por cada boca: le toca a la que lleva más tiempo sin usarse.</summary>
    public readonly int[] Usada = new int[4];
    public int Van;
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
    Tipo is Tipo.Camara or Tipo.CamaraPared or Tipo.CamaraMini; /// <summary>Las de los minerales: no llevan corriente ni se unen a nada. Están en la lista solo para poder pegarlas y moverlas con la línea; lo que tienen adentro lo lleva Minerales.</summary>
    public bool Aparte =>
        Tipo is Tipo.Fundidora or Tipo.Yunque;
    public bool EsPoste =>
    Tipo is >= Tipo.Poste and <= Tipo.PosteBajoDoble;
    public bool EsFarol =>
    Tipo is Tipo.Farol or Tipo.FarolBajo;
    public int Salidas =>
    Tipo == Tipo.Clasificador ? 4 : 1;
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
    public bool SeApaga => !EsAlmacen && !EsPoste && !Aparte && Tipo is not (Tipo.Nada or Tipo.Fusibles);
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
    public const int MaxReglas = 10, MaxSeñales = 4, MaxPedidos = 8, MaxGrupo = 8, CabeAlmacen = 300, CabeEstante = 150, CabeRepisa = 450, CabeBodega = 900, CabeMaquina = 60, CabeAManoMax = 999, MaxAparatos = 300;
    public const float Gen = 250, Eol = 240, BatDa = 150, BatCabe = 72000, Lleno = 900f, Sube = 1.15f, Pierde = .8f, Minimo = .35f, SegTaladro = 45f;
    public const int DeVeta = 50, DeVetaPunta = 75;
    public const float PierdeCobre = .95f, Rapido = 1.5f, GastaMas = 1.1f;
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
        t switch { Tipo.Cinta => LargoCinta, Tipo.Clasificador => 1.05f, Tipo.Compuerta => 2 * MedioCurva, Tipo.Trituradora or Tipo.Sierra or Tipo.Horno or Tipo.Ensambladora => 2 * Medio(t), Tipo.Taladro => .5f, _ => 1.1f }; /// <summary>Lo que recorre un bulto: la pieza y el hueco que la separa de la siguiente.</summary>
    public static float Largo(Aparato a) =>
        Largo(a.Tipo) + (a.Tipo == Tipo.Clasificador ? 0 : a.Falta[0]);
    private static float Hueca(Aparato a) =>
    Separa / Largo(a);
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
    /// <summary>Por dónde entra a la boca «por» de un clasificador; en lo demás, su entrada.</summary>
    public static Punta Llegada(Aparato c, int por) =>
        por == 0 || c.Tipo != Tipo.Clasificador ? Entrada(c) : Al_reves(Salida(c, por - 1));

    /// <summary>0 es la de siempre; el clasificador tiene además 1 (derecha), 2 (izquierda) y 3 (por atrás, si nadie llega por ahí).</summary>
    public static Punta Salida(Aparato c, int k) =>
        k == 3 ? Al_reves(Entrada(c))
        : !c.Reves ? Fin(c, k)
        : k == 0 ? Al_reves(Ini(c))
        : Fin(c, 3 - k);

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

    /// <summary>El mismo camino, contando el hueco hasta la pieza que sigue y por qué boca del clasificador entró.</summary>
    public static (float X, float Z, float Gira) Camino(Aparato a, float en, int sal, int por)
    {
        float f = a.Falta[sal], medio = MedioCurva;
        if (a.Tipo == Tipo.Clasificador)
        {
            (float X, float Z) Va(int k)
            {
                float s = a.Reves ? -1 : 1;
                return k switch { 0 => (0, s), 1 => (s, 0), 2 => (-s, 0), _ => (0, -s) };
            }
            float Mira(float x, float z) => (float)(Math.Atan2(x, z) * 180 / Math.PI);
            if (en <= .5f)
            {
                var (x, z) = Va(por == 0 ? 3 : por - 1);
                float q = medio * (1 - 2 * en);
                return (x * q, z * q, Mira(-x, -z));
            }
            var (u, v) = Va(sal);
            float d = (en - .5f) * 2 * (medio + f);
            if (d <= medio || f <= 0)
                return (u * d, v * d, Mira(u, v));
            return Cruza(a, sal, (d - medio) / f, Mira(u, v));
        }
        if (f <= 0)
            return Camino(a.Tipo, en, sal, a.Reves);
        float l = Largo(a.Tipo), va = en * (l + f);
        if (va <= l)
            return Camino(a.Tipo, va / l, sal, a.Reves);
        return Cruza(a, sal, (va - l) / f, Camino(a.Tipo, 1, sal, a.Reves).Gira);
    }

    private static (float, float, float) Cruza(Aparato a, int k, float t, float gira)
    {
        var h = a.Hacia[k];
        var p = Salida(a, k);
        var e = h == null ? p : Llegada(h, a.EntraPor[k]);
        float x = p.X + (e.X - p.X) * t - a.X, z = p.Z + (e.Z - p.Z) * t - a.Z;
        double g = a.Giro * Math.PI / 180;
        float s = (float)Math.Sin(g), c = (float)Math.Cos(g);
        return (x * c - z * s, x * s + z * c, gira);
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
        if (a.Reves)
            a.Voltea();
        a.Red = 0;
        a.Corriente = false;
        _enlaza = true;
        Cambio?.Invoke();
    }

    // ---------- pegar y mover varias juntas ----------
    public int DeLinea(byte n)
    {
        int c = 0;
        if (n != 0) foreach (var a in L) if (a.Linea == n) c++;
        return c;
    }

    private const float AlLado = 6f;

    /// <summary>Todo lo que va unido a esta pieza por cintas, bocas o máquinas, y lo suelto de su misma red que tenga al lado: postes, generador, palancas.</summary>
    public List<Aparato> Cadena(Aparato a)
    {
        Repasa();
        var l = new List<Aparato> { a };
        if (!a.EsCinta && !a.Guarda)
            return l;
        bool Une(Aparato x, Aparato y) => x.EsCinta
        && (Array.IndexOf(x.Hacia, y) >= 0
        || x.De == y
        || Array.IndexOf(x.DeLado, y) >= 0
        || x.Llegan.Contains(y));
        var ya = new HashSet<Aparato> { a };
        for (int i = 0; i < l.Count; i++)
            foreach (var o in L)
                if (!o.Fuera && !ya.Contains(o) && (Une(l[i], o) || Une(o, l[i])))
                {
                    ya.Add(o);
                    l.Add(o);
                }
        int n = l.Count;
        foreach (var o in L)
        {
            if (o.Fuera
            || ya.Contains(o)
            || o.EsCinta && o.Tipo != Tipo.Compuerta
            || o.Guarda
            || o.Red == 0 && !o.Aparte)
                continue;
            float junto = o.Aparte ? 3f : AlLado;
            for (int i = 0; i < n; i++)
            {
                float x = l[i].X - o.X, z = l[i].Z - o.Z;
                if ((o.Aparte || l[i].Red == o.Red) && x * x + z * z < junto * junto && Math.Abs(l[i].Y - o.Y) < 5)
                {
                    l.Add(o);
                    break;
                }
            }
        }
        return l;
    }

    /// <summary>Pega la pieza y lo que lleve unido. Con «con», se suma a esa línea, y si ya era de otra se juntan las dos.</summary>
    /// <summary>Un número de línea sin usar, contando los de las que están a medio construir. 0 si no queda ninguno.</summary>
    public byte LineaLibre()
    {
        for (int k = 1; k < 256; k++)
            if (DeLinea((byte)k) == 0 && !Apartada((byte)k))
                return (byte)k;
        return 0;
    }

    public Func<byte, bool> Apartada = _ => false;

    public byte Pegar(Aparato a, byte con)
    {
        if (a.Fuera)
            return 0;
        if (DeLinea(con) == 0)
            con = 0;
        if (a.Linea != 0)
        {
            if (con == 0 || con == a.Linea)
                return a.Linea;
            byte v = a.Linea;
            foreach (var x in L)
                if (x.Linea == v)
                    x.Linea = con;
            Cambio?.Invoke();
            return con;
        }
        byte n = con;
        if (n == 0)
        {
            n = LineaLibre();
            if (n == 0)
                return 0;
        }
        foreach (var x in Cadena(a))
            if (x.Linea == 0)
                x.Linea = n;
        Cambio?.Invoke();
        return n;
    }

    public int Despegar(Aparato a, bool todas)
    {
        byte v = a.Linea;
        if (v == 0)
            return 0;
        int n = 0;
        foreach (var x in L)
            if (x.Linea == v && (todas || x == a))
            {
                x.Linea = 0;
                n++;
            }
        Cambio?.Invoke();
        return n;
    }

    /// <summary>Cambian de sitio todas a la vez: conservan lo que llevan, su sentido y sus ajustes.</summary>
    public void MudarJuntos(List<(Aparato A, float X, float Y, float Z, float Giro)> l)
    {
        foreach (var (a, x, y, z, g) in l)
        {
            a.X = x;
            a.Y = y;
            a.Z = z;
            a.Giro = g;
            a.Red = 0;
            a.Corriente = false;
            a.Fuera = false;
        }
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
    /// <summary>Lo que da un molino. Casi siempre hay solo brisa: con ella ya mueve una bomba y un par de aspersores, y la tormenta lo lleva al tope.</summary>
    public static float DelViento(float v) => Eol * (.45f + .55f * Math.Clamp(v, 0, 1));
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
        t switch { Tipo.Bateria => new[] { (Cobre, 6), (Oro, 1) }, Tipo.Taladro => new[] { (Diamante, 1), (Acero, 2) }, Tipo.Trituradora or Tipo.Sierra or Tipo.Horno or Tipo.Ensambladora => new[] { (Acero, 3), (416, 1) }, _ => null };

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
                a.Da = a.Activo ? DelViento(a.Viento) * sube : 0;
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
        // el controlador, igual: primero lo contrario de las que no se cumplen y encima lo de las que sí. Así «si llueve, prender luces» no apaga las que otra regla prende de noche
        for (int v = 0; v < 2; v++)
            foreach (var c in L)
                if (c.Tipo == Tipo.Controlador && c.Corriente && c.Prende && c.Red != 0)
                    foreach (var g in c.Reglas)
                    {
                        if (v == 0)
                        {
                            bool antes = g.Cumple;
                            if (antes != g.Mirar((q, i) => Medir(c, q, i)))
                                cambio = true;
                            if (!g.Cumple && g.Contrario)
                                van[(c.Red, g.A)] = new Orden { De = c.Num, A = g.A, Prender = !g.Prender };
                        }
                        else if (g.Cumple)
                            van[(c.Red, g.A)] = new Orden { De = c.Num, A = g.A, Prender = g.Prender };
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
            c.De = null;
            c.Bocas = 8;
            c.DeBoca = 3;
            c.Llegan.Clear();
            for (int k = 0; k < 4; k++)
            {
                c.Hacia[k] = c.DeLado[k] = null;
                c.EntraEn[k] = c.Falta[k] = 0;
                c.EntraPor[k] = 0;
            }
        }
        foreach (var c in L)
            if (c.EsCinta && !c.Fuera && c.Tipo != Tipo.Clasificador)
            {
                c.De = Junto(c, Entrada(c), true, out _, out _);
                c.Hacia[0] = Junto(c, Salida(c, 0), false, out c.EntraEn[0], out c.EntraPor[0]);
                if (c.De == c.Hacia[0])
                    c.De = null;
                if (c.Hacia[0] is { Tipo: Tipo.Clasificador } h)
                    h.Llegan.Add(c);
            }
        foreach (var c in L) if (c.Tipo == Tipo.Clasificador && !c.Fuera) Cruce(c);
        foreach (var c in L)
            if (c.EsCinta)
                for (int k = 0; k < c.Salidas; k++)
                    if (c.Hacia[k] is { EsCinta: true } h)
                    {
                        if (c.EntraEn[k] == 0)
                        {
                            var p = Salida(c, k);
                            var e = Llegada(h, c.EntraPor[k]);
                            float d = (float)Math.Sqrt((e.X - p.X) * (e.X - p.X) + (e.Z - p.Z) * (e.Z - p.Z));
                            c.Falta[k] = d > .06f ? d : 0;
                        }
                        if (c.Tipo == Tipo.Clasificador && !h.Llegan.Contains(c))
                            h.Llegan.Add(c);
                    }
        foreach (var c in L)
            if (c.EsCinta)
                for (int k = 0; k < c.Salidas; k++)
                    if (c.EntraEn[k] > 0 && c.Hacia[k] is { Tipo: Tipo.Cinta } h && h.Falta[0] > 0)
                        c.EntraEn[k] *= LargoCinta / Largo(h);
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

    /// <summary>Qué boca del clasificador recibe y cuál entrega: manda lo que tenga pegado. Donde llega una cinta o sale una máquina, entra. Si por atrás no llega nada y ahí empieza otra cinta, por atrás sale, y entonces recibe del almacén que tenga al lado.</summary>
    private void Cruce(Aparato c)
    {
        int en = 0;
        foreach (var o in c.Llegan)
            en |= 1 << (o.EntraPor[0] == 0 ? 3 : o.EntraPor[0] - 1);
        for (int k = 0; k < 4; k++)
            if ((en >> k & 1) == 0)
                foreach (var o in L)
                    if (o.EsMaquina && !o.Fuera && Math.Abs(o.Y - c.Y) < 1.3f && EnBoca(Al_reves(Salida(c, k)), o, true))
                    {
                        c.DeLado[k] = o;
                        en |= 1 << k;
                        break;
                    }
        if ((en & 8) == 0)
        {
            var e = Entrada(c);
            foreach (var o in L)
                if (o != c && o.Tipo == Tipo.Clasificador && !o.Fuera && Math.Abs(o.Y - c.Y) < 1.3f)
                    for (int k = 0; k < 3; k++)
                    {
                        var p = Salida(o, k);
                        if (Lejos(p, e, out _) < 9)
                            en |= 8;
                    }
        }
        if ((en & 8) == 0)
        {
            var h = Junto(c, Salida(c, 3), false, out _, out _);
            if (h != null
            && (h.EsCinta && h.Tipo != Tipo.Clasificador || h.EsMaquina && EnBoca(Salida(c, 3), h, false)))
            {
                if (en == 0)
                {
                    int cual = -1;
                    for (int k = 0; k < 3; k++)
                        if (Junto(c, Al_reves(Salida(c, k)), true, out _, out _) is { EsAlmacen: true } g)
                        {
                            cual = cual == -1 ? k : -2;
                            c.DeLado[k] = g;
                        }
                    if (cual >= 0)
                        en = 1 << cual;
                    else
                        Array.Clear(c.DeLado, 0, 4);
                }
            }
            else
            {
                c.DeLado[3] = Junto(c, Entrada(c), true, out _, out _);
                if (c.DeLado[3] != null || en == 0)
                    en |= 8;
            }
        }
        c.Bocas = (byte)en;
        if (!c.Mete(3)) for (int k = 0; k < 3; k++) if (c.Mete(k))
        {
            c.DeBoca = (byte)k;
            break;
        }
        for (int k = 0; k < 4; k++)
            if (!c.Mete(k))
                c.Hacia[k] = Junto(c, Salida(c, k), false, out c.EntraEn[k], out c.EntraPor[k]);
        for (int k = 0; k < 4; k++)
            if (c.DeLado[k] != null && Array.IndexOf(c.Hacia, c.DeLado[k]) >= 0)
                c.DeLado[k] = null;
        c.De = c.DeLado[c.DeBoca];
    }

    /// <summary>Hasta dónde se cierra solo un hueco entre dos cintas que están en fila. En uno más grande ya cabe otra cinta.</summary>
    public const float HuecoMax = 1.45f;

    /// <summary>De la punta de una cinta a la entrada de otra: a qué distancia, o 9 si no se unen.</summary>
    private static float Lejos(Punta p, Punta e, out float q)
    {
        float x = e.X - p.X, z = e.Z - p.Z, mira = e.Dx * p.Dx + e.Dz * p.Dz, va = x * p.Dx + z * p.Dz, lado = Math.Abs(x * p.Dz - z * p.Dx);
        q = (float)Math.Sqrt(x * x + z * z);
        return mira >= .3f && q < .6f || mira > .9f && va > 0 && va < HuecoMax && lado < .3f ? q : 9;
    }

    /// <summary>Se avisa cuando cambió qué toca a qué: ahí se buscan los soportes del juego.</summary>
    public Action Enlazado;

    /// <summary>Lo que hay junto a una punta: atrás, de dónde sacar; adelante, dónde dejar o a qué cinta pasar.</summary>
    private Aparato Junto(Aparato c, Punta p, bool atras, out float en, out byte por)
    {
        Aparato r = null;
        float m = 9;
        en = 0;
        por = 0;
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
                    por = 0;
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
                        por = 0;
                    }
                    else if (q >= .75f && Lejos(p, e, out q) < 9 && q + .2f < m)
                    {
                        m = q + .2f;
                        r = o;
                        en = 0;
                        por = 0;
                    }
                }
                else
                    for (byte j = 0; j < (o.Tipo == Tipo.Clasificador && c.Tipo != Tipo.Clasificador ? 4 : 1); j++)
                        if (Lejos(p, j == 0 ? e : Llegada(o, j), out float q) < 9 && q + .2f < m)
                        {
                            m = q + .2f;
                            r = o;
                            en = 0;
                            por = j;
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
        float s = Hueca(c);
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
        ? Hueco(h, c.EntraEn[k])
        && LeToca(h, c, k)
        && (h.Elige == 0 || h.Tipo == Tipo.Clasificador || h.Elige == id)
        : Recibe(h, id) != 0;
    }

    private void Deja(Aparato c, int k, int id)
    {
        var h = c.Hacia[k];
        if (h == null)
            c.EstA[k].Mete(id);
        else if (h.EsCinta)
        {
            h.Lleva.Add(new Bulto { Item = (ushort)id, En = c.EntraEn[k], Por = c.EntraPor[k] });
            h.Ult = Boca(c.EntraPor[k]);
        }
        else
            Mas(h.EsMaquina && Recibe(h, id) < 0 ? h.Sale : h.Entra, id, 1);
    }

    private static byte Boca(int por) => (byte)(por == 0 ? 3 : por - 1);

    /// <summary>¿Hay una cinta con algo en la punta esperando para entrar por esa boca?</summary>
    private static bool Espera(Aparato h, int boca)
    {
        foreach (var o in h.Llegan)
            if (o.Activo && o.Corriente)
                for (int k = 0; k < o.Salidas; k++)
                    if (o.Hacia[k] == h && Boca(o.EntraPor[k]) == boca)
                        foreach (var b in o.Lleva)
                            if (b.En >= .999f && b.Sal == k)
                                return true;
        return false;
    }

    /// <summary>Cuando varias cintas llegan al mismo clasificador entran por turnos: ninguna deja a las otras esperando para siempre.</summary>
    private static bool LeToca(Aparato h, Aparato c, int k)
    {
        if (h.Tipo != Tipo.Clasificador || h.Llegan.Count < 2)
            return true;
        int yo = Boca(c.EntraPor[k]);
        for (int j = (h.Ult + 1) % 4; j != yo; j = (j + 1) % 4)
            if (h.Mete(j) && Espera(h, j))
                return false;
        return true;
    }

    /// <summary>Lo que en el clasificador es «derecho»: el frente de por donde recibe o, si ahí no hay nada, la primera salida que sí lleve a algún lado.</summary>
    public static int Derecho(Aparato c)
    {
        if (c.Bocas == 8)
            return 0;
        bool Va(int k) => !c.Mete(k) && (c.Hacia[k] != null || c.EstA[k] != null);
        int f = c.DeBoca switch { 3 => 0, 0 => 3, 1 => 2, _ => 1 };
        if (Va(f))
            return f;
        for (int k = 0; k < 4; k++)
            if (Va(k))
                return k;
        return f;
    }

    /// <summary>¿Eso puede salir por esa boca? Lo elegido sale solo por donde se eligió; lo demás, por las bocas sin nada elegido. «Elige» es lo de antes de la 2.6.0: una cosa derecho y el resto a los lados.</summary>
    private static bool Vale(Aparato c, int k, int id, int f)
    {
        if (c.Elige != 0)
            return (c.Elige == id) == (k == f);
        if (c.Para[k].Count > 0)
            return c.Para[k].Contains((ushort)id);
        for (int j = 0; j < 4; j++)
            if (c.Para[j].Count > 0 && !c.Mete(j) && c.Para[j].Contains((ushort)id))
                return false;
        return true;
    }

    public const int MaxPara = 30;
    private static readonly List<ushort> _nada = new();
    /// <summary>Lo que se eligió para esa boca, también en los clasificadores de antes.</summary>
    public static List<ushort> De_(Aparato c, int k) =>
        c.Elige == 0 ? c.Para[k] : Derecho(c) == k ? new List<ushort> { c.Elige } : _nada;

    /// <summary>Pone o quita una cosa de una boca. Con la boca en 255 borra todo y vuelve a repartir por turnos.</summary>
    public bool Salida_(Aparato c, int k, int id)
    {
        if (c.Tipo != Tipo.Clasificador)
            return false;
        Repasa();
        if (k > 3)
        {
            c.Elige = 0;
            foreach (var l in c.Para)
                l.Clear();
            Cambio?.Invoke();
            return true;
        }
        if (id <= 0)
            return false;
        if (c.Elige != 0)
        {
            int f = Derecho(c);
            foreach (var l in c.Para)
                l.Clear();
            c.Para[f].Add(c.Elige);
            c.Elige = 0;
        }
        var p = c.Para[k];
        if (!p.Remove((ushort)id))
        {
            if (p.Count >= MaxPara)
                return false;
            p.Add((ushort)id);
        }
        Cambio?.Invoke();
        return true;
    }

    /// <summary>A qué llega una salida siguiendo la línea. Un nulo es un soporte del juego.</summary>
    public List<Aparato> Finales(Aparato c, int k)
    {
        var l = new List<Aparato>();
        var visto = new HashSet<Aparato>();
        void Va(Aparato x, int s)
        {
            for (int n = 0; n < 80; n++)
            {
                var h = x.Hacia[s];
                if (h == null)
                {
                    if (x.EstA[s] is { Vive: true })
                        l.Add(null);
                    return;
                }
                if (!h.EsCinta)
                {
                    if (!l.Contains(h))
                        l.Add(h);
                    return;
                }
                if (!visto.Add(h))
                    return;
                if (h.Tipo == Tipo.Clasificador)
                {
                    for (int j = 0; j < 4; j++)
                        if (!h.Mete(j))
                            Va(h, j);
                    return;
                }
                x = h;
                s = 0;
            }
        }
        Va(c, k);
        return l;
    }

    /// <summary>Por qué una cosa no se iría por esa salida: 0 sí se va, 1 no llega a nada, 2 una cinta del camino solo lleva otra cosa, 3 lo del final no la recibe, 4 ya está lleno. «quien» es la pieza que estorba.</summary>
    public int Estorba(Aparato c, int k, int id, out Aparato quien) => Estorba(c, k, id, out quien, 0);

    private int Estorba(Aparato c, int k, int id, out Aparato quien, int hondo)
    {
        quien = null;
        for (int n = 0; n < 80; n++)
        {
            var h = c.Hacia[k];
            if (h == null)
            {
                if (c.EstA[k] is not { Vive: true } e)
                    return 1;
                return e.Cabe(id) > 0 ? 0 : 3;
            }
            if (!h.EsCinta)
            {
                quien = h;
                if (Cabe(h, id) > 0)
                    return 0;
                if (h.EsAlmacen)
                    return h.Elige != 0 && h.Elige != id ? 3 : 4;
                if (h.EsMaquina && h.Tipo != Tipo.Taladro)
                    foreach (var r in Suyas(h))
                        foreach (var (i, _) in r.Entra) if (i == id)
                            return 4;
                return 3;
            }
            if (h.Tipo == Tipo.Clasificador)
            {
                if (hondo > 5)
                    return 0;
                int f = Derecho(h), peor = 1;
                for (int j = 0; j < 4; j++)
                {
                    if (h.Mete(j) || !Vale(h, j, id, f))
                        continue;
                    int v = Estorba(h, j, id, out var q, hondo + 1);
                    if (v == 0)
                    {
                        quien = null;
                        return 0;
                    }
                    if (v > peor || quien == null)
                    {
                        peor = v;
                        quien = q;
                    }
                }
                return peor;
            }
            if (h.Elige != 0 && h.Elige != id)
            {
                quien = h;
                return 2;
            }
            c = h;
            k = 0;
        }
        return 0;     // da vueltas
    }

    /// <summary>La salida que le toca en el clasificador: a donde se eligió; sin elegir nada, reparte por turnos. -1 si ahora no hay por dónde.</summary>
    private int Escoge(Aparato c, int id)
    {
        int f = Derecho(c), r = -1, sirve = 0;
        for (int k = 0; k < 4; k++)
            if (!c.Mete(k) && Vale(c, k, id, f) && Estorba(c, k, id, out _) is (0 or 4))
                sirve |= 1 << k;     // si por algún lado lo usan, no se va por donde no: antes la mitad de los troncos cruzaba un horno que no los pedía
        for (int k = 0; k < 4; k++)
            if (!c.Mete(k)
            && (sirve == 0 || (sirve >> k & 1) != 0)
            && (r < 0 || c.Usada[k] < c.Usada[r])
            && Vale(c, k, id, f)
            && Pasa(c, k, id))
                r = k;
        if (r >= 0)
            c.Usada[r] = ++c.Van;
        return r;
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
                float paso = dt * 1.1f / Largo(a), tope = 1.0001f, sep = Hueca(a), alto = Espera_ * Largo(a.Tipo) / Largo(a);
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
                    if (tapa && b.En <= alto + .0001f && n > alto)
                    {
                        n = alto;
                        quieto = true;
                    }     // la lámina abajo: espera de este lado
                    if (cla && b.En >= .5f && a.Hacia[b.Sal] == null && a.EstA[b.Sal] == null)
                    {
                        int k = Escoge(a, b.Item);
                        if (k >= 0)
                            b.Sal = (byte)k;
                    }     // le quitaron la salida que llevaba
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
                if (cla)
                {
                    for (int i = 1; i <= 4; i++)
                    {
                        int j = (a.Ult + i) % 4;
                        if (!a.Mete(j))
                            continue;
                        if (Espera(a, j))
                            break;
                        if (a.DeLado[j] is { } o)
                        {
                            int k = o.Listo.Count == 0 ? 0 : Sacar(a, o.Listo.Keys);
                            if (k == 0)
                                continue;
                            Mas(o.Listo, k, -1);
                            a.Lleva.Add(new Bulto { Item = (ushort)k, Por = (byte)((j + 1) % 4) });
                            a.Ult = (byte)j;
                            break;
                        }
                        if (j == a.DeBoca && a.EstDe is { Vive: true } s)
                        {
                            a.Espera -= dt;
                            if (a.Espera > 0)
                                continue;
                            int k = Sacar(a, s.Hay());
                            if (k == 0 || !s.Toma(k))
                            {
                                a.Espera = 1;
                                continue;
                            }
                            a.Lleva.Add(new Bulto { Item = (ushort)k, Por = (byte)((j + 1) % 4) });
                            a.Ult = (byte)j;
                            break;
                        }
                    }
                }
                else if (a.De != null)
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
                if (_paso.Contains(c))
                    return false;
                _paso.Add(c);
                try
                {
                    int f = Derecho(c);
                    for (int k = 0; k < 4; k++)
                        if (!c.Mete(k) && Vale(c, k, id, f))
                            if (Llega(c, k, id, van))
                                return true;
                    return false;
                }
                finally
                {
                    _paso.Remove(c);
                }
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

    private readonly List<Aparato> _paso = new();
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
    /// <summary>Lo que echa un jugador no se reparte como lo de las cintas: entra todo lo que lleve, si la máquina usa ese material.</summary>
    public int CabeAMano(Aparato a, int id)
    {
        if (!a.EsMaquina || a.Tipo == Tipo.Taladro)
            return Cabe(a, id);
        foreach (var r in Suyas(a))
            foreach (var (i, _) in r.Entra) if (i == id)
            {
                a.Entra.TryGetValue(id, out int hay);
                return Math.Max(0, CabeAManoMax - hay);
            }
        return 0;
    }

    public int Meter(Aparato a, int id, int n)
    {
        n = Math.Min(n, CabeAMano(a, id));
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
                    && (l[i].Hacia[0] == o && l[i].EntraEn[0] < .1f && l[i].EntraPor[0] == 0
                    || o.Hacia[0] == l[i] && o.EntraEn[0] < .1f && o.EntraPor[0] == 0))
                        l.Add(o);
        foreach (var c in l)
        {
            c.Voltea();
            for (int i = 0; i < c.Lleva.Count; i++)
            {
                var b = c.Lleva[i];
                b.En = Math.Clamp(1 - b.En, 0, 1);
                b.Sal = b.Por = 0;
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
    private static void Pone(BinaryWriter w, Tipo t, Bulto b)
    {
        w.Write(b.Item);
        w.Write((byte)(Math.Clamp(b.En, 0, 1) * 250));
        if (t == Tipo.Clasificador)
            w.Write((byte)(b.Sal & 3 | b.Por << 2));
    }

    private static Bulto Lee(BinaryReader r, Tipo t, int ve)
    {
        var b = new Bulto { Item = r.ReadUInt16() };
        if (ve < 4)
            return Viejo(t, b.Item, r.ReadByte());
        b.En = r.ReadByte() / 250f;
        if (t == Tipo.Clasificador)
        {
            byte f = r.ReadByte();
            b.Sal = (byte)(f & 3);
            b.Por = (byte)(f >> 2 & 3);
        }
        return b;
    }

    private static Bulto Viejo(Tipo t, ushort item, byte b) =>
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

    internal static void Aparte_(BinaryWriter w, List<ushort>[] l)
    {
        foreach (var p in l)
        {
            w.Write((byte)p.Count);
            foreach (var i in p)
                w.Write(i);
        }
    }

    internal static void Aparte_(BinaryReader r, List<ushort>[] l)
    {
        foreach (var p in l)
        {
            p.Clear();
            int n = r.ReadByte();
            if (n > MaxPara)
                throw new InvalidDataException("salidas");
            while (n-- > 0)
                p.Add(r.ReadUInt16());
        }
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
        w.Write((byte)6);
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
            w.Write(a.Linea);
            w.Write(a.Elige);
            w.Write((ushort)(Math.Clamp(a.Nivel, 0, 1) * 65535));
            w.Write((byte)(a.Corte | (a.Reves ? 8 : 0) | a.Reglas.Count << 4));
            foreach (var g in a.Reglas)
                g.Escribir(w);
            if (a.Tipo == Tipo.Clasificador)
                Aparte_(w, a.Para);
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
                    Pone(w, a.Tipo, b);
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
            if (ve is < 1 or > 6)
                return false;
            bool todo = r.ReadBoolean();
            ushort sigue = r.ReadUInt16();
            var l = new List<Aparato>();
            for (int n = r.ReadUInt16(); n > 0; n--)
            {
                ushort num = r.ReadUInt16();
                var t = (Tipo)r.ReadByte();
                if (t == 0 || t > Tipo.Yunque)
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
                a.Linea = ve > 4 ? r.ReadByte() : (byte)0;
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
                if (ve > 5 && t == Tipo.Clasificador)
                    Aparte_(r, a.Para);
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
                        a.Lleva.Add(Lee(r, t, ve));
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
                    Pone(w, a.Tipo, b);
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
                if (a == null)
                    return;
                for (int n = r.ReadByte(); n > 0; n--)
                {
                    var x = Lee(r, a?.Tipo ?? Tipo.Cinta, 4);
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
