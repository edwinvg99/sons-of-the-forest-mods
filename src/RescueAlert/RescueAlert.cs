// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved. No copiar, resubir ni usar para entrenar IA / Do not copy, re-upload or use to train AI.
// ============================================================================
//  Rescue Alert - mod propio para Sons Of The Forest (RedLoader)
//    - avisa cuando un compañero cae: quién, de qué y dónde (marca en pantalla y columna de luz);
//    - al revivir: unos segundos sin recibir daño y energía suficiente para correr;
//    - avisa antes de que el hambre o la sed te maten, y cuando le pasa a un compañero.
//  Yo.cs: lo del propio jugador. Otros.cs: los compañeros. Red.cs: el paquete. Dibujo.cs: la pantalla.
// ============================================================================
using System;
using Il2CppInterop.Runtime.Injection;
using RedLoader;
using SonsSdk;
using SonsSdk.Attributes;
using SUI;
using TheForest.Utils;
using UnityEngine;

namespace RescueAlert;

[SettingsUiMode(SettingsUiMode.ESettingsUiMode.OptIn)]
public static class Config
{
    public static ConfigCategory Category { get; private set; }

    [SettingsUiInclude] public static ConfigEntry<bool> Avisos { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<bool> Luz { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<bool> Necesidades { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<bool> NecesidadesOtros { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<float> Umbral { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<float> Proteccion { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<float> Energia { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<float> Reponer { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<float> Tamano { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<bool> Textos { get; private set; }

    public static void Init()
    {
        static string T(string es, string en) => Comun.Idioma.T(es, en);
        Category = ConfigSystem.CreateFileCategory("RescueAlert", "Rescue Alert", "RescueAlert.cfg");
        Textos = Comun.EnPantalla.Crear(Category);
        Avisos = Category.CreateEntry("avisos", true, T("Avisar cuando alguien cae", "Alert when someone goes down"),
            T("Muestra quién cayó, de qué y una marca para llegar.", "Shows who went down, why, and a marker to reach them."));
        Luz = Category.CreateEntry("luz", true, T("Columna de luz sobre el caído", "Light beam over the downed player"),
            T("Una columna roja que se ve por encima de los árboles.", "A red beam you can see above the trees."));
        Necesidades = Category.CreateEntry("necesidades", true, T("Avisar mi sed y mi hambre", "Warn about my thirst and hunger"),
            T("Avisa antes de que te maten, encima de los indicadores de vida.", "Warns you before they kill you, above the health display."));
        NecesidadesOtros = Category.CreateEntry("necesidades_otros", true, T("Avisar la sed y el hambre de los demás", "Warn about teammates' thirst and hunger"),
            T("Avisa cuando un compañero está a punto de morir por eso.", "Warns you when a teammate is about to die from it."));
        Umbral = Category.CreateEntry("umbral", 25f, T("Avisar desde (%)", "Warn from (%)"),
            T("Con cuánta agua o comida empieza el aviso.", "How much water or food is left when the warning starts."));
        Umbral.SetRange(10f, 50f);
        Proteccion = Category.CreateEntry("proteccion", 2f, T("Protección al revivir (segundos)", "Protection after revive (seconds)"),
            T("Tiempo sin recibir daño desde que vuelves a moverte. 0 = apagada.", "Time without taking damage once you can move again. 0 = off."));
        Proteccion.SetRange(0f, 10f);
        Energia = Category.CreateEntry("energia", 50f, T("Energía mínima al revivir (%)", "Minimum stamina after revive (%)"),
            T("Para que puedas correr apenas te levantas. 0 = como el juego.", "So you can run as soon as you get up. 0 = same as the game."));
        Energia.SetRange(0f, 100f);
        Reponer = Category.CreateEntry("reponer", 20f, T("Agua y comida al revivir de sed o hambre (%)", "Water and food after dying of thirst or hunger (%)"),
            T("Mínimo con el que te levantas, para no caer otra vez enseguida. 0 = como el juego.", "The least you get up with, so you don't go down again right away. 0 = same as the game."));
        Reponer.SetRange(0f, 50f);
        Tamano = Category.CreateEntry("tamano", 1f, T("Tamaño de los avisos", "Alert size"), T("1 = normal.", "1 = normal."));
        Tamano.SetRange(0.6f, 2f);
    }
}

public class RescateMod : SonsMod
{
    protected override void OnSdkInitialized()
    {
        Config.Init();      // aquí ya se sabe el idioma del juego
        Comun.AjustesPropios.Crear(this, typeof(Config));
        Ayuda.Crear();
        Comun.Interruptor.Crear("RescueAlert", () =>
        {
            Otros.Olvidar();
            Dibujo.Olvidar();
        });
        ClassInjector.RegisterTypeInIl2Cpp<Reloj>();
        ClassInjector.RegisterTypeInIl2Cpp<Dibujo>();
        var go = new GameObject("RescueAlert");
        UnityEngine.Object.DontDestroyOnLoad(go);
        go.hideFlags = HideFlags.HideAndDontSave;
        go.AddComponent<Dibujo>();
        go.AddComponent<Reloj>();
        var h = new HarmonyLib.Harmony("edwingg.rescuealert");
        try
        {
            SonsSdk.Networking.Packets.Register(Red.Aviso);
            h.PatchAll(typeof(PaquetePerdido));
        }
        catch (Exception ex)
        {
            RLog.Warning("[Rescue] network: " + ex.Message);
        }
        Yo.Instalar(h);
        SdkEvents.OnWorldExited.Subscribe(Olvidar);
        RLog.Msg("Rescue Alert 1.1.0 loaded.");
    }

    private static void Olvidar()
    {
        Yo.Olvidar();
        Otros.Olvidar();
        Red.Olvidar();
        Dibujo.Olvidar();
    }
}

/// <summary>Un solo reloj para todo. Los compañeros y las necesidades se miran cuatro veces por segundo, no en cada cuadro.</summary>
public class Reloj : MonoBehaviour
{
    public Reloj(IntPtr ptr) : base(ptr) { }
    private float _prox;
    private static float _aviso = -999f;

    private void Update()
    {
#if PRUEBA
        Prueba.Paso();
        long t0 = System.Diagnostics.Stopwatch.GetTimestamp();
#endif
        try
        {
            if (LocalPlayer.Transform == null)
            {
                Dibujo.Encender(false);
                return;
            }
            Yo.Paso();
            if (Time.unscaledTime >= _prox)
            {
                _prox = Time.unscaledTime + 0.25f;
                Red.Saludar();
                Yo.Revisar();
                Otros.Revisar();
            }
            Otros.Paso();
            Dibujo.Encender(Dibujo.Hay);
        }
        catch (Exception ex) { Fallo(ex); }
#if PRUEBA
        finally
        {
            Prueba.Ticks += System.Diagnostics.Stopwatch.GetTimestamp() - t0;
            Prueba.Vueltas++;
        }
#endif
    }

    internal static void Fallo(Exception ex)
    {
        if (Time.unscaledTime - _aviso > 60f)
        {
            _aviso = Time.unscaledTime;
            RLog.Error("[Rescue] " + ex);
        }
    }
}
