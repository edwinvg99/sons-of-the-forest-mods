// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// El dibujo del plano en la ventana. Se pinta una vez en una imagen, solo cuando algo cambia o se le da la vuelta: no gasta cámara ni modelos.
using System;
using System.Collections.Generic;
using System.Linq;
using Construction;
using RedLoader;
using UnityEngine;
using N3 = System.Numerics.Vector3;
using NQ = System.Numerics.Quaternion;
namespace Esquemas;

internal static class Vista
{
    internal const int An = 760, Al = 560;
    private static Texture2D _t;
    private static readonly Color32[] _p = new Color32[An * Al];
    private static readonly float[] _z = new float[An * Al];
    private static readonly N3 Luz = N3.Normalize(new N3(.45f, .85f, .35f));

    // ---------- cómo es cada pieza: se mide una vez del modelo del juego ----------
    private struct Forma
    {
        internal N3 C, M, Color;
        internal bool Hueco, Nada;
    }

    private static readonly Dictionary<int, Forma> _f = new();
    private static readonly Dictionary<int, ElementProfile> _pe = new();

    internal static ElementProfile Perfil(int id)
    {
        if (_pe.Count == 0)
        {
            var l = ElementProfileDatabase._instance?._profiles;
            if (l == null)
                return null;
            foreach (var e in l)
                if (e != null)
                    _pe[e._id] = e;
        }
        return _pe.TryGetValue(id, out var p) && p != null ? p : null;
    }

    private static N3 A(Vector3 v) => new(v.x, v.y, v.z);
    private static NQ A(Quaternion q) => new(q.x, q.y, q.z, q.w);

