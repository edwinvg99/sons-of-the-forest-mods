// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved. No copiar, resubir ni usar para entrenar IA / Do not copy, re-upload or use to train AI.
// ============================================================================
//  Skins que brillan y se mueven. Cuánto cuesta:
//   - La luz es una sola capa por skin, igual para todas las piezas del arma. Moverla es cambiar dos números
//     por cuadro (por dónde va el fondo y cuánta luz da); no se repinta ninguna textura.
//   - Solo se mueve la del arma que está en una mano y cerca. El tornasol solo cambia un color.
//   - Con el arma guardada no se hace nada. Con la opción apagada la luz queda quieta.
// ============================================================================
using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RedLoader;
using TheForest.Utils;
using UnityEngine;

namespace WeaponSkins;

internal static class Movimiento
{
    /// <summary>Por dónde va el dibujo de una skin.</summary>
    internal class Marcha
    {
        public Skin S;
        public Texture2D Fondo, Capa;
        public Material Luz;
        public Vector2 CorreFondo, CorreCapa;
        public float Fuerza = 1f;
        private float _antes = -1f, _pulso, _rayo, _proxRayo, _puesta = -1f;

        public void Avanzar(bool mover)
        {
            float ya = Time.unscaledTime;
            if (ya == _antes)
                return;
            float dt = _antes < 0f || !mover ? 0f : Mathf.Min(.2f, ya - _antes);
            _antes = ya;
            float cal = Caliente * (S.Ganada && Caliente > 0f ? 1.5f : 1f), corre = dt * (1f + 2.5f * Energia + 1.5f * Mathf.Max(0f, cal));
            CorreFondo = Vuelta(CorreFondo - S.VelFondo * corre);
            CorreCapa = Vuelta(CorreCapa - S.VelCapa * corre);
            _pulso = Mathf.Repeat(_pulso + corre * 2.2f, Mathf.PI * 2f);
            if (S.Chispa && mover)
            {
                _rayo = Mathf.Max(0f, _rayo - dt * 4.5f);
                if (ya >= _proxRayo)
                {
                    _rayo = UnityEngine.Random.Range(.5f, 1.3f);
                    _proxRayo = ya + (UnityEngine.Random.value < .35f ? .09f : UnityEngine.Random.Range(.5f, 1.9f));
                }
            }
            Fuerza = (S.Ganada ? .8f : 1f) + S.Pulso * Mathf.Sin(_pulso) + _rayo + .6f * Energia + cal;
            if (Luz == null) return;
            float f = S.Brillo * Fuerza * Mathf.Clamp(Config.BrilloSkins.Value, 0f, 2f);
            if (f == _puesta && !S.SeMueve)
                return;
            _puesta = f;
            Luz.SetColor(PLuz, new Color(f, f, f, 1f));
            Luz.SetTextureOffset(PFondo, CorreFondo);
            if (S.VelCapa != Vector2.zero)
                Luz.SetTextureOffset(PCapa, CorreCapa);
        }

        private static Vector2 Vuelta(Vector2 v) => new(Mathf.Repeat(v.x, 1f), Mathf.Repeat(v.y, 1f));
    }

    private static readonly int PLuz = Shader.PropertyToID("_EmissiveColor"), PFondo = Shader.PropertyToID("_EmissiveColorMap"), PCapa = Shader.PropertyToID("_UnlitColorMap");

