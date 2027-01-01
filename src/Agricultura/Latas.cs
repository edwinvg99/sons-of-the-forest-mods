// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// La sopa que se guarda: una olla lista se pasa a latas, una por porción, y se come en cualquier parte. Las sopas usan la lata de conserva del juego y las bebidas su lata de gaseosa:
// las piezas y su metal se toman del propio juego mientras corre; lo único nuestro son las etiquetas y los iconos (Herramientas: cultivos/latas.py).
using System;
using System.Collections.Generic;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using RedLoader;
using Sons.Gameplay.Cooking;
using Sons.Inventory;
using Sons.Items.Core;
using TheForest.Utils;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;
using static Comun.Idioma;
using Come = Sons.Items.Core.ItemData.ConsumeAnimationType;
namespace Agricultura;

internal sealed class Lata
{
    internal string Clave, Es, En, Zh, Receta;
    internal bool Bebida, Fideos;
    internal int Id;
    internal CookingRecipe R;
    internal Objeto O;
    internal Material Mat, Caldo, Trozos;
}
internal static class Latas
{
    internal const int Primera = 21718, Tope = 10, Olla = 517;
    private const int Conserva = 434, Gaseosa = 439, Vaso = 421, Racion = 438;
    internal const float Porcion = 500f;
    internal const int PorLata = 2;     // una olla llena son cuatro porciones y da dos latas: llevársela cuesta la mitad
    private static Lata A(string clave, string es, string en, string zh, bool bebida = false) =>
        new() { Clave = clave, Es = es, En = en, Zh = zh, Bebida = bebida, Receta = "Agro_" + clave };
    private static Lata J(string clave, string receta, string es, string en, string zh, bool bebida = false, bool fideos = false) =>
        new() { Clave = clave, Es = es, En = en, Zh = zh, Bebida = bebida, Fideos = fideos, Receta = receta };
    // El número de cada lata sale de su puesto y se guarda con la partida: las nuevas van siempre al final.
    internal static readonly Lata[] Todas = {
        A("Aguapanela", "Aguapanela en lata", "Canned aguapanela", "罐装蔗糖水", true), A("PapasCocidas", "Lata de papas cocidas", "Canned potatoes", "罐装水煮土豆"), A("MazorcaCocida", "Lata de mazorca", "Canned corn", "罐装玉米"), A("FrijolesSencillos", "Lata de fríjoles", "Canned beans", "罐装豆子"),
        A("SopaDeTomate", "Lata de sopa de tomate", "Canned tomato soup", "罐装番茄汤"), A("CremaDeZanahoria", "Lata de crema de zanahoria", "Canned carrot cream soup", "罐装胡萝卜浓汤"), A("SopaDeCebolla", "Lata de sopa de cebolla", "Canned onion soup", "罐装洋葱汤"), A("CremaDeAhuyama", "Lata de crema de ahuyama", "Canned pumpkin cream soup", "罐装南瓜浓汤"),
        A("GuarapoCaliente", "Guarapo en lata", "Canned cane juice", "罐装甘蔗汁", true), A("CaldoDeAji", "Lata de caldo de ají", "Canned chili broth", "罐装辣椒汤"), A("SopaDeVerduras", "Lata de sopa de verduras", "Canned vegetable soup", "罐装蔬菜汤"), A("Mazamorra", "Lata de mazamorra", "Canned corn porridge", "罐装玉米粥"),
        A("Sancocho", "Lata de sancocho", "Canned sancocho", "罐装桑科乔炖汤"), A("Frijoles", "Lata de fríjoles con cebolla", "Canned bean stew", "罐装洋葱炖豆"), A("FrijolesConCarne", "Lata de fríjoles con carne", "Canned beans with meat", "罐装肉炖豆"), A("CaldoPicante", "Lata de caldo picante", "Canned spicy broth", "罐装香辣汤"),
        J("Carne", "BoiledMeatRecipe", "Lata de carne cocida", "Canned boiled meat", "罐装水煮肉"), J("Canibal", "CannibalStew", "Lata de estofado caníbal", "Canned cannibal stew", "罐装食人族炖肉"), J("Fideos", "ChickenNoodleSoup", "Lata de sopa de fideos", "Canned noodle soup", "罐装面条汤", fideos: true), J("Ramen", "CookedRamenNoodles", "Lata de ramen", "Canned ramen", "罐装拉面", fideos: true),
        J("Ponche", "EggNog", "Ponche de huevo en lata", "Canned egg nog", "罐装蛋奶酒", true), J("Energia", "EnergyBrew", "Bebida energética en lata", "Canned energy brew", "罐装能量饮", true), J("Pescado", "FishSoup", "Lata de sopa de pescado", "Canned fish soup", "罐装鱼汤"), J("Mermelada", "JamRecipe", "Lata de mermelada", "Canned jam", "罐装果酱"),
        J("DeTodo", "KitchenSinkRecipe", "Lata de sopa de todo", "Canned kitchen sink soup", "罐装大杂烩"), J("Hongos", "MushroomSoupRecipe", "Lata de sopa de hongos", "Canned mushroom soup", "罐装蘑菇汤"), J("Fuerza", "StrengthBooster", "Lata de caldo de fuerza", "Canned strength stew", "罐装力量炖汤"), J("Tala", "TreeChopBooster", "Lata de caldo del leñador", "Canned lumberjack stew", "罐装伐木工炖汤") };
    internal static bool Es(int id) => id >= Primera && id < Primera + Todas.Length;
    internal static Lata De(int id) => Es(id) ? Todas[id - Primera] : null;

