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

    internal static int Id(Tipo t) =>
        t == Tipo.Compuerta ? 21829
        : t == Tipo.CamaraPared ? 21827
        : t == Tipo.CamaraMini ? 21819
        : t == Tipo.Fundidora ? Minerales.Obra.Fundidora
        : t == Tipo.Yunque ? Minerales.Obra.Yunque
        : Primero + ((int)t - 1) * 2;     // hasta el botón (21899): desde 21901 son los minerales, y dos con el mismo número no aparecen en multijugador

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
        Tipo.Almacen => T("Cofre de almacén", "Storage chest"),
        Tipo.Trituradora => T("Trituradora", "Crusher"),
        Tipo.Sierra => T("Aserradero", "Sawmill"),
        Tipo.Horno => T("Horno eléctrico", "Electric furnace"),
        Tipo.Ensambladora => T("Ensambladora", "Assembler"),
        Tipo.Bobina => T("Bobina Tesla", "Tesla coil"),
        Tipo.Taladro => T("Taladro minero", "Mining drill"),
        Tipo.Fundidora => T("Fundidora", "Smelter"),
        Tipo.Yunque => T("Yunque de herrero", "Blacksmith's anvil"),
        Tipo.Poste => T("Poste alto", "Tall wire pole"),
        Tipo.PosteDoble => T("Poste alto triple", "Tall triple wire pole"),
        Tipo.PosteBajo => T("Poste bajo", "Low wire pole"),
        Tipo.PosteBajoDoble => T("Poste bajo doble", "Low double wire pole"),
        Tipo.Farol => T("Farol alto", "Street lamp"),
        Tipo.FarolBajo => T("Farol bajo", "Garden lamp"),
        Tipo.CurvaD => T("Curva a la derecha", "Right curve belt"),
        Tipo.CurvaI => T("Curva a la izquierda", "Left curve belt"),
        Tipo.Clasificador => T("Clasificador", "Sorter"),
        Tipo.Estante => T("Estantería pequeña", "Small storage rack"),
        Tipo.Repisa => T("Estantería mediana", "Medium storage rack"),
        Tipo.Bodega => T("Estantería grande", "Large storage rack"),
        Tipo.Palanca => T("Palanca de color", "Coloured lever", "彩色拉杆"),
        Tipo.Boton => T("Botón de color", "Coloured button", "彩色按钮"),
        Tipo.Compuerta => T("Compuerta", "Belt gate", "传送带闸门"),
        Tipo.CamaraPared => T("Cámara de pared", "Wall camera", "壁挂摄像头"),
        Tipo.CamaraMini => T("Cámara pequeña", "Mini camera", "小型摄像头"),
        _ => "?"
    };

    /// <summary>Se cuelgan de una pared, un tronco o un techo, como el reflector del juego.</summary>
    internal static bool EnPared(Tipo t) => t is Tipo.CamaraPared or Tipo.CamaraMini;

    internal static void Entrar()
    {
        try
        {
            Planos.Aparte = () => new() { (Soplete.Hoja(), Tex("hoja_soplete", false)) };
            Planos.Entrar("Ingenieria", () => T("Energía", "Power"), Hacer, Tema, () => Temas);
        }
        catch (Exception ex)
        {
            RLog.Error("[Inge] obras: " + ex);
        }
    }

    // ---------- materiales y piezas ----------
    private static Material Metal(float r, float g, float b, float liso = .42f, float m = .12f) =>
        Tela("t_metal", new Color(r, g, b), liso, m);
    private static Material Cemento =>
    Tela("t_piedra", new Color(.35f, .335f, .32f), .12f);

    internal static Material Pintura(int g)
    {
        var c = Ventana.Letra(g);
        return Metal(c.r * .62f, c.g * .62f, c.b * .62f, .48f, .05f);
    }

    internal static Material Acero =>
    Metal(.40f, .42f, .43f);
    internal static Material Oscuro =>
    Metal(.13f, .135f, .14f, .38f);
    internal static Material Cobre =>
    Metal(.66f, .34f, .17f, .55f, .15f);
    internal static Material Rojo =>
    Metal(.58f, .11f, .08f, .36f);
    internal static Material Ambar =>
    Metal(.80f, .53f, .12f, .36f);
    internal static Material Madera =>
    Tela("t_madera", new Color(.34f, .235f, .145f), .15f);
    internal static Material Goma =>
    Tela("t_goma", new Color(.082f, .080f, .078f), .26f);
    internal static Material Claro =>
    Metal(.74f, .74f, .70f, .35f, 0f);
    internal static Material Verde =>
    Metal(.16f, .30f, .22f, .36f);
    private static Material Hierro =>
    Metal(.105f, .098f, .092f, .34f, .1f);
    private static Material Gris =>
    Metal(.21f, .22f, .225f, .36f, .1f);

    private static GameObject Pieza(Transform p, string n, Mesh m, Material mat, Vector3 q, Quaternion r, Vector3 e) =>
        Modelos.Pieza(p, n, mat.name.StartsWith("~") && (m == Cubo || m == Tubo)
        ? Medido(m == Cubo, e, mat == Goma && Mathf.Abs(e.x - .58f) < .01f)
        : m, mat, q, r, e);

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

    /// <summary>Donde entra el cable y, si se puede apagar, su interruptor: una sola cajita del color del aparato. En los postes es apenas una abrazadera.</summary>
    private static void Conexion(Transform v, Tipo t, Vector3 en, bool aparte, bool llave)
    {
        if (t is >= Tipo.Poste and <= Tipo.PosteBajoDoble)
        {
            bool alto = t is Tipo.Poste or Tipo.PosteDoble;
            float d = alto ? .11f : .045f;
            var m = alto ? Acero : Oscuro;
            Disco(v, m, new Vector3(0, en.y, 0), d + .016f, .045f);
            Vara(v, Oscuro, new Vector3(0, en.y, d / 2), en - new Vector3(0, 0, .010f), .034f);
            Vara(v, Goma, en - new Vector3(0, 0, .010f), en, .024f);
            return;
        }
        float k = aparte ? 1.2f : 1;
        var c = t is Tipo.Farol or Tipo.FarolBajo ? Hierro : aparte ? Gris : Oscuro;
        if (aparte)
            Vara(v, Oscuro, new Vector3(en.x, -.22f, en.z - .012f), new Vector3(en.x, en.y + .06f, en.z - .012f), .028f);
        float alta = llave ? .135f : .085f;
        var q = en + new Vector3(0, (.028f + alta / 2) * k, 0);
        Vara(v, Goma, en, en + new Vector3(0, .030f * k, 0), .026f * k);
        Bloque(v, c, q, new Vector3(.072f, alta, .044f) * k, null, "LlaveCaja");
        Bloque(v, c, q + new Vector3(0, 0, .024f * k), new Vector3(.060f, alta - .014f, .006f) * k);
        if (!llave)
            return;
        Bloque(v, Goma, q + new Vector3(0, -.014f * k, .0275f * k), new Vector3(.020f, .050f, .002f) * k, null, "LlaveRanura");
        Grupo(v, "Llave", q + new Vector3(0, -.014f * k, .024f * k), g =>
        {
            Vara(g, Acero, Vector3.zero, new Vector3(0, 0, .034f * k), .010f * k);
            Pieza(g, "Pomo", Esfera, Acero, new Vector3(0, 0, .036f * k), Quaternion.identity, Vector3.one * .017f * k);
        });
        Pieza(v, "LlaveLuz", Esfera, Brillo(new Color(.10f, .10f, .10f)), q + new Vector3(0, .040f * k, .026f * k), Quaternion.identity, Vector3.one * .015f * k);
    }

    /// <summary>El libro, por temas y de a dos por hoja: corriente, postes y luces, cintas, almacenes, máquinas, y control y defensa.</summary>
    private static readonly Tipo[] _libro = { Tipo.Generador, Tipo.Eolico, Tipo.Bateria, Tipo.Transformador, Tipo.Fusibles, Tipo.Interruptor, Tipo.PosteBajo, Tipo.PosteBajoDoble, Tipo.Poste, Tipo.PosteDoble, Tipo.FarolBajo, Tipo.Farol, Tipo.Cinta, Tipo.CurvaD, Tipo.CurvaI, Tipo.Clasificador, Tipo.Compuerta, Tipo.Palanca, Tipo.Boton, Tipo.Sensor, Tipo.Almacen, Tipo.Estante, Tipo.Repisa, Tipo.Bodega, Tipo.Taladro, Tipo.Trituradora, Tipo.Sierra, Tipo.Horno, Tipo.Ensambladora, Tipo.Controlador, Tipo.Computadora, Tipo.Camara, Tipo.CamaraPared, Tipo.CamaraMini, Tipo.Sirena, Tipo.Reflector, Tipo.Puerta, Tipo.Bobina };
    private static readonly Dictionary<Tipo, Action> _cola = new();
    private static string Tema(int hoja) =>
    hoja switch { < 3 => "", < 5 => "~postes", 5 => "~luces", < 8 => "~cintas", < 10 => "~mandos", < 12 => "~almacen", < 15 => "~maquinas", < 19 => "~control", _ => hoja >= Planos.Hojas ? "~mano" : "~minerales" };
    private static (string, string)[] Temas =>
        new[] { ("", T("Energía", "Power")), ("~postes", T("Postes", "Wire poles")), ("~luces", T("Luces", "Lights")), ("~cintas", T("Cintas", "Belts")), ("~mandos", T("Compuertas y mandos", "Gates and levers", "闸门与操作杆")), ("~almacen", T("Almacenes", "Storage")), ("~maquinas", T("Máquinas", "Machines")), ("~control", T("Control y defensa", "Control and defence")), ("~minerales", T("Minerales y metales", "Ores and Metals")), ("~mano", T("Se fabrica a mano", "Made by hand", "手工制作")) };
    private static void Uno(Tipo t, Vector3 caja, Action<Transform, Action<int, GameObject>> forma, int cables = 1, Action<Transform> fin = null) =>
        _cola[t] = () => Uno_(t, caja, forma, fin);

    private static void Uno_(Tipo t, Vector3 caja, Action<Transform, Action<int, GameObject>> forma, Action<Transform> fin)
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
            if (EnPared(t))
            {
                UnityEngine.Object.DestroyImmediate(cable);
                cable = Vara(ing, Goma, new Vector3(0, -.205f, .030f), new Vector3(0, -.03f, .030f), .022f);
            }
            if (!l.TryGetValue(Cable, out var ca))
                l[Cable] = ca = new();
            ca.Add(cable);
            Pide(r, nodo, l.Select(x => (x.Key, x.Value.ToArray())).ToArray());
            Medida(nodo, hecho, caja);
            if (EnPared(t))
                Colgar(r, nodo, hecho, caja);
            Cuerpo(hecho, t, caja);
            forma(ver, (_, _) => { });
            if (t == Tipo.Cinta)
            {
                foreach (var x in ver.GetComponentsInChildren<Transform>(true))
                    if (x.name == "Vara" && x.parent == ver)
                        x.name = "Pata";
                Fundir(ver, "Pata");
                foreach (var x in ver.GetComponentsInChildren<Transform>(true))
                    if (x.name == "Pata")
                        x.name = "Vara";
            }
            else
                Fundir(ver, "Cabeza", "Hoja0", "Hoja1", "Foco0", "Foco1", "street_lamp_01", "farol_bajo", "Bombilla");
            fin?.Invoke(ver);
            foreach (var x in ver.GetComponentsInChildren<Renderer>(true))
                x.shadowCastingMode = x.bounds.size.magnitude > .45f
                ? UnityEngine.Rendering.ShadowCastingMode.On
                : UnityEngine.Rendering.ShadowCastingMode.Off;
            bool solo = t is Tipo.Palanca or Tipo.Boton or Tipo.Eolico or Tipo.Fusibles or Tipo.Interruptor or Tipo.Reflector or Tipo.Sensor or Tipo.Sirena or Tipo.Camara or Tipo.CamaraPared or Tipo.CamaraMini or Tipo.Farol or Tipo.FarolBajo or >= Tipo.Poste and <= Tipo.PosteBajoDoble;
            Cajas[t] = caja;
            var en = t switch { Tipo.Eolico => new Vector3(0, .72f, .12f), Tipo.Poste or Tipo.PosteDoble or Tipo.PosteBajo or Tipo.PosteBajoDoble => new Vector3(0, 1.15f, t is Tipo.Poste or Tipo.PosteDoble ? .085f : .050f), Tipo.Farol => new Vector3(0, .84f, .085f), Tipo.FarolBajo => new Vector3(0, .34f, .095f), Tipo.CurvaD => new Vector3(-.14f, .46f, .14f), Tipo.CurvaI => new Vector3(.14f, .46f, .14f), Tipo.Clasificador => new Vector3(.52f, .46f, -.52f), Tipo.Palanca or Tipo.Boton => new Vector3(0, .16f, .118f), Tipo.CamaraPared => new Vector3(0, -.205f, .030f), Tipo.CamaraMini => new Vector3(0, -.215f, .030f), _ when solo => new Vector3(0, .72f, .068f), _ => new Vector3(caja.x / 2 + (t == Tipo.Puerta ? .22f : .13f), .46f, 0) };
            Toma.Poner(hecho, ver, en, !solo, false);
            if (Arriba(t) is { } pu)
                Toma.Subir(hecho, pu);
            Conexion(ver, t, en, !solo, new Aparato { Tipo = t }.SeApaga && t is not (Tipo.Interruptor or Tipo.Palanca or Tipo.Boton));
            hecho.gameObject.AddComponent<Puesta>();
            Agregar(r, () => Textos.Corto(t));
        }
        catch (Exception ex) { RLog.Error($"[Inge] {t}: {ex}"); }
    }

    /// <summary>La plantilla es la lámpara de pie del juego y trae su cuerpo: dos cápsulas hasta 1,38 m. Se acomodan al tamaño de la pieza: si no, una pieza alta no se deja levantar mirándola a los ojos,
    /// y las bajas, la puerta y las cámaras de pared chocan con un poste que no se ve.</summary>
    private static void Cuerpo(Transform hecho, Tipo t, Vector3 caja)
    {
        foreach (var c in hecho.GetComponentsInChildren<CapsuleCollider>(true))
        {
            if (c.isTrigger || c.transform != hecho && c.name != "Capsules")
                continue;
            if (c.transform != hecho)
            {
                c.transform.localPosition = Vector3.zero;
                c.transform.localRotation = Quaternion.identity;
                c.transform.localScale = Vector3.one;
            }
            bool fina = c.radius < .15f;
            c.direction = 1;
            if (EnPared(t))
            {
                c.direction = 2;
                c.radius = .08f;
                c.height = caja.z;
                c.center = new Vector3(0, .02f, caja.z / 2);
            }
            else if (t == Tipo.Puerta)
            {
                c.radius = .08f;
                c.height = caja.y;
                c.center = new Vector3((fina ? -.5f : .5f) * caja.x, caja.y / 2, 0);
            }
            else
            {
                float al = fina ? caja.y : Mathf.Min(.6f, caja.y), techo = fina ? caja.y : Mathf.Min(1.38f, caja.y);
                if (!fina)
                    c.radius = caja.y > 1.9f && Mathf.Min(caja.x, caja.z) < .45f
                    ? .11f
                    : Mathf.Min(c.radius, Mathf.Min(caja.x, caja.z) / 2);
                c.height = al;
                c.center = new Vector3(0, techo - al / 2, 0);
            }
        }
    }

    /// <summary>Se pone como el reflector de pared del juego: mira hacia afuera y siempre derecha.</summary>
    private static void Colgar(Sons.Crafting.Structures.StructureRecipe r, Transform nodo, Transform hecho, Vector3 caja)
    {
        var q = SonsSdk.ConstructionTools.GetRecipe(77);
        r._anchor = q._anchor;
        r._alignToSurface = true;
        r._canBeRotated = false;
        r._forceUp = q._forceUp;
        r._forceUpAngleThreshold = q._forceUpAngleThreshold;
        r._minPlaceDistance = q._minPlaceDistance;
        r._castRadiusFormula = q._castRadiusFormula;
        r._allowsTreePlacement = true;
        r._initialPlacementRotationOffset = Vector3.zero;
        var c = new Vector3(0, .02f, caja.z / 2 + .02f);
        foreach (var b in new[] { nodo.GetComponent<BoxCollider>(), hecho.GetComponent<BoxCollider>(), hecho.Find("Collision")?.GetComponent<BoxCollider>() })
            if (b != null)
            {
                b.center = c;
                b.size = caja;
            }
        var no = nodo.GetComponent<BoxCollider>();
        no.center = new Vector3(0, caja.z * .22f, caja.z * .58f);
        no.size = new Vector3(caja.x * .7f, caja.z * .3f, caja.z * .5f);
        var ui = nodo.Find("StructureInteractionObjects/UiLocator");
        if (ui != null)
            ui.localPosition = new Vector3(0, 0, caja.z / 2);
    }

    private static readonly Dictionary<string, Material> _pint = new();

    /// <summary>La misma cámara con otro color, según su vista.</summary>
    internal static Material Pintada(string n, int vista)
    {
        var b = Mat(n);
        if (vista == 0)
            return b;
        string k = n + vista;
        if (_pint.TryGetValue(k, out var m) && m != null)
            return m;
        m = new Material(b) { name = k, hideFlags = Queda };
        m.SetColor("_BaseColor", Camaras.Tonos[vista]);
        return _pint[k] = m;
    }

    /// <summary>La cabeza de una cámara, que gira sobre su soporte.</summary>
    private static GameObject CabezaDe(Transform p, Tipo t, float e) =>
        Grupo(p, "Cabeza", Camaras.Partes(t).Eje, g => Poner(g, t == Tipo.CamaraMini ? "camara2" : "camara1", default, null, e));
    private static void Ojo(Transform v, Tipo t, Vector3 q, float d) => Foco(v.Find("Cabeza"), q, d);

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

    /// <summary>Lo que ocupa cada uno en el piso.</summary>
    internal static readonly Dictionary<Tipo, Vector3> Cajas = new(); /// <summary>Lo que se ve de una pieza terminada, de su plano.</summary>
    internal static Transform Forma(Tipo t) =>
        Planos.Lista.First(r => r._id == Id(t))._builtPrefab.transform.Find("Renderables");
    /// <summary>De dónde cuelga en cada poste el cable del juego: de la punta, no de la mitad del palo.</summary>
    private static Vector3? Arriba(Tipo t) =>
        t switch { Tipo.PosteBajo or Tipo.PosteBajoDoble => Puntas(t)[0], Tipo.Poste => new Vector3(0, 4.38f, .055f), Tipo.PosteDoble => new Vector3(0, 5.38f, .055f), _ => null };
    /// <summary>De dónde salen los cables de cada poste, visto desde él.</summary>
    internal static Vector3[] Puntas(Tipo t) =>
        t switch { Tipo.Poste => _p1, Tipo.PosteDoble => _p3, Tipo.Farol => _pf, Tipo.PosteBajo => new[] { new Vector3(0, 2.14f, 0) }, Tipo.PosteBajoDoble => new[] { new Vector3(-.17f, 2.10f, 0), new Vector3(.17f, 2.10f, 0) }, _ => null };

    // los altos llevan brazos a los dos lados, como los de la calle: un par de líneas el sencillo y tres el grande; de arriba abajo, izquierda y derecha
    private static Vector3[] Pares(params float[] y)
    {
        var r = new Vector3[y.Length * 2];
        for (int i = 0; i < r.Length; i++)
            r[i] = new Vector3(i % 2 == 0 ? -.72f : .72f, y[i / 2], 0);
        return r;
    }

    private static readonly Vector3[] _p1 = Pares(4.24f), _p3 = Pares(5.24f, 4.62f, 4.0f), _pf = { new Vector3(0, 2.40f, -.17f) };
    private static Mesh _brazo;

    private static Mesh Brazo()
    {
        if (_brazo != null)
            return _brazo;
        const int l = 8, an = 9;
        var pe = new List<(float Y, float R)> { (0, 0), (0, .026f) };
        for (int i = 0; i < an; i++)
        {
            float y = .10f + i * .092f;
            pe.Add((y, .022f));
            pe.Add((y + .016f, .050f));
            pe.Add((y + .036f, .050f));
            pe.Add((y + .052f, .022f));
        }
        pe.Add((1, .020f));
        pe.Add((1, 0));
        int n = pe.Count;
        var v = new Vector3[n * l];
        var t = new List<int>();
        for (int i = 0; i < n; i++)
            for (int k = 0; k < l; k++)
            {
                float w = k * Mathf.PI * 2 / l;
                v[i * l + k] = new Vector3(Mathf.Cos(w) * pe[i].R, pe[i].Y, Mathf.Sin(w) * pe[i].R);
                if (i == n - 1)
                    continue;
                int a = i * l + k, b = i * l + (k + 1) % l;
                t.AddRange(new[] { a, a + l, b, b, a + l, b + l });
            }
        _brazo = new Mesh { name = "IngenieriaBrazo", hideFlags = HideFlags.DontUnloadUnusedAsset };
        _brazo.vertices = v;
        _brazo.uv = new Vector2[v.Length];
        _brazo.SetTriangles((Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<int>)t.ToArray(), 0);
        _brazo.RecalculateNormals();
        _brazo.RecalculateTangents();
        _brazo.RecalculateBounds();
        return _brazo;
    }

    private static void Aislador(Transform p, Vector3 punta, float e = 1)
    {
        Vara(p, Acero, punta - new Vector3(0, .17f * e, 0), punta, .018f * e);
        for (int k = 0; k < 3; k++)
            Disco(p, Claro, punta - new Vector3(0, (.10f - k * .035f) * e, 0), (.085f - k * .014f) * e, .024f * e);
        Pieza(p, "Punta", Esfera, Cobre, punta, Quaternion.identity, Vector3.one * .034f * e);
    }

    private static void Palos(Tipo t, bool alto, bool doble)
    {
        var u = Puntas(t);
        float y = !alto ? 2.0f : doble ? 5.42f : 4.42f, g = alto ? .11f : .045f;
        Uno(t, new Vector3(.24f, y, .24f), (p, m) =>
        {
            if (alto)
            {
                m(Palo, Vara(p, Madera, new Vector3(0, -.3f, 0), new Vector3(0, y / 2, 0), g));
                m(Palo, Vara(p, Madera, new Vector3(0, y / 2, 0), new Vector3(0, y, 0), g * .9f));
                if (doble)
                    m(Palo, Grupo(p, "Abrazaderas", Vector3.zero, h =>
                    {
                        for (int i = 0; i < u.Length; i += 2)
                            Disco(h, Acero, new Vector3(0, u[i].y - .12f, 0), .125f, .07f);
                    }));
                m(Cinta, Grupo(p, "Brazos", Vector3.zero, h =>
                {
                    foreach (var x in u)
                    {
                        var de = new Vector3(Mathf.Sign(x.x) * .04f, x.y - .12f, 0);
                        var q = x - de;
                        Pieza(h, "Brazo", Brazo(), Oscuro, de, Quaternion.FromToRotation(Vector3.up, q), new Vector3(1, q.magnitude, 1));
                    }
                }));
                return;
            }
            m(Palo, Grupo(p, "Tubo", Vector3.zero, h =>
            {
                Vara(h, Oscuro, new Vector3(0, -.2f, 0), new Vector3(0, y, 0), g);
                Disco(h, Acero, new Vector3(0, .02f, 0), .22f, .04f);
                Disco(h, Acero, new Vector3(0, .06f, 0), .11f, .05f);
            }));
            if (doble)
            {
                float a = u[1].x + .07f, h = u[0].y - .19f;
                m(Palo, Vara(p, Oscuro, new Vector3(-a, h, 0), new Vector3(a, h, 0), .035f));
            }
            m(Cinta, Grupo(p, "Aisladores", Vector3.zero, h =>
            {
                foreach (var x in u) Aislador(h, x, .8f);
            }));
        });
    }

    /// <summary>El pedazo de cinta que lleva cada máquina por dentro: entra por atrás y sale por el frente, a la misma altura que las demás cintas.</summary>
    private static GameObject Bancada(Transform p, float de, float a) => Grupo(p, "Bancada", Vector3.zero, g =>
    {
        float l = a - de, c = (a + de) / 2;
        for (int k = -1; k < 2; k += 2)
            Bloque(g, Verde, new Vector3(k * .315f, .66f, c), new Vector3(.05f, .13f, l));
        Bloque(g, Goma, new Vector3(0, .685f, c), new Vector3(.58f, .03f, l));
        int n = Mathf.Max(2, Mathf.RoundToInt(l / .42f));
        for (int i = 0; i < n; i++)
            Pieza(g, "Rodillo", Tubo, Acero, new Vector3(0, .64f, de + .08f + i * (l - .16f) / (n - 1)), Acostado, new Vector3(.07f, .28f, .07f));
    });

    private static void Flechas(Transform v, params float[] z)
    {
        for (int i = 0; i < z.Length; i++)
            Flecha(v, i).transform.localPosition = new Vector3(0, .703f, z[i]);
    }

    /// <summary>Tiras de caucho colgadas: lo que va en la cinta pasa por entre ellas.</summary>
    private static void Tiras(Transform p, float ancho, float arriba, float abajo, float z)
    {
        int n = Mathf.RoundToInt(ancho / .125f);
        for (int i = 0; i < n; i++)
            Bloque(p, Goma, new Vector3((i - (n - 1) / 2f) * ancho / n, (arriba + abajo) / 2, z + (i & 1) * .006f), new Vector3(ancho / n - .012f, arriba - abajo, .010f), Quaternion.Euler(0, 0, (i % 3 - 1) * 1.2f));
    }

    /// <summary>Una estantería de «n» cuerpos. «alto» estira el mueble; cada repisa lleva dos tablas y, si es la grande, el techo también sirve.</summary>
    private static void Rack(Tipo t, int n, float alto, bool techo)
    {
        float an = n * .93f, y1 = 1.92f * alto;
        Uno(t, new Vector3(an, y1, .62f), (p, m) =>
        {
            for (int i = 0; i < n; i++)
            {
                float x = (i - (n - 1) / 2f) * .93f;
                m(Palo, Poner(p, "worn_metal_rack", new Vector3(x, 0, 0)));
                p.GetChild(p.childCount - 1).localScale = new Vector3(1, alto, 1);
                m(Palo, Grupo(p, "Tirantes", Vector3.zero, g =>
                {
                    for (int k = -1; k < 2; k += 2)
                        Vara(g, Acero, new Vector3(x + k * .44f, .12f, -.31f - (k > 0 ? .012f : 0)), new Vector3(x - k * .44f, y1 - .12f, -.31f - (k > 0 ? .012f : 0)), .022f);
                }));
            }
            for (int k = -1; k < 2; k += 2)
                m(Palo, Vara(p, Madera, new Vector3(-an / 2 + .01f, .05f, k * .22f), new Vector3(an / 2 - .01f, .05f, k * .22f), .07f));
            for (int i = 0; i < (techo ? 4 : 3); i++)
            {
                float y = i == 3 ? y1 + .012f : (.443f + i * .49f) * alto;
                m(Tabla, Grupo(p, "Tablas", Vector3.zero, g =>
                {
                    for (int k = -1; k < 2; k += 2)
                        Bloque(g, Madera, new Vector3(0, y, k * .14f), new Vector3(an - .08f, .022f, .25f));
                }));
            }
            m(Cinta, Grupo(p, "Rótulo", new Vector3(0, y1 - .06f, .305f), g =>
            {
                Bloque(g, Verde, Vector3.zero, new Vector3(.62f, .10f, .012f));
            }));
        });
    }

    /// <summary>La banda de una curva: tramos rectos cortos sobre un cuarto de círculo.</summary>
    private static void Curva(Tipo t)
    {
        float l = t == Tipo.CurvaD ? 1 : -1;
        const int n = 9;
        (Vector3, Quaternion) En(float r, float y, int i)
        {
            float w = (i + .5f) / n * 90;
            var c = new Vector3(l * .7f, y, -.7f);
            return (c + new Vector3(-l * r * Mathf.Cos(w * Mathf.Deg2Rad), 0, r * Mathf.Sin(w * Mathf.Deg2Rad)), Quaternion.Euler(0, l * w, 0));
        }
        Uno(t, new Vector3(1.3f, .8f, 1.3f), (p, m) =>
        {
            foreach (var q in new[] { new Vector3(-l * .28f, 0, -.60f), new Vector3(l * .28f, 0, -.60f), new Vector3(l * .60f, 0, -.28f), new Vector3(l * .60f, 0, .28f) })
                m(Palo, Vara(p, Acero, q, q + new Vector3(0, .60f, 0), .05f));
            Vara(p, Acero, new Vector3(-l * .02f, 0, .02f), new Vector3(-l * .02f, .60f, .02f), .05f);
            foreach (float r in new[] { .385f, 1.015f })
                m(Tabla, Grupo(p, "Baranda", Vector3.zero, g =>
                {
                    for (int i = 0; i < n; i++)
                    {
                        var (q, a) = En(r, .66f, i);
                        Bloque(g, Verde, q, new Vector3(.05f, .13f, r * Mathf.PI / 2 / n * 1.03f), a);
                    }
                }));
            m(Lona, Grupo(p, "Banda", Vector3.zero, g =>
            {
                for (int i = 0; i < n; i++)
                {
                    var (q, a) = En(.7f, .685f + i % 2 * .0006f, i);
                    Bloque(g, Goma, q, new Vector3(.58f, .03f, .98f * Mathf.PI / 2 / n * 1.03f), a);
                }
                for (int i = 0; i < 4; i++)
                {
                    var (q, a) = En(.7f, .64f, i * 8 / 3);
                    Pieza(g, "Rodillo", Tubo, Acero, q, a * Acostado, new Vector3(.07f, .28f, .07f));
                }
            }));
        }, 1, v =>
        {
            for (int i = 0; i < 3; i++) Flecha(v, i);
            Foco(v, new Vector3(l * .60f, .66f, .345f), .03f);
        });
    }

    private static GameObject Flecha(Transform v, int i) =>
        Grupo(v, "Marca" + i, new Vector3(0, .703f, 0), g =>
        {
            for (int k = -1; k < 2; k += 2)
                Bloque(g, Ambar, new Vector3(k * .055f, 0, -.02f), new Vector3(.030f, .002f, .15f), Quaternion.Euler(0, -k * 42, 0));
        });

    internal static GameObject Punta(Transform broca) =>
        Grupo(broca, "Punta", Vector3.zero, g =>
        {
            var d = Liso(new Color(.36f, .78f, 1f), .96f, .25f);
            float y = -.62f;
            for (int i = 0; i < 3; i++)
                Disco(g, d, new Vector3(0, y - i * .07f, 0), .17f - i * .045f, .075f);
        });

    internal static void Modelos_()
    {
        Cargar("Ingenieria", "Ingenieria.bin", "Extra.bin", "Obras.bin", "Minerales.bin", "Camaras.bin", "Soplete.bin");
        var m = Mat("moon_rock_03");
        if (m != null)
            m.SetColor("_BaseColor", new Color(.60f, .58f, .54f));
    }

    private static void Hacer()
    {
        Modelos_();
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
            m(Bombillo, Poner(p, "camara1_base", new Vector3(0, 2.46f, .04f), null, 1.1f));
            m(Circuito, CabezaDe(p, Tipo.Camara, 1.1f));
        }, 1, v => Ojo(v, Tipo.Camara, new Vector3(.06f, .055f, .27f), .022f));
        Uno(Tipo.CamaraPared, new Vector3(.26f, .44f, .58f), (p, m) =>
        {
            m(Bombillo, Poner(p, "camara1_base"));
            m(Circuito, CabezaDe(p, Tipo.CamaraPared, 1));
        }, 1, v => Ojo(v, Tipo.CamaraPared, new Vector3(.055f, .05f, .245f), .020f));
        Uno(Tipo.CamaraMini, new Vector3(.18f, .44f, .36f), (p, m) =>
        {
            m(Cinta, Poner(p, "camara2_base", default, null, .8f));
            m(Circuito, CabezaDe(p, Tipo.CamaraMini, .8f));
        }, 1, v => Ojo(v, Tipo.CamaraMini, new Vector3(.035f, .02f, .16f), .014f));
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
                g.gameObject.layer = LayerMask.NameToLayer("BasicCollider");
            }
            Foco(v, new Vector3(.25f, 2.60f, .21f));
        });
        Uno(Tipo.Cinta, new Vector3(.7f, .8f, 2f), (p, m) =>
        {
            Patas(p, m, .28f, .72f, .60f, Acero, .05f);
            for (int k = -1; k < 2; k += 2)
                m(Tabla, Bloque(p, Verde, new Vector3(k * .315f, .66f, 0), new Vector3(.05f, .13f, 2f)));
            m(Lona, Grupo(p, "Banda", Vector3.zero, g =>
            {
                Bloque(g, Goma, new Vector3(0, .685f, 0), new Vector3(.58f, .03f, 2f));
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
        Uno(Tipo.Almacen, new Vector3(1.2f, 2.02f, .75f), (p, m) =>
        {
            Patas(p, m, .52f, .28f, .12f);
            m(Tabla, Bloque(p, Madera, new Vector3(0, .13f, 0), new Vector3(1.16f, .04f, .70f)));
            m(Tabla, Grupo(p, "Cofres", Vector3.zero, g =>
            {
                for (int k = 0; k < 2; k++)
                    Poner(g, "metal_tool_chest", new Vector3(0, .15f + k * .93f, 0), null, 1.55f);
            }));
        });
        Rack(Tipo.Estante, 1, .75f, false);
        Rack(Tipo.Repisa, 2, 1, false);
        Rack(Tipo.Bodega, 3, 1.25f, true);
        // las máquinas van montadas sobre su pedazo de cinta: el material entra por atrás, se trabaja en la mitad y sale por el frente
        Uno(Tipo.Trituradora, new Vector3(1.16f, 1.75f, 1.2f), (p, m) =>
        {
            Patas(p, m, .28f, .50f, .60f, Acero, .05f);
            m(Palo, Bancada(p, -.6f, .6f));
            m(Circuito, Grupo(p, "Cuerpo", Vector3.zero, g =>
            {
                for (int k = -1; k < 2; k += 2)
                {
                    Bloque(g, Ambar, new Vector3(k * .47f, .65f, 0), new Vector3(.18f, 1.30f, .72f));
                    Bloque(g, Oscuro, new Vector3(k * .47f, .06f, 0), new Vector3(.24f, .12f, .80f));
                    Bloque(g, Ambar, new Vector3(0, 1.22f, k * .345f), new Vector3(.76f, .16f, .04f));
                    Disco(g, Acero, new Vector3(k * .565f, 1.06f, .15f), .15f, .02f, Acostado);
                    Disco(g, Acero, new Vector3(k * .565f, 1.06f, -.15f), .15f, .02f, Acostado);
                    Tiras(g, .72f, 1.14f, .84f, k * .345f);
                }
                Pieza(g, "MotorT", Tubo, Oscuro, new Vector3(.47f, 1.42f, 0), Quaternion.Euler(90, 0, 0), new Vector3(.24f, .26f, .24f));
            }));
            for (int k = 0; k < 2; k++)
                m(Tabla, Bloque(p, Acero, new Vector3(0, 1.50f, k == 0 ? .40f : -.40f), new Vector3(.80f, .44f, .03f), Quaternion.Euler(k == 0 ? 24 : -24, 0, 0)));
            for (int k = 0; k < 2; k++)
                m(Cinta, Bloque(p, Acero, new Vector3(k == 0 ? .34f : -.44f, 1.50f, 0), new Vector3(.03f, .44f, .74f), Quaternion.Euler(0, 0, k == 0 ? 0 : 14)));
        }, 1, v =>
        {
            for (int k = 0; k < 2; k++)
                Grupo(v, "Rodillo" + k, new Vector3(0, 1.06f, k == 0 ? .15f : -.15f), g =>
                {
                    Pieza(g, "Eje", Tubo, Oscuro, Vector3.zero, Acostado, new Vector3(.20f, .38f, .20f));
                    for (int i = 0; i < 24; i++)
                    {
                        var q = Quaternion.Euler(i * 45 + i / 8 * 20, 0, 0);
                        Bloque(g, Acero, q * new Vector3(0, .115f, 0) + new Vector3(-.25f + i / 8 * .25f, 0, 0), new Vector3(.08f, .055f, .05f), q);
                    }
                });
            Flechas(v, -.50f, .50f);
            Foco(v, new Vector3(-.47f, 1.18f, .37f), .05f);
        });
        Uno(Tipo.Sierra, new Vector3(1.16f, 1.5f, 1.5f), (p, m) =>
        {
            Patas(p, m, .28f, .64f, .60f, Acero, .05f);
            for (int k = -1; k < 2; k += 2)
                m(Tabla, Grupo(p, "Mesa", Vector3.zero, g =>
                {
                    Bloque(g, Madera, new Vector3(k * .455f, .70f, 0), new Vector3(.22f, .05f, 1.30f));
                    for (int i = -1; i < 2; i += 2)
                        Vara(g, Madera, new Vector3(k * .50f, 0, i * .55f), new Vector3(k * .50f, .68f, i * .55f), .06f);
                    if (k < 0)
                        Bancada(g, -.75f, .75f);
                }));
            m(Circuito, Grupo(p, "MotorS", new Vector3(.20f, .44f, 0), g =>
            {
                Pieza(g, "Motor", Tubo, Verde, Vector3.zero, Acostado, new Vector3(.28f, .16f, .28f));
                for (int i = 0; i < 4; i++)
                    Pieza(g, "Aro", Tubo, Oscuro, new Vector3(-.11f + i * .075f, 0, 0), Acostado, new Vector3(.30f, .010f, .30f));
            }));
            m(Cinta, Grupo(p, "Guarda", Vector3.zero, g =>
            {
                foreach (float z in new[] { -.40f, .40f })
                {
                    for (int k = -1; k < 2; k += 2)
                        Vara(g, Acero, new Vector3(k * .42f, .70f, z), new Vector3(k * .42f, 1.30f, z), .045f);
                    Vara(g, Acero, new Vector3(-.42f, 1.30f, z), new Vector3(.42f, 1.30f, z), .045f);
                }
                Bloque(g, Ambar, new Vector3(0, 1.32f, 0), new Vector3(.12f, .06f, .86f));
                for (int k = -1; k < 2; k += 2)
                    Bloque(g, Ambar, new Vector3(k * .055f, 1.22f, 0), new Vector3(.012f, .20f, .74f));
            }));
        }, 1, v =>
        {
            Grupo(v, "Disco", new Vector3(0, .86f, 0), g =>
            {
                Pieza(g, "Hoja", Tubo, Acero, Vector3.zero, Acostado, new Vector3(.62f, .006f, .62f));
                for (int i = 0; i < 16; i++)
                {
                    var q = Quaternion.Euler(i * 22.5f, 0, 0);
                    Bloque(g, Acero, q * new Vector3(0, .315f, 0), new Vector3(.012f, .045f, .045f), q * Quaternion.Euler(35, 0, 0));
                }
            });
            Flechas(v, -.60f, .60f);
            Foco(v, new Vector3(.42f, 1.30f, .43f), .05f);
        });
        Uno(Tipo.Horno, new Vector3(1.12f, 1.55f, 1.3f), (p, m) =>
        {
            for (int k = -1; k < 2; k += 2)
                m(Piedra, Grupo(p, "Muro", Vector3.zero, g =>
                {
                    for (int i = 0; i < 4; i++)
                        for (int j = 0; j < 3; j++)
                            Bloque(g, Cemento, new Vector3(k * (.455f + (i + j) % 2 * .006f), .155f + i * .31f, (j - 1) * .33f + (i % 2) * .02f - .01f), new Vector3(.20f, .30f, .322f));
                }));
            m(BatCarro, Grupo(p, "Horno", Vector3.zero, g =>
            {
                Bancada(g, -.65f, .65f);
                for (int i = -1; i < 2; i += 2)
                {
                    for (int k = -1; k < 2; k += 2)
                        Vara(g, Acero, new Vector3(k * .28f, 0, i * .58f), new Vector3(k * .28f, .60f, i * .58f), .05f);
                    Bloque(g, Cemento, new Vector3(0, 1.17f, i * .44f), new Vector3(.72f, .14f, .12f));
                    Bloque(g, Hierro, new Vector3(0, 1.09f, i * .505f), new Vector3(.76f, .03f, .03f));
                    for (int k = -1; k < 2; k += 2)
                        Bloque(g, Hierro, new Vector3(k * .365f, .90f, i * .505f), new Vector3(.03f, .40f, .03f));
                }
                Bloque(g, Hierro, new Vector3(0, 1.28f, 0), new Vector3(1.16f, .06f, 1.04f));
                Disco(g, Hierro, new Vector3(0, 1.33f, -.18f), .34f, .06f);
                Vara(g, Hierro, new Vector3(0, 1.30f, -.18f), new Vector3(0, 2.05f, -.18f), .22f);
                Disco(g, Hierro, new Vector3(0, 2.13f, -.18f), .34f, .04f);
                Vara(g, Hierro, new Vector3(0, 2.03f, -.18f), new Vector3(0, 2.13f, -.18f), .05f);
            }));
            m(Circuito, Grupo(p, "Caja", new Vector3(.60f, .95f, 0), g =>
            {
                Bloque(g, Oscuro, Vector3.zero, new Vector3(.10f, .34f, .26f));
                Bloque(g, Ambar, new Vector3(.052f, .10f, 0), new Vector3(.004f, .05f, .20f));
            }));
            for (int k = 0; k < 2; k++)
                m(Cable, Vara(p, Cobre, new Vector3(.60f, 1.12f, -.06f + k * .12f), new Vector3(.50f, 1.27f, -.06f + k * .12f), .022f));
        }, 1, v =>
        {
            Pieza(v, "Luz", Cubo, Brillo(new Color(.10f, .10f, .10f)), new Vector3(0, 1.075f, 0), Quaternion.identity, new Vector3(.70f, .02f, .80f));
            Flechas(v, -.56f, .56f);
            Foco(v, new Vector3(.655f, .86f, 0), .05f);
        });
        Uno(Tipo.Ensambladora, new Vector3(1.52f, 1.75f, 1.4f), (p, m) =>
        {
            Patas(p, m, .28f, .60f, .60f, Acero, .05f);
            m(Tabla, Bancada(p, -.7f, .7f));
            m(BatCarro, Grupo(p, "Taladro", new Vector3(-.56f, 0, 0), g =>
            {
                Bloque(g, Gris, new Vector3(0, .35f, 0), new Vector3(.40f, .70f, .74f));
                Bloque(g, Acero, new Vector3(0, .715f, 0), new Vector3(.44f, .03f, .78f));
                Poner(g, "old_drill_press", new Vector3(0, .73f, 0), Quaternion.Euler(0, 90, 0), .95f);
            }));
            m(Circuito, Grupo(p, "Torre", new Vector3(.56f, 0, 0), g =>
            {
                Bloque(g, Gris, new Vector3(0, .35f, 0), new Vector3(.40f, .70f, .74f));
                Bloque(g, Acero, new Vector3(0, .715f, 0), new Vector3(.44f, .03f, .78f));
                Bloque(g, Ambar, new Vector3(.04f, 1.04f, 0), new Vector3(.22f, .64f, .22f));
                Bloque(g, Oscuro, new Vector3(.04f, 1.12f, .112f), new Vector3(.16f, .14f, .006f));
            }));
            m(Circuito, Grupo(p, "Bandeja", new Vector3(.52f, .735f, .26f), g =>
            {
                Bloque(g, Oscuro, Vector3.zero, new Vector3(.28f, .02f, .20f));
                for (int i = 0; i < 3; i++)
                    Disco(g, i == 1 ? Cobre : Acero, new Vector3(-.08f + i * .08f, .02f, .02f), .05f, .03f);
            }));
        }, 1, v =>
        {
            Grupo(v, "Brazo", new Vector3(.60f, 1.40f, 0), g =>
            {
                Disco(g, Oscuro, Vector3.zero, .16f, .10f);
                Vara(g, Ambar, new Vector3(0, .02f, 0), new Vector3(0, .02f, .52f), .06f);
                Vara(g, Acero, new Vector3(0, .02f, .52f), new Vector3(0, -.36f, .52f), .04f);
                for (int k = -1; k < 2; k += 2)
                    Bloque(g, Oscuro, new Vector3(k * .04f, -.40f, .52f), new Vector3(.015f, .10f, .03f));
            });
            Flechas(v, -.56f, .56f);
            Foco(v, new Vector3(.60f, 1.24f, .115f), .05f);
        });
        Uno(Tipo.Bobina, new Vector3(.9f, 2.4f, .9f), (p, m) =>
        {
            m(Piedra, Disco(p, Cemento, new Vector3(0, .10f, 0), .95f, .22f));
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
                m(Palo, Vara(p, Acero, new Vector3(x * .43f, 1.20f, z * .43f), new Vector3(i is 0 or 3 ? -x * .43f : x * .43f, 1.20f, i is 0 or 3 ? z * .43f : -z * .43f), .045f));
            }
            m(BatCarro, Grupo(p, "MotorM", new Vector3(0, 1.75f, 0), g =>
            {
                Disco(g, Ambar, Vector3.zero, .44f, .46f);
                Disco(g, Oscuro, new Vector3(0, .27f, 0), .34f, .10f);
            }));
            m(Circuito, Grupo(p, "Caja", new Vector3(0, 1.44f, .40f), g =>
            {
                Bloque(g, Oscuro, Vector3.zero, new Vector3(.26f, .30f, .10f));
            }));
            m(Tabla, Grupo(p, "Salida", Vector3.zero, g =>
            {
                Bancada(g, .22f, .80f);
                for (int k = -1; k < 2; k += 2)
                    Vara(g, Acero, new Vector3(k * .28f, 0, .70f), new Vector3(k * .28f, .60f, .70f), .05f);
                Bloque(g, Acero, new Vector3(0, .84f, .20f), new Vector3(.50f, .03f, .34f), Quaternion.Euler(30, 0, 0));
            }));
        }, 1, v =>
        {
            Grupo(v, "Broca", new Vector3(0, .75f, 0), g =>
            {
                Vara(g, Acero, new Vector3(0, -.75f, 0), new Vector3(0, .78f, 0), .09f);
                for (int i = 0; i < 16; i++)
                    Bloque(g, Oscuro, new Vector3(0, -.72f + i * .075f, 0), new Vector3(.36f - (i < 4 ? (4 - i) * .06f : 0), .018f, .10f), Quaternion.Euler(0, i * 38, 12));
            });
            Flechas(v, .62f);
            Foco(v, new Vector3(.08f, 1.52f, .46f), .05f);
        });
        Palos(Tipo.Poste, true, false);
        Palos(Tipo.PosteDoble, true, true);
        Palos(Tipo.PosteBajo, false, false);
        Palos(Tipo.PosteBajoDoble, false, true);
        void Lampara(Tipo t, string cual, float alto, float foco) => Uno(t, new Vector3(.32f, alto, .32f), (p, m) =>
        {
            m(Piedra, Disco(p, Cemento, new Vector3(0, .015f, 0), .46f, .09f));
            m(Palo, Poner(p, cual));
            m(Palo, Disco(p, Oscuro, new Vector3(0, t == Tipo.Farol ? .665f : .78f, 0), .17f, .02f));
            m(Bombillo, Pieza(p, "Bombilla", Esfera, Brillo(new Color(.10f, .10f, .10f)), new Vector3(0, foco, 0), Quaternion.identity, new Vector3(.07f, .10f, .07f)));
            if (Puntas(t) is { } u)
                m(Cinta, Grupo(p, "Gancho", Vector3.zero, h =>
                {
                    foreach (var x in u)
                    {
                        Vara(h, Oscuro, new Vector3(0, x.y - .14f, 0), new Vector3(0, x.y - .14f, x.z - .02f), .022f);
                        Aislador(h, x, .7f);
                    }
                }));
        });
        Lampara(Tipo.Farol, "street_lamp_01", 3.17f, 2.72f);
        Lampara(Tipo.FarolBajo, "farol_bajo", 1.6f, 1.17f);
        Curva(Tipo.CurvaD);
        Curva(Tipo.CurvaI);
        Uno(Tipo.Clasificador, new Vector3(1.3f, 1.25f, 1.3f), (p, m) =>
        {
            for (int i = 0; i < 4; i++)
            {
                float x = (i & 1) == 0 ? .345f : -.345f, z = (i & 2) == 0 ? .345f : -.345f;
                m(Palo, Vara(p, Acero, new Vector3(x, 0, z), new Vector3(x, 1.12f, z), .05f));
            }
            for (int k = -1; k < 2; k += 2)
                m(Tabla, Grupo(p, "Baranda", Vector3.zero, g =>
                {
                    for (int i = -1; i < 2; i += 2)
                    {
                        Bloque(g, Verde, new Vector3(k * .315f, .66f, i * .52f), new Vector3(.05f, .13f, .36f));
                        Bloque(g, Verde, new Vector3(i * .52f, .66f, k * .315f), new Vector3(.36f, .13f, .05f));
                    }
                }));
            m(Lona, Grupo(p, "Banda", Vector3.zero, g =>
            {
                Bloque(g, Goma, new Vector3(0, .685f, 0), new Vector3(.58f, .03f, 1.4f));
                Bloque(g, Goma, new Vector3(0, .6845f, 0), new Vector3(1.4f, .03f, .58f));
                for (int i = -1; i < 2; i += 2)
                {
                    Pieza(g, "Rodillo", Tubo, Acero, new Vector3(0, .64f, i * .64f), Acostado, new Vector3(.07f, .28f, .07f));
                    Pieza(g, "Rodillo", Tubo, Acero, new Vector3(i * .64f, .64f, 0), Quaternion.Euler(90, 0, 0), new Vector3(.07f, .28f, .07f));
                }
            }));
            m(Circuito, Grupo(p, "Cabezal", new Vector3(0, 1.16f, 0), g =>
            {
                Bloque(g, Verde, Vector3.zero, new Vector3(.78f, .13f, .78f));
                Bloque(g, Oscuro, new Vector3(0, -.09f, 0), new Vector3(.30f, .07f, .30f));
                Bloque(g, Acero, new Vector3(0, .075f, 0), new Vector3(.62f, .02f, .62f));
            }));
        }, 1, v =>
        {
            for (int i = 0; i < 4; i++)
            {
                var g = Flecha(v, i).transform;
                g.localPosition = i == 0 ? new Vector3(0, .703f, -.50f)
                : i == 1 ? new Vector3(0, .703f, .52f)
                : new Vector3(i == 2 ? .52f : -.52f, .703f, 0);
                g.localRotation = Quaternion.Euler(0, i < 2 ? 0 : i == 2 ? 90 : -90, 0);
            }
            Foco(v, new Vector3(0, 1.16f, -.40f), .05f);
        });
        // ---- lo que se maneja con la mano: palanca, botón y compuerta. «Color» lo pinta Puesta según la letra
        void Pedestal(Transform g, float alto)
        {
            Bloque(g, Oscuro, new Vector3(0, .03f, 0), new Vector3(.40f, .06f, .32f));
            Bloque(g, Gris, new Vector3(0, alto / 2, 0), new Vector3(.26f, alto, .20f));
            for (int k = -1; k < 2; k += 2)
            {
                Bloque(g, Acero, new Vector3(k * .134f, alto / 2 + .02f, 0), new Vector3(.012f, alto - .10f, .13f));
                for (int i = -1; i < 2; i += 2)
                    Disco(g, Acero, new Vector3(k * .165f, .064f, i * .12f), .032f, .014f);
            }
        }
        Uno(Tipo.Palanca, new Vector3(.42f, 1.45f, .36f), (p, m) =>
        {
            m(Tabla, Grupo(p, "Pie", Vector3.zero, g => Pedestal(g, .80f)));
            for (int k = 0; k < 2; k++)
                m(Palo, Grupo(p, "Arco" + k, new Vector3(k == 0 ? .052f : -.052f, .84f, 0), g =>
                {
                    Disco(g, Acero, Vector3.zero, .30f, .022f, Acostado);
                    Disco(g, Oscuro, new Vector3(k == 0 ? .014f : -.014f, 0, 0), .09f, .02f, Acostado);
                }));
            m(Tabla, Grupo(p, "Tapa", new Vector3(0, .80f, 0), g => Bloque(g, Oscuro, Vector3.zero, new Vector3(.32f, .05f, .28f))));
        }, 1, v =>
        {
            Grupo(v, "Palanca", new Vector3(0, .84f, 0), g =>
            {
                Vara(g, Acero, Vector3.zero, new Vector3(0, .44f, 0), .036f);
                Vara(g, Goma, new Vector3(0, .34f, 0), new Vector3(0, .47f, 0), .052f);
                Pieza(g, "Color", Esfera, Pintura(1), new Vector3(0, .51f, 0), Quaternion.identity, Vector3.one * .105f);
            });
            Bloque(v, Pintura(1), new Vector3(0, .56f, .102f), new Vector3(.20f, .15f, .006f), null, "Color");
            Disco(v, Oscuro, new Vector3(0, .70f, .102f), .085f, .018f, Quaternion.Euler(90, 0, 0));
            Pieza(v, "Luz", Esfera, Brillo(new Color(.10f, .10f, .10f)), new Vector3(0, .70f, .108f), Quaternion.identity, new Vector3(.062f, .062f, .036f));
        });
        Uno(Tipo.Boton, new Vector3(.42f, 1.05f, .36f), (p, m) =>
        {
            m(Tabla, Grupo(p, "Pie", Vector3.zero, g => Pedestal(g, .84f)));
            m(Circuito, Grupo(p, "Cabeza", new Vector3(0, .90f, 0), g =>
            {
                Bloque(g, Oscuro, Vector3.zero, new Vector3(.34f, .14f, .30f));
                Disco(g, Acero, new Vector3(0, .076f, 0), .22f, .02f);
                Disco(g, Oscuro, new Vector3(0, .092f, 0), .10f, .03f);
            }));
        }, 1, v =>
        {
            Grupo(v, "Hongo", new Vector3(0, 1.01f, 0), g =>
            {
                Disco(g, Pintura(1), new Vector3(0, -.012f, 0), .13f, .024f, null, "Color");
                Pieza(g, "Color", Esfera, Pintura(1), new Vector3(0, .002f, 0), Quaternion.identity, new Vector3(.18f, .07f, .18f));
            });
            Bloque(v, Pintura(1), new Vector3(0, .56f, .102f), new Vector3(.20f, .15f, .006f), null, "Color");
            for (int i = 0; i < 5; i++)
                Pieza(v, "Nivel" + i, Esfera, Brillo(new Color(.10f, .10f, .10f)), new Vector3(-.112f + i * .056f, .90f, .152f), Quaternion.identity, new Vector3(.036f, .036f, .018f));
        });
        Uno(Tipo.Compuerta, new Vector3(1.0f, 1.9f, 1.4f), (p, m) =>
        {
            Patas(p, m, .28f, .50f, .60f, Acero, .05f);
            m(Lona, Grupo(p, "Banda", Vector3.zero, g =>
            {
                Bloque(g, Goma, new Vector3(0, .685f, 0), new Vector3(.58f, .03f, 1.4f));
                for (int i = -1; i < 2; i++)
                    Pieza(g, "Rodillo", Tubo, Acero, new Vector3(0, .64f, i * .60f), Acostado, new Vector3(.07f, .28f, .07f));
            }));
            for (int k = -1; k < 2; k += 2)
                m(Tabla, Grupo(p, "Lado", Vector3.zero, g =>
                {
                    Bloque(g, Verde, new Vector3(k * .315f, .66f, 0), new Vector3(.05f, .13f, 1.4f));
                    Bloque(g, Gris, new Vector3(k * .41f, .92f, 0), new Vector3(.10f, 1.84f, .17f));
                    Bloque(g, Oscuro, new Vector3(k * .41f, .04f, 0), new Vector3(.18f, .08f, .30f));
                    Bloque(g, Acero, new Vector3(k * .352f, 1.28f, 0), new Vector3(.018f, 1.08f, .07f));
                }));
            m(Circuito, Grupo(p, "Dintel", new Vector3(0, 1.88f, 0), g =>
            {
                Bloque(g, Oscuro, Vector3.zero, new Vector3(.98f, .11f, .20f));
                Pieza(g, "Motor", Tubo, Verde, new Vector3(.30f, .13f, 0), Acostado, new Vector3(.15f, .11f, .15f));
                for (int i = -1; i < 2; i += 2)
                    Bloque(g, Oscuro, new Vector3(0, -.56f, i * .062f), new Vector3(.74f, .05f, .03f));
            }));
        }, 1, v =>
        {
            Grupo(v, "Lamina", new Vector3(0, .705f, 0), g =>
            {
                Bloque(g, Acero, new Vector3(0, .27f, 0), new Vector3(.56f, .54f, .026f));
                Bloque(g, Oscuro, new Vector3(0, .02f, 0), new Vector3(.56f, .04f, .040f));
                for (int i = 0; i < 2; i++)
                    Bloque(g, Pintura(1), new Vector3(0, .17f + i * .20f, 0), new Vector3(.56f, .10f, .034f), null, "Color");
                for (int k = -1; k < 2; k += 2)
                    Vara(g, Acero, new Vector3(k * .20f, .52f, 0), new Vector3(k * .20f, .62f, 0), .016f);
            });
            for (int i = -1; i < 2; i += 2)
                Pieza(v, i < 0 ? "Luz" : "Luz2", Esfera, Brillo(new Color(.10f, .10f, .10f)), new Vector3(0, 1.88f, i * .10f), Quaternion.identity, new Vector3(.085f, .085f, .05f));
            for (int i = 0; i < 3; i++)
            {
                var fl = Flecha(v, i);
            }
            Foco(v, new Vector3(.345f, .66f, .60f), .03f);
        });
        foreach (var t in _libro)
            if (_cola.TryGetValue(t, out var f))
                f();
        foreach (var x in _cola)
            if (Array.IndexOf(_libro, x.Key) < 0)
                x.Value();
        _cola.Clear();
        if (!Minerales.Minas.Doble)
            Minerales.Obra.Hacer();
    }
}
