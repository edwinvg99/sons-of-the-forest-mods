// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// Las formas de todo lo que se construye. Cada una se describe una sola vez, por partes: sirve para la obra a medio hacer y para la terminada.
// Generador, cajas, radio, cámara, cofre, estufa, taladro de mesa y lámparas: modelos de Poly Haven (dominio público). Lo demás son formas sencillas.
using System;
using System.Collections.Generic;
using System.Linq;
using Comun;
using RedLoader;
using UnityEngine;
using static Comun.Idioma;
using static Comun.Modelos;
using static Comun.Planos;
namespace Ingenieria;

internal static class Obra
{
    internal const int Primero = 21831;
    internal const string Marca = "Ingenieria_";
    private const int Pila = 527, BatCarro = 661, Bombillo = 635, Plata = 502, Hueso = 405;
    internal static int Id(Tipo t) => Primero + ((int)t - 1) * 2;

    internal static string Nombre(Tipo t) => t switch
    {
        Tipo.Generador => T("Generador", "Generator"),
        Tipo.Eolico => T("Molino de viento", "Wind turbine"),
        Tipo.Bateria => T("Banco de baterías", "Battery bank"),
        Tipo.Transformador => T("Transformador", "Transformer"),
        Tipo.Fusibles => T("Caja de fusibles", "Fuse box"),
        Tipo.Interruptor => T("Interruptor", "Switch"),
        Tipo.Controlador => T("Controlador", "Controller"),
        Tipo.Computadora => T("Computadora", "Computer"),
        Tipo.Reflector => T("Reflector", "Floodlight"),
        Tipo.Sensor => T("Sensor", "Sensor"),
        Tipo.Sirena => T("Sirena", "Siren"),
        Tipo.Camara => T("Cámara", "Camera"),
        Tipo.Puerta => T("Puerta automática", "Automatic door"),
        Tipo.Cinta => T("Cinta transportadora", "Conveyor belt"),
        Tipo.Almacen => T("Almacén", "Storage"),
        Tipo.Trituradora => T("Trituradora", "Crusher"),
        Tipo.Sierra => T("Aserradero", "Sawmill"),
        Tipo.Horno => T("Horno eléctrico", "Electric furnace"),
        Tipo.Ensambladora => T("Ensambladora", "Assembler"),
        Tipo.Bobina => T("Bobina Tesla", "Tesla coil"),
        Tipo.Taladro => T("Taladro minero", "Mining drill"),
        _ => "?"
    };

    internal static void Entrar()
    {
        try
        {
            Planos.Entrar("Ingenieria", () => T("Ingeniería", "Engineering"), Hacer);
        }
        catch (Exception ex)
        {
            RLog.Error("[Inge] obras: " + ex);
        }
    }

    // ---------- materiales y piezas ----------
    internal static Material Acero =>
        Liso(new Color(.42f, .44f, .45f), .5f, .12f);
    internal static Material Oscuro =>
    Liso(new Color(.12f, .125f, .13f), .45f, .1f);
    internal static Material Cobre =>
    Liso(new Color(.66f, .34f, .17f), .55f, .15f);
    internal static Material Rojo =>
    Liso(new Color(.62f, .10f, .07f), .4f);
    internal static Material Ambar =>
    Liso(new Color(.85f, .55f, .10f), .4f);
    internal static Material Madera =>
    Liso(new Color(.33f, .22f, .13f), .15f);
    internal static Material Goma =>
    Liso(new Color(.055f, .055f, .06f), .22f);
    internal static Material Claro =>
    Liso(new Color(.78f, .78f, .74f), .35f);
    internal static Material Verde =>
    Liso(new Color(.16f, .30f, .22f), .4f);

    internal static GameObject Vara(Transform p, Material m, Vector3 a, Vector3 b, float g, string n = "Vara")
    {
        var d = b - a;
        return Pieza(p, n, Tubo, m, (a + b) / 2, Quaternion.FromToRotation(Vector3.up, d.normalized), new Vector3(g, d.magnitude / 2, g));
    }

    internal static GameObject Bloque(Transform p, Material m, Vector3 q, Vector3 t, Quaternion? r = null, string n = "Bloque") =>
        Pieza(p, n, Cubo, m, q, r ?? Quaternion.identity, t);
    internal static GameObject Disco(Transform p, Material m, Vector3 q, float d, float grueso, Quaternion? r = null, string n = "Disco") =>
        Pieza(p, n, Tubo, m, q, r ?? Quaternion.identity, new Vector3(d, grueso / 2, d));

    internal static GameObject Grupo(Transform p, string n, Vector3 q, Action<Transform> f)
    {
        var g = new GameObject(n).transform;
        g.SetParent(p, false);
        g.localPosition = q;
        f(g);
        return g.gameObject;
    }

    private static readonly Quaternion Acostado = Quaternion.Euler(0, 0, 90);
    /// <summary>El foquito que dice cómo está: Puesta le cambia el color.</summary>
    private static void Foco(Transform p, Vector3 q, float t = .035f) =>
        Pieza(p, "Foco", Esfera, Brillo(new Color(.10f, .10f, .10f)), q, Quaternion.identity, Vector3.one * t);

