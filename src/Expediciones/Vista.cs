// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// Lo que se ve: las cosas puestas en la isla, la marca que guía, el cuadro del encargo, el letrero de la tecla y los avisos grandes.
using System;
using System.Collections.Generic;
using Comun;
using RedLoader;
using SonsSdk;
using TheForest.Utils;
using UnityEngine;
using static Comun.Idioma;
using static Comun.Lienzo;
namespace Expediciones;

public class Pantalla : MonoBehaviour
{
    public Pantalla(IntPtr p) : base(p) { }

    private void OnGUI()
    {
        if (Event.current.type == EventType.Repaint
        || Ventana.Abierta && Event.current.type == EventType.MouseDown)
#if PRUEBA
            Reloj.Mide("panel", Vista.Dibujar);
#else
        Vista.Dibujar();
#endif
    }
}
internal static class Vista
{
    private sealed class Puesto
    {
        internal GameObject G;
        internal Vector3 P;
        internal Cosa C;
        internal float Nacio;
        internal bool Sigue;
    }

    private static readonly Dictionary<(ushort, Cosa, float, float), Puesto> _p = new();
    private static Pantalla _pan;
    // lo que toca con la tecla
    private static Encargo _e;
    private static int _i = -1;
    private static float _lleva, _dura;
    private static string _que;
    private static readonly Dictionary<int, float> _pedido = new();
    private static bool _espera;

    internal static void Olvidar()
    {
        foreach (var p in _p.Values)
            if (p.G != null)
                UnityEngine.Object.Destroy(p.G);
        _p.Clear();
        _e = null;
        _i = -1;
        _cartel = null;
        _premio = null;
        _pedido.Clear();
        _lineas.Clear();
        _marcas.Clear();
        if (_pan != null)
            _pan.enabled = false;
    }

    private static void Prender(bool si)
    {
        if (_pan == null)
        {
            if (!si)
                return;
            var g = new GameObject("ExpePantalla") { hideFlags = HideFlags.HideAndDontSave };
            UnityEngine.Object.DontDestroyOnLoad(g);
            _pan = g.AddComponent<Pantalla>();
            _pan.useGUILayout = false;
        }
        if (_pan.enabled != si)
            _pan.enabled = si;
    }

    // ---------- lo que hay en cada punto ----------
    private static bool SeVe(Etapa e) => e.Cosa != Cosa.Nada && e.Puntos.Count > 0;

    internal static void Turno(float t)
    {
        var y = LocalPlayer.Transform;
        if (y == null)
            return;
        foreach (var p in _p.Values)
            p.Sigue = false;
        _lineas.Clear();
        _marcas.Clear();
        Encargo cual = null;
        int cu = -1;
        float mejor = 3.4f;
        foreach (var o in Expe.M.Activas.ToArray())
        {
            var e = o.Ahora;
            if (e == null)
                continue;
            var mio = new Linea { Titulo = Textos.Titulo(o), Texto = Textos.Paso(o, e), Quedan = o.Quedan, Hasta = t + o.Quedan, Estrellas = o.Estrellas };
            _lineas.Add(mio);
            for (int i = 0; i < e.Puntos.Count; i++)
                if (SeVe(e) && (e.Pista == 0 || i == 1) && ((e.Hechos >> i & 1) == 0 || e.Cosa == Cosa.Bandera))
                    Mostrar(o, e, i, y.position, t);
            Seguir(o, e, y, t, ref cual, ref cu, ref mejor, mio);
        }
        List<(ushort, Cosa, float, float)> fuera = null;
        foreach (var k in _p)
            if (!k.Value.Sigue)
                (fuera ??= new()).Add(k.Key);
        if (fuera != null)
            foreach (var k in fuera)
            {
                if (_p[k].G != null)
                    UnityEngine.Object.Destroy(_p[k].G);
                _p.Remove(k);
            }
        if (cual != _e || cu != _i)
        {
            _e = cual;
            _i = cu;
            _lleva = 0;
            if (cual != null)
            {
                _que = Textos.Tecla(cual.Ahora);
                _dura = Mathf.Max(.5f, cual.Ahora.Segundos);
            }
        }
        Prender(Ventana.Abierta
        || _lineas.Count > 0 && (Config.Panel.Value || Config.Marcas.Value)
        || _e != null
        || _cartel != null
        || _premio != null
        || Cerca);
    }