    private static Lata De(StatRecipe r)
    {
        if (r == null)
            return null;
        int h = r._hashId;
        foreach (var l in Todas)
            if (l.R != null && l.R._hashId == h)
                return l;
        return null;
    }

    // ---------- en cada partida, antes de cargarla y después de las recetas ----------
    private static bool _parche;

    internal static void EnElMundo()
    {
        try
        {
            Piezas();
            var db = LocalPlayer.Vitals._cookingRecipeDatabase;
            int hay = 0;
            string sin = "";
            for (int i = 0; i < Todas.Length; i++)
            {
                var l = Todas[i];
                l.Id = Primera + i;
                l.R = null;
                for (int k = 0; k < db._recipes.Count && l.R == null; k++)
                    if (db._recipes[k] != null && db._recipes[k].name == l.Receta)
                        l.R = db._recipes[k];
                if (l.R == null)
                {
                    sin += " " + l.Receta;
                    continue;
                }
                l.O ??= new Objeto { Id = l.Id, Base = l.Bebida ? Gaseosa : Vaso, Lata = l, Clave = "lata_" + l.Clave.ToLowerInvariant(), Tope = Tope, Ancho = .12f, Fondo = .12f, Anima = l.Bebida ? Come.Soda : Come.Ramen, Es = l.Es, En = Chino ? l.Zh : l.En, EsP = Varias(l.Es), EnP = Chino ? l.Zh : l.En, DeEs = "Comida de olla para llevar. Una lata llena lo mismo que un plato recién servido y no se daña.", DeEn = "Pot food to take with you. One can fills you like a fresh serving, and it never spoils." };
                var f = new StatEffect[l.R._statEffects.Count];
                for (int k = 0; k < f.Length; k++)
                    f[k] = l.R._statEffects[k];
                l.O.Efectos = f;
                if (l.O.Datos != null)
                    l.O.Datos._usedStatEffect = f;
                Objetos.Meter(l.O, ref sin);
                hay++;
            }
            if (!_parche)
            {
                _parche = true;
                var h = new HarmonyLib.Harmony("agricultura.latas");
                HarmonyLib.HarmonyMethod M(string n) => new(typeof(Latas), n);
                var nodo = typeof(global::InteractableWaterNode);
                h.Patch(HarmonyLib.AccessTools.Method(typeof(CookingPot), "SetFocused"), postfix: M(nameof(AlMirar)));
                h.Patch(HarmonyLib.AccessTools.Method(nodo, "HasValidContainerEquipped"), prefix: M(nameof(SinVasija)));
                h.Patch(HarmonyLib.AccessTools.Method(typeof(TheForest.Player.Actions.PlayerConsumeItemAction), "ApplyStats"), prefix: M(nameof(AlComer)));
            }
            RLog.Msg($"[Agro] latas: {hay} de {Todas.Length}{(sin == "" ? "" : "; falta:" + sin)}");
        }
        catch (Exception ex) { RLog.Error("[Agro] latas: " + ex); }
    }

    private static string Varias(string s) => s.StartsWith("Lata ") ? "Latas " + s[5..] : s;

