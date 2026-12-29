// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// Los cables que se ven. Entre aparatos vecinos van ordenados: bajan por su toma, siguen por el piso en línea recta y suben a la otra; entre cintas, pegados a la baranda.
// De poste a poste van por el aire; del poste al aparato bajan pegados al palo y siguen por el piso. Uno por unión, sin formar vueltas.
using System;
using System.Collections.Generic;
using Comun;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;
namespace Ingenieria;

internal static class Hilos
{
    private const int Lados = 6, Tramos = 12;
    private const float Grueso = .011f;
    private static readonly Dictionary<(ushort, ushort), (GameObject G, Vector3 A, Vector3 B, Vector3 M)> _h = new();
    private static Material _mat;
    private static bool _orden;
    internal static int Hay =>
    _h.Count;

    internal static void Olvidar()
    {
        foreach (var x in _h.Values) Borra(x.G);
        _h.Clear();
        _suena = -1;
    }

    private static void Borra(GameObject g)
    {
        if (g == null)
            return;
        var m = g.GetComponent<MeshFilter>()?.sharedMesh;
        if (m != null)
            UnityEngine.Object.Destroy(m);
        UnityEngine.Object.Destroy(g);
    }

    private static List<(Puesta A, Puesta B)> _van = new();
    private static int _sigue = -1;

    /// <summary>Deja puestos justo estos cables. Los que ya estaban no se tocan; los nuevos se tienden de a pocos para no dar un tirón.</summary>
    internal static void Poner(List<(Puesta A, Puesta B)> l)
    {
        if (_orden != Config.Orden.Value)
        {
            _orden = Config.Orden.Value;
            Olvidar();
        }
        var van = new HashSet<(ushort, ushort)>();
        foreach (var (a, b) in l) van.Add((a.A.Num, b.A.Num));
        var sobran = new List<(ushort, ushort)>();
        foreach (var x in _h)
            if (!van.Contains(x.Key))
                sobran.Add(x.Key);
        foreach (var k in sobran)
        {
            Borra(_h[k].G);
            _h.Remove(k);
        }
        _van = l;
        _sigue = 0;
    }

    internal static void Paso()
    {
        if (_sigue < 0)
        {
            Repasa();
            return;
        }
        int hace = 0;
        for (; _sigue < _van.Count && hace < 15; _sigue++)
        {
            var (a, b) = _van[_sigue];
            if (a == null || b == null || a.A == null || b.A == null)
                continue;
            var k = (a.A.Num, b.A.Num);
            var p = a.transform.Find("WireHookPoint");
            var q = b.transform.Find("WireHookPoint");
            if (p == null || q == null)
                continue;
            Vector3 de = p.position, al = q.position;
            if (_h.TryGetValue(k, out var y))
            {
                if (y.G != null && (y.A - de).sqrMagnitude + (y.B - al).sqrMagnitude < .0025f)
                    continue;
                Borra(y.G);
            }
            var u = Rutas(a, b, de, al);
            _h[k] = (Tender(u), de, al, Media(u));
            hace++;
            if (_suena > 0 && Time.time > _suena)
            {
                _suena = Time.time + .6f;
                Inge.Sonar("event:/SotF Events/player sounds/ElectricGrid/ElectricGrid_Connect", al, .55f);
            }
        }
        if (_sigue >= _van.Count)
        {
            _sigue = -1;
            if (_suena < 0) _suena = Time.time + 4;
        }
    }

    private static float _suena = -1;     // al cargar la partida no suena: solo cuando se une algo nuevo
    private static float _repasa;
    private static int _cual;

    private static Vector3 Media(List<List<Vector3>> r)
    {
        var m = Vector3.zero;
        int n = 0;
        foreach (var c in r)
            foreach (var p in c)
            {
                m += p;
                n++;
            }
        return m / Mathf.Max(1, n);
    }

