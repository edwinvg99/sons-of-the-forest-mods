// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// Cómo se ven las armas encantadas: vetas encendidas, cristales, rayos, partículas, runas, estela e impacto.
// Cuánto cuesta: cada poder se dibuja en una sola malla (una orden de dibujo para todo), sin luces. Con el arma guardada no se hace nada.
using System;
using System.Collections.Generic;
using System.IO;
using Comun;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using RedLoader;
using TheForest.Utils;
using UnityEngine;
using Vector3 = Comun.V3;
using Mathf = Comun.Mat;      // sin gastar memoria del juego
namespace NocheRoja;

internal static class Fulgor
{
    private const int Cabe = 260;
    private static readonly System.Random _az = new();
    private static float R() =>
    (float)_az.NextDouble();
    private static float R(float a, float b) =>
    a + (b - a) * R();

    private static Vector3 Bola()
    {
        Vector3 v;
        do v = new(R(-1, 1), R(-1, 1), R(-1, 1)); while (v.sqrMagnitude > 1);
        return v;
    }

    private struct Grano
    {
        public Vector3 P, V;
        public float Nace, Vive, De, A, Giro, VGiro, Peso, Roce;
        public byte Fila;
        public sbyte Sigue;
    }      // Fila: 0 cuerpo, 1 chispa, 2 runa, 3 brillo, 4 anillo, 5 estrella, 6 estallido

    private sealed class Lote
    {
        public Material M;
        public Texture2D T;
        public GameObject G;
        public Mesh Ma;
        public Il2CppStructArray<UnityEngine.Vector3> V;
        public Il2CppStructArray<Vector2> U;
        public float[] Pv, Pu;
        public int N, Antes;
        public readonly List<Grano> L = new();
        public float Ult;
    }

    private static readonly Lote[] _lo = new Lote[8];

    private sealed class Veta
    {
        public Material M;
        public Texture2D Mapa, Flujo;
        public Vector2 Corre;
    }

    private static readonly Veta[] _ve = new Veta[8];
    internal struct Arco { public int A, B; public float Hasta; public byte Tira; public float U; }

    internal sealed class Puesta
    {
        public GameObject Arma;
        public int Id;
        public byte E;
        public int N;
        public bool Mia, Tiro, Cuerda, Es;
        public List<Forma.Punto> P;
        public readonly List<(Transform De, Transform Luz, Renderer RDe, Renderer RLuz)> Capas = new();
        public GameObject Cris;
        public Vector3 Antes, Eje;
        public Transform Base;
        public Vector3 Centro;
        public float Largo, Medio, Deuda, Deuda2, Carga;
        public readonly Arco[] Arcos = new Arco[9];
        public Sons.Weapon.RangedWeaponController C;
        public float Golpe;
        public bool Sono;
    }

    internal static readonly List<Puesta> Puestas = new();
    internal static float Cantidad =>
    Mathf.Clamp(Config.Efectos.Value, 0f, 1.5f);

    /// <summary>La explosiva usa el fuego y el hielo usa el rayo, con otro color.</summary>
    private static int Dib(byte e) =>
        e == 6 ? 4 : e == 7 ? 2 : e;

    private static Color Tinta(byte e, float k) =>
    e == 6 ? new(k * 1.15f, k * .95f, k * .8f)
    : e == 7 ? new(k * 1.5f, k * 1.9f, k * 1.25f)
    : new(k, k, k);

    /// <summary>Con el volumen de los efectos del mod, no con el de la música.</summary>
    internal static void Suena(string n, float v, Vector3? p = null, float tono = 1f) =>
        Comun.Musica.Golpe(n, v, p, tono, Config.Volumen.Value);

    // ---------- materiales ----------
    private static Texture2D Lee(string n, TextureWrapMode w, bool alfa)
    {
        var f = Path.Combine(Modelos.Carpeta, n);
        var t = new Texture2D(2, 2, alfa ? TextureFormat.RGBA32 : TextureFormat.RGB24, true, false) { name = "Noche " + n, hideFlags = Modelos.Queda, wrapMode = w, filterMode = FilterMode.Trilinear, anisoLevel = 4 };
        ImageConversion.LoadImage(t, Relieve.Pasa(File.ReadAllBytes(f)), false);
        t.Compress(false);
        t.Apply(true, true);
        return t;
    }

    private static Lote Lo(byte e)
    {
        var l = _lo[e];
        if (l != null && l.G != null)
            return l;
        l = _lo[e] = new Lote { T = l?.T != null ? l.T : Lee($"fxa{Dib(e)}.jpg", TextureWrapMode.Clamp, false) };
        l.M = new Material(Zonas.Suma(Color.white, 1f, 0)) { name = "NocheFulgor" + e, hideFlags = Modelos.Queda, renderQueue = 3002 };
        l.M.SetTexture("_EmissiveColorMap", l.T);
        l.V = new(Cabe * 4);
        l.U = new(Cabe * 4);
        l.Pv = new float[Cabe * 12];
        l.Pu = new float[Cabe * 8];
        var i = new int[Cabe * 6];
        for (int k = 0; k < Cabe; k++)
        {
            int a = k * 4, b = k * 6;
            i[b] = a;
            i[b + 1] = a + 1;
            i[b + 2] = a + 2;
            i[b + 3] = a;
            i[b + 4] = a + 2;
            i[b + 5] = a + 3;
        }
        l.Ma = new Mesh { name = "NocheFulgor", hideFlags = Modelos.Queda };
        l.Ma.MarkDynamic();
        l.Ma.SetVertices(l.V);
        l.Ma.SetUVs(0, l.U);
        l.Ma.triangles = i;
        l.G = Modelos.Pieza(null, "NocheFulgor", l.Ma, l.M, Vector3.zero, Quaternion.identity, Vector3.one);
        l.G.hideFlags = HideFlags.HideAndDontSave;
        var r = l.G.GetComponent<MeshRenderer>();
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
        r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
        r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
        l.G.SetActive(false);
        return l;
    }

    /// <summary>Las vetas van quietas sobre el arma y la energía corre por dentro de ellas.</summary>
    private static readonly Texture2D[] _flu = new Texture2D[8];

    private static Texture2D Flujo(byte e)
    {
        int d = Dib(e);
        return _flu[d] != null ? _flu[d] : _flu[d] = Lee($"fxf{d}.jpg", TextureWrapMode.Repeat, false);
    }

