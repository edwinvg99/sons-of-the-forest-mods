// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// Una línea pegada con el soplete se trata como una sola cosa: con la C se levanta entera, se ve completa donde va a quedar y se pone de un clic, con lo que tenga adentro.
// Mientras se elige el sitio, la línea de verdad sigue donde estaba: si se cancela o se cierra el juego no se pierde nada.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Comun;
using Construction;
using HarmonyLib;
using RedLoader;
using Sons.Crafting.Structures;
using SonsSdk;
using SonsSdk.Building;
using TheForest.Utils;
using UnityEngine;
using static Comun.Idioma;
using static Comun.Lienzo;
namespace Ingenieria;

internal static class Linea
{
    private const float Lejos = 25f, Alcance = 16f, Baja = 1f, Entierra = .12f, Paso_ = 15f;
    private static bool _parche;
    /// <summary>La línea que se está armando: la que se ve encendida y a la que se suma lo que se vaya pegando.</summary>
    private static byte _activa;
    private static float _bajo = -1, _destello, _pidio;
    private static bool _solto;
    internal static bool Lleva =>
        _v.Count > 0;
    internal static bool Mudando { get; private set; }
    internal static bool Muestra =>
    _enMano || Lleva;
    private static bool _enMano;

    internal static void Olvidar()
    {
        Cancelar(false);
        Apagar();
        _activa = 0;
        Mudando = false;
        _enMano = false;
        _mallas.Clear();
        Soplete.Olvidar();
    }

    // ---------- levantar con la C ----------
    internal static void Poner()
    {
        if (_parche)
            return;
        _parche = true;
        try
        {
            var h = new HarmonyLib.Harmony("edwingg.ingenieria.linea");
            foreach (var n in new[] { "OnDismantle", "OnDismantleMP" })
                h.Patch(AccessTools.Method(typeof(PlayerRelocateScrewStructureAction), n), prefix: new HarmonyMethod(typeof(Linea), nameof(AlLevantar)));
        }
        catch (Exception ex)
        {
            RLog.Warning("[Inge] mover la línea: " + ex.Message);
        }
    }

    public static bool AlLevantar(PlayerRelocateScrewStructureAction __instance)
    {
        try
        {
            if (!Inge.Activo
                || __instance._targetStructure is not { } e
                || e.TryCast<Component>() is not { } c
                || c == null
                || c.GetComponentInParent<Puesta>() is not { } p
                || p == null
                || p.A == null)
                return true;
            if (!Lleva && !Mudando && p.A.Linea == 0)
                return true;
            try
            {
                __instance.OnCancelDismantle(default);
            }
            catch { }
            if (!Lleva && !Mudando)
                Levantar(p.A);
            return false;
        }
        catch (Exception ex)
        {
            RLog.Warning("[Inge] levantar línea: " + ex.Message);
            return true;
        }
    }

    // ---------- con el soplete en la mano ----------
    private static float _proxMano;

    internal static void Paso(float t)
    {
        if (t >= _proxMano)
        {
            _proxMano = t + .1f;
            bool antes = _enMano;
            _enMano = Soplete.EnMano;
            if (antes && !_enMano && !Lleva)
            {
                _activa = 0;
                Apagar();
            }
        }
        Soplete.Paso(Time.time);
        bool libre = Cursor.lockState == CursorLockMode.Locked
        && !LocalPlayer.IsInInventory
        && !Ventana.Abierta
        && Time.timeScale > 0;
        if (Lleva)
        {
            if (LocalPlayer.IsInInventory || LocalPlayer.Transform == null)
                Cancelar(true);
            else
                Llevar(t, libre);
            return;
        }
        if (!_enMano)
            return;
        if (_activa != 0
            && (t - _pidio > 2f && !Inge.M.L.Any(a => a.Linea == _activa)
            || t - _pidio > 2f && !Inge.M.L.Any(a => a.Linea == _activa && Cerca(a, Lejos))))
            _activa = 0;
        Encender(t);
        if (!libre)
            return;
        var m = Ventana.Mira;
        if (Input.GetMouseButtonDown(0) && t - _pidio > .25f)
        {
            if (m == null)
                return;
            var a = m.A;
            if (a.Linea != 0 && (_activa == 0 || _activa == a.Linea))
            {
                if (_activa != a.Linea)
                {
                    _activa = a.Linea;
                    _destello = t;
                    Ruidos.Golpe("clic", .7f);
                }
                return;
            }
            Soplete.Prender(.75f);
            Pide_(1, a, _activa, t);
        }
        if (Input.GetMouseButtonDown(1))
        {
            _bajo = t;
            _solto = false;
            if (m == null || m.A.Linea == 0)
            {
                _bajo = -1;
                if (_activa != 0)
                {
                    _activa = 0;
                    Ruidos.Golpe("clic", .6f);
                }
            }
        }
        if (_bajo > 0 && !_solto && m != null && m.A.Linea != 0)
        {
            if (t - _bajo > .7f)
            {
                _solto = true;
                Pide_(3, m.A, 0, t);
            }
            else if (Input.GetMouseButtonUp(1))
            {
                _solto = true;
                Pide_(2, m.A, 0, t);
            }
        }
        if (!Input.GetMouseButton(1))
            _bajo = -1;
    }

