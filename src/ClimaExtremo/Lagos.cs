// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// Los lagos se desbordan: cerca de cada jugador se arma una lámina de agua que sigue el terreno, sube con la inundación y vuelve a bajar.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using RedLoader;
using Sons.Atmosphere;
using TheForest.Utils;
using UnityEngine;
namespace ClimaExtremo;

internal static class Lagos
{
    private sealed class Lago
    {
        internal Transform Raiz;
        internal Collider Cara;
        internal Bounds B;
        internal float Y, CaraY;
        internal readonly List<Renderer> Disco = new();
        internal GameObject Hoja;
        internal FreezeWater Hielo;
        internal bool Mojado, Fallo;
        internal int Nx, Nz;
        internal float X0, Z0, Celda, Tope;
        internal bool[] Agua;
    }

    private const float Cerca = 260f, Lejos = 330f, Orilla = 24f, Desague = 16f;
    private static List<Lago> _todos;
    private static IEnumerator<int> _obra;
    private static Lago _deQuien;
    private static float _sube, _prox;
    private static string _roto;
    internal static int Cuantos =>
        _todos?.Count ?? -1;

    internal static int Vivos
    {
        get
        {
            int n = 0;
            if (_todos != null)
                foreach (var l in _todos)
                    if (l.Hoja != null)
                        n++;
            return n;
        }
    }

    internal static double Peor;

    internal static void Olvidar()
    {
        if (_todos != null)
            foreach (var l in _todos)
                Quitar(l);
        _todos = null;
        _obra = null;
        _deQuien = null;
        _sube = 0;
    }

    /// <summary>Una vez, al cargar: buscarlos por todo el mundo congela el juego un instante.</summary>
    internal static void Buscar()
    {
        _todos = new();
        foreach (var f in UnityEngine.Object.FindObjectsOfType<FreezeWater>(true))
        {
            var r = f.transform.parent;
            if (r == null || r.name.StartsWith("Cave"))
                continue;
            var l = new Lago { Raiz = r, Hielo = f };
            for (int i = 0; i < r.childCount; i++)
            {
                var c = r.GetChild(i);
                if (c.name.Contains("Surface"))
                    l.Cara = c.GetComponent<Collider>();
                else if (c != f.transform && !c.name.Contains("Zone"))
                    foreach (var x in c.GetComponentsInChildren<Renderer>(true))
                        if (x.gameObject.layer == 4)
                            l.Disco.Add(x);
            }
            if (l.Cara == null || l.Disco.Count == 0)
                continue;
            l.B = l.Cara.bounds;
            var su = l.Disco[0].bounds;
            if (l.B.size.x < 6 || su.size.y > 1.5f)
                continue;
            l.Y = su.center.y;
            l.CaraY = l.Cara.transform.position.y;
            _todos.Add(l);
        }
    }

    /// <summary>Dos veces por segundo: cuánto han subido ya, en metros.</summary>
    internal static void Turno(float sube)
    {
        if (sube < .015f)
        {
            if (_sube > 0)
            {
                _sube = 0;
                _obra = null;
                _deQuien = null;
                if (_todos != null)
                    foreach (var l in _todos)
                        Quitar(l);
            }
            return;
        }
        if (_todos == null || _todos.Count == 0 && _sube == 0)
            Buscar();
        _sube = sube;
        var p = LocalPlayer.Transform.position;
        float t = Time.unscaledTime;
        if (t > _prox)
        {
            _prox = t + 2f;
            Lago m = null;
            float d = Cerca;
            foreach (var l in _todos)
            {
                if (l.Raiz == null)
                    continue;
                float x = Mathf.Sqrt(l.B.SqrDistance(new Vector3(p.x, l.B.center.y, p.z)));
                if (l.Hoja != null)
                {
                    if (x > Lejos)
                        Quitar(l);
                    continue;
                }
                if (l.Fallo || x >= d || Mathf.Abs(p.y - l.Y) > 160f || l.Hielo != null && l.Hielo.IsFrozen)
                    continue;
                d = x;
                m = l;
            }
            if (m != null && _obra == null)
            {
                _deQuien = m;
                _obra = Armar(m);
            }
        }
        foreach (var l in _todos) if (l.Hoja != null) Nivel(l);
    }

