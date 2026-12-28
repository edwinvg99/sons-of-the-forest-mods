// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved. No copiar, resubir ni usar para entrenar IA / Do not copy, re-upload or use to train AI.
// "¡Tráelo!": Alt + P mirando algo del suelo (o sin mirar nada: las flechas que quedaron regadas).
// Corre, lo recoge con la misma función del juego que usa la tecla E (así queda en tu inventario y desaparece para los dos) y vuelve con él en la boca.
using System;
using System.Collections.Generic;
using System.Linq;
using RedLoader;
using Sons.Gameplay;
using Sons.Items.Core;
using TheForest.Utils;
using UnityEngine;
using static Comun.Idioma;
using Random = UnityEngine.Random;

namespace DogCompanion;

/// <summary>Copias de los objetos del juego (solo la forma) para llevarlos en la boca.</summary>
internal static class Cosas
{
    internal static string Fallo = "";

    /// <summary>La forma de un objeto sin tener uno a mano (para ver lo que trae la perra del otro). El juego la carga por su cuenta y puede tardar unos cuadros: por eso después hay que Acomodar.</summary>
    internal static GameObject DeId(int id)
    {
        if (id == 0) return null;
        try
        {
            var d = ItemDatabaseManager.ItemById(id);
            if (d == null) return null;
            foreach (var p in new[] { d.PickupPrefab, d.PropPrefab, d.HeldPrefab })
            {
                if (p == null)
                    continue;
                var r = p.GetComponentInChildren<ItemRenderable>(true);
                if (r == null || r.transform == p)
                {
                    var c = Copia(p);
                    if (c != null)
                        return c;
                    continue;
                }
                var caja = new GameObject("CandyTrae");
                var giro = new GameObject("porAcomodar");
                giro.transform.SetParent(caja.transform, false);
                UnityEngine.Object.Instantiate(r.gameObject, giro.transform, false).SetActive(true);
                return caja;      // solo la pieza que dibuja: ni física ni red
            }
        }
        catch (Exception ex) { Fallo = ex.Message; }
        return null;
    }

    /// <summary>Cuando ya cargó la forma, la centra y la atraviesa en la boca. Devuelve true si no queda nada por hacer.</summary>
    internal static bool Acomodar(GameObject caja)
    {
        if (caja == null) return true;
        var g = caja.transform.Find("porAcomodar");
        if (g == null) return true;
        try
        {
            Vector3 a = Vector3.one * 1e9f, b = -a;
            int n = 0;
            foreach (var mf in g.GetComponentsInChildren<MeshFilter>(false))
            {
                var m = mf.sharedMesh;
                var r = mf.GetComponent<MeshRenderer>();
                if (m == null || r == null)
                    continue;
                n++;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                var c = m.bounds;
                for (int k = 0; k < 8; k++)
                {
                    var e = g.InverseTransformPoint(mf.transform.TransformPoint(c.center + Vector3.Scale(c.extents, new Vector3((k & 1) * 2 - 1, (k & 2) - 1, (k & 4) / 2 - 1))));
                    a = Vector3.Min(a, e);
                    b = Vector3.Max(b, e);
                }
            }
            if (n == 0)
                return false;
            foreach (var c in g.GetComponentsInChildren<Collider>(true))
                c.enabled = false;
            Centrar(g, a, b);
            g.name = "lista";
        }
        catch (Exception ex)
        {
            Fallo = ex.Message;
            g.name = "falló";
        }
        return true;
    }

    private static void Centrar(Transform g, Vector3 a, Vector3 b)
    {
        Vector3 t = b - a, eje = t.x >= t.y && t.x >= t.z ? Vector3.right : t.y >= t.z ? Vector3.up : Vector3.forward;
        float largo = Mathf.Max(t.x, Mathf.Max(t.y, t.z)), esc = largo > 0.8f ? 0.8f / largo : 1f;
        var giro = Quaternion.FromToRotation(eje, Vector3.right);
        g.localRotation = giro;
        g.localScale = Vector3.one * esc;
        g.localPosition = -(giro * ((a + b) * 0.5f * esc));
    }

