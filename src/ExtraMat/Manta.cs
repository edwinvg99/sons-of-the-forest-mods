// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// La manta que se ve. Vive dentro del inventario del juego, así que solo trabaja mientras la mochila está abierta.
using System;
using System.Collections.Generic;
using System.Linq;
using Il2CppInterop.Runtime.Attributes;
using RedLoader;
using Sons.Inventory;
using TheForest.Utils;
using UnityEngine;
namespace ExtraMat;

public class Manta : MonoBehaviour
{
    public Manta(IntPtr p) : base(p) { }
    private const float Desenrollar = .22f;
    private static Manta _actual;
    private readonly List<Transform> _paneles = new();
    private Transform _inventario;
    private float _abierta, _proximo;
    private int _usados;
    private bool _avisado, _buscado, _listo;

    internal static void Crear()
    {
        if (LocalPlayer.Transform == null) return;
        // con la mochila abierta el juego la separa del jugador: se llega a ella desde uno de sus objetos
        Transform sistema = SonsSdk.ItemTools.GetInventoryLayoutItemGroup(Planta)?.transform;
        while (sistema != null && sistema.name != "InventorySystem")
            sistema = sistema.parent;
        if (sistema == null)
            sistema = LocalPlayer.Transform.Find("InventorySystem");
        if (_actual != null && sistema != null && _actual._inventario == sistema)
            return;
        var v = sistema == null ? null : sistema.Find("Visuals");
        if (v == null)
        {
            RLog.Error("[ExtraMat] The game inventory changed; the mat cannot be added.");
            return;
        }
        var g = new GameObject("ExtraMat") { layer = v.gameObject.layer };
        g.SetActive(false);
        g.transform.SetParent(v, false);
        _actual = g.AddComponent<Manta>();
        _actual._inventario = v.parent;
        Mat.Cambio = true;
        g.SetActive(true);
        try
        {
            _actual.Acomodar();
        }
        catch (Exception ex)
        {
            RLog.Error("[ExtraMat] " + ex);
        }    // lo pesado se hace aquí, durante la carga, y no al abrir la mochila por primera vez
    }

    public void OnEnable()
    {
        _abierta = Time.unscaledTime;
        _proximo = 0;
        _buscado = false;
        _listo = false;
        Vista.Reiniciar();
    }
#if PRUEBA
    private readonly System.Diagnostics.Stopwatch _reloj = new();
    private double _peor;
    private int _cuadros;
#endif
    public void Update()
    {
        if (_listo) return;
#if PRUEBA
        double antes = _reloj.Elapsed.TotalMilliseconds;
        _reloj.Start();
#endif
        try
        {
            float t = Time.unscaledTime - _abierta;
            if (t >= _proximo)
            {
                _proximo = t + .1f;
                Acomodar();
            }
            for (int i = 0; i < _usados; i++)
            {
                float k = Mathf.Clamp01((t - i * Desenrollar * .6f) / Desenrollar);
                var e = _paneles[i].localScale;
                if (e.z != k)
                {
                    e.z = Mathf.Max(.001f, k);
                    _paneles[i].localScale = e;
                }
            }
            if (t > 2f + _usados * Desenrollar)
                _listo = true;    // ya está todo en su sitio. No se apaga el componente: Unity no lo despertaría al volver a abrir la mochila
        }
        catch (Exception ex)
        {
            _listo = true;
            RLog.Error("[ExtraMat] " + ex);
        }
#if PRUEBA
        _reloj.Stop();
        _cuadros++;
        _peor = Math.Max(_peor, _reloj.Elapsed.TotalMilliseconds - antes);
        if (_listo)
        {
            RLog.Msg($"[ExtraMat] apertura: {_reloj.Elapsed.TotalMilliseconds:F2} ms en {_cuadros} cuadros, peor cuadro {_peor:F2} ms, {_usados} paneles");
            _reloj.Reset();
            _peor = 0;
            _cuadros = 0;
        }
#endif
    }

    private void Acomodar()
    {
        var todos = Mat.Pedidos.Values;
        if (todos.Count == 0 && _usados == 0) return;
        if (Mat.Cambio || (!_buscado && todos.Any(p => p.Grupo == null)))    // un objeto sin lugar en la mochila se busca una sola vez por apertura
        {
            _buscado = true;
            var antes = todos.Count(p => p.Grupo != null);
            var grupos = _inventario.GetComponentsInChildren<InventoryLayoutItemGroup>(true);
            foreach (var p in todos)
                if (p.Grupo == null)
                {
                    p.Grupo = grupos.FirstOrDefault(g => g._itemId == p.Id);
                    p.Centrado = false;
                    if (p.Grupo != null)
                        Enderezar(p.Grupo, grupos.FirstOrDefault(g => g._itemId == Planta));
                }
            if (Mat.Cambio || todos.Count(p => p.Grupo != null) != antes)
            {
                Mat.Cambio = false;
                foreach (var p in todos)
                {
                    p.Puesto = false;
                    p.Centrado = false;
                }
                _usados = Reparto.Hacer(todos.Where(p => p.Grupo != null));
                Paneles();
                Vista.Preparar(_inventario, _usados);
                foreach (var p in todos)
                    if (p.Grupo != null && !p.Puesto && !_avisado)
                    {
                        _avisado = true;
                        RLog.Warning("[ExtraMat] The mats are full; some items stay where their mod put them.");
                    }
            }
        }
        foreach (var p in todos) if (p.Puesto && !p.Centrado && p.Grupo != null) Centrar(p);
    }