    private static Veta Ve(byte e)
    {
        var v = _ve[e];
        if (v != null && v.M != null && v.Mapa != null)
            return v;
        v = _ve[e] = new Veta { Mapa = Lee($"fxv{Dib(e)}.png", TextureWrapMode.Repeat, true), Flujo = Flujo(e) };
        v.M = new Material(Zonas.Suma(Color.white, 1f, 0)) { name = "NocheVetas" + e, hideFlags = Modelos.Queda, renderQueue = 3001 };
        v.M.SetFloat("_CullMode", 2);
        v.M.SetFloat("_CullModeForward", 2);
        v.M.SetTexture("_UnlitColorMap", v.Mapa);
        v.M.SetTextureScale("_UnlitColorMap", Vector2.one * Escala[e]);
        v.M.SetTexture("_EmissiveColorMap", v.Flujo);
        v.M.SetTextureScale("_EmissiveColorMap", Vector2.one * 3f);
        return v;
    }

    private static readonly float[] Escala = { 1, 3f, 2.2f, 2.2f, 2.6f, 2.4f, 2.6f, 2.6f };
    private static readonly Vector2[] Corre = { default, new(.03f, .10f), new(.55f, .31f), new(.12f, .17f), new(.05f, .12f), new(.07f, .16f), new(.1f, .2f), new(.04f, .06f) };
    private static Material Roca(byte e) =>
        Modelos.Liso(e switch { 1 => new(.05f, .12f, .04f), 2 => new(.05f, .09f, .20f), 3 => new(.09f, .04f, .13f), 4 => new(.045f, .03f, .025f), _ => new(.13f, .015f, .02f) }, e == 4 ? .55f : .9f, .25f);

    // ---------- ponérselo a un arma ----------
    /// <summary>ScopeWorks (si está) vuelve a dibujar las armas de fuego con una lista de piezas que arma una sola vez: aquí se le pide que la rehaga.</summary>
    private static class Mirilla
    {
        private static System.Reflection.FieldInfo _p;
        private static int _v;
        private static bool _ya;
        private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<object, System.Runtime.CompilerServices.StrongBox<int>> _l = new();

        internal static void Cambio()
        {
            _v++;
            if (_ya)
                return;
            _ya = true;
            try
            {
                var a = Array.Find(AppDomain.CurrentDomain.GetAssemblies(), x => x.GetName().Name == "ScopeWorks");
                if (a == null)
                    return;
                var t = Array.Find(HarmonyLib.AccessTools.GetTypesFromAssembly(a), x => x.Name == "WeaponryOpticPresentation");
                if (t == null)
                    return;
                var m = HarmonyLib.AccessTools.Method(t, "RefreshCore");
                _p = HarmonyLib.AccessTools.Field(t, "_refreshPending");
                if (m != null && _p != null)
                    new HarmonyLib.Harmony("nocheroja.mirilla").Patch(m, prefix: new HarmonyLib.HarmonyMethod(typeof(Mirilla), nameof(Antes)));
            }
            catch (Exception ex)
            {
                RLog.Warning("[Noche] mirilla: " + ex.Message);
            }
        }

        public static void Antes(object __instance)
        {
            try
            {
                var v = _l.GetOrCreateValue(__instance);
                if (v.Value == _v)
                    return;
                v.Value = _v;
                _p.SetValue(__instance, true);
            }
            catch { }
        }
    }

    internal static Puesta Poner(GameObject arma, int id, byte e, int n, bool mia, bool es = false)
    {
        if (!es) Quitar(arma);
        if (arma == null) return null;
        if (e is 0 or > 7)
            return null;
        Modelos.Cargar("NocheRoja", "NocheRoja.bin");
        var p = new Puesta { Arma = arma, Id = id, E = e, N = Mathf.Clamp(n, 1, 3), Mia = mia, Es = es, P = Forma.Puntos(arma, es ? 90 : 260, _az, es) };
        if (p.P.Count < 8)
            return null;
        p.C = arma.GetComponentInChildren<Sons.Weapon.RangedWeaponController>(true) ?? arma.GetComponentInParent<Sons.Weapon.RangedWeaponController>();
        p.Cuerda = p.C != null && (p.C.TryCast<Sons.Weapon.BowWeaponController>() != null || id is 360 or 443 or 459);
        p.Tiro = p.C != null && !p.Cuerda && id != Encantos.Lanza;
        // el eje del arma: hacia donde más se alarga
        p.Base = arma.transform;
        var c = Vector3.zero;
        var w = new Vector3[p.P.Count];
        for (int i = 0; i < w.Length; i++)
        {
            w[i] = p.Base.InverseTransformPoint(p.P[i].Mundo);
            c += w[i];
        }
        c /= w.Length;
        var d = new Vector3(.3f, .5f, .8f);
        for (int k = 0; k < 12; k++)
        {
            var s = Vector3.zero;
            foreach (var q in w)
            {
                var x = q - c;
                s += x * Vector3.Dot(x, d);
            }
            d = s.normalized;
        }
        float a = 1e9f, b = -1e9f, m = 0;
        foreach (var q in w)
        {
            float x = Vector3.Dot(q - c, d);
            a = Mathf.Min(a, x);
            b = Mathf.Max(b, x);
            m += (q - c - d * x).magnitude;
        }
        p.Eje = d;
        p.Centro = c + d * (a + b) / 2;
        float esc = p.Base.lossyScale.x;
        p.Largo = (b - a) * esc;
        p.Medio = m / w.Length * esc;
        p.Antes = Medio(p);
        var ve = Ve(e);
        foreach (var r in arma.GetComponentsInChildren<Renderer>(es))
        {
            if (!es && (!r.enabled || Forma.EsBala(r.name))
                || r.name.StartsWith("Noche")
                || r.name.StartsWith("Skin")
                || r.bounds.size.magnitude > 3f)
                continue;
            var piel = r.TryCast<SkinnedMeshRenderer>();
            var malla = piel != null ? piel.sharedMesh : r.GetComponent<MeshFilter>()?.sharedMesh;
            if (malla == null || r.sharedMaterial == null)
                continue;
            var g = new GameObject("NocheVetas") { layer = r.gameObject.layer, hideFlags = HideFlags.DontSave };
            g.transform.SetParent(r.transform, false);
            Renderer z;
            if (piel != null)
            {
                var q = g.AddComponent<SkinnedMeshRenderer>();
                q.sharedMesh = malla;
                q.bones = piel.bones;
                q.rootBone = piel.rootBone;
                q.localBounds = piel.localBounds;
                z = q;
            }
            else
            {
                g.AddComponent<MeshFilter>().sharedMesh = malla;
                z = g.AddComponent<MeshRenderer>();
            }
            Ligero(z);
            z.renderingLayerMask = r.renderingLayerMask;
            int sub = malla.subMeshCount;
            if (sub > 1)
            {
                var ms = new Material[sub];
                Array.Fill(ms, ve.M);
                z.sharedMaterials = ms;
            }
            else
                z.sharedMaterial = ve.M;
            p.Capas.Add((r.transform, g.transform, r, z));
        }
        if (p.N >= 2) Cristales(p);
        Puestas.Add(p);
        Mirilla.Cambio();
        return p;
    }