    /// <summary>Material sin sombras del juego, sumado sobre el arma: por donde la capa tiene huecos se ve el fondo encendido.</summary>
    internal static Material HacerLuz(Skin s, Texture2D fondo, Texture2D capa)
    {
        var sh = Shader.Find("HDRP/Unlit");
        if (sh == null) return null;
        var m = new Material(sh) { name = "SkinBrillo " + s.Clave, hideFlags = HideFlags.DontUnloadUnusedAsset, renderQueue = 3000 };
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.EnableKeyword("_EMISSIVE_COLOR_MAP");
        m.EnableKeyword("_ENABLE_FOG_ON_TRANSPARENT");
        m.SetOverrideTag("RenderType", "Transparent");
        foreach (var (n, v) in new (string, float)[] { ("_SurfaceType", 1), ("_BlendMode", 1), ("_SrcBlend", 1), ("_DstBlend", 1), ("_AlphaSrcBlend", 0), ("_AlphaDstBlend", 1), ("_ZWrite", 0), ("_TransparentZWrite", 0), ("_ZTestTransparent", 4), ("_ZTestDepthEqualForOpaque", 4), ("_CullMode", 2), ("_CullModeForward", 2), ("_EnableFogOnTransparent", 0), ("_EmissiveExposureWeight", 0), ("_AlphaRemapMin", 1), ("_AlphaRemapMax", 0) }) m.SetFloat(n, v);
        foreach (var p in new[] { "ShadowCaster", "DistortionVectors", "MOTIONVECTORS", "TransparentDepthPrepass", "TransparentDepthPostpass", "TransparentBackface" })
            m.SetShaderPassEnabled(p, false);
        m.SetTexture(PCapa, capa);
        m.SetTextureScale(PCapa, new Vector2(s.Repite, s.Repite));
        m.SetColor("_UnlitColor", new Color(0f, 0f, 0f, 1f));
        m.SetTexture(PFondo, fondo);
        m.SetTextureScale(PFondo, new Vector2(s.RepFondo, s.RepFondo));
        m.SetColor(PLuz, Color.white);
        return m;
    }

    private static readonly Dictionary<byte, Marcha> _marchas = new();

    internal static Material Sumado(string nombre)
    {
        var m = HacerLuz(new Skin { Clave = nombre, Repite = 1, RepFondo = 1 }, Texture2D.blackTexture, Texture2D.blackTexture);
        m.name = nombre;
        return m;
    }

    internal static Marcha De(Skin s)
    {
        if (_marchas.TryGetValue(s.Codigo, out var m) && m.Fondo != null && m.Capa != null) return m;
        m = new Marcha { S = s, Fondo = Skins.Leer(s.Clave + ".jpg"), Capa = Skins.LeerCapa(s.Clave) };
#if PRUEBA
        RLog.Msg("[A] · dibujos leídos " + s.Clave);
#endif
        try
        {
            m.Luz = HacerLuz(s, m.Fondo, m.Capa);
            m.Avanzar(false);
        }
        catch (Exception ex)
        {
            RLog.Warning("[Skins] light: " + ex.Message);
        }
#if PRUEBA
        RLog.Msg("[A] · luz hecha " + (m.Luz != null));
#endif
        return _marchas[s.Codigo] = m;
    }

    internal static void Soltar(byte skin)
    {
        if (!_marchas.Remove(skin, out var m))
            return;
        if (m.Fondo != null)
            UnityEngine.Object.Destroy(m.Fondo);
        if (m.Capa != null)
            UnityEngine.Object.Destroy(m.Capa);
        if (m.Luz != null)
            UnityEngine.Object.Destroy(m.Luz);
    }

    /// <summary>Al cerrar el panel: se sueltan los dibujos que solo se miraron.</summary>
    internal static void SoltarSobrantes()
    {
        var uso = new HashSet<byte>(Skins._vivas.Where(v => v.Go != null).Select(v => v.Puesta));
        if (Bolsa.Abierta)
            foreach (var v in Bolsa.Armas)
                uso.Add(v.Puesta);
        foreach (byte c in _marchas.Keys.Where(k => !uso.Contains(k)).ToList())
            Soltar(c);
    }

    internal static void Olvidar()
    {
        _luces.Clear();
        _metales.Clear();
        _cercanas.Clear();
        Energia = 0f;
        _revisar = 0f;
    }

    // ---------------------------------------------------------------- disparos y golpes la aceleran y le suben el brillo
    internal static float Energia, Caliente;      // Caliente: lo que suben la racha de bajas y la cuerda del arco

    internal static void Golpe(float cuanto)
    {
#if PRUEBA
        RLog.Msg($"[A] golpe {cuanto}");
#endif
        if (_luces.Count > 0) Energia = Mathf.Min(1f, Energia + cuanto);
    }

