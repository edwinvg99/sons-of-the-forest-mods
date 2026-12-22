// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved. No copiar, resubir ni usar para entrenar IA / Do not copy, re-upload or use to train AI.
// Mientras alguien tiene el panel abierto pide los datos cada 2 segundos; el otro contesta con los suyos (y el anfitrión, con los del mundo).
// Con el panel cerrado no viaja nada.
using System;
using Math = System.Math;
using System.Linq;
using Bolt;
using RedLoader;
using SonsSdk.Networking;
using TheForest.Utils;
using UdpKit;
using UnityEngine;

namespace WorldStats;

public class Red : Packets.NetEvent
{
    internal static readonly Red Canal = new();
    public override string Id => "Estadisticas_Datos";
    private const byte Version = 1, Pedido = 1, DeJugador = 2, DeMundo = 3, DeVivos = 4;
    private const int MaxTipos = 60;
    private static readonly Jugador _mio = new() { Yo = true };
    private static float _ultimaRespuesta = -9f;

    internal static void Pedir()
    {
#if !PRUEBA
        if (!BoltNetwork.isRunning || BoltNetwork.IsSinglePlayer) return;
#endif
        var e = Canal.NewPacket(2, GlobalTargets.Others);
        e.Packet.WriteByte(Version);
        e.Packet.WriteByte(Pedido);
        Canal.Enviar(e);
    }

    private static void Contestar()
    {
        if (LocalPlayer._instance == null
            || LocalPlayer.Vitals == null
            || Time.unscaledTime - _ultimaRespuesta < 1f)
            return;
        _ultimaRespuesta = Time.unscaledTime;
        Datos.LeerMio(_mio);
        _mio.Id = Datos.MiId();
#if PRUEBA
        if (_mio.Id == 0) _mio.Id = 1;
#endif
        if (_mio.Id == 0) return;
        var e = Canal.NewPacket(2 + 8 + 12 + 7 + 1 + 4, GlobalTargets.Others);
        e.Packet.WriteByte(Version);
        e.Packet.WriteByte(DeJugador);
        Escribir(e.Packet, _mio);
        Canal.Enviar(e);
        if (Datos.Invitado) return;
        Datos.LeerMundo();
        if (!Datos.M.Hay) return;
        int n = Math.Min(Datos.M.Muertes.Count, MaxTipos);
        e = Canal.NewPacket(2 + 10 + 9 + 1 + n * 5, GlobalTargets.Others);
        e.Packet.WriteByte(Version);
        e.Packet.WriteByte(DeMundo);
        Escribir(e.Packet, Datos.M, n);
        Canal.Enviar(e);
        int a = Math.Min(Datos.M.Vivos.Count, MaxTipos), b = Math.Min(Datos.M.Sitios.Count, MaxTipos);
        e = Canal.NewPacket(2 + 4 + 2 + (a + b) * 3, GlobalTargets.Others);
        e.Packet.WriteByte(Version);
        e.Packet.WriteByte(DeVivos);
        EscribirVivos(e.Packet, Datos.M, a, b);
        Canal.Enviar(e);
    }

    private void Enviar(Packets.EventPacket e)
    {
        if (e.Packet.Overflowing)
        {
            RLog.Warning("[Stats] packet overflow");
            return;
        }
#if PRUEBA
        if (Prueba.Paquete(e)) return;
#endif
        Send(e);
    }

    internal static void Escribir(UdpPacket q, Jugador j)
    {
        q.WriteULong(j.Id);
        foreach (var s in new[] { j.Vida, j.VidaMax, j.Fuerza, j.Comidas, j.Fabricados, j.FavoritaVeces })
            q.WriteUShort(s);
        foreach (var b in new[] { j.Energia, j.Comida, j.Agua, j.Descanso, j.SubeFuerza, j.Armadura, j.Lugar, (byte)((j.Frio ? 1 : 0) | (j.Enfermo ? 2 : 0)) })
            q.WriteByte(b);
        q.WriteInt(j.Favorita);
    }

    private static void Leer(UdpPacket q)
    {
        ulong id = q.ReadULong();
        var j = Datos.Jugadores.FirstOrDefault(x => !x.Yo && x.Id == id);
        if (j == null || id == Datos.MiId())
            return;
        j.Vida = q.ReadUShort();
        j.VidaMax = q.ReadUShort();
        j.Fuerza = q.ReadUShort();
        j.Comidas = q.ReadUShort();
        j.Fabricados = q.ReadUShort();
        j.FavoritaVeces = q.ReadUShort();
        j.Energia = q.ReadByte();
        j.Comida = q.ReadByte();
        j.Agua = q.ReadByte();
        j.Descanso = q.ReadByte();
        j.SubeFuerza = q.ReadByte();
        j.Armadura = q.ReadByte();
        j.Lugar = q.ReadByte();
        byte b = q.ReadByte();
        j.Frio = (b & 1) != 0;
        j.Enfermo = (b & 2) != 0;
        j.Favorita = q.ReadInt();
        j.ConDatos = true;
        j.Llego = Time.unscaledTime;
    }

