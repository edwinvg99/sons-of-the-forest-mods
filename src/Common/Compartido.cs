// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// Lo que comparten los jugadores, sin nada del juego para poder probarlo con una conexión malísima.
// El anfitrión manda: tiene un estado (un bloque de datos) que todos terminan viendo igual, contesta pedidos una sola vez y cuenta sucesos que no se pierden.
using System;
using System.Collections.Generic;
using System.IO;
namespace Comun;

internal static class Sobre
{
    internal const byte Hola = 1, Trozo = 2, Acuse = 3, Pedido = 4, Contesta = 5, Suceso = 6, Visto = 7, Rapido = 8;
    internal const int PorTrozo = 440;

    internal static byte[] Armar(byte version, byte tipo, Action<BinaryWriter> f)
    {
        var m = new MemoryStream();
        var w = new BinaryWriter(m);
        w.Write(version);
        w.Write(tipo);
        f?.Invoke(w);
        return m.ToArray();
    }

    internal static bool Despues(ushort a, ushort b) => (short)(a - b) > 0;
}

/// <summary>El lado de quien aloja.</summary>
internal sealed class Mando
{
    private sealed class Con
    {
        internal uint Id;
        internal int Tiene = -1;
        internal double ProxEstado;
        internal readonly Dictionary<ushort, byte[]> Hechos = new();
        internal readonly Queue<ushort> Orden = new();
        internal int Sesion;
        internal readonly SortedDictionary<int, (byte[] B, double Prox)> Falta = new();
        internal int Cuenta;
    }

    private readonly byte _v;
    private readonly Action<uint, byte[]> _manda;
    private readonly Dictionary<uint, Con> _con = new();
    private byte[] _estado = Array.Empty<byte>();
    private ushort _rev;
    /// <summary>Quién lo pide y qué. Devuelve lo que se le contesta; null es que no se pudo.</summary>
    internal Func<uint, byte[], byte[]> AlPedir;
    internal Action<uint> AlLlegar;
    internal readonly HashSet<uint> OtraVersion = new();
    internal int Invitados =>
        _con.Count;
    internal IEnumerable<uint> Conocidos =>
    _con.Keys;
    internal bool Conoce(uint c) =>
    _con.ContainsKey(c);

    internal Mando(byte version, Action<uint, byte[]> manda)
    {
        _v = version;
        _manda = manda;
    }

    /// <summary>El estado cambió. Quien vaya atrasado recibe solo el último.</summary>
    internal void Publicar(byte[] b)
    {
        _estado = b;
        _rev++;
        foreach (var c in _con.Values) c.ProxEstado = 0;
    }

    internal int Pendientes(uint c) => _con.TryGetValue(c, out var x) ? x.Falta.Count : 0;

    internal void SeFue(uint c)
    {
        _con.Remove(c);
        OtraVersion.Remove(c);
    }

    internal void Contar(byte[] b)
    {
        foreach (var c in _con.Values)
            ContarA(c, b);
    }

    internal void ContarA(uint id, byte[] b)
    {
        if (_con.TryGetValue(id, out var c))
            ContarA(c, b);
    }

    private static void ContarA(Con c, byte[] b)
    {
        if (c.Falta.Count > 200) return;
        c.Falta[c.Cuenta++] = (b, 0);
    }

    /// <summary>Se manda una vez y ya: posiciones y adornos.</summary>
    internal void Rapido(byte[] b)
    {
        if (_con.Count == 0)
            return;
        var x = Sobre.Armar(_v, Sobre.Rapido, w => w.Write(b));
        foreach (var c in _con.Values)
            _manda(c.Id, x);
    }

