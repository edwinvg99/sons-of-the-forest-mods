// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// Lo que se lee con solo mirar un aparato, sin abrirlo: qué es, cómo está, cuánto tiene, qué hay adentro y qué hace la tecla.
using System;
using System.Collections.Generic;
using System.Linq;
using Comun;
using UnityEngine;
using static Comun.Idioma;
using static Comun.Lienzo;
namespace Ingenieria;

internal static partial class Ventana
{
    /// <summary>Lo que queda delante de la mira de verdad: la caja del aparato, no su centro. Devuelve a qué distancia está, o -1.</summary>
    private static float Apunta(Puesta o, Vector3 cp, Vector3 cf)
    {
        if (!Obra.Cajas.TryGetValue(o.Tipo, out var caja))
            return -1;
        var t = o.transform;
        var p = t.InverseTransformPoint(cp);
        if (Obra.EnPared(o.Tipo))
        {
            p.y += caja.y / 2;
            p.z -= caja.z / 2;
        }
        var d = t.InverseTransformDirection(cf);
        float de = 0, a = 3.4f;
        for (int i = 0; i < 3; i++)
        {
            float lo = i == 1 ? 0 : -caja[i] / 2, hi = i == 1 ? caja.y : caja[i] / 2;
            if (Mathf.Abs(d[i]) < .0001f)
            {
                if (p[i] < lo || p[i] > hi)
                    return -1;
                continue;
            }
            float x = (lo - p[i]) / d[i], y = (hi - p[i]) / d[i];
            if (x > y)
                (x, y) = (y, x);
            de = Mathf.Max(de, x);
            a = Mathf.Min(a, y);
            if (de > a)
                return -1;
        }
        return de;
    }

    private static Puesta _leido;
    private static float _proxLee;
    private static string _nom, _est;
    private static Color _tono;
    private static readonly List<(string Que, float Cuanto, string Dice, Color Color)> _datos = new();
    private static readonly List<(int Id, string Que, string Dice, bool Sale)> _cosas = new();
    private static readonly List<string> _hace = new();
    private static string _mas;
    private static readonly Color Lila = new(.66f, .60f, 1f), Celeste = new(.42f, .68f, 1f);

