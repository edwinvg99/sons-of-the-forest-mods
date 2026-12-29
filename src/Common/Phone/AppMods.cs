// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// El panel de F4 dentro del celular: la lista de los mods, los botones y ajustes de cada uno y su guía. Lee las mismas listas que el panel, así que un mod nuevo sale solo.
using System;
using System.Collections.Generic;
using System.Linq;
using RedLoader;
using UnityEngine;
using static Comun.Idioma;
using static Comun.Lienzo;
namespace Comun;

internal static class AppMods
{
    private sealed class R
    {
        internal string N, V, Ic;
        internal Action Izq;
        internal Ajustes.Fila F;
        internal bool Titulo, Puede = true, Viva;
        internal Color Tono = Oro;
    }

    /// <summary>Sin mod, la lista. Sin tema, la hoja del mod. Con tema, esa hoja de su guía.</summary>
    private static string _id;
    private static int _tema = -1, _sel, _selMod, _selHoja;
    private static float _baja, _alto, _prox;
    private static Ajustes.Fila _edita;
    private static List<R> _l = new();
    private static List<object[]> _guia = new();
    private static string _seguro;
    private static float _hasta;
    /// <summary>El mod que se está viendo, para abrirlo en el panel grande.</summary>
    internal static string Cual => _id;
    internal static void Crear() =>
        Telefono.Crear("mods", 5, () => T("Mods", "Mods", "模组"), "_ajustes", Pinta, null, null, null, Rueda, null, Izq, Der, Pie, () => Chino ? $"{Mods().Count} 个" : T($"{Mods().Count} activos", $"{Mods().Count} active"));

    /// <summary>Lo llama el teléfono en cada cuadro: los ajustes se guardan un momento después del último cambio, y ya mismo si se guardó el teléfono.</summary>
    internal static void Paso(bool abierta)
    {
        Ajustes.Guardar(!abierta);
        if (!abierta) _edita = null;
    }

    private static List<object[]> Mods() =>
        (AppDomain.CurrentDomain.GetData("edwingg.manual") as List<object[]> ?? new()).OrderBy(x => Tarjetas.Grupo((string)x[0])).ThenBy(x => Tarjetas.Puesto((string)x[0])).ThenBy(Nombre, StringComparer.CurrentCultureIgnoreCase).ToList();
    private static string Nombre(object[] m) =>
        Tarjetas.Nombre((string)m[0]) ?? ((Func<string>)m[1])();
    private static object[] Yo =>
    Mods().Find(m => (string)m[0] == _id);

    private static string[] Temas(object[] m)
    {
        try
        {
            return ((Func<string[]>)m[2])();
        }
        catch
        {
            return Array.Empty<string>();
        }
    }