    /// <summary>Uno cada segundo y medio, de los cercanos: si quitaron o pusieron el piso por donde pasaba, se vuelve a tender para que no quede en el aire.</summary>
    private static void Repasa()
    {
        if (!_orden || Time.time < _repasa || _van.Count == 0 || TheForest.Utils.LocalPlayer.Transform == null)
            return;
        _repasa = Time.time + 1.5f;
        var yo = TheForest.Utils.LocalPlayer.Transform.position;
        for (int i = 0; i < _van.Count; i++)
        {
            _cual = (_cual + 1) % _van.Count;
            var (a, b) = _van[_cual];
            if (a == null
            || b == null
            || a.A == null
            || b.A == null
            || !_h.TryGetValue((a.A.Num, b.A.Num), out var y)
            || (y.A - yo).sqrMagnitude > 400)
                continue;
            var u = Rutas(a, b, y.A, y.B);
            var m = Media(u);
            if ((m - y.M).sqrMagnitude > .0002f)
            {
                Borra(y.G);
                _h[(a.A.Num, b.A.Num)] = (Tender(u), y.A, y.B, m);
            }
            return;
        }
    }

    // ---------- por dónde va ----------
    private static bool Choca(Vector3 o, Vector3 d, float l, out RaycastHit h)
    {
        for (int i = 0; i < 6 && l > .01f; i++)
        {
            if (!Physics.Raycast(o, d, out h, l, ~0, QueryTriggerInteraction.Ignore))
                return false;
            var c = h.collider;
            if (c.GetComponentInParent<Puesta>() == null
            && c.GetComponentInParent<CharacterController>() == null
            && c.GetComponentInParent<Rigidbody>() == null)
                return true;
            float a = h.distance + .02f;
            o += d * a;
            l -= a;
        }
        h = default;
        return false;
    }

    private static float Piso(Vector3 p) =>
        Choca(p + Vector3.up * .7f, Vector3.down, 3.2f, out var h) ? h.point.y + .05f : p.y + .05f;

    /// <summary>De un pie a otro por el piso, con una esquina recta y siguiendo el terreno. De las dos esquinas posibles, la que no choque con nada.</summary>
    private static void PorPiso(List<Vector3> r, Vector3 p, Vector3 q, Vector3 f)
    {
        f.y = 0;
        f = f.sqrMagnitude < .01f ? Vector3.forward : f.normalized;
        float s = Vector3.Dot(q - p, f);
        var e1 = p + f * s;
        var e2 = q - f * s;
        e1.y = e2.y = (p.y + q.y) / 2;
        int Topa(Vector3 e)
        {
            int n = 0;
            foreach (var (a, b) in new[] { (p, e), (e, q) })
            {
                var d = b - a;
                d.y = 0;
                float l = d.magnitude;
                if (l > .1f && Choca(a + Vector3.up * .3f, d / l, l, out _))
                    n++;
            }
            return n;
        }
        var c = Topa(e2) < Topa(e1) ? e2 : e1;
        Seguir(r, p, c);
        Seguir(r, c, q);
    }

    private static void Seguir(List<Vector3> r, Vector3 a, Vector3 b)
    {
        float l = new Vector2(b.x - a.x, b.z - a.z).magnitude;
        if (l < .03f)
            return;
        int n = Mathf.Max(1, Mathf.CeilToInt(l / .3f));
        for (int k = 0; k <= n; k++)
        {
            var x = Vector3.Lerp(a, b, k / (float)n);
            x.y = Piso(x);
            r.Add(x);
        }
    }

    /// <summary>Lo pegado al palo, de la punta al pie: por el brazo, hacia abajo y al piso.</summary>
    private static List<Vector3> Baja(Puesta p, Vector3 hacia)
    {
        var t = p.transform;
        var l = t.InverseTransformPoint(hacia);
        var u = Obra.Puntas(p.Tipo);
        var x = u[0];
        foreach (var i in u)
            if (i.y < x.y - .01f || Mathf.Abs(i.y - x.y) < .01f && Mathf.Abs(i.x - l.x) < Mathf.Abs(x.x - l.x))
                x = i;
        var d = new Vector3(l.x, 0, l.z);
        d = d.sqrMagnitude < .01f ? Vector3.right : d.normalized;
        if (d.z > .8f)
            d = new Vector3(d.x < 0 ? -1 : 1, 0, 0);     // de frente está la toma
        (float Y, float R)[] c = p.Tipo switch { Tipo.Poste or Tipo.PosteDoble => new[] { (x.y - .16f, .062f), (.05f, .066f) }, Tipo.Farol => new[] { (2.2f, .045f), (1.1f, .06f), (.85f, .11f), (.12f, .15f), (.07f, .25f) }, _ => new[] { (x.y - .22f, .032f), (.10f, .034f), (.05f, .12f) } };
        var r = new List<Vector3> { t.TransformPoint(x) };
        foreach (var (y, g) in c) r.Add(t.TransformPoint(d * g + Vector3.up * y));
        return r;
    }

