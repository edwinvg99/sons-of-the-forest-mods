// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
using Il2CppInterop.Runtime.Injection;
using SonsSdk;
namespace ExtraMat;

public class ExtraMatMod : SonsMod
{
    protected override void OnInitializeMod()
    {
        ClassInjector.RegisterTypeInIl2Cpp<Manta>();
        Protector.Poner();
        Vista.Parche();
    }

    protected override void OnSdkInitialized()
    {
        Ayuda.Crear();
        Comun.Interruptor.Crear("ExtraMat", null, null, "*");
    }      // la manta guarda cosas: no se apaga

    protected override void OnGameStart()
    {
        Protector.Limpiar();
        Manta.Crear();
    }
}
