// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// Lo que ve una cámara: hacia dónde apunta, su zoom, su vista (normal, nocturna o infrarroja) y los letreros de lo que enfoca. La computadora y el teléfono dibujan lo mismo.
// Hay una sola cámara de verdad y se muda a la que alguien esté mirando: si nadie mira, no cuesta nada.
using System;
using System.Collections.Generic;
using System.Linq;
using Comun;
using Il2CppInterop.Runtime;
using RedLoader;
using TheForest.Utils;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using static Comun.Idioma;
using static Comun.Lienzo;
namespace Ingenieria;

internal static class Camaras
{
    internal const int An = 640, Al = 360, Capa = 31;
    internal const float Lejos = 250, Calor = 45;
    private static GameObject _g, _vol;
    private static Camera _c;
    private static HDAdditionalCameraData _hd;
    internal static RenderTexture Imagen;
    private static RenderTexture _cal, _halo;
    private static Aparato _de;
    private static float _prox, _pedida;
    private static int _van, _elige;

    internal static void Olvidar()
    {
        Capas(false);
        foreach (var o in new[] { _g, _vol })
            if (o != null)
                UnityEngine.Object.Destroy(o);
        foreach (var r in new[] { Imagen, _cal, _halo })
            if (r != null)
            {
                r.Release();
                UnityEngine.Object.Destroy(r);
            }
        if (_perfil != null)
            UnityEngine.Object.Destroy(_perfil);
        _g = _vol = null;
        _c = null;
        _hd = null;
        Imagen = _cal = _halo = null;
        _perfil = null;
        _aj = null;
        _de = null;
        _calor.Clear();
        _ve.Clear();
    }

    // ---------- cómo está puesta: cabe en los 16 bits de «Elige», así se guarda y les llega a todos sin nada nuevo ----------
    // bit 0: quieta; 1-5: hacia el lado, de a 15 grados; 6-8: arriba o abajo; 9-10: zoom; 11-12: vista
    private static readonly float[] _alto = { 14, 26, 38, 50, 2, -10 };
    private static readonly int[] _orden = { 5, 4, 0, 1, 2, 3 };
    private static readonly float[] _fov = { 78, 44, 23, 12 };
    internal static bool Quieta(Aparato a) =>
        (a.Elige & 1) != 0;

    private static int Lado(Aparato a)
    {
        int k = a.Elige >> 1 & 31;
        return k > 12 ? k - 24 : k;
    }

    private static int Cabeceo(Aparato a) =>
    Math.Min(a.Elige >> 6 & 7, 5);
    internal static int Zoom(Aparato a) =>
    a.Elige >> 9 & 3;
    internal static int Vista(Aparato a) =>
    Motor.Vista(a);

    private static void Poner(Aparato a, bool quieta, int lado, int cab, int zoom, int vista)
    {
        if (a.Tipo == Tipo.Camara)
            lado = (lado % 24 + 24) % 24;
        else
            lado = (Mathf.Clamp(lado, -5, 5) + 24) % 24;
        ushort v = (ushort)((quieta ? 1 : 0) | lado << 1 | cab << 6 | Mathf.Clamp(zoom, 0, 3) << 9 | vista << 11);
        if (v == a.Elige)
            return;
        Inge.Pedir(Pide.Elige, a, w => w.Write(v), null);
        a.Elige = v;
        _prox = 0;
        Ruidos.Golpe("clic", .6f);
    }

    internal static void Gira(Aparato a, int x, int y) =>
        Poner(a, Quieta(a), Lado(a) + x, _orden[Mathf.Clamp(Array.IndexOf(_orden, Cabeceo(a)) + y, 0, 5)], Zoom(a), Vista(a));
    internal static void Acerca(Aparato a, int d) =>
        Poner(a, Quieta(a), Lado(a), Cabeceo(a), Zoom(a) + d, Vista(a));
    internal static void Cambia(Aparato a, int v) =>
    Poner(a, Quieta(a), Lado(a), Cabeceo(a), Zoom(a), v);
    internal static void Ronda(Aparato a) =>
    Poner(a, !Quieta(a), Lado(a), Cabeceo(a), Zoom(a), Vista(a));
    internal static string DeVista(int v) =>
        v switch { 1 => T("Nocturna", "Night", "夜视"), 2 => T("Infrarroja", "Infrared", "红外"), _ => T("Normal", "Normal", "普通") };
    internal static string DeZoom(Aparato a) =>
    "x" + (1 << Zoom(a));
    /// <summary>El color de la cámara dice con qué vista está: gris, verde o roja.</summary>
    internal static readonly Color[] Tonos = { new(1, 1, 1), new(.30f, 1f, .42f), new(1f, .24f, .20f) };
    /// <summary>El eje de la cabeza y dónde queda el lente, vistos desde la pieza.</summary>
    internal static (Vector3 Eje, Vector3 Lente) Partes(Tipo t) =>
        t switch { Tipo.CamaraMini => (new Vector3(0, .028f, .1524f) * .8f, new Vector3(0, .086f, .27f) * .8f), Tipo.CamaraPared => (new Vector3(0, .06f, .2675f), new Vector3(0, .128f, .30f)), _ => (new Vector3(0, 2.46f + .066f, .04f + .294f), new Vector3(0, .141f, .33f)) };
    internal static Quaternion Cabeza(Aparato a, float t) =>
        Quaternion.Euler(_alto[Cabeceo(a)], Lado(a) * 15 + (Quieta(a) || !a.Anda ? 0 : Mathf.Sin(t * .35f + a.Num) * 32f / (1 << Zoom(a))), 0);

