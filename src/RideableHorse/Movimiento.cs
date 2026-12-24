// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved. No copiar, resubir ni usar para entrenar IA / Do not copy, re-upload or use to train AI.
// Movimiento del caballo: pegarse al suelo, chocar, saltar, comportamiento libre y animación.
using System;
using RedLoader;
using TheForest.Utils;
using UnityEngine;
using Random = UnityEngine.Random;

namespace RideableHorse;

public partial class Montura
{
    private bool _viniendo;
    private Vector3 _destino;
    private bool _paseando;
    private float _estadoHasta, _atascadoDesde = -1f;
    private float _velReal, _proxSuelo;
    private int _pisoId;

    // ------------------------------------------------------------ suelo y choques
    private Vector3 Suelo(Vector3 p, float alto)
    {
        if (Physics.Raycast(p + Vector3.up * alto, Vector3.down, out RaycastHit h, alto + 40f, _mascara, QueryTriggerInteraction.Ignore))
            return h.point;
        var t = Terrain.activeTerrain;
        if (t != null) p.y = t.SampleHeight(p) + t.transform.position.y;
        return p;
    }

    // ------------------------------------------------------------ sonidos
    private Sonidos _son;
    private bool _sueloDuro;
    private Vector3 Cabeza => _t.TransformPoint(0f, 1.7f, 1.35f);
    private void Pisada(Vector3 casco, bool galope) =>
        _son.Pisar(_t.TransformPoint(casco), Mathf.Abs(_velReal), galope, _sueloDuro, 1f);

    private bool AlturaSuelo(Vector3 p, out float y)
    {
        y = p.y;
        if (!Physics.Raycast(p + Vector3.up * 1.4f, Vector3.down, out RaycastHit h, 12f, _mascara, QueryTriggerInteraction.Ignore))
            return false;
        y = h.point.y;
        return true;
    }

    /// <summary>Busca alrededor un sitio con espacio para el cuerpo entero (primero a tu espalda).</summary>
    private bool LugarLibre(Vector3 centro, float min, float max, out Vector3 p)
    {
        Vector3 atras = -Plano(LocalPlayer.Transform.forward).normalized;
        for (int i = 0; i < 16; i++)
        {
            float ang = (i % 2 == 0 ? 1f : -1f) * (i / 2) * 22.5f;
            p = Suelo(centro + Quaternion.Euler(0f, ang, 0f) * atras * Mathf.Lerp(min, max, (i % 3) / 2f), 4f);
            if (Mathf.Abs(p.y - centro.y) > 4f) continue;
            if (!Physics.CheckCapsule(p + Vector3.up * 1.2f, p + Vector3.up * 2.5f, 0.8f, _mascara, QueryTriggerInteraction.Ignore))
                return true;
        }
        p = centro;
        return false;
    }

    private bool Bloqueado(Vector3 dir, float dist, out Vector3 normal)
    {
        normal = Vector3.zero;
        if (!Physics.SphereCast(_pos + Vector3.up * 1.35f, 0.45f, dir, out RaycastHit h, dist, _mascara, QueryTriggerInteraction.Ignore))
            return false;
        if (h.normal.y > 0.55f) return false;       // es una rampa, no una pared
        normal = h.normal;
        return true;
    }