    /// <summary>Los datos se arman dos veces por segundo, no en cada cuadro.</summary>
    private static void Lee(Puesta p, float t)
    {
        if (p == _leido && t < _proxLee)
            return;
        bool nuevo = p != _leido;
        _leido = p;
        _proxLee = t + .4f;
        var a = p.A;
        if (a.Guarda && !Inge.Mando && (nuevo || t > _proxCont))
        {
            _proxCont = t + 1f;
            Inge.Pedir(Pide.Contenido, a, null, b =>
            {
                if (b != null)
                {
                    Motor.LeerContenido(a, b);
                    _proxLee = 0;
                }
            });
        }
        _nom = Obra.Nombre(a.Tipo);
        _tono = De(a);
        _est = a.EsAlmacen ? null : Como(a);
        _datos.Clear();
        _cosas.Clear();
        _hace.Clear();
        _mas = null;
        string k = Manual.Tecla(Config.Tecla.Value);
        string W(float v) => $"{v:F0} W";
        void Lista(SortedDictionary<int, int> d, bool sale, int max)
        {
            foreach (var x in d.OrderByDescending(x => x.Value).Take(max))
                _cosas.Add((x.Key, Modelos.Nombre(x.Key), x.Value.ToString("N0"), sale));
            if (d.Count > max)
                _mas = Chino ? $"还有 {d.Count - max} 种" : T($"y {d.Count - max} más", $"and {d.Count - max} more");
        }
        if (a.EsAlmacen)
        {
            int hay = Motor.Suma(a.Entra), cabe = Motor.Tope(a.Tipo);
            float v = hay / (float)cabe;
            _datos.Add((T("Guardado", "Stored", "已存放"), v, $"{hay} / {cabe}", v >= 1 ? Lienzo.Rojo : v > .85f ? Lila : Celeste));
            _tono = Oro;
            Lista(a.Entra, false, 6);
            if (hay == 0)
                _est = T("Vacío", "Empty", "空的");
            else if (hay >= cabe)
                _est = T("Está lleno", "It is full", "已满");
            if (a.Elige != 0) _datos.Add((T("Solo recibe", "Only takes", "仅接收"), -1, Modelos.Nombre(a.Elige), Lila));
        }
        else if (a.EsMaquina)
        {
            if (a.Cola.Count > 0)
            {
                if (!a.Termino)
                {
                    var pe = a.Cola[a.Va];
                    _datos.Add((Chino
                    ? $"订单 {a.Va + 1}/{a.Cola.Count}"
                    : T($"Pedido {a.Va + 1}/{a.Cola.Count}", $"Order {a.Va + 1}/{a.Cola.Count}"), a.Hechas / (float)pe.N, $"{a.Hechas}/{pe.N}", Lila));
                    _datos.Add((T("Fabrica", "Makes", "制作"), -1, Modelos.Nombre(pe.Da), Lila));
                }
            }
            else if (a.Tipo == Tipo.Ensambladora && a.Elige > 0)
            {
                int n = 0;
                foreach (var r in Inge.M.Recetas)
                    if (r.Maq == a.Tipo && ++n == a.Elige)
                        _datos.Add((T("Fabrica", "Makes", "制作"), -1, Modelos.Nombre(r.Sale[0].Id), Lila));
            }
            _datos.Add((T("Avance", "Progress", "进度"), a.Avance, $"{a.Avance * 100:F0} %", Celeste));
            Lista(a.Entra, false, 3);
            Lista(a.Sale, true, 3);
        }
        else if (a.EsCamara)
        {
            _datos.Add((T("Vista", "View", "视图"), -1, Camaras.DeVista(Camaras.Vista(a)), Celeste));
            _datos.Add(("Zoom", -1, Camaras.DeZoom(a), Lila));
        }
        else if (a.EsCinta)
        {
            bool va = false;
            for (int j = 0; j < a.Salidas; j++)
                va |= a.Hacia[j] != null || a.EstA[j] != null;
            if (!va)
                _datos.Add((T("Al final", "At the end", "末端"), -1, T("no hay nada", "nothing there", "没有连接"), Lienzo.Rojo));
            if (a.Tipo == Tipo.Clasificador)
            {
                foreach (int j in new[] { 0, 1, 2, 3 }.OrderBy(j => Orden_(a, j)))
                    if (!a.Mete(j) && Motor.De_(a, j) is { Count: > 0 } pa)
                        _datos.Add((Lado(a, j), -1, Modelos.Nombre(pa[0]) + (pa.Count > 1 ? " +" + (pa.Count - 1) : ""), Tonos_[j]));
            }
            else if (a.Elige != 0)
                _datos.Add((T("Solo lleva", "Only carries", "仅运送"), -1, Modelos.Nombre(a.Elige), Lila));
            foreach (var g in a.Lleva.GroupBy(b => b.Item).Take(3))
                _cosas.Add((g.Key, Modelos.Nombre(g.Key), g.Count().ToString(), false));
        }
        else if (a.Tipo is Tipo.Generador or Tipo.Bateria)
        {
            _datos.Add((a.Tipo == Tipo.Bateria ? T("Carga", "Charge", "电量") : T("Leña", "Fuel", "燃料"), a.Nivel, $"{a.Nivel * 100:F0} %", a.Nivel < .2f ? Lienzo.Rojo : a.Nivel < .5f ? Lila : Celeste));
            _est = !a.Activo ? T("Apagado", "Off")
            : a.Tipo == Tipo.Generador ? a.Nivel > 0 ? T("Prendido", "On") : T("Sin leña", "Out of fuel")
            : T("Conectado", "Connected");
        }
        if (!a.EsAlmacen && a.Red != 0 && Inge.M.Redes.TryGetValue(a.Red, out var red))
        {
            float da = red.Da, pide = red.Pide;
            _datos.Add((T("Red", "Grid", "电网"), da < 1 ? 0 : Mathf.Clamp01(pide / da), $"{pide:F0} / {W(da)}", red.Falta ? Lienzo.Rojo : Verde));
        }
        if (a.Mejora)
            _datos.Add((T("Mejora", "Upgrade"), -1, Ventana.Mejora_(a.Tipo), Celeste));
        float g_ = Motor.Gasta(a);
        if (g_ > 0)
            _datos.Add((T("Gasta", "Uses", "耗电"), -1, W(g_), Claro));
        if (a.Grupo > 0)
            _datos.Add((T("Grupo", "Group", "分组"), -1, Nombre_(a.Grupo) + (a.Manda < 0 ? ""
            : a.Manda == 1 ? T(": señal prende", ": signal on", "：信号开启")
            : T(": señal apaga", ": signal off", "：信号关闭")), Letra(a.Grupo)));
        if (a.DaSeñal)
            foreach (var g in a.Reglas)
                _datos.Add((T("Señal", "Signal", "信号"), -1, Dicho(g), g.Cumple ? Letra(g.A - Dest.GrupoA + 1) : Tenue));
        string sos = Chino ? $"按住 [{k}]：" : T($"Sostén [{k}]: ", $"Hold [{k}]: "), pul = $"[{k}] ";
        if (Toca(a.Tipo))
        {
            _hace.Add(a.Manda >= 0
            ? a.Tipo == Tipo.Compuerta ? (Chino
            ? $"由{Tono_(a.Grupo)}控制"
            : T($"La maneja el mando {Tono_(a.Grupo).ToLower()} ({Nombre_(a.Grupo)})", $"Run by the {Tono_(a.Grupo).ToLower()} control ({Nombre_(a.Grupo)})")) : T("Ahora lo manda la red", "The network runs it now", "目前由电网控制")
            : pul + Verbo(a));
            _hace.Add(sos + (a.EsMando ? T("elegir el color", "choose the colour", "选择颜色")
            : a.Tipo == Tipo.Compuerta ? T("elegir qué pasa y su color", "choose what passes and its colour", "选择放行物品和颜色")
            : T("elegir qué corta", "choose what it cuts", "选择切断对象")));
        }
        else
        {
            _hace.Add(pul + T("Abrir", "Open"));
            if (a.SeApaga)
                _hace.Add(a.Manda >= 0
                ? T("Ahora lo manda la red", "The network runs it now", "目前由电网控制")
                : sos + (a.Prende ? T("apagar", "turn off") : T("prender", "turn on")));
        }
    }

