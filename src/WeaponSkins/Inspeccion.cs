// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved. No copiar, resubir ni usar para entrenar IA / Do not copy, re-upload or use to train AI.
// ============================================================================
//  Inspeccionar el arma (tecla L). Dos formas:
//   - Las armas que traen su animación de "primera mirada" la repiten (la del propio juego).
//   - Las demás hacen un giro: los brazos y el arma se ladean juntos, a un lado y al otro.
//  Sin inspeccionar no gasta nada: el componente del giro está apagado.
// ============================================================================
using System;
using System.Collections.Generic;
using RedLoader;
using Sons.Inventory;
using Sons.Items.Core;
using Sons.Weapon;
using TheForest.Utils;
using UnityEngine;

namespace WeaponSkins;

internal static class Inspeccion
{
    internal static Giro Giro;

    internal static void Olvidar()
    {
        _actual = 0;
        if (Giro != null) Giro.Parar();
    }

    internal static HeldControllerBase EnLaMano()
    {
        var inv = LocalPlayer.Inventory;
        if (inv == null) return null;
        foreach (var v in Skins._vivas)
        {
            if (v.Dueno != 0 || v.Go == null || !v.Go.activeInHierarchy || !inv.HasInSlot(EquipmentSlot.RightHand, v.Arma))
                continue;
            var c = v.Go.GetComponentInChildren<HeldControllerBase>(false) ?? v.Go.GetComponentInParent<HeldControllerBase>();
            if (c != null)
                return c;
        }
        return null;
    }

    /// <summary>Mientras se mira el arma, con la animación del juego o con el giro.</summary>
    internal static bool Mirando_ => _actual != 0 || Giro != null && Giro.enabled;
    private static int _reposo;

    private static bool Mirando(Animator an) =>
        _actual != 0
        && an != null
        && (an.GetCurrentAnimatorStateInfo(CapaBrazos).shortNameHash == _actual
        || an.IsInTransition(CapaBrazos) && an.GetNextAnimatorStateInfo(CapaBrazos).shortNameHash == _actual);

    private static void Cortar(Animator an)
    {
        _actual = 0;
        if (_reposo != 0)
            an.CrossFadeInFixedTime(_reposo, .2f, CapaBrazos);
    }

    internal static void Paso(bool panel)
    {
        // mientras mira el arma: disparar o apuntar lo corta
        if (_actual != 0)
        {
            var an = LocalPlayer.Animator;
            if (Time.time > _hasta || an == null || Time.time > _hasta - 11.6f && !Mirando(an))
                _actual = 0;
            else if (!panel && (Input.GetMouseButtonDown(0) || Input.GetMouseButtonDown(1))) Cortar(an);
        }
        if (!Input.GetKeyDown(Config.TeclaInspeccion.Value)) return;
        if (panel || !Config.Inspeccionar.Value || Cursor.lockState != CursorLockMode.Locked || LocalPlayer.Transform == null)
            return;
        try { Empezar(); } catch (Exception ex) { RLog.Warning("[Inspect] " + ex.Message); }
    }

    // animaciones de "primera mirada" del juego, por arma
    private static readonly Dictionary<int, string> DelJuego = new()
    {
        [355] = "PlayerAnim_PistolFirstTimeEquip",
        [358] = "PlayerAShotgunFirstGet",
        [361] = "RifleFirstTimeEquip",
        [386] = "RevolverFirstTimeEquip",
        [353] = "StunGunFirstTimeEquip",
        [365] = "crossbowFirstLook",
        [367] = "KatanaFirstTime",
        [359] = "MacheteFirstLook",
        [663] = "PickaxeFirstLook",
        [396] = "TaserStickFirstTime",
        [340] = "GuitarFirstLook",
        [394] = "ChainsawFirstGet",
        [522] = "RopeGunFirstGet",
    };
    private const int CapaBrazos = 2;
    private static int _actual;
    private static float _hasta;

    internal static void Empezar()
    {
        var an = LocalPlayer.Animator;
        if (Giro != null && Giro.enabled)
        {
            Giro.Terminar();
            return;
        }
        if (Mirando(an))
        {
            Cortar(an);
            return;
        }
        var c = EnLaMano();
        if (c == null || c.IsFirstLookRunning || !c.IsItemIdle() || LocalPlayer.IsInMidAction)
            return;
        if (DelJuego.TryGetValue(c.ItemId, out var estado))
        {
            int h = Animator.StringToHash(estado);
            if (an.HasState(CapaBrazos, h))
            {
                _reposo = an.GetCurrentAnimatorStateInfo(CapaBrazos).fullPathHash;
                _actual = h;
                _hasta = Time.time + 12f;
                an.CrossFadeInFixedTime(h, .25f, CapaBrazos);
                return;
            }
        }
        if (Giro == null)
        {
            var go = new GameObject("ArmasInspeccion") { hideFlags = HideFlags.HideAndDontSave };
            UnityEngine.Object.DontDestroyOnLoad(go);
            Giro = go.AddComponent<Giro>();
        }
        Giro.Empezar(c);
    }
}

