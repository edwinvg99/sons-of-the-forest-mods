// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved. No copiar, resubir ni usar para entrenar IA / Do not copy, re-upload or use to train AI.
// ============================================================================
//  Lo que rodea a las armas con una skin de maestría: humo, chispas, rayos, emblemas y un aro, distintos en cada una.
//   - Todo lo de una skin va en una sola malla (una orden de dibujo), sin luces ni sombras.
//   - Solo con el arma en la mano. Al apuntar se apaga casi todo para no estorbar.
//   - Si el arma lleva un encanto de Blood Moon, esto baja a la mitad y deja de echar rayos: manda el encanto.
// ============================================================================
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Comun;
using RedLoader;
using TheForest.Utils;
using UnityEngine;
using Vector3 = Comun.V3;
using Mathf = Comun.Mat;      // sin gastar memoria del juego
namespace WeaponSkins;

internal static class Aura
{
    private enum Forma_ : byte { Nada, Orbita, Zarpazo, Pluma, Alma, Escudo, Arcada }

    private sealed class Estilo
    {
        public string N;
        public float Fuerza = 2.4f;
        public float Humo, HSube, HSale, HVive = 1, HTam = .1f, HGiro;
        public bool Alza, Traga;      // Alza: la llama se pone de pie; Traga: todo corre hacia el arma
        public float Chispa, CSube, CSale, CPeso, CVive = .8f, CTam = .016f;
        public int Rayos;
        public float Ancho = .03f;
        public Forma_ F;
        public int Cuantos;
        public float FTam, FRadio = .05f, FVel = .5f;
        public float Aro, AroVel;
        public byte AroDe;
        public int Destello;
        public float Onda, OndaR = .05f;
        public byte OndaDe;
        public int Helice;
    }