    internal static void Olvidar()
    {
        _foco = null;
        _lata = null;
        _pot = null;
        _mano = null;
        LataVista.Ver(false);
    }

    // ---------- cómo se ve ----------
    private static GameObject _molde;
    private static Mesh _mLata, _mCuchara;
    private static Material _metal, _acero, _papel;

    /// <summary>La lata de conserva del juego se pide una vez y se deja a mano: al comer hace falta aunque no se vea ninguna.</summary>
    private static void Piezas()
    {
        if (_molde != null)
            return;
        var de = ItemDatabaseManager.ItemById(Conserva)._heldPrefab.GetComponentInChildren<ItemRenderable>(true);
        _molde = new GameObject("AgroLataMolde") { hideFlags = HideFlags.HideAndDontSave };
        UnityEngine.Object.DontDestroyOnLoad(_molde);
        _molde.transform.position = new Vector3(0, -3000, 0);
        var c = UnityEngine.Object.Instantiate(de.gameObject, _molde.transform, false);
        c.SetActive(true);
        Action<Transform> a = t =>
        {
            try
            {
                foreach (var r in t.GetComponentsInChildren<MeshRenderer>(true))
                {
                    var m = r.GetComponent<MeshFilter>()?.sharedMesh;
                    if (_mLata == null && m != null)
                    {
                        _mLata = m;
                        _metal = r.sharedMaterial;
                    }
                    r.enabled = false;
                }
            }
            catch (Exception ex)
            {
                RLog.Warning("[Agro] pieza de la lata: " + ex.Message);
            }
        };
        c.GetComponent<Endnight.Rendering.AssetReferenceRenderable>().AddOnRenderableLoadedListener(a, true);
        var q = UnityEngine.Object.Instantiate(ItemDatabaseManager.ItemById(Racion)._heldPrefab.GetComponentInChildren<ItemRenderable>(true).gameObject, _molde.transform, false);
        q.SetActive(true);     // la cuchara de la ración militar
        Action<Transform> z = t =>
        {
            try
            {
                foreach (var r in t.GetComponentsInChildren<Renderer>(true))
                {
                    if (r.name.Contains("Spoon"))
                    {
                        _mCuchara = r.GetComponent<MeshFilter>()?.sharedMesh ?? r.TryCast<SkinnedMeshRenderer>()?.sharedMesh;
                        _acero = r.sharedMaterial;
                    }
                    r.enabled = false;
                }
            }
            catch (Exception ex)
            {
                RLog.Warning("[Agro] cuchara: " + ex.Message);
            }
        };
        q.GetComponent<Endnight.Rendering.AssetReferenceRenderable>().AddOnRenderableLoadedListener(z, true);
    }

    /// <summary>El metal del juego con nuestra etiqueta. Se arma la primera vez que se ve: así no ocupan memoria las que nadie ha hecho.</summary>
    private static Material Mat(Lata l, Material metal)
    {
        if (l.Mat != null)
            return l.Mat;
        var m = new Material(metal) { name = "Agro_lata_" + l.Clave, hideFlags = HideFlags.DontUnloadUnusedAsset };
        m.SetTexture("_BaseColorMap", Dibujo.Etiqueta("lata_" + l.Clave.ToLowerInvariant(), l.Bebida ? null : "lata_tapas"));
        m.SetColor("_BaseColor", Color.white);
        m.SetFloat("_MetallicRemapMax", Mathf.Min(.45f, m.GetFloat("_MetallicRemapMax")));
        if (l.Bebida && _metal != null)
        {
            m.SetTexture("_NormalMap", null);
            m.SetTexture("_MaskMap", null);
            m.DisableKeyword("_NORMALMAP");
            m.DisableKeyword("_MASKMAP");
            m.SetFloat("_Metallic", .35f);
            m.SetFloat("_Smoothness", .62f);
        }     // el relieve es de la lata de conservas; y el material de la gaseosa trae el destello de los objetos, que la quemaba de luz
        return l.Mat = m;
    }

    private static Material Caldo(Lata l)
    {
        if (l.Caldo != null)
            return l.Caldo;
        var c = l.R._completedColor;
        c.a = 1;
        return l.Caldo = Dibujo.Liso_("caldo_" + l.Clave, c, .78f);
    }

    internal static Vector3 CorreP = new(0, 0, 0);
    internal static float CorreE = .92f;

