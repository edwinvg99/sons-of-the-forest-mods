// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// Las reglas de los minerales, sin nada del juego para poder probarlas por fuera: dónde hay vetas, qué tan duras son, cómo se funde y qué da cada metal.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
namespace Minerales;

public enum Mineral : byte { Nada, Carbon, Cobre, Hierro, Oro, Diamante }
public enum Metal : byte { Nada, Cobre, Hierro, Oro, Diamante, Solafita }
/// <summary>Cómo es el suelo en un punto: altura sobre el mar, inclinación en grados, si está en una zanja y a cuánto queda la cueva más cercana.</summary>
public struct Suelo { public bool Sirve; public float Alto, Pend, Cueva; }
/// <summary>«Quedan» es lo que le queda a este jugador: cada uno saca lo suyo de la misma veta, como con las maletas del juego.</summary>
public sealed class Veta
{
    public int Celda;
    public Mineral De;
    public float X, Z, Giro, Escala;
    public byte Forma;
    public int Quedan;
}
public sealed class Horno
{
    public ushort Num;
    public float X, Y, Z;
    public float Fuego, Avance;
    public readonly short[] Crudo = new short[3], Listo = new short[3];
    public bool Arde;

    /// <summary>El que se está fundiendo: el primero que tenga material y sitio para salir.</summary>
    public int Toca
    {
        get
        {
            for (int i = 0; i < 3; i++)
                if (Crudo[i] > 0 && Listo[i] < Motor.TopeHorno)
                    return i;
            return -1;
        }
    }
}
/// <summary>Lo que un metal le da a un arma.</summary>
public readonly struct Mejora
{
    public readonly float Dano, Vel, Tala, Pico;
    public readonly int Nivel;

    public Mejora(float d, float v, float t, float p, int n)
    {
        Dano = d;
        Vel = v;
        Tala = t;
        Pico = p;
        Nivel = n;
    }
}
/// <summary>Para qué sirve cada cosa: el metal le mejora eso y no lo demás.</summary>
public enum Uso : byte { Nada, Pico, Hacha, Filo, Golpe, Lanza, Pala }
/// <summary>Cuánto cambia cada número del arma. Bloqueo: la parte del golpe que hoy se le cuela y deja de colarse. Derriba se suma; lo demás multiplica.</summary>
public struct Ventaja { public float Dano, Vel, Tala, Pico, Bloqueo, Esfuerzo, Derriba, Corte, Peso; }
public sealed class Motor
{
    // ---------- objetos ----------
    public const int Carbon = 21901, CobreCrudo = 21902, HierroCrudo = 21903, OroCrudo = 21904, Diamante = 21905, Cobre = 21906, Hierro = 21907, Oro = 21908, Acero = 21909, Solafita = 664, Pico = 663;
    public static int Item(Mineral m) =>
        m == Mineral.Nada ? 0 : Carbon + (int)m - 1;
    public static readonly int[] Crudos = { CobreCrudo, HierroCrudo, OroCrudo }, Lingotes = { Cobre, Hierro, Oro };

    // ---------- vetas ----------
    public const int Lado = 100, Metros = 40, Mitad = Lado * Metros / 2;
    public const int TopeHorno = 60, TopeCrudo = 250;
    public static int Dureza(Mineral m) =>
        m switch { Mineral.Carbon => 1, Mineral.Cobre => 1, Mineral.Hierro => 2, _ => 3 };
    public static float Aguante(Mineral m) =>
        m switch { Mineral.Carbon => 2.4f, Mineral.Cobre => 3f, Mineral.Hierro => 4.5f, Mineral.Oro => 6f, _ => 9f };
    public static int Unidades(Mineral m) =>
        m switch { Mineral.Carbon => 8, Mineral.Cobre => 7, Mineral.Hierro => 6, Mineral.Oro => 4, Mineral.Diamante => 3, _ => 0 };

