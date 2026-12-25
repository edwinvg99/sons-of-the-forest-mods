// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// Las reglas del huerto entre jugadores, sin nada del juego para poder probarlas con una red malísima fuera de él.
// El anfitrión decide todo. Cada pedido lleva un número: si se repite, se contesta lo mismo y no se hace dos veces. Lo que se pierde se corrige con un repaso lento.
using System;
using System.Collections.Generic;
using System.IO;
namespace Agricultura;

/// <summary>Lo que se le puede pedir al anfitrión. Poner solo lo usa él, cuando alguien termina de construir un aparato.</summary>
public enum Que : byte { Labrar = 1, Sembrar, Regar, Cosechar, Quitar, Limpiar, Abonar, Tratar, Desyerbar, Echar, Sacar, Tomar, Verter, Poner, Ajustar, Meter, Retirar }
/// <summary>Lo que contestó el anfitrión. Bien: se hizo. Si no, el motivo: 1 ya no se puede (otro se adelantó), 2 no cabe. Frutos es también cuánto se sacó de un aparato.</summary>
public struct Respuesta
{
    public ushort Pedido;
    public bool Bien;
    public byte Motivo, Cultivo, Frutos, Semillas;
    public ushort Num, Genes;
}

internal static class Mensaje
{
    internal const byte Version = 5, Hola = 1, Pedido = 2, Estado = 3, Contesta = 4, Borrar = 5, Cuentas = 6, Kelvin = 7;
    internal const int PorPaquete = 13, Cabeza = 16, Tope = Cabeza + PorPaquete * (Motor.Largo + 2);

    internal static byte[] Armar(byte tipo, Action<BinaryWriter> f)
    {
        var m = new MemoryStream();
        var w = new BinaryWriter(m);
        w.Write(Version);
        w.Write(tipo);
        f(w);
        return m.ToArray();
    }

    /// <summary>Cuántas parcelas de la lista, desde la i, caben en un paquete: los silos y los semilleros ocupan más.</summary>
    internal static int Caben(List<Parcela> l, int i)
    {
        int n = 0, b = Cabeza;
        while (i + n < l.Count && n < PorPaquete)
        {
            b += 2 + Motor.Ocupa(l[i + n]);
            if (b > Tope && n > 0)
                break;
            n++;
        }
        return n;
    }

    /// <summary>Un cultivo y su variedad en un solo número.</summary>
    internal static ushort Junta(byte cultivo, ushort genes) => (ushort)(cultivo << 12 | genes & 0xFFF);
    /// <summary>¿a viene después de b? Cuenta en círculo.</summary>
    internal static bool Despues(ushort a, ushort b) => (short)(a - b) > 0;
}

public sealed class Anfitrion
{
    private sealed class Con
    {
        internal uint Id;
        internal readonly Queue<byte[]> Cola = new();
        internal readonly Dictionary<ushort, Respuesta> Hechos = new();
        internal readonly Queue<ushort> Orden = new();
        internal ushort Repaso;
        internal double ProxRepaso;
        internal double ProxHola;
        internal int Vueltas, Cuentas = -1;
        internal double ProxCuentas;
    }

    private readonly Motor _m;
    private readonly Func<double> _hora;
    private readonly Func<Clima> _clima;
    private readonly Action<uint, byte[]> _manda;
    private readonly Random _azar;
    private readonly Dictionary<uint, Con> _con = new();
    private readonly HashSet<ushort> _cambios = new();
    private readonly List<ushort> _borradas = new();
    private readonly Dictionary<ushort, double> _eco = new();
    private readonly List<ushort> _tocan = new();
    private ushort _sec;
    private double _proxEnvio;
    /// <summary>Se avisa al juego cuando un invitado cambió algo: la parcela, y si es nueva o se quitó.</summary>
    public Action<Parcela, Que> AlCambiar; /// <summary>Quienes saludaron con otra versión del mod.</summary>
    public readonly HashSet<uint> OtraVersion = new();
    public int Invitados => _con.Count;
    /// <summary>Cada cuántos segundos se le repasa a cada invitado un grupo de parcelas.</summary>
    public double CadaRepaso = 4;

    public Anfitrion(Motor m, Func<double> hora, Func<Clima> clima, Action<uint, byte[]> manda, Random azar)
    {
        _m = m;
        _hora = hora;
        _clima = clima;
        _manda = manda;
        _azar = azar;
    }