    internal static bool Cerca;

    private static void Mostrar(Encargo o, Etapa e, int i, Vector3 y, float t)
    {
        var pt = e.Puntos[i];
        bool puesta = (e.Hechos >> i & 1) != 0;
        if (e.Cosa == Cosa.Bandera && !puesta && pt.Dist(y.x, y.z) > 30f)
            return;
        var k = (o.Num, e.Cosa, pt.X, pt.Z);
        float d = pt.Dist(y.x, y.z);
        if (!_p.TryGetValue(k, out var p))
        {
            if (d > 140f)
                return;
            var donde = Expe.Donde(pt);
            if (!Expe.Listo(pt))
                return;
            p = new Puesto { C = e.Cosa, P = donde, Nacio = t };
            try
            {
                p.G = Cosas.Hacer(e.Cosa, p.P, o.Num * 57 + i * 31);
            }
            catch (Exception ex)
            {
                RLog.Warning($"[Expe] {e.Cosa}: {ex}");
            }
            _p[k] = p;
        }
        else if (d > 170f)
            return;
        p.Sigue = true;
        if (p.G == null)
            return;
        if (e.Cosa == Cosa.Bandera)
        {
            var b = p.G.transform.Find("Bandera");
            if (b != null && b.gameObject.activeSelf != puesta)
                b.gameObject.SetActive(puesta);
        }
        if (e.Cosa == Cosa.Baliza)
        {
            var l = p.G.transform.Find("Luz");
            bool on = e.Que == Que.Defender;
            if (l != null && l.gameObject.activeSelf != on)
                l.gameObject.SetActive(on);
        }
    }

    /// <summary>El suministro baja del cielo.</summary>
    private static void Caer(float t)
    {
        foreach (var p in _p.Values)
            if (p.C == Cosa.Caida && p.G != null)
            {
                float a = Mathf.Clamp01((t - p.Nacio) / 11f);
                p.G.transform.position = p.P + Vector3.up * (1 - a) * (1 - a * .3f) * 90f;
            }
    }

    // ---------- avanzar ----------
    private static void Punto(Encargo o, int i, float t)
    {
        int k = o.Num * 256 + o.Etapa * 16 + i;
        if (_pedido.TryGetValue(k, out float a) && t - a < 2f)
            return;
        _pedido[k] = t;
        Expe.Pedir(Pide.Punto, o.Num, o.Etapa, i, null);
    }

    /// <summary>La zona de búsqueda no está centrada en lo que se busca.</summary>
    internal static (float X, float Z, float R) Zona(Encargo o, Etapa e)
    {
        var p = e.Puntos[0];
        float r = e.Radio * Talentos.Busca, a = o.Num * 2.399f, d = r * (.25f + .5f * (o.Num * 37 % 100) / 100f);
        return (p.X + Mathf.Cos(a) * d, p.Z + Mathf.Sin(a) * d, r);
    }

