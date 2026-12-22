// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved. No copiar, resubir ni usar para entrenar IA / Do not copy, re-upload or use to train AI.
// Multijugador: cada quien maneja SU Candy en su PC y manda solo el estado (posición, rumbo, postura, ánimo...),
// 10 veces por segundo si se mueve y una por segundo si está quieta. El otro PC la dibuja con su propio modelo.
// Solo se manda a quien también tiene el mod: el anfitrión recuerda quién le habló y reparte.
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.Json;
using Bolt;
using RedLoader;
using SonsSdk.Networking;
using TheForest.Utils;
using UdpKit;
using UnityEngine;

namespace DogCompanion;

internal class EstadoCandy
{
    public const byte Version = 1;
    public const int Largo = 1 + 4 + 8 + 2 + 1 + 12 + 2 + 1 + 2 + 2 + 1 + 2 + 1 + 2 + 1 + 24 + 4 + 1 + 1;
    public uint Mundo;
    public ulong Dueno;
    public ushort Sec;      // Mundo: qué partida es (lo dice el anfitrión)
    public bool Existe, EnAire, Alerta;
    public Vector3 Pos;
    public float Yaw, Pitch, Vel, Vy, MiraX, MiraY, Meneo, Jadeo;
    public Postura Postura;
    public byte Voz, Voces;
    public string Nombre = "";
    public int EnBoca;
    public byte Pelaje, Collar;      // desde la 2.1: qué objeto lleva en la boca y su pelaje

    public void Escribir(UdpPacket p)
    {
        p.WriteByte(Version);
        p.WriteUInt(Mundo);
        p.WriteULong(Dueno);
        p.WriteUShort(Sec);
        p.WriteByte((byte)((Existe ? 1 : 0) | (EnAire ? 2 : 0) | (Alerta ? 4 : 0) | 8 | 16));      // 16: y de último el color del collar, desde la 2.2. 8: al final viene lo de la 2.1 (las versiones viejas no lo leen y siguen funcionando)
        p.WriteFloat(Pos.x);
        p.WriteFloat(Pos.y);
        p.WriteFloat(Pos.z);
        p.WriteUShort((ushort)(Mathf.Repeat(Yaw, 360f) / 360f * 65535f));
        p.WriteByte((byte)Mathf.Clamp(Pitch + 64f, 0f, 255f));
        p.WriteShort((short)Mathf.Clamp(Vel * 100f, -32000f, 32000f));
        p.WriteShort((short)Mathf.Clamp(Vy * 100f, -32000f, 32000f));
        p.WriteByte((byte)Postura);
        p.WriteByte((byte)Mathf.Clamp(MiraX + 100f, 0f, 255f));
        p.WriteByte((byte)Mathf.Clamp(MiraY + 100f, 0f, 255f));
        p.WriteByte((byte)((int)(Mathf.Clamp01(Meneo) * 15f) | ((int)(Mathf.Clamp01(Jadeo) * 15f) << 4)));
        p.WriteByte(Voz);
        p.WriteByte(Voces);
        var n = Encoding.UTF8.GetBytes(Nombre ?? "");
        int l = System.Math.Min(n.Length, 24);
        while (l > 0 && l < n.Length && (n[l] & 0xC0) == 0x80) l--;      // no cortar una tilde por la mitad
        p.WriteByte((byte)l);
        for (int i = 0; i < l; i++) p.WriteByte(n[i]);
        p.WriteInt(EnBoca);
        p.WriteByte(Pelaje);
        p.WriteByte(Collar);
    }