    /// <summary>Con qué se pica: nivel (qué tan duro puede) y fuerza de cada golpe. Solo el pico saca mineral; las hachas son para los árboles y para pelear.</summary>
    public static (int Nivel, float Fuerza) Pica(int item, Metal g)
    {
        var (n, f) = item switch { Pico => (2, 2.4f), _ => (0, 0f) };
        if (n == 0)
            return (0, 0);
        var m = De(g);
        return (Math.Max(n, m.Nivel), f * m.Pico);
    }

    public static bool EsHerramienta(int item) =>
        item == Pico;
    public static bool EsHacha(int item) =>
    Para(item) == Uso.Hacha;
    public static Uso Para(int item) =>
        item switch { Pico => Uso.Pico, 431 or 356 or 379 => Uso.Hacha, 380 or 359 or 367 => Uso.Filo, 477 or 525 or 340 => Uso.Golpe, 474 => Uso.Lanza, 485 => Uso.Pala, _ => Uso.Nada };
    /// <summary>Lo que pesa cada una en el juego; 1 es lo normal. Las pesadas ganan además agilidad.</summary>
    private static float Kilos(int item) => item switch { 431 => 2f, 477 => 1.4f, _ => 1f };
    private static float Parte(Metal g) =>
        g switch { Metal.Cobre => .25f, Metal.Hierro => .5f, Metal.Oro => .6f, Metal.Diamante => .85f, Metal.Solafita => 1f, _ => 0f };

    public static Ventaja Da(int item, Metal g)
    {
        var m = De(g);
        var u = Para(item);
        float p = Parte(g), k = Math.Max(0, Kilos(item) - 1);
        float X(float v, float q) => 1 + (v - 1) * q;
        var r = new Ventaja { Dano = 1, Vel = 1, Tala = 1, Pico = 1, Esfuerzo = 1, Corte = 1, Peso = 1 };
        if (g == Metal.Nada || u == Uso.Nada)
            return r;
        switch (u)
        {
            case Uso.Pico:
                r.Pico = m.Pico;
                r.Vel = m.Vel;
                r.Dano = X(m.Dano, .5f);
                r.Esfuerzo = 1 - .35f * p;
                break;
            case Uso.Hacha:
                r.Tala = m.Tala;
                r.Dano = m.Dano;
                r.Vel = m.Vel;
                r.Bloqueo = .5f * p;
                r.Esfuerzo = 1 - .25f * p;
                break;
            case Uso.Filo:
                r.Dano = m.Dano;
                r.Vel = X(m.Vel, 1.15f);
                r.Corte = 1 + .6f * p;
                r.Bloqueo = .3f * p;
                r.Esfuerzo = 1 - .25f * p;
                break;
            case Uso.Golpe:
                r.Dano = m.Dano;
                r.Vel = m.Vel;
                r.Derriba = .22f * p;
                r.Bloqueo = .45f * p;
                r.Esfuerzo = 1 - .2f * p;
                break;
            case Uso.Lanza:
                r.Dano = m.Dano;
                r.Vel = X(m.Vel, .8f);
                r.Esfuerzo = 1 - .45f * p;
                r.Bloqueo = .3f * p;
                break;
            default:
                r.Vel = X(m.Vel, 1.4f);
                r.Dano = m.Dano;
                break;
        }
        if (k > 0)
        {
            r.Vel *= 1 + .16f * k * p;
            r.Peso = 1 - .4f * p;
            r.Esfuerzo *= 1 - .2f * p;
        }
        return r;
    }

    public int Semilla;
    public float Densidad = 1f;
    public int DiasVuelve = 6;
    public int Dia;
    public Func<float, float, Suelo> Medir;
    public Action Cambio;
    private readonly Dictionary<int, Veta> _vetas = new();

    private sealed class Toque
    {
        public int Quedan, Dia;
        public float Van;
    }

