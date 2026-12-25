// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// Une Compartido.cs con los paquetes del juego. Solo se le manda a quien tiene el mod: el invitado saluda primero.
using System;
using System.Collections.Generic;
using Bolt;
using RedLoader;
using SonsSdk.Networking;
using UdpKit;
using UnityEngine;
namespace Comun;

internal sealed class RedMod : Packets.NetEvent
{
    private readonly string _id;
    private float _prox;
    private bool _roto;
    internal Mando Mando;
    internal Eco Eco;
    private readonly HashSet<uint> _hay = new();
    public override string Id =>
    _id;
    internal RedMod(string id) { _id = id; }
    internal static bool Invitado => BoltNetwork.isClient;

    internal void Registrar()
    {
        try
        {
            Packets.Register(this);
            new HarmonyLib.Harmony(_id).Patch(HarmonyLib.AccessTools.Method(typeof(BoltConnection), "PacketLost", new[] { typeof(Packet) }), new HarmonyLib.HarmonyMethod(typeof(RedMod), nameof(Perdido)));
        }
        catch (Exception ex)
        {
            RLog.Warning($"[{_id}] red: {ex.Message}");
        }
    }

    /// <summary>El SDK no cuenta con que un paquete propio se pierda: el juego recibiría uno vacío y daría error.</summary>
    private static bool Perdido(Packet packet) => packet != null;

    internal void Cerrar()
    {
        Mando = null;
        Eco = null;
    }

    internal void AlAnfitrion(byte[] b) =>
        Sale(NewPacket(b.Length + 2, GlobalTargets.OnlyServer), b);
    internal void A(uint con, byte[] b) =>
    Sale(NewPacket(b.Length + 2, con), b);
#if PRUEBA
    /// <summary>En las pruebas los paquetes no salen: se guardan para repartirlos entre invitados simulados.</summary>
    internal List<(uint Con, byte[] B)> Captura;
#endif
    private void Sale(Packets.EventPacket e, byte[] b)
    {
        var q = e.Packet;
        q.WriteUShort((ushort)b.Length);
        foreach (byte x in b) q.WriteByte(x);
#if PRUEBA
        if (Captura != null)
        {
            Captura.Add((e.TargetConnectionId, b));
            return;
        }
#endif
        Send(e);
    }

    public override void Read(UdpPacket q, BoltConnection fromConnection)
    {
        try
        {
            int n = q.ReadUShort();
            if (n > 700 || !q.CanRead(n * 8))
                return;
            var b = new byte[n];
            for (int i = 0; i < n; i++)
                b[i] = q.ReadByte();
            if (BoltNetwork.isClient)
                Eco?.Llego(b);
            else if (fromConnection != null)
                Mando?.Llego(fromConnection.ConnectionId, b, Time.unscaledTimeAsDouble);
        }
        catch (System.IO.EndOfStreamException) { }
        catch (Exception ex)
        {
            if (!_roto)
            {
                _roto = true;
                RLog.Error($"[{_id}] red: {ex}");
            }
        }
    }

    internal void Paso()
    {
        double t = Time.unscaledTimeAsDouble;
        try
        {
            Eco?.Paso(t);
            if (Mando == null || Mando.Invitados == 0)
                return;
            Mando.Paso(t);
            if (Time.unscaledTime < _prox)
                return;
            _prox = Time.unscaledTime + 3f;
#if PRUEBA
            if (Captura != null) return;
#endif
            _hay.Clear();
            if (BoltNetwork.isRunning)
            {
                var l = BoltNetwork.clients.TryCast<Il2CppSystem.Collections.IEnumerable>().GetEnumerator();
                while (l.MoveNext())
                    _hay.Add(l.Current.Cast<BoltConnection>().ConnectionId);
            }
            foreach (uint c in new List<uint>(Mando.Conocidos))
                if (!_hay.Contains(c))
                    Mando.SeFue(c);
        }
        catch (Exception ex)
        {
            if (!_roto)
            {
                _roto = true;
                RLog.Error($"[{_id}] red: {ex}");
            }
        }
    }

    /// <summary>El nombre de quien manda por esta conexión, o null.</summary>
    internal static string NombreDe(uint con)
    {
        try
        {
            var l = PlayerTracker.Instance?.AllPlayerEntities;
            if (l != null)
                for (int i = 0; i < l.Count; i++)
                {
                    var e = l[i];
                    if (e != null && e.isAttached && !e.isOwner && e.source != null && e.source.ConnectionId == con)
                        return e.GetState<IPlayerState>()?.name?.Trim();
                }
        }
        catch { }
        return null;
    }

    /// <summary>Dónde están todos los jugadores, contándome.</summary>
    internal static void Jugadores(List<Vector3> r)
    {
        r.Clear();
        var y = TheForest.Utils.LocalPlayer.Transform;
        if (y != null)
            r.Add(y.position);
        try
        {
            if (!BoltNetwork.isRunning)
                return;
            var l = PlayerTracker.Instance?.AllPlayerEntities;
            if (l != null)
                for (int i = 0; i < l.Count; i++)
                {
                    var e = l[i];
                    if (e != null && e.isAttached && !e.isOwner)
                        r.Add(e.transform.position);
                }
        }
        catch { }
    }
}