    private static Vector3[] Puntas(Puesta p)
    {
        var u = Obra.Puntas(p.Tipo);
        if (u == null)
            return null;
        var r = new Vector3[u.Length];
        for (int i = 0; i < r.Length; i++)
            r[i] = p.transform.TransformPoint(u[i]);
        return r;
    }

    private static List<Vector3> Cuelga(Vector3 a, Vector3 b, float cae)
    {
        var c = new List<Vector3>();
        for (int i = 0; i <= Tramos; i++)
        {
            float t = i / (float)Tramos;
            c.Add(Vector3.Lerp(a, b, t) + Vector3.down * cae * 4 * t * (1 - t));
        }
        return c;
    }

    private static List<List<Vector3>> Rutas(Puesta a, Puesta b, Vector3 de, Vector3 al)
    {
        var r = new List<List<Vector3>>();
        var u = Puntas(a);
        var v = Puntas(b);
        float Cae(Vector3 p, Vector3 q)
        {
            float d = Vector3.Distance(p, q);
            return Mathf.Min(.03f + d * d * .0035f, .85f);
        }
        if (u != null && v != null)
        {
            if (u.Length % 2 == 0 && v.Length % 2 == 0)
            {
                bool cruza = (u[0] - v[0]).magnitude + (u[1] - v[1]).magnitude > (u[0] - v[1]).magnitude + (u[1] - v[0]).magnitude;
                for (int i = 0; i < Math.Min(u.Length, v.Length); i++)
                {
                    var q = v[cruza ? i ^ 1 : i];
                    r.Add(Cuelga(u[i], q, Cae(u[i], q)));
                }
                return r;
            }
            Vector3 x = u[0], y = v[0];
            foreach (var i in u)
                foreach (var j in v)
                    if ((i - j).sqrMagnitude < (x - y).sqrMagnitude - .0001f)
                    {
                        x = i;
                        y = j;
                    }
            r.Add(Cuelga(x, y, Cae(x, y)));
            return r;
        }
        if (u != null || v != null)
        {
            var po = u != null ? a : b;
            var ap = u != null ? b : a;
            var o = u != null ? al : de;
            if (_orden)
            {
                var c = Baja(po, o);
                var fin = c[^1];
                fin.y = po.transform.position.y;
                PorPiso(c, fin, new Vector3(o.x, ap.transform.position.y, o.z), ap.transform.forward);
                c.Add(o);
                r.Add(Redondo(c.ToArray()));
                return r;
            }
            var l = u ?? v;
            var x = l[0];
            foreach (var i in l)
                if ((i - o).sqrMagnitude < (x - o).sqrMagnitude)
                    x = i;
            r.Add(Cuelga(x, o, .03f + Vector3.Distance(x, o) * .03f));
            return r;
        }
        if (!_orden)
        {
            r.Add(Cuelga(de, al, Mathf.Min(.06f + Vector3.Distance(de, al) * .07f, .26f)));
            return r;
        }
        // con esquinas rectas: primero a lo largo del aparato, después de lado
        var d = al - de;
        var f = a.transform.forward;
        f.y = 0;
        f.Normalize();
        float s = d.x * f.x + d.z * f.z;
        var e = new Vector3(de.x + f.x * s, 0, de.z + f.z * s);
        if (a.A.EsCinta && b.A.EsCinta && Mathf.Abs(d.y) < .4f)
        {
            r.Add(Redondo(new[] { de, new Vector3(e.x, de.y, e.z), new Vector3(e.x, al.y, e.z), al }));
            return r;
        }
        var w = new List<Vector3> { de };
        PorPiso(w, new Vector3(de.x, a.transform.position.y, de.z), new Vector3(al.x, b.transform.position.y, al.z), a.transform.forward);
        w.Add(al);
        r.Add(Redondo(w.ToArray()));
        return r;
    }