    public void SeFue(uint con)
    {
        _con.Remove(con);
        OtraVersion.Remove(con);
    }

    public bool Conoce(uint con) =>
    _con.ContainsKey(con);
    public IEnumerable<uint> Conocidos =>
    _con.Keys;

    /// <summary>Hace lo pedido, venga del anfitrión o de un invitado.</summary>
    public Respuesta Hacer(Que q, ushort num, byte dato, Parcela nueva, ushort extra = 0)
    {
        var r = new Respuesta { Motivo = 1 };
        double h = _hora();
        var p = _m.PorNum(num);
        if (p != null)
        {
            _m.Crecer(p, h, _clima());
            r.Num = num;
            r.Cultivo = p.Cultivo;
        }
        switch (q)
        {
            case Que.Labrar:
                if (p != null)
                {
                    if (p.Lista) return r;
                    p.Labrado++;
                    break;
                }
                if (nueva == null || num != 0 || nueva.Tipo != 0)
                    return r;
                if (_m.Parcelas.Count >= Motor.Tope
                || _m.DeOtraVersion
                || _m.Choca(nueva.X, nueva.Z, nueva.Y, nueva.Giro))
                {
                    r.Motivo = 2;
                    return r;
                }
                p = new Parcela { X = nueva.X, Y = nueva.Y, Z = nueva.Z, Giro = nueva.Giro, Nx = nueva.Nx, Nz = nueva.Nz, Labrado = 1, Revisada = h };
                Motor.Virgen(p);
                _m.Agregar(p);
                r.Num = p.Num;
                break;
            case Que.Poner:
                if (nueva == null || nueva.Tipo == 0 || _m.Parcelas.Count >= Motor.Tope || _m.DeOtraVersion)
                    return r;
                p = _m.AparatoEn(nueva.Tipo, nueva.X, nueva.Y, nueva.Z);
                if (p == null)
                {
                    p = new Parcela { Tipo = nueva.Tipo, X = nueva.X, Y = nueva.Y, Z = nueva.Z, Giro = nueva.Giro, Labrado = Motor.Golpes, Agua = 0, Nutri = 0, Materia = 0, Revisada = h, Repite = (byte)(nueva.Tipo == Clase.Control ? 1 : 0) };
                    _m.Agregar(p);
                }
                r.Num = p.Num;
                break;
            case Que.Sembrar:
                if (p == null || !_m.Sembrar(p, dato, h, extra)) return r;
                r.Cultivo = dato;
                break;
            case Que.Regar:
                if (p == null || !_m.Regar(p)) return r;
                break;
            case Que.Cosechar:
                {
                    if (p == null || !p.Madura)
                        return r;
                    var (f, s, g) = _m.Cosechar(p, _azar);
                    r.Frutos = (byte)f;
                    r.Semillas = (byte)s;
                    r.Genes = g;
                    _m.Libro.Anotar(r.Cultivo, f, h, false);
                    break;
                }
            case Que.Limpiar:
                if (p == null || !p.Muerta) return r;
                _m.Limpiar(p);
                break;
            case Que.Abonar:
                if (p == null || !_m.Abonar(p, (Abono)dato)) return r;
                break;
            case Que.Tratar:
                if (p == null || !_m.Tratar(p, (Plaga)dato)) return r;
                break;
            case Que.Desyerbar:
                if (p == null || !_m.Desyerbar(p)) return r;
                break;
            case Que.Echar:
                if (p == null || p.Tipo != Clase.Compostera)
                    return r;
                if (!_m.Echar(p, dato))
                {
                    r.Motivo = 2;
                    return r;
                }
                break;
            case Que.Sacar:
                if (p == null || (r.Frutos = (byte)_m.Sacar(p)) == 0) return r;
                break;
            case Que.Tomar:
                if (p == null || (r.Frutos = (byte)_m.Tomar(p, dato)) == 0) return r;
                break;
            case Que.Verter:
                if (p == null || (r.Frutos = (byte)_m.Verter(p, dato)) == 0) return r;
                break;
            case Que.Ajustar:
                if (p == null
                || dato >= (p.Tipo == Clase.Control ? Motor.Umbrales.Length : p.Tipo == Clase.Cosechadora ? 2 : 0))
                    return r;
                p.Repite = dato;
                break;
            case Que.Meter:
            case Que.Retirar:
                {
                    if (p == null || !p.Almacena)
                        return r;
                    byte cu = (byte)(extra >> 12);
                    ushort g = Genes.Limpios((ushort)(extra & 0xFFF));
                    r.Cultivo = cu;
                    r.Genes = g;
                    r.Frutos = (byte)(q == Que.Meter ? _m.Meter(p, cu, dato, g) : _m.Retirar(p, cu, dato, g));
                    if (r.Frutos == 0)
                    {
                        if (q == Que.Meter)
                            r.Motivo = 2;
                        return r;
                    }
                    break;
                }
            case Que.Quitar:
                if (p == null)
                    return r;
                _m.Quitar(p);
                r.Bien = true;
                r.Motivo = 0;
                Borrada(num);
                AlCambiar?.Invoke(p, q);
                return r;
            default: return r;
        }
        r.Bien = true;
        r.Motivo = 0;
        _cambios.Add(p.Num);
        AlCambiar?.Invoke(p, q);
        return r;
    }