    /// <summary>El número del jugador de este PC. No cambia de una partida a otra.</summary>
    public ulong Yo;
    private readonly SortedDictionary<ulong, SortedDictionary<int, Toque>> _toques = new();
    private readonly SortedSet<int> _tapadas = new();
    public int Tocadas =>
    _toques.Values.Sum(x => x.Count);
    public int Mineros =>
    _toques.Count;
    public readonly List<Horno> Hornos = new();
    public readonly Dictionary<ulong, Dictionary<int, byte>> Armas = new();

    private struct Azar
    {
        private uint _s;

        public Azar(int a, int b)
        {
            _s = (uint)a * 2654435761u ^ (uint)b * 2246822519u ^ 0x9E3779B9u;
            for (int i = 0; i < 4; i++)
                U();
        }

        public float U()
        {
            _s ^= _s << 13;
            _s ^= _s >> 17;
            _s ^= _s << 5;
            if (_s == 0)
                _s = 0x1234567;
            return (_s >> 8) / 16777216f;
        }
    }

    public static int CeldaDe(float x, float z)
    {
        int i = (int)Math.Floor((x + Mitad) / Metros), j = (int)Math.Floor((z + Mitad) / Metros);
        return i < 0 || j < 0 || i >= Lado || j >= Lado ? -1 : j * Lado + i;
    }

    /// <summary>La veta de una casilla del mapa, o null si no hay. Sale siempre igual con la misma semilla, así que no hay que mandarla ni guardarla.</summary>
    public Veta En(int celda)
    {
        if (celda < 0 || celda >= Lado * Lado)
            return null;
        if (_vetas.TryGetValue(celda, out var v))
            return v;
        v = Nace(celda);
        _vetas[celda] = v;
        if (v != null)
            v.Quedan = LeQuedan(Yo, v);
        return v;
    }

    private Toque De(ulong quien, int celda) =>
        _toques.TryGetValue(quien, out var l) && l.TryGetValue(celda, out var t) ? t : null;
    private int LeQuedan(ulong quien, Veta v) =>
        _tapadas.Contains(v.Celda) ? 0 : De(quien, v.Celda)?.Quedan ?? Unidades(v.De);

    /// <summary>Cuánto le queda a un jugador en una veta.</summary>
    public int QuedanA(ulong quien, int celda)
    {
        var v = En(celda);
        return v == null ? 0 : LeQuedan(quien, v);
    }

    private void Repasar()
    {
        foreach (var v in _vetas.Values) if (v != null) v.Quedan = LeQuedan(Yo, v);
    }

    /// <summary>La veta más cercana a un punto, aunque este jugador ya haya sacado lo suyo.</summary>
    public Veta Junto(float x, float z, float r)
    {
        Veta m = null;
        float d = r * r;
        for (float a = -r; a <= r; a += r)
            for (float b = -r; b <= r; b += r)
            {
                var v = En(CeldaDe(x + a, z + b));
                if (v == null || _tapadas.Contains(v.Celda))
                    continue;
                float q = (v.X - x) * (v.X - x) + (v.Z - z) * (v.Z - z);
                if (q < d)
                {
                    d = q;
                    m = v;
                }
            }
        return m;
    }

    public bool Conocida(int celda) => _vetas.ContainsKey(celda);

