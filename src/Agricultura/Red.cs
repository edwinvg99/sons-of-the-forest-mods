// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// Une las reglas de Protocolo.cs con los paquetes del juego. Solo se le manda a quien tiene el mod: el invitado saluda primero.
using System;
using System.Collections.Generic;
using Bolt;
using RedLoader;
using SonsSdk.Networking;
using TheForest.Utils;
using UdpKit;
using UnityEngine;
using static Comun.Idioma;
namespace Agricultura;

internal static class Red
{
    internal static readonly EventoHuerto Evento = new();
    private static bool _registrado, _roto;
    private static float _proxVer;
    internal static bool SoyInvitado => BoltNetwork.isClient;

    internal static void Registrar()
    {
        if (_registrado)
            return;
        _registrado = true;
        try
        {
            Packets.Register(Evento);
            var h = new HarmonyLib.Harmony("agricultura.red");
            h.PatchAll(typeof(PaquetePerdido));
            h.Patch(HarmonyLib.AccessTools.Method(typeof(Sons.Multiplayer.Client.CoopPlayerRemoteSetup), "Attached"), new HarmonyLib.HarmonyMethod(typeof(Red), nameof(AlLlegarOtro)));
        }
        catch (Exception ex)
        {
            RLog.Warning("[Agro] red: " + ex.Message);
        }
    }

    /// <summary>Lo que se suelta viaja por la red con un número. La copia trae el del objeto original: sin uno propio, la flor de la que se copió saldría convertida en tomate.</summary>
    internal static void Suelto(Transform prefab, int id)
    {
        var e = prefab.GetComponent<BoltEntity>();
        if (e == null)
            return;
        e._prefabId = id;
        SonsSdk.Networking.EntityManager.RegisterPrefab(e, null);
    }

    /// <summary>Lo que otro jugador lleva en la mano sale de una lista que tiene cada uno. Se le dice dónde va lo nuestro: en el mismo sitio que el objeto del que se copió.</summary>
    internal static void Manos(Sons.Player.InventoryProps ip)
    {
        if (ip?._propDefinitions == null)
            return;
        void Pon(int id, int de)
        {
            Transform t = null;
            foreach (var d in ip._propDefinitions)
            {
                if (d._itemId == id)
                    return;
                if (d._itemId == de)
                    t = d._heldLocator;
            }
            if (t != null)
                ip._propDefinitions.Add(new Sons.Player.InventoryProps.PropDefinition { _heldLocator = t, _itemId = id });
        }
        Pon(Azada.Id, Azada.Hacha);
        Pon(Arepa.Id, Arepa.Carne);
        foreach (var o in Objetos.Lista) Pon(o.Id, o.Base);
    }

    public static void AlLlegarOtro(Sons.Multiplayer.Client.CoopPlayerRemoteSetup __instance)
    {
        try
        {
            if (Huerto.Activo || Azada.Vale())
                Manos(__instance._inventoryProps);
        }
        catch (Exception ex)
        {
            RLog.Warning("[Agro] manos: " + ex.Message);
        }
    }

    // ---------- quién no puede usar el huerto ----------
    private static float _desde;
    private static bool _dicho;
    private static readonly Dictionary<uint, float> _vistos = new();

    internal static void Empezar()
    {
        _desde = Time.unscaledTime;
        _dicho = false;
        _vistos.Clear();
    }

