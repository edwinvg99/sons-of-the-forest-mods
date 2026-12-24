// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved. No copiar, resubir ni usar para entrenar IA / Do not copy, re-upload or use to train AI.
// Multijugador: cada jugador maneja SU caballo en su PC y manda solo el estado (posición, rumbo, velocidad...),
// 12 veces por segundo si se mueve y una por segundo si está quieto. El otro PC lo dibuja con su propio modelo.
// Solo se manda a quien también tiene el mod: el anfitrión recuerda quién le habló y reparte.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using Bolt;
using RedLoader;
using Sons.Multiplayer.Client;
using SonsSdk.Networking;
using TheForest.Utils;
using UdpKit;
using UnityEngine;

namespace RideableHorse;

internal class EstadoCaballo
{
    public const byte Version = 1;
    public const int Largo = 1 + 4 + 8 + 2 + 1 + 12 + 2 + 1 + 2 + 2 + 1 + 1 + 1 + 1 + 24 + 1 + 8 + 1 + 1 + Convoy.Max * 18;
    public uint Mundo;
    public ulong Dueno;
    public ushort Sec;      // Mundo: qué partida es (lo dice el anfitrión)
    public bool Existe, Montado, EnAire, Duro;
    public Vector3 Pos;
    public float Yaw, Pitch, Vel, Vy, Energia;
    public byte Ocio, Relinchos;
    public string Nombre = "";
    public DatoTrineo[] Trineos = Convoy.Ninguno;      // desde la 1.1: los trineos que jala
    public byte Pelaje, Aros;
    public ulong Detras;      // desde la 0.6: su pelaje y en el caballo de quién va sentado atrás (0: ninguno)

    public void Escribir(UdpPacket p)
    {
        p.WriteByte(Version);
        p.WriteUInt(Mundo);
        p.WriteULong(Dueno);
        p.WriteUShort(Sec);
        p.WriteByte((byte)((Existe ? 1 : 0) | (Montado ? 2 : 0) | (EnAire ? 4 : 0) | (Duro ? 8 : 0) | 16 | 32 | (Trineos.Length > 0 ? 64 : 0)));      // 32: y de último el color de sus aros, desde la 0.7. 16: al final viene lo de la 0.6 (las versiones viejas no lo leen y siguen funcionando)
        p.WriteFloat(Pos.x);
        p.WriteFloat(Pos.y);
        p.WriteFloat(Pos.z);
        p.WriteUShort((ushort)(Mathf.Repeat(Yaw, 360f) / 360f * 65535f));
        p.WriteByte((byte)Mathf.Clamp(Pitch + 64f, 0f, 255f));
        p.WriteShort((short)Mathf.Clamp(Vel * 100f, -32000f, 32000f));
        p.WriteShort((short)Mathf.Clamp(Vy * 100f, -32000f, 32000f));
        p.WriteByte((byte)Mathf.Clamp(Energia, 0f, 100f));
        p.WriteByte(Ocio);
        p.WriteByte(Relinchos);
        var n = Encoding.UTF8.GetBytes(Nombre ?? "");
        int l = System.Math.Min(n.Length, 24);
        while (l > 0 && l < n.Length && (n[l] & 0xC0) == 0x80) l--;      // no cortar una tilde por la mitad
        p.WriteByte((byte)l);
        for (int i = 0; i < l; i++) p.WriteByte(n[i]);
        p.WriteByte(Pelaje);
        p.WriteULong(Detras);
        p.WriteByte(Aros);
        if (Trineos.Length == 0) return;
        int nt = System.Math.Min(Trineos.Length, Convoy.Max);
        p.WriteByte((byte)nt);
        for (int i = 0; i < nt; i++)
        {
            var t = Trineos[i];
            p.WriteULong(t.Id);
            p.WriteShort(Cm(t.Rel.x));
            p.WriteShort(Cm(t.Rel.y));
            p.WriteShort(Cm(t.Rel.z));
            p.WriteUShort((ushort)(Mathf.Repeat(t.Yaw, 360f) / 360f * 65535f));
            p.WriteByte((byte)Mathf.Clamp(t.Pitch + 64f, 0f, 255f));
            p.WriteByte((byte)Mathf.Clamp(t.Roll + 64f, 0f, 255f));
        }
    }