    private static void Seguir(Encargo o, Etapa e, Transform y, float t, ref Encargo cual, ref int cu, ref float mejor, Linea li)
    {
        var q = y.position;
#if PRUEBA
        if (Traza > 0)
        {
            Traza--;
            Ordenes.Dice($"seguir {e.Que} radio {e.Radio} tableros {string.Join("/", Expe.Tableros)} yo {q} pedidos {string.Join(" ", _pedido)} t {t}");
        }
#endif
        switch (e.Que)
        {
            case Que.Ir:
                {
                    var c = Expe.Donde(e.Puntos[0]);
                    if (Vector2.Distance(new(q.x, q.z), new(c.x, c.z)) < e.Radio
                    && (!e.Puntos[0].Fijo || Mathf.Abs(q.y - c.y) < 20f))
                        Punto(o, 0, t);
                    else
                        Marca(c, li.Titulo);
                    break;
                }
            case Que.Buscar:
                if (e.Pista > 0 && e.Puntos.Count > 1)
                {
                    var a = e.Puntos[0];
                    var b = e.Puntos[1];
                    float d = b.Dist(q.x, q.z);
                    if (d < 5f + 3f * Expe.M.Nivel[5])
                    {
                        Punto(o, 1, t);
                        break;
                    }
                    float da = a.Dist(q.x, q.z);
                    Marca(new Vector3(a.X, Expe.Alto(a.X, a.Z), a.Z), T("Punto de partida", "Starting point"));
                    if (da < 400f)
                        li.Nota = (Comun.Idioma.Chino
                        ? $"目标点在{Textos.Rumbo(q.x - a.X, q.z - a.Z)}方向 {da:F0} 米处"
                        : T($"Estás a {da:F0} m del punto, {Textos.Rumbo(q.x - a.X, q.z - a.Z)}", $"You are {da:F0} m from the point, to the {Textos.Rumbo(q.x - a.X, q.z - a.Z)}"));
                }
                else
                {
                    var z = Zona(o, e);
                    float d = Mathf.Sqrt((q.x - z.X) * (q.x - z.X) + (q.z - z.Z) * (q.z - z.Z));
                    if (e.Puntos[0].Dist(q.x, q.z) < 9f)
                        Punto(o, 0, t);
                    else if (d < z.R)
                        li.Nota = (Comun.Idioma.Chino
                        ? $"就在附近：在 {z.R:F0} 米范围内搜索"
                        : T($"Está por aquí: busca a menos de {z.R:F0} m a la redonda", $"It is around here: search within {z.R:F0} m"));
                    else
                        Marca(new Vector3(z.X, Expe.Alto(z.X, z.Z), z.Z), li.Titulo);
                }
                break;
            case Que.Usar:
            case Que.Juntar:
                for (int i = 0; i < e.Puntos.Count; i++)
                {
                    if ((e.Hechos >> i & 1) != 0)
                        continue;
                    var c = Expe.Donde(e.Puntos[i]);
                    float d = Vector3.Distance(q + Vector3.up * .6f, c + Vector3.up * .6f);
                    bool cayendo = e.Cosa == Cosa.Caida
                    && _p.TryGetValue((o.Num, e.Cosa, e.Puntos[i].X, e.Puntos[i].Z), out var pp)
                    && t - pp.Nacio < 11f;
                    if (d < mejor
                    && !cayendo
                    && (d < 1.6f
                    || Vector3.Angle(LocalPlayer.MainCamTr.forward, c + Vector3.up * .5f - LocalPlayer.MainCamTr.position) < 40f))
                    {
                        mejor = d;
                        cual = o;
                        cu = i;
                    }
                    if (e.Cosa == Cosa.Placa)
                    {
                        if (d < 32f)
                            Marca(c + Vector3.up * .3f, T("Placa", "Tag"));
                        else if (i == 0 || d < 90f)
                            li.Nota = T("Busca por la zona: las placas brillan al acercarte", "Search the area: tags show up when you get close");
                        if (d > 90f && _marcas.Count == 0)
                            Marca(c, li.Titulo);
                    }
                    else
                        Marca(c + Vector3.up * 1.2f, e.Que == Que.Juntar ? T("Punto", "Point") : li.Titulo);
                }
                break;
            case Que.Matar:
            case Que.Defender:
                {
                    var c = Expe.Donde(e.Puntos[0]);
                    if (e.Que == Que.Matar && Expe.HayRastro(o.Num))
                        foreach (var x in Expe.Rastro)
                            Marca(x, T("Enemigo", "Enemy"));
                    else if (Vector3.Distance(q, c) > 22f)
                        Marca(c + Vector3.up * 2f, li.Titulo);
                    break;
                }
            case Que.Entregar:
            case Que.Volver:
                {
                    Vector3 m = default;
                    float d = float.MaxValue;
                    foreach (var b in Expe.Tableros)
                    {
                        float x = Vector3.Distance(b, q);
                        if (x < d)
                        {
                            d = x;
                            m = b;
                        }
                    }
                    if (d < e.Radio && e.Que == Que.Volver)
                        Punto(o, 0, t);
                    else if (d < float.MaxValue && d > 10f)
                        Marca(m + Vector3.up * 1.8f, T("Tablero", "Board"));
                    else if (d < 10f && e.Que == Que.Entregar)
                        li.Nota = T("Entrégalo desde el tablero", "Deliver it from the board");
                    break;
                }
        }
    }