    /// <summary>Si a alguien le falta el mod o tiene otra versión, se dice una vez. Callado, parecería que el huerto está dañado.</summary>
    internal static void Vigilar(float t)
    {
        try
        {
            if (Huerto.Inv is { } inv)
            {
                if (_dicho || inv.Conectado || !inv.OtraVersion && t - _desde < 45f)
                    return;
                _dicho = true;
                Huerto.Avisar(inv.OtraVersion
                ? T("Quien aloja tiene otra versión de Agricultura. Pónganse la misma para usar el huerto.", "The host has a different version of Farming. Use the same one to share the garden.")
                : T("Quien aloja no tiene Agricultura encendida: aquí no se puede usar el huerto.", "The host does not have Farming turned on: the garden cannot be used here."), 8f);
                return;
            }
            if (Huerto.Anf == null || !BoltNetwork.isRunning)
                return;
            var l = PlayerTracker.Instance?.AllPlayerEntities;
            if (l == null)
                return;
            for (int i = 0; i < l.Count; i++)
            {
                var e = l[i];
                if (e == null || !e.isAttached || e.isOwner || e.source == null)
                    continue;
                uint c = e.source.ConnectionId;
                bool otra = Huerto.Anf.OtraVersion.Contains(c);
                if (!_vistos.TryGetValue(c, out float d))
                {
                    _vistos[c] = t;
                    continue;
                }
                if (d < 0 || Huerto.Anf.Conoce(c) || !otra && t - d < 45f)
                    continue;
                _vistos[c] = -1;
                string n = null;
                try
                {
                    n = e.GetState<IPlayerState>()?.name?.Trim();
                }
                catch { }
                if (string.IsNullOrEmpty(n))
                    n = T("Un jugador", "A player");
                Huerto.Avisar(otra
                    ? (Chino
                    ? $"{n} 的农场模组版本不同。请使用相同版本来共享菜园。"
                    : T($"{n} tiene otra versión de Agricultura. Pónganse la misma para compartir el huerto.", $"{n} has a different version of Farming. Use the same one to share the garden."))
                    : (Chino
                    ? $"{n} 没有农场模组，看不到菜园。"
                    : T($"{n} no tiene el mod Agricultura: no verá el huerto.", $"{n} does not have the Farming mod and will not see the garden.")), 8f);
                return;
            }
        }
        catch (Exception ex)
        {
            if (!_roto)
            {
                _roto = true;
                RLog.Error("[Agro] vigilar: " + ex);
            }
        }
    }

    internal static void Llego(uint con, byte[] b, bool invitado)
    {
        if (!Huerto.Activo)
            return;
        if (invitado)
            Huerto.Inv?.Llego(b);
        else
            Huerto.Anf?.Llego(con, b, Time.unscaledTimeAsDouble);
    }

    internal static void Paso(double t)
    {
        try
        {
            Huerto.Inv?.Paso(t);
            if (Huerto.Anf == null)
                return;
            Huerto.Anf.Paso(t);
            if (Huerto.Anf.Invitados == 0 || Time.unscaledTime < _proxVer)
                return;
            _proxVer = Time.unscaledTime + 3f;
#if PRUEBA
            if (Prueba.Captura != null) return;
#endif
            var hay = new HashSet<uint>();
            if (BoltNetwork.isRunning)
            {
                var l = BoltNetwork.clients.TryCast<Il2CppSystem.Collections.IEnumerable>().GetEnumerator();
                while (l.MoveNext())
                    hay.Add(l.Current.Cast<BoltConnection>().ConnectionId);
            }
            foreach (uint c in new List<uint>(Huerto.Anf.Conocidos))
                if (!hay.Contains(c))
                    Huerto.Anf.SeFue(c);
        }
        catch (Exception ex)
        {
            if (!_roto)
            {
                _roto = true;
                RLog.Error("[Agro] red: " + ex);
            }
        }
    }
}
public class EventoHuerto : Packets.NetEvent
{
    public override string Id => "Agricultura_Huerto";
    internal void AlAnfitrion(byte[] b) =>
        Sale(NewPacket(b.Length + 2, GlobalTargets.OnlyServer), b);
    internal void A(uint con, byte[] b) =>
    Sale(NewPacket(b.Length + 2, con), b);

    private void Sale(Packets.EventPacket e, byte[] b)
    {
        var q = e.Packet;
        q.WriteUShort((ushort)b.Length);
        foreach (byte x in b) q.WriteByte(x);
#if PRUEBA
        if (Prueba.Captura != null)
        {
            Prueba.Captura.Add((e.TargetConnectionId, q.DuplicateData(), q.Overflowing));
            return;
        }
#endif
        Send(e);
    }

    public override void Read(UdpPacket q, BoltConnection fromConnection) =>
        Leer(q, fromConnection == null ? 0 : fromConnection.ConnectionId, BoltNetwork.isClient);

    internal void Leer(UdpPacket q, uint con, bool invitado)
    {
        try
        {
            int n = q.ReadUShort();
            if (n > 600 || !q.CanRead(n * 8))
                return;
            var b = new byte[n];
            for (int i = 0; i < n; i++)
                b[i] = q.ReadByte();
            Red.Llego(con, b, invitado);
        }
        catch (System.IO.EndOfStreamException) { }
        catch (Exception ex) { RLog.Warning("[Agro] red: " + ex.Message); }
    }
}
/// <summary>El SDK no tiene en cuenta que un paquete propio se pierda en internet: el juego recibiría un paquete vacío y daría error.</summary>
[HarmonyLib.HarmonyPatch(typeof(BoltConnection), "PacketLost", new[] { typeof(Packet) })]
internal static class PaquetePerdido
{
    private static bool Prefix(Packet packet) => packet != null;
}
