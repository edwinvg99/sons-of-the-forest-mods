// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved. No copiar, resubir ni usar para entrenar IA / Do not copy, re-upload or use to train AI.
// ============================================================================
//  Curva de tiro: la misma curva blanca que el juego usa para las piedras y las
//  lanzas, ahora también para arcos y tirachinas.
//
//  Funciona solo, sin depender de ningún otro mod. AjustesHUD usa este mismo archivo
//  y le agrega sus opciones dentro de Nebula.
//
//  Qué hace esto:
//   - Con el arco o el tirachinas tensado enciende la curva y la marca de impacto del
//     propio juego, sin redibujar nada. (La ballesta tapa la vista: queda como viene.)
//   - Le da el punto y la dirección de los que de verdad sale el proyectil.
//   - Al soltar, la animación del arco mueve la flecha hasta medio grado antes de que
//     salga: aquí sale justo por donde la curva estaba marcando.
//   - Con el arco tensado del todo acerca la vista (zoom, con el sistema del juego) y la corre
//     un poco arriba y a un lado, para ver la caída de costado.
// ============================================================================
using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using RedLoader;
using RedLoader.Utils;
using Sons.FieldOfView;
using Sons.Weapon;
using TheForest.Utils;
using UnityEngine;

#if AJUSTESHUD
namespace AjustesHUD;
#else
namespace PreciseBowAim;
#endif

internal static partial class CurvaTiro
{
    private const int Arco = 1, Tirachinas = 4;

    // --- opciones, leídas una vez por segundo ---
    private static bool _on = true;
    private static int _para = Arco | Tirachinas;
    private static float _ancho = 1f, _proxOpciones;

    // --- arma en la mano ---
    private static IntPtr _objeto;
    private static RangedWeapon _arma;
    private static RangedWeaponController _ctrl;
    private static int _tipo;
    private static bool _visible;
    private static IntPtr _pintada;
    private static Renderer _punto;
    private static float _escala, _anchoPuesto, _tamPuesto;
    private static string _colorPuesto;
    private static float _listaDesde = -1f, _proxBusca;

    // --- zoom al tensar ---
    private static FovManager _vista;
    private static bool _zoom;
    private static float _rapidez, _moviendoHasta;
    private static AnimationCurve _suave;

    // --- lo último que mostró la curva ---
    private static IntPtr _punteroArma;
    private static Vector3 _origen, _direccion, _jugador;
    private static float _cuando = -9f;
    private static int _municion = int.MinValue;

    private static GameObject _prefabCurva, _prefabMarca;
    private static float _proxPrefab;
    private static bool _avisoError;

    public static void Instalar(HarmonyLib.Harmony h)
    {
        var t = typeof(RangedWeapon);
        h.Patch(AccessTools.Method(t, "SimulateTrajectory", new[] { typeof(Vector3), typeof(Vector3) }),
            prefix: new HarmonyMethod(typeof(CurvaTiro), nameof(AntesDeSimular)));
        h.Patch(AccessTools.Method(t, "Shoot", new[] { typeof(Vector3), typeof(float), typeof(int) }),
            prefix: new HarmonyMethod(typeof(CurvaTiro), nameof(AntesDeDisparar)) { priority = Priority.First },
            postfix: new HarmonyMethod(typeof(CurvaTiro), nameof(DespuesDeDisparar)));
    }

