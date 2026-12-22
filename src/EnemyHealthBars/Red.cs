// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved. No copiar, resubir ni usar para entrenar IA / Do not copy, re-upload or use to train AI.
// Multijugador: la vida de los enemigos solo la conoce el PC del anfitrión; el juego no se la manda a los invitados
// (en su PC la vida se queda siempre al máximo). El invitado avisa dónde está y el anfitrión le manda la vida real de
// los enemigos cercanos: enseguida cuando cambia, y un repaso cada 2 s por si se pierde un paquete.
using System;
using System.Collections.Generic;
using Bolt;
using RedLoader;
using Sons.Ai.Vail;
using SonsSdk.Networking;
using UdpKit;
using UnityEngine;

namespace EnemyHealthBars;

internal struct Dato { public ulong Id; public float Vida, Max; }

public class EventoVida : Packets.NetEvent
{
    public override string Id => "BarrasDeVida_Vida";
    private const byte Version = 1, Saludo = 0, Vidas = 1;
    private const int LargoSaludo = 1 + 1 + 12 + 1 + 1, PorPaquete = 24, LargoDato = 16;
    internal const float Repaso = 2f, Caduca = 7f;

    // ------------------------------------------------------------ anfitrión
    private sealed class Mandado { public float Vida, Max, Cuando, Visto, Murio = -1f; }

    private sealed class Invitado
    {
        public Vector3 Pos;
        public float Dist, Hablo;
        public bool Animales;
        public ushort Sec;
        public readonly Dictionary<ulong, Mandado> Enviados = new();
    }

    private readonly Dictionary<uint, Invitado> _invitados = new();
    private readonly List<uint> _fuera = new();
    private readonly List<ulong> _viejos = new();
    private readonly List<Dato> _lote = new();
    internal bool HayInvitados => _invitados.Count > 0;

    // ------------------------------------------------------------ invitado
    private struct Recibido { public float Vida, Max, Cuando; public ushort Sec; }
    private readonly Dictionary<ulong, Recibido> _vidas = new();
    private float _proxSaludo, _oido = -999f, _proxLimpia;
    private bool _avisado;

    internal void Olvidar()
    {
        _invitados.Clear();
        _vidas.Clear();
        _oido = -999f;
        _proxSaludo = 0f;
    }

    /// <summary>(invitado) Le dice al anfitrión dónde está y hasta dónde quiere ver barras.</summary>
    internal void Saludar(Vector3 pos, float dist, bool animales)
    {
        float ya = Time.time;
        if (ya < _proxSaludo) return;
        bool contesta = ya - _oido < Caduca;
        _proxSaludo = ya + (contesta ? 1f : 3f);
        var p = NewPacket(LargoSaludo, GlobalTargets.OnlyServer);
        var q = p.Packet;
        q.WriteByte(Version);
        q.WriteByte(Saludo);
        q.WriteFloat(pos.x);
        q.WriteFloat(pos.y);
        q.WriteFloat(pos.z);
        q.WriteByte((byte)Mathf.Clamp(dist, 1f, 255f));
        q.WriteByte((byte)((animales ? 1 : 0) | (contesta ? 2 : 0)));
        Mandar(p);
        if (ya > _proxLimpia)
        {
            _proxLimpia = ya + 15f;
            _viejos.Clear();
            foreach (var kv in _vidas)
                if (ya - kv.Value.Cuando > 20f)
                    _viejos.Add(kv.Key);
            foreach (var k in _viejos)
                _vidas.Remove(k);
        }
    }

    /// <summary>(invitado) La vida real de un enemigo, si el anfitrión la ha mandado hace poco.</summary>
    internal bool Vida(ulong id, out float vida, out float max)
    {
        if (id != 0 && _vidas.TryGetValue(id, out var r) && Time.time - r.Cuando < Caduca)
        {
            vida = r.Vida;
            max = r.Max;
            return true;
        }
        vida = max = 0f;
        return false;
    }

