// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// Las vetas que se ven alrededor, sus pedazos cuando se pican y el golpe del jugador. Solo existen las cercanas; el terreno es el mismo para todos, así que cada quien las calcula igual.
using System;
using System.Collections.Generic;
using Comun;
using RedLoader;
using TheForest.Utils;
using UnityEngine;
using static Comun.Modelos;
namespace Minerales;

internal static class Vetas
{
    internal sealed class Vista
    {
        internal Veta V;
        internal GameObject G;
        internal MeshFilter Granos;
        internal Mesh Entera;
        internal int Lleva = -1;
        internal Vector3 Centro;
        internal float Radio, Tiembla;
        internal Quaternion Rot;
    }

    internal static readonly Dictionary<int, Vista> Hay = new();
    private static readonly List<Veta> _l = new();
    private static readonly List<int> _sobran = new();
    private static float _prox;
    private static readonly Dictionary<(int, int), Mesh> _parte = new();

    internal static void Olvidar()
    {
        foreach (var v in Hay.Values)
            if (v.G != null)
                UnityEngine.Object.Destroy(v.G);
        Hay.Clear();
        foreach (var c in _cascos)
            if (c.G != null)
                UnityEngine.Object.Destroy(c.G);
        _cascos.Clear();
        _cuevas = null;
        _mar = 0;
        _golpe = null;
    }

    // ---------- el suelo ----------
    private static List<Vector2> _cuevas;
    private static float _mar;

    /// <summary>Solo mira el terreno, que es igual para todos los jugadores: nada que dependa de lo que haya cargado cada uno.</summary>
    internal static Suelo Medir(float x, float z)
    {
        var s = new Suelo();
        var t = Terrain.activeTerrain;
        if (t == null)
            return s;
        var o = t.transform.position;
        var d = t.terrainData;
        var e = d.size;
        float u = (x - o.x) / e.x, v = (z - o.z) / e.z;
        if (u < .01f || v < .01f || u > .99f || v > .99f)
            return s;
        if (_mar == 0)
        {
            try
            {
                _mar = Sons.Physics.WaterLevelSensor.GetOceanSeaLevel();
            }
            catch { }
            if (_mar == 0)
                _mar = .001f;
        }
        float A(float a, float b) => t.SampleHeight(new Vector3(a, 0, b)) + o.y;
        float y = A(x, z);
        s.Alto = y - _mar;
        if (s.Alto < 3f)
            return s;
        s.Pend = d.GetSteepness(u, v);
        if (s.Pend < 9f || s.Pend > 50f)
            return s;
        // en una zanja puede haber un arroyo: si a los dos lados el suelo sube, no
        var n = d.GetInterpolatedNormal(u, v);
        var lado = new Vector2(-n.z, n.x).normalized;
        float a1 = A(x + lado.x * 6f, z + lado.y * 6f), a2 = A(x - lado.x * 6f, z - lado.y * 6f);
        if (a1 > y + .9f && a2 > y + .9f)
            return s;
        s.Cueva = Cueva(x, z);
        s.Sirve = true;
        return s;
    }

    /// <summary>Entradas de cueva de la isla: siempre son las mismas.</summary>
    private static float Cueva(float x, float z)
    {
        _cuevas ??= Entradas();
        float m = 9999f;
        foreach (var c in _cuevas)
            m = Mathf.Min(m, (c - new Vector2(x, z)).magnitude);
        return m;
    }

    private static List<Vector2> Entradas() =>
        new() { new(-1108.6f, -175.9f), new(-534.9f, -630.3f), new(-531.2f, 128.7f), new(-422.9f, 1515.2f), new(972.3f, -407.1f), new(1691.1f, 1049.3f) };

    // ---------- las que se ven ----------
    internal static Color De(Mineral m) =>
        m switch { Mineral.Carbon => Cosas.CCarbon, Mineral.Cobre => Cosas.CCobre, Mineral.Hierro => Cosas.CHierroVeta, Mineral.Oro => Cosas.COro, _ => Cosas.CDiamante };
    private static Material MatDe(Mineral m) =>
    m switch { Mineral.Carbon => Liso(De(m), .5f), Mineral.Diamante => Liso(De(m), .95f, .15f), Mineral.Oro => Liso(De(m), .72f, .35f), _ => Liso(De(m), .5f, .25f) };