    /// <summary>Para los cambios que hace el propio huerto, como un aspersor que riega.</summary>
    public void Cambio(Parcela p) => _cambios.Add(p.Num);

    /// <summary>Lo que hace Kelvin se le cuenta a todos: es un adorno, y si se pierde no pasa nada. El resumen se manda dos veces.</summary>
    public void Contar(byte que, ushort num, params byte[] datos)
    {
        if (_con.Count == 0)
            return;
        _sec++;
        var b = Mensaje.Armar(Mensaje.Kelvin, w =>
        {
            w.Write(_sec);
            w.Write(que);
            w.Write(num);
            w.Write((byte)datos.Length);
            w.Write(datos);
        });
        foreach (var c in _con.Values)
        {
            _manda(c.Id, b);
            if (num == 0)
                _manda(c.Id, b);
        }
    }

    private void Borrada(ushort num)
    {
        _cambios.Remove(num);
        _borradas.Add(num);
    }

    public void Llego(uint con, byte[] b, double t)
    {
        var r = new BinaryReader(new MemoryStream(b));
        if (b.Length < 2)
            return;
        if (r.ReadByte() != Mensaje.Version)
        {
            if (OtraVersion.Add(con) || b[1] == Mensaje.Hola)
                _manda(con, Mensaje.Armar(Mensaje.Hola, w => { }));
            return;
        }
        byte tipo = r.ReadByte();
        _con.TryGetValue(con, out var c);
        if (tipo == Mensaje.Hola)
        {
            OtraVersion.Remove(con);
            if (c == null)
                _con[con] = c = new Con { Id = con, ProxRepaso = t + CadaRepaso };
            else if (t < c.ProxHola)
                return;
            c.ProxHola = t + 5;
            c.Cola.Clear();
            c.Vueltas = 0;
            Todo(c);
            return;
        }
        if (c == null || tipo != Mensaje.Pedido)
            return;
        ushort pedido = r.ReadUInt16();
        if (c.Hechos.TryGetValue(pedido, out var ya))
        {
            _manda(con, Contestar(ya));
            return;
        }
        var q = (Que)r.ReadByte();
        ushort num = r.ReadUInt16();
        byte dato = r.ReadByte();
        ushort extra = r.ReadUInt16();
        var nueva = r.ReadByte() == 1 ? Motor.Leer(r, Motor.Version) : null;
        if (q == Que.Poner
        || q == Que.Labrar && num == 0 && nueva == null
        || q == Que.Quitar && _m.PorNum(num) is { Tipo: not Clase.Bancal })
            return;
        var s = Hacer(q, num, dato, nueva, extra);
        s.Pedido = pedido;
        if (!s.Bien && num != 0)
        {
            if (_m.PorNum(num) != null)
                _cambios.Add(num);
            else
                _borradas.Add(num);
        }    // veía algo viejo: que lo vea como está
        c.Hechos[pedido] = s;
        c.Orden.Enqueue(pedido);
        if (c.Orden.Count > 96)
            c.Hechos.Remove(c.Orden.Dequeue());
        _manda(con, Contestar(s));
    }

    private static byte[] Contestar(Respuesta s) =>
        Mensaje.Armar(Mensaje.Contesta, w =>
        {
            w.Write(s.Pedido);
            w.Write(s.Bien);
            w.Write(s.Motivo);
            w.Write(s.Cultivo);
            w.Write(s.Frutos);
            w.Write(s.Semillas);
            w.Write(s.Num);
            w.Write(s.Genes);
        });