    private static bool Cerca(Aparato a, float d)
    {
        var y = LocalPlayer.Transform.position;
        return (a.X - y.x) * (a.X - y.x) + (a.Z - y.z) * (a.Z - y.z) < d * d;
    }

    private static void Pide_(byte op, Aparato a, byte con, float t)
    {
        _pidio = t;
        Inge.Pedir(Pide.Linea, a, w =>
        {
            w.Write(op);
            w.Write(con);
        }, b =>
        {
            int n = Inge.Numero(b);
            if (op == 1)
            {
                if (n > 0)
                {
                    _activa = (byte)n;
                    _destello = Time.unscaledTime;
                }
                else
                    Ruidos.Golpe("falta", .7f);
            }
            else if (op == 3)
                _activa = 0;
        });
    }

    /// <summary>Lo que pide un jugador, ya donde se decide. Devuelve la línea, o cuántas piezas.</summary>
    internal static int Atender(Aparato a, System.IO.BinaryReader r)
    {
        var m = Inge.M;
        byte op = r.ReadByte();
        void Cuenta(byte que, int n) => Inge.Contar(w =>
        {
            w.Write((byte)4);
            w.Write(que);
            w.Write(a.X);
            w.Write(a.Y + .5f);
            w.Write(a.Z);
            w.Write((ushort)n);
        });
        switch (op)
        {
            case 1:
                {
                    byte l = m.Pegar(a, r.ReadByte());
                    if (l > 0) Cuenta(1, m.DeLinea(l));
                    return l;
                }
            case 2:
                m.Despegar(a, false);
                Cuenta(2, 1);
                return 1;
            case 3:
                {
                    int n = m.Despegar(a, true);
                    Cuenta(2, n);
                    return n;
                }
            case 4:
                {
                    var p = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                    float g = r.ReadSingle();
                    var d = new Dictionary<ushort, float>();
                    for (int n = r.ReadUInt16(); n > 0; n--)
                    {
                        ushort k = r.ReadUInt16();
                        d[k] = Mathf.Clamp(r.ReadSingle(), -Baja, Baja);
                    }
                    return Mudar(a, p, g, d);
                }
        }
        return 0;
    }

    /// <summary>Se ve y se oye en todos los juegos.</summary>
    internal static void Pasa(byte que, Vector3 p, int n)
    {
        if ((p - LocalPlayer.Transform.position).sqrMagnitude > 3600)
            return;
        if (que == 1)
        {
            Ruidos.Golpe("soplete", 1f, p);
            Inge.Chispitas(p, 7);
        }
        else if (que == 2)
            Ruidos.Golpe("desvia", .9f, p);
        else
        {
            Ruidos.Golpe("encaja", 1f, p);
            Ruidos.Golpe("cae", .8f, p);
            Inge.Chispitas(p, 12);
        }
    }

    // ---------- verla encendida ----------
    private static readonly Dictionary<Tipo, Mesh> _mallas = new();
    private static readonly Dictionary<ushort, GameObject> _luces = new();
    private static GameObject _raizLuz;
    private static float _proxLuz;
    private static Material _azul, _rojo, _pega;

    private static Material Tinta(Color c, float tapa)
    {
        var a = new Material(Shader.Find("HDRP/Unlit")) { name = "LineaTinta", hideFlags = HideFlags.DontUnloadUnusedAsset, renderQueue = 3000 };
        a.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        a.EnableKeyword("_EMISSIVE_COLOR_MAP");
        a.SetOverrideTag("RenderType", "Transparent");
        foreach (var (k, x) in new (string, float)[] { ("_SurfaceType", 1), ("_BlendMode", 0), ("_SrcBlend", 1), ("_DstBlend", 10), ("_AlphaSrcBlend", 1), ("_AlphaDstBlend", 10), ("_ZWrite", 0), ("_TransparentZWrite", 0), ("_ZTestTransparent", 4), ("_ZTestDepthEqualForOpaque", 4), ("_CullMode", 2), ("_CullModeForward", 2), ("_EnableFogOnTransparent", 0), ("_EmissiveExposureWeight", 0) }) a.SetFloat(k, x);
        foreach (var k in new[] { "ShadowCaster", "DistortionVectors", "MOTIONVECTORS", "TransparentDepthPrepass", "TransparentDepthPostpass", "TransparentBackface" })
            a.SetShaderPassEnabled(k, false);
        a.SetTexture("_UnlitColorMap", Texture2D.whiteTexture);
        a.SetTexture("_EmissiveColorMap", Texture2D.whiteTexture);
        Color_(a, c, tapa);
        return a;
    }

