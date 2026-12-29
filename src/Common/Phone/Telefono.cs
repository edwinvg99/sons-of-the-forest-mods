// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// El menú de apps del GPS del juego. Cada mod entrega la suya y las dibuja uno solo, el de la copia más nueva, igual que el panel de F4: así ningún mod necesita a otro.
// Entre mods solo se pasan tipos de .NET y de Unity (AppDomain). El mapa del juego sigue debajo, sin tocarlo: es una app más.
using System;
using System.Collections.Generic;
using System.Linq;
using Il2CppInterop.Runtime.Injection;
using RedLoader;
using Sons.Gameplay.GPS;
using TheForest.Utils;
using UnityEngine;
using UnityEngine.UI;
using static Comun.Idioma;
using static Comun.Lienzo;
namespace Comun;

public class TelefonoVista : MonoBehaviour
{
    public TelefonoVista(IntPtr p) : base(p) { }

    private void OnGUI()
    {
        Telefono.EnVista();
    }

    private void OnDisable() =>
    Telefono.Apagado();
}
internal static partial class Telefono
{
    private const string Lista = "edwingg.telefono", Dueno = "edwingg.telefono.dueno", Edad_ = "edwingg.telefono.edad";
    /// <summary>Súbela cuando el menú gane algo: lo dibuja siempre el mod que traiga el más nuevo.</summary>
#if PRUEBA
    private const int Edad = 99;
#else
    private const int Edad = 1;
#endif
    private const int CId = 0, COrden = 1, CNombre = 2, CIcono = 3, CDibuja = 4, COtra = 5, CDice = 6, CHay = 7, CRueda = 8, CMedio = 9, CIzq = 10, CDer = 11, CPie = 12, CDato = 13;
    internal const int An = 540;
    private static int _al = 900;

    /// <summary>Una app. «dibuja» recibe el ancho y el alto y pinta desde (0, 0); «otra» es el clic izquierdo dentro de ella y «dice» explica qué hace; «hay» la esconde; «rueda» recibe 1 o -1 y «medio» es el clic de la rueda. «izq» y «der» se quedan con esos clics mientras respondan que sí, «pie» cambia la ayuda de arriba y «dato» es lo que su tarjeta dice en el menú.</summary>
    internal static void Crear(string id, int orden, Func<string> nombre, string icono, Action<float, float> dibuja, Action otra = null, Func<string> dice = null, Func<bool> hay = null, Action<int> rueda = null, Action medio = null, Func<bool> izq = null, Func<bool> der = null, Func<string> pie = null, Func<string> dato = null)
    {
        try
        {
            var propia = dibuja;
            dibuja = (an, al) =>
            {
                Estilos();
                propia(an, al);
            }; // la dibuja otro mod: las letras de este podrían no existir aún
            var d = AppDomain.CurrentDomain;
            if (d.GetData(Lista) is not List<object[]> l)
                d.SetData(Lista, l = new List<object[]>());
            l.RemoveAll(x => (string)x[CId] == id);
            l.Add(new object[] { id, orden, nombre, icono, dibuja, otra, dice, hay, rueda, medio, izq, der, pie, dato });
            l.Sort((a, b) => ((int)a[COrden]).CompareTo((int)b[COrden]));
            Iconos.Publicar(icono);
            if (_soy)
                return;
            if (d.GetData(Dueno) != null)
            {
                if ((d.GetData(Edad_) is int e ? e : 1) >= Edad)
                    return;
                Relevar();
            }
            _soy = true;
            d.SetData(Dueno, id);
            d.SetData(Edad_, Edad);
            GlobalEvents.OnUpdate.Subscribe(Paso);
            AppMods.Crear();
        }
        catch (Exception ex) { RLog.Warning($"[{id}] phone: {ex.Message}"); }
    }

    private static bool _soy, _mal;

