// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// Al señalar una comida en la mochila, barras como las de las herramientas: cuánto llena, cuánta sed quita, cuánta energía y salud da, y sus potenciadores.
// Son copias de las barras del propio juego, con sus iconos. Sirve para toda comida, también la del juego, y para lo que lleve la olla.
using System;
using System.Collections.Generic;
using RedLoader;
using Sons.Inventory;
using Sons.Items.Core;
using Sons.UI;
using TheForest.Items.Utils;
using TMPro;
using UnityEngine;
using Tipo = Sons.Items.Core.StatEffect.Types;
namespace Agricultura;

internal static class Barras
{
    private static readonly (Tipo T, string Icono, Color C)[] _que = {
        (Tipo.Fullness, "FullnessIcon", new(.93f, .55f, .16f)), (Tipo.Hydration, "HydrationIcon", new(.20f, .58f, .95f)), (Tipo.Rest, "RestedIcon", new(.60f, .44f, .98f)), (Tipo.Health, "HealthIcon", new(.24f, .74f, .30f)), (Tipo.Sickness, "SicknesslIcon", Malo),
        (Tipo.ThermalRating, "WarmthIcon", Extra), (Tipo.ComfortRating, "ComfortIcon", Extra), (Tipo.StrengthBoostModifier, "StrengthBoostIcon", Extra), (Tipo.TreeChopBoostModifier, "AxebuffIcon", Extra) };
    private static Color Malo => new(.80f, .12f, .10f);
    private static Color Extra => new(.44f, .74f, .86f);
    private const float Largo = 122f;

    private sealed class Fila
    {
        internal GameObject G;
        internal StatusEffectBarView V;
        internal TextMeshProUGUI N;
    }

    private static readonly List<Fila> _f = new();
    private static GameObject _todo;
    private static readonly Dictionary<string, Texture> _ico = new();
    private static bool _mal, _parche;
    private static IntPtr _cual;
    private static float _prox;
    private static int _van;

    internal static void Poner()
    {
        if (_parche)
            return;
        _parche = true;
        new HarmonyLib.Harmony("agricultura.barras").Patch(HarmonyLib.AccessTools.Method(typeof(HudGui), nameof(HudGui.UpdateStats)), postfix: new HarmonyLib.HarmonyMethod(typeof(Barras), nameof(AlVer)));
    }

    public static void AlVer(HudGui __instance, ItemInstance itemInstance)
    {
        if (_mal) return;
        try
        {
            if (itemInstance == null || Comun.Interruptor.Apagados || !Comun.EnPantalla.Si)
            {
                Fuera();
                return;
            }
            if (_todo != null && itemInstance.Pointer == _cual && Time.unscaledTime < _prox)
            {
                if (_todo.activeSelf != _van > 0)
                    _todo.SetActive(_van > 0);
                return;
            }
            _cual = itemInstance.Pointer;
            _prox = Time.unscaledTime + .5f;
            _van = 0;
            var ef = Da(itemInstance);
            if (ef == null || ef.Count == 0)
            {
                Fuera();
                return;
            }
            if (_todo == null && !Crear(__instance._inventoryItemInfoView))
                return;
            Llenar(ef, itemInstance.TryGetModule(out VolumeContainerItemInstanceModule _));
        }
        catch (Exception ex)
        {
            _mal = true;
            Fuera();
            RLog.Warning("[Agro] barras de la comida: " + ex);
        }
    }

    private static void Fuera()
    {
        _cual = IntPtr.Zero;
        if (_todo != null && _todo.activeSelf) _todo.SetActive(false);
    }

    /// <summary>Lo que da eso ahora mismo: según esté cruda, asada o dañada; en la olla, lo que lleve dentro.</summary>
    private static List<StatEffect> Da(ItemInstance i)
    {
        var d = i.Data;
        if (d == null || (d._type & Sons.Items.Core.Types.Edible) == 0)
            return null;
        bool mio = d._id >= Azada.Id && d._id <= Objetos.Ultimo;
        var l = new List<StatEffect>();
        if (i.TryGetModule(out VolumeContainerItemInstanceModule v))
        {
            if (v.CurrentVolume <= 0 || v.Recipe == null)
                return null;
            foreach (var e in v.Recipe._statEffects)
                l.Add(e);
            return l;
        }
        if (!mio && i.IsUnknownStatEffect()) return null;     // el juego todavía no deja saber qué da
        if (d._isPerishable && d._perishableData != null)
        {
            var s = i.TryGetModule(out PerishableItemInstanceModule m) ? m.CurrentStateData : null;
            s ??= d._perishableData.GetStateData(PerishableItemData.State.Raw);
            if (s?.StatEffects != null)
                foreach (var e in s.StatEffects)
                    l.Add(e);
            return l;
        }
        if (d._usedStatEffect != null) foreach (var e in d._usedStatEffect) l.Add(e);
        return l;
    }

