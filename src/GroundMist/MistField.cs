// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved. No copiar, resubir ni usar para entrenar IA / Do not copy, re-upload or use to train AI.
// ============================================================================
//  El cálculo de la neblina. Corre en un hilo aparte y no toca nada del juego: solo números.
//  Ideas de las técnicas que se investigaron:
//    - el viento no es un volumen, es un dibujo de ruido que se desliza (como en la hierba de Ghost of Tsushima);
//    - más puntos cerca y menos lejos: la malla y la textura se estiran con la distancia (curva Donde);
//    - lo que se mueve no empuja partículas: deja velocidad en una cuadrícula chica que se arrastra a sí misma;
//    - la profundidad no se calcula en la tarjeta de video: el grosor sale de la altura del terreno, ya conocida.
// ============================================================================
using System;
namespace GroundMist;

internal struct Movil { public float X, Z, Vx, Vz, R, F; }
internal struct Golpe { public float X, Z, R, F; }

internal sealed class Entrada
{
    public float Ex, Ey, Ez, Dt, Sx, Sz, Densidad = 1, Altura = 1, Mar = -1000, Lx, Lz, Dx, Dy = 1, Dz, Noche, Roja, Rx, Rz, Viento;
    public bool Toca = true;
    public readonly Movil[] M = new Movil[24];
    public int N;
    public readonly Golpe[] G = new Golpe[8];
    public int Ng;
}

internal sealed unsafe class Campo
{
    internal readonly int Nivel, T, Q, L, Vl;
    internal readonly float[] Nn;
    internal readonly float R, A;
    internal readonly float[] V;
    internal readonly byte[] Px;                    // puntos de la malla y dibujo de cada capa
    private readonly float[] _w, _p, _b, _g;
    private readonly float[] _h, _peso;
    private readonly float[] _s;      // hasta dónde llega la neblina en cada punto del dibujo

    // el terreno: se lee directo de la memoria del juego, sin copiarlo; la neblina se acuesta sobre una versión suave y así llena los huecos
    private float* _a;
    private int _n, _ns, _pi, _pj;
    private float _tx, _tz, _paso, _k, _y0;
    private float[] _suave;
    internal bool Listo => _a != null;

    // techo: 0 al aire libre, 1 bajo techo (lo llena el hilo del juego)
    internal const int Nt = 48;
    internal readonly float[] Techo = new float[Nt * Nt];

    internal Campo(int nivel, int texeles, int cuadros, int capas, float alcance)
    {
        Nivel = nivel;
        F = nivel == 3 ? 112 : nivel == 2 ? 72 : 48;
        C = nivel == 3 ? .235f : nivel == 2 ? .36f : .5f;
        int f2 = F * F;
        _vx = new float[f2];
        _vz = new float[f2];
        _ox = new float[f2];
        _oz = new float[f2];
        _c = new float[f2];
        _vx2 = new float[f2];
        _vz2 = new float[f2];
        _ox2 = new float[f2];
        _oz2 = new float[f2];
        _c2 = new float[f2];
        Nn = new float[(cuadros + 1) * (cuadros + 1) * capas * 3];
        _s = new float[texeles * texeles];
        T = texeles;
        Q = cuadros;
        L = capas;
        R = alcance;
        A = 17f;
        Vl = (Q + 1) * (Q + 1);
        V = new float[Vl * L * 3];
        Px = new byte[T * L * T * 4];
        for (int i = 0; i < Px.Length; i++)
            Px[i] = (byte)((i & 3) == 3 ? 0 : 255);
        _w = new float[Q + 1];
        for (int i = 0; i <= Q; i++) _w[i] = Donde(i * 2f / Q - 1f);
        _p = new float[T];
        for (int i = 0; i < T; i++)
        {
            float q = (i + .5f) / T * Q;
            int a = Math.Min(Q - 1, (int)q);
            _p[i] = _w[a] + (_w[a + 1] - _w[a]) * (q - a);
        }
        _b = new float[Vl];
        _g = new float[Vl];
        _h = new float[L];
        _peso = new float[L];
        // las capas no están a alturas fijas: van repartidas entre el suelo y la superficie de la neblina, y bajan todas juntas donde esta se acaba.
        // Así ninguna tiene un borde propio y no se ven escalones
        for (int k = 0; k < L; k++) _h[k] = .16f + .84f * k / (L - 1f);
    }