    private static void Nivel(Lago l)
    {
        float y = l.Y + Mathf.Min(_sube, l.Tope);
        var p = l.Hoja.transform.position;
        if (Mathf.Abs(p.y - y) < .004f)
            return;
        p.y = y;
        l.Hoja.transform.position = p;
        l.Hoja.transform.localScale = new Vector3(1, Mathf.Clamp(Mathf.Min(_sube, l.Tope) / l.Tope, .02f, 1), 1);
        if (l.Cara != null)
        {
            var q = l.Cara.transform.position;
            q.y = l.CaraY + y - l.Y;
            l.Cara.transform.position = q;
        }
    }

    /// <summary>Cada cuadro un pedacito, para que armar un lago grande no se sienta.</summary>
    internal static void Cuadro()
    {
        if (_obra == null)
            return;
        var r = Stopwatch.StartNew();
        try
        {
            while (r.Elapsed.TotalMilliseconds < 1.2)
                if (!_obra.MoveNext())
                {
                    _obra = null;
                    _deQuien = null;
                    _prox = 0;
                    break;
                }
        }
        catch (Exception ex)
        {
            _obra = null;
            if (_deQuien != null)
            {
                _deQuien.Fallo = true;
                Quitar(_deQuien);
            }
            var s = ex.ToString();
            if (s != _roto)
            {
                _roto = s;
                RLog.Error("[Clima] lago: " + s);
            }
        }
        Peor = Math.Max(Peor, r.Elapsed.TotalMilliseconds);
    }

    private static void Quitar(Lago l)
    {
        try
        {
            if (l.Hoja != null)
            {
                var f = l.Hoja.GetComponent<MeshFilter>();
                if (f != null && f.sharedMesh != null)
                    UnityEngine.Object.Destroy(f.sharedMesh);
                var ma = l.Hoja.GetComponent<MeshRenderer>()?.sharedMaterial;
                if (ma != null)
                    UnityEngine.Object.Destroy(ma);
                UnityEngine.Object.Destroy(l.Hoja);
                l.Hoja = null;
            }
            if (!l.Mojado)
                return;
            l.Mojado = false;
            foreach (var x in l.Disco)
                if (x != null)
                    x.enabled = true;
            if (l.Cara != null)
            {
                var q = l.Cara.transform.position;
                q.y = l.CaraY;
                l.Cara.transform.position = q;
            }
        }
        catch { }
    }