    private static (Vector3, Quaternion) Mirada(Aparato a, float t)
    {
        var (eje, le) = Partes(a.Tipo);
        var y = Quaternion.Euler(0, a.Giro, 0);
        var h = Cabeza(a, t);
        return (new Vector3(a.X, a.Y, a.Z) + y * (eje + h * le), y * h);
    }

    // ---------- la cámara de verdad ----------
    internal static void Ver(Aparato a)
    {
        if (_de != a)
        {
            _van = 0;
            _prox = 0;
            _ve.Clear();
            _proxVe = 0;
        }
        _de = a;
        _pedida = Time.unscaledTime;
    }

    internal static void Paso(float t)
    {
        if (_de == null) return;
        if (t - _pedida > .6f)
        {
            Olvidar();
            return;
        }
        if (_c == null)
        {
            // sin los datos de HDRP de la cámara del jugador, la imagen sale negra
            var mia = LocalPlayer.MainCam;
            if (mia == null)
                return;
            Imagen = new RenderTexture(An, Al, 24, RenderTextureFormat.ARGB32) { name = "IngenieriaCamara" };
            _g = new GameObject("IngenieriaCamara");
            _c = _g.AddComponent<Camera>();
            _c.CopyFrom(mia);
            _c.targetTexture = Imagen;
            _c.nearClipPlane = .06f;
            _c.farClipPlane = 260;
            _c.enabled = false;
            if (mia.GetComponent<HDAdditionalCameraData>() is { } suya)
            {
                _hd = _g.AddComponent<HDAdditionalCameraData>();
                suya.CopyTo(_hd);
                _hd.antialiasing = HDAdditionalCameraData.AntialiasingMode.None;
                _hd.allowDynamicResolution = false;
                _hd.allowDeepLearningSuperSampling = false;
                _hd.volumeLayerMask = suya.volumeLayerMask | 1 << Capa;
                Capas(true);
            }
        }
        bool turno = t > _prox;
        if (turno)
        {
            _prox = t + .14f;
            _van++;
            var (p, g) = Mirada(_de, Time.time);
            _g.transform.SetPositionAndRotation(p, g);
            _c.fieldOfView = _fov[Zoom(_de)];
            Luz();
            Calienta(t, p);
        }
        if (_c.enabled != turno)
            _c.enabled = turno;
    }

    // El jugador mira todas las capas: mientras haya una cámara prendida, la suya no tiene en cuenta esta.
    private static int _antes;
    private static bool _sin;

    private static void Capas(bool quita)
    {
        if (quita == _sin)
            return;
        _sin = quita;
        try
        {
            if (LocalPlayer.MainCam?.GetComponent<HDAdditionalCameraData>() is not { } h)
                return;
            if (quita)
            {
                _antes = h.volumeLayerMask;
                h.volumeLayerMask = _antes & ~(1 << Capa);
            }
            else
                h.volumeLayerMask = _antes;
        }
        catch { }
    }

    // La vista nocturna aclara la imagen y la infrarroja la apaga: un ajuste de imagen que solo tiene en cuenta esta cámara, por su capa.
    private static VolumeProfile _perfil;
    private static ColorAdjustments _aj;
    private static int _puesta = -1;