    internal static GameObject Copia(Transform raiz)
    {
        try
        {
            var lista = new List<Renderer>();
            var lod = raiz.GetComponentInChildren<LODGroup>(true);
            if (lod != null)
            {
                var l = lod.GetLODs();
                if (l.Length > 0)
                    foreach (var r in l[0].renderers)
                        if (r != null)
                            lista.Add(r);
            }
            if (lista.Count == 0) foreach (var r in raiz.GetComponentsInChildren<MeshRenderer>(false)) lista.Add(r);
            if (lista.Count == 0) foreach (var r in raiz.GetComponentsInChildren<MeshRenderer>(true)) lista.Add(r);
            var g = new GameObject("CandyTrae");
            Vector3 a = Vector3.one * 1e9f, b = -a;
            int n = 0;
            foreach (var r in lista)
            {
                var mf = r.GetComponent<MeshFilter>();
                var m = mf != null ? mf.sharedMesh : null;
                if (m == null || n >= 8)
                    continue;
                n++;
                var h = new GameObject("p");
                h.transform.SetParent(g.transform, false);
                h.transform.localPosition = raiz.InverseTransformPoint(r.transform.position);
                h.transform.localRotation = Quaternion.Inverse(raiz.rotation) * r.transform.rotation;
                h.transform.localScale = r.transform.lossyScale;
                h.AddComponent<MeshFilter>().sharedMesh = m;
                var mr = h.AddComponent<MeshRenderer>();
                mr.sharedMaterials = r.sharedMaterials;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                var c = m.bounds;
                for (int k = 0; k < 8; k++)
                {
                    var e = h.transform.localPosition + h.transform.localRotation * Vector3.Scale(h.transform.localScale, c.center + Vector3.Scale(c.extents, new Vector3((k & 1) * 2 - 1, (k & 2) - 1, (k & 4) / 2 - 1)));
                    a = Vector3.Min(a, e);
                    b = Vector3.Max(b, e);
                }
            }
            if (n == 0)
            {
                UnityEngine.Object.Destroy(g);
                return null;
            }
            // centrado en la boca y atravesado: lo más largo queda de lado a lado
            var caja = new GameObject("CandyTrae");
            g.transform.SetParent(caja.transform, false);
            Centrar(g.transform, a, b);
            return caja;
        }
        catch (Exception ex)
        {
            Fallo = ex.Message;
            return null;
        }
    }

    internal static void Morder(GameObject cosa, Transform boca)
    {
        if (cosa == null)
            return;
        cosa.transform.SetParent(boca, false);
        cosa.transform.localPosition = new Vector3(0f, -0.015f, 0.125f);
        cosa.transform.localRotation = Quaternion.identity;
    }

    private static readonly Dictionary<int, bool> _flecha = new();

    internal static bool EsFlecha(int id)
    {
        if (_flecha.TryGetValue(id, out bool f))
            return f;
        string n = "";
        try
        {
            n = ItemDatabaseManager.ItemById(id)?._name ?? "";
        }
        catch { }
        return _flecha[id] = n.IndexOf("arrow", StringComparison.OrdinalIgnoreCase) >= 0
            || n.IndexOf("crossbowammo", StringComparison.OrdinalIgnoreCase) >= 0
            || n.IndexOf("bolt", StringComparison.OrdinalIgnoreCase) >= 0;
    }

    internal static string Nombre(PickUp p)
    {
        ItemData d = null;
        try
        {
            d = p.GetItemData() ?? ItemDatabaseManager.ItemById(p._itemId);
        }
        catch { }
        string t = null;
        try
        {
            t = d?.UiData?.GetTitleLocalized();
        }
        catch { }
        return string.IsNullOrWhiteSpace(t) ? d?._name ?? T("eso", "that") : t.ToLower();
    }
}

