// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// La estación meteorológica, el pararrayos y la sirena. Cajas y radio: modelos de Poly Haven (dominio público); lo demás son formas sencillas.
using System;
using System.Collections.Generic;
using Comun;
using RedLoader;
using TheForest.Utils;
using UnityEngine;
using static Comun.Idioma;
using static Comun.Modelos;
using static Comun.Planos;
namespace ClimaExtremo;
/// <summary>Va en cada construcción terminada: dice cuál es por su nombre y mueve lo que gira.</summary>
public class Puesta : MonoBehaviour
{
    public Puesta(IntPtr p) : base(p) { }
    internal static readonly List<Puesta> Todas = new();
    internal int Cual;
    private Transform _gira, _veleta;
    private float _an;

    private void OnEnable()
    {
        Todas.Add(this);
        Cual = name.Contains("estacion") ? Obra.Estacion
        : name.Contains("pararrayos") ? Obra.Rayos
        : Obra.Alarma;
        if (Cual == Obra.Estacion)
        {
            _gira = transform.Find("Renderables/Copas");
            _veleta = transform.Find("Renderables/Veleta");
        }
    }

    private void OnDisable() => Todas.Remove(this);

    private void Update()
    {
        if (_gira == null
            || LocalPlayer.Transform == null
            || (LocalPlayer.Transform.position - transform.position).sqrMagnitude > 2500f)
            return;
        float v = .15f + Efectos.A.Viento;
        _an += Time.deltaTime * v * 900f;
        if (_an > 360f)
            _an %= 360f;
        _gira.localRotation = Quaternion.Euler(0, _an, 0);
        float ro = Mathf.Sin(Time.time * (1 + v * 3f)) * (4 + 16 * v);
        _veleta.rotation = Quaternion.LookRotation(Efectos.Sopla) * Quaternion.Euler(0, ro, 0);
    }
}
internal static class Obra
{
    internal const int Estacion = 21821, Rayos = 21823, Alarma = 21825;
    internal const float AltoRayos = 6.6f;
    private const int Pilas = 527;

    internal static IEnumerable<Vector3> Donde(int cual)
    {
        foreach (var p in Puesta.Todas)
            if (p != null && p.Cual == cual)
                yield return p.transform.position;
    }

    internal static void Entrar()
    {
        try
        {
            Planos.Entrar("ClimaExtremo", () => T("Clima extremo", "Extreme Weather"), Hacer);
        }
        catch (Exception ex)
        {
            RLog.Error("[Clima] obras: " + ex);
        }
    }

    private static Material Metal =>
        Liso(new Color(.46f, .48f, .49f), .45f, .12f);
    private static Material Blanco =>
    Liso(new Color(.80f, .80f, .77f), .35f);
    private static Material Cobre =>
    Liso(new Color(.62f, .33f, .18f), .5f, .15f);
    private static Material Rojo =>
    Liso(new Color(.60f, .10f, .07f), .4f);
    private static Material Palo_ =>
    Liso(new Color(.30f, .20f, .12f), .15f);

    private static GameObject Tubo_(Transform p, Material m, Vector3 a, Vector3 b, float g, string n = "Tubo")
    {
        var d = b - a;
        return Pieza(p, n, Tubo, m, (a + b) / 2, Quaternion.FromToRotation(Vector3.up, d.normalized), new Vector3(g, d.magnitude / 2, g));
    }

    private static Transform Nudo(Transform p, string n, Vector3 q)
    {
        var g = new GameObject(n).transform;
        g.SetParent(p, false);
        g.localPosition = q;
        return g;
    }

    private static GameObject Grupo(Transform p, string n, Action<Transform> f)
    {
        var g = Nudo(p, n, Vector3.zero);
        f(g);
        return g.gameObject;
    }

    // ---------- la forma de cada una, por partes: sirve para la obra y para la terminada ----------
    private static GameObject Pata(Transform p, int i)
    {
        float a = i * 120f * Mathf.Deg2Rad;
        return Tubo_(p, Metal, new Vector3(Mathf.Cos(a) * .62f, 0, Mathf.Sin(a) * .62f), new Vector3(Mathf.Cos(a) * .04f, 1.55f, Mathf.Sin(a) * .04f), .045f, "Pata" + i);
    }

    private static void Copas(Transform g)
    {
        Pieza(g, "Eje", Tubo, Metal, new Vector3(0, .05f, 0), Quaternion.identity, new Vector3(.03f, .07f, .03f));
        for (int i = 0; i < 3; i++)
        {
            var r = Quaternion.Euler(0, i * 120f, 0);
            Pieza(g, "Brazo", Tubo, Metal, r * new Vector3(.13f, .10f, 0), r * Quaternion.Euler(0, 0, 90), new Vector3(.012f, .13f, .012f));
            Pieza(g, "Copa", Esfera, Blanco, r * new Vector3(.27f, .10f, 0), r, new Vector3(.09f, .11f, .11f));
        }
    }

