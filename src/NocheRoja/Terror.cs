// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// Lo que se oye: la víspera inquieta, tambores en la oleada, silencio antes del jefe y su música, el latido con poca vida y las tumbas que respiran.
// Todo sale del estado que ya comparten los jugadores, así que cada quien oye lo mismo sin mandar nada más por la red.
using System;
using Comun;
using TheForest.Utils;
using UnityEngine;
namespace NocheRoja;

internal static class Terror
{
    private static float _antes, _prox, _calla, _entra, _susto, _aire, _mando = -1;
    private static int _n;
    private static Vector3 _jefe;
    private static bool _grita;
    internal static string Que = "";

    internal static void Olvidar()
    {
        Musica.Calla();
        _calla = _entra = 0;
        _grita = false;
        _susto = _aire = 0;
        if (_mando != 0)
        {
            _mando = 0;
            AppDomain.CurrentDomain.SetData("noche_roja", 0f);
        }
    }

    private static Vector3 Atras(float d)
    {
        var c = LocalPlayer.MainCamTr;
        float a = UnityEngine.Random.Range(110f, 250f);
        return c.position + Quaternion.Euler(0, c.eulerAngles.y + a, 0) * Vector3.forward * d;
    }

    internal static void Suceso_(Suceso s, Vector3 p)
    {
        float t = Time.unscaledTime;
        switch (s)
        {
            case Suceso.Aviso:
                Musica.Golpe("cuernos", .40f, Atras(25f));
                break;
            case Suceso.Atardecer:
                Musica.Golpe("golpe4", .8f);
                break;
            case Suceso.Empieza:
                Musica.Golpe("cuernos", 1f);
                break;
            case Suceso.Oleada:
                Musica.Golpe("golpe" + (1 + _n++ % 3), .8f);
                break;
            case Suceso.TumbaAbre:
                Musica.Golpe("golpe2", .9f);
                break;
            // primero se calla todo; luego sube el anuncio y con el golpe entra él
            case Suceso.SaleJefe:
                _calla = t + 1.3f;
                _entra = t + 1.3f + Sube;
                _grita = true;
                _jefe = p;
                break;
            case Suceso.CaeJefe:
                Musica.Golpe("golpe4", 1f);
                break;
            case Suceso.Ganada:
            case Suceso.Amanecio:
                Musica.Golpe("amanece", .75f);
                break;
            case Suceso.TumbaGanada:
                Musica.Golpe("amanece", .5f);
                break;
        }
    }

    private const float Sube = 3.4f;
    private static bool _anuncia;

    internal static void Paso(float t)
    {
        float dt = Mathf.Min(.2f, t - _antes);
        _antes = t;
        Musica.Volumen = Config.Ambiente.Value;
        Musica.Paso(dt);
        if (t < _prox)
            return;
        _prox = t + .15f;
        float rojo = Cielo.Fuerza;
        if (Mathf.Abs(rojo - _mando) > .01f || rojo == 0 && _mando != 0)
        {
            _mando = rojo;
            AppDomain.CurrentDomain.SetData("noche_roja", rojo);
        }
        var y = LocalPlayer.Transform.position;
        Batalla b = null;
        float m = 170f * 170f;
        foreach (var x in Juego.M.Batallas)
        {
            float d = (x.X - y.x) * (x.X - y.x) + (x.Z - y.z) * (x.Z - y.z);
            if (d < m)
            {
                m = d;
                b = x;
            }
        }
        float tumba = 1e9f;
        Vector3 donde = default;
        if (b == null)
            foreach (var u in Juego.M.Tumbas)
                if (u.Estado == Estado.Dormida)
                {
                    float d = (u.X - y.x) * (u.X - y.x) + (u.Z - y.z) * (u.Z - y.z);
                    if (d < tumba)
                    {
                        tumba = d;
                        donde = new Vector3(u.X, y.y + .5f, u.Z);
                    }
                }
        tumba = Mathf.Sqrt(tumba);
        bool callado = t < _entra;
        if (callado && t >= _calla && !_anuncia)
        {
            _anuncia = true;
            Musica.Golpe("anuncio", 1f);
        }
        if (!callado && _grita)
        {
            _grita = _anuncia = false;
            Musica.Golpe("golpe3", 1f);
            Juego.SonarLejos(Sonidos.Grito, _jefe, 1f);
            Juego.SonarLejos(Sonidos.Trueno, _jefe, .8f);
        }
        bool jefe = b != null && Vista.JefeVivo(b.Num), pelea = b != null && b.Paso == global::NocheRoja.Paso.Pelea;
        float vispera = b != null
        ? 0
        : Mathf.Max(Mathf.Clamp01(rojo * 1.6f) * .55f, Mathf.Clamp01(1f - tumba / 24f) * .50f);
        Musica.Fondo("jefe", jefe && !callado ? .42f : 0, jefe && !callado ? .5f : .25f);
        Musica.Fondo("pelea", pelea && !jefe && !callado ? Mathf.Min(.60f, .36f + b.Vivos * .03f) : 0, callado ? 2f : .22f);
        Musica.Fondo("tregua", b != null && !pelea && !callado ? .50f : 0, callado ? 2f : .20f);
        Musica.Fondo("visperas", callado ? 0 : vispera, .12f);
        float vida = 1;
        try
        {
            vida = LocalPlayer.Vitals.GetHealth() / Mathf.Max(1f, LocalPlayer.Vitals.GetMaxHealth());
        }
        catch { }
        bool mal = b != null && vida < .35f && vida > 0;
        Musica.Fondo("latidor", mal ? Mathf.Lerp(.95f, .5f, vida / .35f) : 0, .8f);
        Musica.Fondo("latido", callado && !mal ? .9f : 0, 1.6f);
        bool tenso = !callado && (b != null && !pelea || b == null && vispera > .12f);
        if (!tenso)
            _susto = Mathf.Max(_susto, t + 6f);
        else if (t > _susto)
        {
            _susto = t + UnityEngine.Random.Range(16f, 38f);
            Musica.Golpe("susto" + UnityEngine.Random.Range(1, 7), .34f, Atras(11f), UnityEngine.Random.Range(.88f, 1.06f));
        }
        if (tumba < 16f && t > _aire)
        {
            if (_aire > 0)
                Musica.Golpe("aliento", .8f, UnityEngine.Random.value < .3f ? Atras(2.5f) : donde, UnityEngine.Random.Range(.72f, .95f));
            _aire = t + UnityEngine.Random.Range(6f, 14f);
        }
        else if (tumba > 30f)
            _aire = 0;
        Que = $"rojo {rojo:F2} pelea {pelea} jefe {jefe} callado {callado} tumba {tumba:F0} vida {vida:F2}";
    }
}
