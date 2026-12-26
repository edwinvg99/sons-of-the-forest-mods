// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved. No copiar, resubir ni usar para entrenar IA / Do not copy, re-upload or use to train AI.
// Precise Bow Aim - Sons Of The Forest (RedLoader). La parte que trabaja está en CurvaTiro.cs; aquí van las opciones y el arranque.
using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using RedLoader;
using SonsSdk;
using SonsSdk.Attributes;
using TheForest.Utils;
using UnityEngine;
using static Comun.Idioma;

namespace PreciseBowAim;

[SettingsUiMode(SettingsUiMode.ESettingsUiMode.OptIn)]
public static class Config
{
    public static ConfigCategory Category { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<bool> Activado { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<bool> Curva { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<string> Para { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<float> Grosor { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<string> PuntoColor { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<float> PuntoTam { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<bool> ZoomArco { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<float> ZoomCuanto { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<bool> VistaCostado { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<float> VistaArriba { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<float> VistaLado { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<float> ZoomTiempo { get; private set; }

    public static void Init()
    {
        var c = Category = ConfigSystem.CreateFileCategory("PreciseBowAim", T("Puntería precisa del arco", "Precise Bow Aim"), "PreciseBowAim.cfg");
        Activado = c.CreateEntry("activado", true, T("Puntería activada", "Aim helper enabled"), T("Enciende o apaga todo: curva, zoom y vista de costado.", "Turns everything on or off: curve, zoom and side view."));
        Curva = c.CreateEntry("curva_tiro", true, T("Curva de tiro", "Shot curve"), T("Muestra por dónde va a ir la flecha o la piedra.", "Shows where the arrow or stone will fly."));
        Para = c.CreateEntry("para", T("Arcos y tirachinas", "Bows and slingshot"), T("Curva para", "Curve for"), T("Con qué armas sale la curva.", "Which weapons show the curve."));
        Opciones(Para, new[] { T("Arcos y tirachinas", "Bows and slingshot"), T("Solo arcos", "Bows only"), T("Solo tirachinas", "Slingshot only") }, ParaTodos);
        Grosor = c.CreateEntry("grosor", 1f, T("Grosor de la curva", "Curve thickness"), T("1 es como la trae el juego.", "1 is the game's own thickness."));
        Grosor.SetRange(0.5f, 4f);
        PuntoColor = c.CreateEntry("punto_color", T("Rojo", "Red"), T("Color del punto", "Dot color"), T("El punto marca dónde va a pegar el tiro.", "The dot marks where the shot will hit."));
        Opciones(PuntoColor, new[] { T("Rojo", "Red"), T("Verde", "Green"), T("Azul", "Blue"), T("Amarillo", "Yellow"), T("Blanco", "White") }, ColorTodos);
        PuntoTam = c.CreateEntry("punto_tam", 5f, T("Tamaño del punto", "Dot size"), T("Se ve del mismo tamaño de cerca y de lejos.", "It looks the same size near and far."));
        PuntoTam.SetRange(1f, 21f);
        ZoomArco = c.CreateEntry("zoom_arco", true, T("Zoom al tensar el arco", "Zoom at full draw"), T("Acerca la vista cuando el arco queda tensado del todo.", "Zooms in once the bow is fully drawn."));
        ZoomCuanto = c.CreateEntry("zoom_cuanto", 1.4f, T("Cuánto acerca", "Zoom amount"), T("1 es sin zoom, 2 se ve el doble de cerca.", "1 is no zoom, 2 looks twice as close."));
        ZoomCuanto.SetRange(1.1f, 3.1f);
        VistaCostado = c.CreateEntry("vista_costado", true, T("Ver la curva de costado", "Side view of the curve"), T("Al tensar el arco, corre la vista para que el arco no tape la caída.", "At full draw, shifts the view so the bow does not cover the drop."));
        VistaArriba = c.CreateEntry("vista_arriba", 30f, T("Cuánto sube la vista (cm)", "View height (cm)"), T("Más alto deja ver mejor la caída.", "Higher shows the drop better."));
        VistaArriba.SetRange(0f, 100f);
        VistaLado = c.CreateEntry("vista_lado", 40f, T("Cuánto se corre a la derecha (cm)", "View shift to the right (cm)"), T("En negativo se corre a la izquierda.", "Negative values shift it to the left."));
        VistaLado.SetRange(-100f, 100f);
        ZoomTiempo = c.CreateEntry("zoom_tiempo", 0.3f, T("Cuánto tardan el zoom y la vista (segundos)", "Zoom and view time (seconds)"), T("Menos es más brusco, más es más suave.", "Lower is snappier, higher is smoother."));
        ZoomTiempo.SetRange(0.1f, 1.1f);
    }

    // Lo guardado puede estar en el otro idioma: se reconoce y se traduce.
    private static readonly string[] ParaTodos = { "Arcos y tirachinas", "Bows and slingshot", "Solo arcos", "Bows only", "Solo tirachinas", "Slingshot only" };
    private static readonly string[] ColorTodos = { "Rojo", "Red", "Verde", "Green", "Azul", "Blue", "Amarillo", "Yellow", "Blanco", "White" };

    private static void Opciones(ConfigEntry<string> e, string[] nombres, string[] todos)
    {
        e.Value = nombres[Cual(e.Value, todos)];
        e.SetOptions(nombres);
    }

    private static int Cual(string v, string[] todos)
    {
        int i = Array.IndexOf(todos, v);
        return i < 0 ? 0 : i / 2;
    }

    internal static int CualPara => Cual(Para.Value, ParaTodos);
}

public class PreciseBowAimMod : SonsMod
{
    private const string Version = "1.1.0";
    private static bool _listo;

    // RedLoader anota lo que corre en cada cuadro al crear el mod, no después.
    public PreciseBowAimMod()
    {
        OnUpdateCallback = () =>
        {
            if (_listo) CurvaTiro.Actualizar();
        };
    }

    protected override void OnSdkInitialized()
    {
        Config.Init();      // aquí ya se sabe el idioma del juego
        Comun.AjustesPropios.Crear(this, typeof(Config));
        Ayuda.Crear();
        Comun.Interruptor.Crear("PreciseBowAim", CurvaTiro.Apagar);
        // AjustesHUD trae esta misma puntería: con los dos, cada tiro se corregiría dos veces.
        if (AccessTools.TypeByName("AjustesHUD.CurvaTiro") != null)
        {
            RLog.Msg("[BowAim] AjustesHUD already includes this: standing by.");
            return;
        }
        try
        {
            CurvaTiro.Instalar(new HarmonyLib.Harmony("edwingg.PreciseBowAim"));
            _listo = true;
            CurvaTiro.ConvivirConNebula(new HarmonyLib.Harmony("edwingg.PreciseBowAim.Nebula"));
            RLog.Msg($"Precise Bow Aim {Version} loaded.");
        }
        catch (Exception ex) { RLog.Error("[BowAim] Could not start: " + ex); }
    }
}

internal static partial class CurvaTiro
{
    /// <summary>Con los mods apagados: se quita la curva y se devuelve la vista.</summary>
    internal static void Apagar()
    {
        Soltar();
        Devolver();
    }

    private static void LeerOpciones()
    {
        _on = Config.Activado.Value;
        _ancho = Mathf.Clamp(Config.Grosor.Value, 0.5f, 4f);
        _para = Config.CualPara switch { 1 => Arco, 2 => Tirachinas, _ => Arco | Tirachinas };
    }

    // ------------------------------------------------------------ junto con el menú Nebula
    // Nebula tiene su propia línea de puntería y, encendida, borra la curva del juego. Con las armas que atiende este mod
    // la suya se queda quieta; con las demás (ballesta, piedras) sigue igual, y también si aquí apagas la curva.
    private static List<Vector3> _puntosNebula;
    private static FieldInfo _marcaNebula;
    private static bool _trabajoNebula;

    public static void ConvivirConNebula(HarmonyLib.Harmony h)
    {
        try
        {
            var t = AccessTools.TypeByName("NebulaMenu.Aim");
            var m = t == null ? null : AccessTools.Method(t, "LateUpdate");
            if (m == null) return;
            _puntosNebula = AccessTools.Field(t, "Points")?.GetValue(null) as List<Vector3>;
            _marcaNebula = AccessTools.Field(t, "Impact");
            h.Patch(m, prefix: new HarmonyMethod(typeof(CurvaTiro), nameof(TurnoDeNebula)));
        }
        catch (Exception ex) { RLog.Warning("[BowAim] Nebula: " + ex.Message); }
    }

    public static bool TurnoDeNebula()
    {
        try
        {
            if (!_on || !Config.Curva.Value) return _trabajoNebula = true;
            int id = LocalPlayer.Inventory?.RightHandItem?._itemID ?? 0;
            if ((_para & (id is 443 or 360 ? Arco : id == 459 ? Tirachinas : 0)) == 0) return _trabajoNebula = true;
            if (_trabajoNebula)
            {
                // Venía trabajando ella: se borra lo que dejó dibujado y se le devuelve al arma lo que le escondió.
                _trabajoNebula = false;
                _puntosNebula?.Clear();
                _marcaNebula?.SetValue(null, null);
                if (_arma != null)
                {
                    _arma.ShowImpactLocation(_visible);
                    if (_arma._trajectoryPathInstance != null) _arma._trajectoryPathInstance.enabled = true;
                    var marca = _arma._impactTargetInstance;
                    if (marca != null)
                    {
                        marca.transform.localScale = _arma._impactTargetPrefab != null
                        ? _arma._impactTargetPrefab.transform.localScale
                        : Vector3.one;
                        foreach (var r in marca.GetComponentsInChildren<Renderer>(true))
                            r.enabled = true;
                    }
                    _pintada = IntPtr.Zero;
                }
            }
            return false;
        }
        catch (Exception ex)
        {
            Avisar(ex);
            return true;
        }
    }
}