    /// <summary>Cada cuadro, solo si hay algo al alcance.</summary>
    internal static void Paso(float t)
    {
        if (_p.Count > 0)
            Caer(t);
        if (_cartel != null && t > _cartelHasta)
            _cartel = null;
        if (_premio != null && t > _premioHasta)
            _premio = null;
        if (_e == null || Ventana.Abierta)
        {
            _lleva = 0;
            return;
        }
        if (!_espera
            && (Forzar || Input.GetKey(Config.TeclaUsar.Value) && Cursor.lockState == CursorLockMode.Locked))
        {
            _lleva += Time.deltaTime;
            if (_lleva < _dura)
                return;
            _lleva = 0;
            _espera = true;
            Expe.Pedir(Pide.Punto, _e.Num, _e.Etapa, _i, _ => _espera = false);
            Sonar(_e.Ahora);
        }
        else
            _lleva = Mathf.Max(0, _lleva - Time.deltaTime * 3f);
    }

    internal static int Traza;
    internal static bool Forzar;
    private static void Sonar(Etapa e) { }

    // ---------- pantalla ----------
    private sealed class Linea
    {
        internal string Titulo, Texto, Nota;
        internal float Quedan, Hasta;
        internal int Estrellas;
    }

    private static readonly List<Linea> _lineas = new();
    private static readonly List<(Vector3 P, string S)> _marcas = new();

    private static void Marca(Vector3 p, string s)
    {
        if (_marcas.Count < 9)
            _marcas.Add((p, s));
    }

    private static string _cartel, _cartel2;
    private static bool _malo;
    private static float _cartelHasta, _premioHasta;
    private static List<(Texture T, string S)> _premio;
    private static bool _fallo;

    internal static void Cartel(string a, string b, bool malo = false)
    {
        _cartel = a;
        _cartel2 = b;
        _malo = malo;
        _cartelHasta = Time.unscaledTime + 5f;
    }

    internal static void Premio(List<Cosita> l)
    {
        _premio = new();
        foreach (var c in l)
        {
            Texture i = null;
            try
            {
                i = ItemTools.GetIcon(c.Id).Item1;
            }
            catch { }
            _premio.Add((i, $"{Textos.Objeto(c.Id)} x{c.N}"));
        }
        _premioHasta = Time.unscaledTime + 9f;
    }

    internal static string Reloj(float s) => $"{(int)s / 60}:{(int)s % 60:00}";