    // ---------- los renglones ----------
    private static void Armar()
    {
        _prox = Time.unscaledTime + .5f;
        var l = new List<R>();
        var yo = _id == null ? null : Yo;
        if (yo == null)
        {
            _id = null;
            _tema = -1;
        }
        if (_id == null)
            foreach (var m in Mods())
            {
                string id = (string)m[0];
                l.Add(new R
                {
                    N = Nombre(m),
                    Ic = id,
                    Tono = Tarjetas.Tono(id),
                    V = Ajustes.Apagado(id) != null ? T("apagado", "off", "已关闭") : null,
                    Izq = () =>
                    {
                        _selMod = _sel;
                        _id = id;
                        _sel = 0;
                        _baja = 0;
                    }
                });
            }
        else if (_tema >= 0)
        {
            try
            {
                _guia = ((Func<int, List<object[]>>)yo[3])(_tema);
            }
            catch (Exception ex)
            {
                _guia = new();
                RLog.Warning($"[phone] guide of {_id}: {ex.Message}");
                _tema = -1;
            }
        }
        else
        {
            foreach (var a in Accesos.De(_id))
                if (!Accesos.Aqui(a) && Accesos.Corre(a) is { } corre)
                    l.Add(new R { N = Accesos.Nombre(a), V = T("Abrir", "Open", "打开"), Izq = () => Corre(corre) });
            foreach (var t in Ajustes.Armadas(_id))
            {
                l.Add(new R { Titulo = true, N = t.Titulo, V = t.Nota });
                foreach (var b in t.L)
                    if ((int)b[0] == 1)
                    {
                        var v = (string[])b[3];
                        int k = (int)b[4];
                        if (v.Length > 0)
                            l.Add(new R { N = (string)b[1], V = k >= 0 && k < v.Length ? v[k] : "?", Izq = () => ((Action<int>)b[2])((k + 1) % v.Length) });
                    }
                    else
                    {
                        string cl = t.Clave + b[1];
                        var seg = b[5] as string;
                        bool pre = seg != null && _seguro == cl && Time.unscaledTime < _hasta;
                        l.Add(new R
                        {
                            N = pre ? seg : (string)b[1],
                            Puede = (bool)b[3],
                            Viva = (bool)b[4] || pre,
                            Izq = () =>
                            {
                                if (seg != null && !pre)
                                {
                                    _seguro = cl;
                                    _hasta = Time.unscaledTime + 4;
                                    return;
                                }
                                _seguro = null;
                                Corre((Action)b[2]);
                            }
                        });
                    }
            }
            var aj = Ajustes.De(_id);
            if (aj.Count > 0)
                l.Add(new R { Titulo = true, N = T("Ajustes", "Settings") });
            foreach (var f in aj)
                l.Add(new R { N = f.Nombre, F = f, V = Valor(f), Izq = () => Toca(f) });
            var te = Temas(yo);
            if (te.Length > 0)
                l.Add(new R { Titulo = true, N = T("Guía", "Guide", "指南") });
            for (int i = 0; i < te.Length; i++)
            {
                int k = i;
                l.Add(new R
                {
                    N = te[i],
                    V = T("Leer", "Read", "阅读"),
                    Izq = () =>
                    {
                        _selHoja = _sel;
                        _tema = k;
                        _baja = 0;
                    }
                });
            }
        }
        _l = l;
        if (_l.Count == 0)
            _sel = 0;
        else
        {
            _sel = Mathf.Clamp(_sel, 0, _l.Count - 1);
            if (_l[_sel].Titulo)
                Mueve(1);
        }
    }

    private static string Valor(Ajustes.Fila f) =>
        f.Que switch { Ajustes.Clase.Interruptor => null, Ajustes.Clase.Numero => f.Dicho, Ajustes.Clase.Opciones => f.Cual is int k && k >= 0 ? f.Rotulos[k] : "?", Ajustes.Clase.Tecla => Manual.Tecla((KeyCode)f.E.BoxedValue), _ => f.E.BoxedValue as string };

    private static void Toca(Ajustes.Fila f)
    {
        if (f.Que == Ajustes.Clase.Interruptor)
            f.Poner((object)!(bool)f.E.BoxedValue);
        else if (f.Que == Ajustes.Clase.Opciones)
            f.Poner(f.Valores[(f.Cual + 1) % f.Valores.Length]);
        else if (f.Que == Ajustes.Clase.Numero)
            _edita = f;
        else if (AppDomain.CurrentDomain.GetData("edwingg.manual.ir") is Action<string, int> ir)
            ir(_id, -1);      // una tecla o un nombre se escriben en el panel grande
    }

    private static void Corre(Action a)
    {
        try
        {
            a();
        }
        catch (Exception ex)
        {
            RLog.Warning($"[phone] {_id}: {ex.Message}");
        }
    }

    // ---------- el ratón ----------
    private static void Mueve(int d)
    {
        for (int i = _sel + d; i >= 0 && i < _l.Count; i += d)
            if (!_l[i].Titulo)
            {
                _sel = i;
                return;
            }
        if (_l.Count > 0 && _l[_sel].Titulo)
        {
            int k = _l.FindIndex(x => !x.Titulo);
            if (k >= 0)
                _sel = k;
        }
    }

    private static void Rueda(int d)
    {
        if (_edita != null)
        {
            _edita.Poner(_edita.Valor + d * _edita.Paso);
            Armar();
        }
        else if (_tema >= 0)
            _baja = Mathf.Clamp(_baja - d * 90, 0, Mathf.Max(0, _alto));
        else
            Mueve(-d);
    }

    private static bool Izq()
    {
        if (_edita != null)
        {
            _edita = null;
            return true;
        }
        if (_tema >= 0)
            return true;
        if (_l.Count == 0)
            Armar();
        if (_sel < _l.Count && _l[_sel] is { Titulo: false, Puede: true } r)
        {
            r.Izq();
            Armar();
        }
        return true;
    }

    /// <summary>Un paso atrás. En la lista no queda a dónde volver: responde que no y el teléfono sale al menú.</summary>
    private static bool Der()
    {
        if (_edita != null)
            _edita = null;
        else if (_tema >= 0)
        {
            _tema = -1;
            _sel = _selHoja;
        }
        else if (_id != null)
        {
            _id = null;
            _sel = _selMod;
        }
        else
            return false;
        _baja = 0;
        Armar();
        return true;
    }