    private List<Parcela> Ordenadas()
    {
        var l = new List<Parcela>(_m.Parcelas);
        l.Sort((a, b) => a.Num.CompareTo(b.Num));
        return l;
    }

    private void Todo(Con c)
    {
        var l = Ordenadas();
        ushort desde = 1;
        int i = 0;
        do
        {
            int n = Mensaje.Caben(l, i);
            bool fin = i + n >= l.Count;
            ushort hasta = fin ? ushort.MaxValue : l[i + n - 1].Num;
            c.Cola.Enqueue(Grupo(l, i, n, desde, hasta));
            desde = (ushort)(hasta + 1);
            i += n;
        } while (i < l.Count);
        c.Repaso = 0;
        c.Cuentas = -1;
        c.ProxCuentas = 0;
    }

    /// <summary>Un grupo de parcelas. Si trae un rango, el invitado quita las que tenga en ese rango y no vengan. El orden se numera al salir.</summary>
    private byte[] Grupo(List<Parcela> l, int i, int n, ushort desde, ushort hasta)
    {
        double h = _hora();
        var k = _clima();
        return Mensaje.Armar(Mensaje.Estado, w =>
        {
            w.Write((ushort)++_sec);
            w.Write((float)_m.Ritmo);
            w.Write((byte)((_m.ConSed ? 1 : 0) | (_m.ConSuelo ? 2 : 0) | (_m.ConPlagas ? 4 : 0) | (_m.ConDeposito ? 8 : 0)));
            w.Write(desde);
            w.Write(hasta);
            w.Write((byte)n);
            for (int j = i; j < i + n; j++)
            {
                _m.Crecer(l[j], h, k);
                w.Write(l[j].Num);
                Motor.Escribir(w, l[j]);
            }
        });
    }

    /// <summary>Unas 10 veces por segundo: reparte lo que cambió, de a poco.</summary>
    public void Paso(double t)
    {
        if (_con.Count == 0)
        {
            _cambios.Clear();
            _borradas.Clear();
            _eco.Clear();
            return;
        }
        if (t < _proxEnvio)
            return;
        _proxEnvio = t + .1;
        if (_borradas.Count > 0)
        {
            var b = Mensaje.Armar(Mensaje.Borrar, w =>
            {
                w.Write((ushort)++_sec);
                int n = Math.Min(100, _borradas.Count);
                w.Write((byte)n);
                for (int i = 0; i < n; i++)
                    w.Write(_borradas[i]);
            });
            _borradas.RemoveRange(0, Math.Min(100, _borradas.Count));
            foreach (var c in _con.Values)
                _manda(c.Id, b);
        }
        if (_cambios.Count > 0)
        {
            var l = new List<Parcela>();
            foreach (var n in _cambios)
            {
                var p = _m.PorNum(n);
                if (p != null)
                    l.Add(p);
                if (l.Count == Mensaje.PorPaquete)
                    break;
            }
            int van = Mensaje.Caben(l, 0);
            if (van < l.Count)
                l.RemoveRange(van, l.Count - van);
            foreach (var p in l)
            {
                _cambios.Remove(p.Num);
                _eco[p.Num] = t + 1;
            }
            if (l.Count == 0)
                _cambios.Clear();
            else
            {
                var b = Grupo(l, 0, l.Count, 0, 0);
                foreach (var c in _con.Values)
                    _manda(c.Id, b);
            }
        }
        else if (_eco.Count > 0)     // cada cambio se dice dos veces, por si el primer aviso se perdió
        {
            _tocan.Clear();
            foreach (var e in _eco)
                if (t >= e.Value && _tocan.Count < Mensaje.PorPaquete)
                    _tocan.Add(e.Key);
            if (_tocan.Count > 0)
            {
                var l = new List<Parcela>();
                foreach (var n in _tocan)
                {
                    var p = _m.PorNum(n);
                    if (p != null)
                        l.Add(p);
                    else
                        _eco.Remove(n);
                }
                int van = Mensaje.Caben(l, 0);
                if (van < l.Count)
                    l.RemoveRange(van, l.Count - van);
                foreach (var p in l)
                    _eco.Remove(p.Num);
                if (l.Count > 0)
                {
                    var b = Grupo(l, 0, l.Count, 0, 0);
                    foreach (var c in _con.Values)
                        _manda(c.Id, b);
                }
            }
        }
        foreach (var c in _con.Values)
        {
            if (c.Cola.Count > 0)
            {
                _manda(c.Id, c.Cola.Dequeue());
                c.ProxRepaso = t + 1;
                continue;
            }
            if (t >= c.ProxCuentas && (c.Cuentas != _m.Libro.Cambios || t >= c.ProxCuentas + 30))
            {
                c.Cuentas = _m.Libro.Cambios;
                c.ProxCuentas = t + 3;
                _m.Libro.Hoy(_hora());
                _manda(c.Id, Mensaje.Armar(Mensaje.Cuentas, w =>
                {
                    w.Write((ushort)++_sec);
                    _m.Libro.Escribir(w);
                }));
            }     // y cada medio minuto otra vez, por si se perdió
            if (t < c.ProxRepaso)
                continue;
            c.ProxRepaso = t + (c.Vueltas < 3 ? Math.Min(.4, CadaRepaso) : CadaRepaso);    // recién llegado: tres repasos seguidos, por si algo se perdió
            var l = Ordenadas();
            int i = l.FindIndex(p => p.Num > c.Repaso);
            if (i < 0)
                i = l.Count;
            int n = Mensaje.Caben(l, i);
            bool fin = i + n >= l.Count;
            ushort hasta = fin ? ushort.MaxValue : l[i + n - 1].Num;
            _manda(c.Id, Grupo(l, i, n, (ushort)(c.Repaso + 1), hasta));
            c.Repaso = fin ? (ushort)0 : hasta;
            if (fin && c.Vueltas < 3)
                c.Vueltas++;
        }
    }
}