    internal static void Paso(Motor m, float t)
    {
        Cascos();
        if (t >= _prox)
        {
            _prox = t + .4f;
            var y = LocalPlayer.Transform.position;
            float r = Config.Distancia.Value;
            bool abajo = LocalPlayer.IsInCaves;
            if (abajo)
                _l.Clear();
            else
                m.Cerca(y.x, y.z, r, _l, 5);
            foreach (var v in _l)
                if (!Hay.ContainsKey(v.Celda))
                {
                    Hay[v.Celda] = Hacer(v);
                    break;
                }
            _sobran.Clear();
            foreach (var (c, v) in Hay)
            {
                if (abajo
                || v.G == null
                || v.V.Quedan <= 0
                || (v.Centro - y).sqrMagnitude > (r + 15) * (r + 15)
                || m.En(c) != v.V)
                    _sobran.Add(c);
                else if (v.Lleva != v.V.Quedan)
                    Granos(v);
            }
            foreach (int c in _sobran)
            {
                var v = Hay[c];
                if (v.G != null)
                    UnityEngine.Object.Destroy(v.G);
                Hay.Remove(c);
            }
        }
        foreach (var v in Hay.Values)
            if (v.Tiembla > 0)
            {
                v.Tiembla -= Time.deltaTime;
                if (v.G != null)
                    v.G.transform.rotation = v.Tiembla > 0
                    ? v.Rot * Quaternion.Euler(Mathf.Sin(t * 70f) * v.Tiembla * 6f, 0, Mathf.Cos(t * 61f) * v.Tiembla * 6f)
                    : v.Rot;
            }
        if (_golpe != null && t >= _golpeEn)
        {
            var g = _golpe;
            _golpe = null;
            Minas.Golpear(g, _con, _donde);
        }
    }

