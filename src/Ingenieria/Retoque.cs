// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// Las cuentas del icono a color, sin nada del juego para poder probarlas por fuera: luz, claridad y tamaño.
using System;
namespace Ingenieria;

internal static class Retoque
{
    /// <summary>c: colores de lado × lado (RGBA). h: profundidad de 0 a 1, más grande es más cerca. hondo: cuántos puntos de ancho caben en toda la profundidad.</summary>
    internal static byte[] Hacer(byte[] c, float[] h, int lado, float hondo, int x0, int x1, int y0, int y1, int fin)
    {
        int n = lado * lado;
        var luz = new float[n];
        double suma = 0;
        int van = 0;
        bool Hay(int x, int y) => x >= 0 && y >= 0 && x < lado && y < lado && c[(y * lado + x) * 4 + 3] > 40;
        float Baja(int x, int y, int dx, int dy)
        {
            float a = h[y * lado + x], s = 0;
            int k = 0;
            if (Hay(x + dx, y + dy))
            {
                float v = (h[(y + dy) * lado + x + dx] - a) * hondo;
                if (Math.Abs(v) < 6)
                {
                    s += v;
                    k++;
                }
            }
            if (Hay(x - dx, y - dy))
            {
                float v = (a - h[(y - dy) * lado + x - dx]) * hondo;
                if (Math.Abs(v) < 6)
                {
                    s += v;
                    k++;
                }
            }
            return k == 0 ? 0 : s / k;
        }
        for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++)
        {
            int i = y * lado + x;
            if (c[i * 4 + 3] <= 40)
                continue;
            float gx = -Baja(x, y, 1, 0), gy = -Baja(x, y, 0, 1), l = 1 / MathF.Sqrt(gx * gx + gy * gy + 1);
            float d = Math.Max(0, (gx * -.42f + gy * .62f + .66f) * l), b = MathF.Pow(Math.Max(0, (gx * -.30f + gy * .44f + .85f) * l), 22) * .20f;
            luz[i] = .46f + .66f * d;
            luz[i] += b;
            suma += (c[i * 4] * .3f + c[i * 4 + 1] * .59f + c[i * 4 + 2] * .11f) / 255f * luz[i];
            van++;
        }
        float media = van == 0 ? .5f : (float)(suma / van), sube = Math.Clamp(.50f / Math.Max(.02f, media), .85f, 2.6f), pie = media < .12f ? .10f : media < .2f ? .05f : 0;     // lo muy oscuro se aclara para que se vea en el fondo de la ventana
        float an = x1 - x0 + 1, al = y1 - y0 + 1, m = Math.Max(an, al) * 1.06f, cx = (x0 + x1 + 1) / 2f, cy = (y0 + y1 + 1) / 2f, paso = m / fin;
        var s = new byte[fin * fin * 4];
        int sub = Math.Clamp((int)MathF.Ceiling(paso * 1.5f), 2, 5);
        for (int y = 0; y < fin; y++) for (int x = 0; x < fin; x++)
        {
            float r = 0, g = 0, b = 0, a = 0;
            for (int j = 0; j < sub; j++)
                for (int k = 0; k < sub; k++)
                {
                    int px = (int)MathF.Floor(cx - m / 2 + (x + (k + .5f) / sub) * paso), py = (int)MathF.Floor(cy - m / 2 + (y + (j + .5f) / sub) * paso);
                    if (!Hay(px, py))
                        continue;
                    int i = py * lado + px;
                    float q = c[i * 4 + 3] / 255f, u = luz[i] * sube;
                    r += (c[i * 4] / 255f * u + pie) * q;
                    g += (c[i * 4 + 1] / 255f * u + pie) * q;
                    b += (c[i * 4 + 2] / 255f * u + pie) * q;
                    a += q;
                }
            if (a <= 0)
                continue;
            int o = (y * fin + x) * 4;
            byte B(float v) => (byte)Math.Clamp(v * 255 + .5f, 0, 255);
            s[o] = B(r / a);
            s[o + 1] = B(g / a);
            s[o + 2] = B(b / a);
            s[o + 3] = B(a / (sub * sub));
        }
        return s;
    }
}