    /// <summary>La flecha que está puesta en el arco. El juego la crea y la cambia cuando quiere, así que se mira cada rato.</summary>
    internal static void Flecha(GameObject arma, int id, byte e, bool mia)
    {
        if (arma == null || !arma.activeInHierarchy)
            return;
        foreach (var r in arma.GetComponentsInChildren<Renderer>(false))
        {
            if (!r.enabled || !Forma.EsBala(r.name))
                continue;
            var g = r.gameObject;
            Puesta ya = null;
            foreach (var p in Puestas)
                if (p.Arma == g)
                {
                    ya = p;
                    break;
                }
            if (ya != null && ya.E == e || ya == null && e == 0)
                continue;
            Quitar(g);
            if (e != 0)
                Poner(g, id, e, 1, mia, true);
        }
    }

    private static void Ligero(Renderer z)
    {
        z.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        z.receiveShadows = false;
        z.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
        z.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
    }

    private static Vector3 Medio(Puesta p) => p.Base.TransformPoint(p.Centro);

    internal static void Quitar(GameObject arma)
    {
        for (int i = Puestas.Count - 1; i >= 0; i--)
        {
            var p = Puestas[i];
            if (p.Arma != null && arma != null && p.Arma != arma && !p.Arma.transform.IsChildOf(arma.transform))
                continue;
            foreach (var c in p.Capas)
                if (c.Luz != null)
                    UnityEngine.Object.Destroy(c.Luz.gameObject);
            if (p.Cris != null)
                UnityEngine.Object.Destroy(p.Cris);
            Puestas.RemoveAt(i);
        }
    }

    /// <summary>Si el arma tiene puesto ese poder y su dibujo sigue vivo: el juego y las skins rehacen las piezas cuando quieren.</summary>
    internal static bool Tiene(GameObject arma, byte e, int n)
    {
        foreach (var p in Puestas)
            if (p.Arma == arma && p.E == e && p.N == Mathf.Clamp(n, 1, 3))
            {
                foreach (var c in p.Capas)
                    if (c.Luz == null || c.RDe == null)
                        return false;
                return p.Capas.Count > 0;
            }
        return false;
    }

    /// <summary>Deja listo un poder antes de usarlo, para que no dé un tirón al sacarlo. Una cosa por llamada; falso cuando ya no falta nada.</summary>
    internal static bool Prepara(byte e)
    {
        if (_ve[e]?.Mapa == null)
        {
            Ve(e);
            return true;
        }
        if (_lo[e]?.G == null)
        {
            Lo(e);
            return true;
        }
        return false;
    }

    internal static bool Lista(byte e) => _mo[e] != null;
    // en la mochila: el mismo dibujo del poder sobre la pieza, con su propio brillo
    private static readonly Material[] _mo = new Material[8];

    private static Material Mo(byte e)
    {
        if (_mo[e] == null)
        {
            var m = _mo[e] = new Material(Zonas.Suma(Color.white, 1f, 0)) { name = "NocheMochila" + e, hideFlags = Modelos.Queda, renderQueue = 3001 };
            m.SetFloat("_CullMode", 2);
            m.SetFloat("_CullModeForward", 2);
            m.SetTexture("_UnlitColorMap", Texture2D.blackTexture);
            m.SetTexture("_EmissiveColorMap", Flujo(e));
            m.SetTextureScale("_EmissiveColorMap", Vector2.one * 3f);
        }
        return _mo[e];
    }

    internal static void Enciende(byte e, float t, bool puesta)
    {
        var m = Mo(e);
        m.SetColor("_EmissiveColor", Tinta(e, (puesta ? 5.2f + 2.2f * Mathf.Sin(t * 4f) : 3.2f) * Zonas.Tono_));
        m.SetTextureOffset("_EmissiveColorMap", new Vector2(Mathf.Repeat(Corre[e].x * t, 1), Mathf.Repeat(Corre[e].y * t, 1)));
    }

    internal static GameObject Brilla(MeshRenderer r, byte e)
    {
        var malla = r.GetComponent<MeshFilter>()?.sharedMesh;
        if (malla == null)
            return null;
        var g = new GameObject("NocheVetas") { layer = r.gameObject.layer, hideFlags = HideFlags.DontSave };
        g.transform.SetParent(r.transform, false);
        g.AddComponent<MeshFilter>().sharedMesh = malla;
        var z = g.AddComponent<MeshRenderer>();
        Ligero(z);
        z.renderingLayerMask = r.renderingLayerMask;
        var ms = new Material[malla.subMeshCount];
        Array.Fill(ms, Mo(e));
        z.sharedMaterials = ms;
        return g;
    }

    internal static void QuitarTodo()
    {
        foreach (var p in Puestas)
        {
            foreach (var c in p.Capas)
                if (c.Luz != null)
                    UnityEngine.Object.Destroy(c.Luz.gameObject);
            if (p.Cris != null)
                UnityEngine.Object.Destroy(p.Cris);
        }
        Puestas.Clear();
        _tiros.Clear();
        foreach (var l in _lo)
            if (l != null)
            {
                l.L.Clear();
                l.N = 0;
                if (l.G != null)
                    l.G.SetActive(false);
            }
    }