    public static EstadoCandy Leer(UdpPacket p)
    {
        if (p.ReadByte() != Version) return null;
        var e = new EstadoCandy { Mundo = p.ReadUInt(), Dueno = p.ReadULong(), Sec = p.ReadUShort() };
        byte b = p.ReadByte();
        bool nuevo = (b & 8) != 0, collar = (b & 16) != 0;
        e.Existe = (b & 1) != 0;
        e.EnAire = (b & 2) != 0;
        e.Alerta = (b & 4) != 0;
        float x = p.ReadFloat(), y = p.ReadFloat(), z = p.ReadFloat();
        e.Pos = new Vector3(x, y, z);
        e.Yaw = p.ReadUShort() / 65535f * 360f;
        e.Pitch = p.ReadByte() - 64f;
        e.Vel = p.ReadShort() / 100f;
        e.Vy = p.ReadShort() / 100f;
        byte po = p.ReadByte();
        e.Postura = po <= (byte)Postura.Grune ? (Postura)po : Postura.Quieta;
        e.MiraX = p.ReadByte() - 100f;
        e.MiraY = p.ReadByte() - 100f;
        b = p.ReadByte();
        e.Meneo = (b & 15) / 15f;
        e.Jadeo = (b >> 4) / 15f;
        e.Voz = p.ReadByte();
        e.Voces = p.ReadByte();
        var n = new byte[System.Math.Min((int)p.ReadByte(), 24)];
        for (int i = 0; i < n.Length; i++)
            n[i] = p.ReadByte();
        e.Nombre = Encoding.UTF8.GetString(n);
        if (nuevo)
        {
            e.EnBoca = p.ReadInt();
            e.Pelaje = p.ReadByte();
            if (collar)
                e.Collar = p.ReadByte();
        }
        return float.IsFinite(x) && float.IsFinite(y) && float.IsFinite(z) ? e : null;
    }
}

public class EventoCandy : Packets.NetEvent
{
    public override string Id => "Mascota_Candy";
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

    internal void Enviar(EstadoCandy e)
    {
        if (BoltNetwork.isClient)
        {
            var p = NewPacket(EstadoCandy.Largo, GlobalTargets.OnlyServer);
            e.Escribir(p.Packet);
            Send(p);
            return;
        }
        Repartir(e, null);
    }

    private void Repartir(EstadoCandy e, uint? menos)
    {
        foreach (uint c in _conMod)
            if (c != menos)
            {
                var p = NewPacket(EstadoCandy.Largo, c);
                e.Escribir(p.Packet);
                Send(p);
            }
    }

    public override void Read(UdpPacket packet, BoltConnection fromConnection)
    {
        try
        {
            var e = EstadoCandy.Leer(packet);
            if (e == null) return;
            if (BoltNetwork.isClient)
            {
                _anfitrionConMod = true;
                if (e.Mundo != 0) Compania.MundoAnfitrion = e.Mundo;
            }
            else if (fromConnection != null)
            {
                uint c = fromConnection.ConnectionId;
                if (_conMod.Add(c))
                    RLog.Msg("[Dog] Another player has the mod: dogs are shared.");
                e.Mundo = Compania.Mundo();
                Repartir(e, c);
            }
            Ajena.Recibir(e);
        }
        catch (Exception ex) { RLog.Warning("[Dog] net: " + ex.Message); }
    }

#if PRUEBA
    /// <summary>Para pruebas: escribe el paquete de verdad y lo vuelve a leer, como si llegara por la red.</summary>
    internal EstadoCandy IdaYVuelta(EstadoCandy e)
    {
        var p = NewPacket(EstadoCandy.Largo, 7u);
        e.Escribir(p.Packet);
        if (p.Packet.Overflowing)
            RLog.Warning("[Dog] paquete desbordado");
        var q = new UdpPacket(p.Packet.DuplicateData());
        q.ReadUShort();
        q.ReadByte();
        q.ReadUInt();
        q.ReadInt();
        return EstadoCandy.Leer(q);
    }
#endif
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

/// <summary>La Candy de otro jugador, dibujada con lo que manda por la red.</summary>
internal class Ajena
{
    internal static readonly Dictionary<ulong, Ajena> Todas = new();
#if PRUEBA
    internal static float Tiron, Desfase;
    internal static Vector3? Real;      // solo pruebas

    internal static string Bocas
    {
        get
        {
            string s = "";
            foreach (var a in Todas.Values)
                s += $"{a._boca}:{(a._enBoca != null ? "con forma" : "-")} ";
            return s;
        }
    }
#endif
    private static readonly List<ulong> _quitar = new();