    /// <summary>De -1..1 a metros: cerca los puntos van juntos y lejos separados.</summary>
    private float Donde(float u) => A * u + (R - A) * u * u * u;

    internal void Terreno(float* alto, int n, bool gira, float k, float y0, float x0, float z0, float paso)
    {
        _n = n;
        _ns = (n - 1) / 4 + 1;
        _pi = gira ? n : 1;
        _pj = gira ? 1 : n;
        _k = k;
        _y0 = y0;
        _tx = x0;
        _tz = z0;
        _paso = paso;
        _suave = null;
        _a = alto;
    }

    private void Alisa()
    {
        var s = new float[_ns * _ns];
        for (int j = 0; j < _ns; j++)
            for (int i = 0; i < _ns; i++)
                s[j * _ns + i] = _a[Math.Min(_n - 1, j * 4) * _pj + Math.Min(_n - 1, i * 4) * _pi] * _k + _y0;
        int r = Math.Max(1, (int)(9f / (_paso * 4)));
        var t = new float[s.Length];
        for (int v = 0; v < 2; v++)
        {
            Borra(s, t, _ns, r, 1, _ns);
            Borra(t, s, _ns, r, _ns, 1);
        }
        _suave = s;
    }

    private static void Borra(float[] a, float[] b, int n, int r, int paso, int fila)
    {
        for (int j = 0; j < n; j++)
        {
            int o = j * fila;
            float s = 0;
            for (int i = -r; i <= r; i++)
                s += a[o + Math.Clamp(i, 0, n - 1) * paso];
            float k = 1f / (2 * r + 1);
            for (int i = 0; i < n; i++)
            {
                b[o + i * paso] = s * k;
                s += a[o + Math.Min(n - 1, i + r + 1) * paso] - a[o + Math.Max(0, i - r) * paso];
            }
        }
    }

    private static float Lee(float[] a, int n, float x, float z)
    {
        x = Math.Clamp(x, 0, n - 1.001f);
        z = Math.Clamp(z, 0, n - 1.001f);
        int i = (int)x, j = (int)z;
        float fx = x - i, fz = z - j;
        int o = j * n + i;
        float p = a[o] + (a[o + 1] - a[o]) * fx, q = a[o + n] + (a[o + n + 1] - a[o + n]) * fx;
        return p + (q - p) * fz;
    }

    internal float Alto(float x, float z)
    {
        x = Math.Clamp((x - _tx) / _paso, 0, _n - 1.001f);
        z = Math.Clamp((z - _tz) / _paso, 0, _n - 1.001f);
        int i = (int)x, j = (int)z;
        float fx = x - i, fz = z - j;
        float* o = _a + (long)j * _pj + (long)i * _pi;
        float p = o[0] + (o[_pi] - o[0]) * fx, q = o[_pj] + (o[_pj + _pi] - o[_pj]) * fx;
        return (p + (q - p) * fz) * _k + _y0;
    }

    internal float Suave(float x, float z) =>
        _suave == null
        ? Alto(x, z)
        : Lee(_suave, _ns, (x - _tx) / (_paso * 4), (z - _tz) / (_paso * 4));

    // ---------- el ruido: una sola baldosa de 256 que se repite sin costura ----------
    private static float[] _r;