    private static void Color_(Material a, Color c, float tapa)
    {
        a.SetColor("_UnlitColor", new Color(0, 0, 0, tapa));
        a.SetColor("_EmissiveColor", c * tapa);
    }

    private static readonly Color Azul = new(.55f, .75f, 2.6f), Rojo = new(2.6f, .30f, .22f), Lila = new(.95f, .62f, 2.6f);

    private static void Materiales()
    {
        if (_azul != null)
            return;
        _azul = Tinta(Azul, .42f);
        _rojo = Tinta(Rojo, .50f);
        _pega = Tinta(Lila, .26f);
    }

    /// <summary>Toda la pieza en una sola malla, un poco más gorda para que quede por fuera de la de verdad.</summary>
    private static Mesh Malla(Tipo t)
    {
        if (_mallas.TryGetValue(t, out var m) && m != null)
            return m;
        m = new Mesh { name = "Linea_" + t, hideFlags = HideFlags.DontUnloadUnusedAsset };
        var v = new List<Vector3>();
        var n = new List<Vector3>();
        var q = new List<int>();
        var ver = Obra.Forma(t);
        var inv = ver.parent.worldToLocalMatrix;
        foreach (var f in ver.GetComponentsInChildren<MeshFilter>(true))
        {
            var r = f.GetComponent<MeshRenderer>();
            if (f.sharedMesh == null || r == null || !r.enabled || !f.sharedMesh.isReadable)
                continue;
            bool ve = true;
            for (var x = f.transform; x != null && x != ver; x = x.parent)
                ve &= x.gameObject.activeSelf;
            if (!ve)
                continue;
            var k = inv * f.transform.localToWorldMatrix;
            int de = v.Count;
            Vector3[] mv = f.sharedMesh.vertices, mn = f.sharedMesh.normals;
            int[] mt = f.sharedMesh.triangles;
            if (mn.Length != mv.Length)
                continue;
            bool vuelta = k.determinant < 0;
            for (int i = 0; i < mv.Length; i++)
            {
                var no = k.MultiplyVector(mn[i]).normalized;
                v.Add(k.MultiplyPoint3x4(mv[i]) + no * .007f);
                n.Add(no);
            }
            for (int i = 0; i + 2 < mt.Length; i += 3)
            {
                q.Add(de + mt[i]);
                q.Add(de + mt[vuelta ? i + 2 : i + 1]);
                q.Add(de + mt[vuelta ? i + 1 : i + 2]);
            }
        }
        if (v.Count > 65000)
            m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        m.vertices = v.ToArray();
        m.normals = n.ToArray();
        m.triangles = q.ToArray();
        m.RecalculateBounds();
        m.UploadMeshData(true);
        return _mallas[t] = m;
    }

    private static GameObject Copia(Tipo t, Transform padre, Material m)
    {
        var g = new GameObject(t.ToString());
        g.transform.SetParent(padre, false);
        g.AddComponent<MeshFilter>().sharedMesh = Malla(t);
        var r = g.AddComponent<MeshRenderer>();
        r.sharedMaterial = m;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
        return g;
    }

    private static void Apagar()
    {
        foreach (var g in _luces.Values)
            if (g != null)
                UnityEngine.Object.Destroy(g);
        _luces.Clear();
    }