    private static void Luz()
    {
        int v = Vista(_de);
        bool oscuro = Planta.Oscuro;
        int f = v * 2 + (oscuro ? 1 : 0);
        if (v == 0 && _vol == null)
            return;
        if (_vol == null)
        {
            _puesta = -1;
            _vol = new GameObject("IngenieriaVista") { layer = Capa };
            _perfil = ScriptableObject.CreateInstance<VolumeProfile>();
            _aj = _perfil.Add(Il2CppType.Of<ColorAdjustments>(), true).Cast<ColorAdjustments>();
            var o = _vol.AddComponent<Volume>();
            o.isGlobal = true;
            o.priority = 9000;
            o.sharedProfile = _perfil;
        }
        if (f == _puesta)
            return;
        _puesta = f;
        _vol.SetActive(v > 0);
        if (v == 0)
            return;
        _aj.saturation.value = -100;
        _aj.contrast.value = v == 1 ? 12 : 25;
        _aj.postExposure.value = v == 1 ? oscuro ? Claro_ : .3f : oscuro ? Claro_ - .6f : -.1f;
    }

    internal static float Claro_ = 3.2f;
    // ---------- el calor: los cuerpos se dibujan encima de todo, aunque haya una pared por delante ----------
    private static Material _solido;
    private static readonly List<(Renderer R, Color C)> _calor = new();
    private static float _proxCal;
    private static CommandBuffer _cb;
    private static readonly Color Frio = new(.62f, .66f, 1f), Hostil = new(1f, .20f, .14f);

    private static void Calienta(float t, Vector3 p)
    {
        if (Vista(_de) != 2)
        {
            _calor.Clear();
            return;
        }
        if (t > _proxCal)
        {
            _proxCal = t + .6f;
            Cuerpos(p);
        }
        if (_cal == null)
        {
            _cal = new RenderTexture(An, Al, 0, RenderTextureFormat.ARGB32) { name = "IngenieriaCalor" };
            _halo = new RenderTexture(80, 45, 0, RenderTextureFormat.ARGB32) { name = "IngenieriaHalo" };
        }
        if (_solido == null)
        {
            _solido = new Material(Shader.Find("Hidden/Internal-Colored")) { hideFlags = Modelos.Queda };
            _solido.SetInt("_SrcBlend", 1);
            _solido.SetInt("_DstBlend", 0);
            _solido.SetInt("_Cull", 0);
            _solido.SetInt("_ZWrite", 0);
            _solido.SetInt("_ZTest", 8);
        }
        _cb ??= new CommandBuffer { name = "IngenieriaCalor" };
        _cb.Clear();
        _cb.SetRenderTarget(_cal);
        _cb.ClearRenderTarget(false, true, new Color(1, .20f, .14f, 0));
        _cb.SetViewProjectionMatrices(_c.worldToCameraMatrix, _c.projectionMatrix);
        foreach (var (r, c) in _calor) if (r != null && r.enabled && r.gameObject.activeInHierarchy)
        {
            int n = r.sharedMaterials.Length;
            for (int i = 0; i < n; i++)
                _cb.DrawRenderer(r, Tinta(c), i, 0);
        }
        Graphics.ExecuteCommandBuffer(_cb);
        Graphics.Blit(_cal, _halo);
    }

    private static readonly Dictionary<Color, Material> _tintas = new();

    private static Material Tinta(Color c)
    {
        if (_tintas.TryGetValue(c, out var m) && m != null)
            return m;
        m = new Material(_solido) { hideFlags = Modelos.Queda };
        m.SetColor("_Color", c);
        return _tintas[c] = m;
    }

    private static void Cuerpos(Vector3 p)
    {
        _calor.Clear();
        void De(Transform o, Color c)
        {
            foreach (var r in o.GetComponentsInChildren<SkinnedMeshRenderer>(false))
            {
                var n = r.name;
                int i = n.IndexOf("LOD", StringComparison.OrdinalIgnoreCase);
                if (i >= 0
                && n[(i + 3)..].Any(char.IsDigit)
                && !n[(i + 3)..].StartsWith("0")
                && !n[(i + 3)..].StartsWith("_0"))
                    continue;
                _calor.Add((r, c));
            }
        }
        try
        {
            var l = Sons.Ai.Vail.VailActorManager.GetActiveActors();
            if (l != null)
                for (int i = 0; i < l.Count && _calor.Count < 60; i++)
                {
                    var a = l[i];
                    if (a != null && !a.IsDead() && (a.Position() - p).sqrMagnitude < Calor * Calor)
                        De(a.transform, Planta.EsEnemigo((int)a.TypeId) ? Hostil : Frio);
                }
        }
        catch { }
        try
        {
            var l = BoltNetwork.isRunning ? PlayerTracker.Instance?.AllPlayerEntities : null;
            if (l != null)
                for (int i = 0; i < l.Count; i++)
                {
                    var e = l[i];
                    if (e != null && e.isAttached && !e.isOwner && (e.transform.position - p).sqrMagnitude < Calor * Calor)
                        De(e.transform, Frio);
                }
        }
        catch { }
    }

