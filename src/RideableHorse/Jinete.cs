// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved. No copiar, resubir ni usar para entrenar IA / Do not copy, re-upload or use to train AI.
// Montar, conducir, bajarse y postura de las piernas.
using System;
using RedLoader;
using TheForest.Utils;
using UnityEngine;

namespace RideableHorse;

public partial class Montura
{
    private float _alturaSilla = 0.10f, _atrasSilla = -0.03f;         // cadera sobre el hueco de la silla
    private Transform _espina;
    private Vector3 _ultimoSeco;
    private float _proxAguaAviso, _proxAtras;
#if PRUEBA
    private Vector2 _ejePrueba;
    private bool _galopePrueba, _usarPrueba, _saltoPrueba;
#endif

    internal void Montar()
    {
        if (_montado || !Vivo) return;
        var fpc = LocalPlayer.FpCharacter;
        _montado = true;
        _viniendo = false;
        _vel = 0f;
        _ultimoSeco = _pos;
        SujetarJugador();
        _cab.Solido(false);
        PrepararPiernas();
        Sentar(true);
        Avisar((Comun.Idioma.Chino
            ? $"W/A/S/D 骑行 · Shift 疾驰 · 空格跳跃 · {Comun.Manual.Tecla(Config.Tecla.Value)} 下马"
            : Comun.Idioma.T($"W/A/S/D manejar · Mayús galopar · Espacio saltar · {Comun.Manual.Tecla(Config.Tecla.Value)} bajarse", $"W/A/S/D ride · Shift gallop · Space jump · {Comun.Manual.Tecla(Config.Tecla.Value)} dismount")), 6f);
    }

    private void SujetarJugador()
    {
        var fpc = LocalPlayer.FpCharacter;
        fpc.MovementLocked = true;
        fpc.SetCanJump(false);
        fpc._allowFallDamage = false;
        fpc._forceGrounded = true;
        fpc.crouchBlock = true;
        LocalPlayer.Rigidbody.velocity = Vector3.zero;
        LocalPlayer.Rigidbody.isKinematic = true;
    }

    internal void Bajar()
    {
        if (!_montado) return;
        _montado = false;
        _vel = 0f;
        _hogar = _pos;
        _paseando = false;
        _estadoHasta = Time.time + 10f;
        _cab?.Solido(true);
        Soltar(_pos, _yaw);
    }

    /// <summary>Suelta al jugador y lo deja de pie al lado del caballo que está en _pos.</summary>
    private void Soltar(Vector3 _pos, float _yaw)
    {
        OlvidarPiernas();
        if (LocalPlayer.Transform == null) return;
        var fpc = LocalPlayer.FpCharacter;
        Quaternion g = Quaternion.Euler(0f, _yaw, 0f);
        Vector3 pie = _pos + Vector3.up * 1.2f;
        foreach (var d in new[] { Vector3.left, Vector3.right, Vector3.back, Vector3.forward })
        {
            Vector3 dir = g * d;
            float largo = d.x != 0f ? 1.3f : 2.2f;
            if (Physics.SphereCast(_pos + Vector3.up * 1.2f, 0.35f, dir, out _, largo, _mascara, QueryTriggerInteraction.Ignore))
                continue;
            Vector3 p = _pos + dir * largo;
            if (AlturaSuelo(p, out float y) && Mathf.Abs(y - _pos.y) < 1.5f)
            {
                pie = new Vector3(p.x, y + 0.08f, p.z);
                break;
            }
        }
        LocalPlayer.Rigidbody.isKinematic = false;
        LocalPlayer.Transform.position = pie;
        LocalPlayer.Rigidbody.position = pie;
        LocalPlayer.Rigidbody.velocity = Vector3.zero;
        fpc._forceGrounded = false;
        fpc.crouchBlock = false;
        fpc.MovementLocked = false;
        fpc.SetCanJump(true);
        _sinCaidaHasta = Time.time + 1f;     // no hace daño bajarse
    }

