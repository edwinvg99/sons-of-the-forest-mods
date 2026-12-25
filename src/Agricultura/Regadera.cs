// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// La regadera: por dentro es la cantimplora del juego, así que se llena en ríos y lagos con la misma tecla, guarda su agua en la partida y muestra cuánta le queda.
using System;
using RedLoader;
using Sons.Inventory;
using Sons.Items.Core;
using TheForest.Utils;
using UnityEngine;
namespace Agricultura;

internal static class Regadera
{
    /// <summary>Cuántas parcelas riega llena.</summary>
    internal const int Riegos = 8;
    private const float Litros = 8f;
    private static bool _parche;

    internal static void Preparar(ItemData d)
    {
        var v = UnityEngine.Object.Instantiate(d._volumeContainerData);
        v.name = "AgroRegaderaAgua";
        v.hideFlags = HideFlags.DontUnloadUnusedAsset;
        v.TotalVolume = Litros;
        v.StartingVolume = 0f;
        d._volumeContainerData = v;
        d._isVolumeContainer = true;
        d._uiData._leftClick = ItemUiData.LeftClickCommands.equip;
        d._uiData._rightClick = ItemUiData.RightClickCommands.None;
        d._usedStatEffect = Array.Empty<StatEffect>();
        if (_parche) return;
        _parche = true;
        var h = new HarmonyLib.Harmony("agricultura.regadera");
        h.Patch(HarmonyLib.AccessTools.Method(typeof(InteractableWaterNode), "GrabEnter"), prefix: new HarmonyLib.HarmonyMethod(typeof(Regadera), nameof(AlVerAgua)));
        h.Patch(HarmonyLib.AccessTools.Method(typeof(InteractableWaterNode), "EnableIcons"), postfix: new HarmonyLib.HarmonyMethod(typeof(Regadera), nameof(AlMostrar)));
        h.Patch(HarmonyLib.AccessTools.Method(typeof(Sons.Weapon.FlaskController), "Update"), postfix: new HarmonyLib.HarmonyMethod(typeof(Regadera), nameof(AlTener)));
        h.Patch(HarmonyLib.AccessTools.Method(typeof(Sons.Weapon.FlaskController), "OnDisable"), prefix: new HarmonyLib.HarmonyMethod(typeof(Regadera), nameof(AlSoltar)));
        h.Patch(HarmonyLib.AccessTools.Method(typeof(Sons.Weapon.FlaskController), "OnTryDrink"), prefix: new HarmonyLib.HarmonyMethod(typeof(Regadera), nameof(AlBeber)));
    }

    private static readonly int _hMano = Animator.StringToHash("RightHandHeldItemId"), _hManoF = Animator.StringToHash("RightHandHeldItemIdFloat");

    /// <summary>El brazo se levanta según el número del objeto. El juego no conoce el nuestro: se le dice que es la cantimplora. Vale también para los demás jugadores.
    /// Por eso mismo, al pasar de la regadera a la cantimplora el juego no nota el cambio y dejaría las dos a la vista: se esconde aquí.</summary>
    public static void AlTener(Sons.Weapon.FlaskController __instance)
    {
        if ((Time.frameCount & 7) != 0)
            return;
        try
        {
            if (__instance.GetItemId() != Objetos.Regadera)
                return;
            var a = __instance._playerAnimator;
            if (a != null && a.GetInteger(_hMano) == Objetos.Regadera)
            {
                a.SetInteger(_hMano, 426);
                a.SetFloat(_hManoF, 426);
            }
            if (!__instance.IsLocalPlayer())
                return;
            if (EnMano() != null)
            {
                _suelta = 0;
                Letrero(true);
            }
            else if (_suelta == 0)
                _suelta = Time.time;
            else if (Time.time - _suelta > .6f)
            {
                _suelta = 0;
                __instance.gameObject.SetActive(false);
            }
        }
        catch { }
    }

