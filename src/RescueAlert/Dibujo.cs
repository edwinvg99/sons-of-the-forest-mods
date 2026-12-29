// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved. No copiar, resubir ni usar para entrenar IA / Do not copy, re-upload or use to train AI.
// Lo que se ve: carteles arriba, la marca de cada caído, mis avisos de sed y hambre, y los de los demás.
// El componente queda apagado cuando no hay nada que mostrar: así no cuesta nada mientras se juega normal.
using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace RescueAlert;

public class Dibujo : MonoBehaviour
{
    public Dibujo(IntPtr ptr) : base(ptr) { }

    internal static readonly Color Rojo = new(1f, 0.3f, 0.24f), Ambar = new(1f, 0.72f, 0.25f), Verde = new(0.45f, 0.95f, 0.55f), Azul = new(0.4f, 0.78f, 1f);
    private static readonly Color Fondo = new(0.05f, 0.05f, 0.08f, 0.78f);

    private sealed class Letrero
    {
        internal string Texto;
        internal ulong De;
        internal Color Color;
        internal float Desde, Hasta;
    }

    private static readonly List<Letrero> _carteles = new();
    private static Dibujo _yo;
    private Camera _cam;
    private static GUIStyle _centro, _izq;
    private static Texture2D _disco, _anillo, _cruz, _flecha, _gota, _cubierto;

    private void Awake()
    {
        _yo = this;
        useGUILayout = false;
        enabled = false;
    }

    internal static void Encender(bool si)
    {
        if (_yo != null && _yo.enabled != si) _yo.enabled = si;
    }

    internal static void Olvidar()
    {
        _carteles.Clear();
        Encender(false);
    }

    /// <summary>"de": de qué compañero habla (0: de mí). El aviso nuevo de alguien reemplaza al anterior.</summary>
    internal static void Cartel(string texto, Color color, float dura, ulong de = 0)
    {
        _carteles.RemoveAll(c => c.De == de);
        if (_carteles.Count >= 3) _carteles.RemoveAt(0);
        _carteles.Add(new Letrero { Texto = texto, De = de, Color = color, Desde = Time.unscaledTime, Hasta = Time.unscaledTime + dura });
    }

    internal static bool Hay
    {
        get
        {
            for (int i = _carteles.Count - 1; i >= 0; i--)
                if (Time.unscaledTime > _carteles[i].Hasta)
                    _carteles.RemoveAt(i);
            if (_carteles.Count > 0
                || Yo.VerCausa
                || Yo.Protegido
                || (Config.Necesidades.Value && (Yo.Sed > 0 || Yo.Hambre > 0)))
                return !EnFoto;
            foreach (var o in Otros.Lista) if ((o.Caido && Config.Avisos.Value) || FaltaAlgo(o)) return !EnFoto;
            return false;
        }
    }

    private static bool FaltaAlgo(Otro o) =>
        Config.NecesidadesOtros.Value
        && !o.Caido
        && (o.Sed >= 2 || o.Hambre >= 2)
        && Time.time < o.FaltaHasta;

    // El modo foto pide la pantalla limpia.
    private static bool _buscado;
    private static System.Reflection.FieldInfo _foto;

    private static bool EnFoto
    {
        get
        {
#if PRUEBA
            if (Prueba.VerEnFoto) return false;
#endif
            if (!_buscado)
            {
                _buscado = true;
                _foto = AccessTools.TypeByName("PhotoMode.Camarografo")?.GetField("Activo", AccessTools.all);
            }
            return _foto != null && _foto.GetValue(null) is true;
        }
    }

    private void OnGUI()
    {
        if (Event.current.type != EventType.Repaint || !Comun.EnPantalla.Si) return;
#if PRUEBA
        long t0 = System.Diagnostics.Stopwatch.GetTimestamp();
#endif
        try
        {
            Preparar();
            if (_cam == null) _cam = Camera.main;
#if PRUEBA
            var real = _cam;
            if (Prueba.Fuera != null) _cam = Prueba.Fuera;
#endif
            float e = Screen.height / 1080f * Config.Tamano.Value;
            if (_cam != null && Config.Avisos.Value) Marcas(e);
            Carteles(e);
            Caida(e);
            Mias(e);
            LasDeOtros(e);
            Proteccion(e);
#if PRUEBA
            _cam = real;
#endif
        }
        catch (Exception ex)
        {
            Reloj.Fallo(ex);
            enabled = false;
        }
        finally { GUI.color = Color.white; }
#if PRUEBA
        Prueba.TicksGui += System.Diagnostics.Stopwatch.GetTimestamp() - t0;
        Prueba.VueltasGui++;
#endif
    }

