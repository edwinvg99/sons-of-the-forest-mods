// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved. No copiar, resubir ni usar para entrenar IA / Do not copy, re-upload or use to train AI.
// Montar los dos: uno maneja su caballo y el otro va sentado atrás.
// El de atrás manda en SU estado "voy en el caballo de tal jugador"; cada PC sienta a los demás en la grupa de ese caballo.
using System;
using System.Collections.Generic;
using RedLoader;
using TheForest.Utils;
using UnityEngine;

namespace RideableHorse;

/// <summary>Otro jugador que va sentado atrás en un caballo (el mío o el de alguien más).</summary>
internal class Pasajero
{
    internal static readonly Dictionary<ulong, Pasajero> Todos = new();
#if PRUEBA
    internal static Animator Muneco;
#endif

    private ushort _sec;
    private float _llego = -99f, _buscar;
    private Transform _jugador;
    private Vector2 _media;
    private readonly Piernas _piernas = new();
    internal ulong Caballo;

    internal static void Recibir(EstadoCaballo e)
    {
        if (!Todos.TryGetValue(e.Dueno, out var p))
        {
            if (e.Detras == 0) return;
            Todos[e.Dueno] = p = new Pasajero();
        }
        else if ((short)(e.Sec - p._sec) <= 0 && Time.time - p._llego < 3f) return;      // llegó tarde
        p._sec = e.Sec;
        p._llego = Time.time;
        if (p.Caballo != e.Detras)
        {
            p.Caballo = e.Detras;
            p._jugador = null;
            p._buscar = 0f;
        }
    }

    internal bool Va => Caballo != 0 && Time.time - _llego < 8f;

    internal static bool Ocupado(ulong caballo)
    {
        foreach (var p in Todos.Values)
            if (p.Va && p.Caballo == caballo)
                return true;
        return false;
    }

    /// <summary>Lo sienta en la grupa. Su cuerpo está en la capa Player, que el caballo no toma como suelo ni pared.</summary>
    internal void Sentar(ulong id, Caballo cab, Vector3 pos, float pitch, float yaw)
    {
        if (_jugador == null)
        {
            if (Time.time < _buscar) return;
            _buscar = Time.time + 1f;
            Animator an = null;
#if PRUEBA
            an = Muneco;
            if (an != null) _jugador = an.transform.root;
#endif
            if (an == null) an = Ajeno.Cuerpo(id, out _jugador);
            if (an == null) return;
            if (!_piernas.Preparar(an))
                RLog.Warning("[RideableHorse] unexpected leg bones on the passenger");
            _media = Vector2.zero;
        }
        Quaternion g = Quaternion.Euler(pitch, yaw, 0f);
        _piernas.Pegar();
        _jugador.position = Montura.EnLaSilla(cab.Lomo, pos, g, _piernas.Cadera(_jugador), ref _media, true);
        _piernas.Postura(g);
    }
#if PRUEBA
    internal float Desvio(Transform lomo, Vector3 pos, float pitch, float yaw) =>
        _jugador == null
        ? 0f
        : Mathf.Abs(Montura.Desvio(_piernas.Muslo, lomo, pos, pitch, yaw) - 0.48f);

    internal string Resumen(Transform lomo, Vector3 pos, float pitch, float yaw) =>
        $"va {Va} en {Caballo} jugador {(_jugador != null ? _jugador.name : "-")} sobre la silla {Montura.SobreSilla(_piernas.Muslo, lomo, pos, pitch, yaw)}";
#endif
}

public partial class Montura
{
    private ulong _detras;       // de quién es el caballo en el que voy atrás (0: ninguno)
    private Vector2 _mediaDetras;

    /// <summary>Tu vista atrás va un poco más alta para ver por encima de quien maneja; en el otro PC te ven sentado normal.</summary>
    private const float AltoVista = 0.2f;