    private static void Encender(float t)
    {
        Materiales();
        float b = Mathf.Clamp01(1 - (t - _destello) / .7f);
        Color_(_pega, Lila * (1 + b * 2.2f), .26f + b * .34f);
        if (t < _proxLuz)
            return;
        _proxLuz = t + .15f;
        if (_raizLuz == null)
        {
            _raizLuz = new GameObject("IngenieriaLinea");
            _luces.Clear();
        }
        byte cual = _activa != 0 ? _activa : Ventana.Mira != null ? Ventana.Mira.A.Linea : (byte)0;
        var hay = new HashSet<ushort>();
        if (cual != 0)
            foreach (var a in Inge.M.L)
            {
                if (a.Linea != cual || a.Fuera || !Cerca(a, 45f))
                    continue;
                hay.Add(a.Num);
                if (!_luces.TryGetValue(a.Num, out var g) || g == null)
                    _luces[a.Num] = g = Copia(a.Tipo, _raizLuz.transform, _pega);
                g.transform.SetPositionAndRotation(new Vector3(a.X, a.Y, a.Z), Quaternion.Euler(0, a.Giro, 0));
            }
        foreach (var k in _luces.Keys.Where(k => !hay.Contains(k)).ToList())
        {
            if (_luces[k] != null)
                UnityEngine.Object.Destroy(_luces[k]);
            _luces.Remove(k);
        }
    }

    // ---------- llevarla ----------
    private sealed class Va
    {
        internal Aparato A;
        internal Vector3 D;
        internal float G, Libre, Piso, Asienta;
        internal bool Toca, Bien, Firme;
        internal GameObject V;
        internal MeshRenderer R;
    }

    private static readonly List<Va> _v = new();
    private static readonly HashSet<IntPtr> _mias = new();
    private static Aparato _eje;
    private static Transform _raiz;
    private static float _giro, _alto, _proxVe, _desde;
    private static Vector3 _en;
    private static bool _vale, _hayPiso;
    private static string _porque;
    private static bool _guardo;

    internal static void Levantar(Aparato a)
    {
        var l = Inge.M.L.Where(x => x.Linea == a.Linea && !x.Fuera).ToList();
        if (l.Count == 0)
            return;
        Materiales();
        Apagar();
        _mias.Clear();
        foreach (var p in Puesta.Todas)
            if (p != null && p.A != null && p.A.Linea == a.Linea)
                _mias.Add(p.transform.Pointer);
        _eje = a;
        _giro = 0;
        _alto = 0;
        _proxVe = 0;
        _vale = false;
        _desde = Time.unscaledTime;
        _raiz = new GameObject("IngenieriaLineaVa").transform;
        _raiz.position = new Vector3(a.X, a.Y, a.Z);
        var o = new Vector3(a.X, a.Y, a.Z);
        foreach (var x in l)
        {
            var v = new Va { A = x, D = new Vector3(x.X, x.Y, x.Z) - o, G = x.Giro, Firme = x.EsCinta || x.EsMaquina };
            v.Libre = Suelo(new Vector3(x.X, x.Y + 1f, x.Z), 5f, out float s) ? x.Y - s : 0;
            v.V = Copia(x.Tipo, _raiz, _rojo);
            v.V.transform.localPosition = v.D;
            v.V.transform.localRotation = Quaternion.Euler(0, x.Giro, 0);
            v.R = v.V.GetComponent<MeshRenderer>();
            _v.Add(v);
        }
        if (!_v.Any(v => v.Firme))
            foreach (var v in _v)
                v.Firme = true;
        // con un arma en la mano, el clic que la pone también la usaría
        _guardo = !Soplete.EnMano;
        try
        {
            if (_guardo)
                LocalPlayer.Inventory.StashHeldItems(true, false);
        }
        catch { }
        Ruidos.Golpe("toma", 1f);
        _activa = a.Linea;
    }

    /// <summary>Lo mismo con una que todavía no existe: sale de un plano guardado.</summary>
    internal static void Traer(List<Parte> l)
    {
        Materiales();
        Apagar();
        _mias.Clear();
        _plano = true;
        _eje = new Aparato();
        _giro = 0;
        _alto = 0;
        _proxVe = 0;
        _vale = false;
        _desde = Time.unscaledTime;
        _raiz = new GameObject("IngenieriaLineaVa").transform;
        foreach (var p in l)
        {
            var v = new Va { A = new Aparato { Tipo = p.T, Num = (ushort)_v.Count }, D = p.P, G = p.G, Libre = p.Libre };
            v.Firme = v.A.EsCinta || v.A.EsMaquina;
            v.V = Copia(p.T, _raiz, _rojo);
            v.V.transform.localPosition = v.D;
            v.V.transform.localRotation = Quaternion.Euler(0, p.G, 0);
            v.R = v.V.GetComponent<MeshRenderer>();
            _v.Add(v);
        }
        if (!_v.Any(v => v.Firme))
            foreach (var v in _v)
                v.Firme = true;
        _guardo = !Soplete.EnMano;
        try
        {
            if (_guardo)
                LocalPlayer.Inventory.StashHeldItems(true, false);
        }
        catch { }
        Ruidos.Golpe("toma", 1f);
    }

    private static bool _plano;