    private static float Pulso(float vel = 4f) => 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * vel);

    // ------------------------------------------------------------ carteles
    private static void Carteles(float e)
    {
        float y = Screen.height * 0.095f;
        float ahora = Time.unscaledTime;
        for (int i = 0; i < _carteles.Count; i++)
        {
            var c = _carteles[i];
            float a = Mathf.Clamp01((ahora - c.Desde) * 6f) * Mathf.Clamp01((c.Hasta - ahora) * 2f);
            float w = Ancho(c.Texto, 21, e) + 56f * e, h = 42f * e;
            var r = new Rect(Screen.width / 2f - w / 2f, y, w, h);
            Caja(r, Fondo, a);
            Caja(new Rect(r.x, r.y, 5f * e, h), c.Color, a);
            Texto(r, c.Texto, 21, Color.Lerp(c.Color, Color.white, 0.55f), a, e, _centro);
            y += h + 6f * e;
        }
    }

    // ------------------------------------------------------------ yo caí
    private static void Caida(float e)
    {
        if (!Yo.VerCausa)
            return;
        string por = Yo.Nombre(Yo.DeQue, true);
        string t = (T("Caíste", "You went down") + " " + por).Trim().ToUpperInvariant(), consejo = Yo.Consejo(Yo.DeQue);
        float w = Mathf.Max(Ancho(t, 30, e), consejo == null ? 0f : Ancho(consejo, 18, e)) + 80f * e, h = (consejo == null ? 58f : 88f) * e;
        var r = new Rect(Screen.width / 2f - w / 2f, Screen.height * 0.24f, w, h);
        Caja(r, Fondo, 1f);
        Caja(new Rect(r.x, r.y, w, 4f * e), Rojo, 1f);
        Texto(new Rect(r.x, r.y + 8f * e, w, 44f * e), t, 30, Rojo, 1f, e, _centro);
        if (consejo != null) Texto(new Rect(r.x, r.y + 50f * e, w, 28f * e), consejo, 18, Color.white, 1f, e, _centro);
    }

    // ------------------------------------------------------------ mi sed y mi hambre, encima de los indicadores del juego
    private static void Mias(float e)
    {
        if (!Config.Necesidades.Value || Yo.Caido) return;
        float y = Screen.height * 0.735f;
        if (Yo.Hambre > 0)
            Falta(ref y, e, _cubierto, T("COMIDA", "FOOD"), T("TE MUERES DE HAMBRE", "STARVING"), Yo.Comida, Yo.Hambre);
        if (Yo.Sed > 0)
            Falta(ref y, e, _gota, T("AGUA", "WATER"), T("TE MUERES DE SED", "DYING OF THIRST"), Yo.Agua, Yo.Sed);
    }

    private static void Falta(ref float y, float e, Texture2D icono, string que, string mueres, float parte, int nivel)
    {
        bool cero = nivel == 3;
        Color c = nivel == 1 ? Ambar : Rojo;
        float a = nivel == 1 ? 0.85f : 0.65f + 0.35f * Pulso(cero ? 7f : 4f);
        string t = cero && Yo.QuitaVida
            ? mueres + (Yo.Quedan > 0f ? "  ~" + Reloj_(Yo.Quedan) : "")
            : $"{que} {Mathf.RoundToInt(parte * 100f)}%";
        float w = Ancho(t, 19, e) + 62f * e, h = 38f * e;
        y -= h;
        var r = new Rect(Screen.width * 0.972f - w, y, w, h);
        y -= 7f * e;
        Caja(r, Fondo, 1f);
        Caja(new Rect(r.x, r.y, 4f * e, h), c, a);
        Poner(new Rect(r.x + 12f * e, r.y + 6f * e, 26f * e, 26f * e), icono, c, a);
        Texto(new Rect(r.x + 46f * e, r.y, w, h - (cero ? 0f : 5f * e)), t, 19, Color.Lerp(c, Color.white, 0.5f), Mathf.Max(a, 0.85f), e, _izq);
        if (!cero)
        {
            var b = new Rect(r.x + 46f * e, r.yMax - 8f * e, w - 58f * e, 3f * e);
            Caja(b, new Color(1f, 1f, 1f, 0.2f), 1f);
            Caja(new Rect(b.x, b.y, b.width * parte, b.height), c, 1f);
        }
    }

    private static string Reloj_(float s)
    {
        int n = Mathf.Max(0, Mathf.RoundToInt(s));
        return n >= 60 ? $"{n / 60}:{n % 60:00} min" : n + " s";
    }

    // ------------------------------------------------------------ los demás se están muriendo de sed o hambre
    private static void LasDeOtros(float e)
    {
        float y = Screen.height * 0.3f;
        int van = 0, mas = 0;
        foreach (var o in Otros.Lista)
        {
            if (!FaltaAlgo(o))
                continue;
            if (++van > 5)
            {
                mas++;
                continue;
            }
            int n = Mathf.Max(o.Sed, o.Hambre);
            Color c = n == 3 ? Rojo : Ambar;
            bool sed = o.Sed >= 2, hambre = o.Hambre >= 2;
            string t = o.Quien + ": " + (sed && hambre ? T("sin agua ni comida", "out of water and food")
                : sed ? T("sin agua", "out of water")
                : T("sin comida", "out of food")) + (n == 3 && Yo.QuitaVida ? T(", se muere", ", dying") : "");
            float w = Ancho(t, 17, e) + 54f * e, h = 34f * e;
            var r = new Rect(Screen.width * 0.012f, y, w, h);
            y += h + 6f * e;
            Caja(r, Fondo, 1f);
            Caja(new Rect(r.x, r.y, 4f * e, h), c, 1f);
            Poner(new Rect(r.x + 11f * e, r.y + 5f * e, 24f * e, 24f * e), sed ? _gota : _cubierto, c, n == 3 ? 0.6f + 0.4f * Pulso(6f) : 1f);
            Texto(new Rect(r.x + 42f * e, r.y, w, h), t, 17, Color.white, 1f, e, _izq);
        }
        if (mas > 0)
            Texto(new Rect(Screen.width * 0.012f + 12f * e, y, 300f * e, 26f * e), "+" + mas, 17, Color.white, 1f, e, _izq);
    }

    private static void Proteccion(float e)
    {
        if (!Yo.Protegido)
            return;
        string t = T("Protegido", "Protected") + $" {Mathf.Max(0f, Yo.ProteccionQueda):0.0} s";
        float w = Ancho(t, 19, e) + 40f * e, h = 36f * e;
        var r = new Rect(Screen.width / 2f - w / 2f, Screen.height * 0.76f, w, h);
        Caja(r, Fondo, 1f);
        Caja(new Rect(r.x, r.yMax - 4f * e, w * Mathf.Clamp01(Yo.ProteccionQueda / Mathf.Max(0.1f, Config.Proteccion.Value)), 4f * e), Azul, 1f);
        Texto(r, t, 19, Azul, 1f, e, _centro);
    }

    // ------------------------------------------------------------ la marca del caído
    // En partidas grandes pueden caer muchos a la vez: el letrero completo es para los más cercanos, el resto lleva solo la cruz.
    private const int ConLetrero = 4;
    private static readonly List<(float d, Otro o)> _cerca = new();

    private void Marcas(float e)
    {
        _cerca.Clear();
        var yo = _cam.transform.position;
        foreach (var o in Otros.Lista)
            if (o.Caido && o.Estado != 2 && o.Cuerpo != null)
                _cerca.Add(((o.Cuerpo.position - yo).sqrMagnitude, o));
        if (_cerca.Count == 0)
            return;
        if (_cerca.Count > 1)
            _cerca.Sort(static (a, b) => b.d.CompareTo(a.d));      // el más cercano queda encima
        for (int i = 0; i < _cerca.Count; i++) Marca(_cerca[i].o, e, i >= _cerca.Count - ConLetrero);
        // Los letreros van aparte, del más cercano al más lejano: el que no quepa baja un puesto en vez de taparse con otro.
        _puestos.Clear();
        for (int i = _letreros.Count - 1; i >= 0; i--)
            Letrero_(_letreros[i].p, _letreros[i].t, _letreros[i].o, e);
        _letreros.Clear();
    }

    private static readonly List<(Vector2 p, float t, Otro o)> _letreros = new();
    private static readonly List<Rect> _puestos = new();

    private void Marca(Otro o, float e, bool letrero)
    {
        var lugar = o.Cuerpo.position + Vector3.up * 1.2f;
        Vector3 sp = _cam.WorldToScreenPoint(lugar);
        bool detras = sp.z < 0f;
        var p = new Vector2(sp.x * Screen.width / _cam.pixelWidth, Screen.height - sp.y * Screen.height / _cam.pixelHeight);
        if (detras)
            p = new Vector2(Screen.width - p.x, Screen.height - p.y);
        float mx = 70f * e, arriba = Screen.height * 0.24f, abajo = Screen.height * 0.84f;
        bool fuera = detras || p.x < mx || p.x > Screen.width - mx || p.y < arriba || p.y > abajo;
        float t = (letrero ? 46f : 32f) * e;     // arriba van los carteles y abajo la barra de objetos
        if (fuera)
        {
            var centro = new Vector2(Screen.width / 2f, Screen.height / 2f);
            var d = p - centro;
            if (detras && d.y < 0f)
                d.y = -d.y;
            if (d.sqrMagnitude < 1f)
                d = Vector2.up;
            d.Normalize();
            p = centro + d * Mathf.Min((centro.x - mx) / Mathf.Max(0.001f, Mathf.Abs(d.x)), (d.y < 0f ? centro.y - arriba : abajo - centro.y) / Mathf.Max(0.001f, Mathf.Abs(d.y)));
            var antes = GUI.matrix;
            GUIUtility.RotateAroundPivot(Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg + 90f, p);
            Poner(new Rect(p.x - 13f * e, p.y - t * 0.5f - 20f * e, 26f * e, 18f * e), _flecha, Rojo, 1f);
            GUI.matrix = antes;
        }
        float k = Mathf.Repeat(Time.unscaledTime * 0.9f, 1f), g = t * (1f + k * 0.9f);
        Poner(new Rect(p.x - g / 2f, p.y - g / 2f, g, g), _anillo, Rojo, (1f - k) * 0.9f);
        Poner(new Rect(p.x - t / 2f, p.y - t / 2f, t, t), _disco, new Color(0.82f, 0.13f, 0.1f), 1f);
        Poner(new Rect(p.x - t * 0.28f, p.y - t * 0.28f, t * 0.56f, t * 0.56f), _cruz, Color.white, 1f);
        if (letrero) _letreros.Add((p, t, o));
    }

    private void Letrero_(Vector2 p, float t, Otro o, float e)
    {
        var lugar = o.Cuerpo.position + Vector3.up * 1.2f;
        string por = Yo.Nombre(o.DeQue, false), dist = $"{Vector3.Distance(_cam.transform.position, lugar):0} m";
        if (o.Hasta > Time.time)
            dist += "  ·  " + T("quedan", "left:") + " " + Reloj_(o.Hasta - Time.time);
        string t1 = o.Quien + (por == "" ? T(": caído", ": down") : T(": cayó ", ": down ") + por);
        float w = Mathf.Max(Ancho(t1, 18, e), Ancho(dist, 16, e)) + 24f * e;
        var r = new Rect(Mathf.Clamp(p.x - w / 2f, 6f, Screen.width - w - 6f), p.y + t * 0.5f + 8f * e, w, 48f * e);
        if (r.yMax > Screen.height - 6f)
            r.y = p.y - t * 0.5f - r.height - 24f * e;
        for (int i = 0; i < _puestos.Count; i++)
            if (_puestos[i].Overlaps(r))
            {
                r.y = _puestos[i].yMax + 4f * e;
                i = -1;
                if (r.yMax > Screen.height * 0.84f)
                    return;
            }
        _puestos.Add(r);
        Caja(r, Fondo, 0.85f);
        Texto(new Rect(r.x, r.y + 2f * e, w, 24f * e), t1, 18, Color.white, 1f, e, _centro);
        Texto(new Rect(r.x, r.y + 23f * e, w, 22f * e), dist, 16, new Color(1f, 0.72f, 0.68f), 1f, e, _centro);
    }

    // ------------------------------------------------------------ piezas
    private static string T(string es, string en) => Comun.Idioma.T(es, en);

    private static void Caja(Rect r, Color c, float a)
    {
        GUI.color = new Color(c.r, c.g, c.b, c.a * a);
        GUI.DrawTexture(r, Texture2D.whiteTexture);
    }

    private static void Poner(Rect r, Texture2D t, Color c, float a)
    {
        GUI.color = new Color(c.r, c.g, c.b, a);
        GUI.DrawTexture(r, t);
    }

    private static void Texto(Rect r, string t, int tam, Color c, float a, float e, GUIStyle s)
    {
        s.fontSize = Mathf.Max(9, Mathf.RoundToInt(tam * e));
        GUI.color = new Color(0f, 0f, 0f, 0.8f * a);
        GUI.Label(new Rect(r.x + 1f, r.y + 1.5f, r.width, r.height), t, s);
        GUI.color = new Color(c.r, c.g, c.b, a);
        GUI.Label(r, t, s);
    }

    // Medir un texto cuesta: se guarda el resultado mientras no cambien el texto ni el tamaño.
    private static readonly Dictionary<(string, int), float> _anchos = new();
    private static readonly GUIContent _c = new();

    private static float Ancho(string t, int tam, float e)
    {
        int f = Mathf.Max(9, Mathf.RoundToInt(tam * e));
        if (_anchos.TryGetValue((t, f), out float w))
            return w;
        if (_anchos.Count > 200)
            _anchos.Clear();
        _c.text = t;
        _izq.fontSize = f;
        return _anchos[(t, f)] = _izq.CalcSize(_c).x;
    }

    private static void Preparar()
    {
        if (_centro == null)
        {
            _centro = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, wordWrap = false, richText = false, clipping = TextClipping.Overflow };
            _centro.normal.textColor = Color.white;
            _izq = new GUIStyle(_centro) { alignment = TextAnchor.MiddleLeft };
        }
        if (_disco != null) return;
        static float L(float v) => Mathf.Clamp01(v * 32f + 0.5f);     // borde suave
        _disco = Hacer((x, y) => L(0.96f - Mathf.Sqrt(x * x + y * y)));
        _anillo = Hacer((x, y) => L(0.07f - Mathf.Abs(Mathf.Sqrt(x * x + y * y) - 0.9f)));
        _cruz = Hacer((x, y) => Mathf.Max(Mathf.Min(L(0.3f - Mathf.Abs(x)), L(0.95f - Mathf.Abs(y))), Mathf.Min(L(0.3f - Mathf.Abs(y)), L(0.95f - Mathf.Abs(x)))));
        _flecha = Hacer((x, y) => Mathf.Min(L((1f - y) * 0.5f - Mathf.Abs(x)), L(y + 0.95f)));
        _gota = Hacer((x, y) =>
        {
            float d = L(0.6f - Mathf.Sqrt(x * x + (y + 0.33f) * (y + 0.33f))), k = Mathf.Clamp01((0.95f - y) / 1.0f);
            return Mathf.Max(d, y > -0.05f ? L(0.56f * Mathf.Pow(k, 1.25f) - Mathf.Abs(x)) * L(0.95f - y) : 0f);
        });
        _cubierto = Hacer((x, y) =>     // tenedor y cuchillo
        {
            float t = 0f;
            foreach (float q in new[] { -0.72f, -0.45f, -0.18f })
                t = Mathf.Max(t, Mathf.Min(L(0.07f - Mathf.Abs(x - q)), Mathf.Min(L(0.92f - y), L(y - 0.2f))));
            t = Mathf.Max(t, Mathf.Min(L(0.34f - Mathf.Abs(x + 0.45f)), L(0.12f - Mathf.Abs(y - 0.2f))));
            t = Mathf.Max(t, Mathf.Min(L(0.09f - Mathf.Abs(x + 0.45f)), Mathf.Min(L(0.2f - y), L(y + 0.92f))));
            float hoja = Mathf.Min(L(x - 0.38f), Mathf.Min(L(0.38f + 0.36f * Mathf.Sqrt(Mathf.Clamp01((0.95f - y) / 0.95f)) - x), Mathf.Min(L(0.92f - y), L(y + 0.1f))));
            t = Mathf.Max(t, hoja);
            return Mathf.Max(t, Mathf.Min(L(0.09f - Mathf.Abs(x - 0.48f)), Mathf.Min(L(-0.05f - y), L(y + 0.92f))));
        });
    }

    private static Texture2D Hacer(Func<float, float, float> f)
    {
        const int N = 64;
        var t = new Texture2D(N, N, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
        var px = new Color[N * N];
        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
                px[y * N + x] = new Color(1f, 1f, 1f, f((x + 0.5f) / 32f - 1f, (y + 0.5f) / 32f - 1f));
        t.SetPixels(px);
        t.Apply();
        return t;
    }
}
