// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// Las piezas de toda ventana donde se fabrica algo. Siempre el mismo orden: 1 echar (azul), 2 se hace (morado), 3 a la mochila (verde); lo que falta, en rosado.
using System; using System.Collections.Generic; using UnityEngine; using static Comun.Lienzo;
namespace Comun;
internal static class Flujo
{
    internal static readonly Color Pone = new(.36f, .68f, 1f), Hace = new(.76f, .57f, 1f), Tuyo = new(.40f, .90f, .62f), Falta = new(1f, .47f, .60f), Gris = new(.115f, .130f, .200f), Hueco = new(.055f, .064f, .108f);
    internal static GUIStyle Frase_, Medio, MedioC, Chico, ChicoC, Cifra, CifraC, Cuenta, Enorme;
    internal static void Estilos_()
    {
        Estilos(); if (Frase_ != null) return; GUIStyle E(int s, TextAnchor a, bool n, bool w = false) => new(GUI.skin.label) { fontSize = s, alignment = a, fontStyle = n ? FontStyle.Bold : FontStyle.Normal, wordWrap = w, padding = new RectOffset(0, 0, 0, 0), margin = new RectOffset(0, 0, 0, 0) };
        Medio = E(15, TextAnchor.MiddleLeft, true, true); MedioC = E(17, TextAnchor.MiddleCenter, true, true); Chico = E(13, TextAnchor.MiddleLeft, false, true); ChicoC = E(13, TextAnchor.MiddleCenter, false, true); Cifra = E(20, TextAnchor.MiddleLeft, true); CifraC = E(20, TextAnchor.MiddleCenter, true); Cuenta = E(18, TextAnchor.LowerRight, true); Enorme = E(34, TextAnchor.MiddleCenter, true); Frase_ = E(25, TextAnchor.MiddleLeft, true);
    }
    /// <summary>La frase que dice, en grande, qué está pasando; debajo, qué hacer.</summary>
    internal static void Titular(Rect r, string s, string sub, Color c) { Redonda(r, new Color(c.r * .16f + .03f, c.g * .16f + .03f, c.b * .16f + .05f), true); Redonda(new Rect(r.x + 10, r.y + 10, 6, r.height - 20), c); bool dos = !string.IsNullOrEmpty(sub); Di(new Rect(r.x + 30, r.y + (dos ? 6 : 0), r.width - 44, dos ? 34 : r.height), s, Frase_, c); if (dos) Di(new Rect(r.x + 30, r.y + 40, r.width - 44, 22), sub, Texto, Claro); }
    /// <summary>Una columna con su número: devuelve lo que queda para llenar.</summary>
    internal static Rect Columna(Rect r, int n, string titulo, Color c) { Redonda(r, Tarjeta, true); Redonda(new Rect(r.x + 12, r.y + 12, 28, 28), c, true); Di(new Rect(r.x + 12, r.y + 12, 28, 28), n.ToString(), Centro, new Color(.04f, .05f, .10f)); Di(new Rect(r.x + 50, r.y + 12, r.width - 58, 28), titulo, Nombre, c); return new Rect(r.x + 12, r.y + 50, r.width - 24, r.height - 62); }
    private static Texture2D _fl; private static Texture2D Dibujo()
    {
        if (_fl != null) return _fl; const int an = 160, al = 88; var p = new Color32[an * al]; for (int y = 0; y < al; y++) for (int x = 0; x < an; x++) { int k = 0; for (int i = 0; i < 9; i++) { float a = x + (i % 3 + .5f) / 3, b = Math.Abs(y + (i / 3 + .5f) / 3 - al / 2f); if (a > 2 && a < 96 && b < 17 || a >= 92 && b < (158 - a) * 42f / 66f) k++; } p[y * an + x] = new Color32(255, 255, 255, (byte)(k * 255 / 9)); }
        _fl = new Texture2D(an, al, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear }; _fl.SetPixels32(p); _fl.Apply(false, true); return _fl;
    }
    // recorta con un grupo: DrawTextureWithTexCoords falla a veces en este juego («Object was garbage collected») y dejaba la ventana a medias
    private static void Trozo(Rect r, Texture t, float a, float b) { if (a <= 0 && b >= 1) { GUI.DrawTexture(r, t); return; } var c = GUI.color; GUI.BeginGroup(new Rect(r.x + r.width * a, r.y, r.width * (b - a), r.height)); GUI.color = c; GUI.DrawTexture(new Rect(-r.width * a, 0, r.width, r.height), t); GUI.EndGroup(); }
    /// <summary>Una flecha que se va llenando. «anda» le pasa un brillo por encima: algo se está moviendo.</summary>
    internal static void Flecha(Rect r, float v, Color c, bool anda)
    {
        var t = Dibujo(); v = Mathf.Clamp01(v); GUI.color = new Color(1, 1, 1, .11f); GUI.DrawTexture(r, t); if (v > 0) { GUI.color = c; Trozo(r, t, 0, v); }
        if (anda) { float a = Time.unscaledTime * .8f % 1f * 1.1f - .1f, b = Mathf.Min(a + .16f, 1); a = Mathf.Max(a, 0); if (b > a) { GUI.color = new Color(1, 1, 1, .38f); Trozo(r, t, a, b); } } GUI.color = Color.white;
    }
    /// <summary>El cuadro de un objeto, con su cantidad en la esquina.</summary>
    internal static void Cuadro(Rect r, Texture t, string n, Color borde, Color tinte) { bool g = r.width > 60; Redonda(r, borde, g); Redonda(new Rect(r.x + 2, r.y + 2, r.width - 4, r.height - 4), Hueco, g); float m = r.width * .10f; Icono(new Rect(r.x + m, r.y + m, r.width - 2 * m, r.height - 2 * m), t, tinte); if (!string.IsNullOrEmpty(n)) DiS(new Rect(r.x, r.y, r.width - 7, r.height - 4), n, Cuenta, Color.white); }
    /// <summary>El botón que importa, del color de su paso.</summary>
    internal static bool Grande(Rect r, string s, Color c, bool puede)
    {
        var e = Event.current; bool enc = puede && r.Contains(e.mousePosition); float b = enc ? .86f : .66f + .05f * Mathf.Sin(Time.unscaledTime * 3.4f); Redonda(r, puede ? new Color(c.r * b, c.g * b, c.b * b) : Gris, true); Di(r, s, MedioC, puede ? new Color(.03f, .04f, .09f) : new Color(.46f, .50f, .62f)); if (!enc || e.type != EventType.MouseDown || e.button != 0) return false; e.Use(); return true;
    }
    /// <summary>Un material: cuánto hay de cuánto pide, cuánto llevas y sus botones. Devuelve 1 si tocan echar y 2 si tocan devolver.</summary>
    internal static int Material(Rect r, Texture t, string nombre, int hay, int pide, int llevo, string mochila, string echar, bool puede, string devolver)
    {
        bool ok = hay >= pide; var c = ok ? Tuyo : Falta; Redonda(r, Gris); float l = Mathf.Min(r.height - 12, 58); Cuadro(new Rect(r.x + 8, r.y + (r.height - l) / 2, l, l), t, null, ok ? Tuyo : hay + llevo >= pide ? Pone : Falta, Color.white); float x = r.x + l + 18, w = r.xMax - x - 104, y = r.y + (r.height - 58) / 2;
        Di(new Rect(x, y - 2, w + 6, 20), nombre, nombre.Length > 19 ? Chico : Medio, Color.white); Di(new Rect(x, y + 17, w, 24), $"{hay} / {pide}", Cifra, c); Di(new Rect(x, y + 40, w + 6, 18), mochila, Menor, ok || llevo > 0 ? Tenue : Falta); int k = 0;
        if (Boton(new Rect(r.xMax - 96, y + (devolver == null ? 11 : 0), 88, devolver == null ? 36 : 30), echar, puede)) k = 1; if (devolver != null && Boton(new Rect(r.xMax - 96, y + 34, 88, 24), devolver, true)) k = 2; return k;
    }
    /// <summary>Una fila con dibujo, dos líneas y hasta dos botones. Devuelve cuál tocaron.</summary>
    internal static int Fila(Rect r, Texture t, Color tinte, string nombre, string abajo, Color ca, string b1, bool p1, string b2, bool p2, float an = 84)
    {
        Redonda(r, Gris); float l = r.height - 10, bw = b2 == null ? an : an * 2 + 6; Cuadro(new Rect(r.x + 6, r.y + 5, l, l), t, null, p1 || p2 ? Pone : Gris, tinte); float x = r.x + l + 16, w = r.xMax - x - bw - 12; Di(new Rect(x, r.y + 5, w, r.height / 2 - 3), nombre, nombre.Length > w / 8.4f ? Chico : Medio, Color.white); Di(new Rect(x, r.y + r.height / 2 + 2, w, r.height / 2 - 6), abajo, Menor, ca); int k = 0;
        float bh = Mathf.Min(34, r.height - 14), by = r.y + (r.height - bh) / 2; if (Boton(new Rect(r.xMax - bw - 6, by, an, bh), b1, p1)) k = 1; if (b2 != null && Boton(new Rect(r.xMax - an - 6, by, an, bh), b2, p2)) k = 2; return k;
    }
    /// <summary>La lista de lo que se puede hacer, en dos columnas. Devuelve lo que tocaron, o -1.</summary>
    internal static int Escoger(Rect z, string titulo, List<(Texture T, string N, bool Alcanza, bool Anda)> l, int es, ref int pag, string leyenda, float baja = 0)
    {
        Redonda(z, Tarjeta, true); Di(new Rect(z.x + 14, z.y + 12, z.width - 100, 28), titulo, Nombre, Color.white); float w = (z.width - 30) / 2, h = 54; int fil = Math.Max(1, (int)((z.height - 82 - baja) / (h + 6))), por = fil * 2, r = -1; Paginas(z, l.Count, por, ref pag); var e = Event.current;
        for (int i = pag * por; i < l.Count && i < (pag + 1) * por; i++)
        {
            int k = i - pag * por; var c = new Rect(z.x + 12 + k % 2 * (w + 6), z.y + 50 + baja + k / 2 * (h + 6), w, h); bool enc = c.Contains(e.mousePosition); if (i == es) Brillo(c); else Redonda(c, enc ? new Color(.190f, .218f, .350f) : Gris); Icono(new Rect(c.x + 5, c.y + 8, 38, 38), l[i].T, l[i].Alcanza || i == es ? Color.white : new Color(1, 1, 1, .5f)); Di(new Rect(c.x + 48, c.y + 2, w - 60, h - 4), l[i].N, Chico, i == es || l[i].Alcanza ? Color.white : Tenue);
            if (l[i].Anda || l[i].Alcanza) Caja(new Rect(c.xMax - 9, c.y + 10, 4, h - 20), l[i].Anda ? Hace : Tuyo); if (enc && e.type == EventType.MouseDown && e.button == 0) { e.Use(); r = i; }
        }
        Caja(new Rect(z.x + 16, z.yMax - 22, 4, 12), Tuyo); Di(new Rect(z.x + 26, z.yMax - 28, z.width - 40, 24), leyenda, Menor, Tenue); return r;
    }
    internal static void Paginas(Rect z, int hay, int por, ref int pag) { int n = Math.Max(1, (hay + por - 1) / por); pag = Mathf.Clamp(pag, 0, n - 1); if (n < 2) return; if (Boton(new Rect(z.xMax - 98, z.y + 14, 26, 24), "<", pag > 0)) pag--; Di(new Rect(z.xMax - 70, z.y + 14, 30, 24), $"{pag + 1}/{n}", MenorC, Claro); if (Boton(new Rect(z.xMax - 38, z.y + 14, 26, 24), ">", pag < n - 1)) pag++; var e = Event.current; if (e.type == EventType.ScrollWheel && z.Contains(e.mousePosition)) { pag = Mathf.Clamp(pag + (e.delta.y > 0 ? 1 : -1), 0, n - 1); e.Use(); } }
    /// <summary>La mochila del último paso, con cuánto llevas.</summary>
    internal static void Mochila(Rect r, string abajo, bool viva) { float l = Mathf.Min(r.width, r.height - 22); Icono(new Rect(r.x + (r.width - l) / 2, r.y, l, l), Iconos.De("ExtraMat"), viva ? Tuyo : new Color(Tuyo.r, Tuyo.g, Tuyo.b, .30f)); Di(new Rect(r.x - 34, r.y + l + 2, r.width + 68, 20), abajo, ChicoC, Tenue); }