    private static float[] Ruido()
    {
        var d = new Random(7);
        var o = new float[65536];
        float am = 1, tot = 0;
        for (int c = 8; c <= 64; c *= 2)
        {
            var g = new float[c * c];
            for (int i = 0; i < g.Length; i++)
                g[i] = (float)d.NextDouble();
            for (int y = 0; y < 256; y++)
                for (int x = 0; x < 256; x++)
                {
                    float fx = x * c / 256f, fy = y * c / 256f;
                    int a = (int)fx, b = (int)fy;
                    float u = fx - a, v = fy - b;
                    u = u * u * (3 - 2 * u);
                    v = v * v * (3 - 2 * v);
                    int a1 = (a + 1) % c, b1 = (b + 1) % c;
                    float p = g[b * c + a] + (g[b * c + a1] - g[b * c + a]) * u, q = g[b1 * c + a] + (g[b1 * c + a1] - g[b1 * c + a]) * u;
                    o[y * 256 + x] += (p + (q - p) * v) * am;
                }
            tot += am;
            am *= .55f;
        }
        float mn = 9, mx = -9;
        foreach (var x in o)
        {
            mn = MathF.Min(mn, x);
            mx = MathF.Max(mx, x);
        }
        for (int i = 0; i < o.Length; i++)
            o[i] = (o[i] - mn) / (mx - mn);
        return o;
    }

    private static float N(float x, float z)
    {
        int i = (int)MathF.Floor(x), j = (int)MathF.Floor(z);
        float u = x - i, v = z - j;
        int a = i & 255, a1 = (i + 1) & 255, b = (j & 255) << 8, b1 = ((j + 1) & 255) << 8;
        float p = _r[b + a] + (_r[b + a1] - _r[b + a]) * u, q = _r[b1 + a] + (_r[b1 + a1] - _r[b1 + a]) * u;
        return p + (q - p) * v;
    }

    // ---------- lo que se mueve ----------
    internal readonly int F;
    internal readonly float C;
    private float[] _vx, _vz, _ox, _oz, _c, _vx2, _vz2, _ox2, _oz2, _c2;
    private int _fi = int.MinValue, _fj;
    internal bool Quieto = true;
    internal float Vivo;

    private int Mo(int a)
    {
        a %= F;
        return a < 0 ? a + F : a;
    }

    private void Corre(int fi, int fj)
    {
        // la cuadrícula va con el jugador: se cambia de sitio sin mover los datos, y lo que entra por el borde llega limpio
        if (_fi == int.MinValue || Math.Abs(fi - _fi) >= F || Math.Abs(fj - _fj) >= F)
        {
            foreach (var a in new[] { _vx, _vz, _ox, _oz, _c })
                Array.Clear(a, 0, a.Length);
            _fi = fi;
            _fj = fj;
            Quieto = true;
            return;
        }
        while (_fi != fi)
        {
            int s = Math.Sign(fi - _fi), col = Mo(s > 0 ? _fi + F : _fi - 1);
            for (int j = 0; j < F; j++)
            {
                int o = j * F + col;
                _vx[o] = _vz[o] = _ox[o] = _oz[o] = _c[o] = 0;
            }
            _fi += s;
        }
        while (_fj != fj)
        {
            int s = Math.Sign(fj - _fj), fil = Mo(s > 0 ? _fj + F : _fj - 1);
            for (int i = 0; i < F; i++)
            {
                int o = fil * F + i;
                _vx[o] = _vz[o] = _ox[o] = _oz[o] = _c[o] = 0;
            }
            _fj += s;
        }
    }

