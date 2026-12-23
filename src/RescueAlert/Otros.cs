// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved. No copiar, resubir ni usar para entrenar IA / Do not copy, re-upload or use to train AI.
// Los compañeros: quién está caído (eso lo comparte el propio juego, aunque el otro no tenga el mod), dónde y qué le falta.
using System.Collections.Generic;
using TheForest.Utils;
using UnityEngine;

namespace RescueAlert;

internal sealed class Otro
{
    internal ulong Id;
    internal string Nombre;
    internal Transform Cuerpo;
    internal bool Visto;
    internal uint? Conexion;
    internal int Estado;                       // 0 bien, 1 caído (se le puede ayudar), 2 murió
    internal bool Caido;
    internal Causa DeQue;
    internal float Desde, Hasta = -1f;
    internal int Sed, Hambre;
    internal float FaltaHasta;
    internal Haz Luz;
    internal string Quien => Nombre ?? T("Un compañero", "A teammate");
    private static string T(string es, string en) => Comun.Idioma.T(es, en);
}

internal static class Otros
{
    internal static readonly List<Otro> Lista = new();

    internal static void Olvidar()
    {
        foreach (var o in Lista) o.Luz?.Quitar();
        Lista.Clear();
    }

    internal static Otro Buscar(ulong id)
    {
        foreach (var o in Lista) if (o.Id == id) return o;
        return null;
    }

    internal static Otro PorConexion(uint c)
    {
        foreach (var o in Lista) if (o.Conexion == c) return o;
        return null;
    }

    internal static bool HayAlguienEn(Vector3 p, float r)
    {
        foreach (var o in Lista)
            if (o.Cuerpo != null && (o.Cuerpo.position - p).sqrMagnitude < r * r)
                return true;
        return false;
    }

    /// <summary>Cuatro veces por segundo: la lista de jugadores del propio juego y el estado de cada uno.</summary>
    internal static void Revisar()
    {
        foreach (var o in Lista) o.Visto = false;
        var hay = BoltNetwork.isRunning ? PlayerTracker.Instance?.AllPlayerEntities : null;
        if (hay != null) for (int i = 0; i < hay.Count; i++)
        {
            var e = hay[i];
            if (e == null || !e.isAttached || e.isOwner) continue;
            var st = e.GetState<IPlayerState>();
            if (st == null) continue;
            ulong id = e.networkId.Packed;
            var o = Buscar(id);
            if (o == null) Lista.Add(o = new Otro { Id = id });
            o.Visto = true;
            o.Cuerpo = e.transform;
            if (BoltNetwork.isServer)
            {
                var c = e.source;
                o.Conexion = c != null ? c.ConnectionId : null;
            }
            string n = st.name;
            if (!string.IsNullOrWhiteSpace(n))
                o.Nombre = Corto(n.Trim());
            Cambio(o, st.Dying);
        }
#if PRUEBA
        Prueba.Falsos();
#endif
        for (int i = Lista.Count - 1; i >= 0; i--) if (!Lista[i].Visto)
        {
            Lista[i].Luz?.Quitar();
            Lista.RemoveAt(i);
        }
    }

    private static string Corto(string n)
    {
        if (n.Length <= 22)
            return n;
        int l = char.IsHighSurrogate(n[20]) ? 20 : 21;      // no partir un emoji por la mitad
        return n.Substring(0, l).TrimEnd() + "…";
    }

    internal static void Cambio(Otro o, int estado)
    {
        // El aviso del mod puede llegar unos segundos antes que el estado del juego: si nunca llega, se olvida.
        if (o.Caido && estado == 0 && o.Estado == 0)
        {
            if (Time.time - o.Desde > 8f) o.Caido = false;
            return;
        }
        if (estado == o.Estado) return;
        int antes = o.Estado;
        o.Estado = estado;
        if (estado == 1)
        {
            if (!o.Caido) Cayo(o, Causa.Desconocida);
        }
        else if (estado == 2)
        {
            if (Config.Avisos.Value)
                Dibujo.Cartel(string.Format(T("{0} murió y va a reaparecer", "{0} died and will respawn"), o.Quien), Dibujo.Rojo, 5f, o.Id);
        }
        else
        {
            o.Caido = false;
            o.Hasta = -1f;
            if (Config.Avisos.Value)
                Dibujo.Cartel(string.Format(antes == 1
                ? T("{0} ya está de pie", "{0} is back up")
                : T("{0} reapareció", "{0} respawned"), o.Quien), Dibujo.Verde, 4f, o.Id);
        }
    }

    internal static void Cayo(Otro o, Causa c)
    {
        bool nuevo = !o.Caido;
        if (nuevo)
        {
            o.Caido = true;
            o.Desde = Time.time;
            o.Hasta = -1f;
        }
        if (nuevo || c != Causa.Desconocida)
            o.DeQue = c;
        o.Sed = o.Hambre = 0;
        if (nuevo && Config.Avisos.Value)
            Dibujo.Cartel($"{string.Format(T("{0} cayó", "{0} went down"), o.Quien)} {Yo.Nombre(c, false)}".TrimEnd() + T(": ve a ayudar", ": go help"), Dibujo.Rojo, 7f, o.Id);
    }

    internal static void Falta(Otro o, int sed, int hambre)
    {
        if (!Yo.QuitaVida)
        {
            sed = Mathf.Min(sed, 2);
            hambre = Mathf.Min(hambre, 2);
        }      // en este mundo no matan
        bool peor = sed > o.Sed || hambre > o.Hambre;
        o.Sed = sed;
        o.Hambre = hambre;
        o.FaltaHasta = Time.time + 75f;
        if (!peor || !Config.NecesidadesOtros.Value || (sed < 3 && hambre < 3)) return;
        Dibujo.Cartel(string.Format(sed == 3 && hambre == 3 ? T("{0} se está muriendo de sed y hambre", "{0} is dying of thirst and hunger")
            : sed == 3 ? T("{0} se está muriendo de sed", "{0} is dying of thirst")
            : T("{0} se está muriendo de hambre", "{0} is starving to death"), o.Quien), Dibujo.Ambar, 5f, o.Id);
    }