    private static void Veleta(Transform g)
    {
        Pieza(g, "Vara", Cubo, Metal, Vector3.zero, Quaternion.identity, new Vector3(.018f, .018f, .62f));
        Pieza(g, "Cola", Cubo, Rojo, new Vector3(0, .06f, -.25f), Quaternion.identity, new Vector3(.008f, .17f, .16f));
        Pieza(g, "Punta", Cubo, Rojo, new Vector3(0, 0, .31f), Quaternion.Euler(0, 45, 0), new Vector3(.07f, .02f, .07f));
    }

    private static void Hacer()
    {
        Cargar("ClimaExtremo", "ClimaExtremo.bin");
        {   // estación: trípode, caja con el registrador, radio, garita blanca y arriba el anemómetro con su veleta
            var r = Copiar(Estacion, Mesa, "estacion", T("Estación meteorológica", "Weather station"), out var nodo, out var hecho);
            GameObject Mastil(Transform p) => Tubo_(p, Metal, new Vector3(0, .9f, 0), new Vector3(0, 3.05f, 0), .05f, "Mastil");
            GameObject Caja_(Transform p) => Grupo(p, "Caja", g =>
            {
                Poner(g, "utility_box_02", new Vector3(0, .82f, .12f), Quaternion.identity, .62f);
            });
            GameObject Garita(Transform p) => Grupo(p, "Garita", g =>
            {
                for (int i = 0; i < 7; i++)
                    Pieza(g, "Plato", Tubo, Blanco, new Vector3(0, 1.82f + i * .045f, .16f), Quaternion.identity, new Vector3(.24f, .008f, .24f));
                Pieza(g, "Tapa", Esfera, Blanco, new Vector3(0, 2.13f, .16f), Quaternion.identity, new Vector3(.25f, .08f, .25f));
                Tubo_(g, Metal, new Vector3(0, 1.97f, 0), new Vector3(0, 1.97f, .16f), .025f);
            });
            GameObject Arriba(Transform p) => Grupo(p, "Arriba", g =>
            {
                Tubo_(g, Metal, new Vector3(-.36f, 2.86f, 0), new Vector3(.36f, 2.86f, 0), .03f);
                Tubo_(g, Metal, new Vector3(.36f, 2.86f, 0), new Vector3(.36f, 3.0f, 0), .025f);
                Pieza(g, "Pluvio", Tubo, Cobre, new Vector3(-.36f, 2.98f, 0), Quaternion.identity, new Vector3(.15f, .12f, .15f));
                Pieza(g, "Panel", Cubo, Liso(new Color(.05f, .07f, .14f), .8f), new Vector3(0, 2.42f, -.20f), Quaternion.Euler(-48, 0, 0), new Vector3(.46f, .025f, .34f));
            });
            var ing = nodo.Find("Ingredients");
            Borrar(ing);
            var palos = new List<GameObject>();
            for (int i = 0; i < 3; i++)
                palos.Add(Pata(ing, i));
            palos.Add(Mastil(ing));
            var g1 = Garita(ing);
            var g2 = Arriba(ing);
            var g3 = Caja_(ing);
            Pide(r, nodo, (Palo, palos.ToArray()), (Cinta, new[] { g1 }), (Cable, new[] { g2 }), (Circuito, new[] { g3 }));
            Medida(nodo, hecho, new Vector3(.8f, 2.4f, .8f));
            var ver = hecho.Find("Renderables");
            Borrar(ver);
            for (int i = 0; i < 3; i++)
                Pata(ver, i);
            Mastil(ver);
            Garita(ver);
            Arriba(ver);
            Caja_(ver);
            Copas(Nudo(ver, "Copas", new Vector3(.36f, 3.0f, 0)));
            Veleta(Nudo(ver, "Veleta", new Vector3(0, 3.10f, 0)));
            Sombras(ver);
            hecho.gameObject.AddComponent<Puesta>();
            Agregar(r, () => T("Dice qué mal tiempo viene, cuándo y qué hacer.", "Tells what bad weather comes, when, what to do."));
        }
        {   // pararrayos: un poste alto con punta de cobre y el cable que baja a tierra
            var r = Copiar(Rayos, Mesa, "pararrayos", T("Pararrayos", "Lightning rod"), out var nodo, out var hecho);
            const float A = AltoRayos;
            GameObject Tramo(Transform p, int i) => i < 3
                ? Tubo_(p, i == 2 ? Metal : Palo_, new Vector3(0, i * 1.75f, 0), new Vector3(0, i * 1.75f + 1.8f, 0), .13f - i * .03f, "Tramo" + i)
                : Tubo_(p, Palo_, new Vector3(i == 3 ? .75f : -.75f, 0, i == 3 ? .35f : .35f), new Vector3(0, 1.5f, 0), .07f, "Tornapunta" + i);
            GameObject Punta(Transform p) => Grupo(p, "Punta", g =>
            {
                Tubo_(g, Cobre, new Vector3(0, 5.2f, 0), new Vector3(0, A, 0), .035f);
                Pieza(g, "Bola", Esfera, Cobre, new Vector3(0, 5.75f, 0), Quaternion.identity, Vector3.one * .16f);
                for (int i = 0; i < 3; i++)
                {
                    var q = Quaternion.Euler(0, i * 120, 0);
                    Tubo_(g, Cobre, new Vector3(0, 6.05f, 0), new Vector3(0, 6.05f, 0) + q * new Vector3(.22f, .28f, 0), .016f);
                }
            });
            GameObject Baja_(Transform p) => Grupo(p, "Bajante", g =>
            {
                Tubo_(g, Cobre, new Vector3(.085f, 0, 0), new Vector3(.05f, 5.3f, 0), .016f);
                Tubo_(g, Cobre, new Vector3(.085f, .03f, 0), new Vector3(.55f, .02f, -.2f), .016f);
                Tubo_(g, Metal, new Vector3(.55f, -.1f, -.2f), new Vector3(.55f, .16f, -.2f), .03f);
            });
            var ing = nodo.Find("Ingredients");
            Borrar(ing);
            var palos = new List<GameObject>();
            for (int i = 0; i < 5; i++)
                palos.Add(Tramo(ing, i));
            var c1 = Punta(ing);
            var c2 = Baja_(ing);
            Pide(r, nodo, (Palo, palos.ToArray()), (Cable, new[] { c1, c2 }));
            Medida(nodo, hecho, new Vector3(.4f, 2.4f, .4f));
            var ver = hecho.Find("Renderables");
            Borrar(ver);
            for (int i = 0; i < 5; i++)
                Tramo(ver, i);
            Punta(ver);
            Baja_(ver);
            Sombras(ver);
            hecho.gameObject.AddComponent<Puesta>();
            Agregar(r, () => T("Atrae los rayos y protege lo que hay alrededor.", "Draws lightning and protects what is around it."));
        }
        {   // sirena: dos bocinas en un poste, con su caja
            var r = Copiar(Alarma, Mesa, "sirena", T("Sirena de alerta", "Warning siren"), out var nodo, out var hecho);
            GameObject Tramo(Transform p, int i) => i < 2
                ? Tubo_(p, Palo_, new Vector3(0, i * 1.5f, 0), new Vector3(0, i * 1.5f + 1.55f, 0), .12f - i * .02f, "Tramo" + i)
                : Tubo_(p, Palo_, new Vector3(-.5f, 2.72f, 0), new Vector3(.5f, 2.72f, 0), .06f, "Travesano");
            GameObject Bocinas(Transform p) => Grupo(p, "Bocinas", g =>
            {
                for (int k = -1; k < 2; k += 2)
                {
                    for (int i = 0; i < 6; i++)
                        Pieza(g, "Cono", Tubo, i == 5 ? Metal : Rojo, new Vector3(k * (.18f + i * .07f), 2.92f, 0), Quaternion.Euler(0, 0, 90), new Vector3(.10f + i * i * .011f, .036f, .10f + i * i * .011f));
                }
                Pieza(g, "Motor", Tubo, Metal, new Vector3(0, 2.92f, 0), Quaternion.Euler(0, 0, 90), new Vector3(.17f, .15f, .17f));
            });
            GameObject Caja_(Transform p) => Poner(p, "power_box_01", new Vector3(0, 1.15f, .075f), Quaternion.identity, .7f);
            var ing = nodo.Find("Ingredients");
            Borrar(ing);
            var palos = new List<GameObject>();
            for (int i = 0; i < 3; i++)
                palos.Add(Tramo(ing, i));
            var c1 = Bocinas(ing);
            var c2 = Caja_(ing);
            Pide(r, nodo, (Palo, palos.ToArray()), (Circuito, new[] { c1 }), (Pilas, new[] { c2 }));
            Medida(nodo, hecho, new Vector3(.45f, 2.4f, .45f));
            var ver = hecho.Find("Renderables");
            Borrar(ver);
            for (int i = 0; i < 3; i++)
                Tramo(ver, i);
            Bocinas(ver);
            Caja_(ver);
            Sombras(ver);
            hecho.gameObject.AddComponent<Puesta>();
            Agregar(r, () => T("Suena en la base antes de que llegue el mal tiempo.", "Sounds at your base before bad weather arrives."));
        }
    }

    private static void Sombras(Transform t)
    {
        foreach (var r in t.GetComponentsInChildren<Renderer>(true))
            r.shadowCastingMode = r.bounds.size.magnitude > .5f
            ? UnityEngine.Rendering.ShadowCastingMode.On
            : UnityEngine.Rendering.ShadowCastingMode.Off;
    }
}