    internal void Llego(uint id, byte[] b, double t)
    {
        if (b.Length < 2)
            return;
        if (b[0] != _v)
        {
            OtraVersion.Add(id);
            _manda(id, Sobre.Armar(_v, Sobre.Hola, null));
            return;
        }
        var r = new BinaryReader(new MemoryStream(b, 2, b.Length - 2));
        _con.TryGetValue(id, out var c);
        switch (b[1])
        {
            case Sobre.Hola:
                OtraVersion.Remove(id);
                {
                    int s = r.ReadInt32();
                    if (c == null || c.Sesion != s)
                    {
                        _con[id] = new Con { Id = id, Sesion = s };
                        AlLlegar?.Invoke(id);
                    }
                    break;
                }
            case Sobre.Acuse:
                if (c != null && r.ReadUInt16() == _rev) c.Tiene = _rev;
                break;
            case Sobre.Visto: c?.Falta.Remove(r.ReadInt32()); break;
            case Sobre.Pedido:
                {
                    if (c == null)
                        return;
                    ushort n = r.ReadUInt16();
                    if (!c.Hechos.TryGetValue(n, out var ya))
                    {
                        byte[] re = null;
                        try
                        {
                            re = AlPedir?.Invoke(id, r.ReadBytes(b.Length));
                        }
                        catch (EndOfStreamException) { }
                        ya = Sobre.Armar(_v, Sobre.Contesta, w =>
                        {
                            w.Write(n);
                            w.Write(re != null);
                            if (re != null)
                                w.Write(re);
                        });
                        c.Hechos[n] = ya;
                        c.Orden.Enqueue(n);
                        if (c.Orden.Count > 128)
                            c.Hechos.Remove(c.Orden.Dequeue());
                    }
                    _manda(id, ya);
                    break;
                }
        }
    }

    internal void Paso(double t)
    {
        foreach (var c in _con.Values)
        {
            if (c.Tiene != _rev && t >= c.ProxEstado)
            {
                c.ProxEstado = t + 1.2;
                int n = Math.Max(1, (_estado.Length + Sobre.PorTrozo - 1) / Sobre.PorTrozo);
                var e = _estado;
                ushort rev = _rev;
                for (int i = 0; i < n; i++)
                {
                    int k = i;
                    _manda(c.Id, Sobre.Armar(_v, Sobre.Trozo, w =>
                    {
                        w.Write(rev);
                        w.Write((byte)k);
                        w.Write((byte)n);
                        w.Write(e, k * Sobre.PorTrozo, Math.Min(Sobre.PorTrozo, e.Length - k * Sobre.PorTrozo));
                    }));
                }
            }
            if (c.Falta.Count == 0)
                continue;
            int van = 0;
            List<int> toca = null;
            foreach (var f in c.Falta)
            {
                if (van++ >= 8)
                    break;
                if (t >= f.Value.Prox)
                    (toca ??= new()).Add(f.Key);
            }
            if (toca != null)
                foreach (int s in toca)
                {
                    var x = c.Falta[s].B;
                    c.Falta[s] = (x, t + .8);
                    _manda(c.Id, Sobre.Armar(_v, Sobre.Suceso, w =>
                    {
                        w.Write(s);
                        w.Write(x);
                    }));
                }
        }
    }
}

/// <summary>El lado de quien entra a la partida de otro.</summary>
internal sealed class Eco
{
    private sealed class Espera
    {
        internal ushort N;
        internal byte[] B;
        internal double Prox, Muere;
        internal Action<byte[]> Fin;
    }

    private readonly byte _v;
    private readonly Action<byte[]> _manda;
    private readonly int _sesion = Guid.NewGuid().GetHashCode();
    private double _proxHola;
    private int _rev = -1;
    private ushort _arma;
    private byte[][] _trozos;
    private ushort _n;
    private readonly List<Espera> _es = new();
    private readonly HashSet<int> _vistos = new();
    private int _sigue;
    private readonly SortedDictionary<int, byte[]> _guardo = new();
    /// <summary>Llegó el estado completo.</summary>
    internal Action<byte[]> AlCambiar, AlSuceder, AlRapido;
    internal bool OtraVersion { get; private set; }
    internal bool Conectado =>
    _rev >= 0;