    private static string Pie() =>
        _edita != null ? T("Rueda: cambiar\nClic: listo", "Wheel: change\nClick: done", "滚轮：调整\n点击：完成")
        : _tema >= 0 ? T("Rueda: bajar\nClic derecho: volver (sostenido: grande)", "Wheel: scroll\nRight click: back (hold: enlarge)", "滚轮：滚动\n右键：返回（按住：放大）")
        : T("Rueda: moverse · Clic: escoger\nClic derecho: volver (sostenido: grande)", "Wheel: move · Click: choose\nRight click: back (hold: enlarge)", "滚轮：移动 · 左键：选择\n右键：返回（按住：放大）");

    // ---------- dibujo ----------
    private static GUIStyle _g, _n, _v, _p;
    private const float Fi = 70;

    private static void Pinta(float an, float al)
    {
        _g ??= new GUIStyle(Titulo) { fontSize = 28, clipping = TextClipping.Clip };
        _n ??= new GUIStyle(Texto) { fontSize = 24, fontStyle = FontStyle.Bold, wordWrap = true, clipping = TextClipping.Clip };
        _v ??= new GUIStyle(Derecha) { fontSize = 23, clipping = TextClipping.Clip };
        _p ??= new GUIStyle(Parrafo) { fontSize = 23 };
        if (Time.unscaledTime > _prox || _l.Count == 0 && _tema < 0)
            Armar();
        if (_id == null)
        {
            Todos(an, al);
            return;
        }
        float x = 16, w = an - 32, y0 = 0;
        if (_id != null)
        {
            var yo = Yo;
            if (yo == null)
                return;
            var tono = Tarjetas.Tono(_id);
            Redonda(new Rect(x, y0, 44, 44), tono);
            Icono(new Rect(x + 8, y0 + 8, 28, 28), Iconos.De(_id), Color.white);
            string t = Nombre(yo);
            if (_tema >= 0)
            {
                var te = Temas(yo);
                if (_tema < te.Length)
                    t = te[_tema];
            }
            Di(new Rect(x + 56, y0, w - 60, 44), t, _g, Color.white);
            y0 += 56;
        }
        if (_tema >= 0)
        {
            Guia(x, y0, w, al);
            return;
        }
        float arr = 0, tot = 0;
        for (int i = 0; i < _l.Count; i++)
        {
            if (i == _sel)
                arr = tot;
            tot += Alto(_l[i]);
        }
        float ver = al - y0 - 6;
        if (arr - Fi < _baja)
            _baja = Mathf.Max(0, arr - Fi);
        if (arr + 2 * Fi > _baja + ver)
            _baja = arr + 2 * Fi - ver;
        _baja = Mathf.Clamp(_baja, 0, Mathf.Max(0, tot - ver));
        float y = y0 - _baja;
        for (int i = 0; i < _l.Count; i++)
        {
            var f = _l[i];
            float h = Alto(f);
            if (y < y0 - 1 || y + h > al)
            {
                y += h;
                continue;
            }
            if (f.Titulo)
            {
                Di(new Rect(x + 2, y + 8, w, 28), f.N, _n, Oro);
                if (!string.IsNullOrEmpty(f.V))
                    Di(new Rect(x + 2, y + 36, w, 26), f.V, _p, Cartas.Suave);
                y += h;
                continue;
            }
            var r = new Rect(x, y, w, Fi - 8);
            bool si = i == _sel, ed = f.F != null && f.F == _edita;
            Cartas.Carta(r, si);
            if (f.Viva && !si)
                Caja(new Rect(r.x, r.y + 8, 4, r.height - 16), Oro);
            float nx = r.x + 14;
            if (f.Ic != null)
            {
                Icono(new Rect(nx, r.y + 16, 30, 30), Iconos.De(f.Ic), si ? Color.white : f.Tono);
                nx += 44;
            }
            bool pr = f.F?.Que == Ajustes.Clase.Interruptor;
            float vw = pr ? 60
            : string.IsNullOrEmpty(f.V) ? 0
            : Mathf.Min(w * .45f, _v.CalcSize(new GUIContent(f.V)).x + 8);
            Di(new Rect(nx, r.y, r.xMax - nx - vw - 20, r.height), f.N, _n, !f.Puede ? Tenue : si ? Color.white : Claro);
            if (pr)
                Interruptor_(new Rect(r.xMax - 58, r.y + 19, 44, 24), (bool)f.F.E.BoxedValue, si);
            else if (vw > 0)
                Di(new Rect(r.xMax - vw - 14, r.y, vw, r.height), f.V, _v, ed || si ? Color.white : Cartas.Suave);
            if (ed)
            {
                Caja(new Rect(r.x + 10, r.yMax - 8, r.width - 20, 5), new Color(0, 0, 0, .4f));
                Caja(new Rect(r.x + 10, r.yMax - 8, (r.width - 20) * Mathf.InverseLerp(f.F.Min, f.F.Max, f.F.Valor), 5), Color.white);
            }
            y += h;
        }
        if (tot > ver)
        {
            float q = ver * ver / tot;
            Caja(new Rect(an - 7, y0 + (ver - q) * (_baja / (tot - ver)), 4, q), Oro);
        }
    }