    // ------------------------------------------------------------ cada cuadro
    public static void Actualizar()
    {
        try
        {
            Devolver();
            if (Time.time < _moviendoHasta) Compensar();
            if (LocalPlayer.Transform == null)
            {
                if (_arma is not null)
                    Soltar();
                _esperando = false;
                _cuanto = 0f;
                return;
            }
            if (Time.unscaledTime >= _proxOpciones)
            {
                _proxOpciones = Time.unscaledTime + 1f;
                LeerOpciones();
            }

            var obj = LocalPlayer.Inventory?.RightHandItem?.ItemObject;
            IntPtr p = obj == null ? IntPtr.Zero : obj.Pointer;
            if (p != _objeto)
            {
                Soltar();
                _objeto = p;
                _proxBusca = 0f;
                _buscas = 0;
            }
            // El control del arma tarda unos instantes en aparecer después de sacarla.
            if (_ctrl is null && p != IntPtr.Zero && _buscas < 20 && Time.unscaledTime >= _proxBusca)
            {
                _proxBusca = Time.unscaledTime + 0.25f;
                _buscas++;
                Tomar(obj);
            }
            if (_tipo == 0) return;
            if (_ctrl == null || _arma == null)
            {
                Soltar();
                _objeto = IntPtr.Zero;
                return;
            }

            bool lista = !_ctrl._isReloading && _ctrl._isCharging && _ctrl._attackState == RangedWeaponController.AttackState.MidAttack;
            if (!lista)
                _listaDesde = -1f;
            else if (_listaDesde < 0f) _listaDesde = Time.time;
            // Un instante de espera: mientras el arma sube, la curva barrería la pantalla.
            lista = lista && Time.time - _listaDesde >= 0.12f;

            lista = lista && _on;     // el interruptor general apaga curva, zoom y vista de costado
            bool curva = lista && Config.Curva.Value && (_para & _tipo) != 0;
            if (curva != _visible && (!curva || Prefabs())) Mostrar(curva);
            if (_visible) Aspecto();
            bool zoom = lista && _tipo == Arco && Config.ZoomArco.Value;
            if (zoom != _zoom) Acercar(zoom);
            _costado = lista && _tipo == Arco && Config.VistaCostado.Value;
            if (_costado && !_enganchado) Enganchar(true);
        }
        catch (Exception ex) { Avisar(ex); }
    }

    private static int _buscas;

    private static void Tomar(GameObject obj)
    {
        _arma = obj.GetComponentInChildren<RangedWeapon>(true);
        if (_arma == null) return;
        _ctrl = obj.GetComponentInChildren<RangedWeaponController>(true);
        _tipo = _ctrl == null ? 0
            : _ctrl.TryCast<BowWeaponController>() != null ? Arco
            : _ctrl.TryCast<SlingshotWeaponController>() != null ? Tirachinas : 0;
        _punteroArma = _arma.Pointer;
        _municion = int.MinValue;
        _proxOpciones = 0f;
    }

    private static void Soltar()
    {
        if (_visible && _arma != null) Mostrar(false);
        if (_zoom) Acercar(false);
        _costado = false;
        _arma = null;
        _ctrl = null;
        _tipo = 0;
        _visible = false;
        _listaDesde = -1f;
        _punteroArma = IntPtr.Zero;
        _cuando = -9f;
        _objeto = IntPtr.Zero;
    }

    private static void Mostrar(bool si)
    {
        _visible = si;
        if (si)
        {
            if (_arma._trajectoryPathPrefab == null) _arma._trajectoryPathPrefab = _prefabCurva;
            if (_arma._impactTargetPrefab == null) _arma._impactTargetPrefab = _prefabMarca;
        }
        _arma.ShowImpactLocation(si);
    }

    /// <summary>Acerca o devuelve la vista. Lo mueve el juego, con el mismo sistema de cuando apuntas con una pistola.</summary>
    private static void Acercar(bool si)
    {
        _zoom = si;
        if (_vista == null)
        {
            _vista = _ctrl != null ? _ctrl._cameraFovManager : null;
            if (_vista == null) _vista = UnityEngine.Object.FindObjectOfType<FovManager>();
            if (_vista == null) return;
        }
        _suave ??= AnimationCurve.Linear(0f, 1.7f, 1f, 0.3f);     // arranca rápido y frena al llegar
        float normal = _vista._defaultFov, aumento = Mathf.Clamp(Config.ZoomCuanto.Value, 1f, 4f);
        float cerca = 2f * Mathf.Rad2Deg * Mathf.Atan(Mathf.Tan(normal * 0.5f * Mathf.Deg2Rad) / aumento);
        float rapidez = Mathf.Max(1f, normal - cerca) * 1.2f / Mathf.Clamp(Config.ZoomTiempo.Value, 0.05f, 2f);
        _rapidez = si ? rapidez : rapidez * 1.5f;
        _moviendoHasta = Time.time + 4f;
        if (si)
            _vista.RegisterOffset(LocalPlayer.Transform, cerca - normal, _rapidez, _suave);
        else _vista.Unregister(LocalPlayer.Transform, _rapidez, _suave);
        Compensar();
    }

