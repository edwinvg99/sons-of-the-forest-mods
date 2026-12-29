// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// La primera hoja de cada mod en el panel: sus accesos, sus botones de acción y todos sus ajustes, para no tener que buscar nada en otro menú.
// Los ajustes se leen del registro de RedLoader, que es uno solo para todos: así salen también los de un mod viejo. Los botones se pasan con tipos de .NET, como la guía.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using RedLoader;
using SUI;
using UnityEngine;
using static Comun.Idioma;
using static Comun.Lienzo;
namespace Comun;
/// <summary>Los botones de una tarjeta. Boton: hace algo y cierra el panel para que se vea. Escoge: una fila de opciones que solo cambia lo que harán los botones.</summary>
internal sealed class Botonera
{
    internal readonly List<object[]> L = new();
    internal void Boton(string nombre, Action corre, bool puede = true, bool puesto = false, string seguro = null) =>
        L.Add(new object[] { 0, nombre, corre, puede, puesto, seguro });
    internal void Escoge(string nombre, string[] valores, int cual, Action<int> pone) =>
        L.Add(new object[] { 1, nombre, pone, valores, cual });
}
internal static class Ajustes
{
    private const string Lista = "edwingg.acciones";
    internal const string Abierto = "edwingg.panel.abierto";

    /// <summary>Una tarjeta con botones en la hoja del mod. «nota» dice cómo está la cosa ahora o por qué no se puede.</summary>
    internal static void Acciones(string id, string clave, Func<string> titulo, Action<Botonera> arma, Func<string> nota = null)
    {
        try
        {
            var d = AppDomain.CurrentDomain;
            if (d.GetData(Lista) is not List<object[]> l)
                d.SetData(Lista, l = new List<object[]>());
            l.RemoveAll(x => (string)x[0] == id && (string)x[1] == clave);
            l.Add(new object[] { id, clave, titulo, (Func<List<object[]>>)(() =>
            {
            var b = new Botonera();
            arma(b);
            return b.L;
            }), nota });
        }
        catch (Exception ex) { RLog.Warning($"[{id}] actions: {ex.Message}"); }
    }

    // ---------- los ajustes de un mod (solo el dueño del panel) ----------
    internal enum Clase { Interruptor, Numero, Opciones, Texto, Tecla }

    internal sealed class Fila
    {
        internal ConfigEntry E;
        internal Clase Que;
        internal string Nombre, Dice, Unidad = "", De;
        internal float Min, Max, Paso, Alto, Ancho;
        internal bool Entero, Reloj, Porciento, Cambiado;
        internal string[] Rotulos;
        internal object[] Valores, Acceso;
        internal float Valor =>
            E.BoxedValue is int i ? i : E.BoxedValue is float f ? f : 0;
        internal int Cual =>
        Array.FindIndex(Valores, v => Equals(v, E.BoxedValue));

        internal void Poner(object v)
        {
            if (Equals(v, E.BoxedValue)) return;
            E.BoxedValue = v;
            Mirar();
            Sucio(E);
        }

        internal void Poner(float v)
        {
            v = Mathf.Clamp(Mathf.Round(v / Paso) * Paso, Min, Max);
            if (Entero)
                Poner((object)Mathf.RoundToInt(v));
            else
                Poner((object)(float)Math.Round(v, 3));
        }

        internal void Mirar()
        {
            try
            {
                Cambiado = E.GetValueAsString() != E.GetDefaultValueAsString();
            }
            catch
            {
                Cambiado = false;
            }
        }

        internal string Dicho
        {
            get
            {
                float v = Valor;
                if (Reloj)
                {
                    int m = Mathf.RoundToInt(v * 60);
                    return $"{m / 60 % 24}:{m % 60:00}";
                }
                if (Porciento)
                    return Mathf.RoundToInt(v * 100) + " %";
                return (Entero ? ((int)v).ToString() : v.ToString(Paso >= 1 ? "0" : Paso >= .1f ? "0.#" : "0.##")) + Unidad;
            }
        }
    }

