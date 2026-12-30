// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// La zona que cubre un aparato, pintada en el suelo solo mientras se escoge dónde ponerlo (nuevo o movido con la C). Al soltarlo desaparece.
// Sigue el terreno: un relleno suave, un borde que se ve aunque haya algo delante, y una cortina baja de luz para que no lo tape el pasto. Se rehace solo cuando el plano se corre.
using System;
using System.Collections.Generic;
using HarmonyLib;
using RedLoader;
using Sons.Crafting.Structures;
using TheForest.Player.Actions;
using TheForest.Utils;
using UnityEngine;
using Arreglo = Il2CppInterop.Runtime.InteropTypes.Arrays;
namespace Comun;

internal static class Zona
{
    private const int Lados = 72, Anillos = 5;
    private const float Alza = .32f;
    private static readonly Dictionary<int, (float R, Func<Vector3, (string Dice, bool Bien)> Que)> _de = new();
    private static bool _parche, _mal, _oye;
    private static GameObject _g;
    private static Mesh _piso, _borde, _cortina;
    private static Texture2D _sube;
    private static Vector3 _en;
    private static float _r, _prox;
    private static int _cual, _visto = -9;
    private static string _dice;
    private static bool _bien;
    private static GUIStyle _e;

    /// <summary>«que» recibe el sitio y dice qué cubriría ahí, y si le falta algo.</summary>
    internal static void Poner(int plano, float radio, Func<Vector3, (string Dice, bool Bien)> que)
    {
        _de[plano] = (radio, que);
        if (_parche)
            return;
        _parche = true;
        string mio = typeof(Zona).Assembly.GetName().Name;
        var o = AccessTools.GetDeclaredMethods(typeof(PlayerStructurePlaceAction.SinglePlaceOperation)).Find(x => x.Name.EndsWith("IPlaceOperation_Update"));
        if (o == null)
        {
            RLog.Warning($"[{mio}] zona: el juego cambió");
            return;
        }
        new HarmonyLib.Harmony("edwingg.zona." + mio).Patch(o, postfix: new HarmonyMethod(typeof(Zona), nameof(Va)));
    }

    private static void Va(PlayerStructurePlaceAction.SinglePlaceOperation __instance)
    {
        if (_mal || !EnPantalla.Si)
            return;
        try
        {
            var r = __instance._recipe;
            if (r == null || !_de.TryGetValue(r._id, out var z) || __instance.PreviewStructureNode == null)
                return;
            Muestra(r._id, z.R, z.Que, __instance._placementTargetRoot.position);
        }
        catch (Exception ex)
        {
            _mal = true;
            Fuera();
            RLog.Error("[Zona] " + ex);
        }
    }

    private static void Muestra(int plano, float r, Func<Vector3, (string, bool)> que, Vector3 p)
    {
        _visto = Time.frameCount;
        float t = Time.unscaledTime;
        if (_g == null)
            Crear();
        bool nueva = !_g.activeSelf || _cual != plano;
        if (nueva)
        {
            _prox = 0;
            _g.SetActive(true);
            if (!_oye)
            {
                _oye = true;
                GlobalEvents.OnUpdate.Subscribe(Mira);
                GlobalEvents.OnGUI.Subscribe(Letrero);
            }
        }
        if (t < _prox || !nueva && (p - _en).sqrMagnitude < .01f && _prox > 0 && t < _prox + .5f)
            return;
        _prox = t + .08f;
        bool corrio = nueva || r != _r || (p - _en).sqrMagnitude >= .01f;
        _cual = plano;
        _r = r;
        _en = p;
        if (corrio)
            Tender(p, r);
        (_dice, _bien) = que(p);
    }

    /// <summary>El juego deja de avisar cuando se suelta o se cancela: a los tres cuadros se esconde.</summary>
    internal static void Mira()
    {
        if (Time.frameCount - _visto > 3) Fuera();
    }

    private static void Fuera()
    {
        if (_g != null)
            _g.SetActive(false);
        if (_oye)
        {
            _oye = false;
            GlobalEvents.OnUpdate.Unsubscribe(Mira);
            GlobalEvents.OnGUI.Unsubscribe(Letrero);
        }
    }

    private static void Crear()
    {
        // sin componente propio: dos mods con la misma clase chocan y el segundo se queda sin zona. Se usan los avisos del cargador, y solo mientras se ve.
        _g = new GameObject("ModZona") { hideFlags = HideFlags.HideAndDontSave };
        _g.SetActive(false);
        UnityEngine.Object.DontDestroyOnLoad(_g);
        var c = new Color(.36f, .42f, 1f);
        _sube = new Texture2D(1, 32, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontUnloadUnusedAsset };
        for (int i = 0; i < 32; i++)
        {
            float k = 1 - i / 31f;
            k *= k;
            _sube.SetPixel(0, i, new Color(k, k, k, k));
        }
        _sube.Apply();
        _piso = Capa("Piso", c * 1.9f, .17f, 4, Texture2D.whiteTexture);
        _borde = Capa("Borde", c * 4f, .95f, 8, Texture2D.whiteTexture);
        _cortina = Capa("Cortina", c * 3.2f, .6f, 4, _sube);
    }