    /// <summary>Cristales que le brotan alrededor del agarre y se van haciendo chicos hacia las puntas. Nunca donde va la mano ni encima de la mira.</summary>
    private static void Cristales(Puesta p)
    {
        var V = new List<Vector3>();
        var N = new List<Vector3>();
        var U = new List<Vector2>();
        var T = new List<int>();
        int quiere = p.N == 2 ? 6 : 13;
        Vector3 mano = p.Arma.transform.position;
        var arriba = LocalPlayer.MainCamTr != null ? (Vector3)LocalPlayer.MainCamTr.up : Vector3.up;
        Vector3 eje = p.Base.TransformDirection(p.Eje);
        var usados = new List<Vector3>();
        float lejos = Mathf.Max(.14f, p.Largo * .5f);
        var inv = p.Base;
        for (int i = 0; i < 400 && usados.Count < quiere; i++)
        {
            var q = p.P[_az.Next(p.P.Count)];
            var w = q.Mundo;
            var n = q.Hacia;
            var fuera = w - Medio(p);
            fuera -= eje * Vector3.Dot(fuera, eje);
            if (fuera.sqrMagnitude > 1e-6f)
                n = (n + fuera.normalized * .8f).normalized;
            float dm = (w - mano).magnitude;
            if (dm < .085f)
                continue;
            if (p.Tiro && Vector3.Dot(n, arriba) > .1f)
                continue;
            bool cerca = false;
            foreach (var u in usados)
                if ((u - w).sqrMagnitude < .0009f)
                {
                    cerca = true;
                    break;
                }
            if (cerca)
                continue;
            float k = Mathf.Clamp01(1f - (dm - .08f) / lejos);
            if (R() > .25f + .75f * k)
                continue;
            usados.Add(w);
            float l = Mathf.Clamp(p.Largo * .085f, .018f, .062f) * (.45f + .75f * k) * R(.7f, 1.25f) * (p.N == 3 ? 1.15f : .9f);
            var hacia = (n + eje * Mathf.Sign(Vector3.Dot(w - mano, eje)) * .75f + Bola() * .25f).normalized;
            Pua(w - n * l * .12f, hacia, n, l, l * R(.13f, .19f));
            if (R() < .5f)
                Pua(w - n * l * .12f + Bola() * l * .12f, (hacia + Bola() * .6f).normalized, n, l * .5f, l * .09f);
        }
        void Pua(Vector3 a, Vector3 d, Vector3 n, float l, float r)
        {
            var x = Vector3.Cross(d, n + Bola() * .2f).normalized;
            var y = Vector3.Cross(d, x);
            var codo = a + d * l * .42f + n * l * .05f;
            var punta = a + d * l;
            const int L = 5;
            float g = R() * 6.28f;
            for (int i = 0; i < L; i++)
            {
                float t0 = g + i * 6.2832f / L, t1 = g + (i + 1) * 6.2832f / L;
                Vector3 c0 = x * Mathf.Cos(t0) + y * Mathf.Sin(t0), c1 = x * Mathf.Cos(t1) + y * Mathf.Sin(t1);
                float e0 = .8f + .4f * Mathf.Sin(i * 2.4f + g), e1 = .8f + .4f * Mathf.Sin((i + 1) % L * 2.4f + g);
                Cara(a + c0 * r * .75f, a + c1 * r * .75f, codo + c1 * r * e1, codo + c0 * r * e0, i);
                Tri(codo + c0 * r * e0, codo + c1 * r * e1, punta, i);
            }
        }
        void Cara(Vector3 a, Vector3 b, Vector3 c, Vector3 d, int i)
        {
            Tri(a, b, c, i);
            Tri(a, c, d, i);
        }
        void Tri(Vector3 a, Vector3 b, Vector3 c, int i)
        {
            Vector3 A = inv.InverseTransformPoint(a), B = inv.InverseTransformPoint(b), C = inv.InverseTransformPoint(c);
            var n = Vector3.Cross(B - A, C - A).normalized;
            int k = V.Count;
            V.Add(A);
            V.Add(B);
            V.Add(C);
            for (int q = 0; q < 3; q++)
            {
                N.Add(n);
                T.Add(k + q);
            }
            float e = 5f * inv.lossyScale.x;
            foreach (var q in new[] { A, B, C })
                U.Add(new Vector2(Vector3.Dot(q, new Vector3(.8f, .5f, .3f)) * e + i * .17f, Vector3.Dot(q, new Vector3(-.4f, .9f, .6f)) * e));
            T.Add(k);
            T.Add(k + 2);
            T.Add(k + 1);
        }
        if (V.Count == 0)
            return;
        var m = new Mesh { name = "NocheCristales", hideFlags = HideFlags.DontSave };
        m.vertices = V.ConvertAll(v => (UnityEngine.Vector3)v).ToArray();
        m.normals = N.ConvertAll(v => (UnityEngine.Vector3)v).ToArray();
        m.uv = U.ToArray();
        m.triangles = T.ToArray();
        m.RecalculateTangents();
        m.RecalculateBounds();
        p.Cris = Modelos.Pieza(p.Base, "NocheCristales", m, Roca(p.E), Vector3.zero, Quaternion.identity, Vector3.one);
        p.Cris.layer = p.Capas.Count > 0 ? p.Capas[0].De.gameObject.layer : p.Arma.layer;
        Ligero(p.Cris.GetComponent<MeshRenderer>());
        var g2 = Modelos.Pieza(p.Cris.transform, "NocheVetas", m, Ve(p.E).M, Vector3.zero, Quaternion.identity, Vector3.one);
        g2.layer = p.Cris.layer;
        Ligero(g2.GetComponent<MeshRenderer>());
        p.Capas.Add((p.Cris.transform, g2.transform, p.Cris.GetComponent<MeshRenderer>(), g2.GetComponent<MeshRenderer>()));
    }

    // ---------- dibujar ----------
    private static Vector3 _ojo, _der, _arr;

    private static void Cuadro(Lote l, Vector3 a, Vector3 b, Vector3 c, Vector3 d, float u0, float v0, float u1, float v1)
    {
        if (l.N >= Cabe)
            return;
        int k = l.N++ * 4;
        var V = l.Pv;
        var U = l.Pu;
        Lleva.P(V, k, a);
        Lleva.P(V, k + 1, b);
        Lleva.P(V, k + 2, c);
        Lleva.P(V, k + 3, d);
        Lleva.P(U, k, u0, v0);
        Lleva.P(U, k + 1, u0, v1);
        Lleva.P(U, k + 2, u1, v1);
        Lleva.P(U, k + 3, u1, v0);
    }