    private static readonly Dictionary<string, List<Fila>> _de = new();
    private static readonly HashSet<ConfigCategory> _sucios = new();
    private static float _guardaEn;

    internal static void Olvidar()
    {
        _de.Clear();
        _tira = null;
        _escribe = null;
        _seguro = null;
    }

    private static void Sucio(ConfigEntry e)
    {
        if (e.Category != null)
            _sucios.Add(e.Category);
        _guardaEn = Time.unscaledTime + .7f;
    }

    /// <summary>Se guarda poco después de soltar, no en cada paso del deslizador.</summary>
    internal static void Guardar(bool ya)
    {
        if (_sucios.Count == 0 || !ya && (Time.unscaledTime < _guardaEn || _tira != null))
            return;
        foreach (var c in _sucios)
            try
            {
                c.SaveToFile(false);
            }
            catch (Exception ex)
            {
                RLog.Warning($"[Panel] {c.Identifier}: {ex.Message}");
            }
        _sucios.Clear();
    }

    internal static List<Fila> De(string id)
    {
        if (_de.TryGetValue(id, out var l)) return l;
        _de[id] = l = new();
        try
        {
            var p = SettingsRegistry.GetEntry(id);
            if (p == null)
                return l;
            bool conTecla = Accesos.De(id).Any();
            var vistos = new HashSet<ConfigEntry>();
            foreach (var x in p.ConfigEntries)
            {
                var e = x.ConfigEntry;
                if (e == null || e.IsHidden || string.IsNullOrWhiteSpace(e.DisplayName) || !vistos.Add(e))
                    continue;
                var f = Leer(id, e);
                if (f != null && !(f.Que == Clase.Tecla && conTecla))
                    l.Add(f);
            }
        }
        catch (Exception ex) { RLog.Warning($"[Panel] settings of {id}: {ex.Message}"); }
        return l;
    }

    private static Fila Leer(string id, ConfigEntry e)
    {
        var v = e.BoxedValue;
        if (v == null)
            return null;
        var f = new Fila { E = e, De = id, Nombre = e.DisplayName ?? e.Identifier, Dice = e.Description ?? "" };
        f.Mirar();
        var u = Regex.Match(f.Nombre, @"\s*\(([^()]+)\)\s*$");
        if (u.Success)
        {
            string s = Unidad(u.Groups[1].Value);
            if (s != null)
            {
                f.Unidad = s;
                f.Nombre = f.Nombre[..u.Index];
            }
        }
        if (v is bool)
            f.Que = Clase.Interruptor;
        else if (v is int or float)
        {
            f.Que = Clase.Numero;
            f.Entero = v is int;
            f.Min = e.Min ?? 0;
            f.Max = e.Max ?? Mathf.Max(1, f.Valor * 4);
            float r = f.Max - f.Min, k = Mathf.Pow(10, Mathf.Floor(Mathf.Log10(Mathf.Max(r / 50f, .0001f))));
            f.Paso = 1;
            k = (float)Math.Round(k, 4);
            foreach (float q in new[] { 1f, 2f, 5f, 10f })
                if (q * k >= r / 50f - .00001f)
                {
                    f.Paso = (float)Math.Round(q * k, 4);
                    break;
                }
            if (f.Entero)
                f.Paso = 1;
            f.Reloj = f.Min == 0 && f.Max == 24 && !f.Entero;
            if (f.Reloj)
                f.Paso = .5f;
            f.Porciento = !f.Entero && f.Unidad == "" && f.Max <= 1.001f;
        }
        else if (v is KeyCode)
        {
            f.Que = Clase.Tecla;
            f.Acceso = new object[] { id, "cfg." + e.Identifier, (Func<string>)(() => f.Nombre), null, (Func<int>)(() => (int)(KeyCode)e.BoxedValue), (Action<int>)(k => f.Poner((object)(KeyCode)k)), 0, 0, true, false };
        }
        else if (v is Enum)
        {
            f.Que = Clase.Opciones;
            f.Valores = Enum.GetValues(v.GetType()).Cast<object>().ToArray();
            f.Rotulos = f.Valores.Select(x => Legible(x.ToString())).ToArray();
        }
        else if (v is string)
        {
            if (e.HasOptions)
            {
                f.Que = Clase.Opciones;
                f.Rotulos = e.Options.ToArray();
                f.Valores = f.Rotulos.Cast<object>().ToArray();
            }
            else
                f.Que = Clase.Texto;
        }
        else return null;
        return f;
    }