    private void Conducir()
    {
        float dt = Dt;
        // teletransporte u otro mod movió al jugador: el caballo va con él
        Vector3 yo = LocalPlayer.Transform.position;
        if ((yo - _asientoAntes).magnitude > 8f)
        {
            _pos = Suelo(yo, 2f);
            _vel = 0f;
            _enAire = false;
            _ultimoSeco = _pos;
            _carga.Alinear(_pos, _yaw);
        }
        if (LocalPlayer.IsInCaves)
        {
            Bajar();
            Avisar(Comun.Idioma.T("El caballo te espera afuera.", "Your horse waits outside."), 3f);
            return;
        }
        if (LocalPlayer.Stats != null && (LocalPlayer.Stats.IsDead() || LocalPlayer.Stats.IsDying()))
        {
            Bajar();
            return;
        }

        // el juego puede devolverle la gravedad al jugador (al cargar, al salir de un menú...): se vuelve a sujetar
        if (!LocalPlayer.Rigidbody.isKinematic) SujetarJugador();

        bool activo = Cursor.lockState == CursorLockMode.Locked
            && !LocalPlayer.IsInInventory
            && AppDomain.CurrentDomain.GetData("edwingg.foto") is not true;      // en modo foto las teclas mueven la cámara
        float ad = 0f, ws = 0f;
        bool galope = false, salto = false;
#if PRUEBA
        if (_usarPrueba)
        {
            ad = _ejePrueba.x;
            ws = _ejePrueba.y;
            galope = _galopePrueba;
            salto = _saltoPrueba;
            _saltoPrueba = false;
            activo = false;
        }
#endif
        if (activo)
        {
            if (Input.GetKey(KeyCode.W)) ws += 1f;
            if (Input.GetKey(KeyCode.S)) ws -= 1f;
            if (Input.GetKey(KeyCode.D)) ad += 1f;
            if (Input.GetKey(KeyCode.A)) ad -= 1f;
            galope = Input.GetKey(KeyCode.LeftShift);
            salto = Input.GetKeyDown(KeyCode.Space);
        }
        bool apuntando = activo && Input.GetMouseButton(1);

        if (galope && ws > 0f && !_cansado)
            _energia = Mathf.Max(0f, _energia - (5f + _peso * 1.5f) * dt);
        else
            _energia = Mathf.Min(100f, _energia + 9f * dt);
        if (_energia <= 0f)
            _cansado = true;
        else if (_energia > 30f) _cansado = false;

        float meta = ws > 0f ? (galope && !_cansado
            ? Config.VelGalope.Value * Aguante
            : 5f * Mathf.Lerp(1f, Aguante, 0.5f))
            : ws < 0f ? -1.6f
            : 0f;
        if (meta < 0f && _carga.L.Count > 0)
        {   // con un trineo retrocede despacio y si va derecho; con varios se amontonarían
            bool puede = _carga.L.Count == 1 && Mathf.Abs(Mathf.DeltaAngle(_carga.L[0].Yaw, _yaw)) < 45f;
            meta = puede ? -1f : 0f;
            if (!puede && Time.time > _proxAtras)
            {
                _proxAtras = Time.time + 6f;
                Avisar(_carga.L.Count > 1
                ? Comun.Idioma.T("Con más de un trineo no puede retroceder.", "It can't back up with more than one sled.")
                : Comun.Idioma.T("Endereza el trineo para retroceder.", "Straighten the sled to back up."), 3f);
            }
        }
        bool agua = LocalPlayer.InWater;
        if (agua) meta = Mathf.Clamp(meta, -1.6f, 2.5f);

        float mirada = _cam != null ? _cam.transform.eulerAngles.y : _yaw;
        float giroMax = Mathf.Lerp(170f, 95f, Mathf.Abs(_vel) / 11f);
        bool girar = ws > 0f && !apuntando;
#if PRUEBA
        girar &= !_usarPrueba;
#endif
        if (girar)
            Girar(mirada + ad * 45f, giroMax, dt);
        else if (ad != 0f) Girar(_yaw + ad * 90f, giroMax * 0.7f, dt);

        _vel = Mathf.MoveTowards(_vel, meta, (Mathf.Abs(meta) > Mathf.Abs(_vel) ? 6f : 11f) * dt);
        if (salto && _carga.L.Count > 0)
        {
            salto = false;
            Avisar(Comun.Idioma.T("Con trineos no puede saltar.", "It can't jump while pulling sleds."), 2f);
        }
        if (salto && !_enAire && !agua)
        {
            _enAire = true;
            _vy = 6.8f;
        }

        Vector3 antes = _pos;
        Avanzar(dt);
        // no se mete en agua honda
        if (agua && _pos.y < antes.y - 0.001f)
        {
            _pos = antes;
            if (Time.time > _proxAguaAviso)
            {
                _proxAguaAviso = Time.time + 8f;
                Avisar(Comun.Idioma.T("Está muy hondo para el caballo.", "Too deep for your horse."), 3f);
            }
        }
        Sentar(false);
    }

    // Hueco de la silla, medido en el modelo (herramienta medir_silla.py) y pegado al hueso del lomo: sirve para cualquier andar.
    private static readonly Vector3 HuecoSilla = new(0.0109f, 0.192f, -0.2229f);

    /// <summary>
    /// Dónde va el jugador para que su CADERA quede en el hueco de la silla. Se ancla la cadera y no los pies: el cuerpo va derecho
    /// aunque el caballo se incline, y en una bajada los pies como apoyo lo dejaban 30 cm detrás de la silla.
    /// medio: posición media de la silla (y, z); los rebotes de cada paso se suavizan para no marear.
    /// </summary>
    internal static Vector3 EnLaSilla(Transform lomo, Vector3 pos, Quaternion caballo, Vector3 cadera, ref Vector2 medio, bool detras = false)
    {
        Vector3 h = Quaternion.Inverse(caballo) * (lomo.TransformPoint(HuecoSilla) - pos);
        h.y = Mathf.Clamp(h.y, 1.2f, 1.8f);
        h.z = Mathf.Clamp(h.z, -0.25f, 0.4f);
        medio = medio == Vector2.zero
            ? new Vector2(h.y, h.z)
            : Vector2.Lerp(medio, new Vector2(h.y, h.z), 1f - Mathf.Exp(-4f * Dt));
        float y = medio.x + Mathf.Clamp((h.y - medio.x) * 0.45f, -0.08f, 0.08f), z = medio.y + Mathf.Clamp((h.z - medio.y) * 0.7f, -0.15f, 0.15f);
        return pos + caballo * new Vector3(0f, y + Instancia._alturaSilla, z + Instancia._atrasSilla) + (detras ? caballo * Instancia._grupa : Vector3.zero) - cadera;
    }

