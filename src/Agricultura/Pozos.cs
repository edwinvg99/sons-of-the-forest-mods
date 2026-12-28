// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// La bomba también saca agua de los pozos del mod «Water Wells», de ShokoCC (licencia MIT), si está instalado. No lleva nada de ese mod: solo lee cuánta agua tiene cada pozo y le resta la que se bombea. Sin él, esto no hace nada.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using RedLoader;
using UnityEngine;
namespace Agricultura;

internal static class Pozos
{
    /// <summary>A cuántos metros llega la bomba, cuántos riegos salen de un trago de pozo (los mismos que da una regadera llenada ahí), y cuántos tragos se le dejan siempre a la gente.</summary>
    internal const float Alcance = 4f;
    internal const double PorTrago = 8, Reserva = 2;
    private static bool _busco;
    private static FieldInfo _todos, _pos, _vol, _hielo, _raiz;
    private static PropertyInfo _piso;
    private static MethodInfo _cabe, _ver, _avisa;

    /// <summary>¿Está instalado Water Wells y se le entiende?</summary>
    internal static bool Hay
    {
        get
        {
            if (_busco) return _todos != null;
            _busco = true;
            try
            {
                var a = AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(x => x.GetName().Name == "WaterWells");
                if (a == null)
                    return false;
                const BindingFlags F = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance;
                var ws = a.GetType("WaterWells.Wells");
                var w = a.GetType("WaterWells.Well");
                _pos = w?.GetField("Pos", F);
                _vol = w?.GetField("Vol", F);
                _hielo = w?.GetField("Frozen", F);
                _raiz = w?.GetField("Root", F);
                _piso = w?.GetProperty("Tier", F);
                _cabe = ws?.GetMethod("Cap", F);
                _ver = ws?.GetMethod("Show", F);
                _avisa = a.GetType("WaterWells.Net")?.GetMethod("Water", F);
                if (_pos != null && _vol?.FieldType == typeof(float) && _hielo != null && _raiz != null)
                    _todos = ws.GetField("All", F);
                RLog.Msg("[Agro] Water Wells " + a.GetName().Version + (_todos != null
                ? ": la bomba puede usar sus pozos"
                : ": versión que no se entiende, la bomba no usa sus pozos"));
            }
            catch (Exception ex)
            {
                _todos = null;
                RLog.Warning("[Agro] Water Wells: " + ex.Message);
            }
            return _todos != null;
        }
    }

    private static IList Todos => Hay ? _todos.GetValue(null) as IList : null;

    /// <summary>El pozo más cercano al alcance de una bomba puesta ahí, o nada.</summary>
    internal static object Cerca(Vector3 p)
    {
        try
        {
            var l = Todos;
            if (l == null)
                return null;
            object r = null;
            float d = Alcance * Alcance;
            foreach (var w in l)
            {
                var q = Sitio(w);
                if (Mathf.Abs(q.y - p.y) > 4f || !Sigue(w))
                    continue;
                float x = (q.x - p.x) * (q.x - p.x) + (q.z - p.z) * (q.z - p.z);
                if (x < d)
                {
                    d = x;
                    r = w;
                }
            }
            return r;
        }
        catch (Exception ex)
        {
            Falla(ex);
            return null;
        }
    }

    private static void Falla(Exception ex)
    {
        _todos = null;
        RLog.Warning("[Agro] pozos: " + ex);
    }

    private static bool Sigue(object w) => _raiz.GetValue(w) is Transform t && t != null;
    internal static Vector3 Sitio(object w) =>
        (Vector3)_pos.GetValue(w);
    internal static bool Helado(object w) =>
    (bool)_hielo.GetValue(w);
    internal static float Tragos(object w) =>
    (float)_vol.GetValue(w);
    /// <summary>1 de troncos, 2 con muro de piedra, 3 con techo y torno.</summary>
    internal static int Piso(object w) => _piso?.GetValue(w) is int n ? n : 1;
    /// <summary>Cuántos riegos se le pueden sacar ahora sin dejar a nadie con sed.</summary>
    internal static double Da(object w) => Helado(w) ? 0 : Math.Max(0, Tragos(w) - Reserva) * PorTrago;

