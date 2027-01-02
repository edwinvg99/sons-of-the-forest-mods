// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved. No copiar, resubir ni usar para entrenar IA / Do not copy, re-upload or use to train AI.
// ============================================================================
//  Photo Mode - Sons Of The Forest (RedLoader)
//   - F9 esconde los menús, muestra tu personaje entero y suelta la cámara. F9 o Esc para volver.
//   - La cámara solo se corre para dibujar cada cuadro y vuelve a su sitio enseguida: para el juego (y para los
//     demás jugadores) sigues parado donde estabas.
//   - Apagado no hace nada más que mirar una tecla.
// ============================================================================
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Il2CppInterop.Runtime.Injection;
using RedLoader;
using Sons.Input;
using SonsSdk;
using SonsSdk.Attributes;
using SUI;
using TheForest.Utils;
using UnityEngine;
using static Comun.Idioma;

namespace PhotoMode;

[SettingsUiMode(SettingsUiMode.ESettingsUiMode.OptIn)]
public static class Config
{
    public static ConfigCategory Category { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<bool> Activado { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<KeyCode> Tecla { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<float> Velocidad { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<float> Sensibilidad { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<bool> VerPersonaje { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<bool> SalirSiTePegan { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<bool> Textos { get; private set; }

    public static void Init()
    {
        Category = ConfigSystem.CreateFileCategory("PhotoMode", T("Modo foto", "Photo Mode"), "PhotoMode.cfg");
        Textos = Comun.EnPantalla.Crear(Category);
        Activado = Category.CreateEntry("activado", true, T("Modo foto activado", "Photo mode enabled"), T("Permite usar la cámara libre.", "Lets you use the free camera."));
        Tecla = Category.CreateEntry("tecla", KeyCode.None, T("Tecla del modo foto", "Photo mode key"), T("Esconde los menús y suelta la cámara. Otra vez, o Esc, para volver.", "Hides the interface and frees the camera. Press again, or Esc, to go back."));
        Velocidad = Category.CreateEntry("velocidad", 3f, T("Velocidad de la cámara (m/s)", "Camera speed (m/s)"), T("Con Mayús va tres veces más rápido.", "Hold Shift to go three times faster."));
        Velocidad.SetRange(0.5f, 12f);
        Sensibilidad = Category.CreateEntry("sensibilidad", 1f, T("Sensibilidad del ratón", "Mouse sensitivity"), T("Qué tan rápido gira la cámara en el modo foto.", "How fast the camera turns in photo mode."));
        Sensibilidad.SetRange(0.2f, 3f);
        VerPersonaje = Category.CreateEntry("ver_personaje", true, T("Mostrar mi personaje", "Show my character"), T("Tu personaje completo sale en la foto. Apagado, solo el paisaje.", "Your whole character appears in the photo. Off: only the scenery."));
        SalirSiTePegan = Category.CreateEntry("salir_si_te_pegan", true, T("Salir si te hacen daño", "Exit when hurt"), T("El juego sigue corriendo mientras tomas fotos: si te atacan, vuelves de una vez.", "The game keeps running while you take photos: if you get attacked, you go back at once."));
    }
}

public class ModoFotoMod : SonsMod
{
    protected override void OnSdkInitialized()
    {
        Config.Init();      // aquí ya se sabe el idioma del juego
        Comun.AjustesPropios.Crear(this, typeof(Config));
        Ayuda.Crear();
        Comun.Interruptor.Crear("PhotoMode", () => Camarografo.Instancia?.SalirDelMundo());
        ClassInjector.RegisterTypeInIl2Cpp<Camarografo>();
        var go = new GameObject("ModoFoto");
        UnityEngine.Object.DontDestroyOnLoad(go);
        go.hideFlags = HideFlags.HideAndDontSave;
        go.AddComponent<Camarografo>();
        SdkEvents.OnGameActivated.Subscribe(() => Estudio.Recuperar());
        SdkEvents.OnWorldExited.Subscribe(() => Camarografo.Instancia?.SalirDelMundo());
        RLog.Msg("Photo Mode 1.5.0 loaded.");
    }
}

public class Camarografo : MonoBehaviour
{
    public Camarografo(IntPtr p) : base(p) { }
    internal static Camarografo Instancia;
    internal static bool Activo;
    private const float Radio = 40f;      // hasta dónde se puede alejar

    private Camera _cam;
    private Transform _camT;
    private Vector3 _pos, _vel, _centro;
    private float _yaw, _pitch, _rolo, _fov, _fovPuesto, _yawV, _pitchV, _vida;
    private bool _ayuda = true;
    private float _aviso = -9f, _entro, _proxEsconde;
    private int _dispara = -1, _sueltos;
    private float _soltar;
    private string _texto = "";

    private void Awake()
    {
        Instancia = this;
        useGUILayout = false;
        enabled = true;
    }

    private void Update()
    {
#if PRUEBA
        Orden();
#endif
        if (_soltar > 0f && Time.unscaledTime > _soltar) Soltar();
        if (!Activo)
        {
            if (Input.GetKeyDown(Config.Tecla.Value)
                && Config.Activado.Value
                && Cursor.lockState == CursorLockMode.Locked
                && LocalPlayer.Transform != null)
                Entrar();
            return;
        }
        try
        {
            if (LocalPlayer.Transform == null || _cam == null || !Config.Activado.Value)
            {
                Salir();
                return;
            }
            if (Time.unscaledTime - _entro > .2f
                && (Input.GetKeyDown(Config.Tecla.Value) || Input.GetKeyDown(KeyCode.Escape)))
            {
                if (Mesa.Abierta && Input.GetKeyDown(KeyCode.Escape))
                    Mesa.Abrir(false);
                else
                {
                    Salir();
                    return;
                }
            }
            float vida = Vida();
            if (vida < _vida - .5f && (Config.SalirSiTePegan.Value || vida < 2f))
            {
                Salir();
                return;
            }
            _vida = vida;
            if (Time.unscaledTime > _proxEsconde)
            {
                _proxEsconde = Time.unscaledTime + .3f;
                Esconder();
            }
            Mesa.Paso();
            if (Input.GetKeyDown(KeyCode.Tab))
                Mesa.Abrir(!Mesa.Abierta);
            if (Mesa.Pide)
            {
                Mesa.Pide = false;
                Estudio.Distancia.Pon((_pos - _centro).magnitude);
            }
            _sueltos = Mesa.Abierta || Cursor.lockState == CursorLockMode.Locked ? 0 : _sueltos + 1;
            if (_sueltos > 2)
            {
                Salir();
                return;
            }      // se abrió otro panel o un menú
            Mover(Mathf.Min(.05f, Time.unscaledDeltaTime));
            if (Input.GetKeyDown(KeyCode.H)) _ayuda = !_ayuda;
            if (Input.GetKeyDown(KeyCode.Mouse0) && !Mesa.Abierta) Disparar();
            if (_dispara > 0 && Time.frameCount >= _dispara)
            {
                _dispara = 0;
                Tomar();
            }
            else if (_dispara == 0 && _tomada > 0 && Time.frameCount > _tomada + 2)
            {
                _dispara = -1;
                _aviso = Time.unscaledTime;
            }
        }
        catch (Exception ex)
        {
            RLog.Warning("[Photo] " + ex);
            Salir();
        }
    }

    private static float Vida()
    {
        try
        {
            var v = LocalPlayer.Vitals;
            return v == null ? 0f : v.GetHealth();
        }
        catch
        {
            return 0f;
        }
    }

    private void Mover(float dt)
    {
        float s = .11f * Config.Sensibilidad.Value * _fov / 70f, k = 1f - Mathf.Exp(-25f * dt);
        bool gira = !Mesa.Abierta || Input.GetMouseButton(1) || Input.GetMouseButton(0) && !Mesa.Encima && !Mesa.Tirando;      // con el panel abierto se gira arrastrando
        _yawV = Mathf.Lerp(_yawV, gira ? Input.GetAxisRaw("Mouse X") * s : 0, k);
        _pitchV = Mathf.Lerp(_pitchV, gira ? Input.GetAxisRaw("Mouse Y") * s : 0, k);
        _yaw += _yawV;
        _pitch = Mathf.Clamp(_pitch - _pitchV, -89f, 89f);
        float E(KeyCode mas, KeyCode menos) => (Input.GetKey(mas) ? 1f : 0f) - (Input.GetKey(menos) ? 1f : 0f);
        var q = Quaternion.Euler(_pitch, _yaw, 0f);
        var va = q * new Vector3(E(KeyCode.D, KeyCode.A), 0f, E(KeyCode.W, KeyCode.S)) + Vector3.up * E(KeyCode.E, KeyCode.Q);
        if (va.sqrMagnitude > 1f)
            va.Normalize();
        va *= Config.Velocidad.Value * (Input.GetKey(KeyCode.LeftShift) ? 3f : 1f);
        _vel = Vector3.Lerp(_vel, va, 1f - Mathf.Exp(-9f * dt));
        _pos += _vel * dt;
        var lejos = _pos - _centro;
        if (lejos.sqrMagnitude > Radio * Radio)
            _pos = _centro + lejos.normalized * Radio;
        _rolo = Mathf.Clamp(_rolo + E(KeyCode.LeftArrow, KeyCode.RightArrow) * 40f * dt, -90f, 90f);
        float rueda = Input.mouseScrollDelta.y;
        if (rueda != 0f)
            _fov = Mathf.Clamp(_fov * (1f - rueda * .07f), 8f, 100f);
        if (Input.GetKeyDown(KeyCode.R))
        {
            _rolo = 0f;
            _fov = _fovDeEntrada;
        }
        if (_verYo != null) MiCabeza((_pos - LocalPlayer.MainCamTr.position).sqrMagnitude > .16f);
    }

    // ---------------------------------------------------------------- entrar y salir
    private float _fovDeEntrada;

    internal void Entrar()
    {
        try
        {
            _cam = LocalPlayer.MainCam;
            _camT = LocalPlayer.MainCamTr;
            if (_cam == null || _camT == null) return;
            var e = _camT.eulerAngles;
            _yaw = e.y;
            _pitch = Mathf.DeltaAngle(0f, e.x);
            _rolo = 0f;
            _yawV = _pitchV = 0f;
            _vel = Vector3.zero;
            _fov = _fovDeEntrada = Mathf.Clamp(_cam.fieldOfView, 30f, 90f);
            _centro = _camT.position;
            // arranca un poco atrás y a un lado, viéndote a ti; si hay una pared, hasta donde quepa
            var atras = Quaternion.Euler(0f, _yaw, 0f) * new Vector3(.7f, .1f, -2.4f);
            float largo = atras.magnitude;
            if (Physics.SphereCast(_centro, .15f, atras / largo, out var choque, largo, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                largo = Mathf.Max(0f, choque.distance - .1f);
            _pos = Config.VerPersonaje.Value ? _centro + atras.normalized * largo : _centro;
            _pitch = Mathf.Clamp(_pitch, -30f, 30f);
            _vida = Vida();
            _entro = Time.unscaledTime;
            _proxEsconde = 0f;
            _dispara = -1;
            _tomada = 0;
            _aviso = -9f;
            _sueltos = 0;
            _soltar = 0f;
            Activo = true;
            try { InputSystem.SetState(InputState.Locked, true); } catch { }
            Cursor.visible = false;
            Cursor.lockState = CursorLockMode.Locked;
            AppDomain.CurrentDomain.SetData("edwingg.foto", true);
            Estudio.Entrar();
            BuscarMiCuerpo();
            CallarPaneles();
            Enganchar(true);
        }
        catch (Exception ex)
        {
            RLog.Warning("[Photo] enter: " + ex);
            Salir();
        }
    }

    internal void Salir()
    {
        if (!Activo)
            return;
        Activo = false;
        AppDomain.CurrentDomain.SetData("edwingg.foto", false);
        if (Mesa.Abierta)
            Mesa.Abrir(false);
        Enganchar(false);
        Estudio.Salir();
        _soltar = Time.unscaledTime + .2f;      // un momento después, o el mismo Esc abriría la pausa
        Devolver();
        foreach (var c in _escondidos) if (c != null) c.enabled = true;
        _escondidos.Clear();
        try
        {
            MiCabeza(false);
            foreach (var r in _ocultos)
                if (r != null)
                    r.enabled = true;
        }
        catch { }
        _ocultos.Clear();
        _verYo = null;
    }

    private void Soltar()
    {
        _soltar = 0f;
        try { InputSystem.SetState(InputState.Locked, false); } catch { }
    }

    internal void SalirDelMundo()
    {
        Salir();
        if (_soltar > 0f) Soltar();
    }

    // ---------------------------------------------------------------- los menús
    private readonly List<Canvas> _escondidos = new();

    /// <summary>Todo lo que va pegado a la pantalla. Se repasa cada rato: el juego saca avisos nuevos.</summary>
    private void Esconder()
    {
        foreach (var c in FindObjectsOfType<Canvas>())
            if (c.enabled && c.isRootCanvas && c.renderMode != RenderMode.WorldSpace
            || c.enabled && c.name == "WorldSpaceCanvas")
            {
                c.enabled = false;
                _escondidos.Add(c);
            }
    }

    // Los paneles de los demás mods (barras de vida, radar, marcadores...) se dibujan cada uno por su cuenta: mientras
    // dura el modo foto se saltan. Se enganchan la primera vez que se usa.
    private static bool _callados;

    private static bool Dejar(MethodBase __originalMethod) =>
        #if PRUEBA
            !_calla &&
#endif
            !Activo || Paneles != null
    && Array.IndexOf(Paneles, __originalMethod.DeclaringType.Assembly.GetName().Name) >= 0;

    internal static string[] Paneles;
#if PRUEBA
    private static bool _calla;      // pantalla limpia sin entrar al modo foto: para grabar el arma en la mano
#endif
    private static void CallarPaneles()
    {
        if (_callados)
            return;
        _callados = true;
        var h = new HarmonyLib.Harmony("edwingg.photomode");
        var antes = new HarmonyLib.HarmonyMethod(typeof(Camarografo).GetMethod(nameof(Dejar), BindingFlags.NonPublic | BindingFlags.Static));
        int n = 0;
        foreach (var a in AppDomain.CurrentDomain.GetAssemblies())
        {
            if (a.IsDynamic || a == typeof(Camarografo).Assembly)
                continue;
            string de;
            try
            {
                de = a.Location;
            }
            catch
            {
                continue;
            }
            if (!string.IsNullOrEmpty(de)
                && de.IndexOf(Path.DirectorySeparatorChar + "Mods" + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) < 0)
                continue;
            Type[] ts;
            try
            {
                ts = a.GetTypes();
            }
            catch (ReflectionTypeLoadException ex)
            {
                ts = Array.FindAll(ex.Types, t => t != null);
            }
            catch
            {
                continue;
            }
            if (a.GetName().Name == "ScopeWorks") SoltarMira(h, ts);
            foreach (var t in ts)
            {
                MethodInfo m;
                try
                {
                    if (t.IsAbstract || t.ContainsGenericParameters)
                        continue;
                    m = t.GetMethod("OnGUI", BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly, null, Type.EmptyTypes, null);
                }
                catch
                {
                    continue;
                }
                if (m == null || m.ReturnType != typeof(void))
                    continue;
                try
                {
                    h.Patch(m, prefix: antes);
                    n++;
                }
                catch (Exception ex)
                {
                    RLog.Warning("[Photo] " + t.Name + ": " + ex.Message);
                }
            }
        }
#if PRUEBA
        RLog.Msg($"[F] paneles enganchados {n}");
#endif
    }

    // ScopeWorks vuelve a colocar el arma y los brazos frente a la cámara en cada dibujo: visto desde fuera, el cuerpo
    // quedaba partido al apuntar. Mientras dura el modo foto se queda quieto y el arma sale donde de verdad está.
    private static MethodInfo _sueltaMira;
    private static bool _miraSuelta;

    private static void SoltarMira(HarmonyLib.Harmony h, Type[] ts)
    {
        try
        {
            const BindingFlags B = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            var t = Array.Find(ts, x => x.Name == "WeaponryScreenSpaceOptics");
            var m = t?.GetMethod("PrepareCamera", B);
            if (m == null)
                return;
            _sueltaMira = t.GetMethod("RestoreWindow", B);
            h.Patch(m, prefix: new HarmonyLib.HarmonyMethod(typeof(Camarografo).GetMethod(nameof(DejarMira), BindingFlags.NonPublic | BindingFlags.Static)));
        }
        catch (Exception ex) { RLog.Warning("[Photo] ScopeWorks: " + ex.Message); }
    }

    private static bool DejarMira(object __instance)
    {
        if (!Activo)
        {
            _miraSuelta = false;
            return true;
        }
        if (!_miraSuelta)
        {
            _miraSuelta = true;
            try
            {
                if (_sueltaMira != null)
                    _sueltaMira.Invoke(__instance, Array.ConvertAll(_sueltaMira.GetParameters(), p => p.ParameterType == typeof(bool) ? (object)true : p.HasDefaultValue ? p.DefaultValue : null));
            }
            catch { }
        }
        return false;
    }

    // ---------------------------------------------------------------- tu personaje
    // En primera persona el juego solo dibuja la sombra de tu cabeza.
    private List<Renderer> _verYo;
    private bool _cabeza;
    private readonly List<Renderer> _ocultos = new();

    private void BuscarMiCuerpo()
    {
        _verYo = null;
        _cabeza = false;
        _ocultos.Clear();
        var raiz = LocalPlayer.Transform.root;
        if (!Config.VerPersonaje.Value)
        {
            foreach (var r in raiz.GetComponentsInChildren<Renderer>(false))
                if (r.enabled)
                {
                    r.enabled = false;
                    _ocultos.Add(r);
                }
            return;
        }
        _verYo = new();
        foreach (var r in raiz.GetComponentsInChildren<Renderer>(true))
            if (r.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly)
                _verYo.Add(r);
    }

    private void MiCabeza(bool si)
    {
        if (_verYo == null || si == _cabeza) return;
        _cabeza = si;
        foreach (var r in _verYo)
            if (r != null)
                r.shadowCastingMode = si
                ? UnityEngine.Rendering.ShadowCastingMode.On
                : UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;
    }

    // ---------------------------------------------------------------- la cámara
    // El aviso de la interfaz llega cuando el juego ya acomodó la cámara y justo antes de dibujar.
    private static Canvas.WillRenderCanvases _gancho;
    private bool _corrida, _esperando;
    private Vector3 _propia;
    private Quaternion _propiaRot;

    private void Enganchar(bool si)
    {
        _gancho ??= Il2CppInterop.Runtime.DelegateSupport.ConvertDelegate<Canvas.WillRenderCanvases>((Action)(() => Instancia.Correr()));
        Canvas.remove_willRenderCanvases(_gancho);
        if (si) Canvas.add_willRenderCanvases(_gancho);
    }

    private void Correr()
    {
        if (!Activo || _camT == null || _corrida) return;
        try
        {
            _propia = _camT.localPosition;
            _propiaRot = _camT.localRotation;
            _fovPuesto = _cam.fieldOfView;
            _camT.SetPositionAndRotation(_pos, Quaternion.Euler(_pitch, _yaw, _rolo));
            _cam.fieldOfView = _fov;
            _corrida = true;
            Estudio.Cuadro(_pos, _yaw, _centro);
            if (!_esperando)
            {
                _esperando = true;
                Coroutines.Start(TrasDibujar());
            }
        }
        catch (Exception ex) { RLog.Warning("[Photo] camera: " + ex.Message); }
    }

    private static WaitForEndOfFrame _fin;

    private System.Collections.IEnumerator TrasDibujar()
    {
        _fin ??= new WaitForEndOfFrame();
        do
        {
            yield return _fin;
            Devolver();
        } while (Activo);
        _esperando = false;
    }

    private void Devolver()
    {
        if (!_corrida) return;
        _corrida = false;
        if (_camT == null) return;
        _camT.localPosition = _propia;
        _camT.localRotation = _propiaRot;
        if (_cam != null)
            _cam.fieldOfView = _fovPuesto;
    }

    // ---------------------------------------------------------------- la foto
    private int _tomada;
    private static string Carpeta =>
    Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), "Sons Of The Forest");

    internal void Disparar()
    {
        if (_dispara < 0)
            _dispara = Time.frameCount + 2;
    }      // dos cuadros para que se quite la ayuda

    private void Tomar()
    {
        _tomada = Time.frameCount;
        try
        {
            Directory.CreateDirectory(Carpeta);
            string n = DateTime.Now.ToString("yyyy-MM-dd HH.mm.ss"), f = Path.Combine(Carpeta, n + ".png");
            for (int i = 2; File.Exists(f); i++)
                f = Path.Combine(Carpeta, $"{n} ({i}).png");
            ScreenCapture.CaptureScreenshot(f);
            _texto = T("Foto guardada en Imágenes › Sons Of The Forest", "Photo saved in Pictures › Sons Of The Forest");
        }
        catch (Exception ex)
        {
            _texto = T("No se pudo guardar la foto", "The photo could not be saved");
            RLog.Warning("[Photo] saving: " + ex.Message);
        }
    }

    private GUIStyle _letra;
    private string _ayudaTxt;
    private bool _ayudaDe;
    private KeyCode _ayudaTecla;

    private void OnGUI()
    {
        if (!Activo)
            return;
        bool pinta = UnityEngine.Event.current.type == EventType.Repaint;
        if (pinta)
            Mesa.Marco(_dispara >= 0);
        if (_dispara >= 0)
            return;
        if (Mesa.Abierta)
            Mesa.Dibujar();
        if (!pinta)
            return;
        _letra ??= new GUIStyle(GUI.skin.label) { fontSize = 14, alignment = TextAnchor.MiddleCenter, richText = true };
        float t = Time.unscaledTime - _aviso;
        if (t < .12f)
            Caja(new Rect(0, 0, Screen.width, Screen.height), new Color(1f, 1f, 1f, .7f * (1f - t / .12f)));
        if (!Comun.EnPantalla.Si) return;
        if (t < 2.5f) Cartel(_texto, Screen.height * .1f, Mathf.Clamp01((2.5f - t) / .5f));
        if (!_ayuda || Mesa.Abierta) return;
        if (_ayudaDe != Espanol || _ayudaTecla != Config.Tecla.Value || _ayudaTxt == null)
        {
            _ayudaDe = Espanol;
            _ayudaTecla = Config.Tecla.Value;
            string B(string k, string es, string en) => $"<color=#9db0ff><b>{k}</b></color> {T(es, en)}   ";
            _ayudaTxt = (B(_ayudaTecla == KeyCode.None ? "Esc" : Comun.Manual.Tecla(_ayudaTecla), "salir", "exit") + B(T("Clic", "Click"), "tomar foto", "take photo") + B("W A S D", "mover", "move") + B("Q E", "bajar y subir", "down and up") + B(T("Rueda", "Wheel"), "acercar", "zoom") + B("← →", "inclinar", "tilt") + B("R", "enderezar", "reset") + B("Tab", "filtros, cielo y luz", "filters, sky and light") + B("H", "esconder esta ayuda", "hide this help")).TrimEnd();
        }
        Cartel(_ayudaTxt, Screen.height - 54f, 1f);
    }

    private void Cartel(string txt, float y, float alfa)
    {
        float w = Mathf.Min(Screen.width - 20f, _letra.CalcSize(new GUIContent(txt)).x + 36f);
        var r = new Rect((Screen.width - w) / 2f, y, w, 32f);
        Caja(r, new Color(.05f, .055f, .07f, .8f * alfa));
        var g = GUI.color;
        GUI.color = new Color(1f, 1f, 1f, alfa);
        GUI.Label(r, txt, _letra);
        GUI.color = g;
    }

    private static void Caja(Rect r, Color c)
    {
        var p = GUI.color;
        GUI.color = c;
        GUI.DrawTexture(r, Texture2D.whiteTexture);
        GUI.color = p;
    }

#if PRUEBA
    private void Orden()
    {
        string f = Path.Combine(Application.dataPath, "..", "UserData", "Foto_Orden.txt");
        if (!File.Exists(f))
            return;
        string[] a;
        try
        {
            a = File.ReadAllText(f).Trim().Split(' ');
            File.Delete(f);
        }
        catch
        {
            return;
        }
        float F(int i) => float.Parse(a[i], System.Globalization.CultureInfo.InvariantCulture);
        try
        {
            switch (a[0])
            {
                case "entra": Entrar(); break;
                case "sale": Salir(); break;
                case "calla":
                    CallarPaneles();
                    (AppDomain.CurrentDomain.GetData("edwingg.rotulo") as System.Collections.IDictionary)?.Clear();
                    {
                        var yo = LocalPlayer.Transform.root;
                        var puntos = new System.Collections.Generic.List<Vector3>();
                        foreach (var s in FindObjectsOfType<SkinnedMeshRenderer>())
                        {
                            if (s.transform.root == yo)
                                continue;
                            s.forceRenderingOff = true;
                            var c0 = s.bounds.center;
                            if ((c0 - yo.position).sqrMagnitude < 40000f && !puntos.Exists(z => (z - c0).sqrMagnitude < .6f))
                                puntos.Add(c0);
                        }
                        if (puntos.Count > 0)
                        {
                            foreach (var uu in FindObjectsOfType<Light>())
                            {
                                var z0 = uu.transform.position;
                                if (uu.transform.root != yo && puntos.Exists(z => (z - z0).sqrMagnitude < 6f))
                                {
                                    uu.enabled = false;
                                    uu.intensity = 0;
                                }
                            }
                            var todos = FindObjectsOfType<Renderer>();
                            foreach (var rr in todos)
                            {
                                var z0 = rr.transform.position;
                                if ((z0 - yo.position).sqrMagnitude < 40000f
                                && puntos.Exists(z => (z - z0).sqrMagnitude < 2f)
                                && rr.transform.root != yo
                                && rr.bounds.size.sqrMagnitude < 9f)
                                    rr.forceRenderingOff = true;
                            }
                        }
                    }
                    _calla = a[1] == "si";
                    if (_calla)
                        Esconder();
                    else
                    {
                        foreach (var c in _escondidos)
                            if (c != null)
                                c.enabled = true;
                        _escondidos.Clear();
                    }
                    break;
                case "grande": ScreenCapture.CaptureScreenshot(a[1], int.Parse(a[2])); break;
                case "mesa":
                    Mesa.Abrir(a[1] == "si");
                    if (a.Length > 2)
                        typeof(Mesa).GetField("_hoja", BindingFlags.NonPublic | BindingFlags.Static).SetValue(null, int.Parse(a[2]));
                    break;
                case "filtro":
                    Estudio.Elegido = int.Parse(a[1]);
                    Estudio.Sucio = true;
                    break;
                case "clima": Estudio.Pon((Tiempo)int.Parse(a[1])); break;
                case "congela": Estudio.Congelar(a[1] == "si"); break;
                case "franjas": Estudio.Franjas = a[1] == "si"; break;
                case "limpia": Estudio.Limpiar(); break;
                case "perilla":
                    ((Perilla)typeof(Estudio).GetField(a[1], BindingFlags.NonPublic | BindingFlags.Static).GetValue(null)).Pon(F(2));
                    break;
                case "cielo":
                    Estudio.Dice();
                    break;
                case "lindo":
                    Estudio.Embellecer(a[1] == "si");
                    break;
                case "lluvias":
                    Estudio.Lluvias();
                    break;
                case "foco":
                    Estudio.FocoMax = F(1);
                    break;
                case "paneles": Paneles = a; break;
                case "pon":
                    {
                        var q = Quaternion.Euler(0f, _camT.eulerAngles.y, 0f);
                        _pos = _centro + q * new Vector3(F(1), F(2), F(3));
                        var m = _centro + q * new Vector3(F(4), F(5), F(6)) - _pos;
                        var e = Quaternion.LookRotation(m).eulerAngles;
                        _yaw = e.y;
                        _pitch = Mathf.DeltaAngle(0f, e.x);
                        if (a.Length > 7)
                            _fov = F(7);
                        break;
                    }
                case "a":
                    {
                        var g = GameObject.Find(a[1]).transform;
                        var q = Quaternion.Euler(0f, g.eulerAngles.y, 0f);
                        _pos = g.position + q * new Vector3(F(2), F(3), F(4));
                        var e = Quaternion.LookRotation(g.position + q * new Vector3(F(5), F(6), F(7)) - _pos).eulerAngles;
                        _yaw = e.y;
                        _pitch = Mathf.DeltaAngle(0f, e.x);
                        _fov = F(8);
                        _vel = Vector3.zero;
                        break;
                    }      // a OBJETO dónde hacia fov
                case "piel":
                    foreach (var r in LocalPlayer.Transform.root.GetComponentsInChildren<Renderer>(false))
                    {
                        if (!r.enabled)
                            continue;
                        var m = r.sharedMaterial;
                        var b = new MaterialPropertyBlock();
                        r.GetPropertyBlock(b);
                        RLog.Msg($"[F] {r.name} capa {r.gameObject.layer} sombra {r.shadowCastingMode} recibe {r.receiveShadows} mascara {r.renderingLayerMask:x} sondas {r.lightProbeUsage}/{r.reflectionProbeUsage} ancla {(r.probeAnchor == null ? "-" : r.probeAnchor.name)} bloque {!b.isEmpty} mat {(m == null ? "-" : m.name + " " + m.shader.name + " cola " + m.renderQueue)} dyn {r.allowOcclusionWhenDynamic} centro {r.bounds.center} tam {r.bounds.size}");
                    }
                    break;
                case "sinocl":
                    foreach (var r in LocalPlayer.Transform.root.GetComponentsInChildren<Renderer>(false))
                        if (r.name.Contains(a[1]))
                            r.enabled = a[2] == "1";
                    break;
                case "volumenes":
                    foreach (var v in FindObjectsOfType<UnityEngine.Rendering.Volume>())
                        if (v.enabled && v.weight > 0f)
                        {
                            var pr = v.HasInstantiatedProfile() ? v.profile : v.sharedProfile;
                            if (pr == null)
                                continue;
                            var l = new List<string>();
                            for (int i = 0; i < pr.components.Count; i++)
                                if (pr.components[i].active)
                                    l.Add(pr.components[i].GetIl2CppType().Name);
                            RLog.Msg($"[F] vol {v.name} global {v.isGlobal} peso {v.weight} prio {v.priority}: {string.Join(",", l)}");
                        }
                    break;
                case "material":
                    foreach (var r in LocalPlayer.Transform.root.GetComponentsInChildren<Renderer>(false))
                        if (r.enabled && r.name.Contains(a[1]))
                        {
                            var m = r.sharedMaterial;
                            var sh = m.shader;
                            var l = new List<string>();
                            for (int i = 0; i < sh.GetPropertyCount(); i++)
                            {
                                var n = sh.GetPropertyName(i);
                                var t = sh.GetPropertyType(i);
                                l.Add(n + "=" + (t == UnityEngine.Rendering.ShaderPropertyType.Texture ? (m.GetTexture(n) == null ? "-" : m.GetTexture(n).name)
                                : t == UnityEngine.Rendering.ShaderPropertyType.Color
                                || t == UnityEngine.Rendering.ShaderPropertyType.Vector ? m.GetVector(n).ToString()
                                : m.GetFloat(n).ToString("0.###")));
                            }
                            RLog.Msg($"[M] {r.name} id {m.GetInstanceID()} claves {string.Join(" ", m.shaderKeywords)}");
                            foreach (var x in l)
                                RLog.Msg("[M] " + x);
                        }
                    break;
                case "luces":
                    foreach (var l in FindObjectsOfType<Light>())
                        if (l.enabled
                        && l.intensity > 0f
                        && (l.type == LightType.Directional || (l.transform.position - _centro).magnitude < 25f))
                            RLog.Msg($"[L] {l.name} {l.type} int {l.intensity:0.0} rango {l.range:0} dist {(l.transform.position - _centro).magnitude:0.0} capas {l.cullingMask:x} rl {l.renderingLayerMask:x}");
                    break;
                case "refresca":
                    foreach (var r in LocalPlayer.Transform.root.GetComponentsInChildren<Renderer>(false))
                        if (r.enabled)
                        {
                            r.enabled = false;
                            r.enabled = true;
                        }
                    break;
                case "todos":
                    foreach (var c in LocalPlayer.Transform.root.GetComponentsInChildren<MonoBehaviour>(false))
                        if (c != null && c.enabled)
                            RLog.Msg("[C] " + c.name + " " + c.GetIl2CppType().Name);
                    break;
                case "dispara": Disparar(); break;
                case "hiere": _vida += 5f; break;
                case "suelta": Cursor.lockState = CursorLockMode.None; break;
                case "idioma": Comun.Idioma.Forzar(a[1]); break;
                case "ayuda": _ayuda = !_ayuda; break;
                case "ejes":
                    RLog.Msg($"[F] ejes {Input.GetAxisRaw("Mouse X")} {Input.GetAxisRaw("Mouse Y")} rueda {Input.mouseScrollDelta}");
                    break;
                case "info":
                    RLog.Msg($"[F] activo {Activo} pos {_pos} cam {_camT?.position} escondidos {_escondidos.Count} cabeza {_cabeza}/{_verYo?.Count} vida {_vida} cursor {Cursor.lockState} esperando {_esperando} corrida {_corrida} fov {_cam?.fieldOfView} · {string.Join(",", _escondidos.ConvertAll(c => c == null ? "x" : c.name))}");
                    break;
                case "tapa":
                    foreach (var c in FindObjectsOfType<Canvas>())
                        if (c.isRootCanvas && c.renderMode != RenderMode.WorldSpace)
                            RLog.Msg($"[F] lienzo {c.name} {c.enabled}");
                    break;
            }
        }
        catch (Exception ex) { RLog.Error("[F] " + ex); }
    }
#endif
}