    /// <summary>Avanza a la velocidad _vel hacia su frente, con suelo, pared, escalón y caída.</summary>
    private void Avanzar(float dt)
    {
        Quaternion giro = Quaternion.Euler(0f, _yaw, 0f);
        Vector3 dir = giro * Vector3.forward * Mathf.Sign(_vel);
        float paso = Mathf.Abs(_vel) * dt;
        Vector3 antes = _pos;
        // quieto y ya asentado: el suelo se revisa 4 veces por segundo, no en cada cuadro
        if (paso <= 0.0001f && !_enAire && !_montado && Time.time < _proxSuelo)
        {
            _velReal = Mathf.Lerp(_velReal, 0f, 1f - Mathf.Exp(-9f * dt));
            _t.SetPositionAndRotation(_pos, Quaternion.Euler(_pitch, _yaw, 0f));
            Animar();
            return;
        }
        if (paso > 0.0001f)
        {
            if (Bloqueado(dir, 1.35f + paso, out Vector3 n))
            {
                Vector3 lado = Plano(Vector3.ProjectOnPlane(dir, n));   // resbala por la pared
                if (lado.magnitude > 0.35f && !Bloqueado(lado.normalized, 1.0f + paso, out _))
                {
                    dir = lado.normalized;
                    paso *= lado.magnitude * 0.7f;
                }
                else
                {
                    paso = 0f;
                    _vel = Mathf.MoveTowards(_vel, 0f, 40f * dt);
                }
            }
            Vector3 sig = _pos + dir * paso;
            if (paso > 0f && AlturaSuelo(sig + dir * 0.6f, out float yAd) && yAd - _pos.y > 0.95f && !_enAire)
            {
                sig = _pos;
                _vel = Mathf.MoveTowards(_vel, 0f, 40f * dt);
            }
            _pos.x = sig.x;
            _pos.z = sig.z;
        }
        bool hay = Physics.Raycast(_pos + Vector3.up * 1.4f, Vector3.down, out RaycastHit piso, 12f, _mascara, QueryTriggerInteraction.Ignore);
        float ySuelo = hay ? piso.point.y : _pos.y;
        if (hay && piso.colliderInstanceID != _pisoId)
        {
            _pisoId = piso.colliderInstanceID;
            _sueloDuro = piso.collider.TryCast<TerrainCollider>() == null;
        }
        if (_enAire)
        {
            _vy -= 18f * dt;
            _pos.y += _vy * dt;
            if (hay && _pos.y <= ySuelo && _vy <= 0f)
            {
                _pos.y = ySuelo;
                _enAire = false;
                _vy = 0f;
            }
            else if (!hay && _vy < -30f)
            {
                _pos = Suelo(_pos, 60f);
                _enAire = false;
                _vy = 0f;
            }
        }
        else if (!hay || _pos.y - ySuelo > 0.7f)
        {
            _enAire = true;
            _vy = 0f;
        }
        else _pos.y = Mathf.Lerp(_pos.y, ySuelo, 1f - Mathf.Exp(-16f * dt));

        // inclinación según la pendiente
        float obj = 0f;
        if (!_enAire)
        {
            Vector3 f = giro * Vector3.forward * 1.1f;
            if (AlturaSuelo(_pos + f, out float a) && AlturaSuelo(_pos - f, out float b))
                obj = Mathf.Clamp(-Mathf.Atan2(a - b, 2.2f) * Mathf.Rad2Deg, -32f, 32f);
        }
        _pitch = Mathf.Lerp(_pitch, obj, 1f - Mathf.Exp(-7f * dt));

        _proxSuelo = !_enAire && Mathf.Abs(_pos.y - ySuelo) < 0.02f && Mathf.Abs(_pitch - obj) < 0.4f
            ? Time.time + 0.25f
            : 0f;
        var q = Quaternion.Euler(_pitch, _yaw, 0f);
        _t.SetPositionAndRotation(_pos, q);
        float v = Plano(_pos - antes).magnitude / dt * Mathf.Sign(_vel);
        _velReal = Mathf.Lerp(_velReal, v, 1f - Mathf.Exp(-9f * dt));
        Animar();
    }

    /// <summary>Cuánto corre con lo que jala: 1 sin carga, 0,6 con tres trineos llenos.</summary>
    private float Aguante => 1f - Mathf.Min(0.4f, _peso * 0.1334f);

    private void Girar(float haciaYaw, float gradosSeg, float dt)
    {
        if (_carga.L.Count == 0)
        {
            _yaw = Mathf.MoveTowardsAngle(_yaw, haciaYaw, gradosSeg * dt);
            return;
        }
        // con trineos gira más abierto, para no meterse entre su propia carga, y no se dobla sobre el primero
        gradosSeg = Mathf.Min(gradosSeg, Mathf.Max(28f, Mathf.Abs(_vel) / (2.8f + _carga.L.Count) * Mathf.Rad2Deg));
        float antes = Mathf.DeltaAngle(_carga.L[0].Yaw, _yaw), paso = Mathf.MoveTowardsAngle(_yaw, haciaYaw, gradosSeg * dt) - _yaw;
        if (Mathf.Abs(antes) > 65f && antes * paso > 0f) return;
        _yaw += paso;
    }