    /// <summary>Solo el anfitrión: baja el agua del pozo, y los demás la ven bajar.</summary>
    internal static void Sacar(object w, double riegos)
    {
        try
        {
            float v = Tragos(w), n = Mathf.Max(0, v - (float)(riegos / PorTrago));
            _vol.SetValue(w, n);
            _ver?.Invoke(null, new object[] { w, false });
            if (Mathf.FloorToInt(n) != Mathf.FloorToInt(v))
                _avisa?.Invoke(null, new object[] { w, false });
        }
        catch (Exception ex)
        {
            Falla(ex);
        }
    }

    // Para la manguera, un pozo es un punto más del huerto; al subirle el muro cambia la boca y se tiende otra.
    private static readonly Dictionary<object, (int Piso, Parcela P, Transform R)> _punto = new();
    internal static void Olvidar() =>
    _punto.Clear();
    private const ushort Num = ushort.MaxValue;
    internal static bool Es(Parcela p) => p.Num == Num;

    internal static Parcela Punto(object w)
    {
        int n = Piso(w);
        if (_punto.TryGetValue(w, out var x) && x.Piso == n)
            return x.P;
        var q = Sitio(w);
        var p = new Parcela { Tipo = Clase.Bomba, X = q.x, Y = q.y, Z = q.z, Repite = (byte)n, Num = Num };
        _punto[w] = (n, p, _raiz.GetValue(w) as Transform);
        return p;
    }

    /// <summary>A qué altura queda la madera o la piedra del pozo en ese punto, sin contar el techo.</summary>
    internal static float Alto(Parcela pozo, Vector3 p)
    {
        Transform r = null;
        foreach (var x in _punto.Values)
            if (x.P == pozo)
                r = x.R;
        if (r == null)
            return -9999f;
        float y = -9999f;
        foreach (var h in Physics.RaycastAll(new Vector3(p.x, pozo.Y + 1.08f, p.z), Vector3.down, 1.4f, ~0, QueryTriggerInteraction.Ignore))
            if (h.point.y > y && h.transform != null && h.transform.IsChildOf(r))
                y = h.point.y;
        return y;
    }
#if PRUEBA
    internal static bool Orden(string[] a)
    {
        if (a[0] != "pozo") return false;
        var y = TheForest.Utils.LocalPlayer.Transform;
        switch (a.Length > 1 ? a[1] : "")
        {
            case "vol":
                foreach (var w in Todos) _vol.SetValue(w, F(a[2]));
                break;
            case "idioma":
                Comun.Idioma.Forzar(a[2]);
                Dice("idioma " + Comun.Idioma.Codigo + " chino " + Comun.Idioma.Chino);
                break;
            case "sana":
                foreach (var p in Huerto.M.Parcelas)
                    if (p.Lista && !p.Muerta)
                    {
                        p.Agua = .86;
                        p.Salud = 1;
                        p.Nutri = .78;
                        p.Materia = .64;
                        p.Plaga = Plaga.Nada;
                        Huerto.Repintar(p);
                    }
                return true;
            case "rompe":
                foreach (var w in Todos)
                    UnityEngine.Object.Destroy((_raiz.GetValue(w) as Transform).gameObject);
                return true;
            case "hielo":
                foreach (var w in Todos) _hielo.SetValue(w, a[2] == "1");
                break;
        }
        var l = Todos;
        Dice($"hay {Hay} pozos {l?.Count}");
        if (l != null)
            foreach (var w in l)
                Dice($"pozo {Sitio(w)} a {(Sitio(w) - y.position).magnitude:F1} m, piso {Piso(w)}, tragos {Tragos(w):F2} de {_cabe?.Invoke(null, new[] { w })}, helado {Helado(w)}, da {Da(w):F1}");
        foreach (var o in Aparato.Todos)
            if (o.P != null && (o.Tipo is Clase.Bomba || o.P.Guarda))
                Dice($"{o.Tipo} {o.transform.position} {o.P.Como} corriente {o.Corriente} agua {o.P.Agua * Motor.Llenos(o.Tipo):F1} hora {Huerto.Hora():F3} | {Cartel.Texto(o.P)}");
        return true;
    }

    private static void Dice(string s) =>
        RLog.Msg("[Agro] " + s);
    private static float F(string s) =>
    float.Parse(s, System.Globalization.CultureInfo.InvariantCulture);
#endif
}