    private static IEnumerator<int> Armar(Lago l)
    {
        float alto = Mathf.Max(.2f, Clima.LagoMaximo), nivel = l.Y + alto, c = Mathf.Clamp(Mathf.Max(l.B.size.x, l.B.size.z) / 105f, 1.4f, 5.5f), borde = Orilla + 2 * c;
        int nx = Mathf.CeilToInt((l.B.size.x + 2 * borde) / c) + 1, nz = Mathf.CeilToInt((l.B.size.z + 2 * borde) / c) + 1;
        float x0 = l.B.min.x - borde, z0 = l.B.min.z - borde;
        var h = new float[nx * nz];
        var d = new float[nx * nz];
        var baja = new float[nx * nz];
        var cola = new Queue<int>();
        for (int i = 0; i < h.Length; i++)
        {
            float x = x0 + i % nx * c, z = z0 + i / nx * c;
            h[i] = Rayos.Suelo(x, z);
            d[i] = 1e9f;
            if (x > l.B.min.x - c
            && x < l.B.max.x + c
            && z > l.B.min.z - c
            && z < l.B.max.z + c
            && h[i] < l.Y + .4f
            && l.Cara.Raycast(new Ray(new Vector3(x, l.B.max.y + 3f, z), Vector3.down), out _, l.B.size.y + 6f))
            {
                d[i] = 0;
                cola.Enqueue(i);
            }
            if (i % 24 == 23)
                yield return 0;
        }
        // el agua avanza por lo que queda más bajo que el nivel nuevo. Donde el terreno cae está el desagüe: por ahí se escapa y no sube; con muchos desagües, el lago entero sube menos
        var origen = cola.ToArray();
        var sale = new float[nx * nz];
        var fuga = new List<int>();
        for (int paso = 0; paso < 2; paso++)
        {
            if (paso > 0)
            {
                alto *= .51f;
                nivel = l.Y + alto;
                fuga.Clear();
                for (int i = 0; i < d.Length; i++)
                    if (d[i] > 0)
                        d[i] = 1e9f;
                foreach (var i in origen)
                    cola.Enqueue(i);
                yield return 0;
            }
            int van = 0;
            while (cola.Count > 0)
            {
                int i = cola.Dequeue();
                int x = i % nx, z = i / nx;
                bool escapa = false;
                for (int k = 0; k < 4; k++)
                {
                    int a = x + (k == 0 ? 1 : k == 1 ? -1 : 0), v = z + (k == 2 ? 1 : k == 3 ? -1 : 0);
                    if (a < 0 || v < 0 || a >= nx || v >= nz)
                        continue;
                    int j = v * nx + a;
                    if (d[j] == 0)
                        continue;
                    if (h[j] < l.Y - .5f)
                    {
                        escapa = true;
                        continue;
                    }
                    if (d[j] <= d[i] + c || h[j] >= nivel || d[i] + c > Orilla)
                        continue;
                    d[j] = d[i] + c;
                    cola.Enqueue(j);
                }
                if (escapa)
                    fuga.Add(i);
                if (++van % 400 == 0)
                    yield return 0;
            }
            if (fuga.Count <= 6 + 1.2f * Mathf.Sqrt(origen.Length)) break;
        }
        // cuánto falta para el desagüe más próximo
        for (int i = 0; i < sale.Length; i++)
            sale[i] = 1e9f;
        foreach (var i in fuga)
            if (sale[i] > 0)
            {
                sale[i] = 0;
                cola.Enqueue(i);
            }
        int va2 = 0;
        while (cola.Count > 0)
        {
            int i = cola.Dequeue();
            int x = i % nx, z = i / nx;
            for (int k = 0; k < 4; k++)
            {
                int a = x + (k == 0 ? 1 : k == 1 ? -1 : 0), v = z + (k == 2 ? 1 : k == 3 ? -1 : 0);
                if (a < 0 || v < 0 || a >= nx || v >= nz)
                    continue;
                int j = v * nx + a;
                float s = sale[i] + c;
                if (d[j] > 1e8f || s >= sale[j] || s > Desague)
                    continue;
                sale[j] = s;
                cola.Enqueue(j);
            }
            if (++va2 % 400 == 0)
                yield return 0;
        }
        // la altura de cada punto cuando está lleno; mientras sube, todo crece en la misma proporción
        var y = new float[h.Length];
        var plano = new bool[h.Length];
        for (int i = 0; i < h.Length; i++)
        {
            bool toca = d[i] < 1e8f;
            float k = Mathf.SmoothStep(1, 0, sale[i] / Desague), o = Mathf.SmoothStep(0, 1, (d[i] - Orilla * .5f) / (Orilla * .5f));
            plano[i] = toca && k < .55f && o < .55f;
            y[i] = !toca
                ? h[i] >= nivel ? 0 : Mathf.Min(0, Mathf.Max(h[i], l.Y) - .5f - nivel)
                : Mathf.Min(-alto * k, Mathf.Min(0, h[i] - .12f - nivel) * o);
            if (i % 1500 == 0)
                yield return 0;
        }
        float px = l.B.center.x, pz = l.B.center.z;
        var cual = new int[h.Length];
        var vs = new List<Vector3>();
        var ts = new List<int>();
        l.Agua = new bool[h.Length];
        bool Cae(int i) => d[i] > 1e8f && h[i] < l.Y - .5f;
        int V(int i)
        {
            if (cual[i] == 0)
            {
                vs.Add(new Vector3(x0 + i % nx * c - px, y[i], z0 + i / nx * c - pz));
                cual[i] = vs.Count;
            }
            return cual[i] - 1;
        }
        for (int i = 0; i < h.Length; i++)
        {
            int x = i % nx, z = i / nx;
            if (x == nx - 1 || z == nz - 1)
                continue;
            int a = i, b = i + 1, e = i + nx, f = i + nx + 1;
            if (i % 700 == 0)
                yield return 0;
            if (d[a] > 1e8f && d[b] > 1e8f && d[e] > 1e8f && d[f] > 1e8f)
                continue;
            if (Cae(a) || Cae(b) || Cae(e) || Cae(f))
                continue;
            ts.Add(V(a));
            ts.Add(V(e));
            ts.Add(V(b));
            ts.Add(V(b));
            ts.Add(V(e));
            ts.Add(V(f));
            l.Agua[i] = plano[a] || plano[b] || plano[e] || plano[f];
        }
        if (ts.Count == 0)
        {
            l.Fallo = true;
            yield break;
        }
        yield return 0;
        var me = new Mesh
        {
            indexFormat = vs.Count > 65000
                ? UnityEngine.Rendering.IndexFormat.UInt32
                : UnityEngine.Rendering.IndexFormat.UInt16
        };
        int n = vs.Count;
        var no = new Vector3[n];
        var ta = new Vector4[n];
        var uv = new Vector2[n];
        var co = new Color[n];
        for (int i = 0; i < n; i++)
        {
            no[i] = Vector3.up;
            ta[i] = new Vector4(1, 0, 0, 1);
            uv[i] = new Vector2(vs[i].x, vs[i].z) * .1f;
            co[i] = Tono;
        }
        me.vertices = vs.ToArray();
        yield return 0;
        me.normals = no;
        me.tangents = ta;
        me.uv = uv;
        yield return 0;
        me.colors = co;
        me.triangles = ts.ToArray();
        me.RecalculateBounds();
        yield return 0;
        var g = new GameObject("ClimaExtremoLago");
        g.layer = 4;
        g.tag = "Water";
        g.transform.position = new Vector3(px, l.Y, pz);
        l.Hoja = g;
        g.AddComponent<MeshFilter>().sharedMesh = me;
        var mr = g.AddComponent<MeshRenderer>();
        var ma = new Material(l.Disco[0].sharedMaterial);
        ma.SetFloat("_FoamVisibility", 0);
        mr.sharedMaterial = ma;
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        mr.enabled = false;
        yield return 0;
        // dónde se nada: rectángulos que cubren lo inundado
        var libre = (bool[])l.Agua.Clone();
        int cajas = 0;
        for (int i = 0; i < libre.Length && cajas < 90; i++)
        {
            if (!libre[i])
                continue;
            int x = i % nx, z = i / nx, w = 1, q = 1;
            while (x + w < nx - 1 && libre[i + w])
                w++;
            for (; z + q < nz - 1; q++)
            {
                bool todo = true;
                for (int k = 0; k < w; k++)
                    if (!libre[i + q * nx + k])
                    {
                        todo = false;
                        break;
                    }
                if (!todo)
                    break;
            }
            for (int b = 0; b < q; b++)
                for (int k = 0; k < w; k++)
                    libre[i + b * nx + k] = false;
            if (w * q < 3)
                continue;
            var bc = g.AddComponent<BoxCollider>();
            bc.isTrigger = true;
            bc.size = new Vector3(w * c, 14f, q * c);
            bc.center = new Vector3(x0 + (x + w * .5f) * c - px, -7f, z0 + (z + q * .5f) * c - pz);
            cajas++;
            if (cajas % 6 == 0)
                yield return 0;
        }
        l.Nx = nx;
        l.Nz = nz;
        l.X0 = x0;
        l.Z0 = z0;
        l.Celda = c;
        l.Tope = alto;
        l.Mojado = true;
        foreach (var x in l.Disco)
            if (x != null)
                x.enabled = false;
        mr.enabled = true;
        Nivel(l);
        Dicho = $"{l.Raiz.name} {nx}x{nz} celda {c:F1} puntos {n} cajas {cajas} sube {alto:F2} desagües {fuga.Count}";
    }
#if PRUEBA
    internal static void Pinta(Color c, int cola)
    {
        foreach (var l in _todos)
            if (l.Hoja != null)
            {
                var m = l.Hoja.GetComponent<MeshFilter>().sharedMesh;
                var q = new Color[m.vertexCount];
                for (int i = 0; i < q.Length; i++)
                    q[i] = c;
                m.colors = q;
                l.Hoja.GetComponent<MeshRenderer>().material.renderQueue = cola;
            }
    }

