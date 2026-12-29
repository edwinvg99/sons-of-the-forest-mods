// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// Un huerto de verdad: azada, nueve cultivos que necesitan agua y buena tierra, semillas que mejoran, abonos, plagas, comidas, y todo compartido entre los jugadores.
using System;
using System.Linq;
using RedLoader;
using Sons.Items.Core;
using SonsSdk;
using SonsSdk.Attributes;
using TheForest.Utils;
using UnityEngine;
namespace Agricultura;

public class AgriculturaMod : SonsMod, IOnBeforeLoadSaveReceiver, IOnAfterLoadSaveReceiver, IOnAfterSpawnReceiver
{
#if PRUEBA
    public AgriculturaMod()
    {
        OnUpdateCallback = () =>
        {
            Prueba.Paso();
            Prueba.PasoKelvin();
            Prueba.PasoRed();
            Prueba.Pulso();
            Prueba.Enfoca();
        };
    }
#else
    public AgriculturaMod() { OnUpdateCallback = Huerto.Paso; }
#endif
    private static void Dice(string m) => RLog.Msg("[Agro] " + m);

    protected override void OnSdkInitialized()
    {
        Il2CppInterop.Runtime.Injection.ClassInjector.RegisterTypeInIl2Cpp<Cartel>();
        Il2CppInterop.Runtime.Injection.ClassInjector.RegisterTypeInIl2Cpp<Bolsa>();
        Config.Init();
        Comun.AjustesPropios.Crear(this, typeof(Config));
        Ayuda.Crear();
        EnTelefono.Crear();
        Comun.Ruidos.Inicia("Agricultura");
        Comun.Interruptor.Crear("Agricultura", () =>
        {
            Cartel.Quitar();
            Bolsa.Cerrar();
            Kelvin.Pausa();
        }, null, "Arepa", "Objetos", "Accesos", "Obras", "Regadera", "Semillas.AlAbrir");
        Red.Registrar();
        Kelvin.Registrar();
        SdkEvents.OnWorldExited.Subscribe(Huerto.Olvidar);
        SdkEvents.OnWorldExited.Subscribe(Arepa.Olvidar);
        SdkEvents.OnWorldExited.Subscribe(Objetos.Olvidar);
        SdkEvents.OnWorldExited.Subscribe(Recetas.Olvidar);
        Dice("listo");
    }

    protected override void OnSonsSceneInitialized(ESonsScene s)
    {
        Dice($"escena {s}; jugador {LocalPlayer.Transform != null}; fabricación {Sons.Crafting.CraftingSystem.Instance != null}");
        if (s == ESonsScene.Game)
        {
            if (Azada.Vale())
            {
                Obras.Entrar();
                Huerto.Entrar();
            }
            else
                Obras.Fuera();
            Azada.EnElMundo("escena");
        }
        else
        {
            Huerto.Olvidar();
            Azada.OtraPartida();
        }
#if PRUEBA
        if (s == ESonsScene.Game)
            try
            {
                var c = LocalPlayer.Inventory._inventoryCutscene._inventoryCameraController;
                Dice($"visión de fábrica al cargar {c._defaultFieldOfView} / {c._camera.fieldOfView}");
            }
            catch (Exception ex)
            {
                Dice("visión: " + ex.Message);
            }
#endif
    }

    protected override void OnGameStart()
    {
        Dice($"inicio; tengo {Azada.Tengo()}");
        Azada.EnElMundo("inicio");
        Huerto.Empezar();
    }

    public void OnBeforeLoadSave()
    {
        Dice($"antes de cargar; jugador {LocalPlayer.Transform != null}; fabricación {Sons.Crafting.CraftingSystem.Instance != null}");
        Azada.EnElMundo("antes de cargar");
    }

    public void OnAfterLoadSave() => Dice($"después de cargar; tengo {Azada.Tengo()}");

    public void OnAfterSpawn()
    {
        Dice($"en el mundo; tengo {Azada.Tengo()}");
        if (!Azada.Vale())
            Huerto.Avisar(Comun.Idioma.T("El huerto está apagado en esta partida.", "Farming is turned off in this world."), 6f);
        else if (!Semillas.TengoBolsa && Huerto.M.Libro.Cosechas == 0 && Config.FaltaPista())
            Pista();
    }

    internal static void Pista() =>
        Huerto.Avisar((Comun.Idioma.Chino
        ? $"按住 [{Huerto.TeclaB}] 查看种植指南。"
        : Comun.Idioma.T($"Sostén [{Huerto.TeclaB}] para ver la guía del huerto.", $"Hold [{Huerto.TeclaB}] to see the farming guide.")), 8f);
}