    private static short Cm(float m) => (short)Mathf.Clamp(m * 100f, -32000f, 32000f);

    public static EstadoCaballo Leer(UdpPacket p)
    {
        if (p.ReadByte() != Version) return null;
        var e = new EstadoCaballo { Mundo = p.ReadUInt(), Dueno = p.ReadULong(), Sec = p.ReadUShort() };
        byte b = p.ReadByte();
        e.Existe = (b & 1) != 0;
        e.Montado = (b & 2) != 0;
        e.EnAire = (b & 4) != 0;
        e.Duro = (b & 8) != 0;
        float x = p.ReadFloat(), y = p.ReadFloat(), z = p.ReadFloat();
        e.Pos = new Vector3(x, y, z);
        e.Yaw = p.ReadUShort() / 65535f * 360f;
        e.Pitch = p.ReadByte() - 64f;
        e.Vel = p.ReadShort() / 100f;
        e.Vy = p.ReadShort() / 100f;
        e.Energia = p.ReadByte();
        e.Ocio = p.ReadByte();
        e.Relinchos = p.ReadByte();
        var n = new byte[System.Math.Min((int)p.ReadByte(), 24)];
        for (int i = 0; i < n.Length; i++)
            n[i] = p.ReadByte();
        e.Nombre = Encoding.UTF8.GetString(n);
        if ((b & 16) != 0)
        {
            e.Pelaje = p.ReadByte();
            e.Detras = p.ReadULong();
            if ((b & 32) != 0)
                e.Aros = p.ReadByte();
        }
        if ((b & 64) != 0)
        {
            e.Trineos = new DatoTrineo[System.Math.Min((int)p.ReadByte(), Convoy.Max)];
            for (int i = 0; i < e.Trineos.Length; i++)
            {
                ulong id = p.ReadULong();
                float tx = p.ReadShort() / 100f, ty = p.ReadShort() / 100f, tz = p.ReadShort() / 100f, yw = p.ReadUShort() / 65535f * 360f;
                e.Trineos[i] = new DatoTrineo { Id = id, Rel = new Vector3(tx, ty, tz), Yaw = yw, Pitch = p.ReadByte() - 64f, Roll = p.ReadByte() - 64f };
            }
        }
        return float.IsFinite(x) && float.IsFinite(y) && float.IsFinite(z) ? e : null;
    }
}

public class EventoCaballo : Packets.NetEvent
{
    public override string Id =>
        "AlceMontura_Caballo";      // nombre viejo: así se entiende con las versiones anteriores
    private readonly HashSet<uint> _conMod = new();      // (anfitrión) conexiones que tienen el mod
    private bool _anfitrionConMod;                        // (invitado) el anfitrión contestó
    internal bool HayQuienEscuche => BoltNetwork.isClient ? _anfitrionConMod : _conMod.Count > 0;

    internal void Olvidar()
    {
        _conMod.Clear();
        _anfitrionConMod = false;
    }
#if PRUEBA
    internal string Resumen =>
        BoltNetwork.isClient
        ? $"invitado, anfitrión con mod {_anfitrionConMod}"
        : $"anfitrión, {_conMod.Count} con mod";
#endif

    internal void Enviar(EstadoCaballo e)
    {
        if (BoltNetwork.isClient)
        {
            var p = NewPacket(EstadoCaballo.Largo, GlobalTargets.OnlyServer);
            e.Escribir(p.Packet);
            Send(p);
            return;
        }
        Repartir(e, null);
    }

    private void Repartir(EstadoCaballo e, uint? menos)
    {
        foreach (uint c in _conMod)
            if (c != menos)
            {
                var p = NewPacket(EstadoCaballo.Largo, c);
                e.Escribir(p.Packet);
                Send(p);
            }
    }