    private static string Unidad(string s) =>
        s.Trim().ToLowerInvariant() switch { "%" => " %", "m" or "metros" or "metres" or "meters" => " m", "s" or "segundos" or "seconds" => " s", "m/s" => " m/s", "cm" => " cm", "grados" or "degrees" => "°", _ => null };

    /// <summary>El interruptor propio del mod, si viene prendido de fábrica y lo apagaron.</summary>
    internal static Fila Apagado(string id) =>
        De(id).Find(f => f.Que == Clase.Interruptor
        && f.E.Identifier is ("activado" or "activada")
        && f.E is ConfigEntry<bool> b
        && b.DefaultValue
        && !b.Value);

    internal static bool Hay(string id) => De(id).Count > 0 || Accesos.De(id).Any() || Tarjetas(id).Any();
    private static IEnumerable<object[]> Tarjetas(string id) =>
        (AppDomain.CurrentDomain.GetData(Lista) as List<object[]> ?? new()).Where(x => (string)x[0] == id);

    internal static string Hoja(string id)
    {
        bool a = De(id).Count > 0, u = Accesos.De(id).Any() || Tarjetas(id).Any();
        return a && u ? T("Usar y ajustar", "Use & settings")
        : a ? T("Ajustes", "Settings")
        : T("Usar", "Use");
    }

    /// <summary>Lo que el buscador encuentra dentro de un mod: sus ajustes y sus botones.</summary>
    internal static bool Tiene(string id, Func<string, bool> va) =>
        De(id).Any(f => va(f.Nombre))
        || Armadas(id).Any(t => va(t.Titulo) || t.L.Any(b => va((string)b[1])));

    // ---------- los botones, vueltos a leer cada medio segundo ----------
    private static List<(string Clave, string Titulo, string Nota, List<object[]> L)> _tar = new();
    internal static void Armar(string id) =>
    _tar = Armadas(id);

    internal static List<(string Clave, string Titulo, string Nota, List<object[]> L)> Armadas(string id)
    {
        var r = new List<(string, string, string, List<object[]>)>();
        foreach (var x in Tarjetas(id))
            try
            {
                r.Add(((string)x[1], ((Func<string>)x[2])(), (x[4] as Func<string>)?.Invoke(), ((Func<List<object[]>>)x[3])()));
            }
            catch (Exception ex)
            {
                RLog.Warning($"[Panel] {id}.{x[1]}: {ex.Message}");
            }
        return r;
    }

    // ---------- escribir un nombre ----------
    private static Fila _escribe, _tira;
    private static string _texto = "";
    private static string _seguro;
    private static float _seguroHasta;
    internal static bool Escribiendo => _escribe != null;