    internal static void Cancelar(bool suena)
    {
        if (_v.Count == 0)
            return;
        if (_plano)
        {
            _plano = false;
            Repetir.Suelta();
        }
        _v.Clear();
        _mias.Clear();
        _eje = null;
        if (_raiz != null)
            UnityEngine.Object.Destroy(_raiz.gameObject);
        _raiz = null;
        if (suena)
            Ruidos.Golpe("desvia", .8f);
        if (_guardo)
        {
            _guardo = false;
            try
            {
                LocalPlayer.Inventory.EquipPreviouslyHeldItems();
            }
            catch { }
        }
    }

    private static bool EsMia(Transform t)
    {
        for (; t != null; t = t.parent)
            if (_mias.Contains(t.Pointer))
                return true;
        return false;
    }

    private static bool Cuenta(Collider c) =>
        c != null
        && !c.isTrigger
        && c.name != "Pusher"
        && c.transform.root.Pointer != LocalPlayer.Transform.root.Pointer
        && !EsMia(c.transform)
        && (c.attachedRigidbody == null || c.attachedRigidbody.isKinematic);

    private static bool Rayo(Vector3 de, Vector3 d, float largo, bool piso, out Vector3 p)
    {
        p = default;
        float m = float.MaxValue;
        foreach (var h in Physics.RaycastAll(de, d, largo, ~0, QueryTriggerInteraction.Ignore))
        {
            if (h.distance >= m || piso && h.normal.y < .55f)
                continue;
            if (!Cuenta(h.collider) || h.collider.GetComponentInParent<Puesta>() != null)
                continue;
            m = h.distance;
            p = h.point;
        }
        return m < float.MaxValue;
    }

    internal static bool Suelo(Vector3 de, float largo, out float y)
    {
        bool si = Rayo(de, Vector3.down, largo, true, out var p);
        y = p.y;
        return si;
    }

    private static void Llevar(float t, bool libre)
    {
        if (!_plano && !Inge.M.L.Contains(_eje))
        {
            var n = Inge.M.Por(_eje.Num);
            if (n == null || n.Linea == 0)
            {
                Cancelar(true);
                return;
            }
            _eje = n;
            foreach (var v in _v)
                v.A = Inge.M.Por(v.A.Num) ?? v.A;
        }     // al invitado le llega la lista nueva a cada cambio
        if (libre)
        {
            float r = Input.mouseScrollDelta.y;
            if (Mathf.Abs(r) > .01f)
            {
                _giro = Mathf.Repeat(_giro + Mathf.Sign(r) * Paso_, 360);
                _proxVe = 0;
                Ruidos.Golpe("paso", .5f);
            }
        }
        var c = LocalPlayer.MainCamTr;
        var antes = _en;
        _hayPiso = Rayo(c.position, c.forward, Alcance, false, out var p);
        if (_hayPiso && Suelo(p + Vector3.up * .3f, 3f, out float y0))
            p.y = y0;
        else if (!_hayPiso)
        {
            p = c.position + c.forward * (Alcance * .7f);
            _hayPiso = Suelo(p + Vector3.up * 1.5f, 14f, out float y);
            if (_hayPiso)
                p.y = y;
        }
        _en = p;
        var q = Quaternion.Euler(0, _giro, 0);
        if (t >= _proxVe)
        {
            _proxVe = t + .09f;
            Ver(q);
        }
        _raiz.SetPositionAndRotation(new Vector3(_en.x, _en.y + _alto, _en.z), q);
        if (!libre || t - _desde < .35f)
            return;
        if (Input.GetMouseButtonDown(1))
        {
            Cancelar(true);
            return;
        }
        if (Input.GetMouseButtonDown(0) || _clic)
        {
            _clic = false;
            if (!_vale)
            {
                Ruidos.Golpe("falta", .8f);
                return;
            }
            var a = _eje;
            var en = _raiz.position;
            float g = _giro;
            var baja = _v.Where(v => v.Asienta != 0).Select(v => (v.A.Num, v.Asienta)).ToList();
            if (_plano)
            {
                Repetir.Poner(en, g, baja.Select(x => ((int)x.Num, x.Asienta)).ToList());
                Cancelar(false);
                return;
            }
            if (_enMano)
                Soplete.Prender(1f);
            Inge.Pedir(Pide.Linea, a, w =>
            {
                w.Write((byte)4);
                w.Write(en.x);
                w.Write(en.y);
                w.Write(en.z);
                w.Write(g);
                w.Write((ushort)baja.Count);
                foreach (var (n, y) in baja)
                {
                    w.Write(n);
                    w.Write(y);
                }
            }, b =>
            {
                int n = Inge.Numero(b);
                Inge.Avisar(n > 0
    ? Chino ? $"生产线已移动：{n} 个部件。" : T($"Línea movida: {n} piezas.", $"Line moved: {n} pieces.")
    : T("No se pudo mover la línea. Sigue donde estaba.", "The line could not be moved. It is still where it was.", "无法移动生产线。它仍在原处。"), 4f);
            });
            _pidio = t;
            Cancelar(false);
        }
    }