    public override void Read(UdpPacket packet, BoltConnection fromConnection)
    {
        try
        {
            var e = EstadoCaballo.Leer(packet);
            if (e == null) return;
            if (BoltNetwork.isClient)
            {
                _anfitrionConMod = true;
                if (e.Mundo != 0) Montura.MundoAnfitrion = e.Mundo;
            }
            else if (fromConnection != null)
            {
                uint c = fromConnection.ConnectionId;
                if (_conMod.Add(c))
                    RLog.Msg("[RideableHorse] Another player has the mod: sharing horses.");
                e.Mundo = Montura.Mundo();
                Repartir(e, c);
            }
            Ajeno.Recibir(e);
        }
        catch (Exception ex) { RLog.Warning("[RideableHorse] net: " + ex.Message); }
    }

    /// <summary>Para pruebas: escribe el paquete de verdad y lo vuelve a leer, como si llegara por la red.</summary>
    internal EstadoCaballo IdaYVuelta(EstadoCaballo e)
    {
        var p = NewPacket(EstadoCaballo.Largo, 7u);
        e.Escribir(p.Packet);
        if (p.Packet.Overflowing)
            RLog.Warning("[RideableHorse] packet overflow");
        var q = new UdpPacket(p.Packet.DuplicateData());
        q.ReadUShort();
        q.ReadByte();
        q.ReadUInt();
        q.ReadInt();
        return EstadoCaballo.Leer(q);
    }
}

/// <summary>El SDK no tiene en cuenta que un paquete propio se pierda en internet: el juego recibiría un paquete vacío y daría error.</summary>
[HarmonyLib.HarmonyPatch(typeof(BoltConnection), "PacketLost", new[] { typeof(Packet) })]
internal static class PaquetePerdido
{
    internal static int Cuantos;

    private static bool Prefix(Packet packet)
    {
        if (packet != null) return true;
        Cuantos++;
        return false;
    }
}

/// <summary>El caballo de otro jugador, dibujado con lo que manda por la red.</summary>
internal class Ajeno
{
    internal static readonly Dictionary<ulong, Ajeno> Todos = new();

#if PRUEBA
    internal static Animator Muneco;
    internal static bool Medir;
    internal static float Tiron, Desfase;
    internal static Vector3? Real;
#endif
    private static readonly List<ulong> _quitar = new();
    internal ulong Dueno =>
        _e.Dueno;
    internal Caballo Cab =>
    _cab;
    internal float Pitch =>
    _pitch;
    internal float Yaw =>
    _yaw;

    private Caballo _cab;
    private Sonidos _son;
    private Transform _t;
    private EstadoCaballo _e;
    private float _llego, _buscar, _giro, _yawAntes;
    private Vector3 _pos, _error;
    private float _yaw, _pitch, _errorYaw;
    private bool _nuevo = true;
    private int _pelaje = -1;
    private Transform _jugador;
    private Vector2 _media;
    private readonly Piernas _piernas = new();
    internal string Nombre =>
        _e.Nombre;
    internal Vector3 Pos =>
    _pos;
    internal bool Montado =>
    _e.Montado;
    internal bool SeDibuja =>
    _cab != null && _cab.Vivo;

    internal static void Recibir(EstadoCaballo e)
    {
        Pasajero.Recibir(e);
        if (!Todos.TryGetValue(e.Dueno, out var a))
        {
            if (!e.Existe) return;
            Todos[e.Dueno] = a = new Ajeno();
        }
        a.Nuevo(e);
        if (e.Trineos.Length > 0) Montura.Instancia?.Ceder(e);
    }

    private void Nuevo(EstadoCaballo e)
    {
        float ya = Time.time;
        if (_e != null && (short)(e.Sec - _e.Sec) <= 0 && ya - _llego < 3f)
            return;     // llegó tarde: ya hay uno más nuevo
        if (_e != null && e.Relinchos != _e.Relinchos && e.Existe) _son?.Relinchar(0.05f);
        bool salta = _nuevo || _e == null || !_e.Existe;
        _e = e;
        _llego = ya;
        _nuevo = false;
        _error = salta ? Vector3.zero : _pos - e.Pos;
        _errorYaw = salta ? 0f : Mathf.DeltaAngle(e.Yaw, _yaw);
        if (_error.sqrMagnitude > 64f)
        {
            _error = Vector3.zero;
            _errorYaw = 0f;
        }
        if (salta)
        {
            _pos = e.Pos;
            _yaw = _yawAntes = e.Yaw;
            _pitch = e.Pitch;
        }
    }

