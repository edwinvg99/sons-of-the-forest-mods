// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved. No copiar, resubir ni usar para entrenar IA / Do not copy, re-upload or use to train AI.
// El paquete entre jugadores: de qué cayó, cuánto le queda para reaparecer y si se está muriendo de hambre o sed. 13 bytes, y solo cuando cambia.
// Solo se le manda a quien tiene el mod: el invitado saluda, el anfitrión contesta y reparte. A los demás no les llega nada.
using System;
using System.Collections.Generic;
using Bolt;
using RedLoader;
using SonsSdk.Networking;
using TheForest.Utils;
using UdpKit;
using UnityEngine;

namespace RescueAlert;

internal static class Red
{
    internal const byte Cayo = 1, Tiempo = 2, Falta = 3, Hola = 4;
    internal static readonly EventoRescate Aviso = new();
    private static readonly HashSet<uint> _conMod = new();      // (anfitrión) conexiones que tienen el mod
    private static bool _anfitrionConMod;                        // (invitado) el anfitrión contestó
    private static int _saludos;
    private static float _proxSaludo;
    internal static bool SoyInvitado => BoltNetwork.isClient;
    internal static bool HayQuienEscuche =>
        BoltNetwork.isRunning && (SoyInvitado ? _anfitrionConMod : _conMod.Count > 0);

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
        if (!SoyInvitado || _anfitrionConMod || _saludos >= 4 || Time.unscaledTime < _proxSaludo) return;
        ulong yo = Comun.Jugadores.MiId();
        if (yo == 0) return;
        _saludos++;
        _proxSaludo = Time.unscaledTime + 6f;
        Aviso.AlAnfitrion(Hola, 0, 0, yo);
    }

    internal static void Mandar(byte tipo, byte a, byte b)
    {
        ulong yo = Comun.Jugadores.MiId();
        if (yo == 0 || !HayQuienEscuche) return;
        if (SoyInvitado)
            Aviso.AlAnfitrion(tipo, a, b, yo);
        else Repartir(tipo, a, b, yo, null);
    }

    private static void Repartir(byte tipo, byte a, byte b, ulong de, uint? menos)
    {
        foreach (uint c in _conMod)
            if (c != menos)
                Aviso.A(c, tipo, a, b, de);
    }

    /// <summary>"con": la conexión de donde llega (solo la sabe el anfitrión).</summary>
    internal static void Llego(byte tipo, byte a, byte b, ulong de, uint? con, bool invitado)
    {
        if (invitado)
            _anfitrionConMod = true;
        else if (con is uint c)
        {
            bool nuevo = _conMod.Add(c);
            if (nuevo)
                RLog.Msg("[Rescue] A player with the mod joined: alerts are shared.");
            if (tipo == Hola)
            {
                Aviso.A(c, Hola, 0, 0, Comun.Jugadores.MiId());
                Yo.Repetir();
                return;
            }
            // Quién lo manda lo dice la conexión, no el paquete: nadie puede avisar en nombre de otro.
            var suyo = Otros.PorConexion(c);
            if (suyo != null) de = suyo.Id;
            if (tipo is Cayo or Tiempo or Falta) Repartir(tipo, a, b, de, c);
        }
        if (tipo == Hola)
        {
            Yo.Repetir();
            return;
        }
        var o = Otros.Buscar(de);
        if (o == null) return;
        switch (tipo)
        {
            case Cayo: Otros.Cayo(o, a <= (byte)Causa.Golpe ? (Causa)a : Causa.Desconocida); break;
            case Tiempo:
                if (o.Caido) o.Hasta = Time.time + a;
                break;
            case Falta: Otros.Falta(o, Mathf.Min(a, 3), Mathf.Min(b, 3)); break;
        }
    }
#if PRUEBA
    internal static string Resumen =>
        $"invitado {SoyInvitado} anfitrión con mod {_anfitrionConMod} con mod [{string.Join(",", _conMod)}] saludos {_saludos}";
#endif
}

public class EventoRescate : Packets.NetEvent
{
    public override string Id => "RescueAlert_Aviso";
    private const byte Version = 2;
    private const int Largo = 4 + Comun.Jugadores.Largo;

    internal void AlAnfitrion(byte tipo, byte a, byte b, ulong de)
    {
        var e = NewPacket(Largo, GlobalTargets.OnlyServer);
        Escribir(e.Packet, tipo, a, b, de);
        Sale(e);
    }

    internal void A(uint con, byte tipo, byte a, byte b, ulong de)
    {
        var e = NewPacket(Largo, con);
        Escribir(e.Packet, tipo, a, b, de);
        Sale(e);
    }

    private static void Escribir(UdpPacket q, byte tipo, byte a, byte b, ulong de)
    {
        q.WriteByte(Version);
        q.WriteByte(tipo);
        q.WriteByte(a);
        q.WriteByte(b);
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
            byte tipo = q.ReadByte(), a = q.ReadByte(), b = q.ReadByte();
            Red.Llego(tipo, a, b, Comun.Jugadores.LeerFirma(q), con, invitado);
        }
        catch (Exception ex) { RLog.Warning("[Rescue] network: " + ex.Message); }
    }
}

/// <summary>El SDK no tiene en cuenta que un paquete propio se pierda en internet: el juego recibiría un paquete vacío y daría error.</summary>
[HarmonyLib.HarmonyPatch(typeof(BoltConnection), "PacketLost", new[] { typeof(Packet) })]
internal static class PaquetePerdido
{
    private static bool Prefix(Packet packet) => packet != null;
}