    private Vector3 _grupa = new(0f, 0.06f, -0.45f);      // el de atrás va en la grupa, detrás de la silla
    private Vector2 _sillaMedia;

    private void Sentar(bool primera)
    {
        Quaternion g = Quaternion.Euler(_pitch, _yaw, 0f);
        if (primera) _sillaMedia = Vector2.zero;
        _piernas.Pegar();
        Vector3 p = EnLaSilla(_espina, _pos, g, _piernas.Cadera(LocalPlayer.Transform), ref _sillaMedia);
        LocalPlayer.Transform.position = p;
        LocalPlayer.Rigidbody.position = p;
        _asientoAntes = p;
    }

    private readonly Piernas _piernas = new();

    private void PrepararPiernas()
    {
        if (!_piernas.Preparar(LocalPlayer.Animator))
            RLog.Warning("[RideableHorse] no hip bone");
    }

    private void OlvidarPiernas() => _piernas.Olvidar();

    private void PosturaJinete()
    {
        _piernas.Pegar();
        _piernas.Postura(Quaternion.Euler(_pitch, _yaw, 0f));
    }
}

/// <summary>Piernas a horcajadas (sirve para ti y para el otro jugador).</summary>
internal class Piernas
{
    private Transform _cuerpo, _musloI, _musloD, _piernaI, _piernaD, _pieI, _pieD;

    internal bool Preparar(Animator an)
    {
        Olvidar();
        if (an == null) return false;
        _cuerpo = an.transform;
        var cad = an.transform.Find("Root/Hips");
        if (cad == null) return false;
        _musloI = cad.Find("LeftUpLeg");
        _musloD = cad.Find("RightUpLeg");
        _piernaI = _musloI?.Find("LeftLeg");
        _piernaD = _musloD?.Find("RightLeg");
        _pieI = _piernaI?.Find("LeftFoot");
        _pieD = _piernaD?.Find("RightFoot");
        return _pieI != null && _pieD != null;
    }

    internal void Olvidar() => _cuerpo = _musloI = _musloD = _piernaI = _piernaD = _pieI = _pieD = null;

    /// <summary>El juego suaviza el cuerpo y la cámara respecto al jugador; a galope quedaban medio metro atrás.</summary>
    internal void Pegar()
    {
        if (_cuerpo != null)
        {
            var l = _cuerpo.localPosition;
            if (l.x * l.x + l.y * l.y + l.z * l.z > 1e-6f)
                _cuerpo.localPosition = Vector3.zero;
        }
    }

    internal void Postura(Quaternion g)
    {
        Pierna(_musloI, _piernaI, _pieI, g, -1f);
        Pierna(_musloD, _piernaD, _pieD, g, 1f);
    }

    internal Transform Muslo => _musloI;

    private Vector3 _cadera;
    private float _tCadera;

    /// <summary>De los pies a la cadera del jugador (suavizado: las poses de las armas la mueven un poco).</summary>
    internal Vector3 Cadera(Transform raiz)
    {
        Vector3 c = new(0f, 0.96f, 0.08f);
        if (_musloI != null && _musloD != null)
            c = Quaternion.Inverse(raiz.rotation) * ((_musloI.position + _musloD.position) * 0.5f - raiz.position);
        // agachado, cayendo o recién aparecido la medida no sirve: se queda cerca de lo normal
        c = new Vector3(Mathf.Clamp(c.x, -0.1f, 0.1f), Mathf.Clamp(c.y, 0.75f, 1.05f), Mathf.Clamp(c.z, -0.1f, 0.2f));
        _cadera = _cadera == Vector3.zero || Time.time - _tCadera > 1f
            ? c
            : Vector3.Lerp(_cadera, c, 1f - Mathf.Exp(-5f * Montura.Dt));
        _tCadera = Time.time;
        return raiz.rotation * _cadera;
    }

    private static void Pierna(Transform muslo, Transform pierna, Transform pie, Quaternion g, float lado)
    {
        if (muslo == null || pierna == null || pie == null) return;
        Quaternion pieRot = pie.rotation;
        Vector3 dMuslo = g * new Vector3(lado * 0.95f, -0.40f, 0.60f);      // abierto y hacia adelante
        muslo.rotation = Quaternion.FromToRotation(pierna.position - muslo.position, dMuslo) * muslo.rotation;
        Vector3 dPierna = g * new Vector3(lado * 0.08f, -1f, -0.12f);       // cae por el costado
        pierna.rotation = Quaternion.FromToRotation(pie.position - pierna.position, dPierna) * pierna.rotation;
        pie.rotation = pieRot;
    }
}