    private Perra _perra;
    private Sonidos _son;
    private Transform _t;
    private int _boca, _pelaje = -1;
    private GameObject _enBoca;
    private EstadoCandy _e;
    private float _llego, _giro, _yawAntes, _aire;
    private Vector3 _pos, _error;
    private float _yaw, _pitch, _errorYaw;
    private bool _nuevo = true;
    internal string Nombre =>
        _e.Nombre;
    internal Vector3 Pos =>
    _pos;
    internal bool SeDibuja =>
    _perra != null && _perra.Viva;

    internal static void Recibir(EstadoCandy e)
    {
        if (!Todas.TryGetValue(e.Dueno, out var a))
        {
            if (!e.Existe) return;
            Todas[e.Dueno] = a = new Ajena();
        }
        a.Nuevo(e);
    }

    private void Nuevo(EstadoCandy e)
    {
        float ya = Time.time;
        if (_e != null && (short)(e.Sec - _e.Sec) <= 0 && ya - _llego < 3f)
            return;     // llegó tarde: ya hay uno más nuevo
        if (_e != null && e.Voces != _e.Voces && e.Existe && e.Voz <= (byte)Voz.Aullido) _son?.Decir((Voz)e.Voz);
        bool salta = _nuevo || _e == null || !_e.Existe;
        _e = e;
        _llego = ya;
        _nuevo = false;
        _error = salta ? Vector3.zero : _pos - e.Pos;
        _errorYaw = salta ? 0f : Mathf.DeltaAngle(e.Yaw, _yaw);
        if (_error.sqrMagnitude > 36f)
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
        if (Todas.Count == 0) return;
        foreach (var kv in Todas)
        {
            try
            {
                if (!kv.Value.Paso(dt)) _quitar.Add(kv.Key);
            }
            catch (Exception ex)
            {
                RLog.Warning("[Dog] other dog: " + ex);
                _quitar.Add(kv.Key);
            }
        }
        foreach (var k in _quitar)
        {
            Todas[k].Quitar();
            Todas.Remove(k);
        }
        _quitar.Clear();
    }

    internal static void QuitarTodas()
    {
        foreach (var a in Todas.Values) a.Quitar();
        Todas.Clear();
    }

    private void Quitar()
    {
        _perra?.Destruir();
        _perra = null;
        _boca = 0;
        _pelaje = -1;
    }