    /// <summary>El caballo de otro jugador que va montado, a menos de 4 m, con la grupa libre y más cerca que el mío.</summary>
    [Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
    private Ajeno ParaSubir()
    {
        Vector3 yo = LocalPlayer.Transform.position;
        Ajeno mejor = null;
        float dist = Vivo ? Mathf.Min(4f, Plano(_pos - yo).magnitude) : 4f;
        foreach (var a in Ajeno.Todos.Values)
        {
            if (!a.Montado || !a.SeDibuja || Mathf.Abs(a.Pos.y - yo.y) > 3f)
                continue;
            float d = Plano(a.Pos - yo).magnitude;
            if (d < dist && !Pasajero.Ocupado(a.Dueno))
            {
                dist = d;
                mejor = a;
            }
        }
        return mejor;
    }

    private bool IntentarDetras()
    {
        if (Ajeno.Todos.Count == 0 || LocalPlayer.IsInCaves) return false;
        var a = ParaSubir();
        if (a == null) return false;
        _detras = a.Dueno;
        _mediaDetras = Vector2.zero;
        PonerMascara();
        SujetarJugador();
        PrepararPiernas();
        _asientoAntes = LocalPlayer.Transform.position;
        IrDetras();
        Avisar((Comun.Idioma.Chino
            ? $"坐在 {a.Nombre} 身后 · {Comun.Manual.Tecla(Config.Tecla.Value)} 下马"
            : Comun.Idioma.T($"Vas atrás en {a.Nombre} · {Comun.Manual.Tecla(Config.Tecla.Value)} bajarse", $"Riding behind on {a.Nombre} · {Comun.Manual.Tecla(Config.Tecla.Value)} get off")), 5f);
        return true;
    }

    internal void BajarDetras()
    {
        ulong id = _detras;
        _detras = 0;
        if (id == 0) return;
        if (Ajeno.Todos.TryGetValue(id, out var a))
            Soltar(a.Pos, a.Yaw);
        else
            Soltar(LocalPlayer.Transform.position, LocalPlayer.Transform.eulerAngles.y);
    }

    /// <summary>Cada cuadro, después de mover los caballos ajenos: me lleva en la grupa.</summary>
    private void IrDetras()
    {
        if (_detras == 0) return;
        Vector3 yo = LocalPlayer.Transform.position;
        var st = LocalPlayer.Stats;
        if (!Ajeno.Todos.TryGetValue(_detras, out var a)
            || !a.Montado
            || !a.SeDibuja
            || LocalPlayer.IsInCaves
            || (st != null && (st.IsDead() || st.IsDying())))
        {
            BajarDetras();
            return;
        }
        if ((yo - _asientoAntes).magnitude > 8f)
        {
            _detras = 0;
            Soltar(yo - Vector3.up * 0.1f, LocalPlayer.Transform.eulerAngles.y);
            return;
        }      // un teletransporte lo bajó
        if (!LocalPlayer.Rigidbody.isKinematic) SujetarJugador();
        _piernas.Pegar();
        Vector3 p = EnLaSilla(a.Cab.Lomo, a.Pos, Quaternion.Euler(a.Pitch, a.Yaw, 0f), _piernas.Cadera(LocalPlayer.Transform), ref _mediaDetras, true) + Vector3.up * AltoVista;
        LocalPlayer.Transform.position = p;
        LocalPlayer.Rigidbody.position = p;
        _asientoAntes = p;
    }

    private void PosturaDetras()
    {
        if (!Ajeno.Todos.TryGetValue(_detras, out var a))
            return;
        _piernas.Pegar();
        _piernas.Postura(Quaternion.Euler(a.Pitch, a.Yaw, 0f));
    }

    private void SentarPasajeros()
    {
        ulong yo = MiId();
        foreach (var kv in Pasajero.Todos)
        {
            var p = kv.Value;
            if (!p.Va) continue;
            try
            {
                if (p.Caballo == yo)
                {
                    if (_montado && Vivo) p.Sentar(kv.Key, _cab, _pos, _pitch, _yaw);
                }
                else if (Ajeno.Todos.TryGetValue(p.Caballo, out var a) && a.SeDibuja && a.Montado)
                    p.Sentar(kv.Key, a.Cab, a.Pos, a.Pitch, a.Yaw);
            }
            catch (Exception ex)
            {
                RLog.Warning("[RideableHorse] passenger: " + ex.Message);
                p.Caballo = 0;
            }
        }
    }
}
