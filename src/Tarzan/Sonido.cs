// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
using System;
using System.Collections.Generic;
using UnityEngine;
namespace Tarzan;

internal static class Sonido
{
    private const string J = "event:/SotF Events/player sounds/";
    private static float _paso, _proxHoja;

    private static void Toca(string e, Vector3 p, float v, float tono = 1)
    {
        v *= Config.Volumen.Value;
        if (v <= 0)
            return;
        try
        {
            var s = FMOD_StudioSystem._instance;
            if (s == null)
                return;
            var i = s.PlayOneShot(e, p, v, null);
            if (i.isValid())
            {
#if PRUEBA
                Sonaron[e] = Sonaron.GetValueOrDefault(e) + 1;
#endif
                i.setVolume(v);
                i.setPitch(tono);
            }
#if PRUEBA
            else Sonaron["NO " + e] = 1;
#endif
        }
        catch { }
    }
#if PRUEBA
    internal static readonly System.Collections.Generic.Dictionary<string, int> Sonaron = new();
#endif
    private static float Azar(float a, float b) => UnityEngine.Random.Range(a, b);

    internal static void Va(string que, Vector3 p)
    {
        switch (que)
        {
            case "entra": Toca(J + "Foley/Player_crouch", p, 1); break;
            case "salta":
                Toca(J + "Build Sounds/build_leaves", p, .9f, Azar(1.05f, 1.25f));
                Toca(J + "Foley/Player_crouch", p, 1, 1.2f);
                break;
            case "agarra":
                Toca(J + "Inv/MouseOvers/mouseover_HalfLog", p, 1, Azar(.7f, .85f));
                Toca(J + "Build Sounds/build_leaves", p, .7f, Azar(.85f, 1f));
                break;
        }
    }

    internal static void Trepa(float recorrido, Arbol a, float h, bool baja)
    {
        if (recorrido - _paso is > -.01f and < .5f)
            return;
        _paso = recorrido;
        var p = a.Pie + Vector3.up * (h + 1.4f);
        Toca(J + "Inv/MouseOvers/mouseover_QuarterLog", p, .8f, Azar(.75f, 1f));
        if (h > a.Tope * .45f && Time.time > _proxHoja)
        {
            _proxHoja = Time.time + .8f;
            Toca(J + "Build Sounds/build_leaves", p, .35f, Azar(.9f, 1.2f));
        }
    }
}