    /// <summary>ItemTools.ItemBuilder copia el grupo de una planta del juego, con su inclinación. Si el mod no la cambió, el objeto queda derecho: X es el ancho y Z el fondo.</summary>
    private const int Planta = 449;

    private static void Enderezar(InventoryLayoutItemGroup g, InventoryLayoutItemGroup planta)
    {
        if (planta == null || Quaternion.Angle(g.transform.localRotation, planta.transform.localRotation) > .5f)
            return;
        var items = g._layoutItems;
        Transform uno = null;
        for (int i = 0; i < items.Count && uno == null; i++) if (items[i] != null) uno = items[i].transform;
        g.transform.localRotation = uno == null
            ? Quaternion.identity
            : Quaternion.Inverse(Quaternion.Inverse(g.transform.rotation) * uno.rotation);
        g._animationSpeedMultiplier = 0;    // la planta se abre al pasarle el cursor y queda girada; en una casilla eso taparía al vecino
    }

    /// <summary>Deja el centro del dibujo en el centro de la casilla. La altura es la que puso su mod. Mientras el juego no cargue el modelo, usa el origen del grupo.</summary>
    [HideFromIl2Cpp]
    private static void Centrar(Mat.Pedido p)
    {
        // un mod puede acomodar por dentro lo que se ve, sin mover el puesto: se mide desde el dibujo
        static Vector3 Sitio(InventoryLayoutItem x)
        {
            var d = x.GetComponentInChildren<Sons.Items.Core.ItemRenderable>(true);
            return (d == null ? x.transform : d.transform).position;
        }
        var g = p.Grupo.transform;
        var raiz = g.parent;
        Bounds uno = default, todo = default;
        bool hay = false, primero = true;
        var items = p.Grupo._layoutItems;
        for (int i = 0; i < items.Count && !hay; i++)
        {
            var it = items[i];
            if (it == null) continue;
            foreach (var f in it.GetComponentsInChildren<MeshFilter>(true))
            {
                var r = f.GetComponent<Renderer>();
                if (f.sharedMesh == null || r == null || !r.enabled)
                    continue;
                var b = f.sharedMesh.bounds;
                for (int e = 0; e < 8; e++)
                {
                    var q = raiz.InverseTransformVector(f.transform.TransformPoint(b.center + Vector3.Scale(b.extents, new Vector3((e & 1) * 2 - 1, (e & 2) - 1, (e & 4) / 2 - 1))) - Sitio(it));
                    if (hay)
                        uno.Encapsulate(q);
                    else
                    {
                        uno = new Bounds(q, Vector3.zero);
                        hay = true;
                    }
                }
            }
        }
        for (int i = 0; i < items.Count; i++)
        {
            if (items[i] == null)
                continue;
            var b = new Bounds(raiz.InverseTransformVector(Sitio(items[i]) - g.position) + uno.center, uno.size);
            if (primero)
            {
                todo = b;
                primero = false;
            }
            else
                todo.Encapsulate(b);
        }
        g.localPosition = new Vector3(p.X - todo.center.x, g.localPosition.y, p.Z - todo.center.z);
        p.Centrado = hay;
        float ancho = p.Columnas * Reparto.Celda, fondo = p.Filas * Reparto.Celda;
        if (hay && !p.Avisado && (todo.size.x > ancho + .04f || todo.size.z > fondo + .04f))
        {
            p.Avisado = true;
            RLog.Warning($"[ExtraMat] Item {p.Id} ({p.Mod}) measures {todo.size.x:F2} x {todo.size.z:F2} m but its spot is {ancho:F2} x {fondo:F2} m, so it may overlap others.");
        }
    }

    /// <summary>Paneles iguales a los del juego: usan su misma malla y su misma tela.</summary>
    private void Paneles()
    {
        var geo = _inventario.Find("Visuals/InventoryWrap/Geo");
        for (int i = _paneles.Count; i < _usados; i++)
        {
            string n = i % 2 == 0 ? "01" : "02";
            var tela = geo.Find("ExtraRollbagBase" + n).GetComponent<SkinnedMeshRenderer>();
            var correas = geo.Find("ExtraBagStraps" + n).GetComponent<SkinnedMeshRenderer>();
            var eje = new GameObject("Panel" + (i + 1)).transform;
            eje.SetParent(transform, false);
            eje.localPosition = new Vector3(Reparto.X, -.03f, Reparto.Arriba - Reparto.Paso * i);
            var c = tela.sharedMesh.bounds.center;
            foreach (var s in new[] { tela, correas })
            {
                var g = new GameObject(s.name) { layer = s.gameObject.layer };
                g.transform.SetParent(eje, false);
                g.transform.localRotation = Quaternion.Euler(0, 180, 0);
                g.transform.localPosition = new Vector3(c.x, 0, c.z - Reparto.Paso / 2);
                g.AddComponent<MeshFilter>().sharedMesh = s.sharedMesh;
                var r = g.AddComponent<MeshRenderer>();
                r.sharedMaterials = s.sharedMaterials;
                r.shadowCastingMode = s.shadowCastingMode;
                r.renderingLayerMask = s.renderingLayerMask;
            }
            _paneles.Add(eje);
        }
        for (int i = 0; i < _paneles.Count; i++) _paneles[i].gameObject.SetActive(i < _usados);
    }
}
