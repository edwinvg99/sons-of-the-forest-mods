// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved. No copiar, resubir ni usar para entrenar IA / Do not copy, re-upload or use to train AI.
// Cómo se comporta Candy: seguir, descansar, avisar, rastrear; y cómo se mueve pegada al suelo.
using System.Collections.Generic;
using RedLoader;
using Sons.Ai.Vail;
using TheForest.Utils;
using UnityEngine;
using static Comun.Idioma;
using Random = UnityEngine.Random;

namespace DogCompanion;

public partial class Compania
{
    private bool _viniendo;
    private float _velReal, _giroSuave, _yawAntes, _atascadaDesde = -1f, _mejorDist = 999f, _mejorT, _rodeaHasta, _rodeaYaw, _rodeaLado = 1f;
    private Vector3 _yoAntes;
    private float _velYo, _quietoDesde;
    private float _lado = 1f;
    private Postura _postura;
    private float _posturaHasta;
    private bool _paseando;
    private Vector3 _destino;
    private float _felizHasta, _cansancio, _proxJadeo, _proxAullido;
    private float _alertaHasta, _proxVigilar, _proxTexto, _proxGrunido;
    private Vector3 _enemigo;
    private int _cuantos;
    private Vector3? _presa;
    private float _presaHasta, _proxLadridoPresa;
    private readonly Dictionary<System.IntPtr, bool> _vivos = new();
    private readonly HashSet<System.IntPtr> _vistos = new();
    private readonly List<System.IntPtr> _borrar = new();

    private void OlvidarTodo()
    {
        _presa = null;
        _alertaHasta = 0f;
        _vivos.Clear();
        _viniendo = false;
        _paseando = false;
        _cansancio = 0f;
        _velYo = 0f;
    }

