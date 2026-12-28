// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// Multijugador: cada uno trepa en su PC y manda cómo va, 12 veces por segundo mientras está en el modo. El otro PC le pone la misma postura a su cuerpo.
// Solo se manda a quien también tiene el mod: el anfitrión recuerda quién le habló y reparte.
using System;
using System.Collections.Generic;
using Bolt;
using RedLoader;
using Sons.Multiplayer.Client;
using SonsSdk.Networking;
using TheForest.Utils;
using UdpKit;
using UnityEngine;
namespace Tarzan;

internal struct Dato
{
    internal const byte Version = 1;
    internal const int Largo = 1 + 8 + 2 + 1 + 12 + 4 * 6 + 2 + 1;
    internal ulong Id;
    internal ushort Sec;
    internal Estado E;
    internal bool Der, Izq, Corre;
    internal Vector3 Pos;
    internal float X, Z, R, Ang, H, Trote, Yaw, Avance;      // X, Z: el centro del tronco; al saltar, hacia dónde va

    internal void Escribir(UdpPacket p)
    {
        p.WriteByte(Version);
        p.WriteULong(Id);
        p.WriteUShort(Sec);
        p.WriteByte((byte)((int)E | (Der ? 4 : 0) | (Izq ? 8 : 0) | (Corre ? 16 : 0)));
        p.WriteFloat(Pos.x);
        p.WriteFloat(Pos.y);
        p.WriteFloat(Pos.z);
        p.WriteFloat(X);
        p.WriteFloat(Z);
        p.WriteFloat(R);
        p.WriteFloat(Ang);
        p.WriteFloat(H);
        p.WriteFloat(Trote);
        p.WriteUShort((ushort)(Mathf.Repeat(Yaw, 360) / 360 * 65535));
        p.WriteByte((byte)(Mathf.Clamp01(Avance) * 255));
    }

    internal static bool Leer(UdpPacket p, out Dato d)
    {
        d = default;
        if (p.ReadByte() != Version)
            return false;
        d.Id = p.ReadULong();
        d.Sec = p.ReadUShort();
        byte b = p.ReadByte();
        d.E = (Estado)(b & 3);
        d.Der = (b & 4) != 0;
        d.Izq = (b & 8) != 0;
        d.Corre = (b & 16) != 0;
        d.Pos.x = p.ReadFloat();
        d.Pos.y = p.ReadFloat();
        d.Pos.z = p.ReadFloat();
        d.X = p.ReadFloat();
        d.Z = p.ReadFloat();
        d.R = p.ReadFloat();
        d.Ang = p.ReadFloat();
        d.H = p.ReadFloat();
        d.Trote = p.ReadFloat();
        d.Yaw = p.ReadUShort() / 65535f * 360;
        d.Avance = p.ReadByte() / 255f;
        return float.IsFinite(d.Pos.x + d.Pos.y + d.Pos.z + d.X + d.Z + d.R + d.Ang + d.H + d.Trote) && d.R is >= 0 and < 5;
    }
}
public class EventoTarzan : Packets.NetEvent
{
    public override string Id => "Tarzan_Pose";
    private readonly HashSet<uint> _conMod = new();
    private bool _anfitrion;
    internal bool Escuchan =>
        BoltNetwork.isClient ? _anfitrion : _conMod.Count > 0;

    internal void Olvidar()
    {
        _conMod.Clear();
        _anfitrion = false;
    }
#if PRUEBA
    internal string Resumen =>
        BoltNetwork.isClient
        ? $"invitado, anfitrión con mod {_anfitrion}"
        : $"anfitrión, {_conMod.Count} con mod";
#endif
    internal void Enviar(in Dato d)
    {
        if (!BoltNetwork.isClient)
        {
            Repartir(d, null);
            return;
        }
        var p = NewPacket(Dato.Largo, GlobalTargets.OnlyServer);
        d.Escribir(p.Packet);
        Send(p);
    }

    private void Repartir(in Dato d, uint? menos)
    {
        foreach (uint c in _conMod) if (c != menos) A(d, c);
    }

    private void A(in Dato d, uint c)
    {
        var p = NewPacket(Dato.Largo, c);
        d.Escribir(p.Packet);
        Send(p);
    }

    public override void Read(UdpPacket packet, BoltConnection de)
    {
        try
        {
            if (!Dato.Leer(packet, out var d)) return;
            if (BoltNetwork.isClient)
                _anfitrion = true;
            else if (de != null)
            {
                uint c = de.ConnectionId;
                if (_conMod.Add(c)) A(Red.Mio(), c);
                Repartir(d, c);
            }
            Otro.Recibir(d);
        }
        catch (Exception ex) { RLog.Warning("[Tarzan] net: " + ex.Message); }
    }
}
/// <summary>El SDK no cuenta con que un paquete propio se pierda: el juego recibiría uno vacío y daría error.</summary>
[HarmonyLib.HarmonyPatch(typeof(BoltConnection), "PacketLost", new[] { typeof(Packet) })]
internal static class PaquetePerdido
{
    private static bool Prefix(Packet packet) => packet != null;
}

