// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// Los avisos en el suelo y lo que pasa después: veneno, rayos, fuego y golpes. Dónde y cuándo lo dice quien aloja; verlo y dolerse es cosa de cada uno.
using System;
using System.Collections.Generic;
using Comun;
using TheForest.Utils;
using UnityEngine;
using static Comun.Modelos;
namespace NocheRoja;

public enum Clase : byte { Sale = 1, Veneno, Rayo, Fuego, Golpe, Grito }
internal static class Zonas
{
    private sealed class Zona
    {
        internal Clase C;
        internal Vector3 P;
        internal float Radio, Desde, Aviso, Dura, Dano, ProxDano, ProxHumo;
        internal bool Dio;
        internal GameObject G;
        internal Mesh Aro, Aro2, Disco;
        internal MeshRenderer Uno, Dos;
        internal int Banda;
        internal bool Cambio;
    }

    private sealed class Humo
    {
        internal GameObject G;
        internal Vector3 P, V;
        internal float Nace, Vive, De, A, Giro;
        internal int Mat;
    }

    private static readonly List<Zona> _z = new();
    private static readonly List<Humo> _h = new();
    private static readonly Stack<GameObject> _libres = new();
    private static readonly List<(GameObject G, float Hasta)> _rayos = new();
    private static readonly System.Random _az = new();
    private const int MaxHumo = 90;

    internal static void Olvidar()
    {
        foreach (var z in _z)
            Fuera_(z);
        _z.Clear();
        foreach (var h in _h)
            if (h.G != null)
                UnityEngine.Object.Destroy(h.G);
        _h.Clear();
        while (_libres.Count > 0)
        {
            var g = _libres.Pop();
            if (g != null)
                UnityEngine.Object.Destroy(g);
        }
        foreach (var r in _rayos)
            if (r.G != null)
                UnityEngine.Object.Destroy(r.G);
        _rayos.Clear();
        Destello = Golpe = 0;
        Dentro = 0;
    }

    /// <summary>De 0 a 1: el blanco que deja un rayo cercano.</summary>
    internal static float Destello;
    /// <summary>De 0 a 1: el rojo en los bordes cuando algo del suelo hace daño. Dentro: en qué círculo se está parado; Ya: si está quemando o apenas avisa.</summary>
    internal static float Golpe;
    internal static Clase Dentro;
    internal static bool Ya;
    internal static bool Hay =>
    _z.Count > 0 || Golpe > 0;
    private static float _proxQueja;

    /// <summary>Dónde poner la calavera de cada círculo que hace daño.</summary>
    internal static void Peligros(List<(Vector3 P, Clase C, float R)> l)
    {
        l.Clear();
        foreach (var z in _z)
            if (z.C != Clase.Grito)
                l.Add((z.P, z.C, z.Radio));
    }

    // Rojo siempre quiere decir «sal de ahí». El segundo color dice qué es: morado el veneno, azul el rayo, naranja el fuego.
    private static readonly Color Alerta = new(1f, .06f, .03f);
    private static float N() =>
    (float)_az.NextDouble();
    internal static Color Toxico = new(.62f, .08f, .95f);
    internal static float ToxicoAro = 1.6f, ToxicoTapa = .85f, ToxicoHumo = 1.3f;
    private static Color De(Clase c) =>
    c switch { Clase.Veneno => Toxico, Clase.Rayo => new(.35f, .60f, 1f), Clase.Fuego => new(1f, .38f, .06f), _ => new(1f, .10f, .06f) };

    // ---------- los materiales que suman luz: no son luces y casi no cuestan ----------
    private static Texture2D _nube, _punto;
    private static readonly Dictionary<string, Material> _m = new();