    private static float _suelta;
    /// <summary>El aviso de pantalla de la cantimplora dice «beber»; con la regadera en la mano dice «regar».</summary>
    private static TMPro.TMP_Text _letrero;
    private static string _decia;
    private static float _proxBusca;

    private static void Letrero(bool nuestro)
    {
        if (_letrero == null)
        {
            if (!nuestro || Time.unscaledTime < _proxBusca)
                return;
            _proxBusca = Time.unscaledTime + 1f;
            _decia = null;
            var g = GameObject.Find("ScreenPrompts/Drink/Drink");
            if (g == null || !g.TryGetComponent(out _letrero))
                return;
        }
        if (nuestro)
        {
            string q = Comun.Idioma.T("regar", "water");
            if (_letrero.text != q)
            {
                _decia ??= _letrero.text;
                _letrero.text = q;
            }
        }
        else if (_decia != null)
        {
            _letrero.text = _decia;
            _decia = null;
        }
    }

    public static void AlSoltar(Sons.Weapon.FlaskController __instance)
    {
        try
        {
            if (__instance.GetItemId() == Objetos.Regadera)
                Letrero(false);
        }
        catch { }
    }

    internal static void Olvidar()
    {
        _letrero = null;
        _decia = null;
        _proxBusca = 0;
    }

    /// <summary>Cada punto de agua del juego tiene la lista de lo que se puede llenar ahí.</summary>
    public static void AlVerAgua(InteractableWaterNode __instance)
    {
        try
        {
            var l = __instance._validContainers;
            if (l != null && !l.Contains(Objetos.Regadera))
                l.Add(Objetos.Regadera);
        }
        catch (Exception ex)
        {
            RLog.Warning("[Agro] agua: " + ex.Message);
        }
    }

    /// <summary>Con la regadera sin llenar, junto al agua sale el mismo dibujo de llenar que con la cantimplora: el juego solo lo pone para la suya.</summary>
    public static void AlMostrar(InteractableWaterNode __instance, bool enable)
    {
        try
        {
            var g = __instance._refillFlaskIcon;
            if (g == null)
                return;
            int q = enable ? Quedan() : -1;
            if (q >= 0 && q < Riegos)
            {
                g.SetActive(true);
                __instance._drinkIcon?.SetActive(false);
                _dibujo = true;
            }
            else if (_dibujo && !enable)
            {
                _dibujo = false;
                g.SetActive(false);
            }
        }
        catch { }
    }

    private static bool _dibujo;

    /// <summary>De la regadera no se bebe: ese botón riega la parcela que se mira.</summary>
    public static bool AlBeber(Sons.Weapon.FlaskController __instance)
    {
        try
        {
            if (__instance.GetItemId() != Objetos.Regadera)
                return true;
            Huerto.RegarMirada();
            return false;
        }
        catch
        {
            return true;
        }
    }

    internal static ItemInstance EnMano()
    {
        try
        {
            var i = LocalPlayer.Inventory;
            if (i == null)
                return null;
            var a = i.LeftHandItem;
            if (a != null && a._itemID == Objetos.Regadera)
                return a;
            a = i.RightHandItem;
            return a != null && a._itemID == Objetos.Regadera ? a : null;
        }
        catch
        {
            return null;
        }
    }

    private static VolumeContainerItemInstanceModule Agua(ItemInstance i) =>
        i != null && i.TryGetModule(out VolumeContainerItemInstanceModule m) ? m : null;

    /// <summary>Riegos que quedan; -1 si no la tiene en la mano.</summary>
    internal static int Quedan()
    {
        var i = EnMano();
        if (i == null)
            return -1;
        var m = Agua(i);
        return m == null ? 0 : Mathf.FloorToInt(m.CurrentVolume / (Litros / Riegos) + .01f);
    }