    private static void Sello(Lote l, Vector3 p, float t, float g, byte fila, float f, Vector3? alto = null)
    {
        float u, v, s = .125f;
        if (fila >= 3)
        {
            u = (fila - 3) * .25f;
            v = 0;
            s = .25f;
        }
        else
        {
            int i = fila == 0 ? Mathf.Min(15, (int)(f * 16))
            : fila == 1 ? Mathf.Min(7, (int)(f * 8))
            : (int)f & 7;
            int y = fila == 0 ? i / 8 : fila + 1;
            u = (i % 8) * .125f;
            v = 1 - (y + 1) * .125f;
        }
        float c = Mathf.Cos(g) * t * .5f, n = Mathf.Sin(g) * t * .5f;
        Vector3 x, z;
        if (alto is Vector3 h)
        {
            z = h * t * .5f;
            x = Vector3.Cross(h, p - _ojo).normalized * t * .5f;
        }
        else
        {
            x = _der * c + _arr * n;
            z = _arr * c - _der * n;
        }
        const float e = .004f;
        Cuadro(l, p - x - z, p - x + z, p + x + z, p + x - z, u + e, v + e, u + s - e, v + s - e);
    }

    /// <summary>Un rayo curvo entre dos puntos, siempre de cara a quien mira.</summary>
    private static void Rayo(Lote l, Vector3 a, Vector3 b, Vector3 bulto, float ancho, int tira, float u, float largoU, int n = 6)
    {
        var q = a;
        float v0 = .5f - (tira + 1) * .0625f, v1 = v0 + .0625f;
        Vector3 lado0 = default;
        for (int i = 0; i <= n; i++)
        {
            float t = i / (float)n;
            var s = (1 - t) * (1 - t) * a + 2 * t * (1 - t) * bulto + t * t * b;
            if (i > 0)
            {
                var lado = Vector3.Cross(s - q, q - _ojo).normalized * ancho * .5f;
                if (i == 1)
                    lado0 = lado;
                Cuadro(l, q - lado0, q + lado0, s + lado, s - lado, u + largoU * (i - 1) / n, v0, u + largoU * t, v1);
                lado0 = lado;
            }
            q = s;
        }
    }

    private static void Echa(Lote l, in Grano g)
    {
        if (l.L.Count < 150) l.L.Add(g);
    }

    // ---------- cada cuadro ----------
    internal static double Ms;
#if PRUEBA
    private static void Sube(Lote l) => Reloj.Mide("subir", () =>
    {
        l.Ma.SetVertices(l.V);
        l.Ma.SetUVs(0, l.U);
    });
#else
    private static void Sube(Lote l) { l.Ma.SetVertices(l.V); l.Ma.SetUVs(0, l.U); }
#endif
    internal static void Paso()
    {
        bool hay = Puestas.Count > 0 || _tiros.Count > 0;
        if (!hay)
        {
            for (int e = 1; e < 8; e++)
                if (_lo[e] != null && _lo[e].L.Count > 0)
                {
                    hay = true;
                    break;
                }
            if (!hay)
                return;
        }
        var cam = LocalPlayer.MainCamTr;
        if (cam == null)
            return;
        _ojo = cam.position;
        _der = cam.right;
        _arr = cam.up;
        float t = Time.time, dt = Mathf.Min(.05f, Time.deltaTime);
        foreach (var l in _lo)
            if (l != null)
                l.N = 0;
        for (int i = Puestas.Count - 1; i >= 0; i--)
        {
            var p = Puestas[i];
            if (p.Arma == null)
            {
                Puestas.RemoveAt(i);
                continue;
            }
            if (!p.Arma.activeInHierarchy)
                continue;
            if (!p.Mia && ((Vector3)p.Arma.transform.position - _ojo).sqrMagnitude > 900f)
                continue;
            Arma(p, (sbyte)i, t, dt);
        }
        Tiros(t, dt);
        Chispas();
        float tono = Zonas.Tono_;
        for (byte e = 1; e < 8; e++)
        {
            var v = _ve[e];
            if (v != null && v.M != null)
            {
                float f = 0, ca = 0;
                foreach (var p in Puestas)
                    if (p.E == e)
                    {
                        f = Mathf.Max(f, p.N);
                        ca = Mathf.Max(ca, p.Carga + p.Golpe);
                    }
                if (f > 0)
                {
                    v.Corre += Corre[e] * dt * (1 + 2.2f * ca);
                    v.Corre = new(Mathf.Repeat(v.Corre.x, 1), Mathf.Repeat(v.Corre.y, 1));
                    float la = e == 5 ? Latido(t)
                    : e == 2 ? .8f + .5f * Mathf.PerlinNoise(t * 9f, 1)
                    : .85f + .18f * Mathf.Sin(t * 2.4f);
                    float k = (.95f + .42f * f) * la * (1 + .9f * ca) * tono * Brillo;
                    v.M.SetColor("_EmissiveColor", Tinta(e, k));
                    v.M.SetTextureOffset("_EmissiveColorMap", v.Corre);
                }
            }
            var l = _lo[e];
            if (l == null || l.G == null) continue;
            for (int i = l.L.Count - 1; i >= 0; i--)
            {
                var g = l.L[i];
                float f = (t - g.Nace) / g.Vive;
                if (f >= 1)
                {
                    l.L[i] = l.L[^1];
                    l.L.RemoveAt(l.L.Count - 1);
                    continue;
                }
                if (f < 0)
                    continue;
                g.V *= 1 - g.Roce * dt;
                g.V.y -= g.Peso * dt;
                g.P += g.V * dt;
                if (g.Sigue >= 0 && g.Sigue < Puestas.Count)
                    g.P += _salto[g.Sigue] * .85f;
                g.Giro += g.VGiro * dt;
                l.L[i] = g;
                float lej = (g.P - _ojo).magnitude;
                float ta = Mathf.Clamp((lej - .16f) / .5f, .12f, 1f) * Mathf.Lerp(g.De, g.A, g.Fila >= 3 ? 1 - (1 - f) * (1 - f) : f);
                if (g.Fila is 3 or 5 or 6)
                    ta *= 1 - f * f;
                if (g.Fila == 4)
                    ta = g.A * Mathf.Sqrt(f);
                if (g.Fila == 4 && f > .55f)
                    ta *= 1;
                Sello(l, g.P, ta, g.Giro, g.Fila, f, e is 4 or 6 && g.Fila == 0 ? Vector3.Lerp(Vector3.up, g.V.normalized, .5f).normalized
                : e is 1 or 5 && g.Fila == 1 && g.Peso > 1 ? Vector3.up
                : null);
            }
            bool ve = l.N > 0;
            if (l.G.activeSelf != ve)
                l.G.SetActive(ve);
            if (!ve)
            {
                l.Antes = 0;
                continue;
            }
            for (int k = l.N * 4; k < l.Antes * 4; k++)
                Lleva.P(l.Pv, k, _ojo);
            int van = Math.Max(l.N, l.Antes) * 4;
            Lleva.A(l.Pv, l.V, van * 3);
            Lleva.A(l.Pu, l.U, van * 2);
            l.Antes = l.N;
            Sube(l);
            l.Ma.bounds = new Bounds(_ojo, Vector3.one * 300f);
            float b = 2.6f * tono * Brillo;
            l.M.SetColor("_EmissiveColor", Tinta(e, b));
        }
    }