    private static Texture2D Nube(bool lisa)
    {
        ref var t = ref lisa ? ref _punto : ref _nube;
        if (t != null)
            return t;
        const int L = 64;
        var d = new Color32[L * L];
        for (int y = 0; y < L; y++)
            for (int x = 0; x < L; x++)
            {
                float u = (x + .5f) / L * 2 - 1, v = (y + .5f) / L * 2 - 1, r = Mathf.Sqrt(u * u + v * v), a = Mathf.Clamp01(1 - r);
                if (lisa)
                    a = a * a * a;
                else
                {
                    float n = Mathf.PerlinNoise(x * .09f + 3, y * .09f + 7) * .65f + Mathf.PerlinNoise(x * .21f, y * .21f) * .35f;
                    a = Mathf.SmoothStep(0, 1, a * 1.4f) * Mathf.Clamp01(n * 1.7f - .35f);
                }
                byte b = (byte)(a * 255);
                d[y * L + x] = new Color32(b, b, b, 255);
            }
        t = new Texture2D(L, L, TextureFormat.RGBA32, true, false) { name = "NocheRojaNube", hideFlags = Queda, wrapMode = TextureWrapMode.Clamp };
        t.SetPixels32(d);
        t.Apply(true, true);
        return t;
    }

    internal static Material Suma(Color c, float fuerza, int tex, float tapa = 0)
    {
        string k = $"{c}{fuerza}{tex}{tapa}";
        if (_m.TryGetValue(k, out var m) && m != null)
            return m;
        m = new Material(Shader.Find("HDRP/Unlit")) { name = "NocheRojaLuz", hideFlags = Queda, renderQueue = 3000 };
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.EnableKeyword("_EMISSIVE_COLOR_MAP");
        m.EnableKeyword("_ENABLE_FOG_ON_TRANSPARENT");
        m.SetOverrideTag("RenderType", "Transparent");
        foreach (var (n, v) in new (string, float)[] { ("_SurfaceType", 1), ("_BlendMode", 1), ("_SrcBlend", 1), ("_DstBlend", 1), ("_AlphaSrcBlend", 0), ("_AlphaDstBlend", 1), ("_ZWrite", 0), ("_TransparentZWrite", 0), ("_ZTestTransparent", 4), ("_ZTestDepthEqualForOpaque", 4), ("_CullMode", 0), ("_CullModeForward", 0), ("_EnableFogOnTransparent", 0), ("_EmissiveExposureWeight", 0), ("_AlphaRemapMin", 1), ("_AlphaRemapMax", 0) }) m.SetFloat(n, v);
        foreach (var p in new[] { "ShadowCaster", "DistortionVectors", "MOTIONVECTORS", "TransparentDepthPrepass", "TransparentDepthPostpass", "TransparentBackface" })
            m.SetShaderPassEnabled(p, false);
        m.SetTexture("_UnlitColorMap", Texture2D.blackTexture);
        m.SetColor("_UnlitColor", new Color(0, 0, 0, tapa > 0 ? tapa : 1));
        if (tapa > 0)
        {
            m.SetFloat("_BlendMode", 0);
            m.SetFloat("_DstBlend", 10);
            m.SetFloat("_AlphaDstBlend", 10);
            m.SetFloat("_AlphaRemapMin", 0);
            m.SetFloat("_AlphaRemapMax", 1);
            m.SetTexture("_UnlitColorMap", Texture2D.whiteTexture);
        }
        m.SetTexture("_EmissiveColorMap", tex == 0 ? Texture2D.whiteTexture : Nube(tex == 2));
        m.SetColor("_EmissiveColor", c * fuerza * _tono);
        _base[k] = c * fuerza;
        return _m[k] = m;
    }

    internal static float Tono_ =>
        _tono;
    private static float _tono = 1;
    private static readonly Dictionary<string, Color> _base = new();

    /// <summary>En la noche roja todo se ve con más exposición: los brillos bajan lo mismo para no quemarse.</summary>
    internal static void Tono(float k)
    {
        _tono = k;
        foreach (var (n, m) in _m) if (m != null)
            m.SetColor("_EmissiveColor", _base[n] * k);
    }

