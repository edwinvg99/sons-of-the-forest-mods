// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// Los árboles que se pueden trepar. El grosor y la altura del tronco salen de los datos con que trepan los caníbales del juego.
using System;
using System.Collections.Generic;
using Sons.Ai.Vail.StimuliTypes;
using Sons.Gameplay.TreeCutting;
using UnityEngine;
namespace Tarzan;
/// <summary>Medidas de una especie, sin escala ni giro: el centro y el radio del tronco cada medio metro.</summary>
internal sealed class Especie
{
    internal const float Paso = .5f;
    internal readonly List<Vector3> Anillo = new();
    internal float Tope;      // x, z: centro; y: radio
    private static readonly Dictionary<string, Especie> _hay = new();
    private static bool _leido;

    internal static void Olvidar()
    {
        _hay.Clear();
        _leido = false;
        _faltan = null;
        Arbol.Olvidar();
    }

    private static List<TreeStimuliData> _faltan;

    /// <summary>Mide una especie por llamada, para no dar un tirón. Verdadero cuando ya están todas.</summary>
    internal static bool Preparar()
    {
        if (_leido)
            return true;
        if (_faltan == null)
        {
            _faltan = new();
            foreach (var x in Resources.FindObjectsOfTypeAll<TreeStimuliData>())
                _faltan.Add(x);
        }
        if (_faltan.Count == 0)
        {
            _leido = true;
            _faltan = null;
            return true;
        }
        var d = _faltan[^1];
        _faltan.RemoveAt(_faltan.Count - 1);
        try
        {
            if (d != null)
                _hay[d.name.Replace("StimuliData", "")] = new Especie(d);
        }
        catch (Exception ex)
        {
            RedLoader.RLog.Warning("[Tarzan] " + ex.Message);
        }
        return false;
    }

    /// <summary>«TreeSpruceALOD01(Clone)003» es de la especie «TreeSpruceA».</summary>
    internal static Especie De(string n)
    {
        while (!Preparar()) { }
        int i = n.IndexOf("LOD", StringComparison.Ordinal);
        return i > 0 && _hay.TryGetValue(n[..i], out var e) ? e : null;
    }

    /// <summary>Los abetos delgados no traen medidas: se sacan de su tronco sólido, que son dos cápsulas, y de lo alto que es el dibujo.</summary>
    internal static Especie De(Collider c)
    {
        var e = De(c.name);
        if (e != null)
            return e;
        int i = c.name.IndexOf("LOD", StringComparison.Ordinal);
        if (i <= 0 || !c.name.StartsWith("Tree", StringComparison.Ordinal))
            return null;
        var n = c.name[..i];
        if (_hay.TryGetValue(n, out e))
            return e;
        CapsuleCollider a = null, b = null;
        var t = c.transform;
        float Medio(CapsuleCollider k) => t.InverseTransformPoint(k.transform.TransformPoint(k.center)).y;
        foreach (var k in c.GetComponentsInChildren<CapsuleCollider>(true))
        {
            if (k.isTrigger || !k.CompareTag("Tree"))
                continue;
            if (a == null || Medio(k) < Medio(a))
            {
                b = a;
                a = k;
            }
            else
                b = k;
        }
        float alto = 0;
        foreach (var r in c.GetComponentsInChildren<MeshRenderer>(true))
            alto = Mathf.Max(alto, r.localBounds.max.y);
        if (a == null || b == null || alto < 8)
            return _hay[n] = null;
        return _hay[n] = new Especie(t.InverseTransformPoint(a.transform.TransformPoint(a.center)), a.radius, Medio(b), b.radius, alto * .5f);
    }

    private Especie(Vector3 c, float r, float y2, float r2, float tope)
    {
        for (float h = 0; h <= tope; h += Paso)
        {
            Anillo.Add(new Vector3(c.x, Mathf.Max(.06f, Mathf.LerpUnclamped(r, r2, (h - c.y) / Mathf.Max(.5f, y2 - c.y))), c.z));
            Tope = h;
        }
    }

    internal static int Cuantas => _hay.Count;

    private Especie(TreeStimuliData d)
    {
        for (float h = 0; h < 40; h += Paso)
        {
            d.SnapPositionToTreeRing(new Vector3(9, h, 0), Vector3.zero, 1, Quaternion.identity, 0, out var a, out _, out bool alto);
            d.SnapPositionToTreeRing(new Vector3(-9, h, 0), Vector3.zero, 1, Quaternion.identity, 0, out var b, out _, out _);
            Anillo.Add(new Vector3((a.x + b.x) / 2, Mathf.Clamp(Mathf.Abs(a.x - b.x) / 2, .08f, 1.2f), (a.z + b.z) / 2));
            if (alto)
                break;
            Tope = h;
        }
    }
}
internal sealed class Arbol
{
    internal Vector3 Pie;
    internal float Escala;
    internal Quaternion Giro;
    internal Especie E;
    internal TreeSwapper T;
    internal bool Cortado;
    internal float Tope => E.Tope * Escala;

    /// <summary>El centro del tronco a esa altura del pie, y su radio.</summary>
    internal Vector3 Centro(float h, out float r)
    {
        float q = Mathf.Clamp(h / Escala, 0, E.Tope) / Especie.Paso;
        int i = Mathf.Min((int)q, E.Anillo.Count - 1), j = Mathf.Min(i + 1, E.Anillo.Count - 1);
        var a = Vector3.Lerp(E.Anillo[i], E.Anillo[j], q - i);
        r = a.y * Escala;
        return Pie + Giro * new Vector3(a.x * Escala, 0, a.z * Escala) + Vector3.up * h;
    }

    private static readonly Dictionary<int, Arbol> _de = new();
    private static int _capa;

    internal static void Olvidar()
    {
        _de.Clear();
        Cerca.Clear();
    }

    internal static readonly List<Arbol> Cerca = new();

    /// <summary>Llena «Cerca» con los que se pueden trepar. «pie» va a ras del suelo: ahí está el gatillo de cada árbol.</summary>
    internal static void Buscar(Vector3 pie, float radio)
    {
        Cerca.Clear();
        if (_capa == 0) _capa = LayerMask.GetMask("BasicTrigger");
        if (_de.Count > 900) _de.Clear();
        var l = Physics.OverlapSphere(pie + Vector3.up, radio, _capa, QueryTriggerInteraction.Collide);
        for (int i = 0; i < l.Length; i++)
        {
            var c = l[i];
            int id = c.GetInstanceID();
            if (!_de.TryGetValue(id, out var a))
            {
                Especie e = c.CompareTag("Tree") ? Especie.De(c) : null;
                _de[id] = a = e == null ? null : new Arbol { E = e, T = c.GetComponent<TreeSwapper>() };
            }
            if (a == null) continue;
            if (a.T == null)
            {
                _de.Remove(id);
                continue;
            }
            var t = a.T.transform;
            a.Pie = t.position;
            a.Escala = t.lossyScale.x;
            a.Giro = t.rotation;
            a.Cortado = a.T._isSwapped;
            if (!a.Cortado)
                Cerca.Add(a);
        }
    }

    /// <summary>El mismo árbol cambia de objeto con la distancia: se reconoce por dónde está.</summary>
    internal static Arbol En(Vector3 pie)
    {
        foreach (var a in Cerca)
            if ((a.Pie - pie).sqrMagnitude < .1f)
                return a;
        return null;
    }
}
