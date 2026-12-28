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
        bool bolsa = d._id == Objetos.Bolsa;
        var v = UnityEngine.Object.Instantiate(d._volumeContainerData);
        v.name = bolsa ? "AgroBolsaNada" : "AgroRegaderaAgua";
        v.hideFlags = HideFlags.DontUnloadUnusedAsset;
        v.TotalVolume = Litros;
        v.StartingVolume = 0f;
        d._volumeContainerData = v;
        d._isVolumeContainer = true;
        d._hideVolumeBarUi = bolsa;
        d._uiData._leftClick = ItemUiData.LeftClickCommands.equip;
        d._uiData._rightClick = ItemUiData.RightClickCommands.None;
        d._usedStatEffect = Array.Empty<StatEffect>();
        if (_parche)
            return;
        _parche = true;
        var h = new HarmonyLib.Harmony("agricultura.regadera");
        Huerto.EscucharPasto(h);
        h.Patch(HarmonyLib.AccessTools.Method(typeof(InteractableWaterNode), "GrabEnter"), prefix: new HarmonyLib.HarmonyMethod(typeof(Regadera), nameof(AlVerAgua)));
        h.Patch(HarmonyLib.AccessTools.Method(typeof(InteractableWaterNode), "EnableIcons"), postfix: new HarmonyLib.HarmonyMethod(typeof(Regadera), nameof(AlMostrar)));
        h.Patch(HarmonyLib.AccessTools.Method(typeof(Sons.Weapon.FlaskController), "Update"), postfix: new HarmonyLib.HarmonyMethod(typeof(Regadera), nameof(AlTener)));
        h.Patch(HarmonyLib.AccessTools.Method(typeof(Sons.Weapon.FlaskController), "OnDisable"), prefix: new HarmonyLib.HarmonyMethod(typeof(Regadera), nameof(AlSoltar)));
        h.Patch(HarmonyLib.AccessTools.Method(typeof(Sons.Weapon.FlaskController), "OnTryDrink"), prefix: new HarmonyLib.HarmonyMethod(typeof(Regadera), nameof(AlBeber)));
        h.Patch(HarmonyLib.AccessTools.Method(typeof(Sons.Weapon.FlaskController), "OnDumpOut"), prefix: new HarmonyLib.HarmonyMethod(typeof(Regadera), nameof(AlVaciar)));
    }

    private static readonly int _hMano = Animator.StringToHash("RightHandHeldItemId"), _hManoF = Animator.StringToHash("RightHandHeldItemIdFloat");
    /// <summary>La regadera y la bolsa de cultivo van en la mano como la cantimplora.</summary>
    private static bool Es(int id) => id == Objetos.Regadera || id == Objetos.Bolsa;

    /// <summary>El brazo se levanta según el número del objeto. El juego no conoce el nuestro: se le dice que es la cantimplora. Vale también para los demás jugadores.
    /// Por eso mismo, al pasar de la regadera a la cantimplora el juego no nota el cambio y dejaría las dos a la vista: se esconde aquí.</summary>
    public static void AlTener(Sons.Weapon.FlaskController __instance)
    {
        try
        {
            int id = __instance.GetItemId();
            if (!Es(id))
                return;
            var a = __instance._playerAnimator;
            if (a != null && Es(a.GetInteger(_hMano)))
            {
                a.SetInteger(_hMano, Cantimplora);
                a.SetFloat(_hManoF, Cantimplora);
            }
            if (!__instance.IsLocalPlayer()) return;
            Bajar(a);
            if ((Time.frameCount & 7) != 0) return;
            if (EnMano(id) != null)
            {
                _suelta = 0;
                Letrero(id);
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

    private const int Cantimplora = 426;

    /// <summary>Al cambiar de objeto o guardar, el juego baja el brazo solo si el número que ve es el del objeto que se va; como aquí ve el de la cantimplora, no lo bajaba: esperaba dos segundos al cambiar
    /// y al guardar dejaba la mano levantada. Se baja aquí.</summary>
    private static void Bajar(Animator a)
    {
        if (a == null || a.GetInteger(_hMano) != Cantimplora)
            return;
        var inv = LocalPlayer.Inventory;
        if (inv == null)
            return;
        int hay = inv.RightHandItem?._itemID ?? 0, sigue = inv._equipmentSlotsNext[(int)EquipmentSlot.RightHand]?._itemID ?? 0;
        if (hay == Cantimplora || Es(hay) && (sigue == 0 || sigue == hay))
            return;
        a.SetInteger(_hMano, -1);
        a.SetFloat(_hManoF, -1);
    }

    private static float _suelta;
    /// <summary>El aviso de pantalla de la cantimplora dice «beber»; con la regadera en la mano dice «regar».</summary>
    private static TMPro.TMP_Text _letrero;
    private static string _decia;
    private static float _proxBusca;

    private static void Letrero(int id)
    {
        bool nuestro = id != 0;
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
            string q = id == Objetos.Bolsa
            ? Comun.Idioma.T("sembrar", "plant")
            : Comun.Idioma.T("regar", "water");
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
            if (!Es(__instance.GetItemId()))
                return;
            Letrero(0);
            if (__instance.IsLocalPlayer())
                Bajar(__instance._playerAnimator);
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

    /// <summary>De la regadera no se bebe: ese botón riega la parcela que se mira. Con la bolsa, siembra.</summary>
    public static bool AlBeber(Sons.Weapon.FlaskController __instance)
    {
        try
        {
            int id = __instance.GetItemId();
            if (!Es(id))
                return true;
            if (id == Objetos.Bolsa)
                Huerto.SembrarMirada();
            else
                Huerto.RegarMirada();
            return false;
        }
        catch
        {
            return true;
        }
    }

    /// <summary>El botón de vaciar, con la bolsa en la mano, la abre para escoger semilla.</summary>
    public static bool AlVaciar(Sons.Weapon.FlaskController __instance)
    {
        try
        {
            if (__instance.GetItemId() != Objetos.Bolsa)
                return true;
            Huerto.AbrirEnMano();
            return false;
        }
        catch
        {
            return true;
        }
    }

    internal static ItemInstance EnMano(int id = Objetos.Regadera)
    {
        try
        {
            var i = LocalPlayer.Inventory;
            if (i == null)
                return null;
            var a = i.LeftHandItem;
            if (a != null && a._itemID == id)
                return a;
            a = i.RightHandItem;
            return a != null && a._itemID == id ? a : null;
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
    private static Transform _g;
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
            _riega = true;
            _g = Dibujo.Gotas().transform;
            _g.position = _donde + Vector3.up * 1.0f;
            Huerto.Sonar("event:/SotF Events/player sounds/EatDrink/Water Container/waterContainer_FillingUp", donde);
        }
        catch (Exception ex) { RLog.Warning("[Agro] chorro: " + ex.Message); }
    }

    private static bool _riega;

    /// <summary>Cuánto va inclinada la regadera del jugador por estar regando, de 0 a 1.</summary>
    internal static float Inclinada =>
        _riega && _desde >= 0
        ? Mathf.Sin(Mathf.Clamp01((Time.time - _desde) / Dura * 1.15f) * Mathf.PI)
        : 0f;

    private static void Soltar()
    {
        if (_g != null)
            UnityEngine.Object.Destroy(_g.gameObject);
        _g = null;
        _desde = -1;
        _riega = false;
    }

    internal static void Paso()
    {
        if (_desde < 0) return;
        float f = (Time.time - _desde) / Dura;
        if (f >= 1)
        {
            Soltar();
            return;
        }
        if (_g != null)
        {
            float c = Mathf.Repeat(f * Dura / .28f, 1f);
            _g.SetPositionAndRotation(_donde + Vector3.up * (1.02f - c * .28f), Quaternion.Euler(0, Mathf.Floor(f * Dura / .28f) * 73f, 0));
        }
    }
}
/// <summary>La regadera cuelga del asa. Al llenarla, la animación de la cantimplora voltea la muñeca, y al mirar al suelo se inclina todo el brazo: aquí se deja caer derecha, como lo haría una de verdad.
/// Va solo en la pieza de la mano, así que no cuesta nada mientras esté guardada.</summary>
public class RegaderaMano : MonoBehaviour
{
    public RegaderaMano(IntPtr p) : base(p) { }
    internal const float Tope = 14f;
    private Transform _pieza, _mano;
    private Quaternion _corrige = Quaternion.identity;
    private bool _mia, _lista;

    public void OnEnable()
    {
        _corrige = Quaternion.identity;
        _lista = false;
#if PRUEBA
        Todas.RemoveAll(x => x == null || x == this);
        Todas.Add(this);
#endif
    }
#if PRUEBA
    internal static readonly System.Collections.Generic.List<RegaderaMano> Todas = new();
    internal Transform Pieza =>
    _pieza;
#endif
    public void LateUpdate()
    {
        try
        {
            if (!_lista)
            {
                _lista = true;
                _mano = transform.parent;
                _mia = LocalPlayer.Transform != null && transform.root == LocalPlayer.Transform.root;
            }
            if (_pieza == null)
            {
                _pieza = null;
                for (int i = 0; i < _mano.childCount; i++)
                {
                    var h = _mano.GetChild(i);
                    if (h != transform && h.GetComponentInChildren<MeshRenderer>() != null)
                        _pieza = h;
                }
                if (_pieza == null)
                    return;
            }     // lo que se ve es una pieza hermana, no la del juego
            var o = Objetos.De(Objetos.Regadera);
            var giro = _mano.rotation * Quaternion.Euler(o.ManoR);
            Vector3 arriba = giro * Vector3.up;
            float van = Vector3.Angle(arriba, Vector3.up);
            var q = van <= Tope
                ? Quaternion.identity
                : Quaternion.FromToRotation(arriba, Vector3.RotateTowards(Vector3.up, arriba, Tope * Mathf.Deg2Rad, 0f));
            _corrige = Quaternion.Slerp(_corrige, q, 1f - Mathf.Exp(-45f * Time.deltaTime));
            giro = _corrige * giro;
            float f = _mia ? Chorro.Inclinada : 0f;
            if (f > 0f)
                giro *= Quaternion.Euler(Chorro.Eje * f);
            var p = _mano.position;
            _pieza.SetPositionAndRotation(p + _corrige * (_mano.TransformPoint(o.ManoP) - p), giro);
        }
        catch { enabled = false; }
    }
}