    /// <summary>Viste la pieza que cargó el juego. Devuelve el cuerpo de la lata, o null si no lo encontró.</summary>
    internal static MeshRenderer Vestir(Transform t, Lata l)
    {
        MeshRenderer cuerpo = null;
#if PRUEBA
        _raiz = t;
#endif
        if (l.Bebida)
        {
            foreach (var r in t.GetComponentsInChildren<MeshRenderer>(true))
                if (r.sharedMaterial is { } m
                && m != null
                && (m.name.StartsWith("EnergyDrink")
                || m.name.StartsWith("Agro_lata")
                || r.GetComponent<MeshFilter>()?.sharedMesh?.name.Contains("SodaCan") == true))
                {     // el juego saca la gaseosa en varios sabores (CanCherry...): se reconoce por la forma
                    if (l.Mat == null)
                        Mat(l, _metal != null ? _metal : m);
                    r.sharedMaterial = l.Mat;
                    cuerpo ??= r;
                }
            return cuerpo;
        }
        if (_mLata == null || _metal == null)
            return null;
        MeshRenderer vaso = null, fideos = null, tenedor = null;
        foreach (var r in t.GetComponentsInChildren<MeshRenderer>(true))
        {
            if (r.name == "RamenNoodlesCupMesh")
                vaso = r;
            else if (r.name == "RamenNoodlesMesh")
                fideos = r;
            else if (r.name == "ForkMesh")
                tenedor = r;
        }
        bool come = vaso != null && tenedor != null;     // comiendo: la mano del ramen, con la lata en vez del vaso y el caldo en vez de los fideos
        if (vaso == null)
            foreach (var r in t.GetComponentsInChildren<MeshRenderer>(true))
                if (r.name != "AgroLata" && r.GetComponent<MeshFilter>() != null)
                {
                    vaso = r;
                    break;
                }
        if (vaso == null)
            return null;
        var ya = vaso.transform.Find("AgroLata");
        if (ya == null)
        {
            var g = new GameObject("AgroLata");
            g.layer = vaso.gameObject.layer;
            ya = g.transform;
            ya.SetParent(vaso.transform, false);
            g.AddComponent<MeshFilter>().sharedMesh = _mLata;
            g.AddComponent<MeshRenderer>().shadowCastingMode = vaso.shadowCastingMode;
        }
        var bv = vaso.GetComponent<MeshFilter>().sharedMesh.bounds;
        var bl = _mLata.bounds;
        float e = come ? CorreE : 1f;
        ya.localScale = Vector3.one * e;
        ya.localPosition = new Vector3(bv.center.x, come ? bv.max.y - bl.max.y * e : bv.min.y - bl.min.y * e, bv.center.z) + (come ? CorreP : Vector3.zero);
        cuerpo = ya.GetComponent<MeshRenderer>();
        cuerpo.sharedMaterial = Mat(l, _metal);
        vaso.enabled = false;
        if (come)
        {
            Servir(ya, l, fideos);
            Cuchara(tenedor);
            if (_papel == null)
            {
                _papel = Dibujo.Liso_("papel", new Color(.74f, .75f, .78f), .62f);
                _papel.SetFloat("_Metallic", .85f);
            }
            foreach (var r in t.GetComponentsInChildren<MeshRenderer>(true))
                if (r.name.StartsWith("RamenNoodlesTop"))
                    r.sharedMaterial = _papel;
        }
        else
            foreach (var r in t.GetComponentsInChildren<MeshRenderer>(true))
                if (r.name != "AgroLata")
                    r.enabled = false;
        return cuerpo;
    }

#if PRUEBA
    private static Transform _raiz;
#endif
    internal static Vector3 CuGiro = new(0, -90, 0), CuCorre = Vector3.zero;
    internal static float CuE = 1f;