    private static readonly Dictionary<byte, Estilo> _es = new()
    {
        [68] = new() { N = "garras", Humo = 16, HSube = .02f, HSale = .05f, HVive = 1.1f, HTam = .11f, HGiro = .5f, Chispa = 48, CSube = .02f, CSale = .22f, CPeso = .35f, CVive = .8f, CTam = .020f, Onda = 3.2f, OndaDe = 2, OndaR = .01f },
        [69] = new() { N = "guardian", Fuerza = 2.3f, Humo = 5, HSube = .02f, HSale = .03f, HVive = 1.2f, HTam = .10f, HGiro = .4f, Chispa = 30, CSube = .05f, CSale = .10f, CVive = 1.1f, CTam = .018f, F = Forma_.Escudo, Cuantos = 7, FTam = .10f, FRadio = .012f, FVel = .22f, Onda = 2.6f, OndaDe = 1 },
        [70] = new() { N = "leyenda", Humo = 40, HSale = .03f, HVive = 1.1f, HTam = .11f, HGiro = 2.6f, Traga = true, Chispa = 36, CSale = .12f, CVive = .9f, CTam = .020f, Rayos = 5, F = Forma_.Orbita, Cuantos = 5, FTam = .06f, FRadio = .04f, FVel = .8f },
        [71] = new() { N = "espectro", Humo = 46, HSube = .12f, HSale = .03f, HVive = 1.3f, HTam = .15f, Alza = true, Chispa = 22, CSube = .12f, CVive = 1.3f, Helice = 2 },
        [72] = new() { N = "eclipse", Fuerza = 2.6f, Humo = 55, HSube = .05f, HSale = .07f, HVive = .6f, HTam = .10f, HGiro = .2f, Chispa = 34, CSale = .35f, CPeso = -.12f, CVive = .9f, F = Forma_.Arcada, Cuantos = 9, FTam = .125f, Onda = 4.2f, OndaDe = 2, OndaR = .07f },
        [73] = new() { N = "tempestad", Fuerza = 2.7f, Humo = 16, HSale = .05f, HVive = .22f, HTam = .10f, Chispa = 46, CSale = .8f, CPeso = 2.5f, CVive = .4f, CTam = .022f, Rayos = 9, Ancho = .038f, F = Forma_.Zarpazo, Cuantos = 2, FTam = .17f, Destello = 1 },
        [74] = new() { N = "fenix", Fuerza = 2.6f, Humo = 130, HSube = .17f, HSale = .03f, HVive = .45f, HTam = .10f, Alza = true, Chispa = 42, CSube = .5f, CSale = .2f, CPeso = -.25f, CVive = 1.2f, F = Forma_.Pluma, Cuantos = 3, FTam = .075f },
        [75] = new() { N = "abismo", Fuerza = 2.6f, Humo = 44, HSale = .02f, HVive = 1.2f, HTam = .13f, HGiro = 3.2f, Traga = true, Chispa = 60, CSale = .5f, CVive = .9f, CTam = .024f, Rayos = 4, F = Forma_.Orbita, Cuantos = 3, FTam = .085f, FRadio = .05f, FVel = 1f, Aro = .18f, AroVel = 1.1f, AroDe = 1 },
        [76] = new() { N = "ascension", Fuerza = 2.3f, Humo = 9, HSube = .03f, HSale = .03f, HVive = 1.3f, HTam = .12f, HGiro = .3f, Chispa = 55, CSube = .16f, CSale = .06f, CPeso = -.05f, CVive = 1.4f, CTam = .030f, Helice = 2 },
    };
    internal static bool Tiene(byte s) => _es.ContainsKey(s);
    private const int Cabe = 300, Granos = 150;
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
        public float Nace, Vive, De, A, Giro, VGiro, Peso, Mece;
        public byte Fila, Cual;
        public bool Alza, Traga;
        public Puesta De_;
    }      // Fila: 0 humo, 1 chispa, 2 emblema, 3 brillo, 4 onda, 5 estrella, 6 estallido

    private sealed class Lote
    {
        public Estilo E;
        public Material M;
        public Texture2D T;
        public GameObject G;
        public Mesh Ma;
        public Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<UnityEngine.Vector3> V;
        public Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<Vector2> U;
        public float[] Pv, Pu;
        public int N, Antes;
        public readonly List<Grano> L = new();
        public float Luz;
    }

    private static readonly Dictionary<byte, Lote> _lo = new();
    private struct Arco { public int A, B; public float Hasta, U; public byte Tira; }

    private sealed class Puesta
    {
        public Skins.EnMano E;
        public byte S;
        public Lote L;
        public List<Forma.Punto> P;
        public Transform Base;
        public Vector3 Centro, Eje, Antes, Salto;
        public float Largo, Medio, D1, D2, D3, Golpe, ProxEncanto;
        public bool Encanto, Viva;
        public readonly Arco[] Arcos = new Arco[9];
    }

    private static readonly List<Puesta> _p = new();
    private static float _mirar;
    private static byte _sono;
    private static float _sonoEn = -99;
    private static float Cantidad =>
    Mathf.Clamp(Config.Auras.Value, 0f, 1.5f);

    private static Lote Lo(byte s)
    {
        if (_lo.TryGetValue(s, out var l) && l.G != null)
            return l;
        var e = _es[s];
        var f = Path.Combine(Path.GetFullPath(Path.Combine(Application.dataPath, "..")), "Mods", "WeaponSkins", "modelos", $"aura_{e.N}.jpg");
        if (!File.Exists(f))
            throw new FileNotFoundException(f);
        l = _lo[s] = new Lote { E = e, T = new Texture2D(2, 2, TextureFormat.RGB24, true, false) { name = "Aura " + e.N, hideFlags = HideFlags.DontUnloadUnusedAsset, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear } };
        ImageConversion.LoadImage(l.T, Relieve.Pasa(File.ReadAllBytes(f)), false);
        l.T.Compress(true);
        l.T.Apply(true, true);
        l.M = Movimiento.Sumado("Aura " + e.N);
        l.M.SetFloat("_CullMode", 0);
        l.M.SetFloat("_CullModeForward", 0);
        l.M.renderQueue = 3002;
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
        l.Ma = new Mesh { name = "Aura", hideFlags = HideFlags.DontUnloadUnusedAsset };
        l.Ma.MarkDynamic();
        l.Ma.SetVertices(l.V);
        l.Ma.SetUVs(0, l.U);
        l.Ma.triangles = i;
        l.G = new GameObject("SkinAura") { hideFlags = HideFlags.HideAndDontSave };
        l.G.AddComponent<MeshFilter>().sharedMesh = l.Ma;
        var r = l.G.AddComponent<MeshRenderer>();
        r.sharedMaterial = l.M;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
        r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
        r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
        l.G.SetActive(false);
        return l;
    }

    private static void Poner(Skins.EnMano e)
    {
        var p = new Puesta { E = e, S = e.Puesta, L = Lo(e.Puesta), P = Forma.Puntos(e.Go, 220, _az), Base = e.Go.transform };
        if (p.P.Count < 8)
            return;
        var w = p.P.Select(q => p.Base.InverseTransformPoint(q.Mundo)).ToArray();
        var c = Vector3.zero;
        foreach (Vector3 q in w)
            c += q;
        c /= w.Length;
        var d = new Vector3(.3f, .5f, .8f);
        for (int k = 0; k < 12; k++)
        {
            var s = Vector3.zero;
            foreach (Vector3 q in w)
            {
                var x = q - c;
                s += x * Vector3.Dot(x, d);
            }
            d = s.normalized;
        }
        float a = 1e9f, b = -1e9f, m = 0;
        foreach (Vector3 q in w)
        {
            float x = Vector3.Dot(q - c, d);
            a = Mathf.Min(a, x);
            b = Mathf.Max(b, x);
            m += (q - c - d * x).magnitude;
        }
        float esc = p.Base.lossyScale.x;
        p.Eje = d;
        p.Centro = c + d * (a + b) / 2;
        p.Largo = (b - a) * esc;
        p.Medio = m / w.Length * esc;
        p.Antes = p.Base.TransformPoint(p.Centro);
        _p.Add(p);
    }

    internal static void Olvidar()
    {
        _p.Clear();
        foreach (var l in _lo.Values)
        {
            l.L.Clear();
            l.N = l.Antes = 0;
            if (l.G != null)
                l.G.SetActive(false);
        }
        _sono = 0;
    }

    private static void Suena(string n, float v) => Musica.Golpe(n, v, null, R(.96f, 1.04f), Config.Sonido.Value);

    /// <summary>Cayó un enemigo: la skin lo celebra.</summary>
    internal static void Baja()
    {
        foreach (var p in _p)
        {
            if (p.E.Dueno != 0 || !p.Viva)
                continue;
            float t = Time.time;
            Vector3 c = p.Base.TransformPoint(p.Centro);
            p.Golpe = 1.6f;
            var l = p.L.L;
            l.Add(new Grano { P = c, Nace = t, Vive = .55f, A = .75f, Fila = 4, De_ = p });
            l.Add(new Grano { P = c, Nace = t, Vive = .30f, De = .5f, A = .2f, Fila = 6, Giro = R(0, 6), De_ = p });
            for (int i = 0; i < 26 && l.Count < Granos; i++)
            {
                var q = p.P[_az.Next(p.P.Count)];
                l.Add(new Grano { P = q.Mundo, V = (q.Hacia + Bola()) * R(.3f, 1.1f), Nace = t, Vive = R(.5f, 1.1f), De = .03f, A = .008f, Fila = 1, Peso = .6f });
            }
            for (int i = 0; i < 4; i++)
            {
                var q = p.P[_az.Next(p.P.Count)];
                l.Add(new Grano { P = q.Mundo, V = Vector3.up * .22f + Bola() * .15f, Nace = t + i * .06f, Vive = 1f, De = p.L.E.FTam * .8f, A = p.L.E.FTam * 1.7f, Fila = 2, Cual = (byte)_az.Next(8) });
            }
            Suena("mb_" + p.L.E.N, .42f);
            return;
        }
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

    private static void Celda(byte fila, float f, int cual, out float u, out float v, out float s)
    {
        s = .125f;
        if (fila >= 3)
        {
            u = (fila - 3) * .25f;
            v = 0;
            s = .25f;
            return;
        }
        int i = fila == 0 ? Mathf.Min(15, (int)(f * 16))
        : fila == 1 ? Mathf.Min(7, (int)(f * 8))
        : cual & 7;
        u = (i % 8) * .125f;
        v = 1 - ((fila == 0 ? i / 8 : fila + 1) + 1) * .125f;
    }

    private static void Sello(Lote l, Vector3 p, float t, float g, byte fila, float f, int cual = 0, Vector3? alto = null)
    {
        float c = Mathf.Cos(g) * t * .5f, n = Mathf.Sin(g) * t * .5f;
        if (alto is Vector3 h)
        {
            var z = h * t * .5f;
            Plano(l, p, Vector3.Cross(h, p - _ojo).normalized * t * .5f, z, fila, f, cual);
        }
        else
            Plano(l, p, _der * c + _arr * n, _arr * c - _der * n, fila, f, cual);
    }

    private static void Plano(Lote l, Vector3 p, Vector3 x, Vector3 z, byte fila, float f, int cual)
    {
        Celda(fila, f, cual, out float u, out float v, out float s);
        const float e = .004f;
        Cuadro(l, p - x - z, p - x + z, p + x + z, p + x - z, u + e, v + e, u + s - e, v + s - e);
    }

    private static void Rayo(Lote l, Vector3 a, Vector3 b, Vector3 bulto, float ancho, int tira, float u, float largo)
    {
        const int n = 6;
        var q = a;
        float v0 = .5f - (tira + 1) * .0625f, v1 = v0 + .0625f;
        Vector3 l0 = default;
        for (int i = 0; i <= n; i++)
        {
            float t = i / (float)n;
            var s = (1 - t) * (1 - t) * a + 2 * t * (1 - t) * bulto + t * t * b;
            if (i > 0)
            {
                var d = Vector3.Cross(s - q, q - _ojo).normalized * ancho * .5f;
                if (i == 1)
                    l0 = d;
                Cuadro(l, q - l0, q + l0, s + d, s - d, u + largo * (i - 1) / n, v0, u + largo * t, v1);
                l0 = d;
            }
            q = s;
        }
    }

    /// <summary>Cada cuadro. Sin una skin de maestría en la mano son dos comparaciones.</summary>
    internal static void Paso()
    {
        float ya = Time.unscaledTime;
        if (ya >= _mirar)
        {
            _mirar = ya + .25f;
            Mirar();
        }
        if (_p.Count == 0 && !_lo.Values.Any(l => l.L.Count > 0 || l.Antes > 0))
            return;
        try
        {
            var cam = LocalPlayer.MainCamTr;
            if (cam == null)
                return;
            _ojo = cam.position;
            _der = cam.right;
            _arr = cam.up;
            float t = Time.time, dt = Mathf.Min(.05f, Time.deltaTime);
            foreach (var l in _lo.Values)
            {
                l.N = 0;
                l.Luz = 0;
            }
            foreach (var p in _p)
            {
                if (p.Base == null || !p.Base.gameObject.activeInHierarchy)
                {
                    p.Viva = false;
                    continue;
                }
                Arma(p, t, dt);
            }
            foreach (var l in _lo.Values) Pinta(l, t, dt);
        }
        catch (Exception ex)
        {
            Olvidar();
            _mirar = ya + 20f;
            RLog.Warning("[Skins] aura: " + ex);
        }
    }

    private static void Mirar()
    {
        if (Cantidad <= 0 || LocalPlayer.Transform == null)
        {
            if (_p.Count > 0) Olvidar();
            return;
        }
        for (int i = _p.Count - 1; i >= 0; i--)
        {
            var p = _p[i];
            if (p.E.Go == null || p.E.Puesta != p.S || !Skins._vivas.Contains(p.E))
                _p.RemoveAt(i);
        }
        foreach (var v in Skins._vivas)
        {
            if (v.Go == null
            || !Tiene(v.Puesta)
            || !v.Go.activeInHierarchy
            || v.Dueno != 0 && (v.Go.transform.position - LocalPlayer.Transform.position).sqrMagnitude > 144f)
                continue;
            if (!_p.Any(p => p.E == v))
                try
                {
                    Poner(v);
                }
                catch (Exception ex)
                {
                    _mirar = Time.unscaledTime + 20f;
                    RLog.Warning("[Skins] aura: " + ex.Message);
                    return;
                }
        }
    }

    private static void Arma(Puesta p, float t, float dt)
    {
        var e = p.L.E;
        var l = p.L;
        Vector3 c = p.Base.TransformPoint(p.Centro);
        p.Salto = (c - p.Antes).sqrMagnitude < 4 ? c - p.Antes : default;
        p.Antes = c;
        if (!p.Viva)
        {
            p.Viva = true;
            if (p.E.Dueno == 0 && (_sono != p.S || t - _sonoEn > 6f))
            {
                _sono = p.S;
                _sonoEn = t;
                Suena("ma_" + e.N, .22f);
            }
        }
        if (t > p.ProxEncanto)
        {
            p.ProxEncanto = t + .7f;
            p.Encanto = false;
            foreach (var (de, _) in p.E.Luces) if (de != null && de.transform.Find("NocheVetas") != null)
            {
                p.Encanto = true;
                break;
            }
        }
        p.Golpe = Mathf.Max(0, p.Golpe - dt * 1.3f);
        bool apunta = false;
        try
        {
            apunta = p.E.Dueno == 0 && p.E.Ctrl != null && p.E.Ctrl.IsAiming && !Maestria.ConCuerda;
        }
        catch { }
        float q = Cantidad * (apunta ? .15f : 1f) * (p.Encanto ? .45f : 1f) * (1 + 1.2f * p.Golpe + (p.E.Dueno == 0 ? .8f * Movimiento.Energia + .7f * Movimiento.Caliente : 0));
        l.Luz = Mathf.Max(l.Luz, (apunta ? .6f : 1f) * (1 + .35f * p.Golpe) * (e.Destello > 0 ? .85f + .5f * Mathf.PerlinNoise(t * 11f, 3) : 1));
        if (q <= .01f)
            return;
        float gr = Mathf.Clamp(p.Largo, .25f, 1.1f);
        Vector3 eje = p.Base.TransformDirection(p.Eje);
        p.D1 += e.Humo * q * gr * dt;
        while (p.D1 > 1)
        {
            p.D1--;
            var s = p.P[_az.Next(p.P.Count)];
            if (l.L.Count < Granos - 30)
                l.L.Add(new Grano { P = s.Mundo + (e.Traga ? s.Hacia * R(.03f, .07f) : default), V = Vector3.up * e.HSube * R(.6f, 1.2f) + s.Hacia * e.HSale + Bola() * .025f, Nace = t, Vive = e.HVive * R(.75f, 1.3f), De = e.HTam * .35f, A = e.HTam * R(.75f, 1.3f), Giro = e.Alza ? 0 : R(0, 6.28f), VGiro = e.HGiro * R(.6f, 1.3f), Alza = e.Alza, Traga = e.Traga, De_ = p });
        }
        p.D2 += e.Chispa * q * gr * dt;
        while (p.D2 > 1)
        {
            p.D2--;
            var s = p.P[_az.Next(p.P.Count)];
            if (l.L.Count < Granos - 15)
                l.L.Add(new Grano { P = s.Mundo + (e.Traga ? (s.Hacia + Bola() * .5f) * R(.05f, .14f) : default), V = Vector3.up * e.CSube * R(.5f, 1.3f) + (e.Traga ? Vector3.Cross(eje, s.Hacia) : s.Hacia + Bola() * .7f) * e.CSale * R(.4f, 1.2f), Nace = t, Vive = e.CVive * R(.6f, 1.3f), De = e.CTam * R(.7f, 1.3f), A = e.CTam * .3f, Peso = e.CPeso, Fila = 1, Traga = e.Traga, De_ = p });
        }
        int rayos = p.Encanto || apunta ? 0 : (int)(e.Rayos * Mathf.Min(1.2f, q) + .5f);
        for (int i = 0; i < rayos && i < p.Arcos.Length; i++)
        {
            ref var a = ref p.Arcos[i];
            if (t > a.Hasta)
            {
                a.A = a.B = _az.Next(p.P.Count);
                var o = p.P[a.A].Mundo;
                float mejor = 1e9f;
                for (int k = 0; k < 7; k++)
                {
                    int z = _az.Next(p.P.Count);
                    float d = (p.P[z].Mundo - o).magnitude, x = Mathf.Abs(d - R(.08f, .32f));
                    if (d > .04f && x < mejor)
                    {
                        mejor = x;
                        a.B = z;
                    }
                }
                a.Hasta = t + R(.05f, .16f);
                a.Tira = (byte)_az.Next(4);
                a.U = R(0, .6f);
            }
            if (a.A == a.B)
                continue;
            var A = p.P[a.A];
            var B = p.P[a.B];
            Vector3 pa = A.Mundo, pb = B.Mundo;
            float la = (pa - pb).magnitude;
            Rayo(l, pa, pb, (pa + pb) * .5f + (A.Hacia + B.Hacia) * la * .32f, e.Ancho, a.Tira, a.U, .18f + la * .8f);
        }
        var ex = Vector3.Cross(eje, Mathf.Abs(eje.y) < .9f ? Vector3.up : Vector3.right).normalized;
        var ey = Vector3.Cross(eje, ex);
        if (!apunta && e.Aro > 0)
        {
            var d = c + eje * Mathf.Min(p.Largo * .30f, .32f);
            float g = t * e.AroVel, r = e.Aro * Mathf.Clamp(p.Largo, .55f, 1f) * (1 + .05f * Mathf.Sin(t * 1.9f) + .25f * p.Golpe);
            byte f = e.AroDe == 1 ? (byte)2 : e.AroDe == 2 ? (byte)4 : (byte)2;
            var x = ex * Mathf.Cos(g) + ey * Mathf.Sin(g);
            var y = Vector3.Cross(eje, x);
            if (e.AroDe == 1)
            {
                Sello(l, d, r * 2.1f, .35f * Mathf.Sin(t * .6f), 2, 0, (int)(t * 7));
            }
            else
            {
                Plano(l, d, x * r, y * r, f, 0, 0);
                if (e.AroDe == 3)
                    Plano(l, c - eje * p.Largo * .12f, y * r * .7f, x * r * .7f, 2, 0, 0);
            }
        }
        if (!apunta && e.Onda > 0)      // un aro que recorre el arma de la mano a la punta
        {
            float f = Mathf.Repeat(t / e.Onda, 1f), lejos = Mathf.Sin(f * Mathf.PI), r = (p.Medio + e.OndaR) * (1.25f + .5f * p.Golpe) * Mathf.Sqrt(lejos) * (e.OndaDe == 2 ? 1.35f : 1f);
            var d = c + eje * ((f - .5f) * p.Largo * .96f);
            r *= Cerca(d);
            if (r > .01f)
            {
                float g = t * .8f;
                var x = (ex * Mathf.Cos(g) + ey * Mathf.Sin(g)) * r;
                Plano(l, d, x, Vector3.Cross(eje, x), e.OndaDe == 2 ? (byte)4 : (byte)2, 0, 6);
            }
        }
        if (!apunta && e.Helice > 0)      // cintas de luz enrolladas al arma
        {
            const int n = 32;
            float vueltas = 1.1f + p.Largo * .55f;
            for (int h = 0; h < e.Helice; h++)
            {
                Vector3 q0 = default, l0 = default;
                for (int i = 0; i <= n; i++)
                {
                    float f = i / (float)n, an = f * vueltas * 6.283f - t * 1.15f + h * 6.283f / e.Helice, punta = Mathf.Sin(f * Mathf.PI), ra = p.Medio * .75f + .018f + .022f * punta + .012f * Mathf.Sin(t * 1.6f + f * 9 + h * 2) + .05f * p.Golpe;
                    var s = c + eje * ((f - .5f) * p.Largo * 1.04f) + (ex * Mathf.Cos(an) + ey * Mathf.Sin(an)) * ra;
                    var d = Vector3.Cross(i == 0 ? eje : s - q0, s - _ojo).normalized * ((e.N == "espectro" ? .060f : .036f) * Mathf.Sqrt(punta) * Mathf.Min(1, q) * Cerca(s));
                    if (i == 1)
                        l0 = Vector3.zero;
                    if (i > 0)
                    {
                        float v0 = .5f - (h + 1) * .0625f, u = Mathf.Repeat(t * .12f + h * .4f, 1f) * .5f;
                        Cuadro(l, q0 - l0, q0 + l0, s + d, s - d, u + .5f * (i - 1) / n, v0 + .002f, u + .5f * f, v0 + .0605f);
                    }
                    q0 = s;
                    l0 = d;
                }
            }
        }
        switch (apunta ? Forma_.Nada : e.F)
        {
            case Forma_.Escudo:
                {
                    int n = p.Largo < .6f ? 5 : e.Cuantos;
                    for (int i = 0; i < n; i++)
                    {
                        float f = (i + .5f) / n, an = t * e.FVel + i * 2.4f, k = Mathf.Clamp01(.55f + .75f * Mathf.Sin(t * .9f + i * 2.1f) + p.Golpe);
                        if (k < .05f)
                            continue;
                        var ra = ex * Mathf.Cos(an) + ey * Mathf.Sin(an);
                        var w = c + eje * ((f - .5f) * .92f * p.Largo) + ra * (p.Medio + e.FRadio * (1.6f - .6f * k));
                        float ta = e.FTam * .5f * k * Cerca(w);
                        Plano(l, w, Vector3.Cross(eje, ra) * ta, eje * ta, 2, 0, i % 6);
                    }
                    break;
                }
            case Forma_.Arcada:
                p.D3 += e.Cuantos * q * gr * dt;
                while (p.D3 > 1)
                {
                    p.D3--;
                    var s = p.P[_az.Next(p.P.Count)];
                    float ta = e.FTam * R(.5f, 1.15f);
                    var h = s.Hacia;
                    if (l.L.Count < Granos - 20)
                        l.L.Add(new Grano { P = s.Mundo, V = h * .01f, Nace = t, Vive = R(.5f, 1.1f), De = ta * .8f, A = ta * 1.05f, Fila = 2, Alza = true, Cual = (byte)_az.Next(8), De_ = p });
                }
                break;
            case Forma_.Orbita:
            case Forma_.Alma:
                {
                    int n = p.Largo < .35f ? Mathf.Max(2, e.Cuantos - 1) : e.Cuantos;
                    for (int i = 0; i < n; i++)
                    {
                        float f = (i + .5f) / n, an = t * e.FVel + i * 2.4f, ra = p.Medio + e.FRadio + .014f * Mathf.Sin(t * 1.7f + i);
                        var w = c + eje * ((f - .5f) * .9f + (e.F == Forma_.Alma ? .12f * Mathf.Sin(t * .8f + i * 2) : 0)) * p.Largo + (ex * Mathf.Cos(an) + ey * Mathf.Sin(an)) * ra;
                        float k = (e.F == Forma_.Alma
                        ? .55f + .45f * Mathf.Sin(t * 1.3f + i * 1.9f)
                        : .8f + .2f * Mathf.Sin(t * 1.1f + i * 1.9f)) * Cerca(w);
                        if (k < .08f)
                            continue;
                        int cu = e.N is "ascension" ? 1
                        : e.N is "abismo" or "leyenda" ? (int)(t * 6 + i * 3)
                        : e.N == "espectro" ? (int)(t * 5 + i)
                        : i;
                        if (e.F == Forma_.Alma)
                        {
                            Sello(l, w, e.FTam * k, .25f * Mathf.Sin(t * 1.6f + i), 2, 0, cu);
                            Sello(l, w - Vector3.up * .03f, e.FTam * 1.1f * k, 0, 3, 0);
                        }
                        else
                            Sello(l, w, e.FTam * k, e.N is "guardian" or "leyenda" or "ascension" ? t * .7f + i : 0, 2, 0, cu);
                    }
                    break;
                }
            case Forma_.Zarpazo:
                p.D3 += e.Cuantos * .55f * q * dt;
                if (p.D3 > 1)
                {
                    p.D3 = R(0, .4f);
                    var s = p.P[_az.Next(p.P.Count)];
                    l.L.Add(new Grano { P = s.Mundo + s.Hacia * .02f, Nace = t, Vive = e.N == "tempestad" ? .16f : .42f, De = e.FTam * .75f, A = e.FTam * 1.15f, Giro = R(-.9f, .9f), Fila = 2, Cual = (byte)_az.Next(8), De_ = p });
                }
                break;
            case Forma_.Pluma:
                p.D3 += e.Cuantos * .6f * q * dt;
                if (p.D3 > 1)
                {
                    p.D3--;
                    var s = p.P[_az.Next(p.P.Count)];
                    l.L.Add(new Grano { P = s.Mundo, V = Vector3.up * R(.02f, .10f) + Bola() * .10f, Peso = .07f, Mece = R(1.5f, 2.6f), Nace = t, Vive = R(1.4f, 2.2f), De = e.FTam, A = e.FTam * .6f, Giro = R(0, 6.28f), VGiro = R(-.9f, .9f), Fila = 2, Cual = (byte)_az.Next(8) });
                }
                break;
        }
    }

    private static float Cerca(Vector3 w) => Mathf.Clamp(((w - _ojo).magnitude - .16f) / .45f, .12f, 1f);

    private static void Pinta(Lote l, float t, float dt)
    {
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
            g.V.y -= g.Peso * dt;
            g.P += g.V * dt;
            if (g.De_ != null && g.De_.Base != null)
            {
                g.P += g.De_.Salto * .88f;
                if (g.Traga)
                {
                    Vector3 c = g.De_.Base.TransformPoint(g.De_.Centro);
                    Vector3 eje = g.De_.Base.TransformDirection(g.De_.Eje);
                    var d = g.P - c;
                    d -= eje * Vector3.Dot(d, eje);
                    g.P -= d * dt * 1.5f;
                }
            }
            g.Giro += g.VGiro * dt;
            l.L[i] = g;
            var p = g.P;
            if (g.Mece > 0)
                p += _der * .03f * Mathf.Sin((t - g.Nace) * g.Mece * 2);
            float ta = Cerca(p) * (g.Fila == 4 ? g.A * Mathf.Sqrt(f) : Mathf.Lerp(g.De, g.A, f));
            if (g.Fila == 2)
                ta *= Mathf.Min(1, Mathf.Min(f / .12f, (1 - f) / .3f));
            if (g.Fila == 2 && g.Alza)
                p += g.V.normalized * ta * .44f;
            else if (g.Fila is 3 or 5 or 6)
                ta *= 1 - f * f;
            if (g.Fila == 4)
            {
                if (f > .8f)
                    ta *= 1;
            }
            Sello(l, p, ta, g.Giro, g.Fila, f, g.Cual, g.Alza
            ? (g.Fila == 2 ? g.V.normalized : Vector3.Lerp(Vector3.up, g.V.normalized, .4f).normalized)
            : null);
        }
        bool ve = l.N > 0;
        if (l.G == null)
            return;
        if (l.G.activeSelf != ve)
            l.G.SetActive(ve);
        if (!ve)
        {
            l.Antes = 0;
            return;
        }
        for (int k = l.N * 4; k < l.Antes * 4; k++)
            Lleva.P(l.Pv, k, _ojo);
        int van = Math.Max(l.N, l.Antes) * 4;
        Lleva.A(l.Pv, l.V, van * 3);
        Lleva.A(l.Pu, l.U, van * 2);
        l.Antes = l.N;
        l.Ma.SetVertices(l.V);
        l.Ma.SetUVs(0, l.U);
        l.Ma.bounds = new Bounds(_ojo, Vector3.one * 200f);
        float b = l.E.Fuerza * Mathf.Max(.6f, l.Luz) * Mathf.Clamp(Config.BrilloSkins.Value, 0f, 2f);
        l.M.SetColor("_EmissiveColor", new Color(b, b, b, 1));
    }
#if PRUEBA
    internal static string Estado() =>
        $"auras {_p.Count} ({string.Join(" ", _p.Select(p => $"{p.E.Arma}:{p.L.E.N} puntos {p.P.Count} largo {p.Largo:F2} encanto {p.Encanto} viva {p.Viva}"))}) granos {_lo.Values.Sum(l => l.L.Count)} humo {_lo.Values.Sum(l => l.L.Count(g => g.Fila == 0))} en {(_lo.Values.SelectMany(l => l.L).Take(3).Aggregate("", (s, g) => s + ((UnityEngine.Vector3)(g.P - _ojo)).ToString("F2") + " t" + g.A.ToString("F2")))} centro {(_p.Count > 0
        ? ((UnityEngine.Vector3)((Vector3)_p[0].Base.TransformPoint(_p[0].Centro) - _ojo)).ToString("F2")
        : "")} cuadros {_lo.Values.Sum(l => l.N)} {Musica.Estado()}";
#endif
}