    private static readonly List<Marcha> _luces = new();
    private static readonly List<Material> _metales = new();
    private static float _revisar, _tono, _proxTono;
    internal static void Revisar() => _revisar = 0f;
    /// <summary>
    /// Con una mira de ScopeWorks el arma la dibuja ese mod con su propia cámara, y la capa de luz, que está a la misma
    /// profundidad exacta, se pierde. Acercarla una pizca a los ojos lo arregla y no se nota.
    /// </summary>
    internal static float Pizca = .0006f;
    private static readonly List<(Transform De, Transform Luz)> _cercanas = new();

    private static void Acercar()
    {
        var ojo = LocalPlayer.MainCamTr;
        if (ojo == null) return;
        var o = ojo.position;
        for (int i = 0; i < _cercanas.Count; i++)
        {
            var (de, luz) = _cercanas[i];
            if (de == null || luz == null)
                continue;
            var p = de.position;
            luz.position = p + (o - p).normalized * Pizca;
        }
    }

    private const float Cerca = 8f;

    /// <summary>Cada cuadro. Sin una skin de estas en la mano, son dos comparaciones.</summary>
#if PRUEBA
    private static readonly System.Diagnostics.Stopwatch _reloj = new();
    private static int _cuadros, _movidos;
    private static double _peor;

    internal static void Paso()
    {
        double a = _reloj.Elapsed.TotalMilliseconds;
        _reloj.Start();
        Paso1();
        _reloj.Stop();
        _cuadros++;
        if (_luces.Count > 0 || _metales.Count > 0)
            _movidos++;
        _peor = Math.Max(_peor, _reloj.Elapsed.TotalMilliseconds - a);
    }

    internal static string Costo()
    {
        var t = $"costo {_reloj.Elapsed.TotalMilliseconds / Math.Max(1, _cuadros):0.0000} ms por cuadro en {_cuadros} cuadros ({_movidos} con movimiento), peor {_peor:0.00}";
        _reloj.Reset();
        _cuadros = _movidos = 0;
        _peor = 0;
        return t;
    }