    private Veta Nace(int celda)
    {
        var az = new Azar(Semilla, celda + 1);
        if (az.U() > .62f * Densidad || Medir == null)
            return null;
        float ox = celda % Lado * Metros - Mitad, oz = celda / Lado * Metros - Mitad, mejor = 0, mx = 0, mz = 0;
        Suelo ms = default;
        for (int i = 0; i < 6; i++)
        {
            float x = ox + 4 + az.U() * (Metros - 8), z = oz + 4 + az.U() * (Metros - 8);
            var s = Medir(x, z);
            if (!s.Sirve || s.Alto < 3f || s.Pend < 9f || s.Pend > 50f)
                continue;
            float p = 1.2f - Math.Abs(s.Pend - 28f) / 28f;
            if (p > mejor)
            {
                mejor = p;
                mx = x;
                mz = z;
                ms = s;
            }
        }
        if (mejor <= 0)
            return null;
        float alto = Math.Clamp((ms.Alto - 40f) / 260f, 0f, 1f), cueva = ms.Cueva < 90f ? 1f - ms.Cueva / 90f : 0f;
        // abajo hay más carbón y cobre; arriba y junto a las cuevas, más de lo bueno
        Span<float> w = stackalloc float[] { 34f - 14f * alto, 30f - 12f * alto, 20f + 8f * alto, 7f + 9f * alto + 14f * cueva, 2.5f + 6f * alto + 10f * cueva };
        float suma = 0;
        foreach (float a in w)
            suma += a;
        float q = az.U() * suma;
        int k = 0;
        while (k < 4 && (q -= w[k]) > 0)
            k++;
        var m = (Mineral)(k + 1);
        return new Veta { Celda = celda, De = m, X = mx, Z = mz, Giro = az.U() * 360f, Escala = .85f + az.U() * .4f, Forma = (byte)(az.U() * 2.999f), Quedan = Unidades(m) };
    }

    public void Cerca(float x, float z, float r, List<Veta> l, int nuevas = 999)
    {
        l.Clear();
        int i0 = (int)Math.Floor((x - r + Mitad) / Metros), i1 = (int)Math.Floor((x + r + Mitad) / Metros), j0 = (int)Math.Floor((z - r + Mitad) / Metros), j1 = (int)Math.Floor((z + r + Mitad) / Metros);
        for (int j = Math.Max(0, j0); j <= Math.Min(Lado - 1, j1); j++)
            for (int i = Math.Max(0, i0); i <= Math.Min(Lado - 1, i1); i++)
            {
                int c = j * Lado + i;
                if (!_vetas.ContainsKey(c) && nuevas-- <= 0)
                    continue;
                var v = En(c);
                if (v != null && v.Quedan > 0 && (v.X - x) * (v.X - x) + (v.Z - z) * (v.Z - z) < r * r)
                    l.Add(v);
            }
    }

    /// <summary>Un golpe de un jugador. Dice cuántos minerales le salieron, o -1 si la herramienta no puede, o -2 si a él ya no le queda nada ahí.</summary>
    public int Golpe(ulong quien, int celda, int item, Metal g, out Mineral de)
    {
        var v = En(celda);
        de = v?.De ?? Mineral.Nada;
        if (v == null || LeQuedan(quien, v) <= 0)
            return -2;
        var (n, f) = Pica(item, g);
        if (n < Dureza(v.De))
            return -1;
        if (!_toques.TryGetValue(quien, out var l))
            _toques[quien] = l = new();
        if (!l.TryGetValue(celda, out var t))
            l[celda] = t = new Toque { Quedan = Unidades(v.De) };
        t.Van += f;
        float a = Aguante(v.De);
        int s = 0;
        while (t.Van >= a && t.Quedan > 0)
        {
            t.Van -= a;
            t.Quedan--;
            s++;
        }
        t.Dia = Dia;
        if (s > 0)
        {
            if (quien == Yo)
                v.Quedan = t.Quedan;
            Cambio?.Invoke();
        }
        return s;
    }

    public float Falta(ulong quien, int celda) => De(quien, celda)?.Van ?? 0;

    /// <summary>Ahí construyeron: esa veta no vuelve a salir para nadie.</summary>
    public void Tapar(int celda)
    {
        var v = En(celda);
        if (v == null || !_tapadas.Add(celda))
            return;
        foreach (var l in _toques.Values)
            l.Remove(celda);
        v.Quedan = 0;
        Cambio?.Invoke();
    }