public partial class Compania
{
    private enum Encargo { Nada, Va, Recoge, Vuelve }
    private Encargo _encargo;
    private readonly List<PickUp> _porTraer = new();
    private PickUp _cosa;
    private float _cosaHasta, _recogeEn;
    private int _traidos, _noAlcanza, _idBoca;
    private string _nombreCosa;
    private GameObject _enBoca;
    private bool _lleno, _directo;
    private float _proxSalto, _menosFalta, _acercoEn;      // _directo: va derecho, sin rodear, para saltar a una repisa
    private const float AlcanceVista = 45f;

    private void DejarEncargo()
    {
        _encargo = Encargo.Nada;
        _porTraer.Clear();
        _cosa = null;
        Soltar();
    }

    private void Soltar()
    {
        if (_enBoca != null) Destroy(_enBoca);
        _enBoca = null;
        _idBoca = 0;
    }

    [Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
    private static bool Sirve(PickUp p) =>
        p != null
        && p.gameObject.activeInHierarchy
        && !p._isCollected
        && !p._isBeingDestroyed
        && !p._forceDisabled
        && !p._infinite
        && !p._needsFullBodyInteraction
        && p._itemId > 0;

    private const int CapaObjetos = 28;
    private readonly List<PickUp> _hay = new();
    private readonly HashSet<IntPtr> _vistas = new();

    /// <summary>El objeto que estás mirando. Deja en _hay todo lo que se puede recoger alrededor (0,4 ms: solo mira la capa de objetos del juego).</summary>
    [Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
    private PickUp Mirado()
    {
        Vector3 ojo = _cam.transform.position, frente = _cam.transform.forward;
        PickUp mejor = null;
        float nota = 1f;
        _hay.Clear();
        _vistas.Clear();
        foreach (var c in Physics.OverlapSphere(ojo, AlcanceVista, 1 << CapaObjetos, QueryTriggerInteraction.Collide))
        {
            var p = c.GetComponentInParent<PickUp>();
            if (!Sirve(p) || !_vistas.Add(p.Pointer))
                continue;
            _hay.Add(p);
            Vector3 h = p.transform.position - ojo;
            float d = h.magnitude;
            float lado = Vector3.Cross(frente, h).magnitude, margen = 0.35f + d * 0.05f;
            if (Vector3.Dot(frente, h) <= 0f || lado / margen >= nota)
                continue;
            if (d > 2f
                && Physics.Raycast(ojo, h / d, out RaycastHit t, d - 0.7f, _mascara, QueryTriggerInteraction.Ignore)
                && !t.collider.transform.IsChildOf(p.transform))
                continue;      // tapado
            nota = lado / margen;
            mejor = p;
        }
        return mejor;
    }

    private string _pista;
    private float _proxPista;

    /// <summary>Con Alt sostenido dice qué traería.</summary>
    private void Pista()
    {
        if (!Input.GetKey(KeyCode.LeftAlt) || !Viva)
        {
            _pista = null;
            return;
        }
        if (Time.time < _proxPista)
            return;
        _proxPista = Time.time + 0.2f;
        var p = Mirado();
        int f = p == null ? _hay.Count(x => Cosas.EsFlecha(x._itemId)) : 0;
        _pista = p != null ? $"[{Comun.Manual.Tecla(Config.Tecla.Value)}] {Config.Nombre.Value}, {T("trae", "fetch")}: {Cosas.Nombre(p)}"
            : f > 0 ? $"[{Comun.Manual.Tecla(Config.Tecla.Value)}] {Config.Nombre.Value}, {T("busca las flechas", "find the arrows")} ({f})"
            : null;
    }

    /// <summary>Busca qué quieres que traiga: lo que miras (y lo igual que haya al lado) o, si no miras nada, las flechas cercanas.</summary>
    internal void Pedir()
    {
        string n = Config.Nombre.Value;
        if (EnCueva)
        {
            Avisar((Comun.Idioma.Chino
            ? $"{n} 不会进入洞穴。"
            : T($"{n} no entra a las cuevas.", $"{n} won't go into caves.")), 3f);
            return;
        }
        if (!_tiene || !Viva)
        {
            Avisar((Comun.Idioma.Chino
            ? $"先用 [{Comun.Manual.Tecla(Config.Tecla.Value)}] 呼唤 {n}。"
            : T($"Primero llama a {n} con [{Comun.Manual.Tecla(Config.Tecla.Value)}].", $"Call {n} first with [{Comun.Manual.Tecla(Config.Tecla.Value)}].")), 3f);
            return;
        }
        DejarEncargo();
        var mejor = Mirado();
        var todas = _hay;
        if (mejor != null)
        {
            int id = mejor._itemId;
            Vector3 c = mejor.transform.position;
            _porTraer.AddRange(todas.Where(p => p.Pointer != mejor.Pointer && p._itemId == id && Vector3.Distance(p.transform.position, c) < 3f).OrderBy(p => Vector3.Distance(p.transform.position, c)).Take(4));
            _porTraer.Insert(0, mejor);
        }
        else
            _porTraer.AddRange(todas.Where(p => Cosas.EsFlecha(p._itemId)).OrderBy(p => Vector3.Distance(p.transform.position, _pos)).Take(8));
        if (_porTraer.Count == 0)
        {
            Avisar(T("No hay nada que traer. Mira un objeto del suelo, o úsalo cuando haya flechas regadas.", "Nothing to fetch. Look at an item on the ground, or use it when there are arrows lying around."), 4f);
            return;
        }
        _traidos = _noAlcanza = 0;
        _lleno = false;
        _viniendo = false;
        _presa = null;
        _nombreCosa = Cosas.Nombre(_porTraer[0]);
        _son.Ladrar(1, 0.2f);
        Avisar(mejor != null
            ? (Comun.Idioma.Chino
            ? $"{n}，取来：{_nombreCosa}！"
            : T($"¡{n}, trae {_nombreCosa}!", $"{n}, fetch: {_nombreCosa}!"))
            : (Comun.Idioma.Chino
            ? $"{n}，去找箭！（{_porTraer.Count}）"
            : T($"¡{n}, busca las flechas! ({_porTraer.Count})", $"{n}, find the arrows! ({_porTraer.Count})")), 3f);
        Siguiente();
    }

    private void Siguiente()
    {
        _atascadaDesde = -1f;
        while (_porTraer.Count > 0 && !_lleno)
        {
            _cosa = _porTraer[0];
            _porTraer.RemoveAt(0);
            if (!Sirve(_cosa)) continue;
            if (LocalPlayer.Inventory.AmountOf(_cosa._itemId) >= LocalPlayer.Inventory.GetMaxAmountOf(_cosa._itemId))
            {
                _lleno = true;
                _nombreCosa = Cosas.Nombre(_cosa);
                break;
            }
            _encargo = Encargo.Va;
            _menosFalta = Plano(_cosa.transform.position - _pos).magnitude;
            _acercoEn = Time.time;
            _cosaHasta = Time.time + 10f + _menosFalta / 2.5f;
            return;
        }
        _cosa = null;
        _encargo = Encargo.Vuelve;
    }

    [Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
    private void Traer(Vector3 yo, float dist, ref Vector3 meta, ref float vel, ref float? encara, ref Postura postura, ref Vector3? mira)
    {
        float ya = Time.time;
        _paseando = false;
        _posturaHasta = ya + 2f;
        if (_enBoca != null) Cosas.Acomodar(_enBoca);
        if (_encargo is Encargo.Va or Encargo.Recoge && !Sirve(_cosa))
        {
            Siguiente();
            return;
        }      // otro lo recogió
        if (_encargo == Encargo.Va)
        {
            Vector3 p = _cosa.transform.position;
            float falta = Plano(p - _pos).magnitude;
            mira = p;
            bool alto = Mathf.Abs(p.y - _pos.y) > 1.5f;
            if ((falta < 0.75f || (falta < 1.35f && ya < _rodeaHasta + 0.3f)) && !alto)      // clavado en un tronco: lo alcanza desde el lado
            {
                _encargo = Encargo.Recoge;
                _recogeEn = ya + 0.55f;
                Soltar();
            }
            else if (ya > _cosaHasta || ya - _acercoEn > 5f || (falta < 0.75f && alto && !_enAire && ya > _proxSalto))
            {
                _noAlcanza++;
                Siguiente();
            }
            else
            {
                meta = p;
                vel = falta > 7f ? 7.5f : falta > 2.5f ? 3.6f : 1.4f;
                if (falta < _menosFalta - 0.4f)
                {
                    _menosFalta = falta;
                    _acercoEn = ya;
                }
                float sube = p.y - _pos.y;
                _directo = _enAire || (falta < 4f && sube > 0.6f && sube < 2.6f);
                if (_directo
                    && !_enAire
                    && !_nada
                    && ya > _proxSalto
                    && Mathf.Abs(Mathf.DeltaAngle(_yaw, HaciaYaw(p - _pos))) < 30f
                    && Bloqueada(Quaternion.Euler(0f, _yaw, 0f) * Vector3.forward, 0.9f, out _))
                {
                    _proxSalto = ya + 1.6f;
                    _enAire = true;
                    _vy = Mathf.Sqrt(2f * 16f * (sube + 0.45f));
                    _acercoEn = Mathf.Max(_acercoEn, ya - 3f);
                }
                if (_enAire) vel = 3f;
            }
        }
        else if (_encargo == Encargo.Recoge)
        {   // baja la cabeza y lo toma
            encara = HaciaYaw(_cosa.transform.position - _pos);
            postura = Postura.Olfatea;
            if (ya < _recogeEn) return;
            int id = _cosa._itemId, antes = LocalPlayer.Inventory.AmountOf(id);
            _nombreCosa = Cosas.Nombre(_cosa);
            var copia = Cosas.Copia(_cosa.transform);
            try
            {
                _cosa._preventAutoEquip = true;
                _cosa.Collect();
            }
            catch (Exception ex)
            {
                RLog.Warning("[Dog] pick up: " + ex.Message);
            }
            int gano = LocalPlayer.Inventory.AmountOf(id) - antes;
            if (gano > 0)
            {
                _traidos += gano;
                _enBoca = copia ?? Cosas.DeId(id);
                _idBoca = id;
                Cosas.Morder(_enBoca, _perra.Boca);
            }
            else
            {
                if (copia != null)
                    Destroy(copia);
                _noAlcanza++;
            }
            Siguiente();
        }
        else if (_encargo == Encargo.Vuelve)
        {
            if (dist > 1.9f)
            {
                meta = yo;
                vel = dist > 9f ? 7.5f : dist > 4f ? 3.6f : 1.6f;
                mira = yo + Vector3.up * 1.6f;
                return;
            }
            string n = Config.Nombre.Value;
            encara = HaciaYaw(yo - _pos);
            Soltar();
            _encargo = Encargo.Nada;
            _hogar = _pos;
            if (_traidos > 0)
            {
                _felizHasta = ya + 5f;
                CambiarPostura(Postura.Sentada, 6f);
                _son.Ladrar(1, 0.3f);
            }
            string x = _traidos > 1 ? $" ×{_traidos}" : "";
            Avisar(_traidos > 0 ? (Comun.Idioma.Chino
                ? $"{n} 给你带来了 {_nombreCosa}{x}。"
                : T($"{n} te trajo {_nombreCosa}{x}.", $"{n} brought you {_nombreCosa}{x}.")) + (_lleno ? T(" No te cabe más.", " You can't carry more.")
                : _noAlcanza > 0 ? T(" Algo quedó donde no alcanza.", " Something was out of reach.")
                : "")
                : _lleno ? (Comun.Idioma.Chino
                ? $"你带不下更多了：{_nombreCosa}。"
                : T($"No te cabe más: {_nombreCosa}.", $"You can't carry more: {_nombreCosa}.")) : (Comun.Idioma.Chino
                ? $"{n} 够不着。"
                : T($"{n} no pudo alcanzarlo.", $"{n} couldn't reach it.")), 4f);
        }
    }
}