    /// <summary>Las cintas y las máquinas van todas a una altura y alargan sus patas hasta el piso; los almacenes, estantes y generadores se asienta cada uno en su suelo, sin alejarse tanto que la cinta no los alcance. Dice cuáles no caben.</summary>
    private static void Ver(Quaternion q)
    {
        float min = float.MinValue;
        foreach (var v in _v)
        {
            var p = _en + q * v.D;
            v.Toca = Suelo(new Vector3(p.x, _en.y + v.D.y + 2.6f, p.z), 9f, out v.Piso);
            if (v.Toca && v.Firme && !Obra.EnPared(v.A.Tipo))
                min = Mathf.Max(min, v.Piso - _en.y - v.D.y - Entierra + Mathf.Min(0, v.Libre));
        }
        _alto = min == float.MinValue ? 0 : min;
        int aire = 0, choca = 0;
        foreach (var v in _v)
        {
            bool pared = Obra.EnPared(v.A.Tipo);
            var p = _en + q * v.D + Vector3.up * _alto;
            v.Asienta = v.Firme || pared || !v.Toca ? 0 : Mathf.Clamp(v.Piso + v.Libre - p.y, -Baja, Baja);
            p.y += v.Asienta;
            v.V.transform.localPosition = v.D + Vector3.up * v.Asienta;
            float alto = p.y - v.Piso, tope = Mathf.Max(0, v.Libre) + (v.A.EsCinta || v.A.EsMaquina ? 1.3f : .3f);
            bool ok = v.Toca;
            if (!ok || alto > tope)
            {
                ok = false;
                aire++;
            }
            else if (alto < -.45f && !pared)
            {
                ok = false;
                choca++;
                _conQue = "suelo";
            }
            if (ok && !pared && Obra.Cajas.TryGetValue(v.A.Tipo, out var caja))
            {
                var half = caja / 2 - new Vector3(.07f, 0, .07f);
                half.y = Mathf.Max(.05f, (caja.y - .24f) / 2);
                foreach (var c in Physics.OverlapBox(p + Vector3.up * (.20f + half.y), half, Quaternion.Euler(0, v.G + _giro, 0), ~0, QueryTriggerInteraction.Ignore))
                    if (c.GetIl2CppType().Name != "TerrainCollider" && Cuenta(c))
                    {
                        ok = false;
                        choca++;
                        _conQue = c.name + "<" + c.transform.root.name;
                        break;
                    }
            }
            v.Bien = ok;
            var m = ok ? _azul : _rojo;
            if (v.R.sharedMaterial != m) v.R.sharedMaterial = m;
        }
        _vale = _hayPiso && aire + choca == 0;
        _porque = _vale ? null
        : !_hayPiso ? T("Mira al piso donde la quieres", "Look at the ground where you want it", "看向想放置的地面")
        : choca > 0 ? Chino ? $"{choca} 个部件与其他物体相撞" : T($"{choca} chocan con algo", $"{choca} hit something")
        : Chino ? $"{aire} 个部件悬空：地面不平"
        : T($"{aire} quedan en el aire: el piso no es parejo", $"{aire} hang in the air: uneven ground");
    }

    private static string _conQue;
    private static bool _clic;

    // ---------- mudarla (solo quien aloja) ----------
    internal static int Mudar(Aparato a, Vector3 en, float giro, Dictionary<ushort, float> baja = null)
    {
        if (Mudando || a.Linea == 0 || float.IsNaN(en.x + en.y + en.z + giro))
            return 0;
        var por = new Dictionary<Aparato, Puesta>();
        foreach (var p in Puesta.Todas)
            if (p != null && p.A != null && p.A.Linea == a.Linea)
                por[p.A] = p;
        var l = Inge.M.L.Where(x => x.Linea == a.Linea && por.ContainsKey(x)).ToList();
        if (l.Count == 0 || !por.ContainsKey(a))
            return 0;
        var q = Quaternion.Euler(0, giro, 0);
        var o = new Vector3(a.X, a.Y, a.Z);
        var va = l.Select(x =>
        {
            var p = en + q * (new Vector3(x.X, x.Y, x.Z) - o);
            if (baja != null && baja.TryGetValue(x.Num, out float d))
                p.y += d;
            return (x, p.x, p.y, p.z, Mathf.Repeat(x.Giro + giro, 360));
        }).ToList();
        Mudando = true;
        Inge.M.MudarJuntos(va);
        Lleva_(l.Select(x => (x, por[x])).ToList(), en).RunCoro();
        return l.Count;
    }

