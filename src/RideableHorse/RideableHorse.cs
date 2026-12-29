// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved. No copiar, resubir ni usar para entrenar IA / Do not copy, re-upload or use to train AI.
// ============================================================================
//  Rideable Horse (caballo montable) - mod propio para Sons Of The Forest (RedLoader)
//
//  J            lejos: silbido (viene).  Cerca: montar.  Montado: bajarse.
//               Si tu pareja va montada en su caballo y estás a su lado: subirte atrás (Detras.cs).
//  Alt + J      cambia el pelaje de tu caballo (también en los ajustes del mod).
//  Mayús + J    "sígueme" / "quédate aquí" (pasta a menos de 12 m de ese punto).
//  Montado: W avanza hacia donde miras, S retrocede, A/D giran, Mayús galopa, Espacio salta.
//           Con clic derecho (apuntar) mantiene el rumbo, para disparar hacia los lados.
//
//  H            engancha el trineo de troncos que esté cerca de su cola (hasta 3 en fila). Mayús + H: los suelta (Trineo.cs).
//
//  El caballo es un modelo propio (Caballo.cs). Los alces del juego no se tocan: son salvajes.
//  Si te alejas mucho deja de existir (no gasta nada) y reaparece donde lo dejaste.
//  Multijugador (Red.cs): cada quien tiene su caballo y ve el del otro.
// ============================================================================
using System;
using System.Collections.Generic;
using Bolt;
using Il2CppInterop.Runtime.Injection;
using RedLoader;
using SonsSdk;
using SonsSdk.Attributes;
using SUI;
using TheForest.Utils;
using UnityEngine;
using static Comun.Idioma;
using Random = UnityEngine.Random;

namespace RideableHorse;