internal static class Red
{
    private static EventoTarzan _ev;
    private static float _prox;
    private static Estado _antes;
    private static ushort _sec;
    private static bool _hay;
#if PRUEBA
    internal static int Enviados;
    internal static string Resumen =>
    $"red {_hay} {_ev?.Resumen} enviados {Enviados} | {Otro.Resumen}";
#endif
    internal static void Crear()
    {
        _ev = new EventoTarzan();
        Packets.Register(_ev);
    }

    internal static void Olvidar()
    {
        _ev?.Olvidar();
        _prox = 0;
        _antes = Estado.Fuera;
        Otro.Olvidar();
    }

    private static ulong MiId()
    {
        try
        {
            var e = LocalPlayer.Entity;
            if (e != null)
                return e.networkId.Packed;
        }
        catch { }
        return 0;
    }

    internal static Dato Mio()
    {
        var y = LocalPlayer.Transform;
        var inv = LocalPlayer.Inventory;
        var d = new Dato { Id = MiId(), Sec = ++_sec, E = Mono.E, Pos = y.position, Yaw = y.eulerAngles.y, Trote = Mono.Trote, Corre = Cuerpo.Corre, Avance = Mono.Avance };
        if (Mono.E == Estado.Fuera)
            return d;
        d.Der = !inv.IsRightHandEmpty();
        d.Izq = !inv.IsLeftHandEmpty();
        if (Mono.E == Estado.Tronco && Mono.A != null)
        {
            var c = Mono.A.Centro(Mono.H + 1.5f, out d.R);
            d.X = c.x;
            d.Z = c.z;
            d.Ang = Mono.Ang;
            d.H = Mono.H;
        }
        else if (Mono.E == Estado.Salto)
        {
            var v = Mono.HaciaDonde;
            d.X = v.x;
            d.Z = v.z;
        }
        return d;
    }

    internal static void Paso()
    {
        float ya = Time.time;
        if (ya < _prox && Mono.E == _antes)
            return;
        _hay = _ev != null && BoltNetwork.isRunning && !BoltNetwork.IsSinglePlayer;
        if (!_hay)
        {
            _prox = ya + 1;
            return;
        }
        bool oyen = _ev.Escuchan, dentro = Mono.E != Estado.Fuera;
        if (!oyen && !BoltNetwork.isClient)
        {
            _prox = ya + .5f;
            _antes = Mono.E;
            return;
        }
        _prox = ya + (!oyen ? 4 : dentro ? 1 / 12f : 20);
        _antes = Mono.E;
        var d = Mio();
        if (d.Id == 0)
            return;
        _ev.Enviar(d);
#if PRUEBA
        Enviados++;
#endif
    }
}
/// <summary>Otro jugador en modo Tarzán, dibujado con lo que manda.</summary>
internal sealed class Otro
{
    private static readonly Dictionary<ulong, Otro> _todos = new();
    private static readonly List<ulong> _fuera = new();
    private Dato _d;
    private float _llego, _cuatro, _h, _ang, _trote, _vel;
    private Vector3 _pos;
    private bool _nuevo = true, _girado;
    private readonly Postura _p = new();
    private Transform _raiz;
    private Quaternion _recto, _qCad;
    private Vector3 _pCad;
    internal static void Olvidar() => _todos.Clear();
#if PRUEBA
    internal static string Resumen
    {
        get
        {
            string s = $"otros {_todos.Count}";
            foreach (var o in _todos.Values)
                s += $" [{o._d.E} pos {o._pos} h {o._h:F1} cuatro {o._cuatro:F1} cuerpo {(o._raiz != null ? o._raiz.name : "-")} edad {Time.time - o._llego:F2}]";
            return s;
        }
    }
#endif
    internal static void Recibir(in Dato d)
    {
        if (d.Id == 0)
            return;
        if (!_todos.TryGetValue(d.Id, out var o))
        {
            if (d.E == Estado.Fuera)
                return;
            _todos[d.Id] = o = new Otro();
        }
        else if ((short)(d.Sec - o._d.Sec) <= 0)
            return;
        float dt = Time.time - o._llego;
        if (d.Corre && dt is > .02f and < .5f)
            o._vel = Mathf.Clamp((d.Trote - o._d.Trote) / dt, 0, 14);
        if (o._d.E != d.E)
        {
            if (d.E == Estado.Salto)
                Sonido.Va("salta", d.Pos);
            else if (d.E == Estado.Tronco)
                Sonido.Va("agarra", d.Pos + Vector3.up);
        }
        if (o._d.E != Estado.Tronco && d.E == Estado.Tronco)
        {
            o._h = d.H;
            o._ang = d.Ang;
        }
        if (Mathf.Abs(d.Trote - o._trote) > 3)
            o._trote = d.Trote;
        o._d = d;
        o._llego = Time.time;
    }