public sealed class Invitado
{
    private sealed class Pend
    {
        internal ushort Id;
        internal byte[] B;
        internal double Prox;
        internal int Veces;
        internal Action<Respuesta?> Fin;
    }

    private readonly Motor _m;
    private readonly Func<double> _hora;
    private readonly Func<Clima> _clima;
    private readonly Action<byte[]> _manda;
    private readonly Dictionary<ushort, Pend> _pend = new();
    private readonly Dictionary<ushort, ushort> _visto = new();
    private ushort _pedido;
    private ushort? _cuentas;
    private double _proxHola;
    private int _holas;
    private readonly List<Pend> _lista = new();
    /// <summary>El anfitrión contestó: tiene el mod.</summary>
    public bool Conectado { get; private set; }
    /// <summary>El anfitrión lo tiene, pero en otra versión: no se entienden.</summary>
    public bool OtraVersion { get; private set; }
    /// <summary>Avisa al juego: llegó una parcela nueva o cambió; o se quitó.</summary>
    public Action<byte, Parcela, byte[]> AlContar;
    private int _contado = -1;
    public Action<Parcela> AlLlegar, AlQuitar;
    public int Esperando => _pend.Count;

    public Invitado(Motor m, Func<double> hora, Func<Clima> clima, Action<byte[]> manda, Random azar)
    {
        _m = m;
        _hora = hora;
        _clima = clima;
        _manda = manda;
        _pedido = (ushort)azar.Next(65536);
    }

    /// <summary>"alFin" se llama una sola vez: con la respuesta, o con null si el anfitrión nunca contestó.</summary>
    public void Pedir(Que q, ushort num, byte dato, Parcela nueva, double t, Action<Respuesta?> alFin, ushort extra = 0)
    {
        do _pedido++; while (_pend.ContainsKey(_pedido));
        ushort id = _pedido;
        var b = Mensaje.Armar(Mensaje.Pedido, w =>
        {
            w.Write(id);
            w.Write((byte)q);
            w.Write(num);
            w.Write(dato);
            w.Write(extra);
            w.Write((byte)(nueva == null ? 0 : 1));
            if (nueva != null)
                Motor.Escribir(w, nueva);
        });
        _pend[id] = new Pend { Id = id, B = b, Prox = t + .8, Veces = 1, Fin = alFin };
        _manda(b);
    }

    public void Paso(double t)
    {
        if (!Conectado)
        {
            if (t >= _proxHola)
            {
                _proxHola = t + (_holas++ < 10 ? 3 : 30);
                _manda(Mensaje.Armar(Mensaje.Hola, w => { }));
            }
        }
        if (_pend.Count == 0)
            return;
        _lista.Clear();
        _lista.AddRange(_pend.Values);
        foreach (var p in _lista)
        {
            if (t < p.Prox)
                continue;
            if (p.Veces >= 20)
            {
                _pend.Remove(p.Id);
                p.Fin?.Invoke(null);
                continue;
            }
            p.Veces++;
            p.Prox = t + .8 + .2 * p.Veces;
            _manda(p.B);
        }
    }