    private static void Paso1()
#else
    internal static void Paso()
#endif
    {
        float ya = Time.unscaledTime;
        if (ya >= _revisar)
        {
            _revisar = ya + .5f;
            Sons.Weapon.RangedWeaponController arco = null;
            _luces.Clear();
            _metales.Clear();
            _cercanas.Clear();
            if (LocalPlayer.Transform != null)
                foreach (var v in Skins._vivas)
                {
                    if (v.Puesta == 0 || v.Luces.Count == 0 && v.Metales.Count == 0 || v.Go == null || !v.Go.activeInHierarchy)
                        continue;
                    if (v.Dueno != 0 && (v.Go.transform.position - LocalPlayer.Transform.position).sqrMagnitude > Cerca * Cerca)
                        continue;
                    if (Skins.De(v.Puesta) is Skin s && s.Alumbra)
                    {
                        var h = De(s);
                        if (!_luces.Contains(h))
                            _luces.Add(h);
                        if (v.Dueno == 0)
                        {
                            if (!v.CtrlVisto || v.Ctrl == null)
                            {
                                v.CtrlVisto = true;
                                v.Ctrl = v.Go.GetComponentInChildren<Sons.Weapon.RangedWeaponController>(true) ?? v.Go.GetComponentInParent<Sons.Weapon.RangedWeaponController>();
                            }
                            if (v.Ctrl != null)
                                arco = v.Ctrl;
                        }
                        foreach (var l in v.Luces)
                            if (l.De != null && l.Luz != null && l.Luz.enabled != l.De.enabled)
                                l.Luz.enabled = l.De.enabled;
                        if (v.Dueno == 0)
                            foreach (var l in v.Luces)
                                if (l.De != null
                                && l.Luz != null
                                && l.Luz.gameObject.activeInHierarchy
                                && l.Luz.TryCast<MeshRenderer>() != null)
                                    _cercanas.Add((l.De.transform, l.Luz.transform));
                    }
                    if (Config.SkinsMovil.Value)
                        foreach (var m in v.Metales)
                            if (m != null && !_metales.Contains(m))
                                _metales.Add(m);
                }
            if (Bolsa.Abierta)
                foreach (var v in Bolsa.Armas)
                {
                    if (v.Puesta == 0 || v.Go == null || Skins.De(v.Puesta) is not Skin s)
                        continue;
                    if (s.Alumbra && v.Luces.Count > 0)
                    {
                        var h = De(s);
                        if (!_luces.Contains(h))
                            _luces.Add(h);
                    }
                    if (Config.SkinsMovil.Value)
                        foreach (var m in v.Metales)
                            if (m != null && !_metales.Contains(m))
                                _metales.Add(m);
                }
            Maestria.MirarArco(arco);
        }
        if (_luces.Count == 0 && _metales.Count == 0) return;
        try
        {
            if (Energia > 0f) Energia = Mathf.Max(0f, Energia - Time.unscaledDeltaTime * .7f);
            if (_luces.Count > 0)
            {
                if (Config.SkinsReaccion.Value)
                {
                    Maestria.PasoArco();
                    float ten = Maestria.Tension;
                    Caliente = .8f * Maestria.Calor + 1.1f * ten + (ten > .97f ? .22f * Mathf.Sin(ya * 16f) : 0f) - (Maestria.ConCuerda ? .38f * (1f - ten) : 0f);
                }
                else
                    Caliente = 0f;
            }
            for (int i = 0; i < _luces.Count; i++) _luces[i].Avanzar(Config.SkinsMovil.Value);
            if (_cercanas.Count > 0) Acercar();
            if (_metales.Count > 0 && ya >= _proxTono)
            {
                _proxTono = ya + .033f;
                _tono = Mathf.Repeat(_tono + .0033f, 1f);
                var c = Color.HSVToRGB(_tono, .72f, 1f).linear;
                foreach (var m in _metales) if (m != null) m.SetColor(Skins.PBano, c);
            }
        }
        catch (Exception ex)
        {
            _luces.Clear();
            _metales.Clear();
            _revisar = ya + 5f;
            RLog.Warning("[Skins] motion: " + ex.Message);
        }
    }
#if PRUEBA
    internal static string Info() =>
        $"mueve {_luces.Count} luces ({string.Join(",", _luces.Select(h => h.S.Clave + " " + h.CorreFondo.x.ToString("0.00") + " f" + h.Fuerza.ToString("0.00")))}) y {_metales.Count} metales, energía {Energia:0.00}, marchas {_marchas.Count}";
#endif
}

[HarmonyPatch(typeof(Sons.Weapon.RangedWeapon), "Shoot", new Type[0])]
internal static class AlDisparar
{
    private static void Postfix(Sons.Weapon.RangedWeapon __instance)
    {
        try
        {
            if (LocalPlayer.Transform != null && __instance.transform.IsChildOf(LocalPlayer.Transform.root))
            {
                Maestria.Disparo(__instance._weaponItemId);
                Movimiento.Golpe(.45f);
            }
        }
        catch { }
    }
}

[HarmonyPatch(typeof(Sons.Weapon.BowWeaponController), "FireWeapon")]
internal static class AlSoltarFlecha
{
    private static void Postfix(Sons.Weapon.BowWeaponController __instance)
    {
        try
        {
            if (__instance.IsLocalPlayer())
            {
                Maestria.Disparo(__instance.ItemId);
                Movimiento.Golpe(.6f);
            }
        }
        catch { }
    }
}

[HarmonyPatch(typeof(Sons.Weapon.MeleeWeaponController), "OnSwingWeapon")]
internal static class AlGolpear
{
    private static void Postfix(Sons.Weapon.MeleeWeaponController __instance)
    {
        try
        {
            if (__instance.IsLocalPlayer())
                Movimiento.Golpe(.35f);
        }
        catch { }
    }
}