    /// <summary>El juego multiplica la rapidez dos veces por la duración del cuadro: sin esto el zoom tardaría distinto según los FPS.</summary>
    private static void Compensar()
    {
        if (_vista == null)
        {
            _moviendoHasta = 0f;
            return;
        }
        var fuente = _vista._activeSource;
        if (_zoom ? fuente != null && fuente.Pointer == LocalPlayer.Transform.Pointer : fuente == null)
            _vista._currentSpeed = _rapidez / Mathf.Max(Time.deltaTime, 0.001f);
        else _moviendoHasta = 0f;     // otra cosa del juego tomó el control de la vista
    }

    // ------------------------------------------------------------ vista de costado
    // La cámara se corre solo para dibujar y vuelve a su sitio antes de que el juego la use: ni el tiro ni lo que
    // señalas con la mira cambian.
    private static bool _costado, _corrida, _pendiente;
    private static float _cuanto;
    private static Transform _camara;
    private static Vector3 _puesta, _propia;

    // El aviso de la interfaz llega cuando el juego ya acomodó cámara, brazos y flecha, y justo antes de dibujar.
    private static bool _enganchado;
    private static Canvas.WillRenderCanvases _aviso;

    private static void Enganchar(bool si)
    {
        _enganchado = si;
        _aviso ??= Il2CppInterop.Runtime.DelegateSupport.ConvertDelegate<Canvas.WillRenderCanvases>((Action)Correr);
        Canvas.remove_willRenderCanvases(_aviso);
        if (si) Canvas.add_willRenderCanvases(_aviso);
    }

    // El modo foto también lleva la cámara: si los dos la mueven, cada uno devuelve lo que puso el otro y se va al cielo.
    private static Func<bool> _enFoto;

    private static bool EnFoto()
    {
        if (_enFoto == null)
        {
            var f = AccessTools.TypeByName("PhotoMode.Camarografo")?.GetField("Activo", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);
            _enFoto = f == null || f.FieldType != typeof(bool)
                ? () => false
                : System.Linq.Expressions.Expression.Lambda<Func<bool>>(System.Linq.Expressions.Expression.Field(null, f)).Compile();
        }
        return _enFoto();
    }

    private static void Correr()
    {
        if (_pendiente)
        {
            _pendiente = false;
            if (_camara != null && _camara.localPosition == _puesta)
                _camara.localPosition = _propia;
        }
        if (!_costado && _cuanto <= 0f)
        {
            Enganchar(false);
            return;
        }
        try
        {
            _cuanto = Mathf.MoveTowards(_cuanto, _costado ? 1f : 0f, Time.deltaTime / Mathf.Clamp(Config.ZoomTiempo.Value, 0.05f, 2f) * (_costado ? 1f : 1.5f));
            if (_cuanto <= 0f || LocalPlayer.Transform == null || EnFoto()) return;
            if (_camara == null)
            {
                _camara = LocalPlayer.MainCamTr;
                if (_camara == null) return;
            }
            float k = _cuanto * _cuanto * (3f - 2f * _cuanto);
            Vector3 paso = _camara.right * (Config.VistaLado.Value * 0.01f * k) + _camara.up * (Config.VistaArriba.Value * 0.01f * k);
            float largo = paso.magnitude;
            if (largo < 0.001f) return;
            Vector3 desde = _camara.position, hacia = paso / largo;
            largo = Hueco(desde, hacia, largo);
            _propia = _camara.localPosition;
            _camara.position = desde + hacia * largo;
            _puesta = _camara.localPosition;
            _corrida = true;
            if (!_esperando)
            {
                _esperando = true;
                Coroutines.Start(TrasDibujar());
            }
        }
        catch (Exception ex) { Avisar(ex); }
    }

    // Que la vista no se meta dentro de una pared o un tronco. Tu propio personaje no cuenta: al caminar de lado, la pieza
    // con la que el juego te separa de las paredes ("WallPusher") quedaba delante y la vista saltaba en cada cuadro.
    private static Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<RaycastHit> _choques;
    private static float _tope = 9f;