    internal static void Actualizar(float dt)
    {
        if (Todos.Count == 0) return;
        foreach (var kv in Todos)
        {
            try
            {
                if (!kv.Value.Paso(dt)) _quitar.Add(kv.Key);
            }
            catch (Exception ex)
            {
                RLog.Warning("[RideableHorse] other horse: " + ex);
                _quitar.Add(kv.Key);
            }
        }
        foreach (var k in _quitar)
        {
            Todos[k].Quitar();
            Todos.Remove(k);
        }
        _quitar.Clear();
    }

    internal static void Sentar()
    {
        foreach (var a in Todos.Values)
        {
            try
            {
                a.DibujarCarga();
                a.SentarJinete();
            }
            catch (Exception ex)
            {
                RLog.Warning("[RideableHorse] other rider: " + ex.Message);
                a._buscar = Time.time + 5f;
                a._jugador = null;
            }
        }
    }

    internal static void QuitarTodos()
    {
        foreach (var a in Todos.Values)
            a.Quitar();
        Todos.Clear();
        Pasajero.Todos.Clear();
    }

    private void Quitar()
    {
        _carga.SoltarTodos();
        _cab?.Destruir();
        _cab = null;
    }

    private readonly Convoy _carga = new();
    internal Convoy Carga => _carga;

    /// <summary>Después de mover los huesos. De invitado, el juego acaba de poner el trineo donde dice el anfitrión (con retraso): manda la nuestra, pegada al caballo.</summary>
    private void DibujarCarga()
    {
        if (_carga.L.Count == 0 && !_carga.Vestido)
            return;
        if (BoltNetwork.isClient)
            foreach (var t in _carga.L)
                if (t.Vivo)
                    t.Poner();
        if (SeDibuja)
            _carga.Dibujar(_cab, _pos, Quaternion.Euler(_pitch, _yaw, 0f));
    }

    private bool Paso(float dt)
    {
        float edad = Time.time - _llego;
        if (edad > 8f || !_e.Existe) return false;
        // se adivina dónde va entre un paquete y otro, y el error se borra poco a poco: nunca da saltos
        float t = Mathf.Min(edad, 0.35f), k = Mathf.Exp(-9f * edad);
        Vector3 p = _e.Pos + Quaternion.Euler(_e.EnAire ? 0f : _e.Pitch, _e.Yaw, 0f) * Vector3.forward * (_e.Vel * t);
        float vy = _e.Vy - 18f * t;
        if (_e.EnAire) p.y += _e.Vy * t - 9f * t * t;
        Vector3 antes = _pos;
        _pos = p + _error * k;
        _yaw = _e.Yaw + _errorYaw * k;
        _pitch = Mathf.Lerp(_pitch, _e.Pitch, 1f - Mathf.Exp(-7f * dt));

#if PRUEBA
        if (Medir && dt > 0.001f)
        {
            float r = Montura.Plano(_pos - antes).magnitude / dt;
            Tiron = Mathf.Max(Tiron, Mathf.Abs(r - Mathf.Abs(_e.Vel)));
            if (Real.HasValue)
                Desfase = Mathf.Max(Desfase, Montura.Plano(_pos - Real.Value).magnitude);
        }
#endif
        bool cerca = (LocalPlayer.Transform.position - _pos).sqrMagnitude < 150f * 150f;
        // el anfitrión mueve el trineo de verdad aunque esté lejos; un invitado solo los que ve
        if (cerca || BoltNetwork.isServer)
        {
            if (_e.Trineos.Length > 0 || _carga.L.Count > 0)
            {
                _carga.Igualar(_e.Trineos, _pos);
                _carga.Seguir(_e.Trineos, _pos, dt);
            }
        }
        else if (_carga.L.Count > 0)
            _carga.SoltarTodos();
        if (!cerca)
        {
            if (SeDibuja) _cab.Mostrar(false);
            return true;
        }
        if (_cab == null)
        {
            _cab = new Caballo(Montura.CapaAnimal);
            _t = _cab.Raiz.transform;
            _son = new Sonidos();
            _cab.AlPisar = (c, g) => _son.Pisar(_t.TransformPoint(c), Mathf.Abs(_e.Vel), g, _e.Duro, 1f);
            _cab.AlMascar = () => _son.Mascar(Cabeza);
            _cab.AlEscarbar = () => _son.Escarbar(_t.TransformPoint(0f, 0f, 0.7f));
        }
        if (!_cab.Vivo)
        {
            _cab.Mostrar(true);
            _cab.Vestir(_e.Pelaje);
        }
        if (_pelaje != _e.Pelaje)
        {
            _pelaje = _e.Pelaje;
            _cab.Vestir(_pelaje);
        }
        if (_cab.Aros.Puesto != _e.Aros) _cab.Aros.Poner(_e.Aros);
        _cab.Aros.Paso();
        _cab.Solido(!_e.Montado);
        _t.SetPositionAndRotation(_pos, Quaternion.Euler(_pitch, _yaw, 0f));
        float giro = Mathf.DeltaAngle(_yawAntes, _yaw) / dt;
        _yawAntes = _yaw;
        _giro = Mathf.Lerp(_giro, giro, 1f - Mathf.Exp(-6f * dt));
        _son.Aire(_e.EnAire, vy, _t, _e.Duro);
        _son.Paso(Cabeza, 1f - _e.Energia / 100f, Mathf.Abs(_e.Vel) > 3f);
        _cab.Animar(_e.Vel, _giro, _e.EnAire ? Caballo.PoseSalto(vy) : -1f, true, dt, _e.Montado, _e.Ocio);
        return true;
    }