public class Giro : MonoBehaviour
{
    public Giro(IntPtr p) : base(p) { }
    private HeldControllerBase _arma;
    private float _t;
    private readonly List<Transform> _partes = new();
    private Vector3 _centro, _meta;
    private readonly List<(Transform t, Vector3 p, Quaternion r)> _antes = new();
    // segundo, giro (cabeceo, guiñada, ladeo) y cuánto se trae el arma al centro de la vista
    private static readonly (float s, Vector3 g, float c)[] Pasos =
    {
        (0f,   Vector3.zero,          0f),
        (.55f, new(-10f, -28f, 32f),  .85f),
        (1.80f,new(-5f, -42f, 42f),   .90f),
        (2.50f,new(-8f, 42f, -24f),   .90f),
        (3.70f,new(-4f, 62f, -34f),   .90f),
        (4.35f,Vector3.zero,          0f),
    };
    private static float Fin => Pasos[^1].s;

    [Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
    internal void Empezar(HeldControllerBase c)
    {
        _arma = c;
        _t = 0f;
        _partes.Clear();
        _antes.Clear();
        var pecho = LocalPlayer.RightHandTransform;
        while (pecho != null && pecho.name != "Spine2")
            pecho = pecho.parent;
        if (pecho == null)
            return;
        for (int i = 0; i < pecho.childCount; i++)
        {
            var h = pecho.GetChild(i);
            if (h.name is "LeftShoulder" or "RightShoulder" or "WeaponRoot")
                _partes.Add(h);
        }
        var cam = LocalPlayer.MainCamTr;
        bool hay = false;
        Bounds b = default;
        foreach (var r in c.GetComponentsInChildren<Renderer>(false))
        {
            if (r.TryCast<MeshRenderer>() == null && r.TryCast<SkinnedMeshRenderer>() == null)
                continue;
            if (!hay)
            {
                b = r.bounds;
                hay = true;
            }
            else
                b.Encapsulate(r.bounds);
        }
        _centro = cam.InverseTransformPoint(hay ? b.center : LocalPlayer.RightHandTransform.position);
        // si la mano izquierda no agarra el arma, se queda quieta
        if (hay)
        {
            var caja = b;
            caja.Expand(.16f);
            _partes.RemoveAll(h => h.name == "LeftShoulder" && !Mano(h, caja));
        }
        float largo = hay ? b.size.magnitude : .3f;
        _meta = new Vector3(.02f, -.05f - .3f * Mathf.Clamp((hay ? b.size.y : 0f) - .35f, 0f, .6f), Mathf.Clamp(largo * 1.2f, .5f, 1.15f));
        enabled = true;
    }

    [Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
    private static bool Mano(Transform hombro, Bounds caja)
    {
        foreach (var t in hombro.GetComponentsInChildren<Transform>())
            if (t.name == "LeftHand")
                return caja.Contains(t.position);
        return true;
    }

    internal void Terminar()
    {
        if (_t < Fin - .5f) _t = Mathf.Max(_t, Fin - Mathf.Min(.65f, _t));
    }

    internal void Parar()
    {
        Devolver();
        _partes.Clear();
        _arma = null;
        enabled = false;
    }

    private void Awake() => enabled = false;

    private void Devolver()
    {
        foreach (var a in _antes)
            if (a.t != null)
            {
                a.t.localPosition = a.p;
                a.t.localRotation = a.r;
            }
        _antes.Clear();
    }

    private void Update()
    {
        Devolver();      // antes de que el juego anime este cuadro
        _t += Time.deltaTime;
        if (_t >= Fin || _arma == null || !_arma.gameObject.activeInHierarchy || LocalPlayer.Transform == null)
        {
            Parar();
            return;
        }
        if (_t < Fin - .5f && (Input.GetMouseButton(0) || Input.GetMouseButton(1) || !_arma.IsItemIdle())) Terminar();
    }

    private void LateUpdate()
    {
        if (_arma == null) return;
        int i = 1;
        while (i < Pasos.Length - 1 && Pasos[i].s < _t) i++;
        var a = Pasos[i - 1];
        var b = Pasos[i];
        float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((_t - a.s) / (b.s - a.s)));
        var g = Vector3.Lerp(a.g, b.g, k);
        var c = (_meta - _centro) * Mathf.Lerp(a.c, b.c, k);
        var cam = LocalPlayer.MainCamTr;
        var pivote = cam.TransformPoint(_centro);
        var q = cam.rotation * Quaternion.Euler(g) * Quaternion.Inverse(cam.rotation);
        var corre = cam.TransformVector(c);
        foreach (var h in _partes)
        {
            if (h == null) continue;
            _antes.Add((h, h.localPosition, h.localRotation));
            h.SetPositionAndRotation(pivote + q * (h.position - pivote) + corre, q * h.rotation);
        }
    }
}