    internal static void Dibujar()
    {
        if (LocalPlayer.Transform == null || LocalPlayer.MainCam == null)
            return;
        Estilos();
        float k = Escala(out float an, out float al);
        try
        {
            if (Ventana.Abierta)
            {
                Ventana.Dibujar(an, al);
                return;
            }
            if (Event.current.type != EventType.Repaint
            || !Comun.EnPantalla.Si
            || LocalPlayer.IsInInventory
            || Comun.Escena.Hay
            || Cursor.lockState != CursorLockMode.Locked)
                return;
            float t = Time.unscaledTime;
            if (Config.Marcas.Value)
            {
                var cam = LocalPlayer.MainCam;
                var y = LocalPlayer.Transform.position;
                foreach (var (p, s) in _marcas)
                {
                    float d = Vector3.Distance(p, y);
                    if (d < 3f)
                        continue;
                    var v = cam.WorldToScreenPoint(p);
                    if (v.z < .1f)
                        continue;
                    float x = v.x / k, z = (Screen.height - v.y) / k;
                    if (x < 0 || x > an)
                        continue;
                    z = Mathf.Clamp(z, 40, al - 60);
                    GUI.matrix *= Matrix4x4.TRS(new Vector3(x, z), Quaternion.Euler(0, 0, 45), Vector3.one);
                    Caja(new Rect(-7, -7, 14, 14), new Color(0, 0, 0, .7f));
                    Caja(new Rect(-5, -5, 10, 10), Oro);
                    GUI.matrix = Matrix4x4.Scale(new Vector3(k, k, 1));
                    DiS(new Rect(x - 110, z + 10, 220, 18), s, MenorC, Color.white);
                    DiS(new Rect(x - 110, z + 25, 220, 18), d < 1000 ? $"{d:F0} m" : $"{d / 1000:F1} km", MenorC, Oro);
                }
            }
            if (Config.Panel.Value && _lineas.Count > 0)
            {
                float y = al * Config.PanelY.Value;
                foreach (var l in _lineas)
                {
                    float w = 330, x = an - w - 22;
                    float h = 58 + (l.Nota != null ? 20 : 0) + (Parrafo.CalcHeight(new GUIContent(l.Texto), w - 26) > 22 ? 18 : 0);
                    Caja(new Rect(x, y, w, h), new Color(.035f, .042f, .078f, .62f));
                    Caja(new Rect(x, y, 3, h), Oro);
                    DiS(new Rect(x + 14, y + 7, w - 80, 20), l.Titulo, Centrado, Oro);
                    if (l.Quedan > 0)
                    {
                        float q = Mathf.Max(0, l.Hasta - t);
                        DiS(new Rect(x + w - 74, y + 7, 60, 20), Reloj(q), Derecha, q < 60 ? Rojo : Color.white);
                    }
                    Di(new Rect(x + 14, y + 30, w - 26, 40), l.Texto, Parrafo, Color.white);
                    if (l.Nota != null)
                        Di(new Rect(x + 14, y + h - 24, w - 26, 18), l.Nota, Menor, Claro);
                    y += h + 8;
                }
            }
            if (_e != null)
            {
                float x = an / 2, y = al * .66f;
                Caja(new Rect(x - 170, y, 340, 44), new Color(.035f, .042f, .078f, .72f));
                Caja(new Rect(x - 160, y + 9, 26, 26), new Color(.90f, .88f, .82f));
                Di(new Rect(x - 160, y + 9, 26, 26), Comun.Manual.Tecla(Config.TeclaUsar.Value), Centro, new Color(.1f, .1f, .1f));
                Di(new Rect(x - 126, y + 6, 290, 24), _que, Texto, Color.white);
                Barra(new Rect(x - 126, y + 32, 286, 4), _lleva / _dura, Oro);
            }
            else if (Cerca)
            {
                float x = an / 2, y = al * .66f;
                Caja(new Rect(x - 130, y, 260, 40), new Color(.035f, .042f, .078f, .72f));
                Caja(new Rect(x - 120, y + 7, 26, 26), new Color(.90f, .88f, .82f));
                Di(new Rect(x - 120, y + 7, 26, 26), Comun.Manual.Tecla(Config.TeclaUsar.Value), Centro, new Color(.1f, .1f, .1f));
                Di(new Rect(x - 86, y + 8, 210, 24), T("Ver el tablero", "Look at the board"), Texto, Color.white);
            }
            if (_cartel != null)
            {
                float a = Mathf.Clamp01(Mathf.Min(_cartelHasta - t, (5f - (_cartelHasta - t)) * 3f));
                float y = al * .17f;
                Caja(new Rect(an / 2 - 260, y, 520, 66), new Color(.035f, .042f, .078f, .78f * a));
                Caja(new Rect(an / 2 - 260, y + 63, 520, 3), new Color(Oro.r, Oro.g, Oro.b, a));
                var c = _malo ? Rojo : Oro;
                c.a = a;
                DiS(new Rect(an / 2 - 250, y + 8, 500, 30), _cartel, Grande, c);
                DiS(new Rect(an / 2 - 250, y + 37, 500, 20), _cartel2, Centro, new Color(1, 1, 1, a));
            }
            if (_premio != null && _premio.Count > 0)
            {
                float y = al * .17f + 76, w = 250, x = an / 2 - w / 2;
                foreach (var (i, s) in _premio)
                {
                    Caja(new Rect(x, y, w, 32), new Color(.035f, .042f, .078f, .70f));
                    if (i != null)
                        Icono(new Rect(x + 6, y + 2, 28, 28), i, Color.white);
                    Di(new Rect(x + 42, y + 6, w - 48, 20), s, Texto, Color.white);
                    y += 35;
                }
            }
        }
        catch (Exception ex)
        {
            if (!_fallo)
            {
                _fallo = true;
                RLog.Error("[Expe] pantalla: " + ex);
            }
        }
        finally
        {
            GUI.matrix = Matrix4x4.identity;
        }
    }

    private static GUIStyle _gr, _ce;
    private static GUIStyle Grande =>
    _gr ??= new GUIStyle(Titulo) { alignment = TextAnchor.MiddleCenter };
    private static GUIStyle Centrado =>
    _ce ??= new GUIStyle(Centro) { alignment = TextAnchor.MiddleLeft };
}
