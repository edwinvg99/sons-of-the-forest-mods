// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved. No copiar, resubir ni usar para entrenar IA / Do not copy, re-upload or use to train AI.
// ============================================================================
//  Dog Companion - Sons Of The Forest (RedLoader)
//
//  P            llama a Candy. Si está a tu lado, la acaricias.
//  Mayús + P    "sígueme" / "quédate aquí".
//  Alt + P      "¡tráelo!": lo que miras, o las flechas regadas.
//  Ctrl + P     le cambia el pelaje.
//  P sostenida  se va a descansar (vuelve cuando la llames).
//
//  Te sigue y corre junto al caballo; se sienta o se echa cuando descansas; gruñe mirando hacia
//  donde viene un enemigo; y cuando cazas un animal te lleva hasta él.
//  Es un modelo propio (Perra.cs): no toca ningún animal del juego y no gasta casi nada.
//  Multijugador (Red.cs): cada quien tiene la suya y ve la del otro.
// ============================================================================
using System;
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

namespace DogCompanion;

[SettingsUiMode(SettingsUiMode.ESettingsUiMode.OptIn)]
public static class Config
{
    public static ConfigCategory Category { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<bool> Activado { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<KeyCode> Tecla { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<string> Nombre { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<string> Pelaje { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<string> Collar { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<float> Volumen { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<bool> Avisos { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<float> DistanciaAviso { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<bool> Rastrea { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<bool> MostrarNombre { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<bool> Textos { get; private set; }

    public static void Init()
    {
        Category = ConfigSystem.CreateFileCategory("DogCompanion", T("Perra compañera", "Dog Companion"), "DogCompanion.cfg");
        Textos = Comun.EnPantalla.Crear(Category);
        Activado = Category.CreateEntry("activado", true, T("Perrita activada", "Dog enabled"), T("Permite tener a tu perrita.", "Lets you have your dog."));
        Tecla = Category.CreateEntry("tecla", KeyCode.K, T("Tecla de la perrita", "Dog key"), T("Llamarla o acariciarla. Con Mayús: sígueme o quédate. Con Alt: trae lo que miras, o las flechas. Con Ctrl: cambiar el pelaje. Sostenida: se va a descansar.", "Call or pet. With Shift: follow or stay. With Alt: fetch what you look at, or your arrows. With Ctrl: change the coat. Hold: send the dog to rest."));
        Nombre = Category.CreateEntry("nombre", "Candy", T("Nombre", "Name"), T("El nombre de tu perrita. Los demás lo ven igual.", "Your dog's name. Everyone sees it."));
        Pelaje = Category.CreateEntry("pelaje", Perra.NombreDe(0), T("Pelaje", "Coat"), T("Cómo es tu perrita. Los demás la ven igual. En el juego: Ctrl y la tecla de la perrita.", "What your dog looks like. Everyone sees it. In game: Ctrl and the dog key."));
        Pelaje.Value = Perra.NombreDe(Perra.Cual(Pelaje.Value));
        Pelaje.SetOptions(Perra.Nombres);      // guardado en el otro idioma: se traduce
        Collar = Category.CreateEntry("collar", Comun.Aros.Nombres[1], T("Collar de luz", "Glowing collar"), T("El color del collar que brilla, para verla de noche. Los demás lo ven igual.", "The color of the glowing collar, so you can see your dog at night. Everyone sees it."));
        Collar.Value = Comun.Aros.Nombres[Comun.Aros.Cual(Collar.Value)];
        Collar.SetOptions(Comun.Aros.Nombres);
        Volumen = Category.CreateEntry("volumen", 0.8f, T("Volumen de la perrita", "Dog volume"), T("Ladridos, gruñidos y jadeo. En 0 no suena.", "Barks, growls and panting. 0 is silent."));
        Volumen.SetRange(0f, 1f);
        Avisos = Category.CreateEntry("avisos", true, T("Avisa de enemigos", "Warns about enemies"), T("Gruñe y mira hacia los enemigos que se acercan.", "Growls and looks toward enemies that get close."));
        DistanciaAviso = Category.CreateEntry("distancia_aviso", 35f, T("Distancia de aviso (m)", "Warning distance (m)"), T("A qué distancia los detecta.", "How far away enemies are noticed."));
        DistanciaAviso.SetRange(10f, 80f);
        Rastrea = Category.CreateEntry("rastrea", true, T("Te lleva a lo que cazaste", "Leads you to your prey"), T("Cuando cae un animal cerca, te guía hasta él.", "When an animal dies nearby, your dog guides you to it."));
        MostrarNombre = Category.CreateEntry("mostrar_nombre", true, T("Mostrar su nombre", "Show the name"), T("El nombre sobre la perrita cuando está cerca.", "The name above the dog when it is close."));
    }
}

/// <summary>Lo que se guarda DENTRO de la partida.</summary>
public class DatosCandy { public uint Mundo; public bool Tiene, Seguir; public float X, Y, Z, Yaw; }

public class GuardadoCandy : ICustomSaveable<DatosCandy>
{
    public string Name => "MascotaCandy";
    public bool IncludeInPlayerSave => false;

    public DatosCandy Save()
    {
        var d = Compania.Instancia != null ? Compania.Instancia.ParaGuardar() : new DatosCandy();
        d.Mundo = Compania.Mundo();
        return d;
    }

    public void Load(DatosCandy d)
    {
        if (BoltNetwork.isClient)
            return;
        Compania.Cargado = d;
        if (d != null)
            Compania.MundoGuardado = d.Mundo;
    }
}

public class MascotaMod : SonsMod
{
    protected override void OnSdkInitialized()
    {
        Config.Init();      // aquí ya se sabe el idioma del juego
        Comun.AjustesPropios.Crear(this, typeof(Config));
        Ayuda.Crear();
        Comun.Interruptor.Crear("DogCompanion", () => Compania.Instancia?.Apagar());
        SonsSaveTools.Register(new GuardadoCandy());
        Compania.Red = new EventoCandy();
        SonsSdk.Networking.Packets.Register(Compania.Red);
        try
        {
            new HarmonyLib.Harmony("edwingg.dogcompanion.net").PatchAll(typeof(PaquetePerdido));
        }
        catch (Exception ex)
        {
            RLog.Warning("[Dog] lost packets: " + ex.Message);
        }
        ClassInjector.RegisterTypeInIl2Cpp<Compania>();
        var go = new GameObject("MascotaCandy");
        UnityEngine.Object.DontDestroyOnLoad(go);
        go.hideFlags = HideFlags.HideAndDontSave;
        go.AddComponent<Compania>();
        SdkEvents.OnWorldExited.Subscribe(() => Compania.Instancia?.AlSalir());
        RLog.Msg("Dog Companion 1.0.0 loaded.");
    }
}

public partial class Compania : MonoBehaviour
{
    public Compania(IntPtr ptr) : base(ptr) { }
    internal static Compania Instancia;
    internal static DatosCandy Cargado;

    private Perra _perra;
    private Sonidos _son;
    private Transform _t;
    private bool _fuera, _fallo;
    private bool _tiene, _seguir = true;
    private Vector3 _pos, _hogar;
    private float _yaw, _vel, _vy, _pitch;
    private bool _enAire;
    private float _proxRevision, _teclaDesde = -1f;
    private bool _avisoCueva;
    private int _mascara = Physics.DefaultRaycastLayers;
    private string _aviso;
    private float _avisoHasta;
    private Camera _cam;
    private static GUIStyle _est, _estAviso;

    partial void IniciarPruebas();
    partial void OrdenMenu();
    partial void RevisarOrdenes();
    partial void PasoEspejo();
    partial void Medir(bool fin);
#if PRUEBA
    private static bool _cuevaPrueba;
    private static bool EnCueva => LocalPlayer.IsInCaves || _cuevaPrueba;
#else
    private static bool EnCueva => LocalPlayer.IsInCaves;
#endif
    private bool Viva => _fuera && _perra != null && _perra.Viva;
    private const float Lejos = 60f, Cerca = 50f;

    private void Start()
    {
        Instancia = this;
        useGUILayout = false;
        IniciarPruebas();
    }

    // "Controlable" se apaga con el inventario, el libro, al dormir o al caer herido: ahí no se leen teclas, pero ella sigue viva.
    private static bool Controlable =>
        LocalPlayer._instance != null && LocalPlayer.Transform != null && LocalPlayer.IsInWorld;
    private bool _entro;      // ya se jugó en este mundo (no cuenta la carga ni la escena del helicóptero)

    private bool EnMundo =>
        Controlable
        ? _entro = true
        : _entro && LocalPlayer._instance != null && LocalPlayer.Transform != null;

    internal static Vector3 Plano(Vector3 v)
    {
        v.y = 0f;
        return v;
    }

    internal static float Dt => Mathf.Clamp(Time.deltaTime, 0.0001f, 0.05f);

    // ------------------------------------------------------------ guardar / cargar
    internal DatosCandy ParaGuardar() =>
        !_tiene && Cargado != null
        ? Cargado
        : new DatosCandy { Tiene = _tiene, Seguir = _seguir, X = _pos.x, Y = _pos.y, Z = _pos.z, Yaw = _yaw };

    internal void AlSalir()
    {
        if (_clave != null) GuardarInvitado();
        _clave = null;
        MundoAnfitrion = MundoGuardado = 0;
        _ultimoGuardado = "";
        Ajena.QuitarTodas();
        Red?.Olvidar();
        _env = new();
        _tiene = false;
        _seguir = true;
        _entro = false;
        Cargado = null;
        Ocultar();
        OlvidarTodo();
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
        RLog.Msg($"[Dog] Loaded from the save at {_pos}.");
    }

    // ------------------------------------------------------------ aparecer / ocultarse
    // capas de los cuerpos de los animales del juego, del caballo y de los objetos que se recogen: no cuentan como suelo ni pared
    private static readonly int[] CapasAnimal = { 14, 15, 16, 17, 19, CapaObjetos };

    private void Aparecer(Vector3 donde, float yaw)
    {
        _pos = donde;
        _yaw = _yawAntes = yaw;
        _vel = _vy = _pitch = _velReal = _giroSuave = 0f;
        _enAire = false;
        try
        {
            if (_perra == null || _perra.Raiz == null)
            {
                var sw = System.Diagnostics.Stopwatch.StartNew();
                _perra = new Perra();
                _son = new Sonidos();
                _perra.AlPisar = (p, v) => _son.Pisar(_t.TransformPoint(p), v);
                _son.AlHablar = Hablar;
                RLog.Msg($"[Dog] Model loaded in {sw.ElapsedMilliseconds} ms.");
            }
            _fuera = true;
            _t = _perra.Raiz.transform;
            int m = Physics.DefaultRaycastLayers & ~(1 << LocalPlayer.GameObject.layer);
            foreach (int c in CapasAnimal)
                m &= ~(1 << c);
            _mascara = m;
            _t.SetPositionAndRotation(_pos, Quaternion.Euler(0f, _yaw, 0f));
            Vestir();
            _perra.Mostrar(true);
            _perra.Animar(0f, 0f, false, Postura.Quieta, 0.02f, true);
            CambiarPostura(Postura.Quieta, 3f);
        }
        catch (Exception ex)
        {
            RLog.Warning("[Dog] " + ex);
            _fallo = true;
            _fuera = false;
            Avisar(T("No se pudo cargar a tu perrita. Revisa que la carpeta DogCompanion esté completa.", "Your dog could not be loaded. Check that the DogCompanion folder is complete."), 6f);
        }
    }

    private string _pelajePuesto;
    private string _collarPuesto;

    private void Vestir()
    {
        _pelajePuesto = Config.Pelaje.Value;
        _perra.Vestir(Perra.Cual(_pelajePuesto));
    }

    internal void CambiarPelaje()
    {
        if (!Viva || Plano(_pos - LocalPlayer.Transform.position).magnitude > 15f)
        {
            Avisar((Comun.Idioma.Chino
            ? $"请靠近 {Config.Nombre.Value} 再更换毛色。"
            : T($"Acércate a {Config.Nombre.Value} para cambiarle el pelaje.", $"Get closer to {Config.Nombre.Value} to change the coat.")), 3f);
            return;
        }
        int i = (Perra.Cual(Config.Pelaje.Value) + 1) % Perra.Pelajes.Length;
        Config.Pelaje.Value = Perra.NombreDe(i);
        try
        {
            Config.Category.SaveToFile(false);
        }
        catch { }
        Vestir();
        Avisar($"{Config.Nombre.Value}: {Perra.NombreDe(i)}  ({i + 1} / {Perra.Pelajes.Length})", 3f);
    }

    /// <summary>Con los mods apagados: se va, sin olvidar dónde estaba ni que es suya.</summary>
    internal void Apagar()
    {
        if (Viva) Ocultar();
        Ajena.QuitarTodas();
        _aviso = null;
        _pista = null;
    }

    /// <summary>Deja de existir, pero se recuerda dónde está.</summary>
    private void Ocultar()
    {
        DejarEncargo();
        _perra?.Mostrar(false);
        _son?.Callar();
        _fuera = false;
        _t = null;
    }

    // ------------------------------------------------------------ bucle
    private void Update()
    {
        if (!EnMundo)
        {
            OrdenMenu();
            return;
        }
        RevisarOrdenes();
        Medir(false);
        Ciclo();
        PasoEspejo();
        Compartir();
        Ajena.Actualizar(Dt);
        Medir(true);
    }

    private void Ciclo()
    {
        MemoriaInvitado();
        if (!Config.Activado.Value)
        {
            if (Viva) Ocultar();
            return;
        }
        if (Cargado != null) AplicarCargado();
        if (_cam == null) _cam = Camera.main;
        Teclas();
        if (!_tiene || _fallo) return;
        Vector3 yo = LocalPlayer.Transform.position;
        if (!Viva)
        {
            if (Time.time < _proxRevision) return;
            _proxRevision = Time.time + 1f;
            if (EnCueva) return;
            if (_seguir)
            {
                if (LugarLibre(yo, 9f, 14f, out Vector3 l)) Aparecer(l, HaciaYaw(yo - l));
            }
            else if (Plano(_pos - yo).magnitude < Cerca) Aparecer(_pos, _yaw);
            return;
        }
        if (!ReferenceEquals(_pelajePuesto, Config.Pelaje.Value)) Vestir();      // lo cambió en los ajustes
        if (_perra != null && _perra.Raiz != null)
        {
            if (!ReferenceEquals(_collarPuesto, Config.Collar.Value))
            {
                _collarPuesto = Config.Collar.Value;
                _perra.Aros.Poner(Comun.Aros.Cual(_collarPuesto));
            }
            _perra.Aros.Paso();
        }
        else
            _collarPuesto = null;
        try
        {
            Vivir();
        }
        catch (Exception ex)
        {
            RLog.Warning("[Dog] " + ex);
            Ocultar();
            _proxRevision = Time.time + 5f;
        }
    }

    // ------------------------------------------------------------ órdenes del jugador
    private void Teclas()
    {
        var k = Config.Tecla.Value;
        if (Cursor.lockState != CursorLockMode.Locked || !Controlable)
        {
            _teclaDesde = -1f;
            _pista = null;
            return;
        }
        Pista();
        if (Input.GetKeyDown(k))
        {
            if (Input.GetKey(KeyCode.LeftAlt))
            {
                Pedir();
                return;
            }
            if (Input.GetKey(KeyCode.LeftControl))
            {
                CambiarPelaje();
                return;
            }
            if (Input.GetKey(KeyCode.LeftShift) && _tiene)
            {
                CambiarModo();
                return;
            }
            _teclaDesde = Time.time;
        }
        if (_teclaDesde < 0f) return;
        if (Input.GetKey(k))
        {
            if (Time.time - _teclaDesde > 1.1f)
            {
                _teclaDesde = -1f;
                Descansar();
            }
        }
        else
        {
            _teclaDesde = -1f;
            Accion();
        }
    }

    internal void Accion()
    {
        if (_fallo || !Perra.Disponible)
        {
            Avisar(T("Faltan los archivos de la perrita en la carpeta DogCompanion.", "The dog's files are missing from the DogCompanion folder."), 4f);
            return;
        }
        if (!_tiene && Cargado != null) AplicarCargado();      // recién entrado: primero la que ya tenía
        Transform yo = LocalPlayer.Transform;
        string n = Config.Nombre.Value;
        var k = Config.Tecla.Value;
        if (EnCueva)
        {
            Avisar((Comun.Idioma.Chino
            ? $"{n} 不会进入洞穴，在外面等你。"
            : T($"{n} no entra a las cuevas: te espera afuera.", $"{n} won't go into caves and waits outside.")), 3f);
            return;
        }
        if (Viva && Plano(_pos - yo.position).magnitude < 2.6f && Mathf.Abs(_pos.y - yo.position.y) < 2f)
        {
            Acariciar();
            return;
        }
        bool nueva = !_tiene;
        _tiene = true;
        if (nueva) _seguir = true;
        if (!Viva || Plano(_pos - yo.position).magnitude > 45f)
        {
            if (!LugarLibre(yo.position, 9f, 14f, out Vector3 l) && !LugarLibre(yo.position, 3f, 6f, out l))
            {
                if (nueva)
                    _tiene = false;
                Avisar((Comun.Idioma.Chino
                ? $"{n} 到不了这里。请到开阔处。"
                : T($"{n} no tiene por dónde llegar. Sal a un lugar abierto.", $"{n} can't reach you here. Go to an open place.")), 3f);
                return;
            }
            Ocultar();
            Aparecer(l, HaciaYaw(yo.position - l));
            if (_fallo) return;
        }
        DejarEncargo();
        _viniendo = true;
        _presa = null;
        _atascadaDesde = -1f;
        _son.Ladrar(nueva ? 2 : 1, 0.35f);
        Avisar(nueva
            ? (Comun.Idioma.Chino
            ? $"{n} 现在陪着你了！靠近时 [{k}]：抚摸。[Shift+{k}]：停留。[Alt+{k}]：取物。"
            : T($"¡{n} vino contigo! [{k}] a su lado: acariciarla. [Mayús+{k}]: que se quede. [Alt+{k}]: que traiga algo.", $"{n} is now with you! [{k}] up close: pet. [Shift+{k}]: stay. [Alt+{k}]: fetch something."))
            : (Comun.Idioma.Chino ? $"你呼唤 {n}……" : T($"Llamas a {n}...", $"You call {n}...")), nueva ? 7f : 2.5f);
    }

    private void Acariciar()
    {
        _felizHasta = Time.time + 6f;
        _viniendo = false;
        CambiarPostura(Postura.Sentada, 7f);
        _hogar = _pos;
        if (Random.value < 0.5f)
            _son.Ladrar(1, 0.5f);
        else _son.Decir(Voz.Quejido, 0.3f);
        Avisar((Comun.Idioma.Chino
            ? $"你抚摸了 {Config.Nombre.Value}，它真开心！"
            : T($"Acaricias a {Config.Nombre.Value}. ¡Está feliz!", $"You pet {Config.Nombre.Value}. Happy dog!")), 3f);
    }

    internal void CambiarModo()
    {
        if (!_tiene) return;
        _seguir = !_seguir;
        _viniendo = false;
        _hogar = _pos;
        string n = Config.Nombre.Value;
        if (!_seguir) CambiarPostura(Postura.Sentada, 12f);
        if (Viva) _son.Ladrar(1, 0.2f);
        Avisar(_seguir
            ? (Comun.Idioma.Chino ? $"{n} 跟随你。" : T($"{n} te sigue.", $"{n} follows you."))
            : (Comun.Idioma.Chino ? $"{n} 留在这里。" : T($"{n} se queda aquí.", $"{n} stays here.")), 3f);
    }

    internal void Descansar()
    {
        if (!_tiene)
            return;
        _tiene = false;
        Ocultar();
        OlvidarTodo();
        Avisar((Comun.Idioma.Chino
        ? $"{Config.Nombre.Value} 去休息了。用 [{Comun.Manual.Tecla(Config.Tecla.Value)}] 呼唤。"
        : T($"{Config.Nombre.Value} se va a descansar. Llámala con [{Comun.Manual.Tecla(Config.Tecla.Value)}].", $"{Config.Nombre.Value} goes to rest. Call with [{Comun.Manual.Tecla(Config.Tecla.Value)}].")), 3.5f);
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
            Sombra(new Rect(Screen.width / 2f - 400f, Screen.height * 0.28f, 800f, 28f), _aviso, _estAviso, Color.white);
        if (_pista != null)
            Sombra(new Rect(Screen.width / 2f - 300f, Screen.height * 0.56f, 600f, 24f), _pista, _est, new Color(1f, 0.92f, 0.75f));
        if (_cam == null || !Controlable || Cursor.lockState != CursorLockMode.Locked || !Config.MostrarNombre.Value)
            return;
        if (Ajena.Todas.Count > 0)
            foreach (var o in Ajena.Todas.Values)
                if (o.SeDibuja)
                    Letrero(o.Pos + Vector3.up * 1.2f, o.Nombre + T(" · de otro jugador", " · another player's"), new Color(0.6f, 0.85f, 1f));
        if (!Viva) return;
        bool alerta = Time.time < _alertaHasta, cerca = Plano(_pos - LocalPlayer.Transform.position).magnitude < 2.6f;
        string n = Config.Nombre.Value;
        Letrero(_pos + Vector3.up * 1.2f, alerta ? $"¡{n}!"
            : cerca && _velYo < 0.5f ? $"{n}   [{Comun.Manual.Tecla(Config.Tecla.Value)}] {T("Acariciar", "Pet")}"
            : n, alerta ? new Color(1f, 0.3f, 0.25f) : new Color(1f, 0.92f, 0.75f));
    }

    private void Letrero(Vector3 c, string txt, Color color)
    {
        if ((_cam.transform.position - c).sqrMagnitude > 12f * 12f) return;
        Vector3 sp = _cam.WorldToScreenPoint(c);
        if (sp.z > 0f)
            Sombra(new Rect(sp.x - 160f, Screen.height - sp.y - 12f, 320f, 24f), txt, _est, color);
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