    /// <summary>Empezó otro día: lo que cada quien picó hace rato vuelve a estar completo para él.</summary>
    public void Amanece(int dia)
    {
        if (dia == Dia)
            return;
        bool volvio = dia < Dia, hubo = false;
        Dia = dia;
        foreach (var l in _toques.Values)
        {
            List<int> ya = null;
            foreach (var (c, t) in l)
            {
                if (volvio)
                    t.Dia = Math.Min(t.Dia, dia);
                if (DiasVuelve > 0 && dia - t.Dia >= DiasVuelve)
                    (ya ??= new()).Add(c);
            }
            if (ya == null)
                continue;
            hubo = true;
            foreach (int c in ya)
                l.Remove(c);
        }
        if (!hubo)
            return;
        foreach (ulong q in _toques.Where(x => x.Value.Count == 0).Select(x => x.Key).ToList())
            _toques.Remove(q);
        Repasar();
        Cambio?.Invoke();
    }

    // ---------- fundidora ----------
    public static float Quema(int item) =>
        item switch { 392 => 5f, 395 => 17f, 78 => 75f, Carbon => 60f, _ => 0f };
    public const float TopeFuego = 900f;
    public static float Dura(int i) =>
    i switch { 0 => 9f, 1 => 13f, _ => 11f };

    public Horno HornoDe(ushort n)
    {
        foreach (var h in Hornos) if (h.Num == n) return h;
        return null;
    }

    public Horno HornoEn(float x, float y, float z)
    {
        foreach (var h in Hornos)
            if ((h.X - x) * (h.X - x) + (h.Y - y) * (h.Y - y) + (h.Z - z) * (h.Z - z) < .5f)
                return h;
        return null;
    }

    public void MudarHorno(Horno h, float x, float y, float z)
    {
        h.X = x;
        h.Y = y;
        h.Z = z;
        Cambio?.Invoke();
    }

    public Horno PonerHorno(float x, float y, float z)
    {
        if (Hornos.Count >= 40)
            return null;
        ushort n = 1;
        while (HornoDe(n) != null)
            n++;
        var h = new Horno { Num = n, X = x, Y = y, Z = z };
        Hornos.Add(h);
        Cambio?.Invoke();
        return h;
    }

    /// <summary>Devuelve lo que tenía adentro.</summary>
    public List<(int Id, int N)> QuitarHorno(Horno h)
    {
        var l = new List<(int, int)>();
        for (int i = 0; i < 3; i++)
        {
            if (h.Crudo[i] > 0)
                l.Add((Crudos[i], h.Crudo[i]));
            if (h.Listo[i] > 0)
                l.Add((Lingotes[i], h.Listo[i]));
        }
        int lena = (int)(h.Fuego / Quema(392));
        if (lena > 0)
            l.Add((392, Math.Min(lena, 10)));
        Hornos.Remove(h);
        Cambio?.Invoke();
        return l;
    }

    public int Meter(Horno h, int id, int n)
    {
        int k = Array.IndexOf(Crudos, id), van = 0;
        if (k >= 0)
        {
            van = Math.Clamp(n, 0, Math.Max(0, TopeCrudo - h.Crudo[k]));
            h.Crudo[k] += (short)van;
        }
        else
        {
            float q = Quema(id);
            if (q <= 0)
                return 0;
            while (van < n && h.Fuego + q <= TopeFuego + 1f)
            {
                h.Fuego += q;
                van++;
            }
        }
        if (van > 0)
            Cambio?.Invoke();
        return van;
    }

    public int Sacar(Horno h, int id, int n)
    {
        var de = h.Listo;
        int k = Array.IndexOf(Lingotes, id);
        if (k < 0)
        {
            de = h.Crudo;
            k = Array.IndexOf(Crudos, id);
        }
        if (k < 0)
            return 0;
        int van = Math.Clamp(n, 0, de[k]);
        de[k] -= (short)van;
        if (van > 0)
            Cambio?.Invoke();
        return van;
    }