    public void Llego(byte[] b)
    {
        var r = new BinaryReader(new MemoryStream(b));
        if (b.Length < 2)
            return;
        if (r.ReadByte() != Mensaje.Version)
        {
            if (!Conectado)
                OtraVersion = true;
            return;
        }
        byte tipo = r.ReadByte();
        switch (tipo)
        {
            case Mensaje.Contesta:
                {
                    var s = new Respuesta { Pedido = r.ReadUInt16(), Bien = r.ReadBoolean(), Motivo = r.ReadByte(), Cultivo = r.ReadByte(), Frutos = r.ReadByte(), Semillas = r.ReadByte(), Num = r.ReadUInt16(), Genes = r.ReadUInt16() };
                    if (_pend.Remove(s.Pedido, out var p))
                        p.Fin?.Invoke(s);
                    return;
                }
            case Mensaje.Cuentas:
                {
                    ushort sec = r.ReadUInt16();
                    if (b.Length < 4 + Libro.Largo || _cuentas is { } ya && !Mensaje.Despues(sec, ya))
                        return;
                    _cuentas = sec;
                    _m.Libro.Leer(r);
                    return;
                }
            case Mensaje.Kelvin:
                {
                    ushort sec = r.ReadUInt16();
                    byte que = r.ReadByte();
                    ushort num = r.ReadUInt16();
                    var d = r.ReadBytes(r.ReadByte());
                    if (sec == _contado)
                        return;
                    _contado = sec;
                    AlContar?.Invoke(que, _m.PorNum(num), d);
                    return;
                }
            case Mensaje.Borrar:
                {
                    ushort sec = r.ReadUInt16();
                    for (int n = r.ReadByte(); n > 0; n--)
                    {
                        ushort num = r.ReadUInt16();
                        if (!Nuevo(num, sec))
                            continue;
                        var p = _m.PorNum(num);
                        if (p != null)
                        {
                            _m.Quitar(p);
                            AlQuitar?.Invoke(p);
                        }
                    }
                    return;
                }
            case Mensaje.Estado:
                {
                    Conectado = true;
                    ushort sec = r.ReadUInt16();
                    _m.Ritmo = r.ReadSingle();
                    byte modo = r.ReadByte();
                    _m.ConSed = (modo & 1) != 0;
                    _m.ConSuelo = (modo & 2) != 0;
                    _m.ConPlagas = (modo & 4) != 0;
                    _m.ConDeposito = (modo & 8) != 0;
                    ushort desde = r.ReadUInt16(), hasta = r.ReadUInt16();
                    int n = r.ReadByte();
                    double h = _hora();
                    HashSet<ushort> vino = hasta == 0 ? null : new();
                    for (; n > 0; n--)
                    {
                        ushort num = r.ReadUInt16();
                        var q = Motor.Leer(r, Motor.Version);
                        vino?.Add(num);
                        if (q == null || !Nuevo(num, sec))
                            continue;
                        q.Revisada = h;
                        var p = _m.PorNum(num);
                        if (p != null && (p.X != q.X || p.Z != q.Z || p.Tipo != q.Tipo))
                        {
                            _m.Quitar(p);
                            AlQuitar?.Invoke(p);
                            p = null;
                        }    // el número pasó a otra parcela
                        if (p == null)
                            p = _m.Agregar(q, num);
                        else p.Tomar(q);
                        AlLlegar?.Invoke(p);
                    }
                    if (vino == null)
                        return;
                    for (int i = _m.Parcelas.Count - 1; i >= 0; i--)
                    {
                        var p = _m.Parcelas[i];
                        if (p.Num >= desde && p.Num <= hasta && !vino.Contains(p.Num) && Nuevo(p.Num, sec))
                        {
                            _m.Quitar(p);
                            AlQuitar?.Invoke(p);
                        }
                    }
                    return;
                }
        }
    }

    /// <summary>Un mensaje viejo que llega tarde no puede pisar uno más nuevo.</summary>
    private bool Nuevo(ushort num, ushort sec)
    {
        if (_visto.TryGetValue(num, out var s) && !Mensaje.Despues(sec, s))
            return false;
        _visto[num] = sec;
        return true;
    }
}