    internal static void Devolver()
    {
        foreach (var o in _todos.Values)
        {
            if (!o._girado)
                continue;
            o._girado = false;
            if (o._p.Raiz != null)
            {
                o._p.Raiz.localRotation = o._recto;
                o._p.Cadera.localPosition = o._pCad;
                o._p.Cadera.localRotation = o._qCad;
            }
        }
    }

    internal static void Todos()
    {
        if (_todos.Count == 0)
            return;
        float dt = Mathf.Min(Time.deltaTime, .1f);
        foreach (var k in _todos)
        {
            try
            {
                if (!k.Value.Mover(dt))
                    _fuera.Add(k.Key);
            }
            catch (Exception ex)
            {
                RLog.Warning("[Tarzan] other: " + ex.Message);
                _fuera.Add(k.Key);
            }
        }
        if (_fuera.Count > 0)
        {
            foreach (var i in _fuera) _todos.Remove(i);
            _fuera.Clear();
        }
    }

    private static Animator Cuerpo(ulong id, out Transform raiz)
    {
        raiz = null;
        BoltEntity e;
        try
        {
            e = BoltNetwork.FindEntity(new NetworkId { Packed = id });
        }
        catch
        {
            return null;
        }
        if (e == null || e.isOwner)
            return null;
        var s = e.GetComponentInChildren<CoopPlayerRemoteSetup>(true);
        var an = s != null ? s._playerAnimator : null;
        if (an == null)
            an = e.GetComponentInChildren<Animator>(true);
        if (an != null)
            raiz = e.transform;
        return an;
    }

    private float _busca;

    private bool Mover(float dt)
    {
        float edad = Time.time - _llego;
        bool cerca = _d.E is Estado.Tronco or Estado.Salto;
        if (edad > 3)
            return false;
        _cuatro = Mathf.MoveTowards(_cuatro, _d.E == Estado.Suelo && _d.Corre ? 1 : 0, dt * 4.5f);
        if (_d.E == Estado.Fuera && _cuatro <= 0)
            return false;
        if (!_p.Lista || _p.Raiz == null || _raiz == null)
        {
            if (Time.time < _busca)
                return true;
            _busca = Time.time + .5f;
            var an = Cuerpo(_d.Id, out _raiz);
            if (an == null || !_p.Preparar(an))
                return true;
            _nuevo = true;
        }
        if ((_raiz.position - LocalPlayer.Transform.position).sqrMagnitude > 90 * 90) return true;
        float k = 1 - Mathf.Exp(-14 * dt);
        _h = Mathf.Lerp(_h, _d.H, k);
        _ang += Mathf.DeltaAngle(_ang * Mathf.Rad2Deg, _d.Ang * Mathf.Rad2Deg) * Mathf.Deg2Rad * k;
        _trote = _d.Corre ? Mathf.Lerp(_trote + _vel * dt, _d.Trote + _vel * edad, k * .3f) : _trote;
        if (cerca)
        {
            Vector3 q;
            if (_d.E == Estado.Tronco)
                q = new Vector3(_d.X, _d.Pos.y + _h - _d.H, _d.Z) + new Vector3(Mathf.Cos(_ang), 0, Mathf.Sin(_ang)) * (_d.R + Mono.Lejos);
            else
                q = _d.Pos + new Vector3(_d.X, 0, _d.Z) * (Mathf.Min(edad, .15f) * 11);
            if (_nuevo || (q - _pos).sqrMagnitude > 64)
                _pos = _raiz.position;
            _nuevo = false;
            _pos = Vector3.Lerp(_pos, q, 1 - Mathf.Exp(-18 * dt));
            _raiz.position = _pos;
        }
        else
        {
            _nuevo = true;
            if (_cuatro <= 0) return true;
        }
        _recto = _p.Raiz.localRotation;
        _pCad = _p.Cadera.localPosition;
        _qCad = _p.Cadera.localRotation;
        _girado = true;
        float w = _cuatro * _cuatro * (3 - 2 * _cuatro);
        _p.Poner(new Gesto { E = _d.E, Eje = new Vector3(_d.X, _pos.y, _d.Z), R = _d.R, Ang = _ang, H = _h, Cuatro = w, Trote = _trote, Avance = Mathf.Clamp01(_d.Avance + edad * 1.5f), Yaw = _d.Yaw, Va = new Vector3(_d.X, 0, _d.Z), Der = _d.Der, Izq = _d.Izq });
        return true;
    }
}