    private static Forma De(int id)
    {
        if (_f.TryGetValue(id, out var f))
            return f;
        var p = Perfil(id);
        int item = Item(id);
        string n = p?.name ?? "";
        f = new Forma
        {
            M = new(.21f, .21f, 1.13f),
            Color = n.Contains("Door") || n.Contains("Shutter")
        ? new(.66f, .44f, .98f)
        : item switch { 78 => n.Contains("Beam") || n.Contains("Pilar") ? new(.36f, .45f, .74f) : new(.44f, .53f, .82f), 406 or 408 or 409 => new(.44f, .53f, .82f), 395 or 576 or 577 or 578 => new(.70f, .72f, .90f), 640 => new(.58f, .57f, .66f), 504 => new(.86f, .88f, .96f), _ => new(.52f, .60f, .95f) }
        };
        if (p == null || n.Contains("FakePilar") || n.Contains("Trigger"))
            f.Nada = true;
        else try
            {
                if (p._regularLodsProfile != null)
                    p = p._regularLodsProfile;
                f.Hueco = p._isWindow || id == 4;
                var r = p._prefab?.transform;
                if (r == null)
                {
                    f.Nada = item == 0;
                    if (item is 395 or 576 or 577 or 578)
                        f.M = new(.21f, .06f, 1.13f);
                }
                else
                {
                    var inv = r.worldToLocalMatrix;
                    Vector3 a = new(1e9f, 1e9f, 1e9f), b = -a;
                    foreach (var m in r.GetComponentsInChildren<MeshFilter>(true))
                    {
                        var s = m.sharedMesh;
                        if (s == null || m.GetComponent<Renderer>() == null || m.name.StartsWith("Led"))
                            continue;
                        var q = inv * m.transform.localToWorldMatrix;
                        var c = s.bounds;
                        for (int i = 0; i < 8; i++)
                        {
                            var v = q.MultiplyPoint3x4(c.center + Vector3.Scale(c.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1)));
                            a = Vector3.Min(a, v);
                            b = Vector3.Max(b, v);
                        }
                    }
                    if (b.x < a.x)
                    {
                        var s = p._prefab._size;
                        if (s == Vector3.zero)
                            f.Nada = true;
                        else
                            f.M = A(s) / 2;
                    }
                    else
                    {
                        f.C = A((a + b) / 2);
                        f.M = N3.Max(A((b - a) / 2) - new N3(.012f), new N3(.012f));
                        if (n.Contains("Rope"))
                            f.M = new(.05f, f.M.Y, .05f);
                    }
                }
            }
            catch (Exception e) { RLog.Warning($"[Esquemas] medida de {id}: {e.Message}"); }
        return _f[id] = f;
    }

    // ---------- las cajas de un plano, ya calculadas: darle la vuelta solo las gira ----------
    private struct Caja
    {
        internal N3 O, X, Y, Z, C;
    }

    private static Molde _de;
    private static Caja[] _c;
    private static N3 _medio;
    private static float _radio, _alto;

    private static void Preparar(Molde m)
    {
        if (_de == m)
            return;
        var l = new List<Caja>();
        N3 a = new(1e9f), b = -a;
        foreach (var x in m.Piezas)
            if (!x.Ya)
                foreach (var e in x.E)
                {
                    var f = De(e.Perfil);
                    if (f.Nada)
                        continue;
                    var q = A(e.Q);
                    var o = A(e.P);
                    var s = new N3(1, 1, e.L);
                    void Pon(N3 c, N3 t)
                    {
                        var k = new Caja { O = o + N3.Transform(c * s, q), X = N3.Transform(new N3(t.X, 0, 0), q), Y = N3.Transform(new N3(0, t.Y, 0), q), Z = N3.Transform(new N3(0, 0, t.Z * e.L), q), C = f.Color };
                        l.Add(k);
                        var g = N3.Abs(k.X) + N3.Abs(k.Y) + N3.Abs(k.Z);
                        a = N3.Min(a, k.O - g);
                        b = N3.Max(b, k.O + g);
                    }
                    if (f.Hueco)
                    {
                        float w = f.M.Z * .26f;
                        Pon(f.C + new N3(0, 0, f.M.Z - w), new(f.M.X, f.M.Y, w));
                        Pon(f.C - new N3(0, 0, f.M.Z - w), new(f.M.X, f.M.Y, w));
                    }
                    else
                        Pon(f.C, f.M);
                }
        _de = m;
        _c = l.ToArray();
        _medio = (a + b) / 2;
        var h = (b - a) / 2;
        _radio = l.Count == 0 ? 1 : MathF.Sqrt(h.X * h.X + h.Z * h.Z);
        _alto = l.Count == 0 ? 1 : h.Y;
    }

    internal static Texture2D Pintar(Molde m, float giro)
    {
        Trazar(m, giro);
        if (_t == null)
            _t = new Texture2D(An, Al, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        _t.SetPixels32(_p);
        _t.Apply(false, false);
        return _t;
    }

    /// <summary>El dibujo con fondo, para el archivo que se sube a la web.</summary>
    internal static string Retrato(Molde m, float giro)
    {
        Trazar(m, giro);
        for (int i = 0; i < _p.Length; i++)
            if (_p[i].a == 0)
            {
                float k = i / An / (float)Al;
                _p[i] = new Color32((byte)(16 + 18 * k), (byte)(18 + 22 * k), (byte)(34 + 44 * k), 255);
            }
        var t = new Texture2D(An, Al, TextureFormat.RGBA32, false);
        t.SetPixels32(_p);
        t.Apply(false, false);
        byte[] b = ImageConversion.EncodeToPNG(t);
        UnityEngine.Object.Destroy(t);
        return Convert.ToBase64String(b);
    }

    private static void Trazar(Molde m, float giro)
    {
        Preparar(m);
        Array.Clear(_p, 0, _p.Length);
        Array.Fill(_z, 1e9f);
        const float Pica = 27 * MathF.PI / 180;
        var q = NQ.CreateFromAxisAngle(N3.UnitX, -Pica) * NQ.CreateFromAxisAngle(N3.UnitY, giro * MathF.PI / 180);
        float alto = _alto * MathF.Cos(Pica) + _radio * MathF.Sin(Pica), k = An / 2f / MathF.Max(2.6f, MathF.Max(_radio, alto * An / Al)) * .96f;
        var luz = N3.Transform(Luz, q);
        foreach (var c in _c)
        {
            var o = N3.Transform(c.O - _medio, q);
            N3 x = N3.Transform(c.X, q), y = N3.Transform(c.Y, q), z = N3.Transform(c.Z, q);
            Cara(o, x, y, z, c.C, luz, k);
            Cara(o, y, z, x, c.C, luz, k);
            Cara(o, z, x, y, c.C, luz, k);
        }
    }

    /// <summary>La cara que da hacia uno de las dos que cruzan el eje «n».</summary>
    private static void Cara(N3 p, N3 n, N3 u, N3 v, N3 col, N3 luz, float k)
    {
        if (n.Z > 0)
            n = -n;
        if (n.Z > -1e-4f)
            return;
        var c = N3.Clamp(col * (.42f + .62f * MathF.Max(0, N3.Dot(N3.Normalize(n), luz))), N3.Zero, N3.One) * 255;
        var c32 = new Color32((byte)c.X, (byte)c.Y, (byte)c.Z, 255);
        var bo = new Color32((byte)(c32.r / 2), (byte)(c32.g / 2), (byte)(c32.b / 2 + 14), 255);
        var o = p + n;
        float det = u.X * v.Y - u.Y * v.X;
        if (MathF.Abs(det) < 1e-6f)
            return;
        float cx = o.X * k + An / 2f, cy = o.Y * k + Al / 2f, ex = (MathF.Abs(u.X) + MathF.Abs(v.X)) * k, ey = (MathF.Abs(u.Y) + MathF.Abs(v.Y)) * k;
        int x0 = Math.Max(0, (int)(cx - ex)), x1 = Math.Min(An - 1, (int)(cx + ex) + 1), y0 = Math.Max(0, (int)(cy - ey)), y1 = Math.Min(Al - 1, (int)(cy + ey) + 1);
        float iu = 1 / (det * k), gu = 1 - 1.3f / (k * MathF.Max(.02f, MathF.Sqrt(u.X * u.X + u.Y * u.Y))), gv = 1 - 1.3f / (k * MathF.Max(.02f, MathF.Sqrt(v.X * v.X + v.Y * v.Y)));
        for (int y = y0; y <= y1; y++)
        {
            float dy = y + .5f - cy;
            for (int x = x0; x <= x1; x++)
            {
                float dx = x + .5f - cx, s = (dx * v.Y - dy * v.X) * iu, t = (dy * u.X - dx * u.Y) * iu;
                if (s < -1 || s > 1 || t < -1 || t > 1)
                    continue;
                float z = o.Z + s * u.Z + t * v.Z;
                int i = y * An + x;
                if (z >= _z[i])
                    continue;
                _z[i] = z;
                _p[i] = s > gu || s < -gu || t > gv || t < -gv ? bo : c32;
            }
        }
    }

    // ---------- lo que cuesta ----------
    private static readonly Dictionary<int, int> _it = new();

    private static int Item(int perfil)
    {
        if (_it.TryGetValue(perfil, out int i))
            return i;
        var p = Perfil(perfil);
        i = p?._item != null ? p._item._id : 0;
        return _it[perfil] = i;
    }

    internal static string Nombre(int item) =>
        item switch { 78 => Comun.Idioma.T("Troncos", "Logs"), 409 => Comun.Idioma.T("Tres cuartos de tronco", "Three-quarter logs"), 408 => Comun.Idioma.T("Medios troncos", "Half logs"), 406 => Comun.Idioma.T("Cuartos de tronco", "Quarter logs"), 395 => Comun.Idioma.T("Tablones", "Planks"), _ => Comun.Modelos.Nombre(item) };

    /// <summary>Qué pide y cuánto, de lo que más a lo que menos.</summary>
    internal static List<(int Item, int N)> Contar(Molde m)
    {
        var n = new Dictionary<int, int>();
        foreach (var x in m.Piezas)
            if (!x.Ya)
                foreach (var e in x.E)
                {
                    int i = Item(e.Perfil);
                    if (i > 0)
                    {
                        n.TryGetValue(i, out int c);
                        n[i] = c + 1;
                    }
                }
        return n.OrderByDescending(x => x.Value).Select(x => (x.Key, x.Value)).ToList();
    }
}