    private bool Paso(float dt)
    {
        float edad = Time.time - _llego;
        if (edad > 8f || !_e.Existe) return false;
        // se adivina dónde va entre un paquete y otro, y el error se borra poco a poco: nunca da saltos
        float t = Mathf.Min(edad, 0.35f), k = Mathf.Exp(-9f * edad);
        Vector3 p = _e.Pos + Quaternion.Euler(_e.EnAire ? 0f : _e.Pitch, _e.Yaw, 0f) * Vector3.forward * (_e.Vel * t);
        if (_e.EnAire)
            p.y += _e.Vy * t - 8f * t * t;
        Vector3 antes = _pos;
        _pos = p + _error * k;
        _yaw = _e.Yaw + _errorYaw * k;
        _pitch = Mathf.Lerp(_pitch, _e.Pitch, 1f - Mathf.Exp(-9f * dt));
#if PRUEBA
        if (Real.HasValue && dt > 0.001f)
        {
            Tiron = Mathf.Max(Tiron, Mathf.Abs(Compania.Plano(_pos - antes).magnitude / dt - Mathf.Abs(_e.Vel)));
            Desfase = Mathf.Max(Desfase, Compania.Plano(_pos - Real.Value).magnitude);
        }
#endif
        float d2 = (LocalPlayer.Transform.position - _pos).sqrMagnitude;
        if (d2 > 90f * 90f)
        {
            if (SeDibuja) _perra.Mostrar(false);
            return true;
        }
        if (_perra == null || _perra.Raiz == null)
        {
            _perra = new Perra();
            _t = _perra.Raiz.transform;
            _son = new Sonidos();
            _perra.AlPisar = (c, v) => _son.Pisar(_t.TransformPoint(c), v);
            _son.AlHablar = v =>
            {
                if (v == Voz.Ladrido)
                    _perra.GestoLadrido();
            };
        }
        if (!_perra.Viva) _perra.Mostrar(true);
        _t.SetPositionAndRotation(_pos, Quaternion.Euler(_pitch, _yaw, 0f));
        float giro = Mathf.DeltaAngle(_yawAntes, _yaw) / dt;
        _yawAntes = _yaw;
        _giro = Mathf.Lerp(_giro, giro, 1f - Mathf.Exp(-6f * dt));
        _perra.Mira = new Vector2(_e.MiraX, _e.MiraY);
        _perra.Meneo = _e.Meneo;
        _perra.Jadeo = _e.Jadeo;
        _perra.PeloVisible(d2 < 45f * 45f);
        if (_pelaje != _e.Pelaje)
        {
            _pelaje = _e.Pelaje;
            _perra.Vestir(_pelaje);
        }
        if (_perra.Aros.Puesto != _e.Collar) _perra.Aros.Poner(_e.Collar);
        _perra.Aros.Paso();
        if (_boca != _e.EnBoca)
        {
            _boca = _e.EnBoca;
            if (_enBoca != null)
                UnityEngine.Object.Destroy(_enBoca);
            _enBoca = Cosas.DeId(_boca);
            Cosas.Morder(_enBoca, _perra.Boca);
        }
        if (_enBoca != null) Cosas.Acomodar(_enBoca);
        _aire = _e.EnAire ? _aire + dt : 0f;
        _son.Paso(_t.TransformPoint(0f, 0.72f, 0.55f));
        _perra.Animar(_e.Vel, _giro, _aire > 0.12f, _e.Postura, dt);
        return true;
    }

#if PRUEBA
    internal string Resumen() =>
        $"'{Nombre}' pos {_pos} edad {Time.time - _llego:F2} vel {_e.Vel:F1} postura {_e.Postura} voces {_e.Voces} dichos {_son?.Dichos} | {_perra?.Resumen()}";
#endif
}

public partial class Compania
{
    internal static EventoCandy Red;
    private EstadoCandy _env = new();
    private ushort _sec;
    private byte _voz, _voces;
    private float _proxEnvio, _tEnvio;
    private bool _enviado;
    private Vector3 _posEnvio;
#if PRUEBA
    private static bool EsInvitado => BoltNetwork.isClient || _comoInvitado;
    private static bool _comoInvitado;
    private bool _espejo;
    private readonly List<(float t, EstadoCandy e)> _cola = new();
    internal int Enviados;
#else
    private static bool EsInvitado => BoltNetwork.isClient; private const bool _espejo = false, _comoInvitado = false;
#endif