    private static float Real(Tipo t, float n) =>
        n > 0
        ? n * ItemUtils.GetSurvivalSettingConsumablePositiveInfluenceModifier(t)
        : n * ItemUtils.SurvivalSettingConsumableNegativeInfluenceModifier();

    private static void Llenar(List<StatEffect> ef, bool olla)
    {
        foreach (var (t, icono, c) in _que)
        {
            float n = 0;
            int nivel = 0;
            foreach (var e in ef)
            {
                if (e._type == t)
                {
                    n += e._amount;
                    nivel = Math.Max(nivel, e._cookingBuffTier);
                }
                else if (t == Tipo.Rest && e._type == Tipo.Stamina)
                {
                    bool hay = false;
                    foreach (var o in ef)
                        if (o._type == Tipo.Rest)
                            hay = true;
                    if (!hay)
                        n += e._amount;
                }
            }
            bool extra = t is Tipo.ThermalRating or Tipo.ComfortRating or Tipo.StrengthBoostModifier or Tipo.TreeChopBoostModifier;
            if (Mathf.Abs(n) < .5f || extra && nivel == 0 || _van >= _f.Count)
                continue;
            if (!extra)
                n = Mathf.Clamp(Real(t == Tipo.Rest ? Tipo.Rest : t, n), -100, 100);
            var f = _f[_van++];
            bool malo = n < 0 || t == Tipo.Sickness;
            var k = malo ? Malo : c;
            f.V.Initialize(Icono(icono), k, extra ? nivel / 3f : Mathf.Abs(n) / 100f);
            f.V.SetValue(extra ? nivel / 3f : Mathf.Abs(n) / 100f);
            f.N.text = extra ? new string('+', nivel) : n < 0 ? $"-{-n:0}%" : $"{n:0}%";
            f.N.color = malo ? new Color(1f, .45f, .40f) : Color.white;
            f.G.SetActive(true);
        }
        float paso = olla ? 17f : _van <= 3 ? 25f : 20f, baja = olla ? 21f : 0f;
        var tam = Vector3.one * (olla ? .86f : 1f);   // en la olla, debajo del nombre del plato
        for (int i = 0; i < _f.Count; i++)
        {
            if (i >= _van)
            {
                _f[i].G.SetActive(false);
                continue;
            }
            var t = _f[i].G.GetComponent<RectTransform>();
            t.anchoredPosition = new Vector2(0, -baja - paso * i);
            t.localScale = tam;
        }
        _todo.SetActive(_van > 0);
    }

    private static Texture Icono(string n)
    {
        if (_ico.TryGetValue(n, out var t) && t != null)
            return t;
        foreach (var x in Resources.FindObjectsOfTypeAll<Texture2D>())
            foreach (var q in _que)
                if (x.name == q.Icono)
                    _ico[q.Icono] = x;
        return _ico.TryGetValue(n, out t) ? t : null;
    }

    private static bool Crear(HudGui.InventoryItemInfoView v)
    {
        var g = v?._weaponStatsGroup;
        var molde = v?._blockRatingStatBarView;
        if (g == null || molde == null)
            return false;
        _f.Clear();
        _todo = new GameObject("AgroBarras") { layer = g.layer };
        var r = _todo.AddComponent<RectTransform>();
        var o = g.GetComponent<RectTransform>();
        r.SetParent(o.parent, false);
        r.anchorMin = o.anchorMin;
        r.anchorMax = o.anchorMax;
        r.pivot = o.pivot;
        r.sizeDelta = o.sizeDelta;
        r.anchoredPosition = o.anchoredPosition;
        r.localScale = o.localScale;
        for (int i = 0; i < _que.Length; i++)
        {
            var b = UnityEngine.Object.Instantiate(molde.gameObject, r, false);
            b.name = "Barra" + i;
            var fondo = b.transform.Find("Background").GetComponent<RectTransform>();
            fondo.sizeDelta = new Vector2(Largo, 14);
            var barra = fondo.Find("FillBar").GetComponent<RectTransform>();
            barra.sizeDelta = new Vector2(Largo, 14);
            var t = new GameObject("Cuanto") { layer = g.layer };
            var q = t.AddComponent<RectTransform>();
            q.SetParent(b.transform, false);
            q.anchorMin = q.anchorMax = q.pivot = new Vector2(0, .5f);
            q.anchoredPosition = new Vector2(23 + Largo + 5, 0);
            q.sizeDelta = new Vector2(44, 18);
            var n = t.AddComponent<TextMeshProUGUI>();
            n.font = v._leftClickText.font;
            n.fontSharedMaterial = v._leftClickText.fontSharedMaterial;
            n.fontSize = 14;
            n.alignment = TextAlignmentOptions.MidlineLeft;
            n.enableWordWrapping = false;
            n.raycastTarget = false;
            _f.Add(new Fila { G = b, V = b.GetComponent<StatusEffectBarView>(), N = n });
        }
        return true;
    }
}