    private Vector3 Cabeza => _t.TransformPoint(0f, 1.7f, 1.35f);

    // ------------------------------------------------------------ el otro jugador, sentado en la silla
    private void SentarJinete()
    {
        if (!SeDibuja || !_e.Montado)
        {
            _jugador = null;
            _buscar = 0f;
            return;
        }
        if (_jugador == null)
        {
            if (Time.time < _buscar) return;
            _buscar = Time.time + 1f;
#if PRUEBA
            var an = Muneco;
#else
            Animator an = null;
#endif
            if (an != null)
                _jugador = an.transform.root;
            else
            {
                an = Cuerpo(_e.Dueno, out _jugador);
                if (an == null) return;
            }
            if (!_piernas.Preparar(an)) RLog.Warning("[RideableHorse] unexpected leg bones on another player");
            _media = Vector2.zero;
        }
        Quaternion g = Quaternion.Euler(_pitch, _yaw, 0f);
        _piernas.Pegar();
        _jugador.position = Montura.EnLaSilla(_cab.Lomo, _pos, g, _piernas.Cadera(_jugador), ref _media);
        _piernas.Postura(g);
    }

#if PRUEBA
    internal float Desvio() => _jugador == null ? 0f : Montura.Desvio(_piernas.Muslo, _cab?.Lomo, _pos, _pitch, _yaw);
    internal string SobreSilla() => Montura.SobreSilla(_piernas.Muslo, _cab?.Lomo, _pos, _pitch, _yaw);
#endif
    /// <summary>El cuerpo de otro jugador en este PC.</summary>
    internal static Animator Cuerpo(ulong id, out Transform raiz)
    {
        raiz = null;
        var ent = Buscar(id);
        if (ent == null) return null;
        var cs = ent.GetComponentInChildren<CoopPlayerRemoteSetup>(true);
        var an = cs != null ? cs._playerAnimator : null;
        if (an == null)
            an = ent.GetComponentInChildren<Animator>(true);
        if (an != null)
            raiz = ent.transform;
        return an;
    }

