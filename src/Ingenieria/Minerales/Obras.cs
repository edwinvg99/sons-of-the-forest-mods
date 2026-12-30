// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// La fundidora y el yunque. Estufa, banco, martillo y balde: modelos de Poly Haven (dominio público).
using System;
using System.Collections.Generic;
using Comun;
using RedLoader;
using TheForest.Utils;
using UnityEngine;
using static Comun.Idioma;
using static Comun.Modelos;
using static Comun.Planos;
namespace Minerales;
/// <summary>Va en cada construcción terminada.</summary>
public class Puesta : MonoBehaviour
{
    public Puesta(IntPtr p) : base(p) { }
    internal static readonly List<Puesta> Todas = new();
    internal bool Funde;
    internal Horno H;
    private MeshRenderer[] _luz;
    private int _on = -1;

    private void OnEnable()
    {
        Funde = name.Contains("fundidora");
        if (!name.Contains("yunque") && !Funde)
            return;
        Todas.Add(this);
        if (Funde)
        {
            _luz = transform.Find("Renderables/Luz")?.GetComponentsInChildren<MeshRenderer>(true);
        }
        _on = -1;
    }

    private void OnDisable()
    {
        Todas.Remove(this);
        H = null;
    }

    /// <summary>Solo si se ve de cerca: la rejilla del fuego.</summary>
    internal void Pintar()
    {
        if (!Funde || _luz == null)
            return;
        int on = H != null && H.Arde ? 1 : 0;
        if (on != _on)
        {
            _on = on;
            var ma = on == 1 ? Brillo(new Color(1f, .30f, .05f), 1.7f) : Brillo(new Color(.05f, .03f, .02f));
            foreach (var l in _luz)
                l.sharedMaterial = ma;
        }
    }
}
internal static class Obra
{
    internal const int Fundidora = 21931, Yunque = 21933;
    private static Material Madera =>
        Liso(new Color(.33f, .22f, .13f), .15f);
    private static Material Hierro =>
    Liso(new Color(.13f, .135f, .14f), .55f, .2f);
    private static Material Barro =>
    Liso(new Color(.34f, .24f, .18f), .10f);

    private static GameObject Grupo(Transform p, string n, Action<Transform> f)
    {
        var g = new GameObject(n).transform;
        g.SetParent(p, false);
        f(g);
        return g.gameObject;
    }

    private static GameObject Suelto(Transform p, string cual, Material m, Vector3 q, Quaternion r, float e = 1f)
    {
        var g = Poner(p, cual, q, r, e);
        foreach (var x in g.GetComponentsInChildren<MeshRenderer>(true))
            x.sharedMaterial = m;
        return g;
    }