    /// <summary>Le echa riegos sacados de un bidón, o se los quita si es negativo.</summary>
    internal static void Echar(int riegos)
    {
        var m = Agua(EnMano());
        if (m == null)
            return;
        float v = Mathf.Clamp(m.CurrentVolume + riegos * Litros / Riegos, 0, Litros);
        if (riegos < 0)
            m.Empty(m.CurrentVolume - v);
        else
            m.SetContents(v, null);
    }

    internal static void Gastar(Vector3 donde)
    {
        var m = Agua(EnMano());
        if (m != null)
            m.Empty(Mathf.Min(m.CurrentVolume, Litros / Riegos));
        Chorro.Echar(donde);
    }
#if PRUEBA
    internal static void Llenar(float v)
    {
        var m = Agua(EnMano());
        if (m != null) m.SetContents(v, null);
    }
#endif
}
/// <summary>La regadera se inclina un momento al regar y suelta unas gotas sobre la parcela.</summary>
internal static class Chorro
{
    private static Transform _t, _g;
    private static Quaternion _antes;
    private static Vector3 _donde;
    private static float _desde = -1;
    internal const float Dura = 1.3f;
    internal static Vector3 Eje = new(0, 0, -34f);

    /// <summary>Con el rociador no hay nada en la mano: solo la nube de gotas sobre la mata.</summary>
    internal static void Rociar(Vector3 donde)
    {
        try
        {
            Soltar();
            _donde = donde + Vector3.up * .15f;
            _desde = Time.time;
            _g = Dibujo.Gotas().transform;
            _g.position = _donde + Vector3.up;
            Huerto.Sonar("event:/SotF Events/player sounds/EatDrink/Water Container/waterContainer_FillingUp", donde);
        }
        catch (Exception ex)
        {
            RLog.Warning("[Agro] rociar: " + ex.Message);
        }
    }

    internal static void Echar(Vector3 donde)
    {
        try
        {
            Soltar();
            var h = LocalPlayer.Transform.position - donde;
            h.y = 0;
            _donde = donde + h.normalized * .25f;
            _desde = Time.time;
            foreach (var r in LocalPlayer.Transform.root.GetComponentsInChildren<ItemRenderable>(false))
                if (r._itemId == Objetos.Regadera && r.GetComponentInParent<Sons.Weapon.FlaskController>() != null)
                {
                    var pa = r.transform.parent;
                    for (int i = 0; i < pa.childCount; i++)
                        if (pa.GetChild(i) != r.transform && pa.GetChild(i).GetComponentInChildren<MeshRenderer>() != null)
                            _t = pa.GetChild(i);
                    if (_t != null)
                        _antes = _t.localRotation;
                    break;
                }     // lo que se ve es una pieza hermana, no la del juego
            _g = Dibujo.Gotas().transform;
            _g.position = _donde + Vector3.up * 1.0f;
            Huerto.Sonar("event:/SotF Events/player sounds/EatDrink/Water Container/waterContainer_FillingUp", donde);
        }
        catch (Exception ex) { RLog.Warning("[Agro] chorro: " + ex.Message); }
    }

    private static void Soltar()
    {
        if (_desde >= 0 && _t != null)
            _t.localRotation = _antes;
        if (_g != null)
            UnityEngine.Object.Destroy(_g.gameObject);
        _t = _g = null;
        _desde = -1;
    }

    internal static void Paso()
    {
        if (_desde < 0)
            return;
        float f = (Time.time - _desde) / Dura;
        if (f >= 1)
        {
            Soltar();
            return;
        }
        if (_t != null)
            _t.localRotation = _antes * Quaternion.Euler(Eje * Mathf.Sin(Mathf.Clamp01(f * 1.15f) * Mathf.PI));
        if (_g != null)
        {
            float c = Mathf.Repeat(f * Dura / .28f, 1f);
            _g.SetPositionAndRotation(_donde + Vector3.up * (1.02f - c * .28f), Quaternion.Euler(0, Mathf.Floor(f * Dura / .28f) * 73f, 0));
        }
    }
}