    // ---------- qué se ve en ella ----------
    private struct Cosa
    {
        internal Vector3 P;
        internal string N, D;
        internal Color C;
        internal Texture F;
        internal Color? T;
    }

    private static readonly List<Cosa> _ve = new();
    private static float _proxVe;

    private static void Mira(float t)
    {
        if (t < _proxVe || _c == null || _van < 2)
            return;
        _proxVe = t + .45f;
        _ve.Clear();
        var o = _c.transform.position;
        float r = Zoom(_de) == 0 ? 22 : Zoom(_de) == 1 ? 38 : 60;
        bool Libre(Vector3 p)
        {
            var d = p - o;
            float l = d.magnitude;
            return l < 1.2f
            || !Physics.Raycast(o + d / l * .35f, d / l, out var h, l - .35f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
            || h.distance > l - 1.5f;
        }
        bool Cabe(Vector3 p)
        {
            var v = _c.WorldToViewportPoint(p);
            return v.z > .4f && v.x > .02f && v.x < .98f && v.y > .02f && v.y < .98f;
        }
        var l = new List<(float D, Cosa C)>();
        foreach (var (p, n, d, c, f, ti) in Visor.Cerca(o, r))
        {
            if (!Cabe(p))
                continue;
            var v = _c.WorldToViewportPoint(p);
            l.Add((new Vector2(v.x - .5f, v.y - .5f).sqrMagnitude + v.z * .001f, new Cosa { P = p, N = n, D = d, C = c, F = f, T = ti }));
        }
        l.Sort((a, b) => a.D.CompareTo(b.D));
        foreach (var (_, c) in l)
        {
            if (_ve.Count >= 7)
                break;
            if (Libre(c.P))
                _ve.Add(c);
        }
        try
        {
            var q = Sons.Ai.Vail.VailActorManager.GetActiveActors();
            if (q != null)
                for (int i = 0; i < q.Count; i++)
                {
                    var a = q[i];
                    if (a == null || a.IsDead() || !Planta.EsEnemigo((int)a.TypeId))
                        continue;
                    var p = a.Position() + Vector3.up * 1.9f;
                    float m = (p - o).magnitude;
                    if (m > 60 || !Cabe(p) || !(Vista(_de) == 2 && m < Calor) && !Libre(p - Vector3.up * .7f))
                        continue;
                    _ve.Insert(0, new Cosa { P = p, N = T("Enemigo", "Enemy", "敌人"), D = $"{m:F0} m", C = Lienzo.Rojo });
                }
        }
        catch { }
    }

    private static GUIStyle _le, _lc, _ld;
    private static readonly List<Rect> _ya = new();

    /// <summary>La imagen con todo lo suyo. «k» es el tamaño de la letra: 1 en la computadora, más en el teléfono.</summary>
    internal static bool Pinta(Rect r, Aparato c, string nombre, float k)
    {
        Caja(r, Color.black);
        _le ??= new GUIStyle(Texto) { fontStyle = FontStyle.Bold };
        _lc ??= new GUIStyle(Centro);
        _ld ??= new GUIStyle(Derecha);
        _le.fontSize = _ld.fontSize = Mathf.RoundToInt(14 * k);
        _lc.fontSize = Mathf.RoundToInt(14 * k);
        if (!c.Anda)
        {
            Di(r, !c.Activo
            ? T("Apagada", "Off", "已关闭")
            : T("Sin señal: no tiene corriente", "No signal: no power", "无信号：没有电力"), _lc, Tenue);
            return false;
        }
        if ((new Vector3(c.X, c.Y, c.Z) - LocalPlayer.Transform.position).sqrMagnitude > Lejos * Lejos)
        {
            Di(r, T("Sin señal: está muy lejos", "No signal: too far away", "无信号：距离太远"), _lc, Tenue);
            return false;
        }
        Ver(c);
        if (Imagen == null || _van < 3)
        {
            Di(r, T("Conectando…", "Connecting…", "连接中…"), _lc, Tenue);
            return true;
        }
        if (Event.current.type != EventType.Repaint)
            return true;
        GUI.color = Vista(c) switch { 1 => new Color(.42f, 1f, .52f), 2 => new Color(.42f, .50f, 1f), _ => Color.white };
        GUI.DrawTexture(r, Imagen, ScaleMode.StretchToFill, false);
        GUI.color = Color.white;
        if (Vista(c) == 2 && _cal != null)
        {
            GUI.color = new Color(1, 1, 1, .8f);
            GUI.DrawTexture(r, _halo, ScaleMode.StretchToFill, true);
            GUI.color = new Color(1, 1, 1, .88f);
            GUI.DrawTexture(r, _cal, ScaleMode.StretchToFill, true);
            GUI.color = Color.white;
        }
        for (float y = r.y; y < r.yMax; y += 4)
            Caja(new Rect(r.x, y, r.width, 1), new Color(0, 0, 0, .13f));
        float a = 24 * k;
        DiS(new Rect(r.x + 12, r.y + 6, r.width * .7f, a), nombre + (Zoom(c) > 0 ? " · " + DeZoom(c) : "") + (Vista(c) > 0 ? " · " + DeVista(Vista(c)) : ""), _le, Color.white);
        float h = Planta.Hora;
        DiS(new Rect(r.xMax - 132, r.y + 6, 120, a), $"{(int)h:00}:{(int)(h % 1 * 60):00}", _ld, Color.white);
        Mira(Time.unscaledTime);
        _ya.Clear();
        int foco = -1;
        float m = .032f;
        for (int i = 0; i < _ve.Count; i++)
        {
            var v = _c.WorldToViewportPoint(_ve[i].P);
            float d = (v.x - .5f) * (v.x - .5f) + (v.y - .5f) * (v.y - .5f);
            if (v.z > 0 && d < m)
            {
                m = d;
                foco = i;
            }
        }
        if (foco >= 0)
            Letra_(r, _ve[foco], k, true, a);
        for (int i = 0; i < _ve.Count; i++)
            if (i != foco)
                Letra_(r, _ve[i], k, false, a);
        var mi = new Vector2(r.center.x, r.center.y);
        var cl = new Color(1, 1, 1, .5f);
        Caja(new Rect(mi.x - 9, mi.y, 6, 1), cl);
        Caja(new Rect(mi.x + 4, mi.y, 6, 1), cl);
        Caja(new Rect(mi.x, mi.y - 9, 1, 6), cl);
        Caja(new Rect(mi.x, mi.y + 4, 1, 6), cl);
        return true;
    }

    /// <summary>El letrero de una cosa. Lo que queda en la mira dice todo; lo demás, solo lo principal. Si no cabe sin tapar a otro, no sale.</summary>
    private static void Letra_(Rect r, Cosa c, float k, bool foco, float alto)
    {
        var v = _c.WorldToViewportPoint(c.P);
        if (v.z < .2f || v.x is < 0 or > 1 || v.y is < 0 or > 1)
            return;
        var l = c.D?.Split('\n') ?? Array.Empty<string>();
        int n = foco ? l.Length : Math.Min(1, l.Length);
        float w = _le.CalcSize(new GUIContent(c.N)).x;
        for (int i = 0; i < n; i++)
            w = Mathf.Max(w, _le.CalcSize(new GUIContent(l[i])).x);
        w += 18 * k;
        float f = 18 * k, h = f * (n + 1) + 8 * k;
        float px = r.x + v.x * r.width, py = r.yMax - v.y * r.height;
        var q = new Rect(Mathf.Clamp(px - w / 2, r.x + 4, r.xMax - w - 4), Mathf.Clamp(py - h - 8, r.y + alto + 8, r.yMax - h - 4), w, h);
        foreach (var z in _ya)
            if (z.Overlaps(q))
                return;
        _ya.Add(q);
        Caja(q, new Color(.04f, .046f, .086f, foco ? .86f : .58f));
        Caja(new Rect(q.x, q.y, 3 * k, q.height), c.C);
        if (py > q.yMax)
            Caja(new Rect(px - 1, q.yMax, 2, Mathf.Min(8, py - q.yMax)), c.C);
        Di(new Rect(q.x + 10 * k, q.y + 4 * k, w, f), c.N, _le, Color.white);
        for (int i = 0; i < n; i++)
            Di(new Rect(q.x + 10 * k, q.y + 4 * k + f * (i + 1), w, f), l[i], _le, i == 0 ? c.C : Claro);
    }

    // ---------- lo que dicen los aparatos de este mod ----------
    private static readonly Dictionary<ushort, float> _pregunta = new();

    internal static List<object[]> Digo(Vector3 o, float r)
    {
        var s = new List<object[]>();
        if (!Inge.Activo) return s;
        foreach (var p in Puesta.Todas)
        {
            if (p == null
                || p.A is not { } a
                || a == _de
                || a.EsPoste
                || a.EsCinta
                || a.EsFarol
                || a.EsCamara
                || (p.transform.position - o).sqrMagnitude > r * r)
                continue;
            string d = Ventana.Como(a);
            if (a.Guarda)
            {
                if (!Inge.Mando)
                {
                    float t = Time.unscaledTime;
                    if (!_pregunta.TryGetValue(a.Num, out float h) || t > h)
                    {
                        _pregunta[a.Num] = t + 6;
                        Inge.Pedir(Pide.Contenido, a, null, b =>
                        {
                            if (b != null)
                                Motor.LeerContenido(a, b);
                        });
                    }
                    if (a.EsAlmacen)
                        d = $"{Motor.Suma(a.Entra)} / {Motor.Tope(a.Tipo)}";
                }
                if (a.EsMaquina && a.Avance > 0)
                    d += $" · {a.Avance * 100:F0} %";
                foreach (var x in (a.EsAlmacen || a.Sale.Count == 0 ? a.Entra : a.Sale).OrderByDescending(x => x.Value).Take(3))
                    d += $"\n{Modelos.Nombre(x.Key)}: {x.Value}";
            }
            else if (a.EsFuente || a.Tipo == Tipo.Computadora)
            {
                if (a.Red != 0 && Inge.M.Redes.TryGetValue(a.Red, out var g))
                    d += "\n" + T($"Red: {g.Pide:F0} de {g.Da:F0} W", $"Grid: {g.Pide:F0} of {g.Da:F0} W", $"电网：{g.Pide:F0} / {g.Da:F0} W");
            }
            s.Add(new object[] { p.transform.position + Vector3.up * Mathf.Min(1.3f, Obra.Cajas.TryGetValue(a.Tipo, out var c) ? c.y * .8f : 1), Obra.Nombre(a.Tipo) + (a.Grupo > 0 ? " " + (char)('A' + a.Grupo - 1) : ""), d, Ventana.Color_(a), Cartas.Ficha_((int)a.Tipo) });
        }
        return s;
    }

    // ---------- en el teléfono ----------
    internal static List<Aparato> Todas() =>
        Inge.M.L.Where(a => a.EsCamara && !a.Fuera).ToList();

    private static Aparato Una()
    {
        var l = Todas();
        if (l.Count == 0)
            return null;
        _elige = (_elige % l.Count + l.Count) % l.Count;
        return l[_elige];
    }

    internal static void EnTelefono()
    {
        Visor.Crear("Ingenieria", Digo);
        Telefono.Crear("camaras", 10, () => T("Cámaras", "Cameras", "摄像头"), "_camara", App, () => _elige++, null, () => Inge.Activo && Inge.M.L.Any(a => a.EsCamara), d =>
        {
            if (Una() is { } a)
                Acerca(a, d);
        }, () =>
        {
            if (Una() is { } a)
                Cambia(a, (Vista(a) + 1) % 3);
        }, pie: () => T("Clic: siguiente · Rueda: zoom · Clic de rueda: vista\nClic derecho: menú (sostenido: grande)", "Click: next · Wheel: zoom · Wheel click: view\nRight click: menu (hold: enlarge)", "左键：下一个 · 滚轮：缩放 · 按下滚轮：视图\n右键：菜单（按住：放大）"), dato: () => Chino
        ? $"{Todas().Count} 个"
        : T($"{Todas().Count} instaladas", $"{Todas().Count} installed"));
        Telefono.Crear("energia", 20, () => T("Energía", "Power", "电力"), "_energia", Energia, () =>
        {
            _red++;
            _bajaE = 0;
        }, null, () => Inge.Activo && Inge.M.Redes.Count > 0, d => _bajaE = Mathf.Clamp(_bajaE - d, 0, _topeE), pie: () => T("Rueda: bajar · Clic: siguiente red\nClic derecho: menú (sostenido: grande)", "Wheel: scroll · Click: next grid\nRight click: menu (hold: enlarge)", "滚轮：滚动 · 左键：下一个电网\n右键：菜单（按住：放大）"), dato: () =>
        {
            float d = 0, u = 0;
            foreach (var r in Inge.M.Redes.Values)
            {
                d += r.Da;
                u += r.Pide;
            }
            return $"{u:F0} / {d:F0} W";
        });
    }

    private static GUIStyle _t1, _t2, _t3, _t4, _t5;

    private static void Letras()
    {
        _t1 ??= new GUIStyle(Titulo) { fontSize = 25 };
        _t2 ??= new GUIStyle(Texto) { fontSize = 21 };
        _t3 ??= new GUIStyle(Derecha) { fontSize = 21, fontStyle = FontStyle.Bold };
        _t4 ??= new GUIStyle(Parrafo) { fontSize = 21 };
        _t5 ??= new GUIStyle(_t2) { alignment = TextAnchor.MiddleCenter };
    }

    private static void App(float an, float al)
    {
        Letras();
        var a = Una();
        if (a == null)
            return;
        bool gr = Telefono.Ampliada;
        float m = Cartas.M, w = an - 2 * m, h = Mathf.Min(an * 9 / 16, al - (gr ? 200 : 0)), wi = h * 16 / 9;
        if (gr)
            wi = Mathf.Min(wi, w);
        bool ve = Pinta(new Rect(gr ? (an - wi) / 2 : 0, 0, wi, h), a, T("CÁMARA", "CAMERA", "摄像头") + $" {_elige + 1}/{Todas().Count}", gr ? 1.3f : 1.65f);
        float y = h + 12, vw = gr ? w * .44f : w;
        Cartas.Carta(new Rect(m, y, vw, 52));
        for (int i = 0; i < 3; i++)
        {
            var r = new Rect(m + 5 + i * (vw - 10) / 3, y + 5, (vw - 10) / 3, 42);
            bool si = Vista(a) == i;
            if (si)
                Brillo(r);
            Di(r, DeVista(i), Cartas.NormalC, si ? Color.white : Cartas.Suave);
            if (Cartas.Toca(r))
                Cambia(a, i);
        }
        if (gr)
        {
            float b = (w - vw - 4 * 10) / 4, x = m + vw + 10;
            if (Cartas.Boton(new Rect(x, y + 5, b, 42), T("Anterior", "Previous", "上一个")))
                _elige--;
            if (Cartas.Boton(new Rect(x + b + 10, y + 5, b, 42), T("Siguiente", "Next", "下一个")))
                _elige++;
            if (Cartas.Boton(new Rect(x + 2 * (b + 10), y + 5, b, 42), "Zoom −"))
                Acerca(a, -1);
            if (Cartas.Boton(new Rect(x + 3 * (b + 10), y + 5, b, 42), "Zoom +"))
                Acerca(a, 1);
        }
        y += 52 + Cartas.G;
        if (!ve)
            return;
        if (_ve.Count == 0)
        {
            Cartas.Carta(new Rect(m, y, w, 84));
            Di(new Rect(m + 18, y, w - 36, 84), T("No hay nada de los mods ni enemigos a la vista.", "No mod devices or enemies in view.", "视野内没有模组设备或敌人。"), Cartas.Normal, Cartas.Suave);
            return;
        }
        int nada = 0;
        Cartas.Rejilla(an, y, al, _ve.Count, 430, 76, ref nada, out _, (i, r) =>
        {
            var c = _ve[i];
            Cartas.Carta(r);
            float x = r.x + 18;
            if (c.F != null)
            {
                Cartas.Cuadro(new Rect(r.x + 8, r.y + 8, 60, 60), c.F, c.C, c.T);
                x = r.x + 80;
            }
            int k = c.D?.IndexOf('\n') ?? -1;
            string d = k < 0 ? c.D : c.D[..k];
            float pw = string.IsNullOrEmpty(d)
    ? 0
    : Mathf.Min(r.width * .46f, Cartas.Chica.CalcSize(new GUIContent(d)).x + 22);
            Di(new Rect(x, r.y, r.xMax - x - pw - 18, 76), c.N, Cartas.Fuerte, Color.white);
            if (pw > 0)
                Cartas.Pildora(r.xMax - 12 - pw, r.y + 21, d, c.C, pw);
        });
    }

    // Los aparatos iguales y que van igual, en una sola tarjeta con su foto.
    private sealed class Monton
    {
        internal Tipo T;
        internal int N, Orden;
        internal float V = -1;
        internal string Dice;
        internal Color C;
    }

    private static int _red, _bajaE, _topeE;
    private static float _proxE;
    private static int _deE;
    private static List<Monton> _lE = new();

    private static void Juntar(Red g)
    {
        if (Time.unscaledTime < _proxE && _deE == g.Id)
            return;
        _proxE = Time.unscaledTime + 1;
        _deE = g.Id;
        var d = new Dictionary<(Tipo, Marcha), Monton>();
        foreach (var a in Inge.M.L)
        {
            if (a.Red != g.Id || a.Fuera || a.EsPoste || a.EsCinta)
                continue;
            bool mal = a.Como is Marcha.SinCorriente or Marcha.SinMaterial or Marcha.Lleno or Marcha.SinCombustible;
            var k = (a.Tipo, a.Tipo == Tipo.Bateria ? Marcha.Listo : a.Como);
            if (!d.TryGetValue(k, out var m))
                d[k] = m = new Monton
                {
                    T = a.Tipo,
                    Dice = Textos.De(a.Como),
                    C = mal ? Lienzo.Rojo
                : a.Como == Marcha.Apagado ? Tenue
                : a.Como == Marcha.Andando ? Verde
                : Cartas.Agua,
                    Orden = mal ? 0 : a.EsFuente ? 1 : a.Como == Marcha.Andando ? 2 : 3
                };
            m.N++;
            if (a.Tipo == Tipo.Generador)
                m.V = m.V < 0 ? a.Nivel : Mathf.Min(m.V, a.Nivel);
            else if (a.Tipo == Tipo.Bateria && g.Cabe > .5f)
            {
                m.V = g.Carga / g.Cabe;
                m.Dice = $"{m.V * 100:F0} %";
                m.C = m.V < .2f ? Lienzo.Rojo : Verde;
                m.Orden = 1;
            }
        }
        _lE = d.Values.OrderBy(m => m.Orden).ThenByDescending(m => m.N).ToList();
    }

    private static void Energia(float an, float al)
    {
        Letras();
        var l = Inge.M.Redes.Values.OrderByDescending(r => r.Pide + r.Da).ToList();
        if (l.Count == 0)
            return;
        _red %= l.Count;
        var g = l[_red];
        Juntar(g);
        float m = Cartas.M, w = an - 2 * m;
        var c = g.Falta ? Lienzo.Rojo : Verde;
        Cartas.Carta(new Rect(m, 0, w, 148));
        Di(new Rect(m + 18, 12, w * .5f, 32), T($"Red {_red + 1} de {l.Count}", $"Grid {_red + 1} of {l.Count}", $"电网 {_red + 1} / {l.Count}"), Cartas.Normal, Cartas.Suave);
        string q = g.Falta
        ? T("Falta corriente", "Not enough power", "电力不足")
        : T("Todo bien", "All good", "一切正常");
        float pw = Cartas.Chica.CalcSize(new GUIContent(q)).x + 22;
        Cartas.Pildora(m + w - 14 - pw, 12, q, c);
        string n = $"{g.Pide:F0} W";
        Di(new Rect(m + 18, 52, w * .5f, 48), n, Cartas.Grande, Color.white);
        Di(new Rect(m + 28 + Cartas.Grande.CalcSize(new GUIContent(n)).x, 60, w * .5f, 38), T($"de {g.Da:F0} W", $"of {g.Da:F0} W", $"/ {g.Da:F0} W"), Cartas.Normal, Cartas.Suave);
        Cartas.Medida(new Rect(m + 18, 116, w - 36 - (Telefono.Ampliada && l.Count > 1 ? 216 : 0), 13), g.Da < 1 ? 0 : g.Pide / g.Da, g.Falta ? Lienzo.Rojo : Cartas.Agua);
        Cartas.Rejilla(an, 148 + Cartas.G, al, _lE.Count, 220, 166, ref _bajaE, out _topeE, (i, r) =>
        {
            var o = _lE[i];
            Cartas.Cosa(r, Cartas.Ficha_((int)o.T), o.N, o.Dice, o.C);
            if (o.V >= 0)
                Cartas.Medida(new Rect(r.x + 110, r.y + 74, r.width - 126, 10), o.V, o.V < .2f ? Lienzo.Rojo : Verde);
        });
        if (Telefono.Ampliada
        && l.Count > 1
        && Cartas.Boton(new Rect(m + w - 214, 92, 200, 40), T("Siguiente red", "Next grid", "下一个电网")))
        {
            _red++;
            _bajaE = 0;
            _proxE = 0;
        }
    }
#if PRUEBA
    internal static void Prueba(string[] a)
    {
        if (a[1] == "luz")
        {
            Claro_ = float.Parse(a[2], System.Globalization.CultureInfo.InvariantCulture);
            _puesta = -1;
            return;
        }
        if (a[1] == "mascara")
        {
            Ordenes.Dice($"mascara {(int)LocalPlayer.MainCam.GetComponent<HDAdditionalCameraData>().volumeLayerMask:X} mia {(_hd != null ? (int)_hd.volumeLayerMask : 0):X} calor {_calor.Count} ve {_ve.Count}: {string.Join(" / ", _ve.Select(v => v.N + "=" + v.D.Replace('\n', ',')))}");
            return;
        }
        var l = Todas();
        var c = l[int.Parse(a[2]) % l.Count];
        if (a[1] == "vista")
            Cambia(c, int.Parse(a[3]));
        else if (a[1] == "zoom")
            Acerca(c, int.Parse(a[3]));
        else if (a[1] == "gira")
            Gira(c, int.Parse(a[3]), int.Parse(a[4]));
        else if (a[1] == "ronda")
            Ronda(c);
        Ordenes.Dice($"{l.Count} cámaras; {c.Tipo} {c.Num} elige {c.Elige} anda {c.Anda}");
    }
#endif
}
