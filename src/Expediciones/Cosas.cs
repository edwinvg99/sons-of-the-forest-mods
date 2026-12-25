// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// Los objetos de los encargos. Modelos de Poly Haven (dominio público) y formas sencillas; no se guardan en la partida.
using System;
using Comun;
using SonsSdk;
using UnityEngine;
using static Comun.Modelos;
namespace Expediciones;

internal static class Cosas
{
    private static Material Trapo =>
        Liso(new Color(.55f, .09f, .07f), .1f);
    private static Material Hierro =>
    Liso(new Color(.30f, .30f, .31f), .45f, .8f);
    private static Material Hueso =>
    Liso(new Color(.74f, .69f, .56f), .25f);

    internal static GameObject Hacer(Cosa c, Vector3 p, int semilla)
    {
        Cargar("Expediciones", "Expediciones.bin");
        var g = new GameObject("Expe_" + c);
        var t = g.transform;
        t.position = p;
        t.rotation = Quaternion.Euler(0, semilla % 360, 0);
        if (Physics.Raycast(p + Vector3.up * 2f, Vector3.down, out var s, 5f, LayerMask.GetMask("Terrain"))
        && c is Cosa.Caja or Cosa.Cavar or Cosa.Mochila or Cosa.Placa)
            t.rotation = Quaternion.FromToRotation(Vector3.up, s.normal) * t.rotation;
        switch (c)
        {
            case Cosa.Caja:
            case Cosa.Caida:
                {
                    Poner(t, "old_military_crate", default, null, .8f);
                    Tapa(g, new Vector3(1.45f, .5f, .8f));
                    if (c == Cosa.Caida)
                    {
                        for (int i = 0; i < 2; i++)
                            Pieza(t, "Cinta", Cubo, Liso(new Color(.85f, .42f, .08f), .3f), new Vector3(i == 0 ? .35f : -.35f, .125f, 0), Quaternion.identity, new Vector3(.07f, .262f, .80f));
                        Pieza(t, "Bengala", Tubo, Brillo(new Color(1f, .28f, .12f), 6f), new Vector3(0, .30f, 0), Quaternion.Euler(0, 0, 90), new Vector3(.04f, .10f, .04f));
                    }
                    break;
                }
            case Cosa.Baliza:
                {
                    Poner(t, "old_military_crate", default, null, .55f);
                    Poner(t, "vintage_radio_transceiver", new Vector3(-.08f, .165f, 0), null, 1.1f);
                    Pieza(t, "Antena", Tubo, Hierro, new Vector3(.36f, 1.05f, -.12f), Quaternion.identity, new Vector3(.022f, 1.05f, .022f));
                    for (int i = 0; i < 3; i++)
                        Pieza(t, "Vara", Tubo, Hierro, new Vector3(.36f, 1.35f + i * .28f, -.12f), Quaternion.Euler(0, i * 25, 90), new Vector3(.014f, .30f - i * .06f, .014f));
                    Pieza(t, "Luz", Cubo, Brillo(new Color(1f, .16f, .08f), 9f), new Vector3(.36f, 2.14f, -.12f), Quaternion.identity, Vector3.one * .09f).SetActive(false);
                    Tapa(g, new Vector3(1f, .6f, .6f));
                    break;
                }
            case Cosa.Radio:
                {
                    Poner(t, "vintage_radio_transceiver", default, null, 1.25f);
                    Poner(t, "wooden_lantern_01", new Vector3(.62f, 0, .1f), null, .9f);
                    break;
                }
            case Cosa.Cofre:
                Poner(t, "treasure_chest");
                Tapa(g, new Vector3(.95f, .6f, .5f));
                break;
            case Cosa.Cavar:
                {
                    for (int i = 0; i < 2; i++)
                        Pieza(t, "Tabla", Cubo, Obra.Madera, new Vector3(0, .04f + i * .03f, 0), Quaternion.Euler(0, 45 + i * 90, 0), new Vector3(1.3f, .035f, .16f));
                    for (int i = 0; i < 7; i++)
                    {
                        float a = i * .9f;
                        Pieza(t, "Piedra", Cubo, Liso(new Color(.34f, .33f, .31f), .1f), new Vector3(Mathf.Cos(a) * .95f, .06f, Mathf.Sin(a) * .95f), Quaternion.Euler(i * 40, i * 70, i * 25), new Vector3(.20f, .15f, .17f));
                    }
                    break;
                }
            case Cosa.Mochila:
                {
                    Poner(t, "clipboard", new Vector3(0, .40f, .10f), Quaternion.Euler(-18, 0, 0), 1.2f);
                    Poner(t, "old_military_crate", default, null, .42f);
                    Poner(t, "wooden_lantern_01", new Vector3(.55f, 0, 0), null, .8f);
                    break;
                }
            case Cosa.Placa:
                {
                    var m = Liso(new Color(.72f, .73f, .75f), .75f, 1f);
                    for (int i = 0; i < 2; i++)
                        Pieza(t, "Placa", Cubo, m, new Vector3(i * .06f, .03f + i * .008f, i * .03f), Quaternion.Euler(4, 20 + i * 35, 3), new Vector3(.09f, .006f, .15f));
                    Pieza(t, "Casco", Esfera, Liso(new Color(.20f, .23f, .15f), .2f), new Vector3(-.28f, .07f, .1f), Quaternion.Euler(0, 0, 14), new Vector3(.30f, .24f, .34f));
                    Pieza(t, "Vara", Tubo, Obra.Madera, new Vector3(.05f, .45f, -.15f), Quaternion.Euler(3, 0, 4), new Vector3(.035f, .45f, .035f));
                    Pieza(t, "Travesa", Tubo, Obra.Madera, new Vector3(.04f, .68f, -.15f), Quaternion.Euler(0, 0, 92), new Vector3(.03f, .20f, .03f));
                    break;
                }
            case Cosa.Bandera:
                {
                    Pieza(t, "Estaca", Tubo, Obra.Madera, new Vector3(0, .12f, 0), Quaternion.identity, new Vector3(.05f, .16f, .05f));
                    var b = new GameObject("Bandera");
                    b.transform.SetParent(t, false);
                    Pieza(b.transform, "Vara", Tubo, Obra.Madera, new Vector3(0, .95f, 0), Quaternion.identity, new Vector3(.035f, .95f, .035f));
                    Pieza(b.transform, "Tela", Cubo, Trapo, new Vector3(.26f, 1.66f, 0), Quaternion.Euler(0, 8, -4), new Vector3(.50f, .32f, .012f));
                    b.SetActive(false);
                    break;
                }
            case Cosa.Totem:
                Pieza(t, "Poste", Tubo, Obra.Madera, new Vector3(0, 1.2f, 0), Quaternion.Euler(2, 0, 1), new Vector3(.11f, 1.2f, .11f));
                for (int i = 0; i < 6; i++)
                    DelJuego(t, 392, new Vector3(Mathf.Cos(i * 1.05f) * .06f, 1.0f + i % 3 * .55f, Mathf.Sin(i * 1.05f) * .06f), Quaternion.Euler(0, i * 60, 84 + i % 3 * 5));
                for (int i = 0; i < 5; i++)
                {
                    float a = i * 72f * Mathf.Deg2Rad;
                    DelJuego(t, 392, new Vector3(Mathf.Cos(a) * .28f, .42f, -Mathf.Sin(a) * .28f), Quaternion.Euler(0, i * 72, 60));
                }
                DelJuego(t, 430, new Vector3(0, 2.44f, 0), Quaternion.identity, 1.2f);
                for (int i = 0; i < 6; i++)
                {
                    float a = i * 60f * Mathf.Deg2Rad, r = i % 3 == 0 ? .13f : .30f + i % 2 * .14f;
                    DelJuego(t, 430, new Vector3(Mathf.Cos(a) * r, 1.06f + i % 3 * .55f, Mathf.Sin(a) * r), Quaternion.Euler(0, 90 - i * 60, 0));
                }
                for (int i = 0; i < 8; i++)
                    DelJuego(t, 405, new Vector3(Mathf.Cos(i * .8f) * .45f, .04f, Mathf.Sin(i * .8f) * .45f), Quaternion.Euler(0, i * 47, 0));
                Tapa(g, new Vector3(.4f, 2.7f, .4f));
                break;
        }
        foreach (var r in g.GetComponentsInChildren<Renderer>(true))
            r.shadowCastingMode = r.bounds.size.magnitude > .5f
            ? UnityEngine.Rendering.ShadowCastingMode.On
            : UnityEngine.Rendering.ShadowCastingMode.Off;
        return g;
    }

    private static void Tapa(GameObject g, Vector3 t)
    {
        var c = g.AddComponent<BoxCollider>();
        c.size = t;
        c.center = new Vector3(0, t.y / 2, 0);
    }
}