    private static void Letrero(Puesta p, float an, float al)
    {
        Lee(p, Time.unscaledTime);
        const float w = 372, m = 18, u = w - 2 * m;
        float h = 50 + (_est != null ? 24 : 0) + _datos.Count * 28 + (_cosas.Count > 0 ? 10 + _cosas.Count * 30 : 0) + (_mas != null ? 22 : 0) + 14 + _hace.Count * 24 + 8, x = Mathf.Min(an / 2 + 130, an - w - 12), y = Mathf.Clamp(al * .5f - h * .42f, 12, al - h - 12);
        Caja(new Rect(x, y, w, h), new Color(.040f, .046f, .086f, .84f));
        Caja(new Rect(x, y, 4, h), _tono);
        x += m;
        float z = y + 9;
        DiS(new Rect(x, z, u, 32), _nom, Titulo, Oro);
        z += 37;
        if (_est != null)
        {
            DiS(new Rect(x, z, u, 22), _est, Texto, _tono);
            z += 24;
        }
        foreach (var d in _datos)
        {
            bool barra = d.Cuanto >= 0;
            DiS(new Rect(x, z, 118, 28), d.Que, Texto, Claro);
            if (barra)
                Barra(new Rect(x + 112, z + 9, 118, 10), d.Cuanto, d.Color);
            DiS(new Rect(x + (barra ? 232 : 112), z, u - (barra ? 232 : 112), 28), d.Dice, Derecha, d.Color);
            z += 28;
        }
        if (_cosas.Count > 0)
        {
            z += 4;
            Caja(new Rect(x, z, u, 1), new Color(1, 1, 1, .16f));
            z += 6;
            foreach (var c in _cosas)
            {
                Icono(new Rect(x, z + 1, 28, 28), Icon(c.Id), Color.white);
                DiS(new Rect(x + 38, z, u - 110, 30), c.Sale ? "→ " + c.Que : c.Que, Texto, c.Sale ? Verde : Color.white);
                DiS(new Rect(x + u - 80, z, 80, 30), c.Dice, Derecha, c.Sale ? Verde : Color.white);
                z += 30;
            }
        }
        if (_mas != null)
        {
            DiS(new Rect(x + 38, z, u - 38, 20), _mas, Menor, Tenue);
            z += 22;
        }
        z += 6;
        Caja(new Rect(x, z, u, 1), new Color(1, 1, 1, .22f));
        z += 7;
        foreach (var t in _hace)
        {
            DiS(new Rect(x, z, u, 24), t, Texto, Claro);
            z += 24;
        }
    }
}