    // ---------- lo que vuela de un lado al otro ----------
    private static readonly List<(Texture T, Vector2 De, Vector2 A, float En)> _v = new();
    internal static void Vuela(Texture t, Rect de, Rect a) { if (t == null) return; if (_v.Count > 12) _v.RemoveAt(0); _v.Add((t, de.center, a.center, Time.unscaledTime)); }
    internal static void Vuelos() { float t = Time.unscaledTime; for (int i = _v.Count - 1; i >= 0; i--) { var v = _v[i]; float k = (t - v.En) / .5f; if (k is < 0 or >= 1) { _v.RemoveAt(i); continue; } float s = Mathf.SmoothStep(0, 1, k), l = Mathf.Lerp(62, 34, s); var p = Vector2.Lerp(v.De, v.A, s); p.y -= Mathf.Sin(s * Mathf.PI) * 46; Icono(new Rect(p.x - l / 2, p.y - l / 2, l, l), v.T, new Color(1, 1, 1, k > .8f ? (1 - k) * 5 : 1)); } }
    /// <summary>El avance que se ve: sigue al de verdad sin dar saltos.</summary>
    internal static float Sigue(float ve, float de, float seg, bool anda) => !anda || de < ve - .3f || de > ve + .3f ? de : Mathf.Min(1, Mathf.Max(ve + Time.unscaledDeltaTime / Mathf.Max(.5f, seg), de));
}