    /// <summary>Unas pocas por cuadro: se arma la pieza en su sitio nuevo y se quita la vieja. Lo de adentro no se toca: vive en el motor.</summary>
    private static IEnumerator Lleva_(List<(Aparato A, Puesta P)> l, Vector3 en)
    {
        int k = 0;
        foreach (var (a, p) in l)
        {
            bool mal = false;
            try
            {
                Una(a, p);
            }
            catch (Exception ex)
            {
                mal = true;
                RLog.Error("[Inge] mudar línea: " + ex);
            }
            if (mal)
            {
                try
                {
                    var t = p.transform;
                    Inge.M.MudarJuntos(new() { (a, t.position.x, t.position.y, t.position.z, t.eulerAngles.y) });
                }
                catch { }
            }
            if (++k % 3 == 0)
                yield return null;
            if (!Inge.Activo)
            {
                Mudando = false;
                yield break;
            }
        }
        Inge.Contar(w =>
        {
            w.Write((byte)4);
            w.Write((byte)3);
            w.Write(en.x);
            w.Write(en.y + .5f);
            w.Write(en.z);
            w.Write((ushort)l.Count);
        });
        float hasta = Time.unscaledTime + 1f;
        while (Time.unscaledTime < hasta)
            yield return null;
        Mudando = false;
        Inge.M.Enlaces();
    }

    private static void Una(Aparato a, Puesta p)
    {
        var viejo = p.gameObject;
        if (a.Tipo == Tipo.Fundidora && viejo.GetComponent<Minerales.Puesta>()?.H is { } h)
            Minerales.Minas.M.MudarHorno(h, a.X, a.Y, a.Z);
        var r = ConstructionTools.GetRecipe(Obra.Id(a.Tipo));
        StructureCraftingSystem._instance.PlaceStructureNode(r, new Vector3(a.X, a.Y, a.Z), Quaternion.Euler(0, a.Giro, 0), false, default, true, false, null);
        var e = viejo.GetComponent<BoltEntity>();
        if (BoltNetwork.isRunning && e != null && e.isAttached)
            BoltNetwork.Destroy(viejo);
        else
            UnityEngine.Object.Destroy(viejo);
    }

    // ---------- lo que se lee ----------
    /// <summary>Abajo y al centro, con dos o tres renglones: no tapa lo que se está mirando.</summary>
    internal static void Dibuja(float an, float al)
    {
        string clic = T("Clic", "Click", "左键"), der = T("Clic derecho", "Right click", "右键");
        string tit, est = null;
        Color tono = Celeste;
        var h = new List<(string K, string Q)>();
        if (Lleva)
        {
            tit = Chino
                ? $"生产线 · {_v.Count} 个部件"
                : T($"Línea · {_v.Count} piezas", $"Line · {_v.Count} pieces");
            est = !_vale ? _porque : _plano ? Repetir.Dice() : T("Aquí cabe", "It fits here", "可以放在这里");
            tono = _vale ? Celeste : Lienzo.Rojo;
            h.Add((clic, T("ponerla", "place it", "放置")));
            h.Add((T("Rueda", "Wheel", "滚轮"), T("girarla", "turn it", "旋转")));
            h.Add((der, _plano
            ? T("cancelar", "cancel", "取消")
            : T("dejarla donde estaba", "leave it where it was", "留在原处")));
        }
        else
        {
            var a = Ventana.Mira?.A;
            int n = _activa == 0 ? 0 : Inge.M.DeLinea(_activa);
            tit = n > 0
            ? Chino ? $"喷枪 · 已粘 {n} 个部件" : T($"Soplete · {n} piezas pegadas", $"Blowtorch · {n} pieces glued")
            : Soplete.Nombre;
            if (a == null)
            {
                est = n > 0
                ? T("Mira otra pieza para sumarla", "Look at another piece to add it", "看向其他部件以添加")
                : T("Mira una cinta o una máquina", "Look at a belt or a machine", "看向传送带或机器");
                if (n > 0)
                    h.Add((der, T("terminar", "finish", "完成")));
            }
            else if (a.Linea == 0)
                h.Add((clic, _activa != 0 ? T("sumar a esta línea", "add to this line", "加入这条生产线")
                : a.EsCinta || a.Guarda ? T("pegar toda la línea", "glue the whole line", "粘合整条生产线")
                : T("pegar esta pieza", "glue this piece", "粘合此部件")));
            else if (_activa != 0 && _activa != a.Linea)
                h.Add((clic, T("unir las dos líneas", "join both lines", "合并两条生产线")));
            else
            {
                if (n == 0)
                    h.Add((clic, T("escoger esta línea", "choose this line", "选择这条生产线")));
                h.Add((T("Sostén C", "Hold C", "按住 C"), T("mover la línea", "move the line", "移动生产线")));
                h.Add((der, T("soltar la pieza; sostenido, todas", "free this piece; hold for all", "松开此部件；按住则全部")));
            }
        }
        const float w = 400;
        float hh = 42 + (est != null ? 22 : 0) + h.Count * 23 + 6, x = (an - w) / 2, y = al - hh - 172;
        Caja(new Rect(x, y, w, hh), new Color(.040f, .046f, .086f, .80f));
        Caja(new Rect(x, y, w, 2), tono);
        DiS(new Rect(x + 16, y + 6, w - 32, 30), tit, Nombre, Color.white);
        y += 38;
        if (est != null)
        {
            DiS(new Rect(x + 16, y, w - 32, 20), est, Texto, tono);
            y += 22;
        }
        foreach (var (k, q) in h)
        {
            DiS(new Rect(x + 16, y, 100, 22), k, Texto, Celeste);
            DiS(new Rect(x + 122, y, w - 134, 22), q, Texto, Claro);
            y += 23;
        }
    }

