// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved. No copiar, resubir ni usar para entrenar IA / Do not copy, re-upload or use to train AI.
// El paquete entre jugadores: si lo lleva puesto, si está encendido y de qué color. 11 bytes, cuando cambia y cada diez segundos.
// Solo se le manda a quien tiene el mod: el invitado saluda, el anfitrión contesta y reparte. A los demás no les llega nada.
using System;
using System.Collections.Generic;
using Bolt;
using RedLoader;
using SonsSdk.Networking;
using UdpKit;
using UnityEngine;

namespace MinerHelmet;

internal static class Red
{
    internal static readonly EventoCasco Estado = new();
    internal const byte Hola = 128;
    private static readonly HashSet<uint> _conMod = new();      // (anfitrión) conexiones que tienen el mod
    private static bool _anfitrionConMod;
    private static int _saludos;
    private static float _proxSaludo;

    internal static void Olvidar()
    {
        _conMod.Clear();
        _anfitrionConMod = false;
        _saludos = 0;
        _proxSaludo = 0f;
    }

    /// <summary>El invitado saluda unas pocas veces; si el anfitrión no tiene el mod, deja de insistir.</summary>
    internal static void Saludar()
    {
        if (!BoltNetwork.isRunning)
        {
            if (_saludos > 0 || _conMod.Count > 0) Olvidar();
            return;
        }
        if (!BoltNetwork.isClient || _anfitrionConMod || _saludos >= 4 || Time.unscaledTime < _proxSaludo) return;
        ulong yo = Comun.Jugadores.MiId();
        if (yo == 0)
            return;
        _saludos++;
        _proxSaludo = Time.unscaledTime + 6f;
        Estado.AlAnfitrion(Hola, yo);
    }

    internal static void Mandar(byte e)
    {
        if (!BoltNetwork.isRunning)
            return;
        ulong yo = Comun.Jugadores.MiId();
        if (yo == 0)
        {
            Minero.Repetir();
            return;
        }
        if (BoltNetwork.isClient)
        {
            if (_anfitrionConMod)
                Estado.AlAnfitrion(e, yo);
        }
        else
            foreach (uint c in _conMod)
                Estado.A(c, e, yo);
    }

    /// <summary>"con": la conexión de donde llega (solo la sabe el anfitrión).</summary>
    internal static void Llego(byte e, ulong de, uint? con, bool invitado)
    {
        if (invitado)
        {
            if (!_anfitrionConMod)
            {
                _anfitrionConMod = true;
                Minero.Repetir();
            }
        }
        else if (con is uint c)
        {
            if (_conMod.Add(c)) RLog.Msg("[MinerHelmet] A player with the mod joined.");
            var suyo = Minero.PorConexion(c);
            if (suyo != null)
                de = suyo.Id;      // quién lo manda lo dice la conexión, no el paquete
            if (e == Hola)
            {   // al que llega se le contesta con mi casco y con el de los demás
                Estado.A(c, Minero.MiEstado, Comun.Jugadores.MiId());
                foreach (var o in Minero.Otros)
                    if (o.Puesto && o.Conexion != c)
                        Estado.A(c, (byte)(1 | (o.Encendido ? 2 : 0) | o.Tono << 2), o.Id);
                return;
            }
            foreach (uint x in _conMod) if (x != c) Estado.A(x, e, de);
        }
        if (e < Hola && de != 0 && de != Comun.Jugadores.MiId()) Minero.Llego(de, e);
    }
#if PRUEBA
    internal static string Resumen =>
        $"anfitrión con mod {_anfitrionConMod} con mod [{string.Join(",", _conMod)}] saludos {_saludos}";
#endif
}

public class EventoCasco : Packets.NetEvent
{
    public override string Id => "MinerHelmet_Estado";
    private const byte Version = 1;
    private const int Largo = 2 + Comun.Jugadores.Largo;

    internal void AlAnfitrion(byte e, ulong de)
    {
        var p = NewPacket(Largo, GlobalTargets.OnlyServer);
        Escribir(p.Packet, e, de);
        Sale(p);
    }

    internal void A(uint con, byte e, ulong de)
    {
        var p = NewPacket(Largo, con);
        Escribir(p.Packet, e, de);
        Sale(p);
    }

    private static void Escribir(UdpPacket q, byte e, ulong de)
    {
        q.WriteByte(Version);
        q.WriteByte(e);
        Comun.Jugadores.Firmar(q, de);
    }

    private void Sale(Packets.EventPacket e)
    {
#if PRUEBA
        if (Prueba.Captura != null)
        {
            Prueba.Captura.Add((e.TargetConnectionId, e.Packet.DuplicateData(), e.Packet.Overflowing));
            return;
        }
#endif
        Send(e);
    }

    public override void Read(UdpPacket q, BoltConnection fromConnection) =>
        Leer(q, fromConnection == null ? null : fromConnection.ConnectionId, BoltNetwork.isClient);

    internal void Leer(UdpPacket q, uint? con, bool invitado)
    {
        try
        {
            if (q.ReadByte() != Version)
                return;
            byte e = q.ReadByte();
            Red.Llego(e, Comun.Jugadores.LeerFirma(q), con, invitado);
        }
        catch (Exception ex) { RLog.Warning("[MinerHelmet] network: " + ex.Message); }
    }
}

/// <summary>El SDK no tiene en cuenta que un paquete propio se pierda en internet: el juego recibiría un paquete vacío y daría error.</summary>
[HarmonyLib.HarmonyPatch(typeof(BoltConnection), "PacketLost", new[] { typeof(Packet) })]
internal static class PaquetePerdido
{
    private static bool Prefix(Packet packet) => packet != null;
}
