// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// El panel de los mods (F4): abrir cada uno, escoger su tecla y leer para qué sirve. Cada mod entrega lo suyo y todos salen en una sola ventana: la dibuja el primero que cargó.
// Entre mods solo se pasan tipos de .NET (AppDomain), así cada uno trae su copia de este archivo y ninguno depende de otro.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using RedLoader;
using TheForest.Utils;
using UnityEngine;
using static Comun.Idioma;
using static Comun.Lienzo;
namespace Comun;
/// <summary>Los renglones de un tema. Hecho: 1 listo, 0 pendiente, -1 sin marca. Pide y Da: objeto, cantidad, objeto, cantidad...</summary>
internal sealed class Hojas
{
    internal readonly List<object[]> L = new();
    internal string E(KeyCode k) => Manual.Tecla(k);
    internal void P(string titulo, string texto = "", int icono = 0, string tecla = null, int hecho = -1, (int, int)[] pide = null, (int, int)[] da = null) =>
        L.Add(new object[] { titulo, texto, icono, tecla, hecho, Plano(pide), Plano(da) });
    internal void K(string tecla, string titulo, string texto = "") => P(titulo, texto, 0, tecla);
    private static int[] Plano((int, int)[] a) => a?.SelectMany(x => new[] { x.Item1, x.Item2 }).ToArray();
}
internal static class Manual
{
    private const string Lista = "edwingg.manual", Dueno = "edwingg.manual.dueno", Llave = "edwingg.panel.tecla", Edad_ = "edwingg.manual.edad";
    private const float W = 1240, H = 884, Izq = 236;
    /// <summary>Súbela cada vez que el panel gane algo: con mods de fechas distintas lo dibuja siempre el más nuevo, no el primero que cargó.</summary>
#if PRUEBA
    private const int Edad = 99;      // en pruebas manda el panel del mod que se está probando
#else
    private const int Edad = 4;
#endif
    private static void Relevar()
    {
        foreach (var a in AppDomain.CurrentDomain.GetAssemblies())
        {
            if (a == typeof(Manual).Assembly || a.IsDynamic) continue;
            try
            {
                var m = a.GetType("Comun.Manual", false)?.GetMethod("Paso", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
                if (m != null)
                    GlobalEvents.OnUpdate.Unsubscribe(m);
            }
            catch { }
        }
    }

    /// <summary>Agrega este mod a la guía. «aqui» dice qué tema toca según lo que se está mirando, o -1.</summary>
    internal static void Crear(string id, Func<string> nombre, Func<string[]> temas, Action<int, Hojas> arma, Func<int> aqui = null)
    {
        try
        {
            var d = AppDomain.CurrentDomain;
            if (d.GetData(Lista) is not List<object[]> l)
                d.SetData(Lista, l = new List<object[]>());
            l.RemoveAll(x => (string)x[0] == id);
            l.Add(new object[] { id, nombre, temas, (Func<int, List<object[]>>)(i =>
            {
            var h = new Hojas();
            arma(i, h);
            return h.L;
            }), aqui });
            Iconos.Publicar(id);
            Tarjetas.Publicar(id);
            if (d.GetData(Dueno) != null)
            {
                if ((d.GetData(Edad_) is int e ? e : 1) >= Edad)
                    return;
                Relevar();
            }
            d.SetData(Dueno, id);
            d.SetData(Edad_, Edad);
            Leer();
            d.SetData(Llave, (int)_tecla);
            d.SetData("edwingg.manual.ir", (Action<string, int>)IrA);
            GlobalEvents.OnUpdate.Subscribe(Paso);
        }
        catch (Exception ex) { RLog.Warning($"[{id}] guide: {ex.Message}"); }
    }

    internal static string Tecla(KeyCode k) =>
        k switch { KeyCode.LeftAlt => T("Alt izq.", "Left Alt"), KeyCode.CapsLock => T("Bloq Mayús", "Caps Lock"), KeyCode.BackQuote => T("Ñ", "`"), >= KeyCode.Alpha0 and <= KeyCode.Alpha9 => ((int)k - 48).ToString(), KeyCode.LeftBracket => "[", KeyCode.RightBracket => "]", KeyCode.Comma => ",", KeyCode.Period => ".", KeyCode.Minus => "-", KeyCode.Equals => "=", KeyCode.Slash => "/", KeyCode.Semicolon => ";", KeyCode.Quote => "'", KeyCode.None => Panel, KeyCode.Mouse2 or KeyCode.Mouse3 or KeyCode.Mouse4 or KeyCode.Mouse5 or KeyCode.Mouse6 => T("Ratón ", "Mouse ") + ((int)k - 322), _ => k.ToString() };
    /// <summary>La tecla del panel: sirve de rótulo para lo que no tiene tecla propia.</summary>
    internal static string Panel =>
        ((KeyCode)(AppDomain.CurrentDomain.GetData(Llave) is int i ? i : (int)KeyCode.F4)).ToString();

    /// <summary>El «X o Esc para cerrar» de las ventanas; sin tecla propia queda solo Esc.</summary>
    internal static string Cierra(KeyCode k) =>
        k == KeyCode.None
        ? T("Esc para cerrar", "Esc to close")
        : (Chino
        ? $"按 {Tecla(k)} 或 Esc 关闭"
        : T($"{Tecla(k)} o Esc para cerrar", $"{Tecla(k)} or Esc to close"));

    /// <summary>Abre el panel derecho en una hoja de la guía de un mod.</summary>
    private static void IrA(string id, int tema)
    {
        if (_abierta)
            return;
        Abrir();
        int i = _mods.FindIndex(m => (string)m[0] == id);
        if (i >= 0)
            Ir(i, tema);
    }

    // ---------- la tecla y el aviso de las primeras veces ----------
    private static KeyCode _tecla = KeyCode.F4;
    private static int _veces;
    private static string Archivo =>
    Path.Combine(Application.dataPath, "..", "UserData", "edwingg_Panel.txt");

    private static void Leer()
    {
        try
        {
            if (!File.Exists(Archivo))
                return;
            var l = File.ReadAllLines(Archivo);
            var a = l[0].Split(';');
            if (Enum.TryParse(a[0].Trim(), out KeyCode k) && k != KeyCode.None)
                _tecla = k;
            if (a.Length > 1)
                int.TryParse(a[1], out _veces);
            Accesos.Leer(l.Skip(1).Where(x => !Gusto(x)).ToArray());
        }
        catch { }
    }

    private static void Guardar()
    {
        try
        {
            File.WriteAllLines(Archivo, new[] { $"{_tecla};{_veces}", "mods=" + (Interruptor.Apagados ? "off" : "on") }.Concat(Accesos.Escribir()));
        }
        catch { }
    }

    // ---------- el buscador ----------
    private static string _busca = "";

    /// <summary>Lo que no es de las teclas. El orden, los favoritos y los usos son de paneles anteriores: ahora cada mod tiene su puesto fijo.</summary>
    private static bool Gusto(string x)
    {
        int i = x.IndexOf('=');
        if (i < 0)
            return false;
        switch (x[..i])
        {
            case "mods":
                Interruptor.Recordar(x[(i + 1)..].Trim() == "off");
                return true;
            case "sort":
            case "favorites":
            case "uses":
                return true;
            default:
                return false;
        }
    }

    internal static string Llano(string s)
    {
        var c = s.ToLowerInvariant().ToCharArray();
        for (int i = 0; i < c.Length; i++)
        {
            int q = "áéíóúüñ".IndexOf(c[i]);
            if (q >= 0)
                c[i] = "aeiouun"[q];
        }
        return new string(c);
    }

    /// <summary>Qué tan bien responde un mod a lo que se escribió: 3 empieza por el nombre, 2 lo tiene, 1 está en sus botones o en su guía (desde tres letras), 0 nada.</summary>
    private static int Acierta(object[] m, string q)
    {
        string n = Llano(_deMod[(string)m[0]]);
        if (n.StartsWith(q) || n.Contains(" " + q))
            return 3;
        if (n.Contains(q))
            return 2;
        if (q.Length < 3)
            return 0;
        if (Llano((string)m[0]).Contains(q)
        || Llano(((Func<string>)m[1])()).Contains(q)
        || Accesos.De((string)m[0]).Any(a => Llano(Accesos.Nombre(a)).Contains(q))
        || Ajustes.Tiene((string)m[0], t => Llano(t).Contains(q)))
            return 1;
        try
        {
            return ((Func<string[]>)m[2])().Any(t => Llano(t).Contains(q)) ? 1 : 0;
        }
        catch
        {
            return 0;
        }
    }

    /// <summary>Los mods que se ven: todos, o los que responden a lo escrito, el mejor primero.</summary>
    private static void Ordenar()
    {
        string q = Llano(_busca.Trim());
        _vista = q.Length == 0
        ? _mods
        : _mods.Where(m => Acierta(m, q) > 0).OrderByDescending(m => Acierta(m, q)).ToList();
    }

    /// <summary>Lo que hace el icono de un mod: abrir su ventana, o su acción principal. Sin nada de eso lleva a su guía.</summary>
    private static object[] Principal(string id) =>
        Accesos.De(id).Where(Accesos.Inicio).OrderBy(a => Accesos.Ventana(a) ? 0 : 1).FirstOrDefault();
    /// <summary>Lo que se buscó no es el mod sino algo de adentro, como un ajuste: entonces se abre su hoja.</summary>
    private static bool Adentro(object[] m) => _busca.Trim().Length > 0 && Acierta(m, Llano(_busca.Trim())) == 1;

    private static void Entrar(int i)
    {
        if (i < 0 || i >= _vista.Count)
            return;
        string id = (string)_vista[i][0];
        if (!Interruptor.Apagados
        && Ajustes.Apagado(id) == null
        && !Adentro(_vista[i])
        && Principal(id) is { } a)
            Lanzar(a);
        else
            Ir(_mods.IndexOf(_vista[i]));
    }

    // La tecla del panel lo abre y lo cierra aunque sea una letra; para buscar algo que empiece por esa letra se hace clic en el buscador.
    // Lo que se escriba con la tecla de abrir todavía abajo no cuenta.
    private static bool _enBusca, _sinSoltar;

    // Se escribe sin hacer clic en nada: cualquier letra busca, y desde la página de un mod devuelve al inicio.
    private static bool Escribir()
    {
        if (_sinSoltar)
        {
            if (!Input.GetKey(_tecla)) _sinSoltar = false;
            return false;
        }
        string t = Input.inputString;
        if (string.IsNullOrEmpty(t))
            return false;
        bool cambia = false;
        foreach (char c in t)
        {
            if (c == '\b')
            {
                if (_busca.Length > 0)
                {
                    _busca = _busca[..^1];
                    cambia = true;
                }
            }
            else if (c is '\n' or '\r')
            {
                if (_mod < 0 && _busca.Length > 0)
                {
                    Entrar(0);
                    return true;
                }
            }
            else if ((char.IsLetter(c) || c == ' ' && _busca.Length > 0) && _busca.Length < 24)
            {
                _busca += c;
                cambia = true;
            }
        }
        if (!cambia) return false;
        if (_mod >= 0) Ir(-1);
        _baja = 0;
        Ordenar();
        return true;
    }

    // ---------- cada cuadro ----------
    private static bool _abierta, _fallo, _dicho, _paso;
    private static float _entro = -1, _avisa;
    private static string _aviso;
    private static GameObject _pan;
    private static List<object[]> _mods = new(), _vista = new();
    private static int _mod = -1, _tema, _aquiMod = -1, _aquiTema;
    private static List<object[]> _filas = new();
    private static float _prox, _baja, _alto, _bajaIzq;
    /// <summary>Lo que espera una tecla: null, un acceso, o «_yo» si es la del propio panel.</summary>
    private static object[] _escoge;
    private static readonly object[] _yo = new object[0];
    private static object[] _corre;
    private static int _cuando;
    private static float _desde;

    private static void Paso()
    {
        var yo = LocalPlayer.Transform;
        if (yo == null)
        {
            if (_abierta)
                Cerrar();
            _entro = -1;
            _corre = null;
            _repasa = 0;
            _pide = 0;
            if (Interruptor.Suelto)
                Interruptor.Prender(true);
            if (_pan != null && _pan.activeSelf)
                _pan.SetActive(false);
            return;
        }
        if (!_paso)
        {
            _paso = true;
            if (Accesos.Pasar()) Guardar();
        }
#if PRUEBA
        Orden();
#endif
        float t = Time.unscaledTime;
        bool jugando = Cursor.lockState == CursorLockMode.Locked && !LocalPlayer.IsInInventory;
        if (_entro < 0)
        {
            _entro = t;
            _dentro = 0;
            _dicho = false;
        }
        if (_dentro == 0 && LocalPlayer.IsInWorld)
            _dentro = t;
        if (Interruptor.Apagados
            && _pide == 0
            && _repasa < Repasos.Length
            && _dentro > 0
            && t - _dentro > Repasos[_repasa])
            Interruptor.Apagar(_repasa++ < 2);
        if (Interruptor.Apagados && _repasa > 0 && _pide == 0)
            try
            {
                Interruptor.Mientras?.Invoke();
            }
            catch (Exception ex)
            {
                if (!_fallaSigue)
                {
                    _fallaSigue = true;
                    RLog.Warning("[Panel] while off: " + ex);
                }
            }
        if (_pide != 0 && Time.frameCount >= _cuando)
        {
            bool prende = _pide > 0;
            _pide = 0;
            try
            {
                if (prende)
                    Interruptor.Prender();
                else
                    Interruptor.Apagar(true);
            }
            catch (Exception ex)
            {
                RLog.Error("[Panel] switch: " + ex);
            }
            _repasa = Repasos.Length;
            Guardar();
            return;
        }
        if (!_dicho && t - _entro > (Interruptor.Apagados ? 6f : 25f) && jugando) Avisar(t);
        if (_corre != null)
        {
            Correr(t);
            return;
        }
        if (_escoge != null)
        {
            Escoger();
            return;
        }
        if (_abierta)
        {
            if (Ajustes.Escribiendo)
            {
                Ajustes.Teclear();
                return;
            }
            Ajustes.Guardar(false);
        }
        if (Input.GetKeyDown(_tecla)
            && !(_abierta && (_enBusca || _busca.Length > 0) && _tecla is >= KeyCode.A and <= KeyCode.Z))
        {
            if (_abierta)
                Cerrar();
            else if (jugando)
                Abrir();
        }
        else if (_abierta && Input.GetKeyDown(KeyCode.Escape))
        {
            if (_enBusca || _busca.Length > 0)
            {
                _enBusca = false;
                _busca = "";
                _baja = 0;
                Ordenar();
            }
            else
                Cerrar();
        }
        else if (jugando && !_abierta && !Interruptor.Apagados && Accesos.Pulsado() is { } a)
        {
            try
            {
                Accesos.Corre(a)?.Invoke();
            }
            catch (Exception ex)
            {
                RLog.Error($"[Panel] {Accesos.Id(a)}: {ex}");
            }
        }
        if (_abierta)
        {
            float r = Input.mouseScrollDelta.y;
            if (r != 0)
            {
                if (_sobreIzq)
                    _bajaIzq = Mathf.Clamp(_bajaIzq - r * 60, 0, Mathf.Max(0, (_mods.Count + 1) * 30 - (H - 94)));
                else
                    _baja = Mathf.Clamp(_baja - r * 70, 0, Mathf.Max(0, _alto));
            }
            if (t > _prox)
                Armar();
            if (Escribir()) return;
        }
        else if (_avisa > 0 && t > _avisa)
        {
            _avisa = 0;
            Mostrar(false);
        }
    }

    /// <summary>Las primeras tres veces dice qué hay en el panel; si hay teclas que chocan lo dice cada vez que cambien.</summary>
    private static void Avisar(float t)
    {
        _dicho = true;
        if (Interruptor.Apagados)
        {
            _aviso = T("Tus mods están apagados: aquí los prendes otra vez", "Your mods are off: turn them back on here");
            _avisa = t + 9f;
            Mostrar(true);
            return;
        }
        Accesos.MirarJuego();
        Accesos.Contar(_tecla);
        string f = Accesos.Firma;
        int n = Accesos.Choques;
        if (n > 0 && f != Accesos.Avisados)
            _aviso = n == 1
            ? T("Una tecla de tus mods choca con otra: cámbiala aquí", "One of your mod keys clashes with another: change it here")
            : (Chino
            ? $"有 {n} 个模组按键冲突：在这里更改"
            : T($"{n} teclas de tus mods chocan con otras: cámbialas aquí", $"{n} of your mod keys clash with others: change them here"));
        else if (_veces < 3)
        {
            _aviso = T("Panel de los mods: úsalos y ajústalos todos aquí", "Mod panel: use and set up all of them here");
            _veces++;
        }
        else
            return;
        Accesos.Avisados = f;
        Guardar();
        _avisa = t + 9f;
        Mostrar(true);
    }

    // Primero se suelta el clic o el número, para que el golpe no lo reciba el juego; después se cierra el panel y se abre lo pedido.
    private static void Lanzar(object[] a)
    {
        if (Accesos.Corre(a) == null || Interruptor.Apagados)
            return;
        _corre = a;
        _cuando = 0;
        _desde = Time.unscaledTime;
    }

    private static void Correr(float t)
    {
        if (_abierta)
        {
            if (Input.anyKey && t - _desde < 1f)
                return;
            Cerrar();
            _cuando = Time.frameCount + 2;
            return;
        }
        if (Time.frameCount < _cuando)
            return;
        var a = _corre;
        _corre = null;
        try
        {
            Accesos.Corre(a)();
        }
        catch (Exception ex)
        {
            RLog.Error($"[Panel] {Accesos.Id(a)}: {ex}");
        }
    }

    private static void Escoger()
    {
        if (!Input.anyKeyDown) return;
        for (int i = 8; i < 330; i++)
        {
            var k = (KeyCode)i;
            if (k is KeyCode.Mouse0 or KeyCode.Mouse1 || !Input.GetKeyDown(k))
                continue;
            var a = _escoge;
            _escoge = null;
            if (k == KeyCode.Escape)
                return;
            bool quita = k is KeyCode.Delete or KeyCode.Backspace;
            if (a == _yo)
            {
                if (quita)
                    return;
                _tecla = k;
                AppDomain.CurrentDomain.SetData(Llave, i);
            }
            else
                Accesos.Poner(a, quita ? KeyCode.None : k);
            Accesos.Contar(_tecla);
            Accesos.Avisados = Accesos.Firma;
            Guardar();
            Armar();
            return;
        }
    }

    // ---------- apagar y prender todo ----------
    /// <summary>Segundos después de entrar a un mundo en que se apagan: primero los mods tienen que recibir lo que traía la partida guardada. Se repite por lo que aparezca tarde.</summary>
    private static readonly float[] Repasos = { 3f, 8f, 20f, 45f };
    private static float _dentro;
    private static int _repasa, _pide;
    private static bool _fallaSigue;

    // Se deja pasar un cuadro para que el botón alcance a decir que está trabajando.
    private static void Cambiar(bool prende)
    {
        if (_pide != 0)
            return;
        _pide = prende ? 1 : -1;
        _cuando = Time.frameCount + 2;
        _escoge = null;
    }

    /// <summary>Arriba, el interruptor que apaga o prende todos los mods sin salir de la partida.</summary>
    private static void Llave_(Rect r)
    {
        bool off = Interruptor.Apagados;
        var e = Event.current;
        bool enc = _pide == 0 && r.Contains(e.mousePosition);
        Interruptor_(new Rect(r.x, r.y + 4, 44, 24), !off, enc);
        Di(new Rect(r.x + 54, r.y, r.width - 54, r.height), _pide != 0 ? T("Un momento…", "One moment…")
        : off ? T("Mods apagados", "Mods off")
        : T("Mods prendidos", "Mods on"), Fuerte, off ? Rojo : enc ? Color.white : Claro);
        if (enc)
            _dice = off
            ? T("Clic para prender todos los mods.", "Click to turn all mods on.")
            : T("Clic para apagar todos los mods sin salir de la partida. No se pierde nada.", "Click to turn all mods off without leaving the game. Nothing is lost.");
        if (enc && e.type == EventType.MouseDown && e.button == 0)
        {
            e.Use();
            Cambiar(off);
        }
    }

    /// <summary>Al lado, el que calla los avisos, letreros y marcas de todos los mods.</summary>
    private static void Textos_(Rect r)
    {
        bool si = EnPantalla.Alguno;
        var e = Event.current;
        bool enc = r.Contains(e.mousePosition);
        Interruptor_(new Rect(r.x, r.y + 4, 44, 24), si, enc);
        Di(new Rect(r.x + 54, r.y, r.width - 54, r.height), si ? T("Con textos", "Text on") : T("Sin textos", "Text off"), Fuerte, enc ? Color.white : Claro);
        if (!enc)
            return;
        _dice = si
            ? T("Clic para quitar de la pantalla los avisos, letreros y marcas de todos los mods. También hay uno en la hoja de cada mod.", "Click to remove every mod's notices, labels and markers from the screen. Each mod's page has its own switch too.")
            : T("Clic para volver a ver los avisos, letreros y marcas de todos los mods.", "Click to show every mod's notices, labels and markers again.");
        if (e.type == EventType.MouseDown && e.button == 0)
        {
            e.Use();
            EnPantalla.Poner(!si);
            Ajustes.Olvidar();
        }
    }

    private static string _dice;

    private static void Mostrar(bool si)
    {
        if (si && _pan == null)
        {
            Il2CppInterop.Runtime.Injection.ClassInjector.RegisterTypeInIl2Cpp<ManualVista>();
            _pan = new GameObject("ModGuide");
            UnityEngine.Object.DontDestroyOnLoad(_pan);
            _pan.hideFlags = HideFlags.HideAndDontSave;
            _pan.AddComponent<ManualVista>();
        }
        if (_pan != null && _pan.activeSelf != si)
            _pan.SetActive(si);
    }

    private static readonly Dictionary<string, string> _deMod = new();

    internal static void Abrir()
    {
        _mods = ((List<object[]>)AppDomain.CurrentDomain.GetData(Lista)).OrderBy(x => Tarjetas.Grupo((string)x[0])).ThenBy(x => Tarjetas.Puesto((string)x[0])).ThenBy(x => ((Func<string>)x[1])(), StringComparer.CurrentCultureIgnoreCase).ToList();
        if (_mods.Count == 0)
            return;
        _mod = -1;
        _baja = _bajaIzq = 0;
        _halla = "";
        Ajustes.Olvidar();
        _aquiMod = -1;
        _deMod.Clear();
        foreach (var m in _mods)
            _deMod[(string)m[0]] = Tarjetas.Nombre((string)m[0]) ?? ((Func<string>)m[1])();
        for (int i = 0; i < _mods.Count; i++)
            if (_mods[i][4] is Func<int> f)
            {
                int q = -1;
                try
                {
                    q = f();
                }
                catch { }
                if (q >= 0)
                {
                    _aquiMod = i;
                    _aquiTema = q;
                    break;
                }
            }
        _busca = "";
        Ordenar();
        Accesos.MirarJuego();
        Accesos.Contar(_tecla);
        _abierta = true;
        _enBusca = false;
        _sinSoltar = true;
        _escoge = null;
        _avisa = 0;
        Armar();
        Soltar(true);
        Mostrar(true);
        AppDomain.CurrentDomain.SetData(Ajustes.Abierto, true);
    }

    internal static void Cerrar()
    {
        Ajustes.Guardar(true);
        Ajustes.Olvidar();
        AppDomain.CurrentDomain.SetData(Ajustes.Abierto, false);
        _abierta = false;
        _escoge = null;
        Mostrar(false);
        Soltar(false);
    }

    /// <summary>El tema -1 es la hoja de usar y ajustar, la primera de cada mod.</summary>
    private static void Ir(int mod, int tema = -1)
    {
        if (mod >= 0 && _mod != mod)
            _halla = Llano(_busca.Trim());
        if (mod >= 0)
            _busca = "";
        else
        {
            _halla = "";
            Ordenar();
        }
        _mod = mod;
        _tema = tema;
        _baja = 0;
        _escoge = null;
        Armar();
        if (mod >= 0 && _tema < 0 && _halla.Length > 0)
            _baja = Ajustes.Donde((string)_mods[mod][0], _halla, AnchoHoja);
    }

    private static string _halla = "";
    private const float AnchoHoja = W - 36 - Izq - 12;
    private static string[] Temas() => ((Func<string[]>)_mods[_mod][2])();

    private static void Armar()
    {
        _prox = Time.unscaledTime + .5f;
        if (_mod < 0)
        {
            _filas = new();
            return;
        }
        try
        {
            string yo = (string)_mods[_mod][0];
            if (_tema < 0)
            {
                if (Ajustes.Hay(yo))
                {
                    _tema = -1;
                    _filas = new();
                    Ajustes.Armar(yo);
                    return;
                }
                _tema = 0;
            }
            _tema = Mathf.Clamp(_tema, 0, Temas().Length - 1);
            _filas = ((Func<int, List<object[]>>)_mods[_mod][3])(_tema);
        }
        catch (Exception ex)
        {
            _filas = new();
            if (!_fallo)
            {
                _fallo = true;
                RLog.Error($"[Guide] {_mods[_mod][0]}: {ex}");
            }
        }
    }

    // ---------- dibujo ----------
    private static bool _sobreIzq;
    private static GUIStyle _parrafo;
    private static readonly Dictionary<int, Texture> _ic = new();
    private static readonly Dictionary<int, string> _nom = new();

    private static Texture Icon(int id)
    {
        if (_ic.TryGetValue(id, out var t) && t != null)
            return t;
        try
        {
            t = SonsSdk.ItemTools.GetIcon(id).Item1;
        }
        catch
        {
            t = null;
        }
        return _ic[id] = t;
    }

    internal static string Nom(int id)
    {
        if (_nom.TryGetValue(id, out var n))
            return n;
        try
        {
            var d = Sons.Items.Core.ItemDatabaseManager.ItemById(id);
            try
            {
                n = d.UiData?.GetTitleLocalized();
            }
            catch { }
            n = n?.Replace("\u200b", "").Trim();
            if (string.IsNullOrEmpty(n) || n.Contains("LOC_"))
                n = d._uiData?._title;
            if (string.IsNullOrEmpty(n))
                n = d._name;
        }
        catch
        {
            n = "?";
        }
        return _nom[id] = n;
    }

    private static void Capa(Rect r, string s)
    {
        Redonda(r, new Color(.84f, .87f, .97f));
        Di(r, s, Centro, new Color(.07f, .08f, .18f));
    }

    internal static void Dibujar()
    {
        Estilos();
        _parrafo ??= new GUIStyle(Parrafo) { fontSize = 14 };
        Escala(out float an, out float al);
        try
        {
            if (!_abierta)
            {
                if (_avisa <= 0
                || _aviso == null
                || Cursor.lockState != CursorLockMode.Locked
                || Event.current.type != EventType.Repaint)
                    return;
                float w = Texto.CalcSize(new GUIContent(_aviso)).x + 78, x = (an - w) / 2;
                Redonda(new Rect(x, al * .80f, w, 42), new Color(.045f, .052f, .098f, .88f), true);
                Raya(new Rect(x + 14, al * .80f + 40, w - 28, 2));
                Capa(new Rect(x + 14, al * .80f + 8, 38, 26), Tecla(_tecla));
                Di(new Rect(x + 62, al * .80f, w, 42), _aviso, Texto, Color.white);
                return;
            }
            float h = _mod < 0 ? Mathf.Min(H, 110 + Filas() * 142) : H;
            var r = new Rect((an - W) / 2, (al - h) / 2, W, h);
            var e = Event.current;
            Redonda(r, new Color(Fondo.r, Fondo.g, Fondo.b, 1), true);
            Raya(new Rect(r.x + 12, r.y, W - 24, 3));
            Di(new Rect(r.x + 24, r.y + 14, 160, 34), T("Mis mods", "My mods"), Titulo, Color.white);
            _dice = null;
            var bu = new Rect(r.x + 180, r.y + 15, 222, 32);
            Redonda(bu, new Color(.110f, .125f, .205f));
            Icono(new Rect(bu.x + 9, bu.y + 7, 18, 18), Iconos.De("_lupa"), Oro);
            bool pinta = _enBusca || _busca.Length > 0;
            if (e.type == EventType.MouseDown && e.button == 0)
                _enBusca = bu.Contains(e.mousePosition);
            Di(new Rect(bu.x + 36, bu.y, 156, 32), pinta
            ? _busca + (Time.unscaledTime % 1f < .5f ? "|" : "")
            : T("Buscar un mod o ajuste", "Search mods, settings"), Texto, pinta ? Color.white : Tenue);
            if (pinta && Boton(new Rect(bu.xMax - 30, bu.y + 4, 24, 24), "×", true))
            {
                _enBusca = false;
                _busca = "";
                _baja = 0;
                Ordenar();
            }
            Llave_(new Rect(r.xMax - 610, r.y + 15, 176, 32));
            Textos_(new Rect(r.x + 416, r.y + 15, 150, 32));
            if (Boton(new Rect(r.xMax - 398, r.y + 15, 210, 32), _escoge == _yo
                ? T("Pulsa una tecla…", "Press a key…")
                : (Chino
                ? $"面板按键：{Tecla(_tecla)}"
                : T($"Tecla del panel: {Tecla(_tecla)}", $"Panel key: {Tecla(_tecla)}")), true, _escoge == _yo))
                _escoge = _escoge == _yo ? null : _yo;
            if (Boton(new Rect(r.xMax - 176, r.y + 15, 156, 32), _tecla == KeyCode.Escape
            ? T("Cerrar  (Esc)", "Close  (Esc)")
            : (Chino
            ? $"关闭（{Tecla(_tecla)} 或 Esc）"
            : T($"Cerrar  ({Tecla(_tecla)} o Esc)", $"Close  ({Tecla(_tecla)} or Esc)")), true))
            {
                Cerrar();
                return;
            }
            if (_mod < 0)
            {
                _sobreIzq = false;
                Portada(new Rect(r.x + 20, r.y + 64, W - 40, h - 80));
                return;
            }
            var z = new Rect(r.x + 16, r.y + 62, Izq - 16, H - 82);
            _sobreIzq = z.Contains(e.mousePosition);
            Redonda(z, Tarjeta, true);
            GUI.BeginGroup(new Rect(z.x, z.y + 6, z.width, z.height - 12));
            for (int i = -1; i < _mods.Count; i++)
            {
                var b = new Rect(6, (i + 1) * 30 - _bajaIzq, z.width - 12, 28);
                bool es = i == _mod, enc = b.Contains(e.mousePosition);
                string id = i < 0 ? "_casa" : (string)_mods[i][0];
                var tono = i < 0 ? Oro : Tarjetas.Tono(id);
                if (es)
                    Redonda(b, new Color(tono.r * .45f, tono.g * .45f, tono.b * .52f));
                else if (enc)
                    Redonda(b, Viva);
                Icono(new Rect(b.x + 8, b.y + 5, 18, 18), Iconos.De(id), es ? Color.white : tono);
                Di(new Rect(b.x + 34, b.y, b.width - 38, b.height), i < 0 ? T("Inicio", "Home") : _deMod[id], i < 0 ? Fuerte : Texto, es || i < 0 ? Color.white : Claro);
                if (enc && e.type == EventType.MouseDown && e.button == 0 && !es)
                {
                    e.Use();
                    Ir(i);
                }
            }
            GUI.EndGroup();
            if (_mod < 0) return;      // se hizo clic en «Inicio»: ya no hay mod que dibujar
            float x0 = r.x + Izq + 16, an0 = r.xMax - 20 - x0, px = x0, py = r.y + 62;
            string yo = (string)_mods[_mod][0];
            Tarjetas.Foto(new Rect(x0, py, an0, 74), yo, false, Interruptor.Apagados);
            var suyo = Tarjetas.Tono(yo);
            Redonda(new Rect(x0 + 18, py + 17, 40, 40), suyo);
            Icono(new Rect(x0 + 25, py + 24, 26, 26), Iconos.De(yo), Color.white);
            string fr = Tarjetas.Frase(yo);
            DiS(new Rect(x0 + 72, py + (fr == "" ? 20 : 11), 420, 32), _deMod[yo], Titulo, Color.white);
            DiS(new Rect(x0 + 72, py + 42, 420, 20), fr, Texto, Claro);
            Ajustes.Aviso(yo, new Rect(x0 + an0 - 418, py + 19, 400, 36), Interruptor.Apagados, () => Cambiar(true));
            py += 86;
            var tm = Temas();
            for (int i = Ajustes.Hay(yo) ? -1 : 0; i < tm.Length; i++)
            {
                string nt = i < 0 ? Ajustes.Hoja(yo) : tm[i];
                float w = Centro.CalcSize(new GUIContent(nt)).x + (i < 0 ? 50 : 26);
                if (px + w > x0 + an0)
                {
                    px = x0;
                    py += 36;
                }
                var rt = new Rect(px, py, w, 30);
                bool toca = Boton(rt, i < 0 ? "" : nt, true, i == _tema);
                if (i < 0)
                {
                    Icono(new Rect(px + 10, py + 6, 18, 18), Iconos.De("_ajustes"), Color.white);
                    Di(new Rect(px + 34, py, w, 30), nt, Fuerte, Color.white);
                }
                if (toca)
                {
                    Ir(_mod, i);
                    return;
                }
                px += w + 8;
                if (i < 0)
                {
                    Caja(new Rect(px, py + 5, 1, 20), new Color(1, 1, 1, .14f));
                    px += 9;
                }
            }
            py += 42;
            var v = new Rect(x0, py, an0, r.yMax - 20 - py);
            if (e.type == EventType.MouseDown && !v.Contains(e.mousePosition))
            {
                if (Ajustes.Escribiendo)
                    Ajustes.Soltar_();
                return;
            }
            GUI.BeginGroup(v);
            float y = -_baja, wt = 0;
            if (_tema < 0)
            {
                y = Ajustes.Dibujar(yo, y, AnchoHoja, v.height, _halla, Acceso, BotonTecla, (n, f) => Lanzar(new object[] { yo, "accion", (Func<string>)(() => n), f, null, null, 0, 0, false, false }), Interruptor.Apagados);
                Barra_(v, y);
                return;
            }
            foreach (var f in _filas)
                if (f[3] is string k)
                    wt = Mathf.Max(wt, Centro.CalcSize(new GUIContent(k)).x + 18);
            if (wt > 0)
                wt = Mathf.Max(40, wt);
            if (_filas.Any(f => (int)f[2] != 0))
                wt = Mathf.Max(wt, 46);
            if (_filas.Any(f => (int)f[4] >= 0))
                wt = Mathf.Max(wt, 30);
            foreach (var f in _filas) y += Fila(f, y, an0 - 12, wt, v.height) + 6;
            Barra_(v, y);
        }
        catch (Exception ex)
        {
            if (!_fallo)
            {
                _fallo = true;
                RLog.Error("[Guide] " + ex);
            }
        }
        finally
        {
            GUI.matrix = Matrix4x4.identity;
        }
    }

    /// <summary>Cierra la vista que se desliza y dibuja su barra.</summary>
    private static void Barra_(Rect v, float y)
    {
        _alto = y + _baja - v.height;
        GUI.EndGroup();
        if (_alto <= 0)
        {
            _baja = 0;
            return;
        }
        _baja = Mathf.Min(_baja, _alto);
        float g = v.height / (v.height + _alto);
        Caja(new Rect(v.xMax - 5, v.y, 5, v.height), new Color(1, 1, 1, .06f));
        Caja(new Rect(v.xMax - 5, v.y + _baja / (v.height + _alto) * v.height, 5, g * v.height), Oro);
    }

    private static GUIStyle _f, _corta;
    private static GUIStyle Fuerte =>
    _f ??= new GUIStyle(Texto) { fontStyle = FontStyle.Bold };
    private static GUIStyle Corta =>
    _corta ??= new GUIStyle(Menor) { clipping = TextClipping.Clip, wordWrap = false };

    /// <summary>El botón de la tecla de un acceso: la muestra, y con un clic queda esperando otra.</summary>
    private static void BotonTecla(object[] a, Rect r)
    {
        var k = Accesos.Tecla(a);
        bool es = _escoge == a;
        if (Boton(r, es ? T("Pulsa…", "Press…") : k == KeyCode.None ? T("+ tecla", "+ key") : Tecla(k), true, es))
            _escoge = es ? null : a;
        if (!es && Accesos.Choque(a) != null)
        {
            Caja(new Rect(r.x, r.y, r.width, 2), Rojo);
            Caja(new Rect(r.x, r.yMax - 2, r.width, 2), Rojo);
            Caja(new Rect(r.x, r.y, 2, r.height), Rojo);
            Caja(new Rect(r.xMax - 2, r.y, 2, r.height), Rojo);
        }
    }

    private static GUIStyle _bajo;
    private static GUIStyle Bajo =>
    _bajo ??= new GUIStyle(Centro) { wordWrap = true, fontSize = 14 };
    private static GUIStyle _ge, _gn, _gf;
    private const float Rotulo = 150, Hueco = 10, Ancha = 520;
    private const int PorFila = 5;

    /// <summary>Cuántas filas de tarjetas hay. Con pocos mods el panel se encoge.</summary>
    private static int Filas()
    {
        int f = 0;
        for (int g = 0; g < Tarjetas.Cuantos; g++)
        {
            int n = 0;
            foreach (var m in _mods)
                if (Tarjetas.Grupo((string)m[0]) == g)
                    n++;
            f += (n + PorFila - 1) / PorFila;
        }
        return f;
    }

    /// <summary>La primera página: una fila por grupo y una tarjeta con foto por mod, siempre en el mismo puesto. Clic lo usa; el engranaje abre sus ajustes y su guía.</summary>
    private static void Portada(Rect r)
    {
        _ge ??= new GUIStyle(Nombre) { fontSize = 17, wordWrap = true, alignment = TextAnchor.LowerLeft };
        _gn ??= new GUIStyle(Nombre) { fontSize = 18, clipping = TextClipping.Clip };
        _gf ??= new GUIStyle(Menor) { fontSize = 13, clipping = TextClipping.Clip };
        bool off = Interruptor.Apagados, pide = _escoge != null, busca = _busca.Trim().Length > 0;
        var e = Event.current;
        int filas = Filas();
        float cabe = r.height - 34, alto = Mathf.Clamp((cabe - (filas - 1) * Hueco) / Mathf.Max(1, filas), 100, 132), fy = -_baja;
        string dice = null;
        var tono = Claro;
        var v = new Rect(r.x, r.y, r.width, cabe);
        bool dentro = v.Contains(e.mousePosition);
        GUI.BeginGroup(v);
        for (int g = 0; g < Tarjetas.Cuantos; g++)
        {
            var todos = _mods.Where(m => Tarjetas.Grupo((string)m[0]) == g).ToList();
            if (todos.Count == 0)
                continue;
            var l = busca ? todos.Where(_vista.Contains).ToList() : todos;
            if (l.Count == 0)
                continue;
            int col = Mathf.Min(PorFila, todos.Count), hay = (l.Count + col - 1) / col;
            float w = Mathf.Min(Ancha, (r.width - Rotulo - Hueco * (col - 1)) / col), todo = hay * alto + (hay - 1) * Hueco;
            var c = Tarjetas.Tono(g);
            if (fy + todo > 0 && fy < cabe)
            {
                Caja(new Rect(0, fy, 4, todo), off ? c * .5f : c);
                Di(new Rect(16, fy, Rotulo - 26, alto / 2 + 8), Tarjetas.Titulo(g), _ge, Color.white);
                Di(new Rect(16, fy + alto / 2 + 10, Rotulo - 26, 18), Idioma.Chino ? $"{l.Count} 个模组" : l.Count == 1 ? "1 mod" : $"{l.Count} mods", _gf, Tenue);
            }
            for (int i = 0; i < l.Count; i++)
            {
                var b = new Rect(Rotulo + i % col * (w + Hueco), fy + i / col * (alto + Hueco), w, alto);
                if (b.yMax < 0 || b.y > cabe)
                    continue;
                string id = (string)l[i][0];
                var a = Principal(id);
                object[] mal = null;
                foreach (var o in Accesos.De(id))
                    if (Accesos.Choque(o) != null)
                    {
                        mal = o;
                        break;
                    }
                bool enc = dentro && b.Contains(e.mousePosition), espera = a != null && _escoge == a;
                Tarjetas.Foto(b, id, enc || busca && _vista.Count > 0 && l[i] == _vista[0], off);
                Redonda(new Rect(b.x + 14, b.y + 10, 28, 28), off ? c * .5f : c);
                Icono(new Rect(b.x + 18, b.y + 14, 20, 20), Iconos.De(id), Color.white);
                DiS(new Rect(b.x + 16, b.yMax - 55, w - 24, 26), _deMod[id], _gn, Color.white);
                DiS(new Rect(b.x + 16, b.yMax - 30, w - 24, 20), Tarjetas.Frase(id), _gf, Claro);
                var gu = new Rect(b.xMax - 38, b.y + 9, 29, 29);
                bool enGu = enc && gu.Contains(e.mousePosition);
                Redonda(gu, enGu ? new Color(.27f, .30f, .54f) : new Color(.04f, .05f, .10f, .78f));
                Icono(new Rect(gu.x + 5, gu.y + 5, 19, 19), Iconos.De("_ajustes"), Color.white);
                if (mal != null && mal != a)
                    Caja(new Rect(gu.x + 4, gu.yMax + 1, gu.width - 8, 2), Rojo);
                bool enTe = false;
                if (a != null)
                {
                    var k = Accesos.Tecla(a);
                    string s = espera ? T("Pulsa…", "Press…")
                    : k != KeyCode.None ? Tecla(k)
                    : enc ? T("+ tecla", "+ key")
                    : null;
                    if (s != null)
                    {
                        float tw = Mathf.Max(29, Centro.CalcSize(new GUIContent(s)).x + 16);
                        var te = new Rect(gu.x - 7 - tw, b.y + 9, tw, 29);
                        enTe = enc && te.Contains(e.mousePosition);
                        if (espera)
                            Brillo(te);
                        else if (k != KeyCode.None)
                            Redonda(te, enTe ? Color.white : new Color(.90f, .92f, .98f));
                        else
                            Redonda(te, enTe ? new Color(.27f, .30f, .54f) : new Color(.04f, .05f, .10f, .78f));
                        Di(te, s, Centro, k != KeyCode.None && !espera ? new Color(.06f, .08f, .18f) : Color.white);
                        if (!espera && Accesos.Choque(a) != null)
                            Tarjetas.Aro(new Rect(te.x - 2, te.y - 2, te.width + 4, te.height + 4), Rojo);
                    }
                }
                if (!enc) continue;
                if (!pide)
                {
                    if (enTe)
                        dice = T("Clic para cambiar esta tecla.", "Click to change this key.");
                    else if (enGu)
                        dice = (Chino
                        ? $"{_deMod[id]}：设置、按键和指南"
                        : T($"{_deMod[id]}: ajustes, teclas y guía", $"{_deMod[id]}: settings, keys and guide"));
                    else if (off)
                        dice = (Chino
                        ? $"{_deMod[id]} 已关闭：点击阅读指南"
                        : T($"{_deMod[id]} está apagado: clic para leer su guía", $"{_deMod[id]} is off: click to read its guide"));
                    else if (Adentro(l[i]))
                        dice = (Chino
                        ? $"在 {_deMod[id]} 中查看“{_busca.Trim()}”"
                        : T($"Ver «{_busca.Trim()}» en {_deMod[id]}", $"See “{_busca.Trim()}” in {_deMod[id]}"));
                    else if (mal != null)
                    {
                        dice = $"{_deMod[id]}, «{Accesos.Nombre(mal)}» ({Tecla(Accesos.Tecla(mal))}): {Accesos.Choque(mal)}";
                        tono = Rojo;
                    }
                    else
                        dice = a == null
                        ? (Chino
                        ? $"{_deMod[id]}：点击使用并更改设置"
                        : T($"{_deMod[id]}: clic para usarlo y ajustarlo", $"{_deMod[id]}: click to use it and change its settings"))
                        : $"{_deMod[id]}: {Accesos.Nombre(a)}" + (Accesos.De(id).Count(Accesos.Inicio) is var nn && nn > 1
                        ? (Chino
                        ? $"  ·  齿轮中还有 {nn - 1} 个"
                        : T($"  ·  {nn - 1} más en el engranaje", $"  ·  {nn - 1} more under the gear"))
                        : "");
                }
                if (e.type != EventType.MouseDown || e.button != 0)
                    continue;
                e.Use();
                if (enTe)
                {
                    _escoge = espera ? null : a;
                    continue;
                }
                _escoge = null;
                GUI.EndGroup();
                if (enGu)
                    Ir(_mods.IndexOf(l[i]));
                else
                    Entrar(_vista.IndexOf(l[i]));
                return;
            }
            fy += todo + Hueco;
        }
        if (_vista.Count == 0)
            Di(new Rect(0, 60, r.width, 40), (Chino
            ? $"没有模组匹配“{_busca}”"
            : T($"Ningún mod tiene «{_busca}»", $"No mod matches “{_busca}”")), Centro, Tenue);
        GUI.EndGroup();
        _alto = fy + _baja - Hueco - cabe;
        if (_alto > 1)
        {
            _baja = Mathf.Min(_baja, _alto);
            float t = cabe + _alto;
            Caja(new Rect(r.xMax + 6, r.y, 4, cabe), new Color(1, 1, 1, .06f));
            Caja(new Rect(r.xMax + 6, r.y + _baja / t * cabe, 4, cabe / t * cabe), Oro);
        }
        else
            _baja = 0;
        int ch = Accesos.Choques;
        if (_dice != null)
            dice = _dice;
        else if (pide)
        {
            dice = T("Pulsa la tecla nueva. Supr la quita y Esc la deja igual.", "Press the new key. Delete removes it and Esc leaves it as it was.");
            tono = Oro;
        }
        else if (dice == null && off)
        {
            dice = T("Tus mods están apagados. Lo que construiste y lo que llevas sigue guardado.", "Your mods are off. What you built and carry is still saved.");
            tono = Rojo;
        }
        else if (dice == null && ch > 0)
        {
            dice = T("Las teclas con borde rojo chocan con otra cosa: haz clic en ellas para cambiarlas.", "Keys with a red border clash with something else: click them to change them.");
            tono = Rojo;
        }
        bool mira = _aquiMod >= 0 && !busca;
        float pie = r.yMax - 26;
        Di(new Rect(r.x, pie, r.width - (mira ? 400 : 0), 26), dice ?? T("Clic en una tarjeta para usar el mod. El engranaje abre sus ajustes y su guía.", "Click a card to use the mod. The gear opens its settings and guide."), Texto, dice == null ? Tenue : tono);
        if (mira
            && Boton(new Rect(r.xMax - 390, pie, 390, 26), (Chino
            ? $"你正看着“{_deMod[(string)_mods[_aquiMod][0]]}”的物品：查看它是什么"
            : T($"Estás mirando algo de «{_deMod[(string)_mods[_aquiMod][0]]}»: ver qué es", $"You are looking at something from “{_deMod[(string)_mods[_aquiMod][0]]}”: see what it is")), true))
            Ir(_aquiMod, _aquiTema);
    }

    /// <summary>El acceso dentro de la página de su mod.</summary>
    private static void Acceso(object[] a, Rect r)
    {
        Redonda(r, Tarjeta);
        bool aqui = Accesos.Aqui(a), es = _escoge == a;
        float x = r.x + 12;
        if (!aqui)
        {
            if (Boton(new Rect(r.x + 7, r.y + 6, 74, 28), T("Usar", "Use"), !Interruptor.Apagados))
                Lanzar(a);
            x = r.x + 92;
        }
        string c = Accesos.Choque(a), n = Accesos.Nombre(a);
        Di(new Rect(x, r.y, 380, r.height), n, Fuerte, Color.white);
        float nw = Fuerte.CalcSize(new GUIContent(n)).x + 18;
        Di(new Rect(x + nw, r.y, r.xMax - 110 - x - nw, r.height), es
            ? T("Pulsa la tecla. Supr la quita y Esc lo deja igual.", "Press the key. Delete removes it and Esc leaves it.")
            : c ?? (aqui
            ? T("solo cuando miras algo del mod", "only while looking at something from the mod")
            : ""), Corta, es ? Oro : c != null ? Rojo : Tenue);
        BotonTecla(a, new Rect(r.xMax - 97, r.y + 6, 90, 28));
    }

    /// <summary>Un renglón. Devuelve lo que ocupa; si queda fuera de la vista no se dibuja.</summary>
    private static float Fila(object[] f, float y, float w, float wt, float verAlto)
    {
        string ti = (string)f[0], tx = (string)f[1];
        int ic = (int)f[2], he = (int)f[4];
        var pide = f[5] as int[];
        var da = f[6] as int[];
        float x = 12 + (wt > 0 ? wt + 12 : 0), wx = w - x - 14;
        float at = string.IsNullOrEmpty(tx) ? 0 : _parrafo.CalcHeight(new GUIContent(tx), wx), ac = 0;
        bool cosas = pide is { Length: > 0 } || da is { Length: > 0 };
        if (cosas)
            ac = Cosas(pide, da, x, 0, wx, false);
        float alto = Mathf.Max(ic != 0 ? 58 : 40, 9 + 21 + at + (cosas ? ac + 5 : 0) + 9);
        if (y + alto < 0 || y > verAlto)
            return alto;
        Redonda(new Rect(0, y, w, alto), Tarjeta);
        if (f[3] is string k)
            Capa(new Rect(12, y + 8, wt, 26), k);
        else if (ic != 0)
        {
            Redonda(new Rect(12, y + 7, 44, 44), Viva);
            Icono(new Rect(15, y + 10, 38, 38), Icon(ic), Color.white);
        }
        else if (he >= 0)
        {
            Caja(new Rect(16, y + 9, 20, 20), he == 1 ? Verde : new Color(1, 1, 1, .10f));
            if (he == 1)
                Di(new Rect(16, y + 9, 20, 20), "✓", Centro, new Color(.08f, .12f, .05f));
        }
        Di(new Rect(x, y + 8, wx, 21), ti, Nombre_, he == 1 ? Verde : Color.white);
        if (at > 0)
            Di(new Rect(x, y + 31, wx, at + 2), tx, _parrafo, Claro);
        if (cosas)
            Cosas(pide, da, x, y + 31 + at + 5, wx, true);
        return alto;
    }

    private static GUIStyle _n;
    private static GUIStyle Nombre_ => _n ??= new GUIStyle(Nombre) { fontSize = 16 };

    private static float Cosas(int[] pide, int[] da, float x0, float y, float w, bool pinta)
    {
        float x = x0, y0 = y;
        void Una(int id, int n)
        {
            string s = n > 1 ? $"{Nom(id)} ×{n}" : Nom(id);
            float a = 30 + Texto.CalcSize(new GUIContent(s)).x + 16;
            if (x + a > x0 + w && x > x0)
            {
                x = x0;
                y += 30;
            }
            if (pinta)
            {
                Icono(new Rect(x, y + 1, 26, 26), Icon(id), Color.white);
                Di(new Rect(x + 30, y, a, 28), s, Texto, Tenue);
            }
            x += a;
        }
        if (pide != null)
            for (int i = 0; i + 1 < pide.Length; i += 2)
                Una(pide[i], pide[i + 1]);
        if (da is { Length: > 0 })
        {
            if (pide is { Length: > 0 })
            {
                if (pinta)
                    Di(new Rect(x, y, 22, 28), "→", Centro, Oro);
                x += 32;
            }
            for (int i = 0; i + 1 < da.Length; i += 2)
                Una(da[i], da[i + 1]);
        }
        return y - y0 + 28;
    }
#if PRUEBA
    private static float _proxOrden;

    private static void Orden()
    {
        if (Time.unscaledTime < _proxOrden)
            return;
        _proxOrden = Time.unscaledTime + .1f;
        string o = Path.Combine(Application.dataPath, "..", "UserData", "Panel_Orden.txt");
        if (!File.Exists(o))
            return;
        string s;
        try
        {
            s = File.ReadAllText(o).Trim();
            File.Delete(o);
        }
        catch
        {
            return;
        }
        foreach (var l in s.Split('\n'))
        {
            var a = l.Trim().Split(' ');
            void Di_(string x) => RLog.Msg("[Panel] " + x);
            try
            {
                switch (a[0])
                {
                    case "ver":
                        Di_(Ver(a[1], a.Length > 2 ? int.Parse(a[2]) : 0));
                        break;
                    case "cierra":
                        Cerrar();
                        break;
                    case "textos":
                        EnPantalla.Poner(a[1] == "si");
                        Di_("textos " + EnPantalla.Alguno);
                        break;
                    case "apaga":
                        Cambiar(false);
                        break;
                    case "titulo":
                        if (Environment.CommandLine.Contains("--savegame"))
                            HarmonyLib.AccessTools.Method("Sons.Gui.PauseMenu:QuitToTitleSkipConfirm").Invoke(null, null);
                        break;
                    case "guarda":
                        Di_("guardado " + HarmonyLib.AccessTools.Method("NebulaMenu.SaveMgr:SaveNow").Invoke(null, new object[] { false }));
                        break;
                    case "prende":
                        Cambiar(true);
                        break;
                    case "engancha":
                        File.WriteAllLines(a[1], Interruptor.Ver());
                        Di_("listado");
                        break;
                    case "foto":
                        ScreenCapture.CaptureScreenshot(a[1]);
                        break;
                    case "revisa":
                        foreach (var x in Revisar())
                            Di_(x);
                        break;
                    case "teclas":
                        foreach (var x in Teclas())
                            Di_(x);
                        break;
                    case "usa":
                        Usa(a[1]);
                        Di_("uso " + a[1]);
                        break;
                    case "pon":
                        Pon(a[1], Enum.Parse<KeyCode>(a[2]));
                        break;
                    case "baja":
                        _baja = Mathf.Clamp(float.Parse(a[1]), 0, Mathf.Max(0, _alto));
                        break;
                    case "avisa":
                        _veces = 0;
                        _dicho = false;
                        _entro = Time.unscaledTime - 26;
                        break;
                    case "idioma":
                        Idioma.Forzar(a[1]);
                        break;
                    case "busca":
                        _busca = a.Length > 1 ? a[1] : "";
                        _baja = 0;
                        Ordenar();
                        Di_($"busca «{_busca}»: {string.Join(", ", _vista.Select(m => _deMod[(string)m[0]]))}");
                        break;
                    case "ajusta":
                        Di_(Ajustes.Probar(a[1], a[2], string.Join(' ', a.Skip(3))));
                        break;
                    case "lista":
                        foreach (var x in (List<object[]>)AppDomain.CurrentDomain.GetData(Lista))
                            foreach (var q in Ajustes.Contar((string)x[0]))
                                Di_(q);
                        break;
                    case "boton":
                        Di_(Ajustes.Oprimir(a[1], int.Parse(a[2]), (n, f) => Lanzar(new object[] { a[1], "accion", (Func<string>)(() => n), f, null, null, 0, 0, false, false })));
                        break;
                    case "ir":
                        Ir(a[1] == "inicio" ? -1 : _mods.FindIndex(x => (string)x[0] == a[1]));
                        break;
                    case "estado":
                        Di_($"abierto {_abierta} cursor {Cursor.lockState} inventario {LocalPlayer.IsInInventory} avisa {_avisa > 0}");
                        break;
                }
            }
            catch (Exception ex)
            {
                Di_("fallo " + ex);
            }
        }
    }

    /// <summary>Para las pruebas: abre un mod y un tema, y cuenta lo que hay.</summary>
    internal static string Ver(string id, int tema)
    {
        Abrir();
        if (id == "inicio")
            return $"inicio: {_vista.Count} mods, {Accesos.Choques} choques";
        int i = _mods.FindIndex(x => (string)x[0] == id);
        if (i < 0)
            return "no está " + id;
        _mod = i;
        _tema = tema;
        _baja = 0;
        Armar();
        return $"{id} tema {_tema}/{Temas().Length}: {_filas.Count} renglones, {Ajustes.De(id).Count} ajustes";
    }

    internal static void Usa(string id)
    {
        var a = Accesos.Todos.Find(x => Accesos.Id(x) == id);
        if (a != null)
        {
            if (!_abierta)
                Abrir();
            Lanzar(a);
        }
    }

    internal static void Pon(string id, KeyCode k)
    {
        var a = Accesos.Todos.Find(x => Accesos.Id(x) == id);
        if (a == null)
            return;
        Accesos.Poner(a, k);
        Accesos.MirarJuego();
        Accesos.Contar(_tecla);
        Guardar();
    }

    internal static List<string> Teclas()
    {
        Accesos.MirarJuego();
        Accesos.Contar(_tecla);
        return Accesos.Todos.Select(a => $"{Accesos.Id(a)} «{Accesos.Nombre(a)}» {Accesos.Tecla(a)}{(Accesos.Aqui(a) ? " (mirando)" : "")} {Accesos.Choque(a)}").Append("panel " + _tecla + " juego: " + (Accesos.DelJuego(_tecla) ?? "libre")).ToList();
    }

    internal static List<string> Revisar()
    {
        var o = new List<string>();
        foreach (var m in (List<object[]>)AppDomain.CurrentDomain.GetData(Lista))
        {
            try
            {
                var t = ((Func<string[]>)m[2])();
                int n = 0, mal = 0;
                for (int i = 0; i < t.Length; i++)
                {
                    var l = ((Func<int, List<object[]>>)m[3])(i);
                    n += l.Count;
                    if (l.Count == 0)
                        mal++;
                    foreach (var f in l)
                    {
                        if (string.IsNullOrWhiteSpace((string)f[0]))
                            mal++;
                        foreach (var a in new[] { f[5] as int[], f[6] as int[], (int)f[2] != 0 ? new[] { (int)f[2], 1 } : null })
                            if (a != null)
                                for (int q = 0; q < a.Length; q += 2)
                                    if (Nom(a[q]) == "?" || Icon(a[q]) == null)
                                    {
                                        mal++;
                                        o.Add($"  {m[0]} tema {i} «{f[0]}»: objeto {a[q]} sin nombre o dibujo");
                                    }
                    }
                }
                o.Add($"{m[0]} «{((Func<string>)m[1])()}»: {t.Length} temas, {n} renglones, MAL {mal}");
            }
            catch (Exception ex)
            {
                o.Add($"{m[0]}: FALLA {ex}");
            }
        }
        return o;
    }
#endif
}
public class ManualVista : MonoBehaviour
{
    public ManualVista(IntPtr p) : base(p) { }

    private void OnGUI()
    {
        GUI.depth = -500;
        Manual.Dibujar();
    }
} // encima de los letreros de otros mods. Necesita useGUILayout: sin él Unity no mira «depth» y queda arriba lo último que se prendió