    /// <summary>El fuego solo se gasta mientras haya algo que fundir.</summary>
    public void Fundir(float dt)
    {
        foreach (var h in Hornos)
        {
            float r = dt;
            bool c = false;
            int antes = h.Toca;
            while (r > 0)
            {
                int k = h.Toca;
                if (k < 0 || h.Fuego <= 0)
                    break;
                float d = Dura(k), f = Math.Min(Math.Min(r, h.Fuego), (1f - h.Avance) * d);
                h.Fuego -= f;
                h.Avance += f / d;
                r -= f;
                if (h.Avance >= .9999f)
                {
                    h.Avance = 0;
                    h.Crudo[k]--;
                    h.Listo[k]++;
                    c = true;
                }
                if (h.Fuego < .001f)
                    h.Fuego = 0;
                if (f <= 0)
                    break;
            }
            int t = h.Toca;
            if (t != antes && !c)
                h.Avance = 0;
            bool a = t >= 0 && h.Fuego > 0;
            if (a != h.Arde)
            {
                h.Arde = a;
                c = true;
            }
            if (t < 0)
                h.Avance = 0;
            if (c)
                Cambio?.Invoke();
        }
    }

    // ---------- lo que da cada metal ----------
    public static Mejora De(Metal m) =>
        m switch { Metal.Cobre => new(1.12f, 1.06f, 1.35f, 1.35f, 2), Metal.Hierro => new(1.30f, 1.10f, 1.8f, 1.8f, 3), Metal.Oro => new(1.15f, 1.38f, 2.6f, 2.9f, 3), Metal.Diamante => new(1.65f, 1.22f, 3.2f, 2.7f, 4), Metal.Solafita => new(2.0f, 1.32f, 4.5f, 3.6f, 4), _ => new(1f, 1f, 1f, 1f, 0) };
    public static (int Id, int N)[] Cuesta(Metal m) =>
        m switch { Metal.Cobre => new[] { (Cobre, 4) }, Metal.Hierro => new[] { (Hierro, 5), (Carbon, 2) }, Metal.Oro => new[] { (Oro, 5) }, Metal.Diamante => new[] { (Diamante, 3), (Hierro, 2) }, Metal.Solafita => new[] { (Solafita, 8), (Diamante, 2), (Oro, 2) }, _ => Array.Empty<(int, int)>() };

    // ---------- guardar y compartir ----------
    public void Vaciar()
    {
        _vetas.Clear();
        _toques.Clear();
        _tapadas.Clear();
        Hornos.Clear();
        Armas.Clear();
        Dia = 0;
        Semilla = 0;
        Densidad = 1f;
    }

    public void Olvidar() => _vetas.Clear();

    public byte[] Bytes(bool todo)
    {
        var m = new MemoryStream();
        var w = new BinaryWriter(m);
        w.Write((byte)2);
        w.Write(todo);
        w.Write(Semilla);
        w.Write(Densidad);
        w.Write((ushort)_tapadas.Count);
        foreach (int c in _tapadas)
            w.Write((ushort)c);
        var van = _toques.Where(x => x.Value.Count > 0).ToList();
        w.Write((ushort)van.Count);
        foreach (var (q, l) in van)
        {
            w.Write(q);
            w.Write((ushort)l.Count);
            foreach (var (c, t) in l)
            {
                w.Write((ushort)c);
                w.Write((byte)t.Quedan);
                if (todo)
                {
                    w.Write(t.Van);
                    w.Write(t.Dia);
                }
            }
        }
        w.Write((byte)Hornos.Count);
        foreach (var h in Hornos)
        {
            w.Write(h.Num);
            w.Write(h.X);
            w.Write(h.Y);
            w.Write(h.Z);
            w.Write(h.Fuego);
            w.Write(h.Avance);
            w.Write(h.Arde);
            for (int i = 0; i < 3; i++)
            {
                w.Write((byte)h.Crudo[i]);
                w.Write((byte)h.Listo[i]);
            }
        }
        if (todo)
        {
            w.Write(Dia);
            return m.ToArray();
        }
        w.Write((byte)Math.Min(255, Armas.Count));
        foreach (var (q, l) in Armas.Take(255))
        {
            w.Write(q);
            Escribir(w, l);
        }
        return m.ToArray();
    }

