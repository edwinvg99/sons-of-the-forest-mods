// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// Lo que se oye además del viento y los truenos: un golpe grave al anunciarse, tensión mientras dura, calma rara en el ojo y susurros en la niebla.
using Comun;
using UnityEngine;
using TheForest.Utils;
namespace ClimaExtremo;

internal static class Tension
{
    private static float _antes, _prox, _susto;

    internal static void Olvidar()
    {
        Musica.Calla();
        _susto = 0;
    }

    internal static void Aviso(bool cerca) => Musica.Golpe(cerca ? "golpe1" : "golpe4", cerca ? .8f : .6f);

    internal static void Cambio(Fase f)
    {
        if (f == Fase.Empieza)
            Musica.Golpe("golpe4", .7f);
        else if (f == Fase.Fuerte)
            Musica.Golpe("golpe1", .85f);
        else if (f == Fase.Ojo)
            Musica.Golpe("golpe2", .55f);
    }

    internal static void Paso(float t)
    {
        float dt = Mathf.Min(.2f, t - _antes);
        _antes = t;
        Musica.Volumen = Config.Ambiente.Value;
        Musica.Paso(dt);
        if (t < _prox)
            return;
        _prox = t + .25f;
        var x = Clima.Ahora;
        var f = x?.Va(Clima.Hora()) ?? Fase.Lejos;
        float bajo = Efectos.Adentro ? 0 : Efectos.Techo ? .45f : 1f;
        bool niebla = x != null && x.Tipo == Fenomeno.Niebla, seco = x != null && x.Tipo == Fenomeno.Sequia, dura = f is Fase.Empieza or Fase.Fuerte or Fase.Termina;
        Musica.Fondo("ojo", f == Fase.Ojo ? .55f * bajo : 0, .12f);
        Musica.Fondo("niebla", niebla && dura ? .60f * bajo : 0, .10f);
        Musica.Fondo("tension", dura && !niebla && !seco ? (f == Fase.Fuerte ? .50f : .30f) * bajo : 0, .10f);
        if (!(niebla && dura && bajo > .5f))
            _susto = Mathf.Max(_susto, t + 8f);
        else if (t > _susto)
        {
            _susto = t + Random.Range(18f, 45f);
            int q = Random.Range(0, 3);
            var c = LocalPlayer.MainCamTr;
            Musica.Golpe(q == 0 ? "aliento" : q == 1 ? "susto1" : "susto4", q == 0 ? .7f : .3f, c.position + Quaternion.Euler(0, c.eulerAngles.y + Random.Range(110f, 250f), 0) * Vector3.forward * (q == 0 ? 3f : 12f), Random.Range(.8f, 1.05f));
        }
    }
}