    internal static void Capa(bool hoja, bool disco, string prop)
    {
        foreach (var l in _todos)
            if (l.Hoja != null)
            {
                var r = l.Hoja.GetComponent<MeshRenderer>();
                r.enabled = hoja;
                foreach (var x in l.Disco)
                    x.enabled = disco;
                if (prop != null)
                {
                    var p = prop.Split('=');
                    r.material.SetFloat(p[0], Comun.Ordenes.F(p[1]));
                }
            }
    }

    internal static IEnumerable<string> Tinta(Vector3 p)
    {
        foreach (var l in _todos)
        {
            if (Mathf.Sqrt(l.B.SqrDistance(new Vector3(p.x, l.B.center.y, p.z))) > 12f)
                continue;
            foreach (var r in l.Disco)
            {
                var me = r.GetComponent<MeshFilter>()?.sharedMesh;
                var s = $"{l.Raiz.name}/{r.name} act {r.gameObject.activeInHierarchy} vis {r.enabled} lim {r.bounds.center} {r.bounds.size} cola {r.sharedMaterial.renderQueue} sombra {r.sharedMaterial.shader.name} vert {me?.vertexCount} lee {me?.isReadable} ";
                if (me != null && me.isReadable)
                {
                    var c = me.colors;
                    var v = me.vertices;
                    var u3 = me.uv4;
                    s += $"col {c.Length} uv4 {u3.Length} ";
                    if (c.Length > 0)
                    {
                        Vector4 a = Vector4.one * 9, b = Vector4.one * -9;
                        foreach (var q in c)
                        {
                            a = Vector4.Min(a, q);
                            b = Vector4.Max(b, q);
                        }
                        s += $"min {a} max {b} ";
                        for (int i = 0; i < c.Length; i += Math.Max(1, c.Length / 10))
                            s += $"| {r.transform.TransformPoint(v[i])} {c[i]}";
                    }
                }
                yield return s;
            }
        }
        var sh = _todos.Find(l => l.B.SqrDistance(new Vector3(p.x, l.B.center.y, p.z)) < 150)?.Disco[0].sharedMaterial;
        if (sh == null)
            yield break;
        var t = "prop ";
        for (int i = 0; i < sh.shader.GetPropertyCount(); i++)
        {
            var n = sh.shader.GetPropertyName(i);
            if (sh.shader.GetPropertyType(i) is UnityEngine.Rendering.ShaderPropertyType.Float or UnityEngine.Rendering.ShaderPropertyType.Range)
                t += $"{n}={sh.GetFloat(n):0.##} ";
        }
        yield return t;
        foreach (var r in UnityEngine.Object.FindObjectsOfType<RamSpline>())
        {
            var mr = r.GetComponent<MeshRenderer>();
            if (mr == null || mr.bounds.SqrDistance(p) > 100)
                continue;
            var me = r.GetComponent<MeshFilter>()?.sharedMesh;
            yield return $"rio {r.name} lim {mr.bounds.center} {mr.bounds.size} cola {mr.sharedMaterial?.renderQueue} mat {mr.sharedMaterial?.name} lee {me?.isReadable}";
        }
    }