    /// <summary>Una cuchara en el sitio del tenedor: se mueve con la misma mano.</summary>
    private static void Cuchara(MeshRenderer tenedor)
    {
        if (_mCuchara == null)
            return;
        var s = tenedor.transform.Find("AgroCuchara");
        if (s == null)
        {
            var g = new GameObject("AgroCuchara");
            g.layer = tenedor.gameObject.layer;
            s = g.transform;
            s.SetParent(tenedor.transform, false);
            g.AddComponent<MeshFilter>().sharedMesh = _mCuchara;
            var r = g.AddComponent<MeshRenderer>();
            r.sharedMaterial = _acero;
            r.shadowCastingMode = tenedor.shadowCastingMode;
        }
        var bt = tenedor.GetComponent<MeshFilter>().sharedMesh.bounds;
        var bc = _mCuchara.bounds;
        var giro = Quaternion.Euler(CuGiro);
        s.localRotation = giro;
        s.localScale = Vector3.one * CuE;
        s.localPosition = bt.center - giro * (bc.center * CuE) + CuCorre;
        tenedor.enabled = false;
        tenedor.forceRenderingOff = true;     // el gesto del juego vuelve a encender el tenedor
#if PRUEBA
        foreach (var x in tenedor.transform.root.GetComponentsInChildren<Renderer>(true))
            if (x.transform.IsChildOf(_raiz))
                RLog.Msg($"[Agro] pieza {x.name} de {x.transform.parent?.name} {x.GetIl2CppType().Name} prendida {x.enabled} {x.gameObject.activeInHierarchy} mat {x.sharedMaterial?.name} tam {x.bounds.size:F3}");
#endif
    }

    private static Mesh _disco;