[SettingsUiMode(SettingsUiMode.ESettingsUiMode.OptIn)]
public static class Config
{
    public static ConfigCategory Category { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<bool> Activado { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<KeyCode> Tecla { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<KeyCode> TeclaTrineo { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<string> Nombre { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<string> Pelaje { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<string> Aros { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<float> VelGalope { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<float> Volumen { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<bool> Textos { get; private set; }

    internal static string[] Pelajes;      // en el idioma con el que arrancó el juego

    public static void Init()
    {
        Category = ConfigSystem.CreateFileCategory("RideableHorse", T("Caballo montable", "Rideable Horse"), "RideableHorse.cfg");
        Textos = Comun.EnPantalla.Crear(Category);
        Activado = Category.CreateEntry("activado", true, T("Montura activada", "Horse enabled"), T("Permite tener y montar tu caballo.", "Lets you own and ride your horse."));
        Tecla = Category.CreateEntry("tecla", KeyCode.J, T("Tecla del caballo", "Horse key"), T("Silbar, montar y bajarse. Con Mayús: sígueme o quédate aquí. Con Alt: cambiar el pelaje.", "Whistle, mount and dismount. With Shift: follow me or stay here. With Alt: change the coat."));
        TeclaTrineo = Category.CreateEntry("tecla_trineo", KeyCode.H, T("Tecla del trineo", "Sled key"), T("Engancha el trineo de troncos que esté cerca de la cola del caballo (hasta 3). Con Mayús: los suelta.", "Hitches the log sled near your horse's tail (up to 3). With Shift: releases them."));
        Nombre = Category.CreateEntry("nombre", T("Trueno", "Thunder"), T("Nombre", "Name"), T("El nombre de tu caballo.", "Your horse's name."));
        Pelaje = Category.CreateEntry("pelaje", Caballo.NombreDe(0), T("Pelaje", "Coat"), T("Cómo es tu caballo. Los demás lo ven igual. En el juego: Alt y la tecla del caballo.", "What your horse looks like. Everyone sees it. In game: Alt and the horse key."));
        Pelaje.Value = Caballo.NombreDe(Caballo.Cual(Pelaje.Value));
        Pelaje.SetOptions(Pelajes = Caballo.Nombres);      // guardado en el otro idioma: se traduce
        Aros = Category.CreateEntry("aros", Comun.Aros.Nombres[2], T("Collar y tobilleras de luz", "Glowing collar and leg bands"), T("El color de las cintas que brillan, para verlo de noche. Los demás lo ven igual.", "The color of the bands that glow, so you can see it at night. Everyone sees it."));
        Aros.Value = Comun.Aros.Nombres[Comun.Aros.Cual(Aros.Value)];
        Aros.SetOptions(Comun.Aros.Nombres);
        VelGalope = Category.CreateEntry("vel_galope", 11f, T("Velocidad de galope (m/s)", "Gallop speed (m/s)"), T("Qué tan rápido corre.", "How fast it runs."));
        VelGalope.SetRange(6f, 16f);
        Volumen = Category.CreateEntry("volumen", 0.8f, T("Volumen del caballo", "Horse volume"), T("Cascos, relinchos y respiración. En 0 no suena.", "Hooves, neighs and breathing. 0 is silent."));
        Volumen.SetRange(0f, 1f);
    }
}

/// <summary>Lo que se guarda DENTRO de la partida (así cada partida tiene su propio caballo).</summary>
public class DatosAlce
{
    public uint Mundo;          // identificador de la partida, para la memoria de los invitados
    public bool Tiene;
    public float X, Y, Z, Yaw;
    public bool Seguir;
    public string Trineos;      // dónde estaban los trineos enganchados
}

public class GuardadoAlce : ICustomSaveable<DatosAlce>
{
    public string Name => "AlceMontura";      // no cambiar: con este nombre está en las partidas guardadas
    public bool IncludeInPlayerSave => false;

    public DatosAlce Save()
    {
        var d = Montura.Instancia != null ? Montura.Instancia.ParaGuardar() : new DatosAlce();
        d.Mundo = Montura.Mundo();
        return d;
    }

    public void Load(DatosAlce d)
    {
        if (BoltNetwork.isClient)
            return;
        Montura.Cargado = d;
        if (d != null)
            Montura.MundoGuardado = d.Mundo;
    }
}

public class AlceMod : SonsMod
{
    protected override void OnSdkInitialized()
    {
        Config.Init();      // aquí y no antes: hasta el menú principal no se sabe el idioma del juego
        Comun.AjustesPropios.Crear(this, typeof(Config));
        Ayuda.Crear();
        Comun.Interruptor.Crear("RideableHorse", () => Montura.Instancia?.Apagar());
        SonsSaveTools.Register(new GuardadoAlce());
        Montura.Red = new EventoCaballo();
        SonsSdk.Networking.Packets.Register(Montura.Red);
        try
        {
            new HarmonyLib.Harmony("mod.propio.alce.red").PatchAll(typeof(PaquetePerdido));
        }
        catch (Exception ex)
        {
            RLog.Warning("[RideableHorse] lost packets: " + ex.Message);
        }
        ClassInjector.RegisterTypeInIl2Cpp<Montura>();
        var go = new GameObject("RideableHorse");
        UnityEngine.Object.DontDestroyOnLoad(go);
        go.hideFlags = HideFlags.HideAndDontSave;
        go.AddComponent<Montura>();
        SdkEvents.OnWorldExited.Subscribe(() => Montura.Instancia?.AlSalir());
        RLog.Msg("Rideable Horse 1.1.0 loaded.");
    }
}

public partial class Montura : MonoBehaviour
{
    public Montura(IntPtr ptr) : base(ptr) { }
    internal static Montura Instancia;
    internal static DatosAlce Cargado;

    // --- el animal
    private Caballo _cab;
    private bool _fuera, _cabFallo;    // _fuera: está en el mundo (no guardado)
    private Transform _t;
    private bool _tiene, _seguir;           // ¿tengo caballo?, ¿me sigue?
    private Vector3 _pos, _hogar;
    private float _yaw, _vel, _vy, _pitch;
    private bool _enAire;
    private float _proxRevision;
    private int _mascara = Physics.DefaultRaycastLayers;
    // --- jinete
    private bool _montado;
    private Vector3 _asientoAntes;
    private float _energia = 100f;
    private bool _cansado;
    private float _sinCaidaHasta;
    // --- interfaz
    private string _aviso;
    private float _avisoHasta;
    private Camera _cam;
    private static GUIStyle _est, _estAviso;

    private bool Vivo => _fuera && _cab != null && _cab.Vivo;

    private const float Lejos = 90f, Cerca = 70f, RadioHogar = 12f;

    private void Start()
    {
        Instancia = this;
        useGUILayout = false;
        IniciarPruebas();
    }

    // solo existen al compilar con -p:Prueba=si (Pruebas.cs); en la versión normal no queda nada de esto
    partial void IniciarPruebas();
    partial void OrdenesMenu();
    partial void RevisarOrdenes();
    partial void MedirSilla();
    partial void PasoEspejo();
    partial void Costo(bool empieza);

    private bool _entro;      // ya se jugó en este mundo
    private static bool EnMundo =>
        LocalPlayer._instance != null && LocalPlayer.Transform != null && LocalPlayer.IsInWorld;

    internal static Vector3 Plano(Vector3 v)
    {
        v.y = 0f;
        return v;
    }

    internal static float Dt => Mathf.Clamp(Time.deltaTime, 0.0001f, 0.05f);

    // ------------------------------------------------------------ guardar / cargar
    internal DatosAlce ParaGuardar()
    {
        if (!_tiene && Cargado != null)
            return Cargado;      // se guarda antes de haber recogido lo que traía la partida: queda igual
        return new DatosAlce { Tiene = _tiene, Seguir = _seguir, X = _pos.x, Y = _pos.y, Z = _pos.z, Yaw = _yaw, Trineos = TrineosTexto() };
    }

    internal void AlSalir()
    {
        if (_clave != null) GuardarInvitado();     // solo la tienen los invitados
        _clave = null;
        MundoAnfitrion = MundoGuardado = 0;
        _ultimoGuardado = "";
        Ajeno.QuitarTodos();
        Red?.Olvidar();
        _env = new();
        _t = null;
        _tiene = false;
        _montado = false;
        _detras = 0;
        _entro = false;
        Cargado = null;
        _carga.SoltarTodos();
        _volver.Clear();
        _trineoCerca = null;
        Convoy.Ocupados.Clear();
        _cab?.Mostrar(false);
        _fuera = false;
        OlvidarPiernas();
    }

    private void AplicarCargado()
    {
        var d = Cargado;
        Cargado = null;
        if (d == null || !d.Tiene) return;
        _tiene = true;
        _seguir = d.Seguir;
        _pos = _hogar = new Vector3(d.X, d.Y, d.Z);
        _yaw = d.Yaw;
        LeerTrineos(d.Trineos);
        RLog.Msg($"[RideableHorse] Loaded from the save at {_pos}.");
    }

    // ------------------------------------------------------------ aparecer / desaparecer
    private void Aparecer(Vector3 donde, float yaw)
    {
        if (_volver.Count > 0 && Plano(donde - _pos).magnitude > 6f)
        {
            _volver.Clear();
            Avisar((Comun.Idioma.Chino
            ? $"{Config.Nombre.Value} 把雪橇留在了原地。"
            : T($"{Config.Nombre.Value} dejó los trineos donde estaban.", $"{Config.Nombre.Value} left the sleds where they were.")), 5f);
        }
        _pos = donde;
        _yaw = yaw;
        _vel = 0f;
        _vy = 0f;
        _enAire = false;
        _pitch = 0f;
        try
        {
            if (_cab == null || _cab.Raiz == null)
            {
                var sw = System.Diagnostics.Stopwatch.StartNew();
                _cab = new Caballo(CapaAnimal);
                _son = new Sonidos();
                _cab.AlPisar = Pisada;
                _cab.AlMascar = () => _son.Mascar(Cabeza);
                _cab.AlEscarbar = () => _son.Escarbar(_t.TransformPoint(0f, 0f, 0.7f));
                RLog.Msg($"[RideableHorse] Horse loaded in {sw.ElapsedMilliseconds} ms.");
            }
            _fuera = true;
            _t = _cab.Raiz.transform;
            _espina = _cab.Lomo;
            _yawAntes = _yaw;
            _giroSuave = 0f;
            _velReal = 0f;
            PonerMascara();
            Vestir();
            _t.SetPositionAndRotation(_pos, Quaternion.Euler(0f, _yaw, 0f));
            _cab.Mostrar(true);
            _cab.Solido(true);
            _cab.Animar(0f, 0f, -1f, true, 0.02f, true);
        }
        catch (Exception ex)
        {
            RLog.Warning("[RideableHorse] horse: " + ex);
            _cabFallo = true;
            _fuera = false;
            Avisar(T("No se pudo cargar el caballo. Revisa que la carpeta del mod esté completa.", "The horse could not be loaded. Check that the mod folder is complete."), 6f);
        }
    }

    // capas que usan los cuerpos de los animales del juego (medidas con el alce); no cuentan como suelo ni pared
    private static readonly int[] CapasAnimal = { 14, 15, 16, 17, 19 };
    internal const int CapaAnimal = 14;

    private void PonerMascara()
    {
        int m = Physics.DefaultRaycastLayers & ~(1 << LocalPlayer.GameObject.layer);
        foreach (int c in CapasAnimal)
            m &= ~(1 << c);
        _mascara = m;
    }

    private string _pelajePuesto;
    private string _arosPuestos;

    private void Vestir()
    {
        _pelajePuesto = Config.Pelaje.Value;
        _cab.Vestir(Caballo.Cual(_pelajePuesto));
    }

    internal void CambiarPelaje()
    {
        if (!Vivo || (!_montado && Plano(_pos - LocalPlayer.Transform.position).magnitude > 15f))
        {
            Avisar(T("Acércate a tu caballo para cambiarle el pelaje.", "Get closer to your horse to change its coat."), 3f);
            return;
        }
        int i = (Caballo.Cual(Config.Pelaje.Value) + 1) % Caballo.Pelajes.Length;
        Config.Pelaje.Value = Config.Pelajes[i];
        try
        {
            Config.Category.SaveToFile(false);
        }
        catch { }
        Vestir();
        Avisar($"{Config.Nombre.Value}: {Caballo.NombreDe(i)}  ({i + 1}/{Caballo.Pelajes.Length})", 3f);
    }

    /// <summary>Deja de existir, pero se recuerda dónde está.</summary>
    private void Guardarlo()
    {
        DejarCarga();
        _t = null;
        _cab?.Mostrar(false);
        _fuera = false;
    }

    /// <summary>Con los mods apagados: baja al jinete y se guarda, sin olvidar dónde estaba ni que es suyo.</summary>
    internal void Apagar()
    {
        if (LocalPlayer.Transform == null)
            return;
        if (_montado)
            Bajar();
        if (_detras != 0)
            BajarDetras();
        if (Vivo)
            Guardarlo();
        Ajeno.QuitarTodos();
        if (_sinCaidaHasta > 0f)
        {
            _sinCaidaHasta = 0f;
            LocalPlayer.FpCharacter._allowFallDamage = true;
        }
        _aviso = null;
    }

    // ------------------------------------------------------------ bucle
    private void Update()
    {
        if (EnMundo)
            _entro = true;
        else
        {
            OrdenesMenu();
            // inventario, libro, dormir, caer herido: el caballo espera quieto, pero el otro PC lo sigue viendo
            if (_entro && LocalPlayer._instance != null && LocalPlayer.Transform != null)
            {
                _velReal = _giroSuave = 0f;
                if (_carga.L.Count > 0)
                    PasoCarga();
                Compartir();
                Ajeno.Actualizar(Dt);
                IrDetras();
            }
            return;
        }
        RevisarOrdenes();
        PasoEspejo();
        Costo(true);
        Ciclo();
        Compartir();
        Ajeno.Actualizar(Dt);
        IrDetras();
        Costo(false);
    }

    private void Ciclo()
    {
        MemoriaInvitado();
        if (!Config.Activado.Value)
        {
            if (_montado)
                Bajar();
            if (_detras != 0)
                BajarDetras();
            if (Vivo)
                Guardarlo();
            return;
        }
        if (Cargado != null) AplicarCargado();
        if (_cam == null) _cam = Camera.main;

        if (Cursor.lockState == CursorLockMode.Locked && Teclado(Config.Tecla.Value))
        {
            if (Input.GetKey(KeyCode.LeftAlt))
                CambiarPelaje();
            else if (Input.GetKey(KeyCode.LeftShift) && !_montado)
                CambiarModo();
            else
                Accion();
        }
        if (Cursor.lockState == CursorLockMode.Locked && Teclado(Config.TeclaTrineo.Value))
            AccionTrineo(Input.GetKey(KeyCode.LeftShift));
        if (Time.time < _sinCaidaHasta)
            LocalPlayer.FpCharacter._allowFallDamage = false;
        else if (_sinCaidaHasta > 0f && !_montado && _detras == 0)
        {
            _sinCaidaHasta = 0f;
            LocalPlayer.FpCharacter._allowFallDamage = true;
        }

        if (!_tiene || _cabFallo) return;
        if (Vivo && !ReferenceEquals(_pelajePuesto, Config.Pelaje.Value)) Vestir();      // lo cambió en los ajustes
        if (_cab != null && _cab.Raiz != null)
        {
            if (!ReferenceEquals(_arosPuestos, Config.Aros.Value))
            {
                _arosPuestos = Config.Aros.Value;
                _cab.Aros.Poner(Comun.Aros.Cual(_arosPuestos));
            }
            _cab.Aros.Paso();
        }
        else
            _arosPuestos = null;

        Vector3 yo = LocalPlayer.Transform.position;
        if (!Vivo)
        {
            if (Time.time < _proxRevision) return;
            _proxRevision = Time.time + 1f;
            if (LocalPlayer.IsInCaves) return;
            if (_seguir)
            {
                if (LugarLibre(yo, 12f, 18f, out Vector3 l))
                    Aparecer(l, LocalPlayer.Transform.eulerAngles.y);
            }
            else if (Plano(_pos - yo).magnitude < Cerca) Aparecer(_pos, _yaw);
            return;
        }
        try
        {
            if (_montado)
                Conducir();
            else Libre();
            PasoCarga();
        }
        catch (Exception ex)
        {
            RLog.Warning("[RideableHorse] " + ex);
            if (_montado) Bajar();
        }
    }

    private void LateUpdate()
    {
        Costo(true);
        if (Vivo)
        {
            if (BoltNetwork.isClient)
                foreach (var t in _carga.L)
                    if (t.Vivo)
                        t.Poner();
            _carga.Dibujar(_cab, _pos, Quaternion.Euler(_pitch, _yaw, 0f));
        }
        if (_montado && Vivo)
            PosturaJinete();
        if (Ajeno.Todos.Count > 0 && _entro)
            Ajeno.Sentar();
        if (Pasajero.Todos.Count > 0 && _entro)
            SentarPasajeros();
        if (_detras != 0)
            PosturaDetras();
        MedirSilla();
        Costo(false);
    }

    private static bool Teclado(KeyCode k) => Input.GetKeyDown(k);

    // ------------------------------------------------------------ órdenes del jugador
    internal void Accion()
    {
        if (!_tiene && Cargado != null) AplicarCargado();     // la J puede llegar antes que la partida guardada
        if (_montado)
        {
            Bajar();
            return;
        }
        if (_detras != 0)
        {
            BajarDetras();
            return;
        }
        if (IntentarDetras()) return;
        if (_cabFallo || !Caballo.Disponible)
        {
            Avisar(T("Faltan los archivos del caballo en la carpeta del mod.", "The horse files are missing from the mod folder."), 4f);
            return;
        }
        Transform yo = LocalPlayer.Transform;
        if (LocalPlayer.IsInCaves)
        {
            Avisar(T("El caballo no entra a las cuevas.", "Your horse won't go into caves."), 3f);
            return;
        }
        if (!_tiene)
        {
            _tiene = true;
            _seguir = false;
            if (!LugarLibre(yo.position + Plano(yo.forward).normalized * 6f, 0f, 3f, out Vector3 p)
                && !LugarLibre(yo.position, 5f, 9f, out p))
            {
                _tiene = false;
                Avisar(T("Aquí no cabe un caballo. Sal a un lugar abierto.", "There is no room for a horse here. Go somewhere open."), 3f);
                return;
            }
            _hogar = p;
            Aparecer(p, yo.eulerAngles.y + 90f);
            Avisar((Comun.Idioma.Chino
                ? $"{Config.Nombre.Value} 是你的马了！靠近并按 {Comun.Manual.Tecla(Config.Tecla.Value)} 骑乘。"
                : T($"¡{Config.Nombre.Value} es tu caballo! Acércate y pulsa {Comun.Manual.Tecla(Config.Tecla.Value)} para montar.", $"{Config.Nombre.Value} is your horse! Get close and press {Comun.Manual.Tecla(Config.Tecla.Value)} to ride.")), 6f);
            return;
        }
        if (Vivo && Plano(_pos - yo.position).magnitude < 4f && Mathf.Abs(_pos.y - yo.position.y) < 3f)
        {
            Montar();
            return;
        }
        // silbido
        Avisar((Comun.Idioma.Chino
            ? $"你吹口哨呼唤 {Config.Nombre.Value}……"
            : T($"Llamas a {Config.Nombre.Value}...", $"You whistle for {Config.Nombre.Value}...")), 2.5f);
        if (!Vivo || Plano(_pos - yo.position).magnitude > 60f)
        {
            if (!LugarLibre(yo.position, 14f, 20f, out Vector3 l) && !LugarLibre(yo.position, 5f, 9f, out l))
            {
                Avisar(T("Aquí no cabe el caballo. Sal a un lugar abierto.", "There is no room for your horse here. Go somewhere open."), 3f);
                return;
            }
            Guardarlo();
            Aparecer(l, yo.eulerAngles.y);
        }
        _viniendo = true;
        _atascadoDesde = -1f;
        if (Vivo)
        {
            _son.Relinchar(Random.Range(0.5f, 1.1f));
            _relinchos++;
        }
    }

    internal void CambiarModo()
    {
        if (!_tiene) return;
        _seguir = !_seguir;
        _viniendo = false;
        _hogar = _pos;
        Avisar(_seguir
            ? Config.Nombre.Value + T(" te sigue.", " follows you.")
            : Config.Nombre.Value + T(" se queda por aquí.", " stays around here."), 3f);
    }

    private void Avisar(string s, float seg)
    {
        _aviso = s;
        _avisoHasta = Time.time + seg;
    }

    // ------------------------------------------------------------ interfaz
    private void OnGUI()
    {
        if (UnityEngine.Event.current.type != EventType.Repaint || !Config.Activado.Value || !Comun.EnPantalla.Si)
            return;
        if (_est == null)
        {
            _est = new GUIStyle(GUI.skin.label) { fontSize = 14, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            _estAviso = new GUIStyle(_est) { fontSize = 17 };
        }
        if (_aviso != null && Time.time < _avisoHasta)
            Sombra(new Rect(Screen.width / 2f - 360f, Screen.height * 0.25f, 720f, 28f), _aviso, _estAviso, Color.white);
        if (_cam == null || !EnMundo || Cursor.lockState != CursorLockMode.Locked) return;
        if (_detras != 0) return;
        if (Ajeno.Todos.Count > 0 && !_montado && ParaSubir() is Ajeno su)
            Letrero(su.Pos + Vector3.up * 2.6f, $"[{Comun.Manual.Tecla(Config.Tecla.Value)}] {T("Subirte atrás", "Ride behind")}", new Color(1f, 0.85f, 0.5f));
        if (Ajeno.Todos.Count > 0)
            foreach (var o in Ajeno.Todos.Values)
                if (o.SeDibuja && !o.Montado)
                    Letrero(o.Pos + Vector3.up * 2.25f, o.Nombre + T(" · de otro jugador", " · another player's"), new Color(0.6f, 0.85f, 1f));
        if (!Vivo) return;
        if (_trineoCerca != null)
            Letrero(_trineoCerca.transform.position + Vector3.up * 1.3f, $"[{Comun.Manual.Tecla(Config.TeclaTrineo.Value)}] {T("Enganchar a", "Hitch to")} {Config.Nombre.Value}", new Color(1f, 0.85f, 0.5f), 20f);
        if (_montado)
        {
            if (_energia < 99.5f)
            {
                var r = new Rect(Screen.width / 2f - 90f, Screen.height - 150f, 180f, 6f);
                GUI.color = new Color(0f, 0f, 0f, 0.6f);
                GUI.DrawTexture(r, Texture2D.whiteTexture);
                GUI.color = _cansado ? new Color(1f, 0.35f, 0.25f) : new Color(1f, 0.8f, 0.35f);
                GUI.DrawTexture(new Rect(r.x + 1f, r.y + 1f, (r.width - 2f) * _energia / 100f, r.height - 2f), Texture2D.whiteTexture);
                GUI.color = Color.white;
            }
            return;
        }
        Vector3 c = _pos + Vector3.up * 2.25f;
        bool cerca = Plano(_pos - LocalPlayer.Transform.position).magnitude < 4f;
        Letrero(c, cerca
            ? $"{Config.Nombre.Value}   [{Comun.Manual.Tecla(Config.Tecla.Value)}] {T("Montar", "Ride")}"
            : Config.Nombre.Value, new Color(1f, 0.85f, 0.5f));
    }

    private void Letrero(Vector3 c, string txt, Color color, float lejos = 14f)
    {
        if ((_cam.transform.position - c).sqrMagnitude > lejos * lejos) return;
        Vector3 sp = _cam.WorldToScreenPoint(c);
        if (sp.z > 0f) Sombra(new Rect(sp.x - 160f, Screen.height - sp.y - 12f, 320f, 24f), txt, _est, color);
    }

    private static void Sombra(Rect r, string s, GUIStyle st, Color c)
    {
        GUI.color = new Color(0f, 0f, 0f, 0.75f);
        GUI.Label(new Rect(r.x + 1.5f, r.y + 1.5f, r.width, r.height), s, st);
        GUI.color = c;
        GUI.Label(r, s, st);
        GUI.color = Color.white;
    }
}