    internal static IEnumerable<string> Lista(Vector3 p, int n)
    {
        var l = new List<Lago>(_todos ?? new());
        l.Sort((a, b) => a.B.SqrDistance(new Vector3(p.x, a.B.center.y, p.z)).CompareTo(b.B.SqrDistance(new Vector3(p.x, b.B.center.y, p.z))));
        for (int i = 0; i < n && i < l.Count; i++)
        {
            var x = l[i];
            yield return FormattableString.Invariant($"{x.Raiz.name} a {Mathf.Sqrt(x.B.SqrDistance(new Vector3(p.x, x.B.center.y, p.z))):F0} m, centro {x.B.center} mide {x.B.size}, hoja {(x.Hoja == null ? "no" : x.Hoja.transform.position.y.ToString("F2"))}, celda {x.Celda:F1}, tope {x.Tope:F2}, fallo {x.Fallo}, hielo {x.Hielo?.IsFrozen}, disco {x.Disco.Count} {x.Disco[0].name} mat {x.Disco[0].sharedMaterial?.name} vis {x.Disco[0].enabled}, jugador y {p.y:F2}, suelo {Rayos.Suelo(p.x, p.z):F2}");
        }
    }
#endif
    internal static Color Tono = Color.white;
    internal static string Dicho;

    /// <summary>¿El agua del lago ya tapa este punto?</summary>
    internal static bool Cubre(Vector3 p)
    {
        if (_todos == null || _sube <= 0)
            return false;
        foreach (var l in _todos)
        {
            if (l.Hoja == null || l.Agua == null || p.y > l.Hoja.transform.position.y - .1f || p.y < l.Y - 14f)
                continue;
            int x = Mathf.FloorToInt((p.x - l.X0) / l.Celda), z = Mathf.FloorToInt((p.z - l.Z0) / l.Celda);
            if (x >= 0 && z >= 0 && x < l.Nx && z < l.Nz && l.Agua[z * l.Nx + x])
                return true;
        }
        return false;
    }
}