    private static Vista Hacer(Veta v)
    {
        var te = Terrain.activeTerrain;
        var o = te.transform.position;
        float y = te.SampleHeight(new Vector3(v.X, 0, v.Z)) + o.y;
        var n = te.terrainData.GetInterpolatedNormal((v.X - o.x) / te.terrainData.size.x, (v.Z - o.z) / te.terrainData.size.z);
        float e = v.Escala * 1.25f;
        var rot = Quaternion.FromToRotation(Vector3.up, Vector3.Slerp(Vector3.up, n, .7f)) * Quaternion.Euler(0, v.Giro, 0);
        var g = new GameObject("Veta" + v.De);
        g.transform.SetPositionAndRotation(new Vector3(v.X, y, v.Z) - n * .16f * e, rot);
        g.transform.localScale = Vector3.one * e;
        var p = Poner(g.transform, "veta" + v.Forma);
        MeshFilter gr = null;
        var quiere = v.De == Mineral.Diamante ? "gema" : "metal";
        for (int i = p.transform.childCount - 1; i >= 0; i--)
        {
            var c = p.transform.GetChild(i);
            if (c.name == quiere)
            {
                gr = c.GetComponent<MeshFilter>();
                var r = c.GetComponent<MeshRenderer>();
                r.sharedMaterial = MatDe(v.De);
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            else if (c.name is "metal" or "gema")
                UnityEngine.Object.Destroy(c.gameObject);
        }
        var co = g.AddComponent<SphereCollider>();
        co.radius = .46f;
        co.center = new Vector3(0, .22f, 0);
        var w = new Vista { V = v, G = g, Granos = gr, Entera = gr?.sharedMesh, Centro = g.transform.position + rot * new Vector3(0, .32f, 0) * e, Radio = .78f * e, Rot = rot };
        Granos(w);
        return w;
    }

    /// <summary>Cuanto menos queda, menos granos se le ven.</summary>
    private static void Granos(Vista v)
    {
        v.Lleva = v.V.Quedan;
        int de = Motor.Unidades(v.V.De);
        if (v.Granos == null || v.V.Quedan >= de)
        {
            if (v.Granos != null)
                v.Granos.sharedMesh = v.Entera;
            return;
        }
        int k = Mathf.Clamp(Mathf.CeilToInt(8f * v.V.Quedan / de), 1, 8);
        var c = (v.Entera.GetInstanceID(), k);
        if (!_parte.TryGetValue(c, out var m) || m == null)
        {
            m = UnityEngine.Object.Instantiate(v.Entera);
            m.hideFlags = Queda;
            var i = m.triangles;
            int por = v.V.De == Mineral.Diamante ? 54 : 60, n = i.Length / por * k / 8 * por;
            var j = new int[Math.Max(por, n)];
            for (int q = 0; q < j.Length; q++)
                j[q] = i[q];
            m.triangles = j;
            _parte[c] = m;
        }
        v.Granos.sharedMesh = m;
    }

    // ---------- mirar y golpear ----------
    internal static Vista Mirada(float largo)
    {
        if (Hay.Count == 0)
            return null;
        var c = LocalPlayer.MainCamTr;
        if (c == null)
            return null;
        var o = c.position;
        var d = c.forward;
        Vista r = null;
        float m = largo;
        foreach (var v in Hay.Values)
        {
            var q = v.Centro - o;
            float l = Vector3.Dot(q, d);
            if (l < 0 || l > largo + v.Radio)
                continue;
            float s = (q - d * l).sqrMagnitude, ra = v.Radio * v.Radio;
            if (s > ra)
                continue;
            float en = Mathf.Max(0, l - Mathf.Sqrt(ra - s));
            if (en < m)
            {
                m = en;
                r = v;
            }
        }
        return r;
    }

    private static Vista _golpe;
    private static int _con;
    private static float _golpeEn;
    private static Vector3 _donde;

    /// <summary>El juego empezó un golpe con algo en la mano. Si es herramienta y hay una veta delante, le pega cuando el brazo llega.</summary>
    public static void AlGolpear(Sons.Weapon.GenericMeleeWeaponController __instance)
    {
        try
        {
            if (!Minas.Activo || !__instance.IsLocalPlayer())
                return;
            int id = __instance.GetItemId();
            if (Motor.Para(id) == Uso.Hacha)
                Forja.Talar(id);
            if (!Motor.EsHerramienta(id))
                return;
            var v = Mirada(3.1f);
#if PRUEBA
            RLog.Msg($"[Minas] golpe con {id}: {(v == null ? "nada delante" : v.V.De + " quedan " + v.V.Quedan)}");
#endif
            if (v == null)
                return;
            _golpe = v;
            _con = id;
            _golpeEn = Time.unscaledTime + .42f / Mathf.Max(.8f, Motor.De(Forja.Lleva(id)).Vel);
            var c = LocalPlayer.MainCamTr;
            _donde = v.Centro - (v.Centro - c.position).normalized * v.Radio * .75f;
        }
        catch (Exception ex) { RLog.Error("[Minas] golpe: " + ex.Message); }
    }

    // ---------- pedacitos que saltan ----------
    private sealed class Casco
    {
        internal GameObject G;
        internal Vector3 V;
        internal float Muere;
    }

    private static readonly List<Casco> _cascos = new();

    internal static void Saltar(Vector3 p, Mineral m, bool grande)
    {
        if ((p - LocalPlayer.Transform.position).sqrMagnitude > 1600f)
            return;
        var hacia = (LocalPlayer.Transform.position + Vector3.up - p).normalized;
        int n = grande ? 12 : 6;
        for (int i = 0; i < n && _cascos.Count < 40; i++)
        {
            var g = Pieza(null, "MineralCasco", Cubo, i % 2 == 0 ? Liso(new Color(.40f, .38f, .35f), .1f) : MatDe(m), p + UnityEngine.Random.insideUnitSphere * .15f, UnityEngine.Random.rotation, Vector3.one * UnityEngine.Random.Range(.012f, grande ? .042f : .028f));
            g.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _cascos.Add(new Casco { G = g, V = hacia * UnityEngine.Random.Range(.6f, 2f) + UnityEngine.Random.insideUnitSphere * 1.4f + Vector3.up * UnityEngine.Random.Range(1f, 2.6f), Muere = Time.time + UnityEngine.Random.Range(.5f, .9f) });
        }
    }

    private static void Cascos()
    {
        float dt = Time.deltaTime;
        for (int i = _cascos.Count - 1; i >= 0; i--)
        {
            var c = _cascos[i];
            if (c.G == null || Time.time > c.Muere)
            {
                if (c.G != null)
                    UnityEngine.Object.Destroy(c.G);
                _cascos.RemoveAt(i);
                continue;
            }
            c.V += Vector3.down * 9.8f * dt;
            c.G.transform.position += c.V * dt;
            c.G.transform.Rotate(300 * dt, 200 * dt, 0);
        }
    }
}