    private void Mueve(Entrada e)
    {
        float dt = Math.Min(e.Dt, .06f);
        int m = 0;
        for (int k = 0; k < e.N; k++)
        {
            var q = e.M[k];
            float s = MathF.Sqrt(q.Vx * q.Vx + q.Vz * q.Vz);
            if (q.F <= .02f)
                continue;
            float r = q.R, al = r * 3.4f;
            int i0 = Math.Max(_fi, (int)MathF.Floor((q.X - al) / C)), i1 = Math.Min(_fi + F - 1, (int)MathF.Ceiling((q.X + al) / C)), j0 = Math.Max(_fj, (int)MathF.Floor((q.Z - al) / C)), j1 = Math.Min(_fj + F - 1, (int)MathF.Ceiling((q.Z + al) / C));
            if (i0 > i1 || j0 > j1)
                continue;
            m++;
            float ux = s > .05f ? q.Vx / s : 0, uz = s > .05f ? q.Vz / s : 0, sv = Math.Min(s, 9f), jala = 1 - MathF.Exp(-dt * 11f);
            for (int j = j0; j <= j1; j++) for (int i = i0; i <= i1; i++)
            {
                float dx = (i + .5f) * C - q.X, dz = (j + .5f) * C - q.Z, d2 = (dx * dx + dz * dz) / (r * r);
                if (d2 > 11f)
                    continue;
                int o = Mo(j) * F + Mo(i);
                float g = MathF.Exp(-d2 * 1.1f) * q.F, g2 = MathF.Exp(-d2 * .32f) * q.F, d = MathF.Sqrt(d2) + .001f;
                float nx = dx / (d * r), nz = dz / (d * r);
                // adelante empuja, a los lados devuelve: de esa diferencia salen los remolinos detrás de quien camina
                float lado = nx * -uz + nz * ux;
                float qx = q.Vx * g * .95f - q.Vx * (g2 - g) * .45f + nx * sv * g2 * .34f * (.35f + .65f * MathF.Abs(lado)), qz = q.Vz * g * .95f - q.Vz * (g2 - g) * .45f + nz * sv * g2 * .34f * (.35f + .65f * MathF.Abs(lado));
                float peso = jala * Math.Min(1f, g2 * 1.3f);
                _vx[o] += (qx - _vx[o]) * peso;
                _vz[o] += (qz - _vz[o]) * peso;
                float quiere = g * Math.Min(1f, .35f + sv * .22f);
                if (_c[o] < quiere)
                    _c[o] += (quiere - _c[o]) * (1 - MathF.Exp(-dt * 9f));
                float borde = MathF.Exp(-(d - 1.9f) * (d - 1.9f) * 3.2f) * q.F * Math.Min(1f, sv * .18f);
                if (borde > .05f && _c[o] > -borde * .95f && _c[o] < .4f)
                    _c[o] -= borde * dt * 7f;
            }
        }
        for (int k = 0; k < e.Ng; k++)
        {
            var q = e.G[k];
            float al = q.R * 2.6f;
            m++;
            for (int j = Math.Max(_fj, (int)((q.Z - al) / C) - 1); j <= Math.Min(_fj + F - 1, (int)((q.Z + al) / C) + 1); j++)
                for (int i = Math.Max(_fi, (int)((q.X - al) / C) - 1); i <= Math.Min(_fi + F - 1, (int)((q.X + al) / C) + 1); i++)
                {
                    float dx = (i + .5f) * C - q.X, dz = (j + .5f) * C - q.Z, d = MathF.Sqrt(dx * dx + dz * dz) + .01f, x = d / q.R;
                    if (x > 2.6f)
                        continue;
                    int o = Mo(j) * F + Mo(i);
                    float emp = q.F * x * MathF.Exp(1 - x * x * .9f);
                    _vx[o] += dx / d * emp;
                    _vz[o] += dz / d * emp;
                    _c[o] = Math.Max(_c[o], Math.Min(1f, q.F * .4f) * MathF.Exp(-x * x * 1.6f));
                    if (x > 1.1f)
                        _c[o] -= .75f * MathF.Exp(-(x - 1.5f) * (x - 1.5f) * 8f);
                }
        }
        if (m == 0 && Quieto)
            return;
        float fr = MathF.Exp(-dt * 1.15f), vu = MathF.Exp(-dt * .30f), ll = MathF.Exp(-dt * .24f), mx = 0;
        for (int j = _fj; j < _fj + F; j++)
        {
            int fj = Mo(j) * F;
            for (int i = _fi; i < _fi + F; i++)
            {
                int o = fj + Mo(i);
                float x = i - _vx[o] * dt / C, z = j - _vz[o] * dt / C;
                x = Math.Clamp(x, _fi, _fi + F - 1.01f);
                z = Math.Clamp(z, _fj, _fj + F - 1.01f);
                int a = (int)MathF.Floor(x), b = (int)MathF.Floor(z);
                float u = x - a, v = z - b;
                int a0 = Mo(a), a1 = Mo(a + 1), b0 = Mo(b) * F, b1 = Mo(b + 1) * F;
                float p00 = (1 - u) * (1 - v), p10 = u * (1 - v), p01 = (1 - u) * v, p11 = u * v;
                int k0 = b0 + a0, k1 = b0 + a1, k2 = b1 + a0, k3 = b1 + a1;
                float wx = (_vx[k0] * p00 + _vx[k1] * p10 + _vx[k2] * p01 + _vx[k3] * p11) * fr, wz = (_vz[k0] * p00 + _vz[k1] * p10 + _vz[k2] * p01 + _vz[k3] * p11) * fr, cl = (_c[k0] * p00 + _c[k1] * p10 + _c[k2] * p01 + _c[k3] * p11) * ll;
                _vx2[o] = wx;
                _vz2[o] = wz;
                _c2[o] = cl;
                _ox2[o] = Math.Clamp((_ox[k0] * p00 + _ox[k1] * p10 + _ox[k2] * p01 + _ox[k3] * p11 + wx * dt) * vu, -5, 5);
                _oz2[o] = Math.Clamp((_oz[k0] * p00 + _oz[k1] * p10 + _oz[k2] * p01 + _oz[k3] * p11 + wz * dt) * vu, -5, 5);
                mx = Math.Max(mx, Math.Abs(cl) + Math.Abs(wx) * .1f + Math.Abs(wz) * .1f + Math.Abs(_ox2[o]) * .1f + Math.Abs(_oz2[o]) * .1f);
            }
        }
        (_vx, _vx2) = (_vx2, _vx);
        (_vz, _vz2) = (_vz2, _vz);
        (_ox, _ox2) = (_ox2, _ox);
        (_oz, _oz2) = (_oz2, _oz);
        (_c, _c2) = (_c2, _c);
        Vivo = mx;
        Quieto = mx < .01f;
        if (Quieto)
            foreach (var a in new[] { _vx, _vz, _ox, _oz, _c })
                Array.Clear(a, 0, a.Length);
    }