    private static BoltEntity Buscar(ulong id)
    {
        try
        {
            var e = BoltNetwork.FindEntity(new NetworkId { Packed = id });
            return e != null && !e.isOwner ? e : null;
        }
        catch
        {
            return null;
        }
    }
#if PRUEBA
    internal string Resumen() =>
        $"'{Nombre}' pos {_pos} edad {Time.time - _llego:F2} vel {_e.Vel:F1} montado {_e.Montado} jinete {(_jugador != null ? _jugador.name : "-")} | {_cab?.Resumen()}";
#endif
}

public partial class Montura
{
    internal static EventoCaballo Red;
    private EstadoCaballo _env = new();
    private ushort _sec;
    private byte _relinchos;
    private float _proxEnvio;
    private bool _enviado;
    private float _tEnvio;
    private Vector3 _posEnvio;
#if PRUEBA
    private static bool _comoInvitado;
    private static bool EsInvitado =>
    BoltNetwork.isClient || _comoInvitado;
    private static uint ClaveMundo() =>
    _comoInvitado ? Mundo() : MundoAnfitrion;
#else
    private static bool EsInvitado => BoltNetwork.isClient; private static uint ClaveMundo() => MundoAnfitrion;
#endif

#if PRUEBA
    private int _espejo;
    private readonly List<(float t, EstadoCaballo e)> _cola = new();
    internal int Enviados;
#else
    private const int _espejo = 0;
#endif

    internal static ulong MiId()
    {
        try
        {
            var ent = LocalPlayer.Entity;
            if (ent != null && ent.networkId.Packed != 0)
                return ent.networkId.Packed;
        }
        catch { }
        return 1;
    }

    private void Compartir()
    {
        if (_espejo == 0 && (Red == null || !BoltNetwork.isRunning || BoltNetwork.IsSinglePlayer)) return;
        float ya = Time.time;
        bool existe = Vivo;
        bool mueve = existe && (Mathf.Abs(_velReal) > 0.05f || Mathf.Abs(_giroSuave) > 4f || _enAire);
        byte ocio = existe ? _cab.Ocio : (byte)0;
        byte pelaje = existe ? (byte)_cab.Pelaje : (byte)0;
        bool cambio = existe != _env.Existe
            || (existe && _carga.L.Count != _env.Trineos.Length)
            || _detras != _env.Detras
            || (existe && (pelaje != _env.Pelaje || _cab.Aros.Puesto != _env.Aros))
            || (existe
            && (_montado != _env.Montado
            || _enAire != _env.EnAire
            || ocio != _env.Ocio
            || _relinchos != _env.Relinchos
            || mueve != _enviado));
        bool escuchan = _espejo > 0 || Red.HayQuienEscuche;
        if (ya < _proxEnvio && !(cambio && escuchan)) return;
        // sin nadie que escuche, el invitado solo saluda de vez en cuando; el anfitrión espera a que lo saluden
        if (!escuchan && !BoltNetwork.isClient)
        {
            _proxEnvio = ya + 1f;
            return;
        }
        _proxEnvio = ya + (!escuchan ? 3f : mueve ? 1f / 12f : existe || _detras != 0 ? 1f : 4f);
        _enviado = mueve;
        // atascado contra algo sigue "empujando": se manda lo que de verdad avanzó, o en el otro PC temblaría
        float paso = ya - _tEnvio, vel = mueve ? _velReal : 0f;
        if (paso > 0.04f && paso < 0.3f)
        {
            float real = Plano(_pos - _posEnvio).magnitude / paso;
            if (Mathf.Abs(vel) > real * 1.25f + 1f)
                vel = Mathf.Sign(vel) * real;
        }
        _tEnvio = ya;
        _posEnvio = _pos;
        ulong yo = MiId();
        var e = _env = new EstadoCaballo
        {
            Mundo = BoltNetwork.isClient ? 0u : Mundo(),
            Dueno = yo,
            Sec = ++_sec,
            Existe = existe,
            Montado = _montado,
            EnAire = _enAire,
            Duro = _sueloDuro,
            Pos = _pos,
            Yaw = _yaw,
            Pitch = _pitch,
            Vel = vel,
            Vy = _vy,
            Energia = _energia,
            Ocio = ocio,
            Relinchos = _relinchos,
            Nombre = Config.Nombre.Value,
            Pelaje = pelaje,
            Detras = _detras,
            Aros = existe ? _cab.Aros.Puesto : (byte)0,
            Trineos = existe ? _carga.Datos(_pos) : Convoy.Ninguno
        };
#if PRUEBA
        Enviados++;
        if (_espejo > 0)
        {   // pruebas: 60-140 ms de retraso y se pierde 1 de cada 12
            if (UnityEngine.Random.value < 1f / 12f) return;
            var r = Red.IdaYVuelta(e);
            r.Dueno++;
            if (Convoy.Falsos.Count > 0)
                for (int i = 0; i < r.Trineos.Length; i++)
                    r.Trineos[i].Id = 101u + (uint)i;
            r.Pos += Quaternion.Euler(0f, _yaw, 0f) * Vector3.right * 3.2f;
            _cola.Add((ya + UnityEngine.Random.Range(0.06f, 0.14f), r));
            return;
        }
#endif
        Red.Enviar(e);
    }

#if PRUEBA
    partial void PasoEspejo()
    {
        if (_espejo <= 0)
            return;
        Ajeno.Medir = true;
        Ajeno.Real = _pos + Quaternion.Euler(0f, _yaw, 0f) * Vector3.right * 3.2f;
        for (int i = 0; i < _cola.Count; i++)
            if (Time.time >= _cola[i].t)
            {
                Ajeno.Recibir(_cola[i].e);
                _cola.RemoveAt(i--);
            }
    }
#endif