    private static Mesh Capa(string n, Color c, float tapa, int prueba, Texture2D dibujo)
    {
        var g = new GameObject(n);
        g.transform.SetParent(_g.transform, false);
        var m = new Mesh { name = "Zona" + n, hideFlags = HideFlags.DontUnloadUnusedAsset };
        m.MarkDynamic();
        g.AddComponent<MeshFilter>().sharedMesh = m;
        var v = g.AddComponent<MeshRenderer>();
        v.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        v.receiveShadows = false;
        var a = new Material(Shader.Find("HDRP/Unlit")) { name = "Zona" + n, hideFlags = HideFlags.DontUnloadUnusedAsset, renderQueue = 3000 };
        a.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        a.EnableKeyword("_EMISSIVE_COLOR_MAP");
        a.SetOverrideTag("RenderType", "Transparent");
        foreach (var (k, x) in new (string, float)[] { ("_SurfaceType", 1), ("_BlendMode", 0), ("_SrcBlend", 1), ("_DstBlend", 10), ("_AlphaSrcBlend", 1), ("_AlphaDstBlend", 10), ("_ZWrite", 0), ("_TransparentZWrite", 0), ("_ZTestTransparent", prueba), ("_ZTestDepthEqualForOpaque", 4), ("_CullMode", 0), ("_CullModeForward", 0), ("_EnableFogOnTransparent", 0), ("_EmissiveExposureWeight", 0) }) a.SetFloat(k, x);
        foreach (var k in new[] { "ShadowCaster", "DistortionVectors", "MOTIONVECTORS", "TransparentDepthPrepass", "TransparentDepthPostpass", "TransparentBackface" })
            a.SetShaderPassEnabled(k, false);
        a.SetTexture("_UnlitColorMap", dibujo);
        a.SetColor("_UnlitColor", new Color(0, 0, 0, tapa));
        a.SetTexture("_EmissiveColorMap", dibujo);
        a.SetColor("_EmissiveColor", c * tapa);
        v.sharedMaterial = a;
        return m;
    }

    private static int _capa;

    private static float Alto(float x, float y, float z, float r)
    {
        if (_capa == 0)
            _capa = LayerMask.GetMask("Terrain");
        float h = Mathf.Clamp(r, 3, 40);
        return Physics.Raycast(new Vector3(x, y + h, z), Vector3.down, out var q, h * 2 + 4, _capa, QueryTriggerInteraction.Ignore)
        ? q.point.y
        : y;
    }

    private static void Tender(Vector3 p, float r)
    {
        _g.transform.position = p;
        int n = Lados;
        var v = new Vector3[1 + n * Anillos];
        var b = new Vector3[n * 2];
        var s = new int[n * 3 + n * (Anillos - 1) * 6];
        var u = new int[n * 6];
        float ancho = Mathf.Clamp(r * .02f, .10f, .5f), alto = Mathf.Clamp(r * .11f, .8f, 2.4f);
        var t = new Vector3[n * 2];
        var tu = new Vector2[n * 2];
        v[0] = new Vector3(0, Alza, 0);
        int f = 0;
        for (int i = 0; i < n; i++)
        {
            float w = i * Mathf.PI * 2 / n, x = Mathf.Cos(w), z = Mathf.Sin(w);
            for (int k = 0; k < Anillos; k++)
            {
                float d = r * (k + 1) / Anillos;
                v[1 + k * n + i] = new Vector3(x * d, Alto(p.x + x * d, p.y, p.z + z * d, r) - p.y + Alza, z * d);
            }
            float y = v[1 + (Anillos - 1) * n + i].y + .03f;
            b[i] = new Vector3(x * (r - ancho), y, z * (r - ancho));
            b[n + i] = new Vector3(x * r, y, z * r);
            t[i] = new Vector3(x * r, y - .15f, z * r);
            t[n + i] = new Vector3(x * r, y + alto, z * r);
            tu[n + i] = new Vector2(0, 1);
            int j = (i + 1) % n;
            s[f++] = 0;
            s[f++] = 1 + j;
            s[f++] = 1 + i;
            for (int k = 1; k < Anillos; k++)
            {
                int a = 1 + (k - 1) * n, c = a + n;
                s[f++] = a + i;
                s[f++] = a + j;
                s[f++] = c + i;
                s[f++] = c + i;
                s[f++] = a + j;
                s[f++] = c + j;
            }
            int q = i * 6;
            u[q] = i;
            u[q + 1] = j;
            u[q + 2] = n + i;
            u[q + 3] = n + i;
            u[q + 4] = j;
            u[q + 5] = n + j;
        }
        Carga(_piso, v, s, new Vector2[v.Length]);
        Carga(_borde, b, u, tu);
        Carga(_cortina, t, u, tu);
    }

    private static void Carga(Mesh m, Vector3[] v, int[] s, Vector2[] uv)
    {
        m.Clear();
        m.vertices = v;
        m.uv = uv;
        m.SetTriangles((Arreglo.Il2CppStructArray<int>)s, 0);
        m.RecalculateNormals();
        m.RecalculateBounds();
    }

    internal static void Letrero()
    {
        if (Event.current.type != EventType.Repaint || _dice == null || !EnPantalla.Si)
            return;
        float k = Screen.height / 1080f;
        _e ??= new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, wordWrap = false };
        _e.fontSize = Mathf.RoundToInt(20 * k);
        float w = _e.CalcSize(new GUIContent(_dice)).x + 36 * k, h = 38 * k;
        var r = new Rect((Screen.width - w) / 2, Screen.height * .66f, w, h);
        GUI.color = new Color(.05f, .06f, .12f, .86f);
        GUI.DrawTexture(r, Texture2D.whiteTexture);
        GUI.color = _bien ? new Color(.56f, .62f, 1f) : new Color(1f, .42f, .50f);
        GUI.DrawTexture(new Rect(r.x, r.y, 4 * k, h), Texture2D.whiteTexture);
        GUI.color = _bien ? Color.white : new Color(1f, .72f, .76f);
        GUI.Label(r, _dice, _e);
        GUI.color = Color.white;
    }
#if PRUEBA
    internal static string Estado() =>
        _g == null
        ? "zona sin crear"
        : $"zona visible {_g.activeSelf}, radio {_r}, en {_en}, dice «{_dice}» bien {_bien}";
#endif
}