    // ---------- un cuadro de neblina ----------
    private int _vez;
    internal static float Umbral = .33f, Alza = 1.6f, Golpea = 2.3f, Espesor = 6f, Largo = 8f, Grande = 3.4f, Cerca = 2.1f, Llano = .24f, Tuerce = 5f, Surco = .95f, Sombra = .58f, Wx = .94f, Wz = .34f, Tope = .90f, TopeLejos = .72f, Velo = .13f, Bajo = .125f, Relieve = .085f, Ola = .03f, Pliega = 1.6f, Hundido = .5f, PesoR = .9f;

    internal void Paso(Entrada e, bool todo)
    {
        if (_a == null)
            return;
        _r ??= Ruido();
        if (_suave == null)
        {
            Alisa();
            todo = true;
        }
        float cx = e.Ex, cz = e.Ez;
        if (e.Toca)
        {
            Corre((int)MathF.Floor(cx / C) - F / 2, (int)MathF.Floor(cz / C) - F / 2);
            Mueve(e);
        }
        bool vivo = e.Toca && !Quieto;
        int S = Q + 1;
        _vez++;
        for (int j = 0; j < S; j++)
            for (int i = 0; i < S; i++)
            {
                float x = cx + _w[i], z = cz + _w[j], g = Math.Max(Alto(x, z), e.Mar), s = Math.Max(Suave(x, z), e.Mar);
                float b = g + Math.Clamp((s - g) * .5f, -.03f, .22f);
                int o = j * S + i;
                _b[o] = b;
                {
                    float px = (Suave(x + 3, z) - Suave(x - 3, z)) / 6, pz = (Suave(x, z + 3) - Suave(x, z - 3)) / 6;
                    float pe = Math.Clamp((MathF.Sqrt(px * px + pz * pz) - Llano) / .45f, 0, 1);
                    _g[o] = 1 - pe * pe * (3 - 2 * pe) * .88f;
                }
            }
        // de noche casi no hay luz del ambiente: la capa de arriba, que es la que ve la luna, pesa más
        {
            float tot = 0;
            for (int k = 0; k < L; k++)
            {
                _peso[k] = k == L - 1 ? .8f + (L - 1) * (.3f * e.Noche + PesoR * e.Roja) : 1f;
                tot += _peso[k];
            }
            for (int k = 0; k < L; k++)
                _peso[k] /= tot;
        }
        float r2 = R * R, lim = R * .30f, media = (F / 2 - 3) * C;
        for (int y = 0; y < T; y++)
        {
            float pz = _p[y], z = cz + pz;
            float qv = (y + .5f) / T * Q;
            int vj = Math.Min(Q - 1, (int)qv);
            float fv = qv - vj;
            bool lejosZ = MathF.Abs(pz) > 14f;
            if (!todo && lejosZ && ((y + _vez) & 3) != 0)
                continue;      // lo lejano se repasa cada cuatro veces: no se nota
            for (int xk = 0; xk < T; xk++)
            {
                float px = _p[xk];
                if (!todo && !lejosZ && MathF.Abs(px) > 14f && ((xk + _vez) & 3) != 0)
                    continue;
                float d2 = px * px + pz * pz;
                int o4 = (y * T * L + xk) * 4 + 3;
                if (d2 > r2)
                {
                    for (int k = 0; k < L; k++)
                        Px[o4 + k * T * 4] = 0;
                    continue;
                }
                float x = cx + px, qu = (xk + .5f) / T * Q;
                int vi = Math.Min(Q - 1, (int)qu);
                float fu = qu - vi;
                int vo = vj * S + vi;
                float b0 = _b[vo] + (_b[vo + 1] - _b[vo]) * fu, b1 = _b[vo + S] + (_b[vo + S + 1] - _b[vo + S]) * fu, b = b0 + (b1 - b0) * fv;
                float l0 = _g[vo] + (_g[vo + 1] - _g[vo]) * fu, l1 = _g[vo + S] + (_g[vo + S + 1] - _g[vo + S]) * fu;
                float te = Alto(x, z), g = Math.Max(te, e.Mar);
                float ox = 0, oz = 0, cl = 0;
                if (vivo && MathF.Abs(px) < media && MathF.Abs(pz) < media)
                {
                    float a = x / C - .5f, c = z / C - .5f;
                    int ia = (int)MathF.Floor(a), ic = (int)MathF.Floor(c);
                    float u = a - ia, v = c - ic;
                    int a0 = Mo(ia), a1 = Mo(ia + 1), c0 = Mo(ic) * F, c1 = Mo(ic + 1) * F;
                    float p0 = (1 - u) * (1 - v), p1 = u * (1 - v), p2 = (1 - u) * v, p3 = u * v;
                    ox = _ox[c0 + a0] * p0 + _ox[c0 + a1] * p1 + _ox[c1 + a0] * p2 + _ox[c1 + a1] * p3;
                    oz = _oz[c0 + a0] * p0 + _oz[c0 + a1] * p1 + _oz[c1 + a0] * p2 + _oz[c1 + a1] * p3;
                    cl = _c[c0 + a0] * p0 + _c[c0 + a1] * p1 + _c[c1 + a0] * p2 + _c[c1 + a1] * p3;
                }
                float mx = (x - ox - e.Sx) * Grande, mz = (z - oz - e.Sz) * Grande, nx = (mx * Wx + mz * Wz) * .52f, nz = (mz * Wx - mx * Wz) * 1.3f;      // jirones: el dibujo va estirado en la dirección en que se arrastra
                float n1 = N(nx * 1.15f, nz * 1.15f), n2 = N(nx * 3.9f + e.Sx * 1.7f + 91 + n1 * Tuerce, nz * 3.9f + e.Sz * 1.3f + 37 - n1 * Tuerce), n3 = N(nx * .33f + 11, nz * .33f + 53);
                n2 += (.5f - n2) * Math.Clamp((d2 - 200f) / 900f, 0, .85f);
                float n = n1 * .46f + n2 * .30f + n3 * .34f;
                if (d2 < 900f)
                    n += (N(nx * 8.7f + e.Sx * 2.3f, nz * 8.7f + 17) - .5f) * .26f * (1 - d2 / 900f);
                float d = MathF.Sqrt(d2), aleja = Math.Clamp((d - 9f) / 34f, 0f, 1f);
                aleja = aleja * aleja * (3 - 2 * aleja);
                if (Nivel > 1)
                    n += (N((x - e.Rx) * .55f, (z - e.Rz) * .55f) - .5f) * .30f * e.Viento;      // rachas: manchas de viento que cruzan y la levantan
                float golpea = Golpea + (1.4f - Golpea) * aleja, umbral = Umbral - .06f * aleja, tope = (Tope + (TopeLejos - Tope) * aleja) * (1 - .22f * e.Noche), luz = 0;
                if (Nivel > 1 && d < 45f)
                {
                    float lx = nx + (e.Lx * Wx + e.Lz * Wz) * 1.6f, lz = nz + (e.Lz * Wx - e.Lx * Wz) * 1.6f;
                    luz = Math.Clamp((n1 * .5f + n2 * .3f - N(lx * 1.15f, lz * 1.15f) * .5f - N(lx * 3.9f + e.Sx * 1.7f + 91 + n1 * Tuerce, lz * 3.9f + e.Sz * 1.3f + 37 - n1 * Tuerce) * .3f) * 2.4f, -.4f, .4f);
                }      // el lado que mira al sol sale claro y el otro en sombra
                float f = d < lim ? 1f : 1f - (d - lim) / (R - lim);
                f = f * f * (3 - 2 * f);
                if (te < e.Mar - .4f)
                    f *= Math.Clamp(1f - (e.Mar - .4f - te) / 5f, 0f, 1f);
                if (d < 22f)
                {
                    float a = x - .5f, c = z - .5f;
                    int ia = (int)MathF.Floor(a), ic = (int)MathF.Floor(c);
                    float u = a - ia, v = c - ic;
                    f *= 1f - ((Te(ia, ic) * (1 - u) + Te(ia + 1, ic) * u) * (1 - v) + (Te(ia, ic + 1) * (1 - u) + Te(ia + 1, ic + 1) * u) * v);
                }
                f *= e.Densidad * (l0 + (l1 - l0) * fv);
                float abre = cl > 0 ? 1 - cl * .45f : 1, hunde = cl > 0 ? cl * Surco : 0, sube = cl < 0 ? -cl : 0;
                // una sola superficie con relieve: sube donde es espesa, se hunde por donde alguien pasó y se acaba bajando hasta el piso
                float m = (n + sube * Alza * .8f - hunde - umbral) * golpea;
                m = m <= 0 ? 0 : m >= 1 ? 1 : m * m * (3 - 2 * m);
                m = (Velo + (1 - Velo) * m) * (1 - (cl > 0 ? Math.Min(1f, cl * 1.5f) : 0) * Surco);
                float h = (Bajo + Relieve * m + Ola * sube) * (1 - (cl > 0 ? Math.Min(1f, cl * 1.15f) : 0) * Hundido);
                int oh = y * T + xk;
                _s[oh] = h;
                float hm = h * e.Altura, cima = b + hm;
                if (f <= .001f || cima <= g)
                {
                    for (int k = 0; k < L; k++) Px[o4 + k * T * 4] = 0;
                    continue;
                }
                // el camino de la mirada dentro de la neblina: a los pies es corto y hacia el horizonte largo, como en la niebla de verdad
                float dh = MathF.Abs(e.Ey - cima), cam = MathF.Sqrt(d2 + dh * dh) / (dh + .12f);
                if (cam > Largo)
                    cam = Largo;
                else if (cam < Cerca)
                    cam = Cerca;
                float junta = tope * (1f - MathF.Exp(-m * f * abre * hm * cam * Espesor)), deja = MathF.Log(1 - junta);      // lo que tapan todas juntas; cada una pone su parte
                float brillo = Sombra + (1 - Sombra) * (.42f + (n - .42f) * 1.7f + sube * .6f - hunde * .3f + luz);
                for (int k = 0; k < L; k++)
                {
                    float ya = b + _h[k] * hm, sobre = ya - g;
                    int o3 = o4 + k * T * 4;
                    if (sobre <= 0)
                    {
                        Px[o3] = 0;
                        continue;
                    }
                    float al = 1 - MathF.Exp(deja * _peso[k]);
                    if (sobre < .05f)
                        al *= sobre / .05f;
                    float dk = MathF.Abs(e.Ey - ya);
                    if (dk < .3f)
                        al *= .15f + dk / .3f * .85f;
                    Px[o3] = (byte)(al * 255f + .5f);
                    byte cc = (byte)(Math.Clamp(brillo + (k - L + 1f) / L * .12f, .3f, 1f) * 255f);
                    Px[o3 - 1] = Px[o3 - 2] = Px[o3 - 3] = cc;     // las partes hondas más oscuras: así parece que tiene cuerpo
                }
            }
        }
        Acuesta(e);
    }