    internal static void Teclear()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            _escribe = null;
            return;
        }
        foreach (char c in Input.inputString ?? "")
        {
            if (c == '\b')
            {
                if (_texto.Length > 0)
                    _texto = _texto[..^1];
            }
            else if (c is '\n' or '\r')
            {
                Dejar();
                return;
            }
            else if (!char.IsControl(c) && _texto.Length < 20)
                _texto += c;
        }
    }

    internal static void Soltar_() => Dejar();

    private static void Dejar()
    {
        var f = _escribe;
        _escribe = null;
        if (f == null)
            return;
        string s = _texto.Trim();
        if (s.Length > 0)
            f.Poner((object)s);
    }

    private static bool Seguro(string clave)
    {
        if (_seguro == clave && Time.unscaledTime < _seguroHasta)
        {
            _seguro = null;
            return true;
        }
        _seguro = clave;
        _seguroHasta = Time.unscaledTime + 4f;
        return false;
    }

    private static bool Pregunta(string clave) => _seguro == clave && Time.unscaledTime < _seguroHasta;

    // ---------- dibujo ----------
    private static GUIStyle _dice, _nom, _val;
    private static GUIStyle Dice =>
    _dice ??= new GUIStyle(Parrafo) { fontSize = 13 };
    private static GUIStyle Nom =>
    _nom ??= new GUIStyle(Texto) { fontStyle = FontStyle.Bold, fontSize = 15, clipping = TextClipping.Clip };
    private static GUIStyle Val =>
    _val ??= new GUIStyle(Derecha) { fontStyle = FontStyle.Bold, fontSize = 15 };

    /// <summary>Toda la hoja, desde «y». Devuelve hasta dónde llegó. «halla»: lo que se buscó, para resaltarlo.</summary>
    internal static float Dibujar(string id, float y, float w, float ver, string halla, Action<object[], Rect> acceso, Action<object[], Rect> tecla, Action<string, Action> lanza, bool apagado)
    {
        var e = Event.current;
        if (_tira != null)
        {
            if (!Input.GetMouseButton(0))
                _tira = null;
        }
        if (_escribe != null && e.type == EventType.MouseDown)
            Dejar();
        void Fila_(bool aqui)
        {
            foreach (var a in Accesos.De(id))
                if (Accesos.Aqui(a) == aqui)
                {
                    if (y > -40 && y < ver)
                        acceso(a, new Rect(0, y, w, 40));
                    y += 45;
                }
        }
        Fila_(false);
        if (_tar.Count > 0)
            y += 3;
        foreach (var t in _tar)
            y = Tarjeta_(id, t, y, w, ver, lanza, apagado) + 8;
        Fila_(true);
        var l = De(id);
        if (l.Count == 0)
            return y;
        y += 6;
        if (y > -40 && y < ver)
        {
            Di(new Rect(2, y, 400, 28), T("Ajustes", "Settings"), Nom, Color.white);
            Di(new Rect(84, y, w - 300, 28), T("Se guardan solos y se aplican al momento.", "They save themselves and apply right away."), Menor, Tenue);
            bool hay = l.Any(f => f.Cambiado), p = Pregunta("todo");
            if (hay
            && Boton(new Rect(w - 220, y, 220, 28), p
            ? T("¿Seguro? Pulsa otra vez", "Sure? Press again")
            : T("Dejarlos como venían", "Back to defaults"), true, p)
            && Seguro("todo"))
                foreach (var f in l)
                    if (f.Cambiado)
                        Fabrica(f);
        }
        y += 34;
        const float hu = 10;
        float an = (w - hu) / 2;
        for (int i = 0; i < l.Count; i += 2)
        {
            var a = l[i];
            var b = i + 1 < l.Count ? l[i + 1] : null;
            float al = Mathf.Max(Alto(a, an), b == null ? 0 : Alto(b, an));
            if (y + al > 0 && y < ver)
            {
                Una(a, new Rect(0, y, an, al), halla, tecla);
                if (b != null)
                    Una(b, new Rect(an + hu, y, an, al), halla, tecla);
            }
            y += al + hu;
        }
        return y;
    }

    /// <summary>A qué altura quedó el primer ajuste que tiene lo buscado, para bajar hasta él.</summary>
    internal static float Donde(string id, string halla, float w)
    {
        var l = De(id);
        int k = l.FindIndex(f => Manual.Llano(f.Nombre).Contains(halla));
        if (k < 0)
            return 0;
        float an = (w - 10) / 2, y = Accesos.De(id).Count() * 45 + 40;
        foreach (var t in _tar)
            y += AltoTarjeta(t, w) + 8;
        for (int i = 0; i + 1 < k; i += 2)
            y += Mathf.Max(Alto(l[i], an), i + 1 < l.Count ? Alto(l[i + 1], an) : 0) + 10;
        return Mathf.Max(0, y - 60);
    }

    /// <summary>A la derecha del nombre del mod: si algo está apagado lo dice y lo prende. Va ahí para que al apagarlo no se mueva nada de lo de abajo.</summary>
    internal static void Aviso(string id, Rect r, bool todos, Action prende)
    {
        var f = todos ? null : Apagado(id);
        if (!todos && f == null)
            return;
        Redonda(r, new Color(.200f, .095f, .150f));
        Di(new Rect(r.x + 14, r.y, r.width - 170, r.height), todos
        ? T("Todos los mods están apagados", "All mods are off")
        : T("Este mod está apagado", "This mod is off"), Texto, Claro);
        if (Boton(new Rect(r.xMax - 144, r.y + 4, 140, r.height - 8), todos ? T("Prenderlos", "Turn them on") : T("Prenderlo", "Turn it on"), true, true))
        {
            if (todos)
                prende();
            else
                f.Poner((object)true);
        }
    }

    private static void Fabrica(Fila f)
    {
        try
        {
            f.E.ResetToDefault();
            f.Mirar();
            Sucio(f.E);
        }
        catch (Exception ex)
        {
            RLog.Warning("[Panel] reset: " + ex.Message);
        }
    }

    private static float Alto(Fila f, float w)
    {
        if (f.Alto > 0 && f.Ancho == w)
            return f.Alto;
        f.Ancho = w;
        float d = string.IsNullOrEmpty(f.Dice) ? 0 : Dice.CalcHeight(new GUIContent(f.Dice), w - 28) + 2;
        return f.Alto = 40 + d + (f.Que is Clase.Numero ? 34 : f.Que is Clase.Opciones or Clase.Texto ? 40 : 0) + (d > 0 ? 6 : 0);
    }

    private static void Una(Fila f, Rect r, string halla, Action<object[], Rect> tecla)
    {
        var e = Event.current;
        bool enc = r.Contains(e.mousePosition);
        if (halla.Length > 0 && Manual.Llano(f.Nombre).Contains(halla))
            Brillo(new Rect(r.x - 2, r.y - 2, r.width + 4, r.height + 4));
        Redonda(r, enc ? new Color(.105f, .120f, .192f) : Tarjeta);
        float x = r.x + 14, der = r.xMax - 14, y = r.y + 8;
        float ocupa = f.Que switch { Clase.Interruptor => 48, Clase.Numero => 74, Clase.Tecla => 96, _ => 0 };
        if (f.Cambiado && Vuelve(new Rect(der - ocupa - 30, y, 24, 24)))
        {
            Fabrica(f);
            return;
        }
        Di(new Rect(x, y, der - x - ocupa - 34, 24), f.Nombre, Nom, Color.white);
        float yd = y + 28;
        if (!string.IsNullOrEmpty(f.Dice))
        {
            Di(new Rect(x, yd, r.width - 28, r.height), f.Dice, Dice, Tenue);
            yd = r.yMax;
        }
        float yc = r.yMax - 38;
        bool clic = enc && e.type == EventType.MouseDown && e.button == 0;
        switch (f.Que)
        {
            case Clase.Interruptor:
                {
                    bool va = (bool)f.E.BoxedValue;
                    Interruptor_(new Rect(der - 44, y, 44, 24), va, enc);
                    if (clic)
                    {
                        e.Use();
                        f.Poner((object)!va);
                    }
                    break;
                }
            case Clase.Numero:
                {
                    Di(new Rect(der - 74, y, 74, 24), f.Dicho, Val, Oro);
                    if (Boton(new Rect(x, yc + 2, 28, 26), "−", f.Valor > f.Min + .0001f))
                        f.Poner(f.Valor - f.Paso);
                    if (Boton(new Rect(der - 28, yc + 2, 28, 26), "+", f.Valor < f.Max - .0001f))
                        f.Poner(f.Valor + f.Paso);
                    var c = new Rect(x + 46, yc + 2, der - x - 92, 26);
                    if (e.type == EventType.MouseDown
                    && e.button == 0
                    && new Rect(c.x - 9, c.y, c.width + 18, c.height).Contains(e.mousePosition))
                    {
                        e.Use();
                        _tira = f;
                    }
                    if (_tira == f)
                        f.Poner(Mathf.Lerp(f.Min, f.Max, Mathf.Clamp01((e.mousePosition.x - c.x) / c.width)));
                    Deslizador(c, Mathf.InverseLerp(f.Min, f.Max, f.Valor), _tira == f || c.Contains(e.mousePosition));
                    break;
                }
            case Clase.Opciones:
                {
                    int n = f.Rotulos.Length, k = f.Cual;
                    float an = r.width - 28;
                    bool cabe = n <= 4 && f.Rotulos.Max(s => s.Length) * 9 + 18 < an / n;
                    if (cabe)
                    {
                        float w = (an - 6 * (n - 1)) / n;
                        for (int i = 0; i < n; i++)
                            if (Boton(new Rect(x + i * (w + 6), yc, w, 28), f.Rotulos[i], true, i == k) && i != k)
                                f.Poner(f.Valores[i]);
                    }
                    else
                    {
                        if (Boton(new Rect(x, yc, 34, 28), "‹", true))
                            f.Poner(f.Valores[(k + n - 1) % n]);
                        if (Boton(new Rect(der - 34, yc, 34, 28), "›", true))
                            f.Poner(f.Valores[(k + 1) % n]);
                        var c = new Rect(x + 40, yc, an - 80, 28);
                        Redonda(c, new Color(.110f, .125f, .205f));
                        Di(c, k < 0 ? "?" : f.Rotulos[k], Centro, Color.white);
                        if (k >= 0)
                            for (int i = 0; i < n; i++)
                                Caja(new Rect(c.center.x - n * 5 + i * 10 + 2, c.yMax - 4, 6, 2), i == k ? Oro : new Color(1, 1, 1, .15f));
                    }
                    break;
                }
            case Clase.Texto:
                {
                    bool es = _escribe == f;
                    var c = new Rect(x, yc, r.width - 28, 28);
                    if (es)
                        Brillo(new Rect(c.x - 2, c.y - 2, c.width + 4, c.height + 4));
                    Redonda(c, new Color(.110f, .125f, .205f));
                    Di(new Rect(c.x + 10, c.y, 220, 28), es ? _texto + (Time.unscaledTime % 1f < .5f ? "|" : "") : (string)f.E.BoxedValue, Texto, Color.white);
                    Di(new Rect(c.xMax - 230, c.y, 220, 28), es ? T("Enter guarda", "Enter saves") : T("Clic para cambiarlo", "Click to change it"), Derecha, Tenue);
                    if (clic && !es && c.Contains(e.mousePosition))
                    {
                        e.Use();
                        _escribe = f;
                        _texto = (string)f.E.BoxedValue ?? "";
                    }
                    break;
                }
            case Clase.Tecla: tecla(f.Acceso, new Rect(der - 90, y - 1, 90, 27)); break;
        }
    }

    /// <summary>La flecha que devuelve un ajuste a como venía. Solo sale si se cambió.</summary>
    private static bool Vuelve(Rect r)
    {
        bool enc = r.Contains(Event.current.mousePosition);
        Icono(new Rect(r.x + 3, r.y + 3, 18, 18), Iconos.De("_vuelve"), enc ? Color.white : Tenue);
        if (!enc || Event.current.type != EventType.MouseDown || Event.current.button != 0)
            return false;
        Event.current.Use();
        return true;
    }

    private static float AltoTarjeta((string Clave, string Titulo, string Nota, List<object[]> L) t, float w)
    {
        int n = t.L.Count(b => (int)b[0] == 0), s = t.L.Count - n, c = Columnas(n);
        return 40 + (string.IsNullOrEmpty(t.Nota) ? 0 : 22) + s * 38 + (n + c - 1) / c * 42 + 4;
    }

    private static int Columnas(int n) => n <= 4 ? Mathf.Max(3, n) : 4;

    private static float Tarjeta_(string id, (string Clave, string Titulo, string Nota, List<object[]> L) t, float y, float w, float ver, Action<string, Action> lanza, bool apagado)
    {
        float al = AltoTarjeta(t, w);
        if (y + al < 0 || y > ver)
            return y + al;
        Redonda(new Rect(0, y, w, al), Tarjeta);
        Raya(new Rect(12, y, 90, 2));
        Di(new Rect(14, y + 8, w - 28, 24), t.Titulo, Nom, Color.white);
        float fy = y + 38;
        if (!string.IsNullOrEmpty(t.Nota))
        {
            Di(new Rect(14, y + 32, w - 28, 20), t.Nota, Texto, Oro);
            fy += 22;
        }
        foreach (var b in t.L.ToArray())
            if ((int)b[0] == 1)
            {
                var v = (string[])b[3];
                Di(new Rect(14, fy, 120, 30), (string)b[1], Texto, Claro);
                for (int i = 0; i < v.Length; i++)
                    if (Boton(new Rect(140 + i * 158, fy, 150, 30), v[i], true, i == (int)b[4]))
                    {
                        ((Action<int>)b[2])(i);
                        Armar(id);
                    }
                fy += 38;
            }
        int n = t.L.Count(b => (int)b[0] == 0), c = Columnas(n), k = 0;
        float an = (w - 28 - 8 * (c - 1)) / c;
        foreach (var b in t.L.ToArray())
        {
            if ((int)b[0] != 0)
                continue;
            string cl = t.Clave + b[1];
            var seg = b[5] as string;
            bool pre = seg != null && Pregunta(cl);
            if (Boton(new Rect(14 + k % c * (an + 8), fy + k / c * 42, an, 34), pre ? seg : (string)b[1], (bool)b[3] && !apagado, (bool)b[4] || pre)
            && (seg == null || Seguro(cl)))
                lanza((string)b[1], (Action)b[2]);
            k++;
        }
        return y + al;
    }
