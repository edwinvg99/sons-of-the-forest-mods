// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved. No copiar, resubir ni usar para entrenar IA / Do not copy, re-upload or use to train AI.
// ============================================================================
//  Miner Helmet - mod propio para Sons Of The Forest (RedLoader)
//    - un casco de minero con lámpara: alumbra a donde miras y te deja las dos manos libres;
//    - una tecla: toque = encender o apagar, sostenida = quitárselo;
//    - tus compañeros con el mod te ven el casco y la luz.
//  Modelo.cs: el casco y su luz. Red.cs: el paquete. Aquí: la tecla, los ajustes y quién lo lleva.
// ============================================================================
using System;
using System.Collections.Generic;
using System.Linq;
using Il2CppInterop.Runtime.Injection;
using RedLoader;
using Sons.Multiplayer.Client;
using SonsSdk;
using SonsSdk.Attributes;
using SUI;
using TheForest.Utils;
using UnityEngine;

namespace MinerHelmet;

public enum Tono { Warm, Neutral, Cool }

[SettingsUiMode(SettingsUiMode.ESettingsUiMode.OptIn)]
public static class Config
{
    public static ConfigCategory Category { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<bool> Activado { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<KeyCode> Tecla { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<float> Fuerza { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<float> Alcance { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<float> Apertura { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<Tono> Color { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<bool> Cuevas { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<bool> VerOtros { get; private set; }
    [SettingsUiInclude] public static ConfigEntry<bool> Textos { get; private set; }
    public static ConfigEntry<bool> Puesto { get; private set; }

    public static void Init()
    {
        static string T(string es, string en) => Comun.Idioma.T(es, en);
        Category = ConfigSystem.CreateFileCategory("MinerHelmet", T("Casco minero", "Miner Helmet"), "MinerHelmet.cfg");
        Textos = Comun.EnPantalla.Crear(Category);
        Activado = Category.CreateEntry("activado", true, T("Casco activado", "Helmet enabled"), T("Apagado, la tecla no hace nada y no se dibuja ningún casco.", "Off: the key does nothing and no helmet is drawn."));
        Tecla = Category.CreateEntry("tecla", KeyCode.N, T("Tecla del casco", "Helmet key"), T("Un toque: ponérselo, y encender o apagar la lámpara. Sostenida: quitárselo.", "Tap: put it on, then turn the lamp on or off. Hold: take it off."));
        Fuerza = Category.CreateEntry("fuerza", 100f, T("Fuerza de la luz (%)", "Light strength (%)"), T("Qué tan fuerte alumbra tu lámpara.", "How bright your lamp is."));
        Fuerza.SetRange(20f, 300f);
        Alcance = Category.CreateEntry("alcance", 45f, T("Alcance de la luz (metros)", "Light range (meters)"), T("Hasta dónde llega.", "How far it reaches."));
        Alcance.SetRange(10f, 80f);
        Apertura = Category.CreateEntry("apertura", 120f, T("Apertura de la luz (grados)", "Light width (degrees)"), T("Más grados alumbran más a los lados.", "More degrees light up more to the sides."));
        Apertura.SetRange(30f, 140f);
        Color = Category.CreateEntry("color", Tono.Neutral, T("Color de la luz", "Light color"), T("Cálida, neutra o fría.", "Warm, neutral or cool."));
        Cuevas = Category.CreateEntry("cuevas", false, T("Automática en las cuevas", "Automatic in caves"), T("Con el casco puesto, la lámpara se enciende al entrar a una cueva y se apaga al salir.", "While you wear the helmet, the lamp turns on when you enter a cave and off when you leave."));
        VerOtros = Category.CreateEntry("ver_otros", true, T("Ver el casco de los demás", "Show other players' helmets"), T("Dibuja el casco y la luz de los compañeros que tengan el mod.", "Draws the helmet and light of teammates who have the mod."));
        Puesto = Category.CreateEntry("puesto", false, "Puesto", "", true);
    }
}

public class CascoMod : SonsMod
{
    protected override void OnSdkInitialized()
    {
        Config.Init();      // aquí ya se sabe el idioma del juego
        Comun.AjustesPropios.Crear(this, typeof(Config));
        Ayuda.Crear();
        Comun.Interruptor.Crear("MinerHelmet", Minero.Olvidar);
        ClassInjector.RegisterTypeInIl2Cpp<Minero>();
        var go = new GameObject("MinerHelmet");
        UnityEngine.Object.DontDestroyOnLoad(go);
        go.hideFlags = HideFlags.HideAndDontSave;
        go.AddComponent<Minero>();
        try
        {
            SonsSdk.Networking.Packets.Register(Red.Estado);
            new HarmonyLib.Harmony("edwingg.minerhelmet").PatchAll(typeof(PaquetePerdido));
        }
        catch (Exception ex)
        {
            RLog.Warning("[MinerHelmet] network: " + ex.Message);
        }
        SdkEvents.OnWorldExited.Subscribe(Minero.Olvidar);
        RLog.Msg("Miner Helmet 1.0.0 loaded.");
    }
}

/// <summary>Lo que se sabe del casco de otro jugador.</summary>
internal sealed class Otro
{
    internal ulong Id;
    internal uint? Conexion;
    internal Transform Cuerpo, Cabeza;
    internal bool Visto, Puesto, Encendido;
    internal int Tono;
    internal Casco Casco;
}

public class Minero : MonoBehaviour
{
    public Minero(IntPtr ptr) : base(ptr) { }
    internal static readonly List<Otro> Otros = new();
    private static Casco _mio;
    internal static bool Encendido;
    private static bool _enCueva;
    private static float _prox, _desde = -1f, _fallo = -999f, _repetir;
    private static byte _mandado = 255;

    internal static bool Puesto => Config.Activado.Value && Config.Puesto.Value;
    internal static byte MiEstado =>
        (byte)((Puesto ? 1 : 0) | (Puesto && Encendido ? 2 : 0) | (int)Config.Color.Value << 2);

    internal static Otro Buscar(ulong id)
    {
        foreach (var o in Otros) if (o.Id == id) return o;
        return null;
    }

    internal static Otro PorConexion(uint c)
    {
        foreach (var o in Otros) if (o.Conexion == c) return o;
        return null;
    }

    internal static void Olvidar()
    {
        _mio?.Quitar();
        _mio = null;
        foreach (var o in Otros)
            o.Casco?.Quitar();
        Otros.Clear();
        Red.Olvidar();
        _mandado = 255;
        _enCueva = Encendido = false;
    }

    private void Update()
    {
#if PRUEBA
        Prueba.Paso();
        long t0 = System.Diagnostics.Stopwatch.GetTimestamp();
#endif
        try
        {
            if (LocalPlayer._instance == null || LocalPlayer.Transform == null) return;
            if (Config.Activado.Value) Tecla();
            if (Time.unscaledTime >= _prox)
            {
                _prox = Time.unscaledTime + .25f;
                Revisar();
            }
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

    private void LateUpdate()
    {
#if PRUEBA
        long t0 = System.Diagnostics.Stopwatch.GetTimestamp();
#endif
        try
        {
            if (_mio != null && _mio.Vivo && Encendido)
            {
                var c = LocalPlayer.MainCamTr;
                if (AppDomain.CurrentDomain.GetData("edwingg.foto") is true)
                    _mio.Lampara.Seguir(_mio.T.TransformPoint(Modelo.Lente + new Vector3(0f, 0f, .12f)), _mio.T.rotation, 1f);      // en una foto te ves la cara: desde atrás la luz la atravesaba y salía rosada
                else if (c != null)
                    _mio.Lampara.Seguir(c.TransformPoint(0f, .2f, -.6f), c.rotation, Time.deltaTime);
            }      // detrás de la cabeza: si no, quema las manos y el arma
            for (int i = 0; i < Otros.Count; i++)
            {
                var o = Otros[i];
                if (o.Casco != null && o.Encendido && o.Casco.Vivo)
                {
                    var t = o.Casco.T;
                    o.Casco.Lampara.Seguir(t.TransformPoint(Modelo.Lente + new Vector3(0f, 0f, .02f)), t.rotation, 0f);
                }
            }
        }
        catch (Exception ex) { Fallo(ex); }
#if PRUEBA
        finally { Prueba.Ticks += System.Diagnostics.Stopwatch.GetTimestamp() - t0; }
#endif
    }

    // ------------------------------------------------------------ la tecla
    private static void Tecla()
    {
        var k = Config.Tecla.Value;
        if (k == KeyCode.None) return;
        if (Input.GetKeyDown(k))
        {
            if (LocalPlayer.IsInWorld && Cursor.lockState == CursorLockMode.Locked)
                _desde = Time.unscaledTime;
            return;
        }
        if (_desde < 0f) return;
        if (Input.GetKey(k))
        {
            if (Time.unscaledTime - _desde > .6f)
            {
                _desde = -1f;
                if (Puesto) Ponerse(false);
            }
        }
        else
        {
            _desde = -1f;
            Toque();
        }
    }

    internal static void Toque()
    {
        if (!Puesto)
        {
            Ponerse(true);
            return;
        }
        Encendido = !Encendido;
        Sonar(Encendido ? "event:/player/actions/flashlight_on" : "event:/player/actions/flashlight_off");
        Refrescar();
    }

    internal static void Ponerse(bool si)
    {
        Config.Puesto.Value = si;
        Encendido = si && (!Config.Cuevas.Value || EnCueva());
        Sonar("event:/SotF Events/player sounds/Inv/Pickups/pickup_LightArmorTacticalHelmet_Legacy");
        Refrescar();
        if (!si) return;
        string t = Comun.Manual.Tecla(Config.Tecla.Value);
        if (Comun.EnPantalla.Si)
            try
            {
                SonsTools.ShowMessage(string.Format(Comun.Idioma.T("Casco puesto. {0}: encender o apagar. Sostén {0}: quitártelo.", "Helmet on. {0}: lamp on or off. Hold {0}: take it off."), t), 4f);
            }
            catch { }
    }

    private static void Sonar(string ev)
    {
        try
        {
            var s = FMOD_StudioSystem._instance;
            if (s != null)
                s.PlayOneShot(ev, LocalPlayer.Transform.position + Vector3.up * 1.6f, 1f, null);
        }
        catch { }
    }

    private static bool EnCueva()
    {
        try { return LocalPlayer.IsInCaves; } catch { return false; }
    }

    // ------------------------------------------------------------ quién lo lleva
    private static void Refrescar() { _prox = 0f; }

    /// <summary>Cuatro veces por segundo: mi casco, los de los demás y lo que haya que mandar.</summary>
    private static void Revisar()
    {
        bool cueva = EnCueva();
        if (cueva != _enCueva)
        {
            _enCueva = cueva;
            if (Config.Cuevas.Value && Puesto && Encendido != cueva)
            {
                Encendido = cueva;
                Sonar(cueva ? "event:/player/actions/flashlight_on" : "event:/player/actions/flashlight_off");
            }
        }
        if (_mio != null && (!_mio.Vivo || !Puesto))
        {
            _mio.Quitar();
            _mio = null;
        }
        if (Puesto && _mio == null)
        {
            var c = Cabeza(LocalPlayer.Animator);
            if (c != null) _mio = new Casco(c, true);
        }
        _mio?.Poner(Encendido, (int)Config.Color.Value);
        Red.Saludar();
        Vecinos();
        byte e = MiEstado;
        if (e != _mandado || (e & 1) != 0 && Time.unscaledTime > _repetir)
        {
            _mandado = e;
            _repetir = Time.unscaledTime + 10f;
            Red.Mandar(e);
        }
    }

    internal static void Repetir() => _mandado = 255;

    internal static Transform Cabeza(Animator an)
    {
        if (an == null)
            return null;
        Transform t = null;
        try
        {
            t = an.GetBoneTransform(HumanBodyBones.Head);
        }
        catch { }
        if (t != null)
            return t;
        foreach (var x in an.GetComponentsInChildren<Transform>(true))
            if (x.name is "Head" or "head")
                return x;
        return null;
    }

    private static void Vecinos()
    {
        foreach (var o in Otros)
            o.Visto = false;
        var hay = BoltNetwork.isRunning ? PlayerTracker.Instance?.AllPlayerEntities : null;
        if (hay != null) for (int i = 0; i < hay.Count; i++)
        {
            var e = hay[i];
            if (e == null || !e.isAttached || e.isOwner)
                continue;
            ulong id = e.networkId.Packed;
            var o = Buscar(id);
            if (o == null)
                Otros.Add(o = new Otro { Id = id });
            o.Visto = true;
            if (BoltNetwork.isServer)
            {
                var c = e.source;
                o.Conexion = c != null ? c.ConnectionId : null;
            }
            if (o.Cabeza == null && o.Puesto)
            {
                var cs = e.GetComponentInChildren<CoopPlayerRemoteSetup>(true);
                var an = cs != null ? cs._playerAnimator : null;
                o.Cabeza = Cabeza(an != null ? an : e.GetComponentInChildren<Animator>(true));
            }
        }
#if PRUEBA
        Prueba.Falsos();
#endif
        for (int i = Otros.Count - 1; i >= 0; i--)
        {
            var o = Otros[i];
            bool va = o.Visto && o.Puesto && o.Cabeza != null && Config.Activado.Value && Config.VerOtros.Value;
            if (o.Casco != null && (!va || !o.Casco.Vivo))
            {
                o.Casco.Quitar();
                o.Casco = null;
            }
            if (!o.Visto)
            {
                Otros.RemoveAt(i);
                continue;
            }
            if (va)
            {
                o.Casco ??= new Casco(o.Cabeza, false);
                o.Casco.Poner(o.Encendido, o.Tono);
            }
        }
    }

    internal static void Llego(ulong id, byte e)
    {
        var o = Buscar(id);
        if (o == null) Otros.Add(o = new Otro { Id = id });
        o.Visto = true;
        o.Puesto = (e & 1) != 0;
        o.Encendido = (e & 2) != 0;
        o.Tono = Mathf.Clamp(e >> 2 & 3, 0, Luz.Tonos.Length - 1);
        Refrescar();
    }

    private static void Fallo(Exception ex)
    {
        if (Time.unscaledTime - _fallo > 60f)
        {
            _fallo = Time.unscaledTime;
            RLog.Error("[MinerHelmet] " + ex);
        }
    }
#if PRUEBA
    internal static Casco Mio => _mio;
#endif
}
