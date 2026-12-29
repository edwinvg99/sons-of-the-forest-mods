// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved. No copiar, resubir ni usar para entrenar IA / Do not copy, re-upload or use to train AI.
// ============================================================================
//  Barras de Vida - mod propio para Sons Of The Forest (RedLoader)
//
//  Muestra una barra de vida pequeña y fina sobre los enemigos que golpeas.
//  - Opción "siempre": barra en todos los enemigos que ves; si no, solo al golpearlos.
//  - Solo se dibuja si lo estás viendo: si hay pared, roca o terreno en medio, no sale.
//  - Se desvanece sola unos segundos después del último golpe.
//  - Un tramo claro muestra el daño que acabas de hacer y baja poco a poco.
//  - Todo se ajusta desde el menú de Mods del juego (Ajustes > Mods).
// ============================================================================
using System;
using System.Collections.Generic;
using Il2CppInterop.Runtime.Injection;
using RedLoader;
using Sons.Ai.Vail;
using SonsSdk;
using SonsSdk.Attributes;
using SUI;
using UnityEngine;

using static Comun.Idioma;

namespace EnemyHealthBars;

[SettingsUiMode(SettingsUiMode.ESettingsUiMode.OptIn)]
public static class Config
{
    public static ConfigCategory Category { get; private set; }