    /// <summary>La lata abierta: el caldo a ras del borde, con unos trozos flotando; las de fideos llevan los fideos del ramen.</summary>
    private static void Servir(Transform lata, Lata l, MeshRenderer fideos)
    {
        var bl = _mLata.bounds;
        var s = lata.Find("AgroCaldo");
        if (s == null)
        {
            var g = new GameObject("AgroCaldo");
            g.layer = lata.gameObject.layer;
            s = g.transform;
            s.SetParent(lata, false);
            g.AddComponent<MeshFilter>();
            g.AddComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        var f = s.GetComponent<MeshFilter>();
        var r = s.GetComponent<MeshRenderer>();
        float alto = bl.max.y - .0004f;
        if (fideos != null)
            fideos.enabled = false;
        if (l.Fideos && fideos != null)
        {
            var m = fideos.GetComponent<MeshFilter>().sharedMesh;
            var b = m.bounds;
            float e = bl.size.x * .93f / Mathf.Max(b.size.x, b.size.z);
            f.sharedMesh = m;
            r.sharedMaterial = fideos.sharedMaterial;
            s.localScale = Vector3.one * e;
            s.localPosition = new Vector3(bl.center.x - b.center.x * e, alto + .004f - b.max.y * e, bl.center.z - b.center.z * e);
            return;
        }
        if (_disco == null)
        {
            var P = new List<Vector3> { Vector3.zero };
            var N = new List<Vector3> { Vector3.up };
            var I = new List<int>();
            const int n = 28;
            for (int i = 0; i < n; i++)
            {
                float a = i * 6.2832f / n;
                P.Add(new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * .0470f);
                N.Add(Vector3.up);
                I.Add(0);
                I.Add(1 + (i + 1) % n);
                I.Add(1 + i);
            }
            var az = new System.Random(7);
            var trozos = new List<int>();
            for (int k = 0; k < 11; k++)     // lomos que asoman del caldo
            {
                float a = (float)az.NextDouble() * 6.283f, d = Mathf.Sqrt((float)az.NextDouble()) * .036f, t = .0035f + .0035f * (float)az.NextDouble();
                var o = new Vector3(Mathf.Cos(a) * d, 0, Mathf.Sin(a) * d);
                int b = P.Count;
                P.Add(o + Vector3.up * t * .55f);
                N.Add(Vector3.up);
                for (int q = 0; q < 2; q++)
                    for (int i = 0; i < 9; i++)
                    {
                        float g = i * .6981f;
                        var u = new Vector3(Mathf.Cos(g) * 1.35f, 0, Mathf.Sin(g));
                        P.Add(o + u * t * (q == 0 ? .6f : 1f) + Vector3.up * (q == 0 ? t * .42f : -.0005f));
                        N.Add((u * (q == 0 ? .6f : 1f) + Vector3.up * (q == 0 ? .8f : .25f)).normalized);
                    }
                for (int i = 0; i < 9; i++)
                {
                    int j = (i + 1) % 9;
                    trozos.AddRange(new[] { b, b + 1 + j, b + 1 + i, b + 1 + i, b + 1 + j, b + 10 + i, b + 1 + j, b + 10 + j, b + 10 + i });
                }
            }
            _disco = new Mesh { name = "Agro_caldo", hideFlags = HideFlags.DontUnloadUnusedAsset };
            _disco.vertices = P.ToArray();
            _disco.normals = N.ToArray();
            _disco.subMeshCount = 2;
            _disco.SetTriangles((Il2CppStructArray<int>)I.ToArray(), 0);
            _disco.SetTriangles((Il2CppStructArray<int>)trozos.ToArray(), 1);
            _disco.RecalculateBounds();
        }
        var c = l.R._completedColor;
        f.sharedMesh = _disco;
        if (l.Trozos == null)
            l.Trozos = Dibujo.Liso_("trozos_" + l.Clave, Color.Lerp(new Color(c.r, c.g, c.b), new Color(.85f, .62f, .30f), .45f), .55f);
        r.sharedMaterials = new[] { Caldo(l), l.Trozos };
        s.localScale = new Vector3(1, .12f, 1);
        s.localPosition = new Vector3(bl.center.x, alto, bl.center.z);
    }

    // ---------- pasar la olla a latas ----------
    private static CookingPot _foco, _pot;
    private static VolumeContainerItemInstanceModule _mano;
    private static Lata _lata;
    private static int _n, _caben;
    private static float _prox;
    private static bool _sola;

    /// <summary>El juego avisa qué olla del fuego se está mirando.</summary>
    public static void AlMirar(CookingPot __instance, bool focused)
    {
        if (focused)
        {
            if (_foco == null || _foco.Pointer != __instance.Pointer)
            {
                _foco = __instance;
                _prox = 0;
            }
        }
        else if (_foco != null && _foco.Pointer == __instance.Pointer)
        {
            _foco = null;
            _prox = 0;
        }
    }

    /// <summary>Al pasarla a latas se vacía la olla por el mismo camino que al beber de ella, para que la vean todos; la cantimplora que se tenga en la mano no se llena.</summary>
    public static bool SinVasija(ref bool __result)
    {
        if (!_sola) return true;
        __result = false;
        return false;
    }

    /// <summary>Los potenciadores de la sopa (abrigo, fuerza, tala) los da la olla por su receta; la lata también.</summary>
    public static void AlComer(ItemInstance itemInstance)
    {
        try
        {
            if (itemInstance != null && De(itemInstance._itemID) is { R: not null } l)
                LocalPlayer.Vitals.ApplyCookingBuffStats(l.R);
        }
        catch (Exception ex)
        {
            RLog.Warning("[Agro] comer lata: " + ex.Message);
        }
    }

    internal static string Estado =>
        $"mira {_foco != null} lata {_lata?.Clave} x{_n} caben {_caben} mano {_mano is not null}";

    /// <summary>¿Hay una olla lista a la mira o en la mano? Se revisa unas pocas veces por segundo.</summary>
    private static void Buscar()
    {
        _lata = null;
        _pot = null;
        _mano = null;
        VolumeContainerItemInstanceModule v = null;
        if (_foco != null && _foco._cookingSurface == null)
            _foco = null;
        if (_foco != null && _foco.IsActive && !_foco.IsCooking && _foco.IsCooked)
        {
            _pot = _foco;
            v = _pot._liquidVolume;
        }
        if (_pot == null)
        {
            var i = LocalPlayer.Inventory?.RightHandItem;
            if (i == null || i._itemID != Olla || !i.TryGetModule(out v))
                return;
            _mano = v;
        }
        if (v == null)
            return;
        _lata = De(v._statRecipe);
        if (_lata == null)
            return;
        _n = Mathf.FloorToInt(v.CurrentVolume / (Porcion * PorLata) + .05f);
        _caben = Objetos.Caben(_lata.Id);
    }

    /// <summary>Devuelve si la tecla es de las latas en este momento.</summary>
    internal static bool Paso(float t, bool libre)
    {
        try
        {
            if (t >= _prox)
            {
                _prox = t + .2f;
                Buscar();
            }
        }
        catch (Exception ex)
        {
            _prox = t + 10;
            _lata = null;
            RLog.Warning("[Agro] olla a latas: " + ex.Message);
        }
        bool ve = _lata != null && libre;
        LataVista.Ver(ve);
        if (!ve)
            return false;
        if (Input.GetKeyDown(Huerto.TeclaB))
            Guardar();
        return true;
    }

    internal static void Guardar()
    {
        Buscar();
        if (_lata == null || _n < 1)
            return;
        var l = _lata;
        if (_caben < 1)
        {
            Huerto.Avisar(T("No te caben más latas de esta sopa.", "You can't carry more cans of this soup.", "这种罐头已经带满了。"));
            return;
        }
        int van = Math.Min(_n, _caben), hechas = 0;
        try
        {
            _sola = true;
            for (int i = 0; i < van; i++)
            {
                if (_pot != null)
                {
                    bool salio = true;
                    for (int k = 0; k < PorLata && salio; k++)
                    {
                        float antes = _pot.CurrentLiquidVolume;
                        _pot.OnRecipeNodeInteraction();
                        salio = _pot.CurrentLiquidVolume <= antes - Porcion * .5f;
                    }
                    if (!salio)
                        break;
                }
                else
                    _mano.Empty(Porcion * PorLata);
                hechas++;
            }
        }
        finally
        {
            _sola = false;
        }
        if (hechas == 0)
            return;
        Objetos.Dar(l.Id, hechas);
        Huerto.Sonar("event:/SotF Events/player sounds/EatDrink/Water Container/waterContainer_FillingUp", LocalPlayer.Transform.position + LocalPlayer.Transform.forward);
        _prox = 0;
        RLog.Msg($"[Agro] {hechas} x {l.Clave} a latas; en la olla queda {(_pot != null ? _pot.CurrentLiquidVolume : _mano.CurrentVolume):0}");
    }

    internal static (string A, string B) Letrero()
    {
        var l = _lata;
        if (l == null)
            return (null, null);
        string a = T(l.Es, l.En, l.Zh), k = Huerto.TeclaB.ToString();
        int n = Math.Min(_n, _caben);
        return (a, _n < 1 ? T("Hace falta media olla para una lata", "One can takes half a pot", "一个罐头需要半锅")
            : n < 1 ? T("No te caben más", "You can't carry more", "已经带满")
            : T(n == 1 ? $"[{k}] Guardar en 1 lata" : $"[{k}] Guardar en {n} latas", n == 1 ? $"[{k}] Store in 1 can" : $"[{k}] Store in {n} cans", $"[{k}] 装入 {n} 个罐头"));
    }

    internal static Texture Icono() => _lata?.O?.Datos?._uiData?._icon;
}
/// <summary>El letrero, solo mientras hay una olla que se pueda pasar a latas.</summary>
public class LataVista : MonoBehaviour
{
    public LataVista(IntPtr p) : base(p) { }
    private static LataVista _yo;
    private static GUIStyle _a, _b;

