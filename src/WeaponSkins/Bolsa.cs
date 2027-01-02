// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// Las armas puestas en la mochila llevan el mismo camuflaje que en la mano. Se pintan al abrirla, una por cuadro, con texturas pequeñas.
using System;
using System.Collections.Generic;
using System.Linq;
using RedLoader;
using Sons.Inventory;
using TheForest.Utils;
using UnityEngine;
namespace WeaponSkins;

internal static class Bolsa
{
    private static List<InventoryLayoutItemGroup> _gr;
    private static float _busca, _prox, _otra;
    private static bool _dicho;
    internal static bool Abierta { get; private set; }
    internal static readonly List<Skins.EnMano> Armas = new();
    private static readonly Queue<Skins.EnMano> _cola = new();

    internal static void Olvidar()
    {
        _gr = null;
        Abierta = false;
        Armas.Clear();
        _cola.Clear();
        _otra = 0;
    }

    /// <summary>Cambió una skin: lo que esté a la vista se repasa enseguida.</summary>
    internal static void Pide()
    {
        if (Abierta) _otra = Time.unscaledTime + .05f;
    }

    internal static void Paso()
    {
        if (_cola.Count > 0)
        {
            if (Time.frameCount < _libre)
                return;
            var e = _cola.Dequeue();
            float a = Time.realtimeSinceStartup;
            if (e.Go != null)
                Skins.Pintar(e);
            if (Time.realtimeSinceStartup - a > .006f)
                _libre = Time.frameCount + 3;
            Movimiento.Revisar();
            return;
        }
        float t = Time.unscaledTime;
        if (t < _prox)
            return;
        _prox = t + .1f;
        if (LocalPlayer.Transform == null)
            return;
        try
        {
            if (_gr == null || _gr.Count == 0 || _gr[0] == null)
            {
                if (t < _busca)
                    return;
                _busca = t + 3f;
                var ra = LocalPlayer.Transform.Find("InventorySystem");
                if (ra == null)
                    return;
                _gr = ra.GetComponentsInChildren<InventoryLayoutItemGroup>(true).Where(g => Panel.EsArma(g._itemId)).ToList();
                if (_gr.Count == 0)
                    return;
            }
            bool ve = _gr.Any(g => g != null && g.gameObject.activeInHierarchy);
            if (ve != Abierta)
            {
                Abierta = ve;
                _otra = ve ? t + .05f : 0;
                if (!ve)
                {
                    foreach (var e in Armas)
                        if (e.Go != null)
                            Skins.Apagar(e);
                    _cola.Clear();
                    Movimiento.SoltarSobrantes();
                    Movimiento.Revisar();
                }
                else
                {
                    _segunda = true;
                    _vueltas = 12;
                }
            }
            if (ve && _otra > 0 && t >= _otra)
            {
                _otra = _segunda ? t + .8f : 0;
                _segunda = false;
                Juntar();
            }
            // el juego termina de traer algunos modelos un momento después de abrir: se insiste unos segundos con los que no aparecieron
            else if (ve && _vueltas > 0 && t >= _vuelta)
            {
                _vuelta = t + .5f;
                _vueltas--;
                foreach (var e in Armas)
                    if (e.Partes == 0 && Skins.Mia(e.Arma) != 0)
                        _cola.Enqueue(e);
            }
        }
        catch (Exception ex)
        {
            _prox = t + 5f;
            if (!_dicho)
            {
                _dicho = true;
                RLog.Warning("[Skins] backpack: " + ex);
            }
        }
    }

    /// <summary>El juego rehízo los materiales de un arma de la mochila.</summary>
    internal static void Cambio(Transform t)
    {
        if (Abierta)
            foreach (var e in Armas)
                if (e.Go != null && t.IsChildOf(e.Go.transform))
                {
                    if (!_cola.Contains(e))
                        _cola.Enqueue(e);
                    return;
                }
    }

    private static int _libre;      // tras una textura nueva se descansan unos cuadros
    private static bool _segunda;
    private static int _vueltas;
    private static float _vuelta;

    private static void Juntar()
    {
        Armas.RemoveAll(e => e.Go == null);
        _cola.Clear();
        foreach (var g in _gr)
        {
            if (g == null)
            {
                _gr = null;
                return;
            }
            int id = g._itemId;
            if (Skins.Mia(id) == 0 && !Armas.Any(e => e.Arma == id))
                continue;
            foreach (var it in g.GetComponentsInChildren<InventoryLayoutItem>(true))
            {
                var go = it.gameObject;
                var e = Armas.Find(x => x.Go == go);
                if (e == null)
                    Armas.Add(e = new Skins.EnMano { Go = go, Arma = id, Bolsa = true });
                _cola.Enqueue(e);
            }
        }
    }
}