    /// <summary>Cada cuadro, solo si hay alguien caído: la columna de luz mira hacia la cámara.</summary>
    internal static void Paso()
    {
        for (int i = 0; i < Lista.Count; i++)
        {
            var o = Lista[i];
            bool va = o.Caido && o.Estado != 2 && o.Cuerpo != null && Config.Avisos.Value && Config.Luz.Value;
            if (!va)
            {
                if (o.Luz != null)
                {
                    o.Luz.Quitar();
                    o.Luz = null;
                }
                continue;
            }
            o.Luz ??= new Haz();
            o.Luz.Poner(o.Cuerpo.position);
        }
    }

    private static string T(string es, string en) => Comun.Idioma.T(es, en);
}

/// <summary>La columna de luz: un rectángulo encendido que siempre mira a la cámara. No es una luz de verdad (esas sí cuestan FPS).</summary>
internal sealed class Haz
{
    private const float Alto = 90f;
    private static Mesh _malla;
    private static Material _mat;
    private static Camera _cam;
    private readonly GameObject _go;
    private static readonly int PLuz = Shader.PropertyToID("_EmissiveColor");

    internal Haz()
    {
        _go = new GameObject("RescueAlert_Haz") { hideFlags = HideFlags.HideAndDontSave };
        _go.AddComponent<MeshFilter>().sharedMesh = Malla();
        var r = _go.AddComponent<MeshRenderer>();
        r.sharedMaterial = Material();
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
        r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
        r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
    }

    internal void Poner(Vector3 pie)
    {
        if (_cam == null) _cam = Camera.main;
        if (_cam == null || _go == null) return;
        var d = pie - _cam.transform.position;
        d.y = 0f;
        float lejos = d.magnitude;
        if (lejos < 0.5f)
            d = _cam.transform.forward;
        d.y = 0f;
        _go.transform.SetPositionAndRotation(pie, Quaternion.LookRotation(d.sqrMagnitude > 0.001f ? d : Vector3.forward));
        _go.transform.localScale = new Vector3(Mathf.Clamp(lejos * 0.045f, 1.6f, 14f), Alto, 1f);
        float f = 0.8f + 0.25f * Mathf.Sin(Time.time * 3f);
        _mat.SetColor(PLuz, new Color(1.9f * f, 0.12f * f, 0.07f * f));
    }

    internal void Quitar()
    {
        if (_go != null) Object.Destroy(_go);
    }

    private static Mesh Malla()
    {
        if (_malla != null)
            return _malla;
        _malla = new Mesh { name = "RescueAlert_Haz", hideFlags = HideFlags.DontUnloadUnusedAsset };
        _malla.vertices = new Vector3[] { new(-0.5f, 0f, 0f), new(0.5f, 0f, 0f), new(-0.5f, 1f, 0f), new(0.5f, 1f, 0f) };
        _malla.uv = new Vector2[] { new(0, 0), new(1, 0), new(0, 1), new(1, 1) };
        _malla.triangles = new[] { 0, 2, 1, 1, 2, 3, 0, 1, 2, 1, 3, 2 };
        _malla.RecalculateNormals();
        _malla.RecalculateBounds();
        return _malla;
    }

    private static Material Material()
    {
        if (_mat != null) return _mat;
        var t = new Texture2D(64, 128, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontUnloadUnusedAsset };
        var px = new Color[64 * 128];
        for (int y = 0; y < 128; y++) for (int x = 0; x < 64; x++)
        {
            float u = Mathf.Abs((x + 0.5f) / 32f - 1f), v = (y + 0.5f) / 128f, a = (0.7f * Mathf.Exp(-u * u * 12f) + 0.3f * Mathf.Exp(-u * u * 4f)) * Mathf.Clamp01((1f - u) * 5f) * (1f - v);
            px[y * 64 + x] = new Color(1f, 1f, 1f, a);     // tiñe el fondo: sumar luz sobre el cielo claro no se ve
        }
        t.SetPixels(px);
        t.Apply(false, true);
        var m = new Material(Shader.Find("HDRP/Unlit")) { name = "RescueAlert_Haz", hideFlags = HideFlags.DontUnloadUnusedAsset, renderQueue = 3000 };
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.EnableKeyword("_ENABLE_FOG_ON_TRANSPARENT");
        m.SetOverrideTag("RenderType", "Transparent");
        foreach (var (n, v) in new (string, float)[] { ("_SurfaceType", 1), ("_BlendMode", 0), ("_SrcBlend", 1), ("_DstBlend", 10), ("_AlphaSrcBlend", 1), ("_AlphaDstBlend", 10), ("_ZWrite", 0), ("_TransparentZWrite", 0), ("_ZTestTransparent", 4), ("_ZTestDepthEqualForOpaque", 4), ("_CullMode", 2), ("_CullModeForward", 2), ("_EnableFogOnTransparent", 0), ("_EmissiveExposureWeight", 0) }) m.SetFloat(n, v);
        foreach (var p in new[] { "ShadowCaster", "DistortionVectors", "MOTIONVECTORS", "TransparentDepthPrepass", "TransparentDepthPostpass", "TransparentBackface" })
            m.SetShaderPassEnabled(p, false);
        m.SetColor("_UnlitColor", new Color(0f, 0f, 0f, 1f));
        m.SetTexture("_UnlitColorMap", t);
        return _mat = m;
    }
}