    /// <summary>Todos los mods, en tarjetas con su icono y su nombre.</summary>
    private static int _fila;

    private static void Todos(float an, float al)
    {
        const float Al = 92;
        int col = Cartas.Columnas(an, 220), ve = Mathf.Max(1, (int)((al - 4 + Cartas.G) / (Al + Cartas.G))), f = _sel / col;
        _fila = Mathf.Clamp(_fila, f - ve + 1, f);
        Cartas.Rejilla(an, 0, al, _l.Count, 220, Al, ref _fila, out _, (i, r) =>
        {
            var m = _l[i];
            bool si = i == _sel;
            Cartas.Carta(r, si);
            var q = new Rect(r.x + 14, r.y + 16, 60, 60);
            Redonda(q, Color.Lerp(m.Tono, Color.black, m.V != null ? .55f : .12f), true);
            Icono(new Rect(q.x + 11, q.y + 11, 38, 38), Iconos.De(m.Ic), Color.white);
            float x = q.xMax + 12, w = r.xMax - x - 8;
            bool no = m.V != null;
            Di(new Rect(x, r.y + (no ? 6 : 8), w, no ? 50 : Al - 16), m.N, _n, si ? Color.white : Claro);
            if (no)
                Di(new Rect(x, r.y + 58, w, 24), m.V, Cartas.Chica, Cartas.Suave);
        });
    }

    private static float Alto(R r) => !r.Titulo ? Fi : string.IsNullOrEmpty(r.V) ? 44 : 72;

    private static string Cosas(string q, object o)
    {
        if (o is not int[] a || a.Length < 2)
            return "";
        var s = new List<string>();
        for (int i = 0; i + 1 < a.Length; i += 2)
            s.Add($"{a[i + 1]} {Manual.Nom(a[i])}");
        return "\n" + q + ": " + string.Join(", ", s);
    }

    private static void Guia(float x, float y0, float w, float al)
    {
        float y = y0 - _baja;
        foreach (var f in _guia)
        {
            string ti = (f[3] is string k ? "[" + k + "]  " : "") + f[0] + ((int)f[4] == 1 ? "  ✓" : ""), tx = ((string)f[1] ?? "") + Cosas(T("Pide", "Needs", "需要"), f[5]) + Cosas(T("Da", "Gives", "获得"), f[6]);
            tx = tx.TrimStart('\n');
            float a = _n.CalcHeight(new GUIContent(ti), w - 28), b = tx.Length == 0 ? 0 : _p.CalcHeight(new GUIContent(tx), w - 28), h = a + b + 22;
            if (y + h > y0 && y < al)
            {
                Cartas.Carta(new Rect(x, y, w, h - 8));
                Di(new Rect(x + 14, y + 7, w - 28, a), ti, _n, Color.white);
                if (b > 0)
                    Di(new Rect(x + 14, y + 7 + a, w - 28, b), tx, _p, Claro);
            }
            y += h;
        }
        _alto = y + _baja - al + 10;
        Caja(new Rect(0, -6, w + 32, y0 + 2), new Color(.047f, .054f, .110f, 1));
        var yo = Yo;
        if (yo == null)
            return;
        var te = Temas(yo);
        Redonda(new Rect(x, 0, 44, 44), Tarjetas.Tono(_id));
        Icono(new Rect(x + 8, 8, 28, 28), Iconos.De(_id), Color.white);
        Di(new Rect(x + 56, 0, w - 60, 44), _tema < te.Length ? te[_tema] : "", _g, Color.white);
    }
}