    /// <summary>El interruptor propio, encima de la toma del cable: una cajita con palanca y una luz verde o roja.</summary>
    private static void Llave(Transform v, Vector3 q)
    {
        q += new Vector3(0, .25f, 0);
        Bloque(v, Acero, q, new Vector3(.12f, .17f, .08f), null, "LlaveCaja");
        Bloque(v, Oscuro, q + new Vector3(0, -.015f, .041f), new Vector3(.045f, .10f, .004f), null, "LlaveRanura");
        Vara(v, Madera, q - new Vector3(0, .16f, .02f), q - new Vector3(0, .07f, .02f), .03f);
        Grupo(v, "Llave", q + new Vector3(0, -.015f, .035f), g =>
        {
            Vara(g, Acero, Vector3.zero, new Vector3(0, 0, .075f), .016f);
            Pieza(g, "Pomo", Esfera, Rojo, new Vector3(0, 0, .08f), Quaternion.identity, Vector3.one * .036f);
        });
        Pieza(v, "LlaveLuz", Esfera, Brillo(new Color(.10f, .10f, .10f)), q + new Vector3(0, .062f, .040f), Quaternion.identity, Vector3.one * .026f);
    }

    private static void Uno(Tipo t, Vector3 caja, Action<Transform, Action<int, GameObject>> forma, int cables = 1, Action<Transform> fin = null)
    {
        try
        {
            string clave = t.ToString().ToLowerInvariant();
            var r = Electrico(Id(t), clave, Nombre(t), Motor.Gasta(t), t is Tipo.Generador or Tipo.Eolico or Tipo.Bateria, out var nodo, out var hecho, out var ver, out var cable);
            var l = new SortedDictionary<int, List<GameObject>>();
            var ing = nodo.Find("Ingredients");
            forma(ing, (i, g) =>
            {
                if (!l.TryGetValue(i, out var x))
                    l[i] = x = new();
                x.Add(g);
            });
            if (!l.TryGetValue(Cable, out var ca))
                l[Cable] = ca = new();
            ca.Add(cable);
            Pide(r, nodo, l.Select(x => (x.Key, x.Value.ToArray())).ToArray());
            Medida(nodo, hecho, caja);
            forma(ver, (_, _) => { });
            fin?.Invoke(ver);
            foreach (var x in ver.GetComponentsInChildren<Renderer>(true))
                x.shadowCastingMode = x.bounds.size.magnitude > .45f
                ? UnityEngine.Rendering.ShadowCastingMode.On
                : UnityEngine.Rendering.ShadowCastingMode.Off;
            bool solo = t is Tipo.Eolico or Tipo.Fusibles or Tipo.Interruptor or Tipo.Reflector or Tipo.Sensor or Tipo.Sirena or Tipo.Camara;
            Toma.Poner(hecho, ver, solo
            ? new Vector3(0, .72f, t == Tipo.Eolico ? .12f : .09f)
            : new Vector3(caja.x / 2 + (t == Tipo.Puerta ? .22f : .13f), .46f, 0), !solo);
            if (new Aparato { Tipo = t }.SeApaga && t != Tipo.Interruptor)
                Llave(ver, solo
                ? new Vector3(0, .72f, t == Tipo.Eolico ? .12f : .09f)
                : new Vector3(caja.x / 2 + (t == Tipo.Puerta ? .22f : .13f), .46f, 0));
            hecho.gameObject.AddComponent<Puesta>();
            Agregar(r, () => Textos.Corto(t));
        }
        catch (Exception ex) { RLog.Error($"[Inge] {t}: {ex}"); }
    }

    private static void Patas(Transform p, Action<int, GameObject> mas, float x, float z, float y, Material m = null, float g = .06f)
    {
        for (int i = 0; i < 4; i++)
            mas(Palo, Vara(p, m ?? Madera, new Vector3((i & 1) == 0 ? x : -x, 0, (i & 2) == 0 ? z : -z), new Vector3((i & 1) == 0 ? x : -x, y, (i & 2) == 0 ? z : -z), g));
    }

    private static void Poste(Transform p, Action<int, GameObject> mas, float y, float g = .09f)
    {
        mas(Palo, Vara(p, Madera, new Vector3(0, -.15f, 0), new Vector3(0, y, 0), g));
        for (int i = 0; i < 2; i++)
            mas(Palo, Vara(p, Madera, new Vector3(i == 0 ? .36f : -.36f, 0, -.12f), new Vector3(0, .62f, 0), .05f));
    }