    internal static float Brillo = 1f;
    private static readonly Vector3[] _salto = new Vector3[128];

    private static float Latido(float t)
    {
        float f = Mathf.Repeat(t, 1.05f);
        return .72f + .75f * Mathf.Exp(-f * f * 90) + .5f * Mathf.Exp(-(f - .24f) * (f - .24f) * 90);
    }

    private static void Arma(Puesta p, sbyte yo, float t, float dt)
    {
        var l = Lo(p.E);
        var c = Medio(p);
        var salto = c - p.Antes;
        p.Antes = c;
        _salto[yo] = salto.sqrMagnitude < 4 ? salto : default;
        p.Golpe = Mathf.Max(0, p.Golpe - dt * 2.2f);
        Vector3 eje = p.Base.TransformDirection(p.Eje);
        for (int i = 0; i < p.Capas.Count; i++)
        {
            var (de, luz, rd, rl) = p.Capas[i];
            if (de == null || luz == null)
                continue;
            if (rl.enabled != rd.enabled)
                rl.enabled = rd.enabled;
            Vector3 o = de.position;
            luz.position = o + (_ojo - o).normalized * .0009f;
        }      // una pizca hacia los ojos: nunca se pierde contra el arma
        bool apunta = false;
        float meta = 0;
        if (p.C != null && p.Mia)
        {
            try
            {
                apunta = p.C.IsAiming;
                if (p.Cuerda
                && p.C._isCharging
                && !p.C._isReloading
                && p.C._attackState != Sons.Weapon.RangedWeaponController.AttackState.Idle)
                    meta = p.C._attackState == Sons.Weapon.RangedWeaponController.AttackState.MidAttack ? 1f : .85f;
            }
            catch { }
        }
        p.Carga = Mathf.MoveTowards(p.Carga, meta, dt * (meta > 0 ? 1.4f : 5f));
        if (meta > 0 && !p.Sono)
        {
            p.Sono = true;
            Fulgor.Suena("fx_carga", .28f, null, R(.95f, 1.05f));
        }
        else if (meta == 0 && p.Carga <= 0)
            p.Sono = false;
        float q = Cantidad * (apunta && p.Tiro ? .25f : 1f) * (1 + 1.6f * p.Carga + 2f * p.Golpe);
        if (q <= 0)
            return;
        float gr = Mathf.Clamp(p.Largo, .25f, 1.1f);
        // partículas que nacen de la superficie
        float cada = p.E switch { 1 => 7f, 2 => 5f, 3 => 7f, 4 or 6 => 44f, 7 => 6f, _ => 7f } * (.55f + .45f * p.N) * gr;
        bool lava = p.Es && (p.E is 4 or 6);      // la flecha de fuego es de lava: las llamas subían hasta la mira y tapaban al apuntar
        if (lava)
            cada = 0;
        else if (p.Cuerda && (p.E is 4 or 6))
            cada *= (1 - .7f * p.Carga) / (1 + 1.6f * p.Carga);
        p.Deuda += cada * q * dt;
        while (p.Deuda > 1)
        {
            p.Deuda--;
            var s = p.P[_az.Next(p.P.Count)];
            var w = s.Mundo;
            var n = s.Hacia;
            Echa(l, p.E switch { 1 => new Grano { P = w, V = n * .05f + Vector3.down * .05f + Bola() * .03f, Vive = R(1.1f, 1.8f), De = .035f, A = R(.10f, .17f), VGiro = R(-.5f, .5f), Giro = R(0, 6), Nace = t, Sigue = yo }, 2 or 7 => new Grano { P = w, V = Bola() * .05f, Vive = R(.12f, .28f), De = R(.05f, .11f), A = .05f, Giro = R(0, 6), Nace = t, Sigue = yo }, 3 => new Grano { P = w + n * .01f, V = eje * R(-.10f, .10f) + Vector3.up * .05f, Vive = R(.9f, 1.5f), De = .03f, A = R(.07f, .13f), VGiro = R(1.5f, 3.5f), Giro = R(0, 6), Nace = t, Sigue = yo }, 4 or 6 => new Grano { P = w + Vector3.up * .012f, V = Vector3.up * R(.14f, .34f) + n * .03f, Vive = R(.35f, .65f), De = R(.045f, .08f), A = R(.07f, .15f) * (p.Cuerda ? 1f : 1 + .6f * p.Carga), Nace = t, Sigue = yo }, _ => new Grano { P = w, V = Vector3.down * .07f + Bola() * .03f, Vive = R(.8f, 1.3f), De = .03f, A = R(.07f, .12f), Giro = R(0, 6), Nace = t, Sigue = yo } });
        }
        cada = p.E switch { 1 => 5f, 2 => 9f, 3 => 6f, 4 => 11f, _ => 6f } * (.4f + .5f * p.N) * gr;
        if (lava)
            cada *= 1.5f / (1 + 1.6f * p.Carga);
        p.Deuda2 += cada * q * dt;
        while (p.Deuda2 > 1)
        {
            p.Deuda2--;
            var s = p.P[_az.Next(p.P.Count)];
            var w = s.Mundo;
            var n = s.Hacia;
            if (lava)
            {
                Echa(l, new Grano { P = w, V = Vector3.down * .04f + Bola() * .05f, Peso = 1.6f, Roce = .6f, Vive = R(.45f, .8f), De = R(.018f, .030f), A = .006f, Nace = t, Fila = 1, Sigue = -1 });
                continue;
            }
            Echa(l, p.E switch
            {
                1 => R() < .55f
            ? new Grano { P = w, V = Vector3.up * R(.05f, .13f) + Bola() * .02f, Vive = R(.7f, 1.3f), De = .006f, A = R(.010f, .02f), Nace = t, Fila = 1, Sigue = yo }
            : new Grano { P = w, V = Bola() * .05f, Peso = 3f, Vive = .7f, De = .012f, A = .006f, Nace = t, Fila = 1, Sigue = -1 },
                2 or 7 => new Grano { P = w, V = (n + Bola() * .8f) * R(.3f, 1.1f), Peso = 2.5f, Roce = 2f, Vive = R(.2f, .5f), De = .022f, A = .008f, Nace = t, Fila = 1, Sigue = yo },
                3 => new Grano { P = w, V = (w - c) * -.5f + Bola() * .08f, Vive = R(.6f, 1.2f), De = .02f, A = .005f, Nace = t, Fila = 1, Sigue = yo },
                4 or 6 => new Grano { P = w, V = Vector3.up * R(.2f, .6f) + Bola() * .18f, Peso = -.2f, Roce = .8f, Vive = R(.6f, 1.4f), De = .014f, A = .005f, Nace = t, Fila = 1, Sigue = yo },
                _ => new Grano { P = w, V = Vector3.zero, Peso = 4.5f, Vive = R(.5f, .8f), De = .018f, A = .012f, Nace = t, Fila = 1, Sigue = -1 }
            });
        }
        // rayos que saltan de un lado a otro del arma; al tensar, todos buscan la punta
        int cuantos = Mathf.Min(p.Arcos.Length, (int)((p.E == 2 ? 2 + p.N * 2 : p.E == 3 ? p.N : p.N == 3 ? 1 : 0) * Mathf.Min(1.2f, q) + .5f));
        if (p.P.Count > 8)
            for (int i = 0; i < cuantos; i++)
            {
                ref var a = ref p.Arcos[i];
                if (t > a.Hasta)
                {
                    a.A = _az.Next(p.P.Count);
                    var o = p.P[a.A].Mundo;
                    a.B = a.A;
                    float mejor = 1e9f;
                    for (int k = 0; k < 7; k++)
                    {
                        int z = _az.Next(p.P.Count);
                        float d = (p.P[z].Mundo - o).magnitude;
                        float x = Mathf.Abs(d - R(.08f, .30f));
                        if (d > .04f && x < mejor)
                        {
                            mejor = x;
                            a.B = z;
                        }
                    }
                    a.Hasta = t + (p.E == 2 ? R(.04f, .13f) : R(.15f, .35f));
                    a.Tira = (byte)_az.Next(4);
                    a.U = R(0, .6f);
                }
                if (a.A >= p.P.Count || a.B >= p.P.Count || a.A == a.B)
                    continue;
                Vector3 A = p.P[a.A].Mundo, B = p.P[a.B].Mundo;
                if (p.Carga > .15f && p.Cuerda && i % 2 == 0)
                    B = Punta(p);
                var bu = (A + B) * .5f + (p.P[a.A].Hacia + p.P[a.B].Hacia) * (A - B).magnitude * .30f;
                Rayo(l, A, B, bu, p.E == 2 ? .034f : .028f, a.Tira, a.U, .18f + (A - B).magnitude * .8f);
            }
        if (p.N == 3)
        {
            int k = p.Largo < .35f ? 3 : 6;
            for (int i = 0; i < k; i++)
            {
                float f = (i + .5f) / k, an = t * .55f + i * 2.4f;
                var x = Vector3.Cross(eje, Mathf.Abs(eje.y) < .9f ? Vector3.up : Vector3.right).normalized;
                var y = Vector3.Cross(eje, x);
                float ra = p.Medio + .05f + .012f * Mathf.Sin(t * 1.7f + i);
                var w = c + eje * (f - .5f) * p.Largo * .9f + (x * Mathf.Cos(an) + y * Mathf.Sin(an)) * ra;
                float ve = Mathf.Clamp01(.35f + .65f * Mathf.Sin(t * 1.1f + i * 1.9f));
                if (ve > .1f)
                    Sello(l, w, .030f * ve, 0, 2, i + (int)(t * .25f + i * .37f));
            }
        }
        if (p.Carga > .05f)
        {
            var w = Punta(p);
            float k = p.Carga, ch;
            byte ef = p.Mia && p.Cuerda && Encantos.Flecha != 0 ? (byte)Encantos.Flecha : p.E;
            l = Lo(ef);
            ch = ef is 4 or 6 ? .5f : 1f;
            Sello(l, w, (.10f + .16f * k) * ch, 0, 3, 0);
            Sello(l, w, ch * (.05f + .14f * k) * (.85f + .15f * Mathf.Sin(t * 31)), t * 2.2f, ef is 2 or 3 or 7 ? (byte)6 : (byte)5, 0);
            if (k > .9f)
                Sello(l, w, .10f + .02f * Mathf.Sin(t * 9), t, 4, 0);
        }
    }