    /// <summary>El mismo camino con las esquinas suavizadas y sin puntos repetidos.</summary>
    private static List<Vector3> Redondo(Vector3[] c)
    {
        var l = new List<Vector3>();
        foreach (var p in c)
            if (l.Count == 0 || (p - l[^1]).sqrMagnitude > .0009f)
                l.Add(p);
        if (l.Count < 3)
            return l;
        var r = new List<Vector3> { l[0] };
        for (int i = 1; i < l.Count - 1; i++)
        {
            Vector3 x = l[i - 1] - l[i], y = l[i + 1] - l[i];
            float g = Mathf.Min(.07f, Mathf.Min(x.magnitude, y.magnitude) * .45f);
            if (Vector3.Angle(-x, y) < 4)
            {
                r.Add(l[i]);
                continue;
            }
            Vector3 p = l[i] + x.normalized * g, q = l[i] + y.normalized * g;
            for (int k = 0; k <= 4; k++)
            {
                float t = k / 4f;
                r.Add((1 - t) * (1 - t) * p + 2 * t * (1 - t) * l[i] + t * t * q);
            }
        }
        r.Add(l[^1]);
        return r;
    }

    private static GameObject Tender(List<List<Vector3>> rutas)
    {
        if (_mat == null)
            _mat = Modelos.Liso(new Color(.035f, .035f, .04f), .45f);
        var g = new GameObject("IngenieriaHilo") { hideFlags = HideFlags.DontSave };
        var o = rutas[0][0];
        g.transform.position = o;
        int nv = 0, ns = 0;
        foreach (var c in rutas)
        {
            nv += c.Count * Lados;
            ns += (c.Count - 1) * Lados * 6;
        }
        var v = new Vector3[nv];
        var n = new Vector3[nv];
        var s = new int[ns];
        int f = 0, z = 0;
        foreach (var c in rutas)
        {
            int m1 = c.Count - 1;
            var x = Vector3.zero;
            for (int i = 0; i <= m1; i++)
            {
                var va = (c[Math.Min(i + 1, m1)] - c[Math.Max(i - 1, 0)]).normalized;
                if (i == 0)
                    x = Vector3.Cross(va, Mathf.Abs(va.y) > .9f ? Vector3.right : Vector3.up);
                x = (x - va * Vector3.Dot(x, va)).normalized;
                var y = Vector3.Cross(x, va);     // el giro se arrastra de un punto al otro: así no se retuerce en las esquinas
                for (int j = 0; j < Lados; j++)
                {
                    float w = j * Mathf.PI * 2 / Lados;
                    var r = x * Mathf.Cos(w) + y * Mathf.Sin(w);
                    int q = z + i * Lados + j, u = z + i * Lados + (j + 1) % Lados;
                    v[q] = c[i] - o + r * Grueso;
                    n[q] = r;
                    if (i == m1)
                        continue;
                    s[f++] = q;
                    s[f++] = u;
                    s[f++] = q + Lados;
                    s[f++] = u;
                    s[f++] = u + Lados;
                    s[f++] = q + Lados;
                }
            }
            z += c.Count * Lados;
        }
        var m = new Mesh { name = "IngenieriaHilo" };
        m.vertices = v;
        m.normals = n;
        m.uv = new Vector2[nv];
        m.SetTriangles((Il2CppStructArray<int>)s, 0);
        m.RecalculateTangents();
        m.RecalculateBounds();
        g.AddComponent<MeshFilter>().sharedMesh = m;
        var e = g.AddComponent<MeshRenderer>();
        e.sharedMaterial = _mat;
        e.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return g;
    }
}