    private static void Hacer()
    {
        Cargar("Ingenieria", "Ingenieria.bin");
        Uno(Tipo.Generador, new Vector3(1f, .85f, .75f), (p, m) =>
        {
            m(Palo, Vara(p, Madera, new Vector3(-.5f, .05f, -.24f), new Vector3(.5f, .05f, -.24f), .08f));
            m(Palo, Vara(p, Madera, new Vector3(-.5f, .05f, .24f), new Vector3(.5f, .05f, .24f), .08f));
            m(Circuito, Poner(p, "portable_generator", new Vector3(0, .09f, 0), null, 1.18f));
            m(BatCarro, Grupo(p, "Escape", new Vector3(.36f, .72f, -.12f), g =>
            {
                Vara(g, Oscuro, Vector3.zero, new Vector3(0, .22f, 0), .06f);
                Vara(g, Oscuro, new Vector3(0, .22f, 0), new Vector3(.10f, .28f, 0), .06f);
            }));
        }, fin: v => Foco(v, new Vector3(-.30f, .60f, .33f)));
        Uno(Tipo.Eolico, new Vector3(.7f, 2.4f, .7f), (p, m) =>
        {
            for (int i = 0; i < 3; i++)
            {
                float a = i * 120 * Mathf.Deg2Rad;
                m(Palo, Vara(p, Madera, new Vector3(Mathf.Cos(a) * .7f, 0, Mathf.Sin(a) * .7f), new Vector3(0, 2.1f, 0), .08f));
            }
            for (int i = 0; i < 3; i++)
                m(Palo, Vara(p, i == 0 ? Madera : Acero, new Vector3(0, i * 1.85f - .1f, 0), new Vector3(0, i * 1.85f + 1.85f, 0), .13f - i * .025f));
            m(Circuito, Grupo(p, "Cabeza", new Vector3(0, 5.55f, 0), g =>
            {
                Pieza(g, "Motor", Tubo, Claro, new Vector3(0, 0, .05f), Quaternion.Euler(90, 0, 0), new Vector3(.26f, .32f, .26f));
                Bloque(g, Rojo, new Vector3(0, .08f, -.62f), new Vector3(.02f, .42f, .42f));
                Vara(g, Acero, new Vector3(0, 0, -.2f), new Vector3(0, 0, -.6f), .04f);
                Grupo(g, "Aspas", new Vector3(0, 0, .42f), h =>
                {
                    Pieza(h, "Cubo", Esfera, Rojo, Vector3.zero, Quaternion.identity, new Vector3(.2f, .2f, .26f));
                    for (int i = 0; i < 3; i++)
                    {
                        var q = Quaternion.Euler(0, 0, i * 120);
                        Bloque(h, Claro, q * new Vector3(0, .62f, 0), new Vector3(.17f, 1.10f, .022f), q * Quaternion.Euler(0, 24, 0));
                        Bloque(h, Rojo, q * new Vector3(0, 1.24f, 0), new Vector3(.13f, .16f, .022f), q * Quaternion.Euler(0, 24, 0));
                    }
                });
            }));
            m(Lona, Grupo(p, "Caja", new Vector3(0, 1.05f, .10f), g =>
            {
                Poner(g, "power_box_01", new Vector3(0, -.2f, 0), null, .7f);
            }));
        }, 1, v => Foco(v, new Vector3(0, 1.28f, .24f)));
        Uno(Tipo.Bateria, new Vector3(1.05f, 1f, .55f), (p, m) =>
        {
            Patas(p, m, .46f, .20f, .95f, Acero, .045f);
            for (int k = 0; k < 2; k++)
                m(Cinta, Bloque(p, Acero, new Vector3(0, .12f + k * .43f, 0), new Vector3(.98f, .03f, .46f)));
            for (int k = 0; k < 2; k++)
                m(BatCarro, Grupo(p, "Fila", new Vector3(0, .13f + k * .43f, 0), g =>
                {
                    for (int i = 0; i < 3; i++)
                    {
                        float x = (i - 1) * .30f;
                        Bloque(g, Oscuro, new Vector3(x, .14f, 0), new Vector3(.25f, .25f, .34f));
                        Bloque(g, Ambar, new Vector3(x, .15f, .172f), new Vector3(.16f, .10f, .006f));
                        Pieza(g, "Borne", Tubo, Rojo, new Vector3(x - .07f, .29f, .06f), Quaternion.identity, new Vector3(.03f, .025f, .03f));
                        Pieza(g, "Borne", Tubo, Acero, new Vector3(x + .07f, .29f, .06f), Quaternion.identity, new Vector3(.03f, .025f, .03f));
                        if (i < 2)
                            Vara(g, Cobre, new Vector3(x + .07f, .31f, .06f), new Vector3(x + .23f, .31f, .06f), .016f);
                    }
                }));
            m(Circuito, Grupo(p, "Tablero", new Vector3(0, .98f, .20f), g =>
            {
                Bloque(g, Verde, Vector3.zero, new Vector3(.62f, .12f, .05f));
            }));
        }, 1, v =>
        {
            for (int i = 0; i < 10; i++)
                Bloque(v, Brillo(new Color(.10f, .10f, .10f)), new Vector3(-.255f + i * .0566f, .98f, .228f), new Vector3(.042f, .07f, .008f), null, "Nivel" + i);
        });
        Uno(Tipo.Transformador, new Vector3(1f, 1.75f, .6f), (p, m) =>
        {
            Patas(p, m, .40f, .15f, .14f);
            m(BatCarro, Poner(p, "utility_box_02", new Vector3(0, .10f, 0), null, 1.05f));
            m(Circuito, Grupo(p, "Aisladores", new Vector3(0, 1.27f, 0), g =>
            {
                for (int i = 0; i < 3; i++)
                {
                    float x = (i - 1) * .28f;
                    for (int k = 0; k < 4; k++)
                        Disco(g, Claro, new Vector3(x, .04f + k * .055f, 0), .15f - k * .018f, .03f);
                    Pieza(g, "Punta", Esfera, Cobre, new Vector3(x, .28f, 0), Quaternion.identity, Vector3.one * .055f);
                }
            }));
            for (int k = 0; k < 2; k++)
                m(Cable, Vara(p, Cobre, new Vector3(k * .28f - .28f, 1.56f, 0), new Vector3(k * .28f, 1.56f, 0), .018f));
        }, 1, v => Foco(v, new Vector3(-.36f, 1.10f, .24f)));
        Uno(Tipo.Fusibles, new Vector3(.7f, 1.6f, .4f), (p, m) =>
        {
            Poste(p, m, 1.62f);
            m(Tabla, Bloque(p, Madera, new Vector3(0, 1.25f, .05f), new Vector3(.52f, .62f, .035f)));
            m(Circuito, Poner(p, "power_box_01", new Vector3(0, .98f, .13f), null, 1.05f));
        }, 1, v =>
        {
            for (int i = 0; i < 6; i++)
                Bloque(v, Brillo(new Color(.10f, .10f, .10f)), new Vector3(-.19f + i * .076f, 1.60f, .075f), new Vector3(.045f, .025f, .02f), null, "Nivel" + i);
        });
        Uno(Tipo.Interruptor, new Vector3(.6f, 1.5f, .35f), (p, m) =>
        {
            Poste(p, m, 1.45f);
            m(Circuito, Grupo(p, "Caja", new Vector3(0, 1.22f, .07f), g =>
            {
                Bloque(g, Acero, Vector3.zero, new Vector3(.24f, .36f, .10f));
                Bloque(g, Ambar, new Vector3(0, .14f, .052f), new Vector3(.20f, .05f, .004f));
                Bloque(g, Oscuro, new Vector3(0, -.02f, .052f), new Vector3(.07f, .20f, .006f));
            }));
        }, 1, v =>
        {
            Grupo(v, "Palanca", new Vector3(0, 1.20f, .125f), g =>
            {
                Vara(g, Acero, Vector3.zero, new Vector3(0, 0, .14f), .025f);
                Pieza(g, "Pomo", Esfera, Rojo, new Vector3(0, 0, .15f), Quaternion.identity, Vector3.one * .06f);
            });
            Foco(v, new Vector3(.08f, 1.30f, .125f));
        });
        Uno(Tipo.Controlador, new Vector3(.7f, 1.45f, .5f), (p, m) =>
        {
            m(Tabla, Bloque(p, Madera, new Vector3(0, .05f, 0), new Vector3(.66f, .10f, .5f)));
            m(Circuito, Poner(p, "utility_box_01", new Vector3(0, .10f, 0), null, 1.12f));
            m(Circuito, Grupo(p, "Pantalla", new Vector3(0, 1.02f, .255f), g =>
            {
                Bloque(g, Oscuro, Vector3.zero, new Vector3(.42f, .26f, .05f));
                for (int i = 0; i < 4; i++)
                    Bloque(g, i == 0 ? Rojo : i == 1 ? Ambar : Claro, new Vector3(-.15f + i * .10f, -.17f, 0), new Vector3(.05f, .03f, .035f));
            }));
        }, 1, v =>
        {
            Bloque(v, Brillo(new Color(.03f, .04f, .04f)), new Vector3(0, 1.02f, .283f), new Vector3(.37f, .21f, .004f), null, "Luz");
            for (int i = 0; i < 5; i++)
                Bloque(v, Brillo(new Color(.45f, .95f, .60f), .6f), new Vector3(-.05f - (i * 7 % 3) * .02f, 1.095f - i * .036f, .287f), new Vector3(.20f + (i * 5 % 4) * .02f, .010f, .002f), null, "Linea");
        });
        Uno(Tipo.Computadora, new Vector3(1.4f, 1.35f, .75f), (p, m) =>
        {
            Patas(p, m, .60f, .28f, .74f);
            m(Tabla, Bloque(p, Madera, new Vector3(0, .77f, 0), new Vector3(1.36f, .05f, .70f)));
            m(Circuito, Grupo(p, "Monitor", new Vector3(.12f, .80f, -.10f), g =>
            {
                Bloque(g, Oscuro, new Vector3(0, .02f, 0), new Vector3(.26f, .03f, .22f));
                Vara(g, Oscuro, new Vector3(0, 0, -.03f), new Vector3(0, .16f, -.03f), .05f);
                Bloque(g, Oscuro, new Vector3(0, .34f, 0), new Vector3(.66f, .42f, .06f));
            }));
            m(Circuito, Poner(p, "vintage_radio_transceiver", new Vector3(-.42f, .795f, -.05f), Quaternion.Euler(0, 14, 0), .95f));
            m(Bombillo, Grupo(p, "Teclado", new Vector3(.12f, .81f, .20f), g =>
            {
                Bloque(g, Claro, Vector3.zero, new Vector3(.44f, .02f, .15f));
                for (int i = 0; i < 4; i++)
                    Bloque(g, Oscuro, new Vector3(0, .012f, -.05f + i * .033f), new Vector3(.40f, .010f, .024f));
            }));
        }, 1, v =>
        {
            Bloque(v, Brillo(new Color(.03f, .04f, .05f)), new Vector3(.12f, 1.14f, -.066f), new Vector3(.61f, .37f, .004f), null, "Luz");
            for (int i = 0; i < 3; i++)
                Bloque(v, Brillo(new Color(.35f, .75f, 1f), .7f), new Vector3(-.08f + i * .20f, 1.08f + i % 2 * .03f, -.062f), new Vector3(.14f, .10f + i * .05f, .002f), null, "Linea");
        });
        Uno(Tipo.Reflector, new Vector3(.7f, 2.4f, .5f), (p, m) =>
        {
            Poste(p, m, 3.0f, .10f);
            m(Palo, Vara(p, Madera, new Vector3(-.55f, 2.92f, 0), new Vector3(.55f, 2.92f, 0), .06f));
            for (int k = 0; k < 2; k++)
                m(Bombillo, Grupo(p, "Foco" + k, new Vector3(k == 0 ? -.32f : .32f, 3.02f, .10f), g =>
                {
                    g.localRotation = Quaternion.Euler(24, k == 0 ? -9 : 9, 0);
                    Bloque(g, Oscuro, Vector3.zero, new Vector3(.44f, .30f, .12f));
                    for (int i = 0; i < 4; i++)
                        Bloque(g, Acero, new Vector3(-.15f + i * .10f, 0, -.08f), new Vector3(.02f, .26f, .05f));
                }));
        }, 1, v =>
        {
            for (int k = 0; k < 2; k++)
            {
                var g = v.Find("Foco" + k);
                Bloque(g, Brillo(new Color(.10f, .10f, .10f)), new Vector3(0, 0, .063f), new Vector3(.38f, .24f, .004f), null, "Luz");
            }
        });
        Uno(Tipo.Sensor, new Vector3(.6f, 1.9f, .4f), (p, m) =>
        {
            Poste(p, m, 1.95f, .08f);
            m(Circuito, Grupo(p, "Caja", new Vector3(0, 1.98f, 0), g =>
            {
                Bloque(g, Claro, Vector3.zero, new Vector3(.20f, .14f, .16f));
                Pieza(g, "Ojo", Esfera, Oscuro, new Vector3(0, -.01f, .08f), Quaternion.identity, new Vector3(.13f, .11f, .09f));
                Vara(g, Acero, new Vector3(.07f, .06f, -.04f), new Vector3(.07f, .30f, -.04f), .012f);
            }));
        }, 1, v => Foco(v, new Vector3(0, 1.98f, .125f), .04f));
        Uno(Tipo.Sirena, new Vector3(.6f, 2.4f, .4f), (p, m) =>
        {
            Poste(p, m, 2.75f);
            m(Circuito, Grupo(p, "Bocinas", new Vector3(0, 2.68f, 0), g =>
            {
                for (int k = -1; k < 2; k += 2)
                    for (int i = 0; i < 6; i++)
                        Pieza(g, "Cono", Tubo, i == 5 ? Acero : Rojo, new Vector3(k * (.12f + i * .055f), 0, .06f), Acostado, new Vector3(.08f + i * i * .009f, .028f, .08f + i * i * .009f));
            }));
            m(Bombillo, Grupo(p, "Faro", new Vector3(0, 2.80f, 0), g =>
            {
                Disco(g, Oscuro, Vector3.zero, .17f, .05f);
            }));
        }, 1, v => Grupo(v, "Gira", new Vector3(0, 2.88f, 0), g =>
        {
            Pieza(g, "Luz", Esfera, Brillo(new Color(.20f, .03f, .02f)), Vector3.zero, Quaternion.identity, new Vector3(.13f, .15f, .13f));
        }));
        Uno(Tipo.Camara, new Vector3(.6f, 2.4f, .4f), (p, m) =>
        {
            Poste(p, m, 2.6f, .08f);
            m(Circuito, Poner(p, "security_camera_01", new Vector3(0, 2.52f, .22f), null, 1.1f));
            m(Bombillo, Vara(p, Acero, new Vector3(0, 2.55f, 0), new Vector3(0, 2.62f, .16f), .035f));
        }, 1, v => Foco(v, new Vector3(.05f, 2.60f, .02f), .025f));
        Uno(Tipo.Puerta, new Vector3(3.1f, 2.6f, .35f), (p, m) =>
        {
            for (int k = -1; k < 2; k += 2)
            {
                m(Palo, Vara(p, Madera, new Vector3(k * 1.36f, -.1f, 0), new Vector3(k * 1.36f, 2.55f, 0), .16f));
                m(Palo, Vara(p, Madera, new Vector3(k * 1.5f, -.1f, 0), new Vector3(k * 1.5f, 2.55f, 0), .14f));
            }
            m(Palo, Vara(p, Madera, new Vector3(-1.6f, 2.58f, 0), new Vector3(1.6f, 2.58f, 0), .17f));
            m(Circuito, Grupo(p, "Motor", new Vector3(0, 2.60f, .13f), g =>
            {
                Bloque(g, Acero, Vector3.zero, new Vector3(.40f, .20f, .14f));
                Bloque(g, Ambar, new Vector3(0, 0, .072f), new Vector3(.34f, .05f, .004f));
            }));
            for (int k = 0; k < 2; k++)
                for (int i = 0; i < 2; i++)
                {
                    var g = p.Find("Hoja" + k);
                    if (g == null)
                    {
                        g = new GameObject("Hoja" + k).transform;
                        g.SetParent(p, false);
                    }
                    m(Tabla, Bloque(g, Acero, new Vector3(k == 0 ? -.63f : .63f, .62f + i * 1.22f, 0), new Vector3(1.24f, 1.20f, .07f)));
                }
        }, 1, v =>
        {
            for (int k = 0; k < 2; k++)
            {
                var g = v.Find("Hoja" + k);
                float s = k == 0 ? -.63f : .63f;
                Bloque(g, Oscuro, new Vector3(s, 1.23f, .037f), new Vector3(1.24f, .05f, .02f));
                for (int i = 0; i < 4; i++)
                    Bloque(g, i % 2 == 0 ? Ambar : Oscuro, new Vector3(k == 0 ? -.10f - i * .11f : .10f + i * .11f, .30f, .037f), new Vector3(.09f, .30f, .01f), Quaternion.Euler(0, 0, 28));
                g.gameObject.AddComponent<BoxCollider>();
                var b = g.GetComponent<BoxCollider>();
                b.center = new Vector3(s, 1.22f, 0);
                b.size = new Vector3(1.25f, 2.42f, .10f);
            }
            Foco(v, new Vector3(.25f, 2.60f, .21f));
        });
        Uno(Tipo.Cinta, new Vector3(.7f, .8f, 2f), (p, m) =>
        {
            Patas(p, m, .28f, .72f, .60f, Acero, .05f);
            for (int k = -1; k < 2; k += 2)
                m(Tabla, Bloque(p, Verde, new Vector3(k * .315f, .66f, 0), new Vector3(.05f, .13f, 1.98f)));
            m(Lona, Grupo(p, "Banda", Vector3.zero, g =>
            {
                Bloque(g, Goma, new Vector3(0, .685f, 0), new Vector3(.56f, .03f, 1.94f));
                for (int i = 0; i < 5; i++)
                    Pieza(g, "Rodillo", Tubo, Acero, new Vector3(0, .64f, -.92f + i * .46f), Acostado, new Vector3(.07f, .28f, .07f));
            }));
        }, 1, v =>
        {
            for (int i = 0; i < 4; i++)
                Grupo(v, "Marca" + i, new Vector3(0, .702f, 0), g =>
                {
                    for (int k = -1; k < 2; k += 2)
                        Bloque(g, Ambar, new Vector3(k * .055f, 0, -.02f), new Vector3(.030f, .002f, .15f), Quaternion.Euler(0, -k * 42, 0));
                });
            Foco(v, new Vector3(.345f, .66f, .85f), .03f);
        });
        Uno(Tipo.Almacen, new Vector3(1.2f, 1.1f, .75f), (p, m) =>
        {
            Patas(p, m, .52f, .28f, .12f);
            m(Tabla, Bloque(p, Madera, new Vector3(0, .13f, 0), new Vector3(1.16f, .04f, .70f)));
            m(Tabla, Poner(p, "metal_tool_chest", new Vector3(0, .15f, 0), null, 1.55f));
        });
        Uno(Tipo.Trituradora, new Vector3(1.15f, 1.6f, 1f), (p, m) =>
        {
            Patas(p, m, .44f, .36f, .70f, Acero, .08f);
            m(Circuito, Grupo(p, "Cuerpo", new Vector3(0, .82f, 0), g =>
            {
                for (int k = -1; k < 2; k += 2)
                {
                    Bloque(g, Ambar, new Vector3(k * .46f, 0, 0), new Vector3(.06f, .42f, .82f));
                    Bloque(g, Ambar, new Vector3(0, 0, k * .39f), new Vector3(.92f, .42f, .05f));
                }
                Pieza(g, "MotorT", Tubo, Oscuro, new Vector3(.60f, -.05f, 0), Acostado, new Vector3(.28f, .13f, .28f));
            }));
            for (int k = 0; k < 2; k++)
                m(Tabla, Bloque(p, Acero, new Vector3(0, 1.24f, k == 0 ? .46f : -.46f), new Vector3(.98f, .50f, .035f), Quaternion.Euler(k == 0 ? 24 : -24, 0, 0)));
            for (int k = 0; k < 2; k++)
                m(Cinta, Bloque(p, Acero, new Vector3(k == 0 ? .55f : -.55f, 1.24f, 0), new Vector3(.035f, .50f, .88f), Quaternion.Euler(0, 0, k == 0 ? -20 : 20)));
            m(Palo, Bloque(p, Acero, new Vector3(0, .52f, .28f), new Vector3(.70f, .03f, .62f), Quaternion.Euler(28, 0, 0)));
        }, 1, v =>
        {
            for (int k = 0; k < 2; k++)
                Grupo(v, "Rodillo" + k, new Vector3(0, .95f, k == 0 ? .15f : -.15f), g =>
                {
                    Pieza(g, "Eje", Tubo, Oscuro, Vector3.zero, Acostado, new Vector3(.22f, .43f, .22f));
                    for (int i = 0; i < 24; i++)
                    {
                        var q = Quaternion.Euler(i * 45 + i / 8 * 20, 0, 0);
                        Bloque(g, Acero, q * new Vector3(0, .125f, 0) + new Vector3(-.32f + i / 8 * .32f, 0, 0), new Vector3(.09f, .06f, .05f), q);
                    }
                });
            Foco(v, new Vector3(-.30f, .92f, .425f));
        });
        Uno(Tipo.Sierra, new Vector3(1.1f, 1.35f, 1.5f), (p, m) =>
        {
            Patas(p, m, .42f, .60f, .72f);
            m(Tabla, Bloque(p, Madera, new Vector3(-.29f, .75f, 0), new Vector3(.46f, .06f, 1.44f)));
            m(Tabla, Bloque(p, Madera, new Vector3(.29f, .75f, 0), new Vector3(.46f, .06f, 1.44f)));
            m(Circuito, Grupo(p, "MotorS", new Vector3(.24f, .52f, 0), g =>
            {
                Pieza(g, "Motor", Tubo, Verde, Vector3.zero, Acostado, new Vector3(.30f, .17f, .30f));
                for (int i = 0; i < 4; i++)
                    Pieza(g, "Aro", Tubo, Oscuro, new Vector3(-.12f + i * .08f, 0, 0), Acostado, new Vector3(.32f, .010f, .32f));
            }));
            m(Cinta, Grupo(p, "Guarda", new Vector3(0, 1.18f, -.34f), g =>
            {
                Bloque(g, Ambar, new Vector3(0, .02f, .14f), new Vector3(.09f, .05f, .52f));
                Vara(g, Acero, new Vector3(0, 0, -.10f), new Vector3(0, -.42f, -.16f), .04f);
            }));
        }, 1, v =>
        {
            Grupo(v, "Disco", new Vector3(0, .80f, 0), g =>
            {
                Pieza(g, "Hoja", Tubo, Acero, Vector3.zero, Acostado, new Vector3(.66f, .006f, .66f));
                for (int i = 0; i < 16; i++)
                {
                    var q = Quaternion.Euler(i * 22.5f, 0, 0);
                    Bloque(g, Acero, q * new Vector3(0, .335f, 0), new Vector3(.012f, .045f, .045f), q * Quaternion.Euler(35, 0, 0));
                }
            });
            Foco(v, new Vector3(.45f, .82f, .65f));
        });
        Uno(Tipo.Horno, new Vector3(1f, 1.75f, .9f), (p, m) =>
        {
            m(Piedra, Bloque(p, Liso(new Color(.36f, .34f, .32f), .1f), new Vector3(-.22f, .06f, 0), new Vector3(.44f, .12f, .84f)));
            m(Piedra, Bloque(p, Liso(new Color(.33f, .31f, .30f), .1f), new Vector3(.22f, .06f, 0), new Vector3(.44f, .12f, .84f)));
            m(BatCarro, Poner(p, "barrel_stove", new Vector3(0, .12f, 0), null, 1.35f));
            m(Circuito, Grupo(p, "Caja", new Vector3(.45f, .75f, 0), g =>
            {
                Bloque(g, Oscuro, Vector3.zero, new Vector3(.12f, .34f, .26f));
                Bloque(g, Ambar, new Vector3(.062f, .10f, 0), new Vector3(.004f, .05f, .20f));
            }));
            for (int k = 0; k < 2; k++)
                m(Cable, Vara(p, Cobre, new Vector3(.40f, .62f + k * .10f, .10f), new Vector3(.26f, .60f + k * .12f, .22f), .022f));
        }, 1, v =>
        {
            Pieza(v, "Luz", Tubo, Brillo(new Color(.10f, .10f, .10f)), new Vector3(0, .62f, .385f), Quaternion.Euler(90, 0, 0), new Vector3(.24f, .012f, .24f));
            Foco(v, new Vector3(.52f, .70f, 0));
        });
        Uno(Tipo.Ensambladora, new Vector3(1.35f, 1.95f, .85f), (p, m) =>
        {
            Patas(p, m, .58f, .34f, .78f, Acero, .07f);
            m(Tabla, Bloque(p, Acero, new Vector3(0, .81f, 0), new Vector3(1.30f, .06f, .80f)));
            m(BatCarro, Poner(p, "old_drill_press", new Vector3(-.36f, .84f, -.06f), null, 1f));
            m(Circuito, Grupo(p, "Torre", new Vector3(.40f, .84f, -.22f), g =>
            {
                Bloque(g, Ambar, new Vector3(0, .30f, 0), new Vector3(.22f, .60f, .22f));
                Bloque(g, Oscuro, new Vector3(0, .42f, .112f), new Vector3(.16f, .14f, .006f));
            }));
            m(Circuito, Grupo(p, "Bandeja", new Vector3(.12f, .85f, .20f), g =>
            {
                Bloque(g, Oscuro, Vector3.zero, new Vector3(.46f, .025f, .32f));
            }));
        }, 1, v =>
        {
            Grupo(v, "Brazo", new Vector3(.40f, 1.50f, -.22f), g =>
            {
                Disco(g, Oscuro, Vector3.zero, .16f, .10f);
                Vara(g, Ambar, new Vector3(0, .02f, 0), new Vector3(0, .02f, .42f), .06f);
                Vara(g, Acero, new Vector3(0, .02f, .42f), new Vector3(0, -.30f, .42f), .04f);
                for (int k = -1; k < 2; k += 2)
                    Bloque(g, Oscuro, new Vector3(k * .04f, -.34f, .42f), new Vector3(.015f, .10f, .03f));
            });
            Foco(v, new Vector3(.40f, 1.27f, -.10f));
        });
        Uno(Tipo.Bobina, new Vector3(.9f, 2.4f, .9f), (p, m) =>
        {
            m(Piedra, Disco(p, Liso(new Color(.34f, .33f, .32f), .1f), new Vector3(0, .10f, 0), .95f, .22f));
            m(Piedra, Disco(p, Oscuro, new Vector3(0, .26f, 0), .62f, .12f));
            m(BatCarro, Vara(p, Oscuro, new Vector3(0, .3f, 0), new Vector3(0, 2.15f, 0), .20f));
            for (int k = 0; k < 4; k++)
                m(Cable, Grupo(p, "Espira" + k, new Vector3(0, .42f + k * .42f, 0), g =>
                {
                    for (int i = 0; i < 7; i++)
                        Disco(g, Cobre, new Vector3(0, i * .056f, 0), .27f, .034f);
                }));
            m(Circuito, Grupo(p, "Corona", new Vector3(0, 2.30f, 0), g =>
            {
                Pieza(g, "Toro", Esfera, Acero, Vector3.zero, Quaternion.identity, new Vector3(.78f, .26f, .78f));
                Pieza(g, "Punta", Esfera, Acero, new Vector3(0, .15f, 0), Quaternion.identity, Vector3.one * .16f);
            }));
        }, 1, v => Foco(v, new Vector3(0, .27f, .32f), .05f));
        Uno(Tipo.Taladro, new Vector3(1.3f, 2.4f, 1.3f), (p, m) =>
        {
            for (int i = 0; i < 4; i++)
            {
                float x = (i & 1) == 0 ? 1 : -1, z = (i & 2) == 0 ? 1 : -1;
                m(Palo, Vara(p, Acero, new Vector3(x * .68f, -.05f, z * .68f), new Vector3(x * .12f, 2.70f, z * .12f), .08f));
                m(Palo, Vara(p, Acero, new Vector3(x * .50f, .85f, z * .50f), new Vector3(i is 0 or 3 ? -x * .50f : x * .50f, .85f, i is 0 or 3 ? z * .50f : -z * .50f), .045f));
            }
            m(BatCarro, Grupo(p, "MotorM", new Vector3(0, 1.75f, 0), g =>
            {
                Disco(g, Ambar, Vector3.zero, .44f, .46f);
                Disco(g, Oscuro, new Vector3(0, .27f, 0), .34f, .10f);
            }));
            m(Circuito, Grupo(p, "Caja", new Vector3(0, 1.20f, .46f), g =>
            {
                Bloque(g, Oscuro, Vector3.zero, new Vector3(.26f, .30f, .10f));
            }));
            m(Tabla, Bloque(p, Acero, new Vector3(0, .42f, .55f), new Vector3(.46f, .03f, .55f), Quaternion.Euler(24, 0, 0)));
        }, 1, v =>
        {
            Grupo(v, "Broca", new Vector3(0, .75f, 0), g =>
            {
                Vara(g, Acero, new Vector3(0, -.75f, 0), new Vector3(0, .78f, 0), .09f);
                for (int i = 0; i < 16; i++)
                    Bloque(g, Oscuro, new Vector3(0, -.72f + i * .075f, 0), new Vector3(.36f - (i < 4 ? (4 - i) * .06f : 0), .018f, .10f), Quaternion.Euler(0, i * 38, 12));
            });
            Foco(v, new Vector3(.08f, 1.28f, .52f));
        });
    }
}
