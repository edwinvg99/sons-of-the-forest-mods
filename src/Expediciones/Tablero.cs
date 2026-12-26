// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// El tablero de encargos que se construye en la base.
using System;
using System.Collections.Generic;
using Comun;
using Construction;
using RedLoader;
using UnityEngine;
using static Comun.Idioma;
using static Comun.Planos;
namespace Expediciones;

public class Tablero : MonoBehaviour
{
    public Tablero(IntPtr p) : base(p) { }
    internal static readonly List<Tablero> Todos = new();
    private void OnEnable() =>
    Todos.Add(this);
    private void OnDisable() =>
    Todos.Remove(this);
}
internal static class Obra
{
    internal const int Id = 21801;
    private const float Giro = 180f;

    internal static void Entrar()
    {
        try
        {
            Planos.Entrar("Expediciones", () => T("Expediciones", "Expeditions"), Hacer);
        }
        catch (Exception ex)
        {
            RLog.Error("[Expe] tablero: " + ex);
        }
    }

    private static void Hacer()
    {
        Modelos.Cargar("Expediciones", "Expediciones.bin");
        var r = Copiar(Id, Mesa, "tablero", T("Tablero de expediciones", "Expeditions board"), out var nodo, out var hecho);
        var ing = nodo.Find("Ingredients");
        Borrar(ing);
        const float K = 1.25f;
        var g = Quaternion.Euler(0, Giro, 0);
        // cuatro palos, dos tablas y una tela: las patas, la pizarra y los papeles
        var piezas = new List<GameObject>();
        for (int i = 0; i < 4; i++)
            piezas.Add(Modelos.Pieza(ing, "Palo" + i, Modelos.Tubo, Madera, new Vector3((i & 1) == 0 ? .50f : -.50f, .78f, (i & 2) == 0 ? .26f : -.26f), Quaternion.Euler((i & 2) == 0 ? -17f : 17f, 0, 0), new Vector3(.05f, .80f, .05f)));
        var tabla = Modelos.Poner(ing, "standing_chalkboard_01", default, g, K);
        var tela = Modelos.Poner(ing, "clipboard", new Vector3(0, 1.0f, .30f), Quaternion.Euler(72, 0, 0), 1.2f);
        Pide(r, nodo, (Palo, piezas.ToArray()), (Tabla, new[] { tabla }), (Tela, new[] { tela }));
        Medida(nodo, hecho, new Vector3(1.2f, 1.9f, .95f));
        var ver = hecho.Find("Renderables");
        Borrar(ver);
        Modelos.Poner(ver, "standing_chalkboard_01", default, g, K);
        Papeles(ver);
        hecho.gameObject.AddComponent<Tablero>();
        Agregar(r, () => T("Aquí aceptas encargos, entregas lo que piden y cambias fichas por cosas.", "Take jobs here, hand in what they ask for and trade tokens for items."));
    }

    internal static Material Madera => Modelos.Liso(new Color(.30f, .20f, .12f), .15f);

    /// <summary>La lámina con el mapa y las notas, por los dos lados.</summary>
    private static void Papeles(Transform p)
    {
        for (int i = 0; i < 2; i++)
        {
            var g = new GameObject("Lamina" + i).transform;
            g.SetParent(p, false);
            g.localRotation = Quaternion.Euler(0, i * 180, 0);
            Modelos.Pieza(g, "Papel", Modelos.Cuadro, Modelos.Mat("cartel"), new Vector3(0, 1.10f, .236f), Quaternion.Euler(11.95f, 180, 0), new Vector3(.945f, 1.385f, 1f));
        }
    }
}