    private static Vector3 Punta(Puesta p)
    {
        try
        {
            var r = p.C?.GetRangedWeapon();
            var v = r?.GetProjectileVisualTransform() ?? r?.GetProjectileTransform();
            if (v != null)
                return v.position + v.forward * (p.Cuerda ? .38f : 0);
        }
        catch { }
        return Medio(p);
    }

    // ---------- lo que sale disparado ----------
    private sealed class Tiro
    {
        public Transform T;
        public byte E;
        public int N;
        public Vector3 Ult;
        public float Nace, Quieto;
        public readonly Vector3[] Cola = new Vector3[16];
        public int K;
        public bool Flecha;
    }

    private static readonly List<Tiro> _tiros = new();

    internal static void Dispara(Transform q, byte e, int n, bool flecha)
    {
        if (q == null || e is 0 or > 7)
            return;
        Lo(e);
        var x = new Tiro { T = q, E = e, N = n, Ult = q.position, Nace = Time.time, Flecha = flecha };
        Array.Fill(x.Cola, q.position);
        _tiros.Add(x);
        if (_tiros.Count > 24)
            _tiros.RemoveAt(0);
        foreach (var p in Puestas)
            if (p.Mia)
                p.Golpe = 1;
        var l = Lo(e);
        float t = Time.time;
        Vector3 o = q.position;
        for (int i = 0; i < 10; i++)
            Echa(l, new Grano { P = o, V = ((Vector3)q.forward * .8f + Bola()) * R(.5f, 2.4f), Roce = 3, Vive = R(.2f, .5f), De = .05f, A = .012f, Nace = t, Fila = 1, Sigue = -1 });
        Echa(l, new Grano { P = o, Vive = .22f, De = .1f, A = .5f, Nace = t, Fila = 4, Sigue = -1, Giro = R(0, 6) });
    }

