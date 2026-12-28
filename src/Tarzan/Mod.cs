// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// Tarzán: correr a cuatro patas, trepar los árboles y saltar de uno a otro.
using System;
using Comun;
using RedLoader;
using SonsSdk;
using TheForest.Utils;
using UnityEngine;
namespace Tarzan;

public class TarzanMod : SonsMod
{
    public TarzanMod()
    {
        HarmonyPatchAll = true;
        OnUpdateCallback = () =>
        {
#if PRUEBA
            Ordenes.Paso("Tarzan", Prueba.Orden);
#endif
#if PRUEBA
            Reloj.Mide("cuadro", () =>
            {
            #endif
                Cuerpo.Devolver();
                Otro.Devolver();
                Mono.Paso();
                if (LocalPlayer.Transform != null) Red.Paso();
            #if PRUEBA
            });
#endif
        };
        OnLateUpdateCallback = () =>
        {
            if (LocalPlayer.Transform == null) return;
        #if PRUEBA
            Reloj.Mide("postura", () =>
            {
                Cuerpo.Paso();
                Otro.Todos();
            });
        }
#else
            Cuerpo.Paso(); Otro.Todos(); }
#endif
       ;
        OnGUICallback = () =>
        {
            if (LocalPlayer.Transform != null) Vista.Dibujar();
        };
    }

    protected override void OnSdkInitialized()
    {
        Config.Init();
        AjustesPropios.Crear(this, typeof(Config));
        Ayuda.Crear();
        Red.Crear();
        SdkEvents.OnWorldExited.Subscribe(Olvidar);
        RLog.Msg("[Tarzan] listo");
    }

    protected override void OnSonsSceneInitialized(ESonsScene s) => Olvidar();

    private static void Olvidar()
    {
        Mono.Olvidar();
        Red.Olvidar();
    }
}