    internal static void Escribir(UdpPacket q, Mundo m, int n)
    {
        foreach (var s in new[] { m.Arboles, m.Aldeas, m.MejorDia, m.MejorDiaMuertes, (ushort)(m.UltimaVezHoras + 1) })
            q.WriteUShort(s);
        foreach (var b in new[] { m.Enojo, m.Armadura, m.PorDias, m.PorMuertes, m.PorArboles, m.PorAldeas, m.Kelvin, m.Virginia, m.Confianza, (byte)n })
            q.WriteByte(b);
        for (int i = 0; i < n; i++)
        {
            q.WriteByte(m.Muertes[i].Tipo);
            q.WriteUShort(m.Muertes[i].Total);
            q.WriteUShort(m.Muertes[i].Hoy);
        }
    }

    internal static void Leer(UdpPacket q, Mundo m)
    {
        m.Arboles = q.ReadUShort();
        m.Aldeas = q.ReadUShort();
        m.MejorDia = q.ReadUShort();
        m.MejorDiaMuertes = q.ReadUShort();
        m.UltimaVezHoras = (short)(q.ReadUShort() - 1);
        m.Enojo = q.ReadByte();
        m.Armadura = q.ReadByte();
        m.PorDias = q.ReadByte();
        m.PorMuertes = q.ReadByte();
        m.PorArboles = q.ReadByte();
        m.PorAldeas = q.ReadByte();
        m.Kelvin = q.ReadByte();
        m.Virginia = q.ReadByte();
        m.Confianza = q.ReadByte();
        int n = Math.Min(q.ReadByte(), (byte)MaxTipos);
        m.Muertes.Clear();
        for (int i = 0; i < n; i++)
            m.Muertes.Add(new Muerte { Tipo = q.ReadByte(), Total = q.ReadUShort(), Hoy = q.ReadUShort() });
        m.Hay = true;
    }

    private static void EscribirVivos(UdpPacket q, Mundo m, int a, int b)
    {
        q.WriteByte(m.AldeasVivas);
        q.WriteByte(m.AldeasTotal);
        q.WriteUShort(m.EnAldeas);
        q.WriteByte((byte)a);
        q.WriteByte((byte)b);
        for (int i = 0; i < a; i++)
        {
            q.WriteByte(m.Vivos[i].Tipo);
            q.WriteUShort(m.Vivos[i].Total);
        }
        for (int i = 0; i < b; i++)
        {
            q.WriteByte(m.Sitios[i].Tipo);
            q.WriteUShort(m.Sitios[i].Total);
        }
    }

    internal static void LeerVivos(UdpPacket q, Mundo m)
    {
        m.AldeasVivas = q.ReadByte();
        m.AldeasTotal = q.ReadByte();
        m.EnAldeas = q.ReadUShort();
        int a = Math.Min(q.ReadByte(), (byte)MaxTipos), b = Math.Min(q.ReadByte(), (byte)MaxTipos);
        m.Vivos.Clear();
        m.Sitios.Clear();
        for (int i = 0; i < a; i++)
            m.Vivos.Add(new Cuenta { Tipo = q.ReadByte(), Total = q.ReadUShort() });
        for (int i = 0; i < b; i++)
            m.Sitios.Add(new Cuenta { Tipo = q.ReadByte(), Total = q.ReadUShort() });
    }

    public override void Read(UdpPacket q, BoltConnection fromConnection)
    {
        try
        {
            if (q.ReadByte() != Version) return;
            switch (q.ReadByte())
            {
                case Pedido:
                    Contestar();
                    break;
                case DeJugador:
                    Leer(q);
                    break;
                case DeMundo:
                    if (Datos.Invitado)
                        Leer(q, Datos.M);
                    break;
                case DeVivos:
                    if (Datos.Invitado)
                        LeerVivos(q, Datos.M);
                    break;
            }
        }
        catch (Exception ex) { RLog.Warning("[Stats] network: " + ex.Message); }
    }
#if PRUEBA
    internal static void ProbarPedido()
    {
        _ultimaRespuesta = -9f;
        Contestar();
    }

    internal static void ProbarJugador(UdpPacket q) => Leer(q);
#endif
}

/// <summary>El SDK no tiene en cuenta que un paquete propio se pierda en internet: el juego recibiría un paquete vacío y daría error.</summary>
[HarmonyLib.HarmonyPatch(typeof(BoltConnection), "PacketLost", new[] { typeof(Packet) })]
internal static class PaquetePerdido
{
    private static bool Prefix(Packet packet) => packet != null;
}