    private static float Hueco(Vector3 desde, Vector3 hacia, float largo)
    {
        _choques ??= new Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<RaycastHit>(12);
        int n = Physics.RaycastNonAlloc(desde, hacia, _choques, largo + 0.15f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        float libre = 9f;
        for (int i = 0; i < n; i++)
        {
            var c = _choques[i];
            float d = Mathf.Max(0f, c.distance - 0.15f);
            if (d < libre && !c.transform.IsChildOf(LocalPlayer.Transform)) libre = d;
        }
        // Entra rápido y vuelve despacio: pasar junto a un árbol no da tirones.
        if (libre < largo)
            _tope = Mathf.MoveTowards(Mathf.Min(_tope, largo), libre, (libre < _tope ? 6f : 1.2f) * Time.deltaTime);
        else if (_tope < largo) _tope += 1.2f * Time.deltaTime;
        if (_tope >= largo)
        {
            _tope = 9f;
            return largo;
        }
        return _tope;
    }

    // Apenas se dibuja el cuadro la cámara vuelve a su sitio: el juego acomoda la flecha según dónde está la cámara.
    private static bool _esperando;
    private static WaitForEndOfFrame _finDeCuadro;

    private static System.Collections.IEnumerator TrasDibujar()
    {
        _finDeCuadro ??= new WaitForEndOfFrame();
        do
        {
            yield return _finDeCuadro;
            Devolver();
        }
        while (_costado || _cuanto > 0f);
        _esperando = false;
    }

    private static void Devolver()
    {
        if (!_corrida) return;
        _corrida = false;
        if (_camara == null) return;
        if (_camara.localPosition == _puesta)
            _camara.localPosition = _propia;
        else _pendiente = true;      // otro mod la movió después: se mira otra vez en el cuadro siguiente
    }

    /// <summary>La curva y la marca del juego, tomadas de un arma que las traiga (la piedra).</summary>
    private static bool Prefabs()
    {
        if (_arma._trajectoryPathPrefab != null && _arma._impactTargetPrefab != null) return true;
        if (_prefabCurva != null && _prefabMarca != null) return true;
        if (Time.unscaledTime < _proxPrefab) return false;
        _proxPrefab = Time.unscaledTime + 10f;
        foreach (var a in Resources.FindObjectsOfTypeAll<RangedWeapon>())
        {
            if (a == null || a._trajectoryPathPrefab == null || a._impactTargetPrefab == null) continue;
            _prefabCurva = a._trajectoryPathPrefab;
            _prefabMarca = a._impactTargetPrefab;
            return true;
        }
        return false;
    }

    // ------------------------------------------------------------ de dónde sale
    /// <summary>El juego calcula la curva desde la cámara (así lanza piedras y lanzas); estas armas disparan desde la flecha.</summary>
    public static void AntesDeSimular(RangedWeapon __instance, ref Vector3 position, ref Vector3 direction)
    {
        if (!_visible || __instance is null || __instance.Pointer != _punteroArma) return;
        // Con el modo foto la cámara se va por su lado y el juego apuntaría hacia donde ella mira: se queda el último tiro.
        if (_cuando > 0f && EnFoto())
        {
            position = _origen;
            direction = _direccion;
            return;
        }
        try
        {
            Transform t = __instance._useModifiedScreenPostion || __instance.HasLaserSight()
                ? (__instance._aimTransform != null ? __instance._aimTransform : __instance._projectileTransform)
                : __instance._projectilePhysicalSpawnPoint;
            if (t == null) return;
            direction = t.forward;
            position = t.position + direction * __instance._traceForwardOffset;
            _origen = position;
            _direccion = direction;
            _jugador = LocalPlayer.Transform.position;
            _cuando = Time.time;
            Municion(__instance);
        }
        catch (Exception ex) { Avisar(ex); }
    }

    /// <summary>El juego copia los datos de la flecha una sola vez: al cambiar de tipo hay que ponerlos al día.</summary>
    private static void Municion(RangedWeapon a)
    {
        var m = a._ammo;
        if (m == null || m._type == _municion) return;
        var real = m._properties?.ProjectileInfo?.TryCast<Ballistics.BulletInfo>();
        var sim = a._simulatedBulletInfo;
        if (real == null || sim == null) return;
        sim.maxSpeed = real.maxSpeed;
        sim.weight = real.weight;
        sim.diameter = real.diameter;
        sim.dragCoefficient = real.dragCoefficient;
        sim.hitMask = real.hitMask;
        _municion = m._type;
    }

    public static void AntesDeDisparar(RangedWeapon __instance, ref Vector3 direction, out (Transform t, Vector3 p, Transform v, Vector3 pv) __state)
    {
        __state = default;
        if (__instance is null || __instance.Pointer != _punteroArma || Time.time - _cuando > 0.5f) return;
        try
        {
            var t = __instance.physicalSpawnPoint;
            if (t == null) return;
            // El juego dibuja la piedra saliendo de la mano, casi medio metro al lado de la que de verdad golpea, y al caer
            // todavía va 30 cm corrida: parecía que el punto mentía. Aquí las dos salen del mismo sitio.
            var v = _visible && _tipo == Tirachinas ? __instance._projectileVisualTransform : null;
            if (v == null || v.Pointer == t.Pointer || t.IsChildOf(v) || v.IsChildOf(t)) v = null;
            __state = (t, t.localPosition, v, v is null ? default : v.localPosition);
            direction = _direccion;
            t.position = _origen + (LocalPlayer.Transform.position - _jugador) - _direccion * __instance._traceForwardOffset;
            if (v is not null) v.position = t.position;
        }
        catch (Exception ex) { Avisar(ex); }
    }

    public static void DespuesDeDisparar((Transform t, Vector3 p, Transform v, Vector3 pv) __state)
    {
        if (__state.t is null) return;
        try
        {
            __state.t.localPosition = __state.p;
            if (__state.v is not null)
                __state.v.localPosition = __state.pv;
        }
        catch (Exception ex)
        {
            Avisar(ex);
        }
        _cuando = -9f;
    }

    // ------------------------------------------------------------ opciones
    // LeerOpciones: cada mod lee las suyas (PreciseBowAim.cs aquí; CurvaNebula.cs en AjustesHUD).

    /// <summary>
    /// La flecha sale casi en línea con tu ojo, así que el arco y la mano taparían la curva: se pinta por encima.
    /// La línea y el punto crecen con la distancia para que se vean del mismo tamaño de cerca y de lejos.
    /// </summary>
    private static void Aspecto()
    {
        var linea = _arma._trajectoryPathInstance;
        var marca = _arma._impactTargetInstance;
        if (linea == null || marca == null) return;
        if (_pintada != linea.Pointer)
        {
            _pintada = linea.Pointer;
            _escala = 0f;
            _punto = null;
            PorEncima(linea);
            // La marca del juego es una mancha blanca con una cruz: aquí queda solo su esfera, como un punto de color.
            foreach (var d in marca.GetComponentsInChildren<Renderer>(true))
            {
                if (_punto != null || d.name != "Sphere")
                {
                    d.enabled = false;
                    continue;
                }
                PorEncima(d);
                d.material.renderQueue = 3050;     // encima de la punta de la curva
                _punto = d;
                d.transform.localPosition = Vector3.zero;
                // El juego la trae apagada.
                for (var t = d.transform; t != null && t.Pointer != marca.transform.Pointer; t = t.parent)
                    t.gameObject.SetActive(true);
            }
        }
        float lejos = Vector3.Distance(_origen, marca.transform.position), tam = Config.PuntoTam.Value;
        string color = Config.PuntoColor.Value;
        if (Mathf.Abs(lejos - _escala) < 0.02f * lejos
            && _anchoPuesto == _ancho
            && _tamPuesto == tam
            && (object)_colorPuesto == (object)color)
            return;
        _escala = lejos;
        _anchoPuesto = _ancho;
        _tamPuesto = tam;
        _colorPuesto = color;
        linea.widthMultiplier = _ancho * Mathf.Clamp(lejos / 18f, 0.5f, 6f);
        if (_punto == null) return;
        _punto.transform.localScale = Vector3.one * (Mathf.Max(lejos, 1.5f) * tam * 0.1f * Mathf.Deg2Rad);    // tam 5 = medio grado
        _punto.material.SetColor("_UnlitColor", color switch
        {
            "Verde" or "Green" => new Color(0.1f, 1f, 0.1f),
            "Azul" or "Blue" => new Color(0.1f, 0.5f, 1f),
            "Amarillo" or "Yellow" => new Color(1f, 0.85f, 0f),
            "Blanco" or "White" => Color.white,
            _ => new Color(1f, 0.03f, 0.03f)
        });
    }

    // Copia propia del material: las piedras y las lanzas siguen como las trae el juego.
    private static void PorEncima(Renderer r)
    {
        var m = r.material;
        m.SetFloat("_ZTestDepthEqualForOpaque", 8f);
        m.SetFloat("_ZTestTransparent", 8f);
    }

    private static void Avisar(Exception ex)
    {
        if (_avisoError) return;
        _avisoError = true;
        RLog.Error("[BowAim] " + ex);
    }
}