    internal static void Hacer()
    {
        {   // fundidora: base de piedra, cuerpo y chimenea, con un molde al frente
            var r = Copiar(Fundidora, Mesa, "fundidora", T("Fundidora", "Smelter"), out var nodo, out var hecho);
            GameObject Piedra_(Transform p, int i)
            {
                var q = Quaternion.Euler(0, i * 45 + 8, 0);
                return Suelto(p, "moon_rock_03", Mat("moon_rock_03"), q * new Vector3(0, -.03f, .47f), Quaternion.Euler(0, i * 70, 0), 3.0f);
            }
            GameObject Cuerpo(Transform p) => Poner(p, "scandinavian_masonry_heater", new Vector3(CX, .03f, CZ), Quaternion.identity, 1f);
            GameObject Molde(Transform p) => Grupo(p, "Molde", g =>
            {
                Pieza(g, "Mesa", Cubo, Barro, new Vector3(0, .10f, .74f), Quaternion.identity, new Vector3(.46f, .14f, .26f));
                for (int i = -1; i < 2; i++)
                    Pieza(g, "Hueco", Cubo, Hierro, new Vector3(i * .14f, .172f, .74f), Quaternion.identity, new Vector3(.09f, .008f, .19f));
            });
            var ing = nodo.Find("Ingredients");
            Borrar(ing);
            var pi = new List<GameObject>();
            for (int i = 0; i < 8; i++)
                pi.Add(Piedra_(ing, i));
            var cu = Cuerpo(ing);
            var mo = Molde(ing);
            Pide(r, nodo, (Piedra, pi.ToArray()), (Cinta, new[] { cu }), (Comun.Planos.Tela, new[] { mo }));
            Medida(nodo, hecho, new Vector3(1.0f, 1.9f, 1.0f));
            var ver = hecho.Find("Renderables");
            Borrar(ver);
            for (int i = 0; i < 8; i++)
                Piedra_(ver, i);
            Cuerpo(ver);
            Molde(ver);
            var lu = new GameObject("Luz").transform;
            lu.SetParent(ver, false);
            lu.localPosition = new Vector3(-.11f + CX, .31f, .222f + CZ);
            for (int i = 0; i < 4; i++)
                Pieza(lu, "r", Cubo, Brillo(new Color(.05f, .03f, .02f)), new Vector3(0, (i - 1.5f) * .036f, 0), Quaternion.identity, new Vector3(.12f, .011f, .012f));
            Sombras(ver);
            hecho.gameObject.AddComponent<Puesta>();
            hecho.gameObject.AddComponent<Ingenieria.Puesta>();
            Ingenieria.Obra.Cajas[Ingenieria.Tipo.Fundidora] = new Vector3(1.0f, 1.9f, 1.0f);
            Agregar(r, () => T("Funde mineral en lingotes con leña o carbón.", "Smelts ore into ingots using wood or coal."));
        }
        {   // yunque sobre un banco rústico, con el martillo encima y el balde de agua al lado
            var r = Copiar(Yunque, Mesa, "yunque", T("Yunque de herrero", "Blacksmith's anvil"), out var nodo, out var hecho);
            GameObject Banco(Transform p) => Poner(p, "wooden_stool_02", Vector3.zero, Quaternion.identity, 1.75f);
            GameObject Yun(Transform p) => Suelto(p, "yunque", Hierro, new Vector3(-.04f, .455f, 0), Quaternion.identity, 1.12f);
            GameObject Mart(Transform p) => Poner(p, "cross_pein_hammer", new Vector3(.10f, .785f, .05f), Quaternion.Euler(90, 62, 0), 1.05f);
            GameObject Bal(Transform p) => Grupo(p, "Balde", g =>
            {
                Poner(g, "wooden_bucket_02", new Vector3(.60f, 0, .12f), Quaternion.Euler(0, 40, 0), 1.15f);
                Pieza(g, "Agua", Tubo, Liso(new Color(.10f, .16f, .18f), .95f), new Vector3(.60f, .19f, .12f), Quaternion.identity, new Vector3(.34f, .004f, .34f));
            });
            var ing = nodo.Find("Ingredients");
            Borrar(ing);
            var l = new List<GameObject> { Banco(ing) };
            var y = Yun(ing);
            var b = Bal(ing);
            var h = Mart(ing);
            Pide(r, nodo, (Tabla, l.ToArray()), (Piedra, new[] { y }), (Lona, new[] { b }), (Palo, new[] { h }));
            Medida(nodo, hecho, new Vector3(1.0f, .85f, .6f));
            var ver = hecho.Find("Renderables");
            Borrar(ver);
            Banco(ver);
            Yun(ver);
            Mart(ver);
            Bal(ver);
            Sombras(ver);
            hecho.gameObject.AddComponent<Puesta>();
            hecho.gameObject.AddComponent<Ingenieria.Puesta>();
            Ingenieria.Obra.Cajas[Ingenieria.Tipo.Yunque] = new Vector3(1.0f, .85f, .6f);
            Agregar(r, () => T("Recubre armas y hace herramientas y monedas.", "Coats weapons, makes tools and coins."));
        }
    }

    private const float CX = -(-0.049f), CZ = -(-0.156f); /* el modelo no viene centrado */

    private static void Sombras(Transform t)
    {
        foreach (var r in t.GetComponentsInChildren<Renderer>(true))
            r.shadowCastingMode = r.bounds.size.magnitude > .4f
            ? UnityEngine.Rendering.ShadowCastingMode.On
            : UnityEngine.Rendering.ShadowCastingMode.Off;
    }
}
