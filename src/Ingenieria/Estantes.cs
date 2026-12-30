// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// Los soportes del propio juego (troncos, piedras, palos, tablas, repisas): una cinta que termine junto a uno le deja, y una que empiece junto a uno le saca.
// Solo mueve cosas quien aloja; los demás los buscan para dibujar la unión. Se buscan cuando cambia algo y, por si pusieron un soporte después, unas pocas puntas sueltas cada vez.
using System;
using System.Collections.Generic;
using RedLoader;
using Sons.Inventory;
using UnityEngine;
namespace Ingenieria;

internal static class Estantes
{
    private sealed class Uno : IEstante
    {
        internal StructureStorage S;
        internal readonly List<InWorldLayoutItemGroup> G = new();
        public bool Vive =>
        S != null && G.Count > 0 && G[0] != null;

        public IEnumerable<int> Hay()
        {
            foreach (var g in G)
            {
                int n = 0, id = 0;
                try
                {
                    if (g != null && g.isActiveAndEnabled && (n = g.GetCurrentCount()) > 0)
                        id = Que(g);
                }
                catch { }
                if (id > 0 && Recetario.SeJunta(id))
                    yield return id;
            }
        }

        public int Cabe(int id)
        {
            int n = 0;
            foreach (var g in G)
                try
                {
                    if (g != null && g.isActiveAndEnabled && Que(g) == id)
                        n += Math.Max(0, g.GetAvailableSpace());
                }
                catch { }
            return n;
        }

        public bool Toma(int id)
        {
            foreach (var g in G)
                try
                {
                    if (g == null || Que(g) != id)
                        continue;
                    int n = g.GetCurrentCount();
                    if (n <= 0)
                        continue;
                    Solo(g, () => g.TryRemoveItem(null, id, 1));
                    if (g.GetCurrentCount() < n)
                    {
                        g.RefreshItems();
                        Movio++;
                        return true;
                    }
                }
                catch (Exception ex)
                {
                    Falla(ex);
                }
            return false;
        }

        public bool Mete(int id)
        {
            foreach (var g in G)
                try
                {
                    if (g == null || Que(g) != id || g.GetAvailableSpace() <= 0)
                        continue;
                    bool si = false;
                    Solo(g, () => si = g.TryAddItem(null, id, 1));
                    if (si)
                    {
                        g.RefreshItems();
                        Suena(id, g.transform.position);
                        Movio++;
                        return true;
                    }
                }
                catch (Exception ex)
                {
                    Falla(ex);
                }
            return false;
        }
    }

    /// <summary>Sin esto el juego cree que fue la mano del jugador: al sacar le da la cosa, y saldría duplicada.</summary>
    private static void Solo(InWorldLayoutItemGroup g, Action a)
    {
        bool antes = g._bypassPlayerInventoryUpdate;
        g._bypassPlayerInventoryUpdate = true;
        try
        {
            a();
        }
        finally
        {
            g._bypassPlayerInventoryUpdate = antes;
        }
    }

    private static float _golpe;

    /// <summary>Cada cosa cae con el sonido que tiene en el juego. TryAddItem solo cuenta: sin RefreshItems el soporte se ve vacío.</summary>
    private static void Suena(int id, Vector3 p)
    {
        if (Time.time < _golpe || Config.Ruido.Value <= 0)
            return;
        _golpe = Time.time + .4f;
        if (id == 78)
            Inge.Sonar("event:/SotF Events/player sounds/Build Sounds/log_drop_on_logs", p, .45f * Config.Ruido.Value);
        else if (id is 640 or 393)
            Inge.Sonar("event:/SotF Events/player sounds/Build Sounds/Rocks/Rock_Drop", p, .45f * Config.Ruido.Value);
        else
            Comun.Ruidos.Golpe("cae", .4f, p);
    }

    internal static int Movio;
    private static bool _mal;

    private static void Falla(Exception ex)
    {
        if (_mal)
            return;
        _mal = true;
        RLog.Warning("[Inge] soporte del juego: " + ex);
    }

    private static int Que(InWorldLayoutItemGroup g) => g._itemId;
    private static readonly Dictionary<IntPtr, Uno> _u = new();
    private static bool _todas;
    private static int _va;
    private static float _prox;

    internal static void Olvidar()
    {
        _u.Clear();
        _todas = false;
        _va = 0;
        _mal = false;
    }

    internal static void Pide() => _todas = true;