    // ------------------------------------------------------------ el invitado guarda su caballo en su propio PC
    internal static uint MundoAnfitrion, MundoGuardado;

    /// <summary>Identificador propio de esta partida, guardado con ella (el del juego es igual en todos los mundos).</summary>
    internal static uint Mundo()
    {
        while (MundoGuardado == 0)
            MundoGuardado = (uint)UnityEngine.Random.Range(1, int.MaxValue);
        return MundoGuardado;
    }

    private string _clave;
    private float _proxGuardar;
    private string _ultimoGuardado = "";
    private static readonly JsonSerializerOptions Campos = new() { IncludeFields = true };
    private static string ArchivoInvitado =>
        Path.GetFullPath(Path.Combine(Application.dataPath, "..", "UserData", "RideableHorse_Guest.json"));

    private static Dictionary<string, DatosAlce> LeerInvitado()
    {
        try
        {
            if (File.Exists(ArchivoInvitado))
                return JsonSerializer.Deserialize<Dictionary<string, DatosAlce>>(File.ReadAllText(ArchivoInvitado), Campos) ?? new();
        }
        catch (Exception ex) { RLog.Warning("[RideableHorse] read guest file: " + ex.Message); }
        return new();
    }

    private void MemoriaInvitado()
    {
        if (!EsInvitado) return;
        if (_clave == null)
        {
            uint m = ClaveMundo();
            if (m == 0) return;      // todavía no ha dicho qué partida es
            _clave = m.ToString("x8");
            _proxGuardar = Time.time + 30f;
            // si ya llamó a uno antes de saberlo, se queda con ese
            if (!_tiene && LeerInvitado().TryGetValue(_clave, out var d)) Cargado = d;
            RLog.Msg($"[RideableHorse] Guest in world {_clave}, saved horse: {Cargado != null}");
            return;
        }
        if (Time.time > _proxGuardar)
        {
            _proxGuardar = Time.time + 30f;
            GuardarInvitado();
        }
    }

    private void GuardarInvitado()
    {
        if (_clave == null || !_tiene) return;
        try
        {
            var d = ParaGuardar();
            string s = JsonSerializer.Serialize(d, Campos);
            if (s == _ultimoGuardado)
                return;
            _ultimoGuardado = s;
            var t = LeerInvitado();
            t[_clave] = d;
            File.WriteAllText(ArchivoInvitado, JsonSerializer.Serialize(t, Campos));
        }
        catch (Exception ex) { RLog.Warning("[RideableHorse] save guest file: " + ex.Message); }
    }
}