    [Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
    private void CambiarPostura(Postura p, float seg)
    {
        _postura = p;
        _posturaHasta = Time.time + seg;
        _paseando = false;
    }

    private static float HaciaYaw(Vector3 h) => Mathf.Atan2(h.x, h.z) * Mathf.Rad2Deg;

    // ------------------------------------------------------------ decidir
    private void Vivir()
    {
        float dt = Dt, ya = Time.time;
        Transform tyo = LocalPlayer.Transform;
        Vector3 yo = tyo.position;
        if (EnCueva)
        {
            if (!_avisoCueva)
            {
                _avisoCueva = true;
                Avisar((Comun.Idioma.Chino
                ? $"{Config.Nombre.Value} 在外面等你。"
                : T($"{Config.Nombre.Value} te espera afuera.", $"{Config.Nombre.Value} waits outside.")), 3f);
            }
            if (!_seguir)
                _hogar = _pos;
            Ocultar();
            return;
        }
        _avisoCueva = false;
        float vy = Plano(yo - _yoAntes).magnitude / dt;
        _yoAntes = yo;
        _velYo = Mathf.Lerp(_velYo, vy > 40f ? 0f : vy, 1f - Mathf.Exp(-5f * dt));
        if (_velYo > 0.6f)
            _quietoDesde = ya;
        float dist = Plano(yo - _pos).magnitude;
        if (dist > Lejos)
        {
            Ocultar();
            _proxRevision = ya + (_seguir ? 0f : 2f);
            return;
        }
        Vigilar(yo);

        bool alerta = ya < _alertaHasta, corre = _velYo > 2.6f;
        Vector3 meta = _pos;
        float vel = 0f;
        float? encara = null;
        Vector3? mira = null;
        var postura = Postura.Quieta;
        _directo = false;
        if (_presa.HasValue && (ya > _presaHasta || alerta)) _presa = null;
        if (_viniendo)
        {
            if (dist < 1.9f)
            {
                _viniendo = false;
                _hogar = _pos;
                _felizHasta = ya + 4f;
                CambiarPostura(Postura.Quieta, 3f);
            }
            else
            {
                meta = yo;
                vel = dist > 9f ? 7.5f : dist > 4f ? 3.6f : 1.6f;
            }
        }
        else if (_encargo != Encargo.Nada)
            Traer(yo, dist, ref meta, ref vel, ref encara, ref postura, ref mira);
        else if (alerta && _seguir && !corre)
        {   // se pone entre tú y el enemigo, gruñendo
            Vector3 h = Plano(_enemigo - yo).normalized;
            Vector3 puesto = yo + h * 1.7f + Vector3.Cross(Vector3.up, h) * 0.7f;
            mira = _enemigo + Vector3.up;
            if (Plano(puesto - _pos).magnitude > (_vel > 0.1f ? 0.5f : 1.6f))
            {
                meta = puesto;
                vel = Plano(puesto - _pos).magnitude > 4f ? 5f : 2.2f;
            }
            else
            {
                encara = HaciaYaw(_enemigo - _pos);
                postura = Postura.Grune;
            }
            _paseando = false;
            _posturaHasta = ya + 2f;
        }
        else if (alerta && !_seguir)
        {
            encara = HaciaYaw(_enemigo - _pos);
            postura = Postura.Grune;
            mira = _enemigo + Vector3.up;
        }
        else if (_presa.HasValue) { Guiar(yo, dist, ref meta, ref vel, ref encara, ref postura, ref mira); }
        else if (_seguir && (dist > (corre ? 2.6f : 5.5f) || (_velYo > 0.9f && dist > 2.2f)))
        {   // a tu lado; más abierto si vas rápido (o a caballo) para no meterse bajo las patas
            Vector3 der = Plano(tyo.right).normalized;
            float s = Vector3.Dot(_pos - yo, der);
            if (Mathf.Abs(s) > 1f)
                _lado = Mathf.Sign(s);
            float abre = Mathf.Lerp(1.3f, 2.7f, Mathf.InverseLerp(2.5f, 6f, _velYo));
            meta = yo + der * (_lado * abre) - Plano(tyo.forward).normalized * 0.4f;
            float falta = Plano(meta - _pos).magnitude;
            vel = Mathf.Clamp(_velYo * 0.95f + (falta - 0.6f) * 0.9f, falta > 0.7f ? 0.9f : 0f, 13.5f);
            if (_velYo < 0.6f)
                vel = Mathf.Min(vel, falta > 9f ? 7f : falta > 3f ? 3.2f : 1.1f);
            _paseando = false;
            _posturaHasta = ya + Random.Range(1.5f, 4f);
            _postura = Postura.Quieta;
        }
        else Descanso(yo, dist, ref meta, ref vel, ref postura, ref mira);

        bool quiereIr = vel > 1f && (_viniendo || _seguir || _encargo != Encargo.Nada);
        // girar y rodear obstáculos
        if (vel > 0f)
        {
            Vector3 h = Plano(meta - _pos);
            float obj = HaciaYaw(h);
            Vector3 dir = Quaternion.Euler(0f, _yaw, 0f) * Vector3.forward;
            if (!_directo && Bloqueada(dir, 0.9f + _vel * 0.25f, out Vector3 n))
            {   // bordea el obstáculo siempre por el mismo lado hasta librarlo
                Vector3 tan = Vector3.Cross(Vector3.up, Plano(n)).normalized;
                if (ya > _rodeaHasta + 1.5f)
                    _rodeaLado = Vector3.Dot(tan, h) >= 0f ? 1f : -1f;
                _rodeaYaw = HaciaYaw(tan * _rodeaLado + Plano(n).normalized * 0.4f);
                _rodeaHasta = ya + 0.5f;
            }
            else if (ya < _rodeaHasta + 0.3f && h.magnitude > 1.2f && Bloqueada(h.normalized, 1.3f, out _))
                _rodeaHasta = ya + 0.2f;
            if (ya < _rodeaHasta) obj = _rodeaYaw;
            _yaw = Mathf.MoveTowardsAngle(_yaw, obj, (vel > 5f ? 230f : 280f) * dt);
            float des = Mathf.Abs(Mathf.DeltaAngle(_yaw, obj));
            if (des > 70f)
                vel = Mathf.Min(vel, 1.3f);
            else if (des > 35f)
                vel = Mathf.Min(vel, 4f);
        }
        else if (encara.HasValue && Mathf.Abs(Mathf.DeltaAngle(_yaw, encara.Value)) > 8f)
            _yaw = Mathf.MoveTowardsAngle(_yaw, encara.Value, 200f * dt);
        _vel = Mathf.MoveTowards(_vel, vel, (vel > _vel ? 9f : 14f) * dt);
        Avanzar(dt);

        // atascada: aparece más cerca, detrás de ti
        if (quiereIr && Mathf.Abs(_velReal) < 0.25f)
        {
            if (_atascadaDesde < 0f)
                _atascadaDesde = ya;
        }
        else
            _atascadaDesde = -1f;
        if (!quiereIr || _presa.HasValue || _encargo == Encargo.Va || dist < 10f || dist < _mejorDist - 1f)
        {
            _mejorDist = quiereIr ? dist : 999f;
            _mejorT = ya;
        }
        else if (ya - _mejorT > 4f)
        {
            _atascadaDesde = ya - 9f;
            _mejorT = ya;
            _mejorDist = 999f;
        }      // da vueltas sin acercarse
        if (_atascadaDesde > 0f && ya - _atascadaDesde > 3f)
        {
            _atascadaDesde = -1f;
            if (_encargo == Encargo.Va)
            {
                _noAlcanza++;
                Siguiente();
            }
            else if (_presa.HasValue)
                _presa = null;
            else if (LugarLibre(yo, 3f, 7f, out Vector3 l))
            {
                _pos = l;
                _vel = 0f;
                _enAire = false;
            }
        }

        // cansancio, jadeo y ánimo
        _cansancio = Mathf.Clamp01(_cansancio + ((_velReal > 3.5f ? 1f / 25f : -1f / 35f) * dt));
        if (_cansancio > 0.3f && _velReal < 2f && ya > _proxJadeo && !_son.Hablando)
        {
            _proxJadeo = ya + 2.3f;
            _son.Decir(Voz.Jadeo);
        }
        bool feliz = ya < _felizHasta;
        _perra.Jadeo = feliz ? 0.8f : _cansancio > 0.25f ? 1f : _velReal > 3f ? 0.7f : 0.25f;
        _perra.Meneo = alerta ? 0f
            : feliz ? 1f
            : dist < 4f && _velYo < 1f ? (_postura == Postura.Echada ? 0.15f : 0.4f)
            : 0.12f;
        _perra.Mira = Mirar(mira ?? (_velReal < 0.3f && dist < 7f && (feliz || Mathf.PerlinNoise(ya * 0.13f, 3.7f) > 0.45f)
            ? yo + Vector3.up * 1.6f
            : null));
        _perra.PeloVisible((_cam == null ? 0f : (_cam.transform.position - _pos).sqrMagnitude) < 45f * 45f);
        if (_nada)
        {
            postura = Postura.Quieta;
            _posturaHasta = ya;
        }      // en el agua patalea
        _posAhora = postura;
        _son.Paso(Boca);
        _perra.Animar(_nada ? Mathf.Max(1.4f, _velReal) : _velReal, _giroSuave, _enAire, postura, dt);
    }

    private Postura _posAhora;
    private Vector3 Boca => _t.TransformPoint(0f, 0.72f, 0.55f);

    [Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
    private Vector2 Mirar(Vector3? punto)
    {
        if (!punto.HasValue) return Vector2.zero;
        Vector3 l = Quaternion.Inverse(Quaternion.Euler(_pitch, _yaw, 0f)) * (punto.Value - (_pos + Vector3.up * 0.75f));
        float yaw = HaciaYaw(l);
        if (Mathf.Abs(yaw) > 125f)
            return Vector2.zero;
        return new Vector2(Mathf.Clamp(yaw, -75f, 75f), Mathf.Clamp(-Mathf.Atan2(l.y, Plano(l).magnitude) * Mathf.Rad2Deg, -30f, 20f));
    }

    /// <summary>Tú estás quieto (o ella tiene orden de quedarse): se sienta, se echa, olfatea o pasea cerca.</summary>
    [Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
    private void Descanso(Vector3 yo, float dist, ref Vector3 meta, ref float vel, ref Postura postura, ref Vector3? mira)
    {
        float ya = Time.time;
        Vector3 centro = _seguir ? yo : _hogar;
        float quieto = ya - _quietoDesde;
        if (_paseando)
        {
            meta = _destino;
            vel = 0.75f;
            if (Plano(_destino - _pos).magnitude < 0.5f || ya > _posturaHasta)
            {
                CambiarPostura(Random.value < 0.75f ? Postura.Olfatea : Postura.Quieta, Random.Range(4f, 7f));
                vel = 0f;
            }
            postura = Postura.Quieta;
            return;
        }
        if (!_seguir && Plano(_hogar - _pos).magnitude > 6f)
        {
            _paseando = true;
            _destino = _hogar;
            _posturaHasta = ya + 15f;
            return;
        }
        if (ya > _posturaHasta)
        {
            float a = Random.value;
            bool calma = quieto > 20f || !_seguir;
            float hora = 12f;
            try
            {
                hora = Sons.Environment.TimeOfDayHolder.GetTimeOfDay().Hours;
            }
            catch { }
            if (_postura == Postura.Echada && a < 0.7f)
                CambiarPostura(Postura.Echada, Random.Range(15f, 35f));
            else if ((hora >= 21f || hora < 5f) && calma && ya > _proxAullido && a < 0.25f)
            {
                _proxAullido = ya + 600f;
                CambiarPostura(Postura.Aulla, 9.5f);
                _son.Decir(Voz.Aullido, 2.2f);
            }
            else if (calma && a < 0.45f)
                CambiarPostura(Postura.Echada, Random.Range(20f, 45f));
            else if (a < 0.72f)
                CambiarPostura(Postura.Sentada, Random.Range(8f, 18f));
            else if (_postura is Postura.Sentada or Postura.Echada)
                CambiarPostura(Postura.Quieta, Random.Range(1.5f, 3f));
            else
            {
                float an = Random.Range(0f, Mathf.PI * 2f), r = Random.Range(2f, 5f);
                _destino = Suelo(centro + new Vector3(Mathf.Cos(an) * r, 0f, Mathf.Sin(an) * r), 2f);
                if (Mathf.Abs(_destino.y - _pos.y) < 2f && !Hondo(_destino))
                {
                    _paseando = true;
                    _posturaHasta = ya + 9f;
                }
                else
                    CambiarPostura(Postura.Quieta, 2f);
            }
        }
        postura = _postura;
    }

    // ------------------------------------------------------------ enemigos y presas (una revisión por segundo)
    private void Vigilar(Vector3 yo)
    {
        float ya = Time.time;
        if (ya < _proxVigilar) return;
        _proxVigilar = ya + 1f;
        var lista = VailActorManager._instance?._activeActors;
        if (lista == null) return;
        float radio = Config.DistanciaAviso.Value, md = float.MaxValue;
        int n = 0;
        _vistos.Clear();
        for (int i = 0; i < lista.Count; i++)
        {
            var a = lista[i];
            if (a == null)
                continue;
            var tipo = a.TypeId;
            if (tipo == VailActorTypeId.Robby || tipo == VailActorTypeId.Virginia)
                continue;
            bool animal = a.ClassId == VailActorClassId.Animal, muerto = a._isDead;
            if (animal && Config.Rastrea.Value)
            {
                var id = a.Pointer;
                _vistos.Add(id);
                Vector3 pa = a.transform.position;
                float dy = Plano(pa - yo).magnitude;
                if (muerto)
                {
                    if (_vivos.TryGetValue(id, out bool v) && v && dy > 7f && dy < 80f && !_presa.HasValue && _seguir)
                    {
                        _presa = pa;
                        _presaHasta = ya + 75f;
                        _proxLadridoPresa = ya + 6f;
                        _son.Ladrar(2, 0.2f);
                        Avisar((Comun.Idioma.Chino
                        ? $"{Config.Nombre.Value} 知道它倒在哪里！跟上（{dy:0} 米）。"
                        : T($"¡{Config.Nombre.Value} sabe dónde cayó! Síguela ({dy:0} m).", $"{Config.Nombre.Value} knows where it fell! Follow ({dy:0} m).")), 5f);
                    }
                    _vivos[id] = false;
                }
                else _vivos[id] = true;
            }
            if (muerto || (animal && !a.IsAngry()) || !Config.Avisos.Value) continue;
            Vector3 p = a.transform.position;
            float d = Vector3.Distance(p, _pos);
            if (d > radio || Mathf.Abs(p.y - _pos.y) > 14f)
                continue;      // muy arriba o abajo: otra cueva o piso
            n++;
            if (d < md)
            {
                md = d;
                _enemigo = p;
            }
        }
        _borrar.Clear();
        foreach (var k in _vivos.Keys)
            if (!_vistos.Contains(k))
                _borrar.Add(k);
        foreach (var k in _borrar)
            _vivos.Remove(k);
        _cuantos = n;
        if (n == 0) return;
        bool empieza = ya > _alertaHasta;
        _alertaHasta = ya + 3.5f;
        if (empieza)
        {
            _son.Decir(Voz.Grunido);
            _proxGrunido = ya + 4f;
            if (md < 20f) _son.Ladrar(2, 1.6f);
        }
        else if (ya > _proxGrunido)
        {
            _proxGrunido = ya + Random.Range(4f, 8f);
            if (md < 16f && Random.value < 0.6f)
                _son.Ladrar(Random.Range(1, 4));
            else
                _son.Decir(Voz.Grunido);
        }
        if (ya > _proxTexto)
        {
            _proxTexto = ya + 25f;
            Avisar((Comun.Idioma.Chino
            ? $"{Config.Nombre.Value} 在低吼！{Lado(_enemigo)} {md:0} 米处有 {n} 个敌人。"
            : T($"¡{Config.Nombre.Value} gruñe! {(n == 1 ? "Un enemigo" : n + " enemigos")} {Lado(_enemigo)}, a {md:0} m.", $"{Config.Nombre.Value} growls! {(n == 1 ? "An enemy" : n + " enemies")} {Lado(_enemigo)}, {md:0} m away.")), 5f);
        }
    }

    private string Lado(Vector3 p)
    {
        if (_cam == null)
            return T("cerca", "nearby");
        float a = Vector3.SignedAngle(Plano(_cam.transform.forward), Plano(p - _cam.transform.position), Vector3.up);
        return Mathf.Abs(a) < 35f ? T("al frente", "ahead")
            : Mathf.Abs(a) > 140f ? T("detrás de ti", "behind you")
            : a > 0 ? T("a tu derecha", "to your right")
            : T("a tu izquierda", "to your left");
    }

    [Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
    private void Guiar(Vector3 yo, float dist, ref Vector3 meta, ref float vel, ref float? encara, ref Postura postura, ref Vector3? mira)
    {
        float ya = Time.time;
        Vector3 p = _presa.Value;
        float yoPresa = Plano(yo - p).magnitude, falta = Plano(p - _pos).magnitude;
        if (yoPresa < 3.2f)
        {
            _presa = null;
            _felizHasta = ya + 6f;
            CambiarPostura(Postura.Sentada, 8f);
            _son.Ladrar(1, 0.3f);
            return;
        }
        bool llego = falta < 1.4f, espera = !llego && dist > 16f && yoPresa > falta;      // no se adelanta demasiado: te espera
        if (llego || espera)
        {
            encara = HaciaYaw(yo - _pos);
            mira = yo + Vector3.up * 1.6f;
            postura = llego ? Postura.Sentada : Postura.Quieta;
            if (ya > _proxLadridoPresa)
            {
                _proxLadridoPresa = ya + Random.Range(4f, 7f);
                _son.Ladrar(Random.Range(1, 3));
            }
        }
        else
        {
            meta = p;
            vel = dist > 10f ? 3f : Mathf.Max(4f, _velYo * 1.1f);
        }
    }

    // ------------------------------------------------------------ suelo y choques
    private Vector3 Suelo(Vector3 p, float alto)
    {
        if (Physics.Raycast(p + Vector3.up * alto, Vector3.down, out RaycastHit h, alto + 40f, _mascara, QueryTriggerInteraction.Ignore))
            return h.point;
        var t = Terrain.activeTerrain;
        if (t != null) p.y = t.SampleHeight(p) + t.transform.position.y;
        return p;
    }

    // ------------------------------------------------------------ agua: nada con la cabeza afuera
    private float _agua = float.NaN, _proxAgua;
    private bool _nada;
    private static int _capaAgua;
    private static float Calado = 0.8f;

    /// <summary>Altura de la superficie del agua en ese punto (lago, río o mar), o NaN si no hay.</summary>
    private static float NivelAgua(Vector3 p)
    {
        try
        {
            if (_capaAgua == 0)
            {
                var s = LocalPlayer.WaterLevelSensor;
                if (s == null)
                    return float.NaN;
                _capaAgua = s._waterLayerMask.value;
            }
            float mar = Sons.Physics.WaterLevelSensor.GetOceanSeaLevel();
            if (p.y < mar + 0.2f) return mar;
            return _capaAgua != 0
                && Physics.Raycast(p + Vector3.up * 12f, Vector3.down, out RaycastHit h, 14f, _capaAgua, QueryTriggerInteraction.Collide)
                ? h.point.y
                : float.NaN;
        }
        catch { return float.NaN; }
    }

    private static bool Hondo(Vector3 suelo) => NivelAgua(suelo) - suelo.y > 0.4f;

    private bool Altura(Vector3 p, out float y)
    {
        y = p.y;
        if (!Physics.Raycast(p + Vector3.up * 0.9f, Vector3.down, out RaycastHit h, 10f, _mascara, QueryTriggerInteraction.Ignore))
            return false;
        y = h.point.y;
        return true;
    }

    /// <summary>Busca un sitio libre alrededor (primero a tu espalda, donde no la ves aparecer).</summary>
    private bool LugarLibre(Vector3 centro, float min, float max, out Vector3 p)
    {
        Vector3 atras = -Plano(LocalPlayer.Transform.forward).normalized;
        for (int i = 0; i < 16; i++)
        {
            float ang = (i % 2 == 0 ? 1f : -1f) * (i / 2) * 22.5f;
            p = Suelo(centro + Quaternion.Euler(0f, ang, 0f) * atras * Mathf.Lerp(min, max, (i % 3) / 2f), 3f);
            if (Mathf.Abs(p.y - centro.y) > 3.5f
                || Physics.CheckCapsule(p + Vector3.up * 0.55f, p + Vector3.up * 0.8f, 0.3f, _mascara, QueryTriggerInteraction.Ignore)
                || Hondo(p))
                continue;
            return true;
        }
        p = centro;
        return false;
    }

    private bool Bloqueada(Vector3 dir, float dist, out Vector3 normal)
    {
        normal = Vector3.zero;
        if (!Physics.SphereCast(_pos + Vector3.up * 0.55f, 0.2f, dir, out RaycastHit h, dist, _mascara, QueryTriggerInteraction.Ignore)
        || h.normal.y > 0.55f)
            return false;
        normal = h.normal;
        return true;
    }

    private void Avanzar(float dt)
    {
        Quaternion giro = Quaternion.Euler(0f, _yaw, 0f);
        Vector3 dir = giro * Vector3.forward, antes = _pos;
        float paso = _vel * dt;
        // quieta y ya asentada: el suelo se revisa 4 veces por segundo, no en cada cuadro
        if (paso <= 0.0001f && !_enAire && !_nada && Time.time < _proxSuelo)
        {
            _t.SetPositionAndRotation(_pos, Quaternion.Euler(_pitch, _yaw, 0f));
            _velReal = Mathf.Lerp(_velReal, 0f, 1f - Mathf.Exp(-10f * dt));
            Girando(dt);
            return;
        }
        if (paso > 0.0001f)
        {
            if (Bloqueada(dir, 0.5f + paso, out Vector3 n))
            {
                Vector3 lado = Plano(Vector3.ProjectOnPlane(dir, n));
                if (lado.magnitude > 0.3f && !Bloqueada(lado.normalized, 0.4f + paso, out _))
                {
                    dir = lado.normalized;
                    paso *= lado.magnitude * 0.8f;
                }
                else
                {
                    paso = 0f;
                    _vel = Mathf.MoveTowards(_vel, 0f, 40f * dt);
                }
            }
            Vector3 sig = _pos + dir * paso;
            if (paso > 0f && !_enAire && Altura(sig + dir * 0.3f, out float yAd) && yAd - _pos.y > 0.75f)
            {
                sig = _pos;
                _vel = Mathf.MoveTowards(_vel, 0f, 40f * dt);
            }
            _pos.x = sig.x;
            _pos.z = sig.z;
        }
        bool hay = Altura(_pos, out float ySuelo);
        if (Time.time > _proxAgua)
        {
            _proxAgua = Time.time + 0.2f;
            _agua = NivelAgua(_pos);
        }
        _nada = !float.IsNaN(_agua) && _pos.y < _agua && (!hay || _agua - ySuelo > Calado);
        if (_nada)
        {
            _enAire = false;
            _vy = 0f;
            _vel = Mathf.Min(_vel, 2.6f);
            _pos.y = Mathf.Lerp(_pos.y, _agua - Calado, 1f - Mathf.Exp(-5f * dt));
        }
        else if (_enAire)
        {
            _vy -= 16f * dt;
            _pos.y += _vy * dt;
            if (hay && _pos.y <= ySuelo && _vy <= 0f)
            {
                _pos.y = ySuelo;
                _enAire = false;
                _vy = 0f;
            }
            else if (!hay && _vy < -25f)
            {
                _pos = Suelo(_pos, 60f);
                _enAire = false;
                _vy = 0f;
            }
        }
        else if (!hay || _pos.y - ySuelo > 0.55f)
        {
            _enAire = true;
            _vy = _vel > 2f ? 1.2f : 0f;
        }
        else _pos.y = Mathf.Lerp(_pos.y, ySuelo, 1f - Mathf.Exp(-18f * dt));
        float obj = 0f;
        if (!_enAire && !_nada)
        {
            Vector3 f = giro * Vector3.forward * 0.38f;
            if (Altura(_pos + f, out float a) && Altura(_pos - f, out float b))
                obj = Mathf.Clamp(-Mathf.Atan2(a - b, 0.76f) * Mathf.Rad2Deg, -38f, 38f);
        }
        _pitch = Mathf.Lerp(_pitch, obj, 1f - Mathf.Exp(-9f * dt));
        _t.SetPositionAndRotation(_pos, Quaternion.Euler(_pitch, _yaw, 0f));
        _velReal = Mathf.Lerp(_velReal, Plano(_pos - antes).magnitude / dt, 1f - Mathf.Exp(-10f * dt));
        _proxSuelo = !_enAire && !_nada && Mathf.Abs(_pos.y - ySuelo) < 0.02f && Mathf.Abs(_pitch - obj) < 0.4f
            ? Time.time + 0.25f
            : 0f;
        Girando(dt);
    }

    private float _proxSuelo;

    private void Girando(float dt)
    {
        float g = Mathf.DeltaAngle(_yawAntes, _yaw) / dt;
        _yawAntes = _yaw;
        _giroSuave = Mathf.Lerp(_giroSuave, g, 1f - Mathf.Exp(-8f * dt));
    }
}