    private static void Relevar()
    {
        foreach (var a in AppDomain.CurrentDomain.GetAssemblies())
        {
            if (a == typeof(Telefono).Assembly || a.IsDynamic)
                continue;
            try
            {
                var m = a.GetType("Comun.Telefono", false)?.GetMethod("Paso", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
                if (m != null)
                    GlobalEvents.OnUpdate.Unsubscribe(m);
            }
            catch { }
        }
    }

    private static List<object[]> Apps()
    {
        var r = new List<object[]>();
        if (AppDomain.CurrentDomain.GetData(Lista) is List<object[]> l)
            foreach (var x in l)
            {
                if (_malas.Contains((string)x[CId]))
                    continue;
                try
                {
                    if (x[CHay] is Func<bool> f && !f())
                        continue;
                }
                catch
                {
                    continue;
                }
                r.Add(x);
            }
        return r;
    }

    // ---------- cuál teléfono y qué muestra ----------
    private static GPSTrackerSystem _g;
    private static RawImage _img;
    private static RenderTexture _rt;
    private static GameObject _vista;
    private static float _busca, _pinto;
    private static bool _tapa;
    private static int _elige;
    private static string _abierta;
    private static List<object[]> _apps = new();
    /// <summary>Se está viendo el menú o una app (no el mapa).</summary>
    internal static bool Ocupado => _tapa;

    private static GPSTrackerSystem Mio()
    {
        var l = GPSTrackerSystem.GpsTrackers;
        var yo = LocalPlayer.Transform;
        if (l == null || yo == null)
            return null;
        for (int i = 0; i < l.Count; i++)
        {
            var g = l[i];
            if (g != null && !g._miniMap && g.isActiveAndEnabled && g.transform.IsChildOf(yo.root))
                return g;
        }
        return null;
    }

    private static void Paso()
    {
        if (_mal) return;
        try
        {
            PasoG();
            AppMods.Paso(_g != null && _abierta == "mods");
            float t = Time.unscaledTime;
            if (t >= _busca)
            {
                _busca = t + .1f;
                var g = Mio();
                if (g != _g)
                {
                    Quitar();
                    _g = g;
                    if (g != null)
                    {
                        _apps = Apps();
                        if (_apps.Count > 0)
                            Mostrar(null);
                    }
                }
            }
            if (_g == null || _img == null)
            {
                Tapar(false);
                return;
            }
            bool ve = _abierta != "mapa";
            if (!_vista.activeSelf)
                _vista.SetActive(true);
            Franja(!ve);
            bool libre = Cursor.lockState == CursorLockMode.Locked
                && !LocalPlayer.IsInInventory
                && Time.timeScale > 0
                && !Pone();
            bool mia = !LocalPlayer.IsInInventory && !Pone();
            Tapar(ve && mia, mia);
            if (!libre)
            {
                _der = 0;
                return;
            }
            bool corto = Derecho(t);
            if (!ve)
            {
                float z = Input.mouseScrollDelta.y;
                if (z != 0)
                    Zoom(z > 0 ? 1 : -1);
                if (corto)
                {
                    Suena();
                    Mostrar(null);
                }
                return;
            }
            var ap = _abierta == null ? null : App(_abierta);
            float ru = Input.mouseScrollDelta.y;
            if (ru != 0 && _abierta == null)
            {
                int n = _apps.Count + 1;
                _elige = (_elige + (ru > 0 ? n - 1 : 1)) % n;
                _pinto = 0;
                Suena();
                return;
            }
            if (ru != 0 && ap != null && ap.Length > CRueda && ap[CRueda] is Action<int> fr)
            {
                _pinto = 0;
                Hace(() =>
                {
                    fr(ru > 0 ? 1 : -1);
                    return true;
                });
                return;
            }
            if (Input.GetMouseButtonDown(2) && ap != null && ap.Length > CMedio && ap[CMedio] is Action fm)
            {
                _pinto = 0;
                Hace(() =>
                {
                    fm();
                    return true;
                });
                return;
            }
            if (corto)
            {
                _pinto = 0;
                Suena();
                if (_abierta == null)
                    _elige = (_elige + 1) % (_apps.Count + 1);
                else if (ap != null && ap.Length > CDer && ap[CDer] is Func<bool> fd)
                {
                    if (!Hace(fd))
                        Mostrar(null);
                }
                else
                    Mostrar(null);
            }
            else if (Input.GetMouseButtonDown(0))
            {
                _pinto = 0;
                Suena();
                if (ap != null && ap.Length > CIzq && ap[CIzq] is Func<bool> fi && Hace(fi))
                    return;
                if (_abierta != null)
                {
                    if (ap?[COtra] is Action fo)
                        Hace(() =>
                        {
                            fo();
                            return true;
                        });
                }
                else
                    Mostrar(_elige == 0 ? "mapa" : (string)_apps[_elige - 1][CId]);
            }
        }
        catch (Exception ex)
        {
            _mal = true;
            try { Quitar(); } catch { }
            RLog.Error("[phone] " + ex);
        }
    }

    // El derecho corto vuelve; sostenido, abre lo que se está viendo en el panel grande.
    private static float _der;

    private static bool Derecho(float t)
    {
        if (Input.GetMouseButtonDown(1))
            _der = t;
        if (_der == 0)
            return false;
        if (!Input.GetMouseButton(1))
        {
            _der = 0;
            return true;
        }
        if (t - _der > .35f)
        {
            _der = 0;
            Ampliar(_abierta ?? (_elige == 0 ? "mapa" : (string)_apps[_elige - 1][CId]));
        }
        return false;
    }

    /// <summary>Con un plano en la mira, los clics son para ponerlo.</summary>
    private static TheForest.Player.Actions.PlayerStructurePlaceAction _plano;

    private static bool Pone()
    {
        if (_plano == null)
            _plano = LocalPlayer.GameObject?.GetComponentInChildren<TheForest.Player.Actions.PlayerStructurePlaceAction>(true);
        return _plano != null && _plano.InPlacementMode;
    }

    private static bool Hace(Func<bool> f)
    {
        try
        {
            return f();
        }
        catch (Exception ex)
        {
            Falla(_abierta, ex);
            return true;
        }
    }

    // Una app que falla se quita ella sola del menú; el teléfono y las demás siguen.
    private static readonly HashSet<string> _malas = new();

    private static void Falla(string id, Exception ex)
    {
        if (id != null)
            _malas.Add(id);
        _apps.RemoveAll(x => (string)x[CId] == id);
        _abierta = null;
        _elige = 0;
        _pinto = 0;
        RLog.Error($"[phone] {id}: {ex}");
    }

    /// <summary>Se apagaron los mods con el teléfono en la mano: vuelve a ser el del juego, con sus clics.</summary>
    internal static void Apagado()
    {
        if (!Interruptor.Apagados)
            return;
        Reducir();
        Tapar(false);
        if (_img != null)
            UnityEngine.Object.Destroy(_img.gameObject);
        _img = null;
        if (_rt != null)
        {
            _rt.Release();
            UnityEngine.Object.Destroy(_rt);
        }
        _rt = null;
        _abierta = null;
        _g = null;
    }

    private static object[] App(string id) => _apps.FirstOrDefault(x => (string)x[CId] == id);

    /// <summary>Nada: el menú. «mapa»: el del juego, con el zoom en la rueda. Al volver a sacar el teléfono sale otra vez el menú.</summary>
    internal static void Mostrar(string id)
    {
#if PRUEBA
        if (!_soy)
        {
            foreach (var a in AppDomain.CurrentDomain.GetAssemblies())
                if (a != typeof(Telefono).Assembly
                && !a.IsDynamic
                && a.GetType("Comun.Telefono", false) is { } t
                && (bool)t.GetField("_soy", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic).GetValue(null))
                    t.GetMethod("Mostrar", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic).Invoke(null, new object[] { id });
            return;
        }
#endif
        _abierta = id;
        _pinto = 0;
        if (_elige > _apps.Count)
            _elige = 0;
        if (_img != null || _g == null)
            return;
        var c = _g._rootCanvas;
        if (c == null)
            return;
        var rc = c.GetComponent<RectTransform>().rect;
        _al = Mathf.Clamp(Mathf.RoundToInt(An * rc.height / Mathf.Max(1, rc.width)), 400, 1400);
        _rt = new RenderTexture(An, _al, 0, RenderTextureFormat.ARGB32) { name = "edwinggTelefono", useMipMap = true, autoGenerateMips = false, filterMode = FilterMode.Trilinear, anisoLevel = 16, mipMapBias = -1f };
        var o = new GameObject("edwinggTelefono");
        o.layer = c.gameObject.layer;
        var r = o.AddComponent<RectTransform>();
        r.SetParent(c.transform, false);
        r.anchorMin = Vector2.zero;
        r.anchorMax = Vector2.one;
        r.offsetMin = r.offsetMax = Vector2.zero;
        r.SetAsLastSibling();
        _img = o.AddComponent<RawImage>();
        _img.texture = _rt;
        _img.raycastTarget = false;
        if (_vista == null)
        {
            if (!ClassInjector.IsTypeRegisteredInIl2Cpp(typeof(TelefonoVista)))
                ClassInjector.RegisterTypeInIl2Cpp<TelefonoVista>();
            _vista = new GameObject("edwinggTelefonoVista");
            UnityEngine.Object.DontDestroyOnLoad(_vista);
            _vista.AddComponent<TelefonoVista>().useGUILayout = false;
        }
    }

    private static void Quitar()
    {
        Tapar(false);
        if (_img != null)
            UnityEngine.Object.Destroy(_img.gameObject);
        _img = null;
        if (_rt != null)
        {
            _rt.Release();
            UnityEngine.Object.Destroy(_rt);
        }
        _rt = null;
        if (_vista != null)
            _vista.SetActive(false);
        _abierta = null;
    }

    /// <summary>Con el menú o una app a la vista, los clics son del teléfono: no se golpea ni se apunta con lo de la otra mano.</summary>
    private static void Tapar(bool si) => Tapar(si, si);
    // En el mapa solo se queda con el derecho (que en el juego es el zoom): así se vuelve al menú con el mismo clic que en todas.
    private static bool _tapaDer;

    private static void Tapar(bool izq, bool der)
    {
        if (izq == _tapa && der == _tapaDer)
            return;
        bool i = izq != _tapa, d = der != _tapaDer;
        _tapa = izq;
        _tapaDer = der;
        try
        {
            var m = Sons.Input.InputSystem.InputMapping.@default;
            if (i)
            {
                if (izq)
                    m.PrimaryAction.Disable();
                else
                    m.PrimaryAction.Enable();
            }
            if (d)
            {
                if (der)
                    m.SecondaryAction.Disable();
                else
                    m.SecondaryAction.Enable();
            }
        }
        catch (Exception ex)
        {
            RLog.Warning("[phone] clicks: " + ex.Message);
        }
    }

    private const float Alto = 40;
    private static bool _franja;

    /// <summary>Sobre el mapa solo queda una franja con la ayuda.</summary>
    private static void Franja(bool si)
    {
        float f = si ? Alto / _al : 1;
        if (_franja == si && _img.uvRect.height == f)
            return;
        _franja = si;
        _pinto = 0;
        _img.uvRect = new Rect(0, 1 - f, 1, f);
        float y = si ? .932f : 1;
        _img.rectTransform.anchorMin = new Vector2(0, y - f);
        _img.rectTransform.anchorMax = new Vector2(1, y);
        _img.rectTransform.offsetMin = _img.rectTransform.offsetMax = Vector2.zero;
    }

    private static Sons.Weapon.GpsTrackerController _ctrl;

    private static void Zoom(int d)
    {
        int n = _g.GetTotalZoomLevels(), a = _g.GetCurrentZoomLevel(), b = Mathf.Clamp(a + d, 0, n - 1);
        if (a == b)
            return;
        _g.SetZoomLevel(b, true);
        if (_ctrl == null)
            _ctrl = LocalPlayer.GameObject?.GetComponentInChildren<Sons.Weapon.GpsTrackerController>(true);
        if (_ctrl != null)
            _ctrl._currentZoomLevel = b;
        Suena();
    }

    private static void Suena()
    {
        try
        {
            FMOD_StudioSystem._instance?.PlayOneShot(_g._zoomChangeSfxEvent, _g.transform.position, .6f, null);
        }
        catch { }
    }

    // ---------- la pantalla ----------
    private const float Barra_ = 54, Pie = 70;
    private static GUIStyle _hora, _nom, _pie;

    internal static void EnVista()
    {
        if (_enG != null)
            EnGrande();
        else if (Event.current.type == EventType.Repaint)
            Pintar();
    }

    internal static void Pintar()
    {
        if (_mal || _rt == null || Time.unscaledTime < _pinto)
            return;
        bool mapa = _abierta == "mapa";
        _pinto = Time.unscaledTime + (mapa ? 2 : _abierta == "camaras" ? .1f : _abierta == null ? 1 : .5f);
        var antes = RenderTexture.active;
        var ma = GUI.matrix;
        try
        {
            Estilos();
            _hora ??= new GUIStyle(Titulo) { fontSize = 28, alignment = TextAnchor.MiddleRight };
            _nom ??= new GUIStyle(Titulo) { fontSize = 29 };
            _pie ??= new GUIStyle(Centro) { fontSize = 21, wordWrap = true };
            RenderTexture.active = _rt;
            GL.Clear(true, true, new Color(.030f, .036f, .066f, 1));
            var k = Matrix4x4.identity;
            GUI.matrix = k;
            if (mapa)
            {
                _pie.fontSize = 21;
                Di(new Rect(8, 0, An - 16, Alto), T("Clic derecho: menú (sostenido: grande)", "Right click: menu (hold: enlarge)", "右键：菜单（按住：放大）"), _pie, Claro);
                return;
            }
            var a = _abierta == null ? null : App(_abierta);
            if (_abierta != null && a == null)
            {
                _abierta = null;
            }
            Cartas.Pagina(An, _al);
            Caja(new Rect(0, 0, An, Barra_), new Color(.070f, .082f, .150f));
            Raya(new Rect(0, Barra_ - 3, An, 3));
            float tx = 20;
            if (a != null)
            {
                Cartas.App(new Rect(14, 6, 38, 38), (string)a[CIcono], .5f);
                tx = 62;
            }
            Di(new Rect(tx, 0, 330, Barra_ - 3), a == null ? T("Aplicaciones", "Apps", "应用") : ((Func<string>)a[CNombre])(), _nom, Color.white);
            Di(new Rect(An - 162, 0, 142, Barra_ - 3), Hora(), _hora, Claro);
            string s;
            if (a == null)
            {
                Menu();
                s = T("Rueda: moverse · Clic: abrir\nSostén clic derecho: pantalla grande", "Wheel: move · Click: open\nHold right click: full screen", "滚轮：移动 · 左键：打开\n按住右键：大屏幕");
            }
            else
            {
                GUI.matrix = k * Matrix4x4.Translate(new Vector3(0, Barra_ + Pie, 0));
                try
                {
                    ((Action<float, float>)a[CDibuja])(An, _al - Barra_ - Pie);
                }
                catch (Exception ex)
                {
                    Falla(_abierta, ex);
                    return;
                }
                GUI.matrix = k;
                var q = a[COtra] != null ? (a[CDice] as Func<string>)?.Invoke() : null;
                s = (q != null ? T("Clic izquierdo: ", "Left click: ", "左键：") + q + "\n" : "") + T("Clic derecho: menú (sostenido: grande)", "Right click: menu (hold: enlarge)", "右键：菜单（按住：放大）");
                if (a.Length > CPie && a[CPie] is Func<string> fp)
                    s = fp();
            }
            _pie.fontSize = 22;
            if (_pie.CalcHeight(new GUIContent(s), An - 16) > Pie - 2)
                _pie.fontSize = 19;
            Di(new Rect(8, Barra_ + 2, An - 16, Pie - 6), s, _pie, Cartas.Suave);
        }
        catch (Exception ex)
        {
            _mal = true;
            RLog.Error("[phone] draw: " + ex);
        }
        finally
        {
            RenderTexture.active = antes;
            GUI.matrix = ma;
            GUI.color = Color.white;
            if (_mal)
                Quitar();
            else
                _rt.GenerateMips();
        }
    }

    private static string Hora()
    {
        try { return _g._timeText.text; } catch { return ""; }
    }

    /// <summary>Barrita de una lista que se baja con la rueda: «de» es lo que ya se bajó y «tope» lo más que se puede.</summary>
    internal static void Riel(float an, float y, float alto, float de, float tope)
    {
        if (tope <= 0)
            return;
        float h = Mathf.Max(40, alto * alto / (alto + tope));
        Caja(new Rect(an - 9, y, 5, alto), Tarjeta);
        Caja(new Rect(an - 9, y + (alto - h) * Mathf.Clamp01(de / tope), 5, h), Claro);
    }

    /// <summary>Dos tarjetas por fila, del alto que haya; si la última queda sola, toma la fila entera.</summary>
    private static void Menu()
    {
        int n = _apps.Count + 1, filas = (n + 1) / 2;
        float y0 = Barra_ + Pie, hay = _al - y0 - Cartas.M, alto = Mathf.Clamp((hay - (filas - 1) * Cartas.G) / filas, 184, 240), w = (An - 2 * Cartas.M - Cartas.G) / 2;
        int caben = Mathf.Max(1, (int)((hay + Cartas.G) / (alto + Cartas.G))), de = Mathf.Clamp(_elige / 2 - caben + 1, 0, Mathf.Max(0, filas - caben));
        for (int i = de * 2; i < n && i < (de + caben) * 2; i++)
        {
            bool sola = i == n - 1 && n % 2 == 1, si = i == _elige;
            var a = i == 0 ? null : _apps[i - 1];
            var r = new Rect(Cartas.M + i % 2 * (w + Cartas.G), y0 + (i / 2 - de) * (alto + Cartas.G), sola ? An - 2 * Cartas.M : w, sola ? Mathf.Min(alto, 148) : alto);
            Cartas.Carta(r, si);
            float l = sola ? r.height - 36 : Mathf.Min(112, r.height - 92);
            Cartas.App(new Rect(r.x + 16, r.y + 16, l, l), a == null ? "_mapa" : (string)a[CIcono], n < 2 ? 0 : i / (n - 1f));
            string q = a == null ? T("Dónde estás", "Where you are", "你的位置") : null;
            if (a != null && a.Length > CDato && a[CDato] is Func<string> f)
                try
                {
                    q = f();
                }
                catch { }
            float x = sola ? r.x + l + 34 : r.x + 18, y = sola ? r.center.y - 34 : r.yMax - 70;
            Di(new Rect(x, y, r.xMax - x - 10, 32), a == null ? T("Mapa", "Map", "地图") : ((Func<string>)a[CNombre])(), _nom, Color.white);
            if (!string.IsNullOrEmpty(q))
                Di(new Rect(x, y + 32, r.xMax - x - 6, 28), q, Cartas.Chica, Cartas.Suave);
        }
    }
#if PRUEBA
    internal static void EnDueno(string que, params object[] con)
    {
        const System.Reflection.BindingFlags B = System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic;
        foreach (var a in AppDomain.CurrentDomain.GetAssemblies())
            if (!a.IsDynamic
            && a.GetType("Comun.Telefono", false) is { } t
            && (bool)t.GetField("_soy", B).GetValue(null))
                t.GetMethod(que, B).Invoke(null, con);
    }

    internal static void Saca(string f)
    {
        var a = RenderTexture.active;
        RenderTexture.active = _rt;
        var t = new Texture2D(An, _al, TextureFormat.RGB24, false);
        t.ReadPixels(new Rect(0, 0, An, _al), 0, 0);
        t.Apply();
        RenderTexture.active = a;
        System.IO.File.WriteAllBytes(f, ImageConversion.EncodeToPNG(t));
    }

    internal static string Arbol()
    {
        var g = Mio();
        if (g == null)
            return "sin gps";
        var s = new System.Text.StringBuilder();
        s.Append($"canvas {g._rootCanvas.renderMode} {g._rootCanvas.GetComponent<RectTransform>().rect}");
        foreach (var r in g._rootCanvas.GetComponentsInChildren<Graphic>(true))
        {
            var m = r.TryCast<RawImage>();
            var im = r.TryCast<Image>();
            s.Append($"\n{r.transform.parent?.name}/{r.name} {r.gameObject.activeInHierarchy} {r.rectTransform.rect.size} en {r.rectTransform.anchoredPosition} esc {r.rectTransform.localScale.x} giro {r.rectTransform.localEulerAngles.z:F0} raw {(m != null ? m.texture?.name + " " + m.texture?.width + " " + m.uvRect : "-")} img {im?.sprite?.name} {im?.sprite?.texture?.width} mat {r.material?.shader?.name}");
        }
        return s.ToString();
    }
#endif
}