    private static void Tiros(float t, float dt)
    {
        for (int i = _tiros.Count - 1; i >= 0; i--)
        {
            var x = _tiros[i];
            var l = Lo(x.E);
            bool vive = x.T != null;
            var p = vive ? (Vector3)x.T.position : x.Ult;
            float d = (p - x.Ult).magnitude;
            if (vive && d > .02f)
            {
                x.Quieto = 0;
                x.K = (x.K + 1) % x.Cola.Length;
                x.Cola[x.K] = p;
            }
            else
                x.Quieto += dt;
            if (x.Quieto > .05f && x.Quieto - dt <= .05f && t - x.Nace > .03f)
            {
                Estalla(p, x.E, x.N, x.Flecha ? 1f : .55f);
                if (x.E == 6)
                {
                    var pe = p;
                    Juego.Manda_(Pide.Explota, w =>
                    {
                        w.Write(Comun.Jugadores.MiId());
                        w.Write(pe.x);
                        w.Write(pe.y);
                        w.Write(pe.z);
                    });
                }
            }
            if (t - x.Nace > 6 || x.Quieto > .45f)
            {
                _tiros.RemoveAt(i);
                continue;
            }
            if (x.Quieto == 0)
            {
                int n = Mathf.Min(6, 1 + (int)(d / .22f));
                for (int k = 0; k < n; k++)
                {
                    var w = Vector3.Lerp(x.Ult, p, (k + R()) / n);
                    Echa(l, new Grano
                    {
                        P = w + Bola() * .02f,
                        V = x.E is 4 or 6 ? Vector3.up * R(.2f, .6f)
                    : x.E is 1 or 5 ? Vector3.down * R(.1f, .3f)
                    : Bola() * .25f,
                        Vive = R(.35f, .8f),
                        De = R(.06f, .12f),
                        A = R(.10f, .22f),
                        Giro = R(0, 6),
                        VGiro = R(-2, 2),
                        Nace = t,
                        Sigue = -1
                    });
                    if (k % 2 == 0)
                        Echa(l, new Grano { P = w, V = Bola() * .7f, Peso = x.E == 4 ? -.3f : 2f, Roce = 1, Vive = R(.4f, .9f), De = .035f, A = .01f, Nace = t, Fila = 1, Sigue = -1 });
                }
                Sello(l, p, .26f, 0, 3, 0);
                Sello(l, p, .20f, t * 9, x.E is 2 or 3 ? (byte)6 : (byte)5, 0);
            }
            int N = x.Cola.Length;
            float se = Mathf.Clamp01(1 - x.Quieto / .4f);
            int ti = (int)(t * 24) & 3;
            for (int k = 0; k < N - 1; k++)
            {
                Vector3 a = x.Cola[(x.K - k + N * 2) % N], b = x.Cola[(x.K - k - 1 + N * 2) % N];
                if ((a - b).sqrMagnitude < 1e-5f)
                    continue;
                float an = (x.Flecha ? .16f : .09f) * se * (1 - k / (float)N);
                if (an < .01f)
                    break;
                Rayo(l, a, b, (a + b) * .5f + (x.E == 2 ? Bola() * .05f : default), an, (ti + k) & 3, 0, .5f, 1);
            }
            x.Ult = p;
        }
    }

    /// <summary>El golpe: destello, aro y pedazos de energía.</summary>
    internal static void Estalla(Vector3 p, byte e, int n, float g)
    {
        if (e is 0 or > 7
            || LocalPlayer.Transform == null
            || (p - (Vector3)LocalPlayer.Transform.position).sqrMagnitude > 10000f)
            return;
        var l = Lo(e);
        float t = Time.time;
        g *= .75f + .2f * n;
        Echa(l, new Grano { P = p, Vive = .30f, De = .3f * g, A = 1.3f * g, Nace = t, Fila = 3, Sigue = -1 });
        Echa(l, new Grano { P = p, Vive = .22f, De = .5f * g, A = 1.0f * g, Nace = t, Fila = 6, Giro = R(0, 6), VGiro = 3, Sigue = -1 });
        Echa(l, new Grano { P = p, Vive = .36f, A = 1.7f * g, Nace = t, Fila = 4, Giro = R(0, 6), Sigue = -1 });
        for (int i = 0; i < 12; i++)
        {
            var d = Bola().normalized;
            Echa(l, new Grano { P = p + d * .05f, V = d * R(.3f, 1.3f) * g + (e == 4 ? Vector3.up * .5f : default), Roce = 1.6f, Vive = R(.4f, .9f), De = .12f * g, A = R(.25f, .5f) * g, Giro = R(0, 6), VGiro = R(-2, 2), Nace = t, Sigue = -1 });
        }
        for (int i = 0; i < 18; i++)
        {
            var d = Bola().normalized;
            Echa(l, new Grano { P = p, V = d * R(1.2f, 4.5f) * g, Roce = 1.2f, Peso = e == 4 ? 1f : 6f, Vive = R(.4f, 1f), De = .055f * g, A = .012f, Nace = t, Fila = 1, Sigue = -1 });
        }
        if (e == 6)
            g *= 1.7f;
        Fulgor.Suena("fx_da" + e, Mathf.Clamp01(.35f + .5f * g), p, UnityEngine.Random.Range(.93f, 1.07f));
        if (e is 2 or 3 or 7)
            _chispas.Add((p, t + .25f, e, g));
    }

    private static readonly List<(Vector3 P, float Hasta, byte E, float G)> _chispas = new();

    private static void Chispas()
    {
        float t = Time.time;
        for (int i = _chispas.Count - 1; i >= 0; i--)
        {
            var (p, h, e, g) = _chispas[i];
            if (t > h)
            {
                _chispas.RemoveAt(i);
                continue;
            }
            var l = Lo(e);
            for (int k = 0; k < 4; k++)
            {
                var b = p + Bola().normalized * R(.35f, .8f) * g;
                Rayo(l, p, b, (p + b) * .5f + Bola() * .15f, .09f * g, _az.Next(4), R(0, .5f), .4f);
            }
        }
    }

    internal static string Estado()
    {
        int g = 0, c = 0;
        foreach (var l in _lo)
            if (l != null)
            {
                g += l.L.Count;
                c += l.N;
            }
        return $"puestas {Puestas.Count} ({string.Join(" ", Puestas.ConvertAll(p => $"{p.Id}:{p.E}/{p.N} puntos {p.P.Count} largo {p.Largo:F2} capas {p.Capas.Count} cuerda {p.Cuerda} carga {p.Carga:F1}"))}) granos {g} cuadros {c} tiros {_tiros.Count}";
    }
}