    // ------------------------------------------------------------ comportamiento libre
    private void Libre()
    {
        float dt = Dt;
        _energia = Mathf.Min(100f, _energia + 9f * dt);
        if (_energia > 30f)
            _cansado = false;   // también descansa suelto
        Vector3 yo = LocalPlayer.Transform.position;
        float distYo = Plano(yo - _pos).magnitude;
        if (LocalPlayer.IsInCaves)
        {
            _viniendo = false;
            if (_seguir) _hogar = _pos;
        }
        if (distYo > Lejos)
        {
            if (_seguir && !LocalPlayer.IsInCaves)
            {
                Guardarlo();
                return;
            }   // reaparece detrás de ti
            Guardarlo();
            return;
        }

        Vector3 meta = _pos;
        float vel = 0f;
        bool sigue = (_viniendo || _seguir) && !LocalPlayer.IsInCaves;
        if (_viniendo && distYo < 3.6f)
        {
            _viniendo = false;
            _hogar = _pos;
            _paseando = false;
            _estadoHasta = Time.time + 6f;
        }
        if (sigue && distYo > (_viniendo ? 3.4f : 7f))
        {
            meta = yo;
            _paseando = false;
            _estadoHasta = Time.time + Random.Range(3f, 7f);
            vel = distYo > 22f ? Config.VelGalope.Value * Aguante : distYo > 10f ? 6f * Aguante : 2f;
        }
        else
        {
            Vector3 centro = _seguir ? yo : _hogar;
            float radio = _seguir ? 7f : RadioHogar;
            if (Plano(centro - _pos).magnitude > radio + 3f && _carga.L.Count == 0)
            {
                _paseando = true;
                _destino = centro;
                _estadoHasta = Time.time + 15f;
            }
            if (Time.time > _estadoHasta)
            {
                _paseando = !_paseando && Random.value < 0.6f && _carga.L.Count == 0;      // con carga no se va a pasear
                if (_paseando)
                {
                    float a = Random.Range(0f, Mathf.PI * 2f), r = Random.Range(3f, radio);
                    _destino = centro + new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);
                }
                _estadoHasta = Time.time + (_paseando ? 14f : Random.Range(8f, 22f));
            }
            if (_paseando)
            {
                meta = _destino;
                vel = 1.1f;
                if (Plano(meta - _pos).magnitude < 1.2f)
                {
                    _paseando = false;
                    _estadoHasta = Time.time + Random.Range(8f, 20f);
                    vel = 0f;
                }
            }
        }
        if (vel > 0f)
        {
            Vector3 h = Plano(meta - _pos);
            float obj = Mathf.Atan2(h.x, h.z) * Mathf.Rad2Deg;
            // si hay algo delante, rodearlo
            Vector3 dir = Quaternion.Euler(0f, _yaw, 0f) * Vector3.forward;
            if (Bloqueado(dir, 2.6f, out Vector3 n))
            {
                float s = Vector3.SignedAngle(dir, Plano(Vector3.ProjectOnPlane(dir, n)) + dir * 0.01f, Vector3.up);
                obj = _yaw + (s >= 0 ? 70f : -70f);
            }
            Girar(obj, vel > 5f ? 130f : 90f, dt);
            float des = Mathf.Abs(Mathf.DeltaAngle(_yaw, obj));
            if (des > 60f) vel = Mathf.Min(vel, 1.5f);
        }
        _vel = Mathf.MoveTowards(_vel, vel, (vel > _vel ? 5f : 8f) * dt);
        Avanzar(dt);

        // atascado: aparece más cerca
        if (sigue && vel > 1f && Mathf.Abs(_velReal) < 0.3f)
        {
            if (_atascadoDesde < 0f) _atascadoDesde = Time.time;
        }
        else _atascadoDesde = -1f;
        if (_atascadoDesde > 0f && Time.time - _atascadoDesde > 4f)
        {
            _atascadoDesde = -1f;
            if (LugarLibre(yo, 5f, 9f, out Vector3 libre))
            {
                _pos = libre;
                _vel = 0f;
                _enAire = false;
                _carga.Alinear(_pos, _yaw);
            }
        }
    }

    // ------------------------------------------------------------ animación
    private float _yawAntes, _giroSuave;

    private void Animar()
    {
        float dt = Dt, giro = Mathf.DeltaAngle(_yawAntes, _yaw) / dt;
        _yawAntes = _yaw;
        _giroSuave = Mathf.Lerp(_giroSuave, giro, 1f - Mathf.Exp(-6f * dt));
#if PRUEBA
        if (_fijoClip != null)
        {
            _cab.Fijar(_fijoClip, _fijoV);
            return;
        }
#endif
        float salto = _enAire ? Caballo.PoseSalto(_vy) : -1f;
        _son.Aire(_enAire, _vy, _t, _sueloDuro);
        _son.Paso(Cabeza, 1f - _energia / 100f, Mathf.Abs(_velReal) > 3f);
        _cab.Animar(_velReal, _giroSuave, salto, !_montado && !_viniendo, dt, _montado);
    }
}