    [Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
    private void Hablar(Voz v)
    {
        if (v == Voz.Ladrido)
            _perra.GestoLadrido();
        _voz = (byte)v;
        _voces++;
    }

    private void Compartir()
    {
        if (!_espejo && (Red == null || !BoltNetwork.isRunning || BoltNetwork.IsSinglePlayer)) return;
        float ya = Time.time;
        bool existe = Viva, alerta = existe && ya < _alertaHasta;
        bool mueve = existe && (Mathf.Abs(_velReal) > 0.05f || Mathf.Abs(_giroSuave) > 6f || _enAire);
        bool cambio = existe != _env.Existe
            || (existe
            && (_enAire != _env.EnAire
            || alerta != _env.Alerta
            || _posAhora != _env.Postura
            || _idBoca != _env.EnBoca
            || _perra.Pelaje != _env.Pelaje
            || _perra.Aros.Puesto != _env.Collar
            || _voces != _env.Voces
            || mueve != _enviado));
        bool escuchan = _espejo || Red.HayQuienEscuche;
        if (ya < _proxEnvio && !(cambio && escuchan)) return;
        // sin nadie que escuche, el invitado solo saluda de vez en cuando; el anfitrión espera a que lo saluden
        if (!escuchan && !BoltNetwork.isClient)
        {
            _proxEnvio = ya + 1f;
            return;
        }
        _proxEnvio = ya + (!escuchan ? 3f : mueve ? 0.1f : existe ? 1f : 4f);
        _enviado = mueve;
        float paso = ya - _tEnvio, vel = mueve ? _velReal : 0f;     // si algo la frena se manda lo que de verdad avanzó, o en el otro PC temblaría
        if (paso > 0.04f && paso < 0.3f)
        {
            float real = Plano(_pos - _posEnvio).magnitude / paso;
            if (vel > real * 1.25f + 0.7f)
                vel = real;
        }
        _tEnvio = ya;
        _posEnvio = _pos;
        ulong yo = 1;
        try
        {
            var ent = LocalPlayer.Entity;
            if (ent != null) yo = ent.networkId.Packed;
        }
        catch { }
        var e = _env = new EstadoCandy
        {
            Mundo = BoltNetwork.isClient ? 0u : Mundo(),
            Dueno = yo,
            Sec = ++_sec,
            Existe = existe,
            EnAire = _enAire,
            Alerta = alerta,
            Pos = _pos,
            Yaw = _yaw,
            Pitch = _pitch,
            Vel = vel,
            Vy = _vy,
            Postura = _posAhora,
            MiraX = existe ? _perra.Mira.x : 0f,
            MiraY = existe ? _perra.Mira.y : 0f,
            Meneo = existe ? _perra.Meneo : 0f,
            Jadeo = existe ? _perra.Jadeo : 0f,
            Voz = _voz,
            Voces = _voces,
            Nombre = Config.Nombre.Value,
            EnBoca = _idBoca,
            Pelaje = existe ? (byte)_perra.Pelaje : (byte)0,
            Collar = existe ? _perra.Aros.Puesto : (byte)0
        };
#if PRUEBA
        Enviados++;
        if (_espejo)
        {   // pruebas: 60-140 ms de retraso y se pierde 1 de cada 12
            if (UnityEngine.Random.value < 1f / 12f) return;
            var r = Red.IdaYVuelta(e);
            r.Dueno++;
            r.Pos += Vector3.right * 1.6f;
            _cola.Add((ya + UnityEngine.Random.Range(0.06f, 0.14f), r));
            return;
        }
#endif
        Red.Enviar(e);
    }

#if PRUEBA
    partial void PasoEspejo()
    {
        if (!_espejo)
            return;
        Ajena.Real = _pos + Vector3.right * 1.6f;
        for (int i = 0; i < _cola.Count; i++)
            if (Time.time >= _cola[i].t)
            {
                Ajena.Recibir(_cola[i].e);
                _cola.RemoveAt(i--);
            }
    }
#endif

    // ------------------------------------------------------------ el invitado guarda la suya en su propio PC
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
        Path.GetFullPath(Path.Combine(Application.dataPath, "..", "UserData", "Candy_Invitado.json"));

    private static Dictionary<string, DatosCandy> LeerInvitado()
    {
        try
        {
            if (File.Exists(ArchivoInvitado))
                return JsonSerializer.Deserialize<Dictionary<string, DatosCandy>>(File.ReadAllText(ArchivoInvitado), Campos) ?? new();
        }
        catch (Exception ex) { RLog.Warning("[Dog] reading guest file: " + ex.Message); }
        return new();
    }

    private void MemoriaInvitado()
    {
        if (!EsInvitado) return;
        if (_clave == null)
        {
            uint m = _comoInvitado ? Mundo() : MundoAnfitrion;
            if (m == 0)
                return;      // todavía no ha dicho qué partida es
            _clave = m.ToString("x8");
            _proxGuardar = Time.time + 30f;
            if (!_tiene && LeerInvitado().TryGetValue(_clave, out var d))
                Cargado = d;      // si ya la llamó antes de saberlo, se queda como está
            RLog.Msg($"[Dog] Guest in world {_clave}, saved dog: {Cargado != null}");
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
        if (_clave == null) return;
        try
        {
            var d = ParaGuardar();
            string s = JsonSerializer.Serialize(d, Campos);
            if (s == _ultimoGuardado)
                return;
            _ultimoGuardado = s;
            var t = LeerInvitado();
            if (!d.Tiene && !t.ContainsKey(_clave))
                return;
            t[_clave] = d;
            File.WriteAllText(ArchivoInvitado, JsonSerializer.Serialize(t, Campos));
        }
        catch (Exception ex) { RLog.Warning("[Dog] writing guest file: " + ex.Message); }
    }
}