#if PRUEBA
    internal static string Probar(string id, string cual, string v)
    {
        var f = De(id).Find(x => x.E.Identifier == cual);
        if (f == null)
            return "no está " + cual;
        string antes = f.E.BoxedValue.ToString();
        if (v == "fabrica")
            Fabrica(f);
        else if (f.Que == Clase.Interruptor)
            f.Poner((object)(v == "si"));
        else if (f.Que == Clase.Numero)
            f.Poner(float.Parse(v, System.Globalization.CultureInfo.InvariantCulture));
        else if (f.Que == Clase.Opciones)
            f.Poner(f.Valores[int.Parse(v)]);
        else if (f.Que == Clase.Texto)
            f.Poner((object)v);
        return $"{id}.{cual}: {antes} -> {f.E.BoxedValue} ({(f.Que == Clase.Numero ? f.Dicho : "")}) cambiado {f.Cambiado}";
    }

    internal static IEnumerable<string> Contar(string id)
    {
        foreach (var f in De(id))
            yield return $"{id}.{f.E.Identifier} {f.Que} «{f.Nombre}» = {(f.Que == Clase.Numero ? $"{f.Dicho} [{f.Min}..{f.Max} de {f.Paso}]"
            : f.Que == Clase.Opciones ? string.Join("/", f.Rotulos) + " #" + f.Cual
            : f.E.BoxedValue)}{(f.Cambiado ? " *" : "")}";
        foreach (var t in Armadas(id))
            yield return $"{id} BOTONES «{t.Titulo}» nota «{t.Nota}»: {string.Join(", ", t.L.Select(b => (string)b[1] + ((int)b[0] == 0 && !(bool)b[3] ? " (no)" : "")))}";
    }

    internal static string Oprimir(string id, int n, Action<string, Action> lanza)
    {
        var b = Armadas(id).SelectMany(t => t.L).Where(x => (int)x[0] == 0).ElementAt(n);
        if (!(bool)b[3])
            return b[1] + " no se puede ahora";
        lanza((string)b[1], (Action)b[2]);
        return "oprimido " + b[1];
    }
#endif
}