    internal Eco(byte version, Action<byte[]> manda)
    {
        _v = version;
        _manda = manda;
    }

    /// <summary>Se llama una sola vez al final: con la respuesta, o con null si no se pudo o nadie contestó.</summary>
    internal void Pedir(byte[] b, double t, Action<byte[]> fin)
    {
        ushort n = ++_n;
        var x = Sobre.Armar(_v, Sobre.Pedido, w =>
        {
            w.Write(n);
            w.Write(b);
        });
        _es.Add(new Espera { N = n, B = x, Prox = t + .7, Muere = t + 12, Fin = fin });
        _manda(x);
    }

    internal void Llego(byte[] b)
    {
        if (b.Length < 2)
            return;
        if (b[0] != _v)
        {
            OtraVersion = true;
            return;
        }
        OtraVersion = false;
        var r = new BinaryReader(new MemoryStream(b, 2, b.Length - 2));
        switch (b[1])
        {
            case Sobre.Trozo:
                {
                    ushort rev = r.ReadUInt16();
                    int i = r.ReadByte(), n = r.ReadByte();
                    if (_rev >= 0 && rev == (ushort)_rev)
                    {
                        Acusar(rev);
                        return;
                    }
                    if (_rev >= 0 && !Sobre.Despues(rev, (ushort)_rev))
                        return;
                    if (_trozos == null || _arma != rev || _trozos.Length != n)
                    {
                        if (_trozos != null && _arma != rev && !Sobre.Despues(rev, _arma))
                            return;
                        _arma = rev;
                        _trozos = new byte[n][];
                    }
                    if (i >= n)
                        return;
                    _trozos[i] = r.ReadBytes(Sobre.PorTrozo);
                    foreach (var x in _trozos)
                        if (x == null)
                            return;
                    var m = new MemoryStream();
                    foreach (var x in _trozos)
                        m.Write(x, 0, x.Length);
                    _trozos = null;
                    _rev = rev;
                    Acusar(rev);
                    AlCambiar?.Invoke(m.ToArray());
                    return;
                }
            case Sobre.Contesta:
                {
                    ushort n = r.ReadUInt16();
                    bool ok = r.ReadBoolean();
                    int k = _es.FindIndex(e => e.N == n);
                    if (k < 0)
                        return;
                    var e = _es[k];
                    _es.RemoveAt(k);
                    e.Fin?.Invoke(ok ? r.ReadBytes(b.Length) : null);
                    return;
                }
            case Sobre.Suceso:
                {
                    int s = r.ReadInt32();
                    _manda(Sobre.Armar(_v, Sobre.Visto, w => w.Write(s)));
                    if (s < _sigue || _guardo.ContainsKey(s))
                        return;
                    _guardo[s] = r.ReadBytes(b.Length);
                    while (_guardo.Remove(_sigue, out var x))
                    {
                        _sigue++;
                        AlSuceder?.Invoke(x);
                    }
                    return;
                }   // en orden y una sola vez
            case Sobre.Rapido: AlRapido?.Invoke(r.ReadBytes(b.Length)); return;
        }
    }

    private void Acusar(ushort rev) => _manda(Sobre.Armar(_v, Sobre.Acuse, w => w.Write(rev)));

    internal void Paso(double t)
    {
        if (_rev < 0 && t >= _proxHola)
        {
            _proxHola = t + 3;
            _manda(Sobre.Armar(_v, Sobre.Hola, w => w.Write(_sesion)));
        }
        for (int i = _es.Count - 1; i >= 0; i--)
        {
            var e = _es[i];
            if (t >= e.Muere)
            {
                _es.RemoveAt(i);
                e.Fin?.Invoke(null);
            }
            else if (t >= e.Prox)
            {
                e.Prox = t + .7;
                _manda(e.B);
            }
        }
    }
}
