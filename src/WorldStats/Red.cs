// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved. No copiar, resubir ni usar para entrenar IA / Do not copy, re-upload or use to train AI.
// Mientras alguien tiene el panel abierto pide los datos cada 2 segundos; los demás contestan con los suyos (y el anfitrión, con los del mundo).
// Con el panel cerrado no viaja nada, salvo el saludo del invitado al entrar.
// Solo se le manda a quien tiene el mod: el invitado saluda, el anfitrión contesta y reparte. A los demás no les llega nada.
using System;
using Math = System.Math;
using System.Collections.Generic;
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
    private const byte Version = 2, Pedido = 1, DeJugador = 2, DeMundo = 3, DeVivos = 4, Hola = 5;
    private const int MaxTipos = 60;
    private static readonly Jugador _mio = new() { Yo = true }, _paso = new();
    private static float _ultimaRespuesta = -9f, _mundoLeido = -9f;
    private static readonly Dictionary<uint, float> _conMod = new();      // (anfitrión) quién tiene el mod y cuándo pidió datos por última vez
    private static bool _anfitrionConMod;
    private static int _saludos;
    private static float _proxSaludo;      // (invitado)

    private static bool EnRed
    {
        get
        {
#if PRUEBA
            if (Prueba.Captura != null) return true;
#endif
            return BoltNetwork.isRunning && !BoltNetwork.IsSinglePlayer;
        }
    }

    internal static void Olvidar()
    {
        _conMod.Clear();
        _anfitrionConMod = false;
        _saludos = 0;
        _proxSaludo = 0f;
    }

    /// <summary>Una comparación por cuadro. El invitado saluda unas pocas veces; si el anfitrión no tiene el mod, deja de insistir.</summary>
    internal static void Saludar()
    {
        float ya = Time.unscaledTime;
        if (ya < _proxSaludo) return;
        _proxSaludo = ya + 6f;
        if (!EnRed)
        {
            if (_saludos > 0 || _conMod.Count > 0) Olvidar();
            return;
        }
        if (!Datos.Invitado || _anfitrionConMod || _saludos >= 4 || Datos.MiId() == 0) return;
        _saludos++;
        Aviso(Hola, null);
    }

    internal static void Pedir()
    {
        if (!EnRed) return;
        if (Datos.Invitado)
        {
            if (_anfitrionConMod)
                Aviso(Pedido, null);
        }
        else
            foreach (uint c in _conMod.Keys)
                Aviso(Pedido, c);
    }

    /// <summary>Sin conexión = al anfitrión.</summary>
    private static Packets.EventPacket Nuevo(int largo, byte tipo, uint? a)
    {
        var e = a is uint c ? Canal.NewPacket(largo, c) : Canal.NewPacket(largo, GlobalTargets.OnlyServer);
        e.Packet.WriteByte(Version);
        e.Packet.WriteByte(tipo);
        return e;
    }

    private static void Aviso(byte tipo, uint? a) => Canal.Enviar(Nuevo(2, tipo, a));

    private static void MandarJugador(Jugador j, uint? a)
    {
        var e = Nuevo(2 + 8 + 12 + 7 + 1 + 4, DeJugador, a);
        Escribir(e.Packet, j);
        Canal.Enviar(e);
    }

    private static bool LeerMio()
    {
        if (LocalPlayer._instance == null || LocalPlayer.Vitals == null)
            return false;
        Datos.LeerMio(_mio);
        _mio.Id = Datos.MiId();
#if PRUEBA
        if (_mio.Id == 0) _mio.Id = 1;
#endif
        return _mio.Id != 0;
    }

    private static void MandarMundo(uint a)
    {
        if (Time.unscaledTime - _mundoLeido > 1f)
        {
            _mundoLeido = Time.unscaledTime;
            Datos.LeerMundo();
        }
        if (!Datos.M.Hay)
            return;
        int n = Math.Min(Datos.M.Muertes.Count, MaxTipos);
        var e = Nuevo(2 + 10 + 9 + 1 + n * 5, DeMundo, a);
        Escribir(e.Packet, Datos.M, n);
        Canal.Enviar(e);
        int v = Math.Min(Datos.M.Vivos.Count, MaxTipos), s = Math.Min(Datos.M.Sitios.Count, MaxTipos);
        e = Nuevo(2 + 4 + 2 + (v + s) * 3, DeVivos, a);
        EscribirVivos(e.Packet, Datos.M, v, s);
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
        if (Prueba.Captura != null)
        {
            Prueba.Captura.Add((e.TargetConnectionId, e.Packet.DuplicateData()));
            return;
        }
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

    private static void Leer(UdpPacket q, Jugador j)
    {
        j.Id = q.ReadULong();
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
    }

    private static void Guardar(Jugador de)
    {
        var j = Datos.Jugadores.FirstOrDefault(x => !x.Yo && x.Id == de.Id);
        if (j == null || de.Id == Datos.MiId())
            return;
        j.Vida = de.Vida;
        j.VidaMax = de.VidaMax;
        j.Fuerza = de.Fuerza;
        j.Comidas = de.Comidas;
        j.Fabricados = de.Fabricados;
        j.FavoritaVeces = de.FavoritaVeces;
        j.Energia = de.Energia;
        j.Comida = de.Comida;
        j.Agua = de.Agua;
        j.Descanso = de.Descanso;
        j.SubeFuerza = de.SubeFuerza;
        j.Armadura = de.Armadura;
        j.Lugar = de.Lugar;
        j.Frio = de.Frio;
        j.Enfermo = de.Enfermo;
        j.Favorita = de.Favorita;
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

    public override void Read(UdpPacket q, BoltConnection fromConnection) =>
        Leer(q, fromConnection == null ? null : fromConnection.ConnectionId);

    internal static void Leer(UdpPacket q, uint? con)
    {
        try
        {
            if (q.ReadByte() != Version) return;
            byte tipo = q.ReadByte();
            if (Datos.Invitado)
                DelAnfitrion(q, tipo);
            else if (con is uint c) DeInvitado(q, tipo, c);
        }
        catch (Exception ex) { RLog.Warning("[Stats] network: " + ex.Message); }
    }

    private static void DelAnfitrion(UdpPacket q, byte tipo)
    {
        _anfitrionConMod = true;
        switch (tipo)
        {
            case Pedido:
                if (Time.unscaledTime - _ultimaRespuesta >= 1f && LeerMio())
                {
                    _ultimaRespuesta = Time.unscaledTime;
                    MandarJugador(_mio, null);
                }
                break;
            case DeJugador:
                Leer(q, _paso);
                Guardar(_paso);
                break;
            case DeMundo: Leer(q, Datos.M); break;
            case DeVivos: LeerVivos(q, Datos.M); break;
        }
    }

    private static void DeInvitado(UdpPacket q, byte tipo, uint c)
    {
        float ya = Time.unscaledTime;
        if (_conMod.TryAdd(c, -99f)) RLog.Msg("[Stats] A player with the mod joined.");
        switch (tipo)
        {
            case Hola: Aviso(Hola, c); break;
            case Pedido:
                if (ya - _conMod[c] < 1f) break;
                _conMod[c] = ya;
                if (LeerMio()) MandarJugador(_mio, c);
                MandarMundo(c);
                foreach (uint o in _conMod.Keys) if (o != c) Aviso(Pedido, o);
                break;
            case DeJugador:
                Leer(q, _paso);
                ulong id = QuienEs(c);
                if (id == 0)
                    break;
                _paso.Id = id;      // quién lo manda lo dice la conexión, no el paquete
                Guardar(_paso);
                foreach (var o in _conMod)
                    if (o.Key != c && ya - o.Value < 5f)
                        MandarJugador(_paso, o.Key);
                break;
        }
    }

    private static ulong QuienEs(uint c)
    {
#if PRUEBA
        if (Prueba.Conexiones.TryGetValue(c, out ulong f)) return f;
#endif
        var todos = PlayerTracker.Instance?.AllPlayerEntities;
        if (todos == null) return 0;
        for (int i = 0; i < todos.Count; i++)
        {
            var e = todos[i];
            if (e == null || !e.isAttached || e.isOwner)
                continue;
            var s = e.source;
            if (s != null && s.ConnectionId == c)
                return e.networkId.Packed;
        }
        return 0;
    }
#if PRUEBA
    internal static string Resumen =>
        $"invitado {Datos.Invitado} anfitrión con mod {_anfitrionConMod} saludos {_saludos} con mod [{string.Join(",", _conMod.Keys)}]";

    internal static byte[] Bytes(byte tipo, Jugador j)
    {
        var g = Prueba.Captura;
        Prueba.Captura = new();
        if (j == null)
            Aviso(tipo, null);
        else
            MandarJugador(j, null);
        var d = Prueba.Captura[0].datos;
        Prueba.Captura = g;
        return d;
    }

    internal static void Repetir()
    {
        foreach (uint c in _conMod.Keys.ToList())
            _conMod[c] = -99f;
        _ultimaRespuesta = -9f;
        _proxSaludo = 0f;
    }
#endif
}

/// <summary>El SDK no tiene en cuenta que un paquete propio se pierda en internet: el juego recibiría un paquete vacío y daría error.</summary>
[HarmonyLib.HarmonyPatch(typeof(BoltConnection), "PacketLost", new[] { typeof(Packet) })]
internal static class PaquetePerdido
{
    private static bool Prefix(Packet packet) => packet != null;
}