    /// <summary>Dos veces por segundo.</summary>
    internal static void Paso(Motor m, float t)
    {
        if (!Config.Soportes.Value)
        {
            if (_u.Count > 0)
            {
                foreach (var c in m.L)
                    if (c.EsCinta)
                        Suelta(c);
                _u.Clear();
            }
            return;
        }
        if (!_todas && t < _prox)
            return;
        _prox = t + .5f;
        int n = m.L.Count, hace = _todas ? n : Math.Min(n, 40), busca = 0;
        if (_todas)
        {
            _todas = false;
            _va = 0;
        }
        for (int i = 0; i < hace && (hace == n || busca < 6); i++)
        {
            if (_va >= n)
                _va = 0;
            var c = m.L[_va++];
            if (!c.EsCinta)
                continue;
            if (c.Tipo == Tipo.Clasificador && c.De == null && !c.Mete(3))     // por atrás sale y no le llega nada: recibe del soporte del juego que tenga al lado
            {
                if (c.EstDe is { Vive: true } && c.Mete(c.DeBoca)) { }
                else if (c.Bocas == 0 || c.EstDe != null)
                {
                    if (c.EstDe != null)
                    {
                        c.EstDe = null;
                        if (c.Llegan.Count == 0)
                            c.Bocas = 0;
                        m.Vuelta++;
                    }
                    if (c.Bocas == 0)
                        for (int k = 0; k < 3; k++)
                            if (c.Hacia[k] == null && Junto(c, Motor.Salida(c, k), 1) is { } e)
                            {
                                c.EstDe = e;
                                c.DeBoca = (byte)k;
                                c.Bocas = (byte)(1 << k);
                                m.Vuelta++;
                                break;
                            }
                    busca++;
                }
            }
            else if (c.De != null)
                c.EstDe = null;
            else if (c.EstDe is not { Vive: true })
            {
                var v = c.EstDe;
                c.EstDe = Junto(c, Motor.Entrada(c), -1);
                busca++;
                if (v != c.EstDe)
                    m.Vuelta++;
            }
            for (int k = 0; k < 4; k++)
            {
                if (k < c.Salidas
                    && c.Hacia[k] is { } h
                    && c.Falta[k] > .6f
                    && !(c.Tipo == Tipo.Clasificador && c.Mete(k)))
                {
                    var e = Junto(c, Motor.Salida(c, k), 1);
                    busca++;
                    if (e != null)
                    {
                        h.Llegan.Remove(c);
                        if (h.Viene == c)
                            h.Viene = null;
                        c.Hacia[k] = null;
                        c.Falta[k] = 0;
                        m.Vuelta++;
                    }
                }     // en el hueco hay un soporte: primero él
                if (k >= c.Salidas || c.Hacia[k] != null || c.Tipo == Tipo.Clasificador && c.Mete(k))
                    c.EstA[k] = null;
                else if (c.EstA[k] is not { Vive: true })
                {
                    var e = Junto(c, Motor.Salida(c, k), 1);
                    var v = c.EstA[k];
                    c.EstA[k] = e != null && e == c.EstDe ? null : e;
                    busca++;
                    if (v != c.EstA[k])
                        m.Vuelta++;
                }
            }
        }
    }
#if PRUEBA
    internal static string Cuenta(Aparato c, bool sale)
    {
        var p = sale ? Motor.Salida(c, 0) : Motor.Entrada(c);
        int lado = sale ? 1 : -1;
        var o = new Vector3(p.X + p.Dx * .45f * lado, c.Y + .55f, p.Z + p.Dz * .45f * lado);
        var r = $"{c.Num} en {o:F2} es {(sale ? c.EstA[0] : c.EstDe) != null}: ";
        foreach (var x in Physics.OverlapSphere(o, .6f, ~0, QueryTriggerInteraction.Collide))
        {
            var h = x.GetComponentInParent<BoltEntity>();
            var s = h == null ? null : h.GetComponentInChildren<StructureStorage>(true);
            r += $"[{x.name} de {x.transform.root.name} obra {h != null} st {s != null} grupos {(s == null ? 0 : s.GetComponentsInChildren<InWorldLayoutItemGroup>(true).Length)}] ";
        }
        return r;
    }
#endif
    private static void Suelta(Aparato c)
    {
        c.EstDe = null;
        for (int k = 0; k < 4; k++) c.EstA[k] = null;
    }

    /// <summary>A qué distancia de la punta de la cinta empieza el soporte.</summary>
    internal static float Cara(IEstante e, Vector3 p, Vector3 d)
    {
        if (e is not Uno { Vive: true } u)
            return .3f;
        var raiz = u.S.GetComponentInParent<BoltEntity>();
        var t = raiz != null ? raiz.transform : u.S.transform;
        float m = 9;
        foreach (float y in new[] { -.35f, 0f, .3f })
            foreach (var h in Physics.RaycastAll(p - d * .2f + Vector3.up * y, d, 1.3f, ~0, QueryTriggerInteraction.Collide))
                if (h.collider != null && h.distance < m && h.collider.transform.IsChildOf(t))
                    m = h.distance;
        return m > 8 ? .3f : Mathf.Clamp(m - .2f, .04f, .85f);
    }

    private static Uno Junto(Aparato c, Punta p, int lado)
    {
        var o = new Vector3(p.X + p.Dx * .45f * lado, c.Y + .55f, p.Z + p.Dz * .45f * lado);
        Uno r = null;
        float m = 9;
        foreach (var x in Physics.OverlapSphere(o, .6f, ~0, QueryTriggerInteraction.Collide))
        {
            if (x == null)
                continue;
            var s = x.GetComponentInParent<StructureStorage>();
            if (s == null)
            {
                var h = x.GetComponentInParent<BoltEntity>();
                if (h != null)
                    s = h.GetComponentInChildren<StructureStorage>(true);
            }
            if (s == null)
                continue;
            float d = (x.ClosestPointOnBounds(o) - o).sqrMagnitude;
            if (d >= m)
                continue;
            if (!_u.TryGetValue(s.Pointer, out var u) || !u.Vive)
            {
                u = new Uno { S = s };
                foreach (var g in s.GetComponentsInChildren<InWorldLayoutItemGroup>(true))
                    if (g != null && Que(g) > 0)
                        u.G.Add(g);
                _u[s.Pointer] = u;
            }
            if (u.G.Count == 0)
                continue;
            m = d;
            r = u;
        }
        return r;
    }
}