    public static void Escribir(BinaryWriter w, Dictionary<int, byte> l)
    {
        w.Write((byte)Math.Min(255, l.Count));
        foreach (var (i, g) in l.Take(255))
        {
            w.Write((ushort)i);
            w.Write(g);
        }
    }

    public static Dictionary<int, byte> LeerArmas(BinaryReader r)
    {
        var l = new Dictionary<int, byte>();
        for (int n = r.ReadByte(); n > 0; n--)
        {
            int i = r.ReadUInt16();
            byte g = r.ReadByte();
            if (g is > 0 and <= (byte)Metal.Solafita)
                l[i] = g;
        }
        return l;
    }

    public bool Leer(byte[] b)
    {
        var r = new BinaryReader(new MemoryStream(b));
        int ver = r.ReadByte();
        if (ver is not (1 or 2))
            return false;
        bool todo = r.ReadBoolean();
        int s = r.ReadInt32();
        float d = r.ReadSingle();
        var toq = new Dictionary<ulong, SortedDictionary<int, Toque>>();
        var tap = new List<int>();
        // lo guardado hasta la 0.6 no decía quién picó cada veta: esas vuelven completas para todos
        if (ver == 1)
            for (int n = r.ReadUInt16(); n > 0; n--)
            {
                int c = r.ReadUInt16();
                if (r.ReadByte() == 255)
                    tap.Add(c);
                if (todo)
                {
                    r.ReadSingle();
                    r.ReadInt32();
                }
            }
        else
        {
            for (int n = r.ReadUInt16(); n > 0; n--)
                tap.Add(r.ReadUInt16());
            for (int k = r.ReadUInt16(); k > 0; k--)
            {
                ulong q = r.ReadUInt64();
                var l = toq[q] = new();
                for (int n = r.ReadUInt16(); n > 0; n--)
                {
                    int c = r.ReadUInt16();
                    var t = new Toque { Quedan = r.ReadByte() };
                    if (todo)
                    {
                        t.Van = r.ReadSingle();
                        t.Dia = r.ReadInt32();
                    }
                    l[c] = t;
                }
            }
        }
        var ho = new List<Horno>();
        for (int n = r.ReadByte(); n > 0; n--)
        {
            var h = new Horno { Num = r.ReadUInt16(), X = r.ReadSingle(), Y = r.ReadSingle(), Z = r.ReadSingle(), Fuego = r.ReadSingle(), Avance = r.ReadSingle(), Arde = r.ReadBoolean() };
            for (int i = 0; i < 3; i++)
            {
                h.Crudo[i] = r.ReadByte();
                h.Listo[i] = r.ReadByte();
            }
            ho.Add(h);
        }
        var ar = new Dictionary<ulong, Dictionary<int, byte>>();
        int dia = Dia;
        if (todo)
            dia = r.ReadInt32();
        else
            for (int n = r.ReadByte(); n > 0; n--)
            {
                ulong q = r.ReadUInt64();
                ar[q] = LeerArmas(r);
            }
        if (s != Semilla || d != Densidad)
            _vetas.Clear();
        Semilla = s;
        Densidad = d;
        Dia = dia;
        _toques.Clear();
        foreach (var (q, l) in toq) _toques[q] = l;
        _tapadas.Clear();
        foreach (int c in tap)
            _tapadas.Add(c);
        Repasar();
        foreach (var h in ho)
        {
            var ya = HornoDe(h.Num);
            if (ya != null)
            {
                ya.X = h.X;
                ya.Y = h.Y;
                ya.Z = h.Z;
                ya.Fuego = h.Fuego;
                ya.Avance = h.Avance;
                ya.Arde = h.Arde;
                Array.Copy(h.Crudo, ya.Crudo, 3);
                Array.Copy(h.Listo, ya.Listo, 3);
            }
            else
                Hornos.Add(h);
        }
        Hornos.RemoveAll(h => !ho.Exists(x => x.Num == h.Num));
        if (!todo)
        {
            Armas.Clear();
            foreach (var (q, l) in ar) Armas[q] = l;
        }
        return true;
    }
}
