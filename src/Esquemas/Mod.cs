// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// Esquemas de construcción: pisos, paredes, techos y casas enteras como un solo plano que se llena con troncos.
using System;
using Comun;
using Il2CppInterop.Runtime.Injection;
using RedLoader;
using SonsSdk;
using TheForest.Utils;
using UnityEngine;
namespace Esquemas;

public class EsquemasMod : SonsMod
{
#if PRUEBA
    public EsquemasMod()
    {
        OnUpdateCallback = () =>
        {
            Ordenes.Paso("Esquemas", Prueba.Orden);
            Paso();
        };
    }
#else
    public EsquemasMod() { OnUpdateCallback = Paso; }
#endif
    private static void Paso()
    {
        if (LocalPlayer.Transform == null)
            return;
        Ventana.Paso();
        Poner.Paso();
        Enlace.Paso();
        Reparto.Paso();
    }

    protected override void OnSdkInitialized()
    {
        ClassInjector.RegisterTypeInIl2Cpp<Pantalla>();
        Config.Init();
        AjustesPropios.Crear(this, typeof(Config));
        Ayuda.Crear();
        Ruidos.Inicia("Esquemas");
        Ganchos.Poner_(HarmonyInstance);
        Reparto.Red.Registrar();
        SdkEvents.OnWorldExited.Subscribe(Olvidar);
        RLog.Msg("[Esquemas] listo");
    }

    protected override void OnSonsSceneInitialized(ESonsScene s)
    {
        if (s != ESonsScene.Game)
            Olvidar();
        else
            Planero.Volver();
    }

    private static void Olvidar()
    {
        Ventana.Cerrar();
        Poner.Olvidar();
        Enlace.Olvidar();
        Reparto.Olvidar();
    }
}