    /// <summary>Pone la malla sobre la superficie. Solo la capa de arriba mira al sol: así una sombra cae una vez y no una por capa.</summary>
    private void Acuesta(Entrada e)
    {
        int S = Q + 1;
        float es = T / (float)Q;
        float bx = -e.Dy * e.Dx, by = 1 - e.Dy * e.Dy, bz = -e.Dy * e.Dz, bl = 1f / MathF.Sqrt(bx * bx + by * by + bz * bz + 1e-6f);
        bx *= bl;
        by *= bl;
        bz *= bl;      // de canto al sol y mirando al cielo: reciben la luz del ambiente y no la sombra
        if (_y == null) _y = new float[Vl];
        for (int j = 0; j < S; j++) for (int i = 0; i < S; i++)
        {
            int o = j * S + i;
            float a = Math.Clamp(i * es - .5f, 0, T - 1.01f), c = Math.Clamp(j * es - .5f, 0, T - 1.01f), t = 0;
            for (int q = -1; q <= 1; q++)
                for (int p = -1; p <= 1; p++)
                {
                    int x = Math.Clamp((int)(a + p * es * .33f + .5f), 0, T - 1), z = Math.Clamp((int)(c + q * es * .33f + .5f), 0, T - 1);
                    t += _s[z * T + x] * (p == 0 ? 2 : 1) * (q == 0 ? 2 : 1);
                }
            _y[o] = t / 16f * e.Altura;
        }
        if (_y2 == null)
            _y2 = new float[Vl];
        for (int v = 0; v < 2; v++)
        {
            for (int j = 0; j < S; j++)
                for (int i = 0; i < S; i++)
                {
                    int o = j * S + i;
                    _y2[o] = (_y[o] * 2 + _y[i > 0 ? o - 1 : o] + _y[i < Q ? o + 1 : o]) * .25f;
                }
            for (int j = 0; j < S; j++)
                for (int i = 0; i < S; i++)
                {
                    int o = j * S + i;
                    _y[o] = (_y2[o] * 2 + _y2[j > 0 ? o - S : o] + _y2[j < Q ? o + S : o]) * .25f;
                }
        }      // sin picos
        for (int j = 0; j < S; j++) for (int i = 0; i < S; i++)
        {
            int o = j * S + i, i0 = Math.Max(0, i - 1), i1 = Math.Min(Q, i + 1), j0 = Math.Max(0, j - 1), j1 = Math.Min(Q, j + 1);
            float x = e.Ex + _w[i], z = e.Ez + _w[j], hx = -(_y[j * S + i1] - _y[j * S + i0]) / (_w[i1] - _w[i0]) * Pliega, hz = -(_y[j1 * S + i] - _y[j0 * S + i]) / (_w[j1] - _w[j0]) * Pliega, il = 1f / MathF.Sqrt(hx * hx + hz * hz + 1);
            for (int k = 0; k < L; k++)
            {
                int v = (k * Vl + o) * 3;
                V[v] = x;
                V[v + 1] = _b[o] + _h[k] * _y[o];
                V[v + 2] = z;
                if (k == L - 1)
                {
                    Nn[v] = hx * il;
                    Nn[v + 1] = il;
                    Nn[v + 2] = hz * il;
                }
                else
                {
                    Nn[v] = bx;
                    Nn[v + 1] = by;
                    Nn[v + 2] = bz;
                }
            }
        }
    }

    private float[] _y, _y2;

    private float Te(int i, int j)
    {
        i %= Nt;
        if (i < 0)
            i += Nt;
        j %= Nt;
        if (j < 0)
            j += Nt;
        return Techo[j * Nt + i];
    }
}