    // ---------- humo: cuadros que miran a la cámara ----------
    internal static void Soltar(Vector3 p, Vector3 v, float vive, float de, float a, Material m)
    {
        if (_h.Count >= MaxHumo)
            return;
        GameObject g = null;
        while (_libres.Count > 0 && g == null)
            g = _libres.Pop();
        if (g == null)
        {
            g = Pieza(null, "NocheHumo", Cuadro, m, p, Quaternion.identity, Vector3.one);
            g.hideFlags = HideFlags.HideAndDontSave;
            g.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        else
        {
            g.GetComponent<MeshRenderer>().sharedMaterial = m;
            g.SetActive(true);
        }
        g.transform.position = p;
        g.transform.localScale = Vector3.one * .01f;
        _h.Add(new Humo { G = g, P = p, V = v, Nace = Time.time, Vive = vive, De = de, A = a, Giro = N() * 360 });
    }

    private static void Tierra(Vector3 p, float r, int n)
    {
        for (int i = 0; i < n; i++)
        {
            float a = N() * 6.283f;
            var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
            Soltar(p + d * r * .4f * N(), d * (.6f + N()) + Vector3.up * (.8f + N() * 1.4f), .8f + N() * .5f, .3f, 1.1f, Suma(new Color(.30f, .22f, .16f), .22f, 1));
        }
    }

    // ---------- rayos: quiebres hechos con cajas finas ----------
    private static void Trazo(Vector3 a, Vector3 b, float ancho, Color c, float dura)
    {
        var g = new GameObject("NocheRayo") { hideFlags = HideFlags.HideAndDontSave };
        var m = Suma(c, 9f, 0);
        float l = Vector3.Distance(a, b);
        int n = Mathf.Clamp((int)(l / 1.6f), 3, 22);
        var q = a;
        for (int i = 1; i <= n; i++)
        {
            var s = Vector3.Lerp(a, b, i / (float)n);
            if (i < n)
                s += new Vector3(N() - .5f, N() - .5f, N() - .5f) * Mathf.Min(2.4f, l / n * 1.1f);
            var d = s - q;
            if (d.sqrMagnitude > .0001f)
            {
                var x = Pieza(g.transform, "t", Cubo, m, (q + s) / 2, Quaternion.LookRotation(d), new Vector3(ancho, ancho, d.magnitude + ancho * .5f));
                x.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            q = s;
        }
        _rayos.Add((g, Time.time + dura));
    }

    /// <summary>El encantamiento de rayo salta de uno a otro.</summary>
    internal static void Cadena(List<Vector3> l)
    {
        if (LocalPlayer.Transform == null
        || l.Count == 0
        || (l[0] - LocalPlayer.Transform.position).sqrMagnitude > 80f * 80f)
            return;
        for (int i = 1; i < l.Count; i++)
            Trazo(l[i - 1], l[i], .035f, De(Clase.Rayo), .16f);
        foreach (var p in l)
            Soltar(p, Vector3.zero, .25f, 1.6f, .4f, Suma(De(Clase.Rayo), 2.2f, 2));
        Juego.Sonar(Sonidos.Chispa, l[0], .7f);
    }

    /// <summary>El segador remata.</summary>
    internal static void Siega(Vector3 p)
    {
        if (LocalPlayer.Transform == null || (p - LocalPlayer.Transform.position).sqrMagnitude > 3600f)
            return;
        for (int i = 0; i < 7; i++)
        {
            float a = i * .9f;
            Soltar(p, new Vector3(Mathf.Cos(a), 1.2f + N(), Mathf.Sin(a)) * 1.1f, .8f, .5f, .1f, Suma(Textos.Color_(3), 1.4f, 2));
        }
    }

    // ---------- las zonas ----------
    internal static void Nueva(Clase c, Vector3 p, float radio, float aviso, float dura, float dano)
    {
        var y = LocalPlayer.Transform;
        if (y == null || (y.position - p).sqrMagnitude > 140f * 140f)
            return;
        if (c == Clase.Sale)
        {
            if ((y.position - p).sqrMagnitude < 70f * 70f)
                Tierra(p, 1.2f, 9);
            Juego.Sonar(Sonidos.Tierra, p, .55f);
            return;
        }
        Cargar("NocheRoja", "NocheRoja.bin");
        float t = Time.time;
        var z = new Zona { C = c, P = p, Radio = radio, Desde = t, Aviso = aviso, Dura = dura, Dano = dano };
        z.G = new GameObject("NocheZona") { hideFlags = HideFlags.HideAndDontSave };
        z.G.transform.position = p;
        Tender(z);
        _z.Add(z);
        if (c == Clase.Grito)
            Juego.SonarLejos(Sonidos.Grito, p, 1f);
        else if (aviso > 0)
            Juego.Sonar(Sonidos.Marca, p, (y.position - p).sqrMagnitude < radio * radio ? 1f : .5f);
    }

    // El aviso se tiende sobre el terreno, así no se corta en las laderas. El disco se llena por bandas, del centro al borde.
    private const int Lados = 40, Bandas = 8;

    private static void Tender(Zona z)
    {
        float b = z.P.y - Juego.Alto(z.P.x, z.P.z);
        bool piso = Mathf.Abs(b) > .3f;
        Vector3 V(int l, float r)
        {
            float a = l * 6.28319f / Lados, x = Mathf.Cos(a) * r, w = Mathf.Sin(a) * r, y = piso ? 0 : Mathf.Clamp(Juego.Alto(z.P.x + x, z.P.z + w) - z.P.y, -r, r);
            return new Vector3(x, y + .10f, w);
        }
        var c = De(z.C);
        if (z.C == Clase.Grito)
        {
            z.Aro = Malla(z, l => (V(l, z.Radio * .94f), V(l, z.Radio)), Suma(c, 3f, 0));
            return;
        }
        z.Aro = Malla(z, l => (V(l, z.Radio - .34f), V(l, z.Radio)), Suma(Alerta, 3f, 0, .9f), 0);
        z.Uno = _puesto;
        z.Aro2 = Malla(z, l => (V(l, z.Radio - .34f), V(l, z.Radio)), z.C == Clase.Veneno ? Suma(c, ToxicoAro, 0, ToxicoTapa)
        : z.C == Clase.Golpe ? Suma(new Color(.16f, .01f, .01f), 1f, 0, .9f)
        : Suma(c, 2f, 0, .8f), 1);
        z.Dos = _puesto;
        var v = new Vector3[Lados * (Bandas + 1)];
        for (int n = 0; n <= Bandas; n++)
            for (int l = 0; l < Lados; l++)
                v[n * Lados + l] = V(l, z.Radio * n / Bandas);
        z.Disco = new Mesh { hideFlags = HideFlags.HideAndDontSave, name = "NocheDisco", vertices = v };
        z.Banda = 0;
        Poner_(z, z.Disco, Suma(c, z.C == Clase.Veneno ? .34f : .22f, 0, .5f));
        Llenar(z, z.Aviso <= 0 ? 1 : 0);
    }

    private static MeshRenderer _puesto; /// <summary>«par»: solo los tramos de un color, para que el aro quede a rayas como una cinta de peligro.</summary>

    private static Mesh Malla(Zona z, Func<int, (Vector3, Vector3)> f, Material m, int par = -1)
    {
        var v = new Vector3[Lados * 2];
        var t = new int[Lados * 6];
        for (int l = 0; l < Lados; l++)
        {
            (v[l], v[Lados + l]) = f(l);
            if (par >= 0 && l / 2 % 2 != par)
                continue;
            int s = (l + 1) % Lados, k = l * 6;
            t[k] = l;
            t[k + 1] = Lados + l;
            t[k + 2] = Lados + s;
            t[k + 3] = l;
            t[k + 4] = Lados + s;
            t[k + 5] = s;
        }
        var x = new Mesh { hideFlags = HideFlags.HideAndDontSave, name = "NocheAro", vertices = v, triangles = t };
        x.RecalculateBounds();
        Poner_(z, x, m);
        return x;
    }

    private static void Poner_(Zona z, Mesh x, Material m)
    {
        var g = Pieza(z.G.transform, "n", x, m, Vector3.zero, Quaternion.identity, Vector3.one);
        _puesto = g.GetComponent<MeshRenderer>();
        _puesto.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    private static void Llenar(Zona z, float k)
    {
        int n = Mathf.Clamp(Mathf.CeilToInt(k * Bandas), 1, Bandas);
        if (n == z.Banda || z.Disco == null)
            return;
        z.Banda = n;
        var t = new int[n * Lados * 6];
        int q = 0;
        for (int b = 0; b < n; b++)
            for (int l = 0; l < Lados; l++)
            {
                int s = (l + 1) % Lados, i0 = b * Lados, i1 = i0 + Lados;
                t[q++] = i0 + l;
                t[q++] = i1 + l;
                t[q++] = i1 + s;
                t[q++] = i0 + l;
                t[q++] = i1 + s;
                t[q++] = i0 + s;
            }
        z.Disco.triangles = t;
        z.Disco.RecalculateBounds();
    }

    private static void Fuera_(Zona z)
    {
        if (z.G != null)
            UnityEngine.Object.Destroy(z.G);
        if (z.Aro != null)
            UnityEngine.Object.Destroy(z.Aro);
        if (z.Aro2 != null)
            UnityEngine.Object.Destroy(z.Aro2);
        if (z.Disco != null)
            UnityEngine.Object.Destroy(z.Disco);
    }

    /// <summary>El jefe suelta brasas de su color, para que se le reconozca de lejos.</summary>
    internal static void Aura(Vector3 p, Color c)
    {
        float a = N() * 6.283f, r = .35f + N() * .35f;
        Soltar(p + new Vector3(Mathf.Cos(a) * r, .2f + N() * 1.7f, Mathf.Sin(a) * r), Vector3.up * (.5f + N() * .6f), .9f, .8f, .15f, Suma(c, 2.4f, 1));
    }

    internal static void Paso(float _)
    {
        if (Destello > 0)
            Destello = Mathf.Max(0, Destello - Time.deltaTime * 3f);
        if (Golpe > 0)
            Golpe = Mathf.Max(0, Golpe - Time.deltaTime * 1.7f);
        Dentro = 0;
        Ya = false;
        if (_z.Count == 0 && _h.Count == 0 && _rayos.Count == 0)
            return;
        float t = Time.time;
        var cam = LocalPlayer.MainCamTr;
        var yo = LocalPlayer.Transform.position;
        if (cam == null)
            return;
        for (int i = _rayos.Count - 1; i >= 0; i--)
            if (t > _rayos[i].Hasta)
            {
                if (_rayos[i].G != null)
                    UnityEngine.Object.Destroy(_rayos[i].G);
                _rayos.RemoveAt(i);
            }
        for (int i = _z.Count - 1; i >= 0; i--)
        {
            var z = _z[i];
            float e = t - z.Desde;
            if (e > z.Aviso + z.Dura || z.G == null)
            {
                Fuera_(z);
                _z.RemoveAt(i);
                continue;
            }
            bool ya = e >= z.Aviso;
            if (z.C == Clase.Grito)
            {
                z.G.transform.localScale = Vector3.one * Mathf.Clamp01(e / z.Dura);
                continue;
            }
            Llenar(z, ya ? 1 : e / z.Aviso);
            bool cam2 = (int)(e / (ya ? .45f : .16f)) % 2 == 1;
            if (cam2 != z.Cambio && z.Uno != null && z.Dos != null)
            {
                z.Cambio = cam2;
                (z.Uno.sharedMaterial, z.Dos.sharedMaterial) = (z.Dos.sharedMaterial, z.Uno.sharedMaterial);
            }
            float dx = yo.x - z.P.x, dz = yo.z - z.P.z;
            bool dentro = dx * dx + dz * dz < z.Radio * z.Radio && Mathf.Abs(yo.y - z.P.y) < 3.2f;
            if (dentro && (ya || !Ya))
            {
                Dentro = z.C;
                Ya = ya;
            }
            if (!ya)
                continue;
            if (!z.Dio)
            {
                z.Dio = true;
                Revienta(z);
                if (dentro && z.C is Clase.Rayo or Clase.Golpe && dentro)
                    Duele(z.Dano);
            }
            if (z.C is not (Clase.Veneno or Clase.Fuego))
                continue;
            if (dentro && t > z.ProxDano)
            {
                z.ProxDano = t + .5f;
                Duele(z.Dano * .5f);
            }
            if (t > z.ProxHumo)
            {
                z.ProxHumo = t + (z.C == Clase.Fuego ? .07f : .13f);
                float a = N() * 6.283f, r = z.Radio * Mathf.Sqrt(N()) * .9f;
                var p = z.P + new Vector3(Mathf.Cos(a) * r, .2f, Mathf.Sin(a) * r);
                if (z.C == Clase.Fuego)
                    Soltar(p, Vector3.up * (1.2f + N()), .55f + N() * .4f, .9f, .15f, Suma(new Color(1f, .33f + _az.Next(3) * .04f, .05f), 1.6f, 1));
                else
                    Soltar(p, Vector3.up * .35f, 1.7f, .9f, 2.3f, Suma(De(Clase.Veneno), ToxicoHumo, 1));
            }
        }
        for (int i = _h.Count - 1; i >= 0; i--)
        {
            var h = _h[i];
            float e = (t - h.Nace) / h.Vive;
            if (e >= 1 || h.G == null)
            {
                if (h.G != null)
                {
                    h.G.SetActive(false);
                    _libres.Push(h.G);
                }
                _h.RemoveAt(i);
                continue;
            }
            h.P += h.V * Time.deltaTime;
            var tr = h.G.transform;
            tr.position = h.P;
            tr.rotation = Quaternion.LookRotation(h.P - cam.position) * Quaternion.Euler(0, 0, h.Giro + e * 40);
            float k = e < .2f ? e / .2f : (1 - e) / .8f;
            tr.localScale = Vector3.one * Mathf.Max(.01f, Mathf.Lerp(h.De, h.A, e) * Mathf.Sqrt(k));
        }
    }

    private static void Revienta(Zona z)
    {
        float d = Vector3.Distance(z.P, LocalPlayer.Transform.position);
        switch (z.C)
        {
            case Clase.Rayo:
                Trazo(z.P + new Vector3(N() * 16 - 8, 55, N() * 16 - 8), z.P, .16f, new Color(.55f, .75f, 1f), .22f);
                Trazo(z.P + Vector3.up * 24 + new Vector3(N() * 9, 0, N() * 9), z.P + new Vector3(N() * 5 - 2.5f, 0, N() * 5 - 2.5f), .06f, De(Clase.Rayo), .16f);
                Soltar(z.P + Vector3.up, Vector3.zero, .35f, 9f, 2f, Suma(De(Clase.Rayo), 2.6f, 2));
                Tierra(z.P, z.Radio, 6);
                if (d < 40)
                    Destello = Mathf.Max(Destello, 1 - d / 40f);
                Juego.Sonar(Sonidos.Trueno, z.P, 1f);
                break;
            case Clase.Golpe:
                Tierra(z.P, z.Radio * 1.6f, 18);
                Juego.Sonar(Sonidos.Golpe, z.P, 1f);
                break;
            case Clase.Fuego:
                Juego.Sonar(Sonidos.Fuego, z.P, .8f);
                break;
            case Clase.Veneno:
                Juego.Sonar(Sonidos.Gas, z.P, .5f);
                break;
        }
    }

    internal static float Dolio;

    private static void Duele(float n)
    {
        try
        {
            LocalPlayer.Vitals?.ApplyDamage(n);
            Dolio += n;
        }
        catch { }
        Golpe = Mathf.Min(1f, Mathf.Max(Golpe, .62f) + n * .02f);
        if (Time.time < _proxQueja)
            return;
        _proxQueja = Time.time + 1.25f;
        Juego.Sonar(Sonidos.Dolor, LocalPlayer.MainCamTr.position, 1f);
        if (Dentro is Clase.Veneno or Clase.Fuego)
            Juego.Sonar(Dentro == Clase.Fuego ? Sonidos.Fuego : Sonidos.Gas, LocalPlayer.Transform.position, .9f);
    }
}
/// <summary>Los del propio juego.</summary>
internal static class Sonidos
{
    internal const string Trueno = "event:/SotF Events/Ambient/Thunder/thunder_close", Lejos = "event:/SotF Events/Ambient/Thunder/thunder_distant";
    internal static string Grito = "event:/mutants/mutant_jack/old_female_01/old_female_01_scream_at_player_threaten", Tierra = "event:/combat/weapons/rock/rock_smash", Marca = "event:/mutants/creepies/armsy/armsy_whoosh", Chispa = "event:/SotF Events/player sounds/Weapons/stun Gun/StunGun Fire", Golpe = "event:/combat/CannibalWeapons/heavy_club_hits_tree", Fuego = "event:/fire/fire_built_start", Gas = "event:/fire/dynamite/dynamite_light", Cofre = "event:/SotF Events/player sounds/Interactable Props/Crates Plastic/Crate_b_Open", Dolor = "event:/player/player_vox/player_hurt", Logro = "event:/ui/ingame/ui_upgrade_success", Encanta = "event:/combat/weapons/artifact/artifact_turn_off";
}