    internal static void Ver(bool si)
    {
        if (_yo == null)
        {
            if (!si)
                return;
            Il2CppInterop.Runtime.Injection.ClassInjector.RegisterTypeInIl2Cpp<LataVista>();
            var g = new GameObject("AgroLatas");
            DontDestroyOnLoad(g);
            g.hideFlags = HideFlags.HideAndDontSave;
            _yo = g.AddComponent<LataVista>();
            _yo.useGUILayout = false;
        }
        if (_yo.enabled != si)
            _yo.enabled = si;
    }

    private void OnGUI()
    {
        if (Event.current.type != EventType.Repaint || !Comun.EnPantalla.Si)
            return;
        var (s, q) = Latas.Letrero();
        if (s == null)
            return;
        float k = Screen.height / 1080f;
        _a ??= new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft };
        _b ??= new GUIStyle(_a) { fontStyle = FontStyle.Normal };
        _a.fontSize = Mathf.RoundToInt(21 * k);
        _b.fontSize = Mathf.RoundToInt(18 * k);
        float w = (Mathf.Max(s.Length * (Comun.Idioma.Chino ? 21 : 11.5f), q.Length * (Comun.Idioma.Chino ? 16 : 9.5f)) + 92) * k, h = 68 * k;
        var r = new Rect((Screen.width - w) / 2, Screen.height * .62f, w, h);
        Comun.Lienzo.Redonda(r, new Color(.07f, .085f, .16f, .88f));
        Comun.Lienzo.Icono(new Rect(r.x + 8 * k, r.y + 7 * k, 54 * k, 54 * k), Latas.Icono(), Color.white);
        Comun.Lienzo.DiS(new Rect(r.x + 70 * k, r.y + 7 * k, w, 28 * k), s, _a, new Color(.76f, .84f, 1f));
        Comun.Lienzo.DiS(new Rect(r.x + 70 * k, r.y + 35 * k, w, 26 * k), q, _b, Color.white);
    }
}