    [SettingsUiInclude] public static ConfigEntry<bool> Activado { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<bool> SiempreVisible { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<float> DistanciaSiempre { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<bool> MostrarAnimales { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<bool> HeridosCerca { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<bool> MostrarNumero { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<float> SegundosVisible { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<float> Tamano { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<float> Opacidad { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<float> DistanciaMaxima { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<bool> Textos { get; private set; }

    public static void Init()
    {
        Category = ConfigSystem.CreateFileCategory("EnemyHealthBars", T("Barras de vida", "Enemy Health Bars"), "EnemyHealthBars.cfg");
        Textos = Comun.EnPantalla.Crear(Category);

        Activado = Category.CreateEntry("activado", true, T("Mostrar barras de vida", "Show health bars"),
            T("Activa o desactiva todo el mod.", "Turns the whole mod on or off."));
        SiempreVisible = Category.CreateEntry("siempre", true, T("Siempre en enemigos que veo", "Always on enemies I can see"),
            T("Muestra la barra de todos los enemigos que estás viendo (sin paredes en medio), aunque no los hayas golpeado.", "Shows the bar of every enemy you can see (no walls in between), even if you have not hit them. Off: only after someone hits them."));
        DistanciaSiempre = Category.CreateEntry("distancia_siempre", 35f, T("Distancia para 'siempre' (metros)", "Distance for 'always' (meters)"),
            T("Hasta qué distancia se ven las barras de enemigos que no has golpeado.", "How far you see the bars of enemies that have not been hit."));
        DistanciaSiempre.SetRange(5f, 100f);
        MostrarAnimales = Category.CreateEntry("animales", false, T("También en animales", "Animals too"),
            T("Mostrar la barra también en los animales.", "Shows the bar on animals as well."));
        HeridosCerca = Category.CreateEntry("heridos_cerca", true, T("Heridos cercanos siempre visibles", "Keep nearby wounded visible"),
            T("Un enemigo que ya golpeaste sigue mostrando su barra mientras esté muy cerca de ti.", "A wounded enemy keeps its bar while it is very close to you."));
        MostrarNumero = Category.CreateEntry("numero", false, T("Mostrar número de vida", "Show the health number"),
            T("Muestra la vida que le queda en números junto a la barra.", "Shows the remaining health as a number next to the bar."));

        SegundosVisible = Category.CreateEntry("segundos", 5f, T("Segundos visible tras golpear", "Seconds visible after a hit"),
            T("Cuánto tiempo se ve la barra después del último golpe.", "How long the bar stays after the last hit."));
        SegundosVisible.SetRange(1f, 20f);
        Tamano = Category.CreateEntry("tamano", 1f, T("Tamaño de la barra", "Bar size"),
            T("1 = normal. Más alto = más grande.", "1 = normal. Higher = bigger."));
        Tamano.SetRange(0.5f, 2f);
        Opacidad = Category.CreateEntry("opacidad", 0.85f, T("Opacidad", "Opacity"),
            T("Qué tan visible es la barra (1 = totalmente opaca).", "How solid the bar looks (1 = fully opaque)."));
        Opacidad.SetRange(0.2f, 1f);
        DistanciaMaxima = Category.CreateEntry("distancia", 60f, T("Distancia máxima (metros)", "Maximum distance (meters)"),
            T("Más lejos de esto no se dibujan barras.", "No bars are drawn farther than this."));
        DistanciaMaxima.SetRange(10f, 150f);
    }
}

public class BarrasDeVidaMod : SonsMod
{
    internal static EventoVida Red;

    protected override void OnSdkInitialized()
    {
        Config.Init();      // aquí ya se sabe el idioma del juego
        Comun.AjustesPropios.Crear(this, typeof(Config));
        Ayuda.Crear();

        ClassInjector.RegisterTypeInIl2Cpp<DibujanteBarras>();
        var go = new GameObject("EnemyHealthBars");
        UnityEngine.Object.DontDestroyOnLoad(go);
        go.hideFlags = HideFlags.HideAndDontSave;
        go.AddComponent<DibujanteBarras>();

        Red = new EventoVida();
        SonsSdk.Networking.Packets.Register(Red);
        try
        {
            new HarmonyLib.Harmony("edwingg.enemyhealthbars.red").PatchAll(typeof(PaquetePerdido));
        }
        catch (Exception ex)
        {
            RLog.Warning("[HealthBars] lost packets: " + ex.Message);
        }
        RLog.Msg("Enemy Health Bars 1.0.1 loaded.");
    }
}

/// <summary>Componente que sigue la vida de los enemigos y dibuja las barras.</summary>
public class DibujanteBarras : MonoBehaviour
{
    public DibujanteBarras(IntPtr ptr) : base(ptr) { }

    // Lo que recordamos de cada enemigo, por su id de Unity.
    private sealed class Estado
    {
        public VailActor Actor;
        public float Vida, Max = 1f;      // vida real (la de este PC si eres anfitrión; la que manda el anfitrión si eres invitado)
        public float VidaAnterior;        // vida en la revisión anterior
        public float VidaMostrada;        // tramo claro de "daño reciente" que baja suave
        public float UltimoGolpe = -999f; // momento (Time.time) del último daño
        public bool FueGolpeado;          // alguna vez le quitaron vida
        public float MuerteEn = -999f;    // cuándo murió (para mostrar la barra vacía un momento)
        public float Altura = -1f;        // altura de la cabeza sobre sus pies
        public float ProximaAltura;       // cuándo recalcular la altura
        public Transform[] Cabezas;       // huesos de cabeza, cuello, espalda y hombros: la barra sigue al más alto
        public bool SinCabeza;            // cuerpos que no terminan en una cabeza (Legsy, Holey, el jefe mutante)
        public Vector3 Punta;             // lo más alto del cuerpo, contado desde sus pies (suavizado)
        public bool ConPunta;
        public Vector3 Meta;              // hacia dónde va Punta
        public float ProximaMeta;
        public float VistoEn;             // para olvidar enemigos que ya no existen
        public bool Visible;              // ¿lo estás viendo? (sin paredes, rocas ni terreno en medio)
        public float ProximaVista;        // cuándo volver a comprobar la línea de visión
    }

    private readonly Dictionary<int, Estado> _estados = new();
    private readonly List<Estado> _activos = new(); // solo los que pueden tener barra ahora mismo
    private Camera _cam;
    private float _proximaLimpieza;
    private float _proximaRevision;
    private float _proximoReparto;
    private bool _enPartida;
    private bool _errorAvisado;

    private const float DistanciaCerca = 12f;     // "heridos cercanos"
    private const float Desvanecer = 1f;          // último segundo: la barra se va apagando
    private const float DuracionMuerte = 1.5f;    // barra vacía que se ve al matar
    private const float IntervaloRevision = 0.1f; // revisar vidas 10 veces por segundo

    private void Start()
    {
        useGUILayout = false; // optimización: Unity se salta una pasada entera de OnGUI
    }

    private void Update()
    {
        float ahora = Time.time;
#if PRUEBA
        Prueba.Paso(BarrasDeVidaMod.Red);
#endif
        if (ahora < _proximaRevision) return;
        _proximaRevision = ahora + IntervaloRevision;
        try
        {
            if (_cam == null) _cam = Camera.main;
            var lista = VailActorManager._instance?._activeActors;
            _activos.Clear();
            bool enRed = EnRed(), invitado = enRed && BoltNetwork.isClient;
#if PRUEBA
            enRed = invitado = true;
            var crono = System.Diagnostics.Stopwatch.StartNew();
#endif
            var red = BarrasDeVidaMod.Red;
            if (enRed != _enPartida)
            {
                _enPartida = enRed;
                red.Olvidar();
                _estados.Clear();
            }
            if (lista == null || _cam == null) return;

            // El anfitrión reparte la vida aunque él mismo tenga las barras apagadas.
#if !PRUEBA
            if (!invitado)
#endif
            if (enRed && red.HayInvitados && ahora >= _proximoReparto)
            {
                _proximoReparto = ahora + 0.2f;
                red.Repartir(lista);
            }
            if (!Config.Activado.Value) return;

            Vector3 posJugador = _cam.transform.position;
            float durar = Config.SegundosVisible.Value;
            float maxDist = Config.DistanciaMaxima.Value;
            float distSiempre = Mathf.Min(Config.DistanciaSiempre.Value, maxDist);
            if (invitado) red.Saludar(posJugador, maxDist, Config.MostrarAnimales.Value);

            for (int i = 0; i < lista.Count; i++)
            {
                VailActor a = lista[i];
                if (a == null || !EsObjetivo(a, Config.MostrarAnimales.Value)) continue;

                float dist = Vector3.Distance(a.transform.position, posJugador);
                if (invitado && dist > maxDist) continue;
                int id = a.GetInstanceID();
                float vida, max;
                if (!invitado)
                {
                    if (!VidaDeAqui(a, out vida, out max)) continue;
                }
                else if (!red.Vida(IdRed(a), out vida, out max))
                {
                    // Sin dato del anfitrión no se inventa una barra. Si acaba de morir, sí se sabe: está vacía.
                    if (!a._isDead || !_estados.TryGetValue(id, out var previo)) continue;
                    vida = 0f;
                    max = previo.Max;
                }
                bool muerto = a._isDead || vida <= 0f;
                if (muerto) vida = 0f;

                if (!_estados.TryGetValue(id, out var e))
                {
                    if (muerto) continue; // ya estaba muerto cuando lo vimos por primera vez
                    e = new Estado { VidaAnterior = vida, VidaMostrada = vida };
                    _estados[id] = e;
                }
                e.Actor = a;
                e.VistoEn = ahora;
                e.Vida = Mathf.Max(0f, vida);
                e.Max = Mathf.Max(1f, max);
                if (!muerto) e.MuerteEn = -999f;

                if (vida < e.VidaAnterior - 0.01f)
                {
                    // ¡Le quitaron vida! (tú, otro jugador, Kelvin, una trampa...). También cuenta el golpe que lo mata.
                    if (ahora - e.UltimoGolpe > durar) e.VidaMostrada = e.VidaAnterior;
                    e.UltimoGolpe = ahora;
                    e.FueGolpeado = true;
                }
                if (muerto && e.MuerteEn < 0f && e.VidaAnterior > 0f) e.MuerteEn = ahora;
                e.VidaAnterior = vida;

                if (dist > maxDist) continue;

                bool entra;
                if (muerto)
                    entra = e.MuerteEn > 0f && ahora - e.MuerteEn < DuracionMuerte;
                else
                    entra = (Config.SiempreVisible.Value && dist < distSiempre)
                            || (e.FueGolpeado && ahora - e.UltimoGolpe < durar + 0.2f)
                            || (Config.HeridosCerca.Value && e.FueGolpeado && dist < DistanciaCerca + 3f);
                if (entra) _activos.Add(e);
            }

            // Olvidar enemigos que ya no están (cada 10 s).
            if (ahora > _proximaLimpieza)
            {
                _proximaLimpieza = ahora + 10f;
                var viejos = new List<int>();
                foreach (var kv in _estados)
                    if (ahora - kv.Value.VistoEn > 30f) viejos.Add(kv.Key);
                foreach (int k in viejos) _estados.Remove(k);
            }
#if PRUEBA
            Prueba.Ms += crono.Elapsed.TotalMilliseconds;
            Prueba.Vueltas++;
#endif
        }
        catch (Exception ex)
        {
            AvisarError(ex);
        }
    }

    private void OnGUI()
    {
        if (!Config.Activado.Value || !Comun.EnPantalla.Si || Event.current.type != EventType.Repaint) return;
        try
        {
            if (_cam == null || _activos.Count == 0) return;

            float ahora = Time.time;
            float durar = Config.SegundosVisible.Value;
            float distSiempre = Mathf.Min(Config.DistanciaSiempre.Value, Config.DistanciaMaxima.Value);
            Vector3 posCam = _cam.transform.position;

            for (int i = 0; i < _activos.Count; i++)
            {
                Estado e = _activos[i];
                VailActor a = e.Actor;
                if (a == null) continue;

                Vector3 pies = a.transform.position;
                float dist = Vector3.Distance(posCam, pies);
                float vida = e.Vida;
                float max = e.Max;
                bool muerto = a._isDead || vida <= 0f;

                // El tramo de daño reciente baja suave.
                if (vida > e.VidaMostrada) e.VidaMostrada = vida;
                e.VidaMostrada = Mathf.MoveTowards(e.VidaMostrada, vida, Mathf.Max(5f, max * 0.6f) * Time.deltaTime);

                // ¿Qué tan visible? (0 = nada, 1 = completa)
                float alfa;
                float desde = ahora - e.UltimoGolpe;
                if (muerto)
                {
                    if (e.MuerteEn < 0f) continue;
                    alfa = Mathf.Clamp01(1f - (ahora - e.MuerteEn) / DuracionMuerte);
                    vida = 0f;
                }
                else if (e.FueGolpeado && desde < durar)
                    alfa = Mathf.Clamp01((durar - desde) / Desvanecer);
                else if (Config.SiempreVisible.Value && dist < distSiempre)
                    alfa = (vida < max - 0.5f ? 1f : 0.7f) * Mathf.Clamp01((distSiempre - dist) / 5f);
                else if (Config.HeridosCerca.Value && e.FueGolpeado && dist < DistanciaCerca && vida < max - 0.5f)
                    alfa = Mathf.Clamp01((DistanciaCerca - dist) / 3f);
                else
                    continue;
                if (alfa <= 0.01f) continue;

                // Altura de la cabeza (se recalcula cada 2 s: al agacharse o caer cambia).
                if (e.Altura < 0f || ahora >= e.ProximaAltura)
                {
                    e.Altura = CalcularAltura(a);
                    e.ProximaAltura = ahora + 2f;
                }
#if PRUEBA
                var cr = System.Diagnostics.Stopwatch.StartNew();
#endif
                Vector3 sobreCabeza = pies + SobreCabeza(e, pies) + Vector3.up * 0.3f;
#if PRUEBA
                Prueba.Hueso(cr.Elapsed.TotalMilliseconds);
#endif
                Vector3 p = _cam.WorldToScreenPoint(sobreCabeza);
                if (p.z <= 0f) continue; // detrás de la cámara
                if (p.x < -50f || p.x > Screen.width + 50f || p.y < -50f || p.y > Screen.height + 50f)
                    continue; // fuera de la pantalla

                // Solo si lo estás viendo: nada de barras a través de paredes (5 comprobaciones por segundo).
                if (ahora >= e.ProximaVista)
                {
                    e.ProximaVista = ahora + 0.2f;
                    e.Visible = LoVeo(posCam, a, e.ConPunta ? Mathf.Max(0.4f, e.Punta.y) : e.Altura);
                }
                if (!e.Visible && !muerto) continue;

#if PRUEBA
                Prueba.Medir(a, sobreCabeza.y - pies.y, p.y, _cam, dist);
#endif
                DibujarBarra(new Vector2(p.x, Screen.height - p.y), dist, vida, e.VidaMostrada, max,
                    alfa * Config.Opacidad.Value);
            }
        }
        catch (Exception ex)
        {
            AvisarError(ex);
        }
    }

    /// <summary>Al salir de una partida la red se apaga por partes y preguntar da error: en ese momento ya no hay red.</summary>
    private static bool EnRed()
    {
        try
        {
            return BoltNetwork.isRunning && !BoltNetwork.IsSinglePlayer;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>Identificador del enemigo en la red: es el mismo en los dos PC (0 = no está en la red).</summary>
    internal static ulong IdRed(VailActor a)
    {
#if PRUEBA
        if (!BoltNetwork.isRunning) return (ulong)(uint)a.GetInstanceID();
#endif
        var n = a._actorNetworked;
        if (n == null) return 0;
        var ent = n.entity;
        return ent != null && ent.isAttached ? ent.networkId.Packed : 0;
    }

    /// <summary>La vida según este PC. Un enemigo recién aparecido puede no tenerla lista todavía.</summary>
    internal static bool VidaDeAqui(VailActor a, out float vida, out float max)
    {
        vida = max = 0f;
        if (a._statsManager == null || a._statsManager.GetStatsManager() == null) return false;
        vida = a.GetHealth();
        max = a.GetMaxHealth();
        return true;
    }

    internal static bool EsObjetivo(VailActor a, bool animales)
    {
        var tipo = a.TypeId;
        if (tipo == VailActorTypeId.Robby || tipo == VailActorTypeId.Virginia) return false; // aliados
        if (a.ClassId == VailActorClassId.Animal) return animales;
        return true;
    }

    /// <summary>
    /// ¿Hay línea de visión desde tu cámara hasta el enemigo? Prueba la cabeza y el pecho.
    /// Chocar con el propio enemigo (u otro enemigo delante) no lo oculta.
    /// </summary>
    private static bool LoVeo(Vector3 ojo, VailActor a, float altura)
    {
        try
        {
            Vector3 pies = a.transform.position;
            return RayoLibre(ojo, pies + Vector3.up * (altura * 0.9f), a)
                || RayoLibre(ojo, pies + Vector3.up * (altura * 0.6f), a)
                || RayoLibre(ojo, pies + Vector3.up * (altura * 0.3f), a);
        }
        catch
        {
            return false;
        }
    }

    private static bool RayoLibre(Vector3 desde, Vector3 hasta, VailActor objetivo)
    {
        // Empezar medio metro por delante de la cámara, para no chocar con tu propio cuerpo o arma.
        Vector3 dir = hasta - desde;
        if (dir.magnitude > 1f) desde += dir.normalized * 0.5f;
        float largo = Vector3.Distance(desde, hasta);
        if (!Physics.Linecast(desde, hasta, out RaycastHit hit, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            return true;
        // Lo que choca muy cerca del enemigo (su armadura, su arma, ramas que lleva encima...) NO cuenta como pared.
        if (hit.distance > largo - 1.5f) return true;
        Transform t = hit.transform;
        if (t == null) return true;
        if (t.IsChildOf(objetivo.transform)) return true;
        return t.GetComponentInParent<VailActor>() != null;
    }

    /// <summary>
    /// Dónde termina el cuerpo de verdad, contado desde los pies. El colisionador de los enemigos altos es más bajo que
    /// su cuerpo, y además se agachan, gatean y saltan: por eso se miran los huesos. Se suaviza para que la barra no tiemble.
    /// </summary>
    private static Vector3 SobreCabeza(Estado e, Vector3 pies)
    {
        if (e.Cabezas == null)
        {
            e.Cabezas = BuscarCabezas(e.Actor, out bool hay);
            e.SinCabeza = !hay;
        }
        // los que no terminan en una cabeza se miran enteros, así que solo 5 veces por segundo
        if (!e.SinCabeza || Time.time >= e.ProximaMeta)
        {
            e.ProximaMeta = Time.time + 0.2f;
            bool hay = false;
            Vector3 p = default;
            foreach (var t in e.Cabezas)
            {
                if (t == null)
                    continue;
                Vector3 q = t.position;
                if (!hay || q.y > p.y)
                {
                    hay = true;
                    p = q;
                }
            }
            if (!hay) return Vector3.up * e.Altura;      // un cuerpo sin huesos reconocibles: como antes
            e.Meta = p - pies + Vector3.up * Coronilla;
            if (e.SinCabeza) e.Meta = new Vector3(0f, Mathf.Max(e.Meta.y, e.Altura), 0f);
        }
        if (!e.ConPunta || (e.Meta - e.Punta).sqrMagnitude > 9f)
        {
            e.Punta = e.Meta;
            e.ConPunta = true;
        }
        else
            e.Punta = Vector3.Lerp(e.Punta, e.Meta, 1f - Mathf.Exp((e.Meta.y > e.Punta.y ? -28f : -8f) * Time.deltaTime));      // sube rápido, baja con calma
        return e.Punta;
    }

    private const float Coronilla = 0.2f;     // del hueso de la cabeza a la coronilla

    private static readonly string[] Altos = { "head", "neck", "spine", "shoulder", "body" };

    private static Transform[] BuscarCabezas(VailActor a, out bool hayCabeza)
    {
        var l = new List<Transform>();
        var todos = new List<Transform>();
        var vistos = new HashSet<IntPtr>();
        hayCabeza = false;
        try
        {
            foreach (var r in a.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var h = r.bones;
                for (int i = 0; i < h.Length; i++)
                {
                    if (h[i] == null)
                        continue;
                    if (vistos.Add(h[i].Pointer))
                        todos.Add(h[i]);
                    else
                        continue;
                    if (l.Count >= 40)
                        continue;
                    string n = h[i].name.ToLowerInvariant();
                    if (Array.FindIndex(Altos, x => n.Contains(x)) < 0) continue;
                    l.Add(h[i]);
                    if (n.Contains("head") || n.Contains("neck")) hayCabeza = true;
                }
            }
        }
        catch { /* sin huesos: se usa la altura */ }
        if (a.TypeId == VailActorTypeId.BossMutant) hayCabeza = false;      // la suya va por el pecho
        return (hayCabeza ? l : todos).ToArray();
    }

    /// <summary>
    /// Altura del enemigo usando sus colisionadores (huesos del cuerpo), que se ajustan bien a la figura.
    /// El modelo 3D completo exagera mucho la altura; por eso antes la barra salía muy arriba.
    /// </summary>
    private static float CalcularAltura(VailActor a)
    {
        try
        {
            float baseY = a.transform.position.y;
            float top = float.MinValue;
            foreach (var c in a.GetComponentsInChildren<Collider>())
            {
                if (c == null || !c.enabled || c.isTrigger) continue;
                float y = c.bounds.max.y;
                if (y - baseY > 7f) continue; // algo raro (un arma larga, un efecto); lo ignoramos
                if (y > top) top = y;
            }
            float h = top - baseY;
            if (h > 0.4f && h < 7f) return h;
        }
        catch { /* si falla usamos la altura por defecto */ }
        return 1.9f;
    }

    private void DibujarBarra(Vector2 centro, float dist, float vida, float vidaMostrada, float max, float alfa)
    {
        // Más pequeña cuanto más lejos, para que no tape.
        float escala = Config.Tamano.Value * Mathf.Lerp(1f, 0.55f, Mathf.InverseLerp(5f, 60f, dist)) * Mathf.Max(1f, Screen.height / 1440f);
        float ancho = 56f * escala;
        float alto = Mathf.Max(3f, 5f * escala);

        var fondo = new Rect(centro.x - ancho / 2f, centro.y - alto / 2f, ancho, alto);
        float f = Mathf.Clamp01(vida / max);
        float fMostrada = Mathf.Clamp01(vidaMostrada / max);

        Rect(new Rect(fondo.x - 1f, fondo.y - 1f, fondo.width + 2f, fondo.height + 2f), new Color(0f, 0f, 0f, 0.55f * alfa));
        Rect(fondo, new Color(0.15f, 0.15f, 0.15f, 0.5f * alfa));

        if (fMostrada > f)
            Rect(new Rect(fondo.x + fondo.width * f, fondo.y, fondo.width * (fMostrada - f), fondo.height),
                new Color(1f, 0.95f, 0.85f, 0.8f * alfa));

        Color c = f > 0.5f
            ? Color.Lerp(new Color(1f, 0.82f, 0.2f), new Color(0.35f, 0.85f, 0.35f), (f - 0.5f) * 2f)
            : Color.Lerp(new Color(0.95f, 0.25f, 0.2f), new Color(1f, 0.82f, 0.2f), f * 2f);
        c.a = alfa;
        if (f > 0f) Rect(new Rect(fondo.x, fondo.y, fondo.width * f, fondo.height), c);

        if (Config.MostrarNumero.Value)
        {
            // Con sombra alrededor: blanco solo no se lee contra el cielo o la nieve.
            _num ??= new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft, wordWrap = false };
            _num.fontSize = Mathf.RoundToInt(Mathf.Max(11f, 14f * escala));
            string t = Mathf.CeilToInt(vida).ToString();
            var r = new Rect(fondo.xMax + 5f, fondo.center.y - 14f, 80f, 28f);
            var prev = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.8f * alfa);
            for (int dx = -1; dx <= 1; dx += 2)
                for (int dy = -1; dy <= 1; dy += 2)
                    GUI.Label(new Rect(r.x + dx, r.y + dy, r.width, r.height), t, _num);
            GUI.color = new Color(1f, 1f, 1f, alfa);
            GUI.Label(r, t, _num);
            GUI.color = prev;
        }
    }

    private static GUIStyle _num;

    private static void Rect(Rect r, Color c)
    {
        var prev = GUI.color;
        GUI.color = c;
        GUI.DrawTexture(r, Texture2D.whiteTexture);
        GUI.color = prev;
    }

    private void AvisarError(Exception ex)
    {
        if (_errorAvisado) return;
        _errorAvisado = true;
        RLog.Error("[HealthBars] " + ex);
    }
}