    private static readonly Color Celeste = new(.52f, .70f, 1f);
#if PRUEBA
    internal static string Orden(string[] a)
    {
        float F(int i, float d = 0) => a.Length > i ? Ordenes.F(a[i]) : d;
        Aparato X() => Inge.M.Por(ushort.Parse(a[2]));
        switch (a[1])
        {
            case "pega":
                Pide_(1, X(), a.Length > 3 ? byte.Parse(a[3]) : (byte)0, Time.unscaledTime);
                break;
            case "suelta":
                Pide_(2, X(), 0, Time.unscaledTime);
                break;
            case "todo":
                Pide_(3, X(), 0, Time.unscaledTime);
                break;
            case "levanta":
                Levantar(X());
                break;
            case "cancela":
                Cancelar(true);
                break;
            case "c":
                {
                    var l = Resources.FindObjectsOfTypeAll<PlayerRelocateScrewStructureAction>();
                    var p = Puesta.Todas.First(z => z != null && z.A == X());
                    if (l.Length == 0)
                        return "sin acción";
                    var act = l[0];
                    act._targetStructure = p.GetComponent<ScrewStructure>().Cast<IScrewStructure>();
                    act.OnDismantle(default);
                    break;
                }
            case "mueve":
                {
                    var x = X();
                    return "van " + Mudar(x, new Vector3(F(3), F(4) == 0 ? x.Y : F(4), F(5)), F(6));
                }
            case "mano":
                Soplete.ManoP = new(F(2), F(3), F(4));
                Soplete.ManoR = new(F(5), F(6), F(7));
                if (Soplete.Pieza != null)
                {
                    Soplete.Pieza.parent.localPosition = Soplete.ManoP;
                    Soplete.Pieza.parent.localEulerAngles = Soplete.ManoR;
                }
                break;
            case "llama":
                Soplete.Prender(F(2, 5));
                break;
            case "pon":
                {
                    if (!_vale)
                        return "no cabe: " + _porque + " " + _conQue;
                    _clic = true;
                    break;
                }
            case "gira":
                _giro = Mathf.Repeat(_giro + F(2), 360);
                break;
        }
        return $"en mano {_enMano} activa {_activa} lleva {_v.Count} vale {_vale} porque {_porque} con {_conQue} alto {_alto:F2} mudando {Mudando} luces {_luces.Count} aire {string.Join(" ", _v.Where(v => !v.Bien).Select(v => $"{v.A.Tipo}{v.A.Num}:{(v.Toca ? (_en.y + v.D.y + _alto + v.Asienta - v.Piso).ToString("F2") : "sin piso")}/{v.Libre:F2}"))} líneas {string.Join(" ", Inge.M.L.Where(x => x.Linea > 0).GroupBy(x => x.Linea).Select(g => g.Key + "=" + g.Count()))} pieza {Soplete.Pieza?.parent?.name}/{Soplete.Pieza?.name}";
    }
#endif
}
