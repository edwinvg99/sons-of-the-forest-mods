// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// Lo que se oye en los encargos: tambores mientras se defiende un sitio o tras una emboscada, y un cierre distinto al cumplirlo o perderlo.
using System.Linq;
using Comun;
using UnityEngine;
using TheForest.Utils;
namespace Expediciones;

internal static class Ecos
{
    private static float _antes, _prox, _hasta;

    internal static void Olvidar()
    {
        Musica.Calla();
        _hasta = 0;
    }

    internal static void Suceso_(Suceso s)
    {
        switch (s)
        {
            case Suceso.Emboscada:
                Musica.Golpe("golpe1", .9f);
                _hasta = Time.unscaledTime + 45f;
                break;
            case Suceso.Oleada:
                Musica.Golpe("golpe2", .6f);
                break;
            case Suceso.Fallo:
                Musica.Golpe("golpe4", .9f);
                _hasta = 0;
                break;
            case Suceso.Completo:
            case Suceso.Capitulo:
                Musica.Golpe("cumplido", .7f);
                _hasta = 0;
                break;
        }
    }

    internal static void Paso(float t)
    {
        float dt = Mathf.Min(.2f, t - _antes);
        _antes = t;
        Musica.Volumen = Config.Volumen.Value;
        Musica.Paso(dt);
        if (t < _prox)
            return;
        _prox = t + .3f;
        var y = LocalPlayer.Transform.position;
        bool pelea = t < _hasta;
        if (!pelea)
            foreach (var e in Expe.M.Activas)
            {
                var a = e.Ahora;
                if (a == null || a.Que != Que.Defender || a.Puntos.Count == 0)
                    continue;
                var p = a.Puntos[0];
                if ((p.X - y.x) * (p.X - y.x) + (p.Z - y.z) * (p.Z - y.z) < 60f * 60f)
                {
                    pelea = true;
                    break;
                }
            }
        Musica.Fondo("pelea", pelea ? .42f : 0, .2f);
    }
}