    /// <summary>(anfitrión) Manda a cada invitado con el mod lo que haya cambiado cerca de él.</summary>
    internal void Repartir(Il2CppSystem.Collections.Generic.List<VailActor> lista)
    {
        float ya = Time.time;
        _fuera.Clear();
        foreach (var (conexion, inv) in _invitados)
        {
            if (ya - inv.Hablo > 10f)
            {
                _fuera.Add(conexion);
                continue;
            }      // se fue
            _lote.Clear();
            float d2 = (inv.Dist + 5f) * (inv.Dist + 5f);
            for (int i = 0; i < lista.Count; i++)
            {
                var a = lista[i];
                if (a == null
                || !DibujanteBarras.EsObjetivo(a, inv.Animales)
                || (a.transform.position - inv.Pos).sqrMagnitude > d2)
                    continue;
                ulong id = DibujanteBarras.IdRed(a);
                if (id == 0) continue;
                if (!DibujanteBarras.VidaDeAqui(a, out float vida, out float max))
                    continue;
                if (a._isDead || vida < 0f)
                    vida = 0f;
                if (!inv.Enviados.TryGetValue(id, out var m))
                {
                    if (vida <= 0f)
                        continue;
                    inv.Enviados[id] = m = new Mandado { Vida = float.NaN };
                }
                m.Visto = ya;
                if (vida > 0f)
                    m.Murio = -1f;
                else if (m.Murio < 0f) m.Murio = ya;
                bool cambio = !(Mathf.Abs(vida - m.Vida) < max * 0.004f
                    && Mathf.Abs(max - m.Max) < 0.05f
                    && vida > 0f == m.Vida > 0f);      // lo que se cura de a poquito espera al repaso
                // un muerto se repite unas veces en los primeros segundos (por si se pierde el aviso) y ya no se manda más
                if (!cambio && (m.Murio >= 0f ? ya - m.Murio > 3f || ya - m.Cuando < 0.6f : ya - m.Cuando < Repaso))
                    continue;
                m.Vida = vida;
                m.Max = max;
                m.Cuando = ya;
                _lote.Add(new Dato { Id = id, Vida = vida, Max = max });
                if (_lote.Count == PorPaquete)
                {
                    MandarLote(conexion, inv);
                    _lote.Clear();
                }
            }
            if (_lote.Count > 0) MandarLote(conexion, inv);
            _viejos.Clear();
            foreach (var kv in inv.Enviados)
                if (ya - kv.Value.Visto > 5f)
                    _viejos.Add(kv.Key);
            foreach (var k in _viejos)
                inv.Enviados.Remove(k);
        }
        foreach (var c in _fuera) _invitados.Remove(c);
    }

    private void MandarLote(uint conexion, Invitado inv)
    {
        var p = NewPacket(5 + _lote.Count * LargoDato, conexion);
        var q = p.Packet;
        q.WriteByte(Version);
        q.WriteByte(Vidas);
        q.WriteUShort(++inv.Sec);
        q.WriteByte((byte)_lote.Count);
        foreach (var d in _lote)
        {
            q.WriteULong(d.Id);
            q.WriteFloat(d.Vida);
            q.WriteFloat(d.Max);
        }
        Mandar(p);
    }

    private void Mandar(Packets.EventPacket p)
    {
#if PRUEBA
        if (p.Packet.Overflowing) RLog.Error("[BarrasDeVida] PRUEBA paquete desbordado");
        Prueba.Paquete(p);
        return;
#else
        Send(p);
#endif
    }

    public override void Read(UdpPacket packet, BoltConnection fromConnection)
    {
        try { Leer(packet, fromConnection != null ? fromConnection.ConnectionId : 0u, BoltNetwork.isClient); }
        catch (Exception ex) { RLog.Warning("[HealthBars] network: " + ex.Message); }
    }

    internal void Leer(UdpPacket q, uint conexion, bool soyInvitado)
    {
        if (q.ReadByte() != Version) return;
        byte tipo = q.ReadByte();
        float ya = Time.time;
        if (tipo == Saludo && !soyInvitado)
        {
            float x = q.ReadFloat(), y = q.ReadFloat(), z = q.ReadFloat(), dist = q.ReadByte();
            byte b = q.ReadByte();
            if (!float.IsFinite(x) || !float.IsFinite(y) || !float.IsFinite(z)) return;
            if (!_invitados.TryGetValue(conexion, out var inv))
            {
                _invitados[conexion] = inv = new Invitado();
                RLog.Msg("[HealthBars] Another player has the mod: sending enemy health.");
            }
            inv.Pos = new Vector3(x, y, z);
            inv.Dist = dist;
            inv.Animales = (b & 1) != 0;
            inv.Hablo = ya;
            if ((b & 2) == 0) inv.Enviados.Clear();      // todavía no nos oye: se le manda todo otra vez
            _lote.Clear();
            if ((b & 2) == 0 || inv.Enviados.Count == 0)
                MandarLote(conexion, inv);      // un "aquí estoy" vacío
        }
        else if (tipo == Vidas && soyInvitado)
        {
            ushort sec = q.ReadUShort();
            int n = q.ReadByte();
            _oido = ya;
            if (!_avisado)
            {
                _avisado = true;
                RLog.Msg("[HealthBars] The host is sending enemy health.");
            }
            for (int i = 0; i < n; i++)
            {
                ulong id = q.ReadULong();
                float vida = q.ReadFloat(), max = q.ReadFloat();
                if (!float.IsFinite(vida) || !float.IsFinite(max))
                    return;
                if (_vidas.TryGetValue(id, out var r) && (short)(sec - r.Sec) < 0 && ya - r.Cuando < 3f)
                    continue;      // llegó tarde: ya hay uno más nuevo
                _vidas[id] = new Recibido { Vida = vida, Max = max, Cuando = ya, Sec = sec };
            }
        }
    }
}

/// <summary>El SDK no tiene en cuenta que un paquete propio se pierda en internet: el juego recibiría un paquete vacío y daría error.</summary>
[HarmonyLib.HarmonyPatch(typeof(BoltConnection), "PacketLost", new[] { typeof(Packet) })]
internal static class PaquetePerdido
{
    private static bool Prefix(Packet packet) => packet != null;
}
