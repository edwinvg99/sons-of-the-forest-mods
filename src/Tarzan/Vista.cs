// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// La mano sobre el tronco al que se va a saltar, y los avisos.
using Comun;
using TheForest.Utils;
using UnityEngine;
using static Comun.Idioma;
namespace Tarzan;

internal static class Vista
{
    private static string _aviso, _ayuda;
    private static float _hasta, _ayudaHasta, _luz;
    private static Texture2D _mano, _sombra;
    private static Vector2 _en;
    private static GUIStyle _e;

    internal static void Avisar(string s)
    {
        _aviso = s;
        _hasta = Time.unscaledTime + 3;
    }

    internal static void Ayuda()
    {
        if (!Config.Teclas.Value)
        {
            _ayudaHasta = 0;
            return;
        }
        _ayuda = (Comun.Idioma.Chino
        ? $"泰山模式   ·   空格：跳到标记的树   ·   W/S 攀爬   ·   A/D 绕行   ·   {Manual.Tecla(Config.Tecla.Value)}：松手或退出"
        : T($"MODO TARZÁN   ·   Espacio: saltar al árbol marcado   ·   W/S trepar   ·   A/D dar la vuelta   ·   {Manual.Tecla(Config.Tecla.Value)}: soltarse o salir", $"TARZAN MODE   ·   Space: leap to the marked tree   ·   W/S climb   ·   A/D go around   ·   {Manual.Tecla(Config.Tecla.Value)}: let go or leave"));
        _ayudaHasta = Time.unscaledTime + 9;
    }

    /// <summary>La huella de una mano, como pintada en la piedra. De un solo tono: el color lo pone quien la dibuja.</summary>
    private static Texture2D Huella(bool sombra)
    {
        const int n = 128;
        var a = new byte[n * n];
        using (var z = new System.IO.Compression.DeflateStream(new System.IO.MemoryStream(System.Convert.FromBase64String(Mano)), System.IO.Compression.CompressionMode.Decompress)) for (int i = 0; i < a.Length; i++)
            a[i] = (byte)System.Math.Max(0, z.ReadByte());
        if (sombra)
            for (int v = 0; v < 2; v++)
            {
                var b = new byte[a.Length];
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                    {
                        int t = 0;
                        for (int dy = -3; dy <= 3; dy++)
                            for (int dx = -3; dx <= 3; dx++)
                            {
                                int xx = x + dx, yy = y + dy;
                                if (xx >= 0 && yy >= 0 && xx < n && yy < n)
                                    t += a[yy * n + xx];
                            }
                        b[y * n + x] = (byte)(t / 49);
                    }
                a = b;
            }
        var p = new Color32[n * n];
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
                p[(n - 1 - y) * n + x] = new Color32(255, 255, 255, a[y * n + x]);
        var tx = new Texture2D(n, n, TextureFormat.RGBA32, true) { hideFlags = HideFlags.HideAndDontSave, filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp };
        tx.SetPixels32(p);
        tx.Apply(true, true);
        return tx;
    }

    private const string Mano = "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";

    internal static void Dibujar()
    {
        if (Event.current.type != EventType.Repaint
            || LocalPlayer.MainCam == null
            || Mono.Foto
            || !Comun.EnPantalla.Si)
            return;
        float t = Time.unscaledTime;
        bool letra = t < _hasta || t < _ayudaHasta && Mono.E != Estado.Fuera && Config.Teclas.Value;
        bool marca = Config.Mira.Value && Mono.Meta != null && Mono.E is Estado.Suelo or Estado.Tronco;
        if (!marca)
            _luz = 0;
        if (!letra && !marca)
            return;
        if (_mano == null)
        {
            _mano = Huella(false);
            _sombra = Huella(true);
        }
        _e ??= new GUIStyle(GUI.skin.label) { fontSize = 17, alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
        float w = Screen.width, h = Screen.height, k = h / 1080f;
        var m = GUI.matrix;
        if (marca && Mono.Meta != null)
        {
            var c = Mono.Meta.Centro(Mono.HMeta + 1.4f, out _);
            var q = LocalPlayer.MainCam.WorldToScreenPoint(c);
            if (q.z > 0)
            {
                _luz = Mathf.MoveTowards(_luz, 1, Time.unscaledDeltaTime * 7);
                var p = new Vector2(q.x * w / LocalPlayer.MainCam.pixelWidth, h - q.y * h / LocalPlayer.MainCam.pixelHeight);
                _en = _luz < .2f || (p - _en).magnitude > 260 * k
                ? p
                : Vector2.Lerp(_en, p, 1 - Mathf.Exp(-26 * Time.unscaledDeltaTime));
                float d = (c - LocalPlayer.MainCamTr.position).magnitude, r = Mathf.Clamp(210f / d, 17, 38) * k * (1.35f - .35f * _luz), s_ = r * 1.12f;
                var o = new Rect(_en.x - r, _en.y - r, r * 2, r * 2);
                GUI.color = new Color(0, 0, 0, .75f * _luz);
                GUI.DrawTexture(new Rect(_en.x - s_, _en.y - s_ + 2 * k, s_ * 2, s_ * 2), _sombra);
                GUI.color = new Color(.94f, .92f, .87f, .92f * _luz);
                GUI.DrawTexture(o, _mano);
            }
        }
        if (letra)
        {
            _e.fontSize = Mathf.RoundToInt(18 * k);
            string s = t < _hasta ? _aviso : _ayuda;
            float an = _e.CalcSize(new GUIContent(s)).x + 44 * k;
            var r = new Rect((w - an) / 2, h * .80f, an, 40 * k);
            GUI.color = new Color(.05f, .06f, .11f, .82f);
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = new Color(.46f, .52f, 1f);
            GUI.DrawTexture(new Rect(r.x, r.y, r.width, 2 * k), Texture2D.whiteTexture);
            Di(r, s, new Color(.90f, .92f, 1f));
        }
        GUI.color = Color.white;
        GUI.matrix = m;
    }

    private static void Di(Rect r, string s, Color c)
    {
        GUI.color = new Color(0, 0, 0, .8f * c.a);
        GUI.Label(new Rect(r.x + 1, r.y + 1, r.width, r.height), s, _e);
        GUI.color = c;
        GUI.Label(r, s, _e);
    }
}
