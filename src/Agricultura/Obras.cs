// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// Lo que se construye con el libro de planos. Cada construcción es una copia de una del juego que ya se comporta como hace falta (la lámpara eléctrica: cable, interruptor,
// guardado y red), con otra forma y otros materiales. Así el juego la guarda, la conecta y la muestra a los demás jugadores él mismo.
// Los modelos del aspersor, el fogón, el bidón, el depósito, la bomba y el control son de otros autores, con licencia CC BY 4.0: ver modelos/CREDITOS.txt.
using System;
using System.Collections.Generic;
using System.Linq;
using Construction;
using RedLoader;
using Sons.Crafting.Structures;
using Sons.Electricity;
using SonsSdk;
using SonsSdk.Building;
using TheForest.Utils;
using UnityEngine;
using static Comun.Idioma;
namespace Agricultura;
/// <summary>Un fogón puesto en el mundo. Encima lleva dos fuegos del propio juego: se cocina, se guardan y se comparten como cualquier fogata. El anfitrión los pone y los enlaza con el fogón, y al desarmarlo el juego los quita solo.</summary>
public class Fogon : MonoBehaviour
{
    public Fogon(IntPtr p) : base(p) { }
    internal static readonly List<Fogon> Todos = new();
    internal static readonly Vector3[] Sitios = { new(-.45f, 1.06f, .16f), new(.45f, 1.06f, .16f) };
    private GameObject _brasas;
    private ScrewStructure _yo;
    internal readonly FireStructure[] Fuegos = new FireStructure[2];
    private readonly float[] _falta = new float[2];
    private float _busca;
    private int _busquedas;

    private void OnEnable()
    {
        var b = transform.Find("Renderables/Brasas");
        _brasas = b != null ? b.gameObject : null;
        _yo = GetComponent<ScrewStructure>();
        if (!Todos.Contains(this))
            Todos.Add(this);
    }

    private void OnDisable() => Todos.Remove(this);
    private static int _turno;
    private static float _prox, _desde;

    internal static void Entrar()
    {
        Todos.Clear();
        _desde = 0;
        _cuida = null;
        try
        {
            Parchar();
        }
        catch (Exception ex)
        {
            RLog.Warning("[Agro] fogón: " + ex.Message);
        }
    }

    /// <summary>Cada vez mira un solo fogón: qué fuegos tiene, si están encendidos y, en la partida del anfitrión, si le falta alguno.</summary>
    internal static void Paso(float t, bool anfitrion)
    {
        if (_cuida != null) Cuidar(t);
        if (_desde == 0)
            _desde = t + 6f;
        if (t < _prox || Todos.Count == 0)
            return;
        _prox = t + Mathf.Max(.1f, 1f / Todos.Count);
        if (_turno >= Todos.Count)
            _turno = 0;
        var f = Todos[_turno++];
        if (f == null)
            return;
        try
        {
            f.Mirar(t, anfitrion && t > _desde);
        }
        catch (Exception ex)
        {
            _prox = t + 30f;
            RLog.Warning("[Agro] fogón: " + ex);
        }
    }

    private void Mirar(float t, bool pone)
    {
        bool falta = false;
        for (int i = 0; i < 2; i++) if (Fuegos[i] == null) falta = true;
        if (falta
            && _yo != null
            && FreeFormSupportedByScrewLinksManager.TryGetSupportedStructures(_yo.Cast<IScrewStructure>(), out var l)
            && l != null)
        {
            var q = l.TryCast<Il2CppSystem.Collections.Generic.List<IStructure>>();
            for (int k = (q?.Count ?? 0) - 1; k >= 0; k--)
                Apuntar(q[k]?.TryCast<FireStructure>());
        }
        if (falta && !pone && t > _busca && _busquedas < 20)
        {
            _busca = t + 3f;
            _busquedas++;
            foreach (var x in UnityEngine.Object.FindObjectsOfType<FireStructure>())
                Apuntar(x);
        }     // en la partida de un invitado el enlace puede tardar en llegar
        bool prende = false;
        for (int i = 0; i < 2; i++)
        {
            var x = Fuegos[i];
            if (x != null)
            {
                _falta[i] = 0;
                var c = x._cookingSystem;
                if (c == null)
                    continue;
                Ahorrar(c);
                if (c._leanToLight)
                    Acomodar(c, x);
                if (c.IsLit)
                    prende = true;
                continue;
            }
            if (!pone)
                continue;
            if (_falta[i] == 0)
            {
                _falta[i] = t;
                continue;
            }
            if (t - _falta[i] < 2f)
                continue;
            _falta[i] = 0;
            Poner(i);
        }
        if (_brasas != null && _brasas.activeSelf != prende) _brasas.SetActive(prende);
    }

    // Al encender, el juego acerca al jugador al fuego; como este está en alto, alguna vez lo deja subido en el mesón. Mientras dura, se le devuelve al frente.
    private static Fogon _cuida;
    private static int _cuidaCual;
    private static float _cuidaHasta, _cuidaPiso;
    private static bool _parche;

    private static void Parchar()
    {
        if (_parche)
            return;
        _parche = true;
        new HarmonyLib.Harmony("agricultura.fogon").Patch(HarmonyLib.AccessTools.Method(typeof(TheForest.Player.Actions.PlayerLightFireAction), nameof(TheForest.Player.Actions.PlayerLightFireAction.LightFire)), prefix: new HarmonyLib.HarmonyMethod(typeof(Fogon), nameof(AlEncender)));
    }

    private static void AlEncender(Sons.Interfaces.ILightableFire __0)
    {
        try
        {
            var c = __0?.TryCast<CookingFireNew>();
            if (c == null)
                return;
            foreach (var f in Todos)
                for (int i = 0; i < 2; i++)
                    if (f != null && f.Fuegos[i] != null && f.Fuegos[i]._cookingSystem == c)
                    {
                        _cuida = f;
                        _cuidaCual = i;
                        _cuidaHasta = Time.unscaledTime + 6f;
                        _cuidaPiso = f.transform.InverseTransformPoint(LocalPlayer.Transform.position).y;
                        return;
                    }
        }
        catch (Exception ex) { RLog.Warning("[Agro] encender: " + ex.Message); }
    }

    private static void Cuidar(float t)
    {
        if (_cuida == null || t > _cuidaHasta || LocalPlayer.Transform == null)
        {
            _cuida = null;
            return;
        }
        var p = _cuida.transform.InverseTransformPoint(LocalPlayer.Transform.position);
        if (_cuidaPiso > .6f || p.y < _cuidaPiso + .3f || Mathf.Abs(p.x) > 1.5f || Mathf.Abs(p.z) > 1.3f)
            return;
        LocalPlayer.SetPosition(_cuida.transform.TransformPoint(new Vector3(Sitios[_cuidaCual].x, _cuidaPiso + .05f, 1.22f)));
        var r = LocalPlayer.Rigidbody;
        if (r != null)
            r.velocity = Vector3.zero;
#if PRUEBA
        RLog.Msg($"[Agro] fogón: devuelto al frente desde {p.ToString("F2")}");
#endif
    }

    /// <summary>Un fuego a la altura de la cintura: se enciende de pie (agachado, el juego sube al jugador al mesón) y los avisos de las teclas salen sobre la llama, no a la altura de la campana.</summary>
    private void Acomodar(CookingFireNew c, FireStructure x)
    {
        c._leanToLight = false;
        foreach (var u in c.GetComponentsInChildren<Sons.Gui.Input.LinkUiElement>(true))
        {
#if PRUEBA
            RLog.Msg($"[Agro] aviso {u.name} estaba a {u._worldSpaceOffset.ToString("F2")}, se ve a {u._maxDistance:F1} m");
#endif
            var o = u._worldSpaceOffset;
            if (o.y > .3f) u.SetWorldSpaceOffset(new Vector3(o.x, o.y * .75f, o.z));
        }
        // Kelvin y Virginia se sientan en unos puestos alrededor de la fogata: van al suelo y fuera del mesón, o quedarían flotando.
        foreach (var g in x.GetComponentsInChildren<Sons.Ai.Vail.StimuliTypes.PlayerCampFireStimuli>(true))
        {
            g.transform.position += transform.up * -(transform.InverseTransformPoint(g.transform.position).y - .02f);
            for (int k = 0; k < g.transform.childCount; k++)
            {
                var q = g.transform.GetChild(k);
                var l = transform.InverseTransformPoint(q.position);
                if (Mathf.Abs(l.x) < 1.7f)
                    l.z = l.z > 0 ? 2.05f : -2.05f;
                else
                    l.x = l.x > 0 ? 2.35f : -2.35f;
                q.position = transform.TransformPoint(l);
            }
        }
    }

    // El fuego del fogón rinde varias veces más que una fogata suelta. Valores fijos, no una división: el juego guarda el ritmo con la partida y al cargar se dividiría otra vez.
    internal static float Rinde = 6f;
    private const float Seco = .0533333f, Lluvia = .1777778f;

    private static void Ahorrar(CookingFireNew c)
    {
        var f = c._fuel;
        if (f == null)
            return;
        if (f._drainRate > Seco / Rinde * 1.01f)
            f._drainRate = Seco / Rinde;
        if (f._drainRateRaining > Lluvia / Rinde * 1.01f)
            f._drainRateRaining = Lluvia / Rinde;
    }

    private int Cual(FireStructure x)
    {
        if (x == null)
            return -1;
        var p = x.transform.position;
        for (int i = 0; i < 2; i++)
            if ((transform.TransformPoint(Sitios[i]) - p).sqrMagnitude < .12f)
                return i;
        return -1;
    }

    private void Apuntar(FireStructure x)
    {
        int i = Cual(x);
        if (i >= 0) Fuegos[i] = x;
    }

    private void Poner(int i)
    {
        foreach (var x in UnityEngine.Object.FindObjectsOfType<FireStructure>(true))
            if (Cual(x) == i)
            {
                Fuegos[i] = x;
                Enlazar(x);
                return;
            }     // ya había uno: no se pone otro
        StructureElement leña = null;
        foreach (var e in ElementProfileDatabase._instance._profiles)
            if (e != null && e.name == "FireProfile")
            {
                leña = e._prefab;
                break;
            }
        if (leña == null)
            throw new Exception("no encuentro la fogata del juego");
        var p = transform.TransformPoint(Sitios[i]);
        var n = StructureCreationUtils.GetNewFire(p, transform.rotation);
        n.AddElement(leña);
        n.TryAddElementFromFuelTemplate(leña, out _);
        n.TryAddElementFromFuelTemplate(leña, out _);
        n.OnElementsChanged();
        Fuegos[i] = n;
        Enlazar(n);
#if PRUEBA
        RLog.Msg($"[Agro] fogón: fuego {i} puesto; número {n.InstanceID}, piezas {n.CountElements()}, leña {n.CountFuelElements()}");
#endif
    }

    private void Enlazar(FireStructure x)
    {
        if (_yo != null)
            FreeFormSupportedByScrewLinksManager.Link(_yo.Cast<IScrewStructure>(), x.Cast<IStructure>());
    }
}
internal static class Obras
{
    /// <summary>El número del plano es también el de la construcción en la red; el anterior es el de la obra a medio hacer.</summary>
    internal const int IdAspersor = 21761;
    internal const int IdDeposito = 21769, IdBomba = 21771, IdControl = 21773, IdInvernadero = 21775, IdSilo = 21777, IdSecadero = 21779, IdSemillero = 21781, IdCosechadora = 21783;
    internal const int Lampara = 85, AguaLluvia = 56, IdFogon = 21763, IdCompostera = 21765, IdBidon = 21767, Lona = 504, Mesa = 48, Piedra = 640, Tabla = 395, Palo = 392, Cable = 418, Circuito = 416, Cinta = 419, Tela = 415, Cuerda = 403;
    internal static int Plano(Clase c) =>
        c switch { Clase.Compostera => IdCompostera, Clase.Bidon => IdBidon, Clase.Deposito => IdDeposito, Clase.Aspersor => IdAspersor, Clase.Bomba => IdBomba, Clase.Control => IdControl, Clase.Invernadero => IdInvernadero, Clase.Silo => IdSilo, Clase.Secadero => IdSecadero, Clase.Semillero => IdSemillero, Clase.Cosechadora => IdCosechadora, _ => 0 };
    private static Transform _molde;
    private static readonly List<StructureRecipe> _planos = new();
    private static bool _pagina;
    private static Mesh _palo;
    private static Material _paloMat, _asp;

    /// <summary>Al entrar a la partida, antes de que se cargue lo construido.</summary>
    internal static void Entrar()
    {
        try
        {
            if (_molde == null)
            {
                Il2CppInterop.Runtime.Injection.ClassInjector.RegisterTypeInIl2Cpp<Fogon>();
                Il2CppInterop.Runtime.Injection.ClassInjector.RegisterTypeInIl2Cpp<Aparato>();
                Il2CppInterop.Runtime.Injection.ClassInjector.RegisterTypeInIl2Cpp<Brazo>();
                var g = new GameObject("AgriculturaObras");
                g.SetActive(false);
                UnityEngine.Object.DontDestroyOnLoad(g);
                g.hideFlags = HideFlags.HideAndDontSave;
                _molde = g.transform;
            }
            Fogon.Entrar();
            Aparato.Entrar();
            if (_planos.Count == 0)
            {
                Comun.Idioma.Apunta = true;
                Dibujo.Cargar();
                HacerAspersor();
                HacerFogon();
                HacerCompostera();
                HacerBidon();
                HacerDeposito();
                HacerBomba();
                HacerControl();
                HacerInvernadero();
                HacerSilo();
                HacerSecadero();
                HacerSemillero();
                HacerCosechadora();
                Comun.Mover.ConFuego = IdFogon;
                foreach (var r in _planos)
                    Comun.Mover.Poner(r);
                Zonas.Poner();
            }
            foreach (var r in _planos)
                CustomBlueprintManager.AddRecipeToDatabase(r);
            if (!_pagina && _planos.Count > 0)
            {
                _pagina = true;
                Pagina();
            }
            RLog.Msg($"[Agro] planos puestos: {_planos.Count}");
        }
        catch (Exception ex) { RLog.Error("[Agro] planos: " + ex); }
    }

    /// <summary>En un mundo donde el mod no hace nada tampoco debe haber planos suyos.</summary>
    internal static void Fuera()
    {
        if (_planos.Count == 0)
            return;
        try
        {
            if (Endnight.Types.SingletonBehaviour<StructureCraftingSystem>.TryGetInstance(out var s))
                foreach (var r in _planos)
                    s._recipeDatabase._recipes.Remove(r);
        }
        catch (Exception ex)
        {
            RLog.Warning("[Agro] quitar planos: " + ex.Message);
        }
    }

    // ---------- piezas ----------
    private static GameObject Pieza(Transform padre, string n, Mesh m, Material mat, Vector3 p, Quaternion r, Vector3 e)
    {
        var g = new GameObject(n);
        var t = g.transform;
        t.SetParent(padre, false);
        t.localPosition = p;
        t.localRotation = r;
        t.localScale = e;
        g.AddComponent<MeshFilter>().sharedMesh = m;
        g.AddComponent<MeshRenderer>().sharedMaterial = mat;
        return g;
    }

    /// <summary>Un palo del juego puesto entre dos puntos.</summary>
    private static GameObject PonPalo(Transform padre, Vector3 a, Vector3 b, float gordo)
    {
        var c = _palo.bounds;
        float l = (b - a).magnitude;
        int eje = c.size.x > c.size.y && c.size.x > c.size.z ? 0 : c.size.y > c.size.z ? 1 : 2;
        var d = eje == 0 ? Vector3.right : eje == 1 ? Vector3.up : Vector3.forward;
        var q = Quaternion.FromToRotation(d, (b - a).normalized);
        var e = Vector3.one * gordo;
        e[eje] = l / c.size[eje];
        return Pieza(padre, "Palo", _palo, _paloMat, (a + b) / 2 - q * Vector3.Scale(c.center, e), q, e);
    }

    private static StructureRecipe Copiar(int id, int de, string clave, string nombre, StructureRecipe.CategoryType tipo, out Transform nodo, out Transform hecho)
    {
        var b = ConstructionTools.GetRecipe(de);
        var r = UnityEngine.Object.Instantiate(b);
        r.name = "Agro_" + clave;
        r.hideFlags = HideFlags.DontUnloadUnusedAsset | HideFlags.HideAndDontSave;
        r._id = id;
        r._boltPrefabId = id - 1;
        r._displayName = nombre;
        r._isDiscovered = r._isDiscoveredInCreative = true;
        r._category = tipo;
        r._recipePageId = 0;
        nodo = UnityEngine.Object.Instantiate(b._structureNodePrefab, _molde).transform;
        hecho = UnityEngine.Object.Instantiate(b._builtPrefab, _molde).transform;
        nodo.name = $"Agro_{clave}_obra";
        hecho.name = "Agro_" + clave;
        nodo.localPosition = hecho.localPosition = Vector3.zero;
        r._structureNodePrefab = nodo.gameObject;
        r._builtPrefab = hecho.gameObject;
        nodo.GetComponent<StructureCraftingNode>()._recipe = r;
        foreach (var (t, k) in new[] { (nodo, id - 1), (hecho, id) })
        {
            var e = t.GetComponent<BoltEntity>();
            e._prefabId = k;
            SonsSdk.Networking.EntityManager.RegisterPrefab(e, null);
        }
        return r;
    }

    private static void Borrar(Transform t)
    {
        for (int i = t.childCount - 1; i >= 0; i--)
            UnityEngine.Object.DestroyImmediate(t.GetChild(i).gameObject);
    }

    /// <summary>Marca las piezas de la obra con el material que pide cada una y arma la lista que ve el jugador.</summary>
    private static void Pide(StructureRecipe r, Transform nodo, params (int Item, GameObject[] Piezas)[] que)
    {
        var n = nodo.GetComponent<StructureCraftingNode>();
        n._craftingIngredientLinks.Clear();
        r._ingredients = new();
        foreach (var (item, piezas) in que)
        {
            var l = new Il2CppSystem.Collections.Generic.List<StructureCraftingNodeIngredient>();
            foreach (var g in piezas)
            {
                foreach (var x in g.GetComponentsInChildren<Renderer>(true))
                    if (x.GetComponent<StructureGhostSwapper>() == null)
                        x.gameObject.AddComponent<StructureGhostSwapper>();
                var i = g.GetComponent<StructureCraftingNodeIngredient>();
                if (i == null)
                {
                    i = g.AddComponent<StructureCraftingNodeIngredient>();
                    i.OnValidate();
                }
                i._itemId = item;
                i._requiresAllPreviousIngredients = false;
                l.Add(i);
            }
            n._craftingIngredientLinks.Add(new StructureCraftingNode.CraftingIngredientLink { Ingredient = new StructureCraftingRecipeIngredient { ItemId = item, Count = piezas.Length }, _ingredients = l });
            r._ingredients.Add(new StructureCraftingRecipeIngredient { ItemId = item, Count = piezas.Length });
        }
    }

    // ---------- el aspersor ----------
    private const float Alto = 1.02f;

    private static (GameObject[] Palos, GameObject Tubo, GameObject Cabeza) Armar(Transform fijo, Transform gira)
    {
        var l = new GameObject[6];
        for (int i = 0; i < 3; i++)
        {
            var q = Quaternion.Euler(0, 60 + i * 120, 0);
            var s = Quaternion.Euler(0, 180 + i * 120, 0);
            l[i] = PonPalo(fijo, q * new Vector3(0, -.06f, .40f), q * new Vector3(0, .70f, .035f), 1f);
            l[3 + i] = PonPalo(fijo, q * new Vector3(-.04f, .21f, .275f), s * new Vector3(.04f, .21f, .275f), .72f);
        }
        return (l, Pieza(fijo, "Tubo", Dibujo.Malla("asp_tubo"), _asp, Vector3.zero, Quaternion.identity, new Vector3(1, Alto, 1)), Pieza(gira, "Cabeza", Dibujo.Malla("asp_cabeza"), _asp, new Vector3(0, Alto, 0), Quaternion.identity, Vector3.one));
    }

    /// <summary>La base de todo lo eléctrico: una copia de la lámpara sin la lámpara. Queda el cable, el interruptor y una pieza vacía que el juego enciende cuando hay corriente.</summary>
    private static StructureRecipe Electrico(int id, string clave, string nombre, Clase tipo, float gasta, Vector3 caja, out Transform nodo, out Transform ing, out Transform hecho, out Transform ver, out Transform gira, out GameObject cable)
    {
        var r = Copiar(id, Lampara, clave, nombre, StructureRecipe.CategoryType.Utility, out nodo, out hecho);
        r._alignToSurface = false;
        r._recipeImage = null;
        r._initialPlacementRotationOffset = new Vector3(0, 180, 0);
        // la obra a medio hacer
        ing = nodo.Find("Ingredients");
        if (ing == null)
            throw new Exception("la obra no tiene Ingredients");
        var ca = ing.GetComponentsInChildren<StructureCraftingNodeIngredient>(true).First(x => x._itemId == Cable).transform;
        ca.SetParent(nodo, true);
        Borrar(ing);
        ca.SetParent(ing, true);
        cable = ca.gameObject;
        var bc = nodo.GetComponent<BoxCollider>();
        bc.center = new Vector3(0, caja.y / 2, 0);
        bc.size = caja;
        // la terminada: se le quita la lámpara y se le deja lo eléctrico
        ver = hecho.Find("Renderables");
        gira = ver.Find("TopSpinPivot");
        Borrar(gira);
        var lod = ver.GetComponent<LODGroup>();
        if (lod != null)
            UnityEngine.Object.DestroyImmediate(lod);
        foreach (var n in new[] { "SeveredLeg", "LightBulb" })
        {
            var x = ver.Find(n);
            if (x != null)
                UnityEngine.Object.DestroyImmediate(x.gameObject);
        }
        gira.localPosition = Vector3.zero;
        var co = new GameObject("Corriente");
        co.transform.SetParent(ver, false);
        co.SetActive(false);
        var luz = hecho.GetComponent<ElectricLight>();
        UnityEngine.Object.DestroyImmediate(luz);
        var ap = hecho.gameObject.AddComponent<ElectricDevice>();
        ap._powerDrain = gasta;
        ap._isOn = true;
        var pieza = hecho.GetComponent<ElectricDeviceScrewStructure>();
        pieza._device = ap;
        pieza._recipe = r;
        var w = hecho.GetComponent<Sons.Electricity.Wire>();
        w._connectedDevices.Clear();
        w._connectedDevices.Add(ap);     // el cable apuntaba a la bombilla que se quitó
        var off = hecho.GetComponent<ElectricDevicePoweredOff>();
        off._electricDevice = ap;
        off._materialSwapData = Array.Empty<ElectricDevicePoweredOff.MaterialSwapData>();
        off._poweredOnObjects = new[] { co };
        // el dibujo de encender venía a la altura de la lámpara: en la cosechadora y el control quedaba metido dentro del cuerpo
        float alto = tipo switch { Clase.Bomba => 1f, Clase.Control => 1.58f, Clase.Cosechadora => 1.92f, _ => 1.3f };
        var sw = hecho.Find("DeviceSwitch");
        if (sw != null)
            foreach (var u in sw.GetComponentsInChildren<Sons.Gui.Input.LinkUiElement>(true))
                u.transform.position = hecho.TransformPoint(new Vector3(0, alto, 0));
        Comun.Toma.Poner(hecho, ver, tipo == Clase.Aspersor
            ? new Vector3(0, .45f, .08f)
            : new Vector3(caja.x / 2 + .13f, .46f, 0), tipo != Clase.Aspersor);
        Marcar(hecho, tipo);
        _planos.Add(r);
        return r;
    }

    private static void Marcar(Transform hecho, Clase tipo)
    {
        var g = new GameObject(Aparato.Marca + (int)tipo);
        g.transform.SetParent(hecho, false);
        hecho.gameObject.AddComponent<Aparato>();
    }

    private static void HacerAspersor()
    {
        var pl = ConstructionTools.GetRecipe(AguaLluvia)._structureNodePrefab.GetComponentsInChildren<MeshFilter>(true).First(x => x.name == "Stick");
        _palo = pl.sharedMesh;
        _paloMat = pl.GetComponent<MeshRenderer>().sharedMaterial;
        _asp = Dibujo.Fruto("aspersor", .46f);
        var r = Electrico(IdAspersor, "aspersor", T("Aspersor", "Sprinkler"), Clase.Aspersor, 25f, new Vector3(.8f, 1.25f, .8f), out var nodo, out var ing, out _, out var ver, out var gira, out var cable);
        var (palos, tubo, cabeza) = Armar(ing, ing);
        Pide(r, nodo, (Palo, palos), (Cinta, new[] { tubo }), (Circuito, new[] { cabeza }), (Cable, new[] { cable }));
        Armar(ver, gira);
        var agua = Pieza(gira, "Agua", Dibujo.Malla("asp_agua"), Dibujo.Agua, new Vector3(0, Alto + .12f, .06f), Quaternion.identity, Vector3.one);
        var am = agua.GetComponent<MeshRenderer>();
        am.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        am.receiveShadows = false;
        agua.SetActive(false);
    }

    // ---------- la bomba y el control de riego ----------
    private static void HacerBomba()
    {
        var mat = Dibujo.Fruto("bomba", .42f);
        const float A = .08f;
        var r = Electrico(IdBomba, "bomba", T("Bomba de agua", "Water pump"), Clase.Bomba, 45f, new Vector3(.85f, .85f, .7f), out var nodo, out var ing, out _, out var ver, out _, out var cable);
        GameObject P(Transform a, string n) => Pieza(a, n, Dibujo.Malla(n), mat, new Vector3(0, A, 0), Quaternion.identity, Vector3.one);
        GameObject[] Base(Transform a) => new[] { PonPalo(a, new Vector3(-.25f, .015f, -.30f), new Vector3(-.25f, .02f, .30f), 1.1f), PonPalo(a, new Vector3(.25f, .015f, .30f), new Vector3(.25f, .02f, -.30f), 1.1f), PonPalo(a, new Vector3(-.42f, .055f, -.15f), new Vector3(.42f, .055f, -.15f), 1.1f), PonPalo(a, new Vector3(.42f, .055f, .15f), new Vector3(-.42f, .055f, .15f), 1.1f) };
        Pide(r, nodo, (Palo, Base(ing)), (Cinta, new[] { P(ing, "bom_tanque"), P(ing, "bom_tubos") }), (Circuito, new[] { P(ing, "bom_motor") }), (Cable, new[] { cable }));
        Base(ver);
        P(ver, "bomba");
    }

    private static void HacerControl()
    {
        var mat = Dibujo.Fruto("control", .38f);
        var r = Electrico(IdControl, "control", T("Control de riego", "Irrigation control"), Clase.Control, 10f, new Vector3(.75f, 1.5f, .6f), out var nodo, out var ing, out _, out var ver, out _, out var cable);
        GameObject P(Transform a, string n) => Pieza(a, n, Dibujo.Malla(n), mat, new Vector3(0, .85f, .045f), Quaternion.identity, Vector3.one);
        GameObject[] Pie(Transform a) => new[] { PonPalo(a, new Vector3(0, -.25f, 0), new Vector3(0, 1.46f, 0), 1.7f), PonPalo(a, new Vector3(-.34f, -.10f, -.16f), new Vector3(0, .72f, -.02f), 1.1f), PonPalo(a, new Vector3(.34f, -.10f, -.16f), new Vector3(0, .72f, -.02f), 1.1f) };
        Pide(r, nodo, (Palo, Pie(ing)), (Circuito, new[] { P(ing, "ctl_caja") }), (Cinta, new[] { P(ing, "ctl_frente") }), (Cable, new[] { cable }));
        Pie(ver);
        P(ver, "control_caja");
    }

    // ---------- el fogón ----------
    private static void HacerFogon()
    {
        var mat = Dibujo.Fruto("fogon", .22f);
        var chimenea = ConstructionTools.GetRecipe(60);
        var r = Copiar(IdFogon, Mesa, "fogon", T("Fogón de piedra", "Stone stove"), StructureRecipe.CategoryType.Utility, out var nodo, out var hecho);
        r._alignToSurface = false;
        r._initialPlacementRotationOffset = new Vector3(0, 180, 0);
        r._recipeImage = null;
        r._craftCompleteAudioEvent = chimenea._craftCompleteAudioEvent;
        GameObject P(Transform a, string n) => Pieza(a, n, Dibujo.Malla(n), mat, Vector3.zero, Quaternion.identity, Vector3.one);
        // la obra a medio hacer: 25 piedras, de abajo hacia arriba, y dos tablas
        var ing = nodo.Find("Ingredients");
        Borrar(ing);
        Pide(r, nodo, (Piedra, Enumerable.Range(0, 25).Select(i => P(ing, "fog_p" + i)).ToArray()), (Tabla, new[] { P(ing, "fog_puertas"), P(ing, "fog_hierro") }));
        var caja = nodo.GetComponent<BoxCollider>();
        caja.center = new Vector3(0, 1.45f, 0);
        caja.size = new Vector3(2.2f, 2.9f, 1.62f);
        var ui = nodo.Find("StructureInteractionObjects/UiLocator");
        if (ui != null)
            ui.localPosition = new Vector3(0, 1.25f, .85f);
        float gx = 1f;
        foreach (var g in nodo.GetComponentsInChildren<Transform>(true).Where(x => x.name.StartsWith("GroundAnchor")))
        {
            g.localPosition = new Vector3(gx, .08f, g.localPosition.z > 0 ? .72f : -.72f);
            gx = -gx;
        }
        // el terminado
        var ver = hecho.Find("Renderables");
        Borrar(ver);
        P(ver, "fogon");
        var br = Pieza(ver, "Brasas", Dibujo.Malla("fogon_brasas"), Dibujo.Brasas, Vector3.zero, Quaternion.identity, Vector3.one);
        br.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        br.SetActive(false);
        var c0 = hecho.GetComponent<BoxCollider>();
        c0.center = new Vector3(0, .53f, -.01f);
        c0.size = new Vector3(2.18f, 1.05f, 1.58f);
        var col = hecho.Find("Collision");
        var b0 = col.GetComponent<BoxCollider>();
#if PRUEBA
        RLog.Msg($"[Agro] mesa: caja raíz trigger {c0.isTrigger} capa {c0.gameObject.layer}; choque trigger {b0.isTrigger} capa {col.gameObject.layer} etiqueta {col.tag}/{hecho.tag}; vida {hecho.GetComponent<ScrewStructureDestruction>()._structureHp}");
#endif
        col.localPosition = Vector3.zero;
        col.localRotation = Quaternion.identity;
        col.localScale = Vector3.one;
        b0.center = new Vector3(0, .525f, -.01f);
        b0.size = new Vector3(2.18f, 1.05f, 1.58f);
        foreach (var (c, z) in new[] { (new Vector3(0, 1.42f, -.52f), new Vector3(2.06f, .76f, .50f)), (new Vector3(0, 2.38f, -.52f), new Vector3(1.24f, 1.18f, .50f)), (new Vector3(0, 2.28f, .08f), new Vector3(1.18f, .66f, .74f)) })
        {
            var b = col.gameObject.AddComponent<BoxCollider>();
            b.center = c;
            b.size = z;
            b.sharedMaterial = b0.sharedMaterial;
        }
        hecho.GetComponent<ScrewStructure>()._recipe = r;
        hecho.GetComponent<ScrewStructureDestruction>()._structureHp *= 3;
        hecho.gameObject.AddComponent<Fogon>();
        _planos.Add(r);
    }

    // ---------- la compostera, el bidón y el depósito: copias de la mesa ----------
    /// <summary>Le pone a la copia de la mesa el tamaño de lo nuestro: dónde choca, dónde sale el aviso y dónde se apoya.</summary>
    private static void Medida(StructureRecipe r, Transform nodo, Transform hecho, Vector3 t)
    {
        r._alignToSurface = false;
        r._recipeImage = null;
        r._initialPlacementRotationOffset = new Vector3(0, 180, 0);
        var centro = new Vector3(0, t.y / 2, 0);
        var caja = nodo.GetComponent<BoxCollider>();
        caja.center = centro;
        caja.size = t + new Vector3(.05f, .1f, .05f);
        var ui = nodo.Find("StructureInteractionObjects/UiLocator");
        if (ui != null)
            ui.localPosition = new Vector3(0, t.y * .7f, 0);
        int k = 0;
        foreach (var g in nodo.GetComponentsInChildren<Transform>(true).Where(x => x.name.StartsWith("GroundAnchor")))
        {
            g.localPosition = new Vector3((k & 1) == 0 ? t.x * .4f : -t.x * .4f, .08f, (k & 2) == 0 ? t.z * .4f : -t.z * .4f);
            k++;
        }
        var c0 = hecho.GetComponent<BoxCollider>();
        c0.center = centro;
        c0.size = t;
        var col = hecho.Find("Collision");
        var b0 = col.GetComponent<BoxCollider>();
        col.localPosition = Vector3.zero;
        col.localRotation = Quaternion.identity;
        col.localScale = Vector3.one;
        b0.center = centro;
        b0.size = t;
        hecho.GetComponent<ScrewStructure>()._recipe = r;
    }

    /// <summary>Un cajón de palos con el frente más bajo, para echarle los restos.</summary>
    private static GameObject[] Cajon(Transform t)
    {
        const float L = .60f;
        var l = new List<GameObject>();
        foreach (var (x, z) in new[] { (-L, -L), (L, -L), (-L, L), (L, L) }) l.Add(PonPalo(t, new Vector3(x, -.12f, z), new Vector3(x, z < 0 ? .98f : .92f, z), 1.55f));
        for (int i = 0; i < 5; i++)
        {
            float y = .11f + .185f * i;
            l.Add(PonPalo(t, new Vector3(-L - .09f, y, -L + .045f), new Vector3(L + .09f, y + .01f, -L + .045f), 1.25f));
            if (i < 3)
                l.Add(PonPalo(t, new Vector3(L + .09f, y, L - .045f), new Vector3(-L - .09f, y + .012f, L - .045f), 1.25f));
            foreach (int s in new[] { -1, 1 })
                l.Add(PonPalo(t, new Vector3(s * (L - .045f), y + .055f, -s * (L + .09f)), new Vector3(s * (L - .045f), y + .05f, s * (L + .09f)), 1.25f));
        }
        return l.ToArray();
    }

    private static void HacerCompostera()
    {
        var r = Copiar(IdCompostera, Mesa, "compostera", T("Compostera", "Compost bin"), StructureRecipe.CategoryType.Utility, out var nodo, out var hecho);
        var ing = nodo.Find("Ingredients");
        Borrar(ing);
        Pide(r, nodo, (Palo, Cajon(ing)));
        Medida(r, nodo, hecho, new Vector3(1.32f, .95f, 1.32f));
        var ver = hecho.Find("Renderables");
        Borrar(ver);
        Cajon(ver);
        var m = Pieza(ver, "Nivel", Dibujo.Malla("compost"), Dibujo.Fruto("compost", .16f), new Vector3(0, .1f, 0), Quaternion.identity, new Vector3(1.10f, 1f, 1.10f));
        m.SetActive(false);
        Marcar(hecho, Clase.Compostera);
        _planos.Add(r);
    }

    private static void HacerBidon()
    {
        var mat = Dibujo.Fruto("bidon", .52f);
        GameObject P(Transform a, string n) => Pieza(a, n, Dibujo.Malla(n), mat, Vector3.zero, Quaternion.identity, Vector3.one);
        var r = Copiar(IdBidon, Mesa, "bidon", T("Bidón de agua", "Water barrel"), StructureRecipe.CategoryType.Utility, out var nodo, out var hecho);
        var ing = nodo.Find("Ingredients");
        Borrar(ing);
        Pide(r, nodo, (Lona, new[] { P(ing, "bid_cuerpo") }), (Cinta, new[] { P(ing, "bid_aro"), P(ing, "bid_dentro") }));
        Medida(r, nodo, hecho, new Vector3(.56f, 1f, .56f));
        var ver = hecho.Find("Renderables");
        Borrar(ver);
        P(ver, "bidon");
        var a = Pieza(ver, "Nivel", Dibujo.Malla("disco"), Dibujo.AguaQuieta, new Vector3(0, .2f, 0), Quaternion.identity, new Vector3(.206f, 1f, .206f));
        var am = a.GetComponent<MeshRenderer>();
        am.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        a.SetActive(false);
        Marcar(hecho, Clase.Bidon);
        _planos.Add(r);
    }

    private static void HacerDeposito()
    {
        var mat = Dibujo.Fruto("deposito", .46f);
        const float A = .10f;
        GameObject P(Transform a, string n) => Pieza(a, n, Dibujo.Malla(n), mat, new Vector3(0, A, 0), Quaternion.identity, Vector3.one);
        GameObject[] Base(Transform t)
        {
            var l = new List<GameObject>();
            foreach (float x in new[] { -.45f, .45f })
                l.Add(PonPalo(t, new Vector3(x, .02f, -.75f), new Vector3(x, .02f, .75f), 1.3f));
            for (int i = 0; i < 5; i++)
            {
                float z = -.5f + .25f * i, s = (i & 1) == 0 ? 1 : -1;
                l.Add(PonPalo(t, new Vector3(-.80f * s, .072f, z), new Vector3(.80f * s, .072f, z), 1.2f));
            }
            return l.ToArray();
        }
        var r = Copiar(IdDeposito, Mesa, "deposito", T("Depósito de agua", "Water tank"), StructureRecipe.CategoryType.Utility, out var nodo, out var hecho);
        var ing = nodo.Find("Ingredients");
        Borrar(ing);
        Pide(r, nodo, (Palo, Base(ing)), (Lona, new[] { P(ing, "dep_cuerpo"), P(ing, "dep_dentro") }));
        Medida(r, nodo, hecho, new Vector3(1.42f, .98f, 1.42f));
        var ver = hecho.Find("Renderables");
        Borrar(ver);
        Base(ver);
        P(ver, "deposito");
        var a = Pieza(ver, "Nivel", Dibujo.Malla("disco"), Dibujo.AguaQuieta, new Vector3(0, .2f, 0), Quaternion.identity, new Vector3(.55f, 1f, .55f));
        a.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        a.SetActive(false);
        Marcar(hecho, Clase.Deposito);
        _planos.Add(r);
    }

    // ---------- el invernadero ----------
    private const float InX = 2.6f, InZ = 2.9f, InH = 1.95f, InC = 2.95f;

    /// <summary>Cuatro arcos de palos, la cumbrera, los aleros, los marcos de la puerta y un parante atrás: 22 palos, de abajo hacia arriba.</summary>
    private static GameObject[] Arcos(Transform t)
    {
        var l = new List<GameObject>();
        float[] z = { -InZ, -InZ / 3, InZ / 3, InZ };
        foreach (float k in new[] { -1f, 1f })
            foreach (float q in z)
                l.Add(PonPalo(t, new Vector3(k * InX, -.9f, q), new Vector3(k * InX, InH + .03f, q), 3f));
        foreach (float k in new[] { -1f, 1f })
            l.Add(PonPalo(t, new Vector3(k * .62f, -.9f, InZ + .02f), new Vector3(k * .62f, 2.68f, InZ + .02f), 2.3f));
        l.Add(PonPalo(t, new Vector3(0, -.9f, -InZ - .02f), new Vector3(0, InC, -InZ - .02f), 2.4f));
        foreach (float k in new[] { -1f, 1f })
            l.Add(PonPalo(t, new Vector3(k * InX, InH, -InZ - .1f), new Vector3(k * InX, InH, InZ + .1f), 2.4f));
        foreach (float k in new[] { -1f, 1f })
            foreach (float q in z)
                l.Add(PonPalo(t, new Vector3(k * (InX + .12f), InH - .06f, q), new Vector3(0, InC + .01f, q), 2.4f));
        l.Add(PonPalo(t, new Vector3(0, InC, -InZ - .1f), new Vector3(0, InC, InZ + .1f), 2.8f));
        return l.ToArray();
    }

    private static void HacerInvernadero()
    {
        var r = Copiar(IdInvernadero, Mesa, "invernadero", T("Invernadero", "Greenhouse"), StructureRecipe.CategoryType.Utility, out var nodo, out var hecho);
        var ing = nodo.Find("Ingredients");
        Borrar(ing);
        GameObject P(Transform a, string n)
        {
            var g = Pieza(a, n, Dibujo.Malla(n), Dibujo.Plastico, Vector3.zero, Quaternion.identity, Vector3.one);
            g.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return g;
        }
        Pide(r, nodo, (Palo, Arcos(ing)), (Lona, new[] { P(ing, "inv_fondo"), P(ing, "inv_izq"), P(ing, "inv_der"), P(ing, "inv_frente") }));
        Medida(r, nodo, hecho, new Vector3(2 * InX + .1f, InC, 2 * InZ + .1f));
        r._maxDistanceMultiplier = 2.6f;
        r._initialPlacementRotationOffset = new Vector3(0, 180, 0);
        var bn = nodo.GetComponent<BoxCollider>();
        bn.center = new Vector3(0, 1.75f, 0);
        bn.size = new Vector3(2 * InX, 2.4f, 2 * InZ);    // la silueta sale lejos, como la de la cabaña, y perdona lomas y piedras
        var ui = nodo.Find("StructureInteractionObjects/UiLocator");
        if (ui != null)
            ui.localPosition = new Vector3(0, 1.3f, InZ + .1f);
        var ver = hecho.Find("Renderables");
        Borrar(ver);
        Arcos(ver);
        foreach (var n in new[] { "inv_der", "inv_izq", "inv_fondo", "inv_frente" })
            P(ver, n);
        // choca solo donde hay pared: por dentro tiene que poderse caminar y labrar
        var fondo = (C: new Vector3(0, 1.2f, -InZ), T: new Vector3(2 * InX, 2.5f, .10f));
        var c0 = hecho.GetComponent<BoxCollider>();
        c0.center = fondo.C;
        c0.size = fondo.T;
        var col = hecho.Find("Collision");
        var b0 = col.GetComponent<BoxCollider>();
        b0.center = fondo.C;
        b0.size = fondo.T;
        foreach (var (c, z) in new[] { (new Vector3(-InX, .97f, 0), new Vector3(.10f, 2.0f, 2 * InZ)), (new Vector3(InX, .97f, 0), new Vector3(.10f, 2.0f, 2 * InZ)), (new Vector3(-(InX + .62f) / 2, 1.05f, InZ), new Vector3(InX - .62f, 2.2f, .10f)), (new Vector3((InX + .62f) / 2, 1.05f, InZ), new Vector3(InX - .62f, 2.2f, .10f)) })
        {
            var b = col.gameObject.AddComponent<BoxCollider>();
            b.center = c;
            b.size = z;
            b.sharedMaterial = b0.sharedMaterial;
        }
        float an = Mathf.Atan2(InC - InH, InX) * Mathf.Rad2Deg, la = Mathf.Sqrt(InX * InX + (InC - InH) * (InC - InH)) + .1f;
        foreach (int k in new[] { -1, 1 })
        {
            var g = new GameObject("Techo");
            g.layer = col.gameObject.layer;
            g.tag = col.tag;
            g.transform.SetParent(col, false);
            g.transform.localPosition = new Vector3(k * InX / 2, (InH + InC) / 2, 0);
            g.transform.localRotation = Quaternion.Euler(0, 0, -k * an);
            var b = g.AddComponent<BoxCollider>();
            b.size = new Vector3(la, .08f, 2 * InZ + .2f);
            b.sharedMaterial = b0.sharedMaterial;
        }
        hecho.GetComponent<ScrewStructureDestruction>()._structureHp *= 2;
        Marcar(hecho, Clase.Invernadero);
        _planos.Add(r);
    }

    // ---------- el silo, el secadero, el armario de semillas y la cosechadora ----------
    private static void HacerSilo()
    {
        var mat = Dibujo.Fruto("silo", .20f);
        const float A = -.06f;
        GameObject P(Transform a, string n) => Pieza(a, n, Dibujo.Malla(n), mat, new Vector3(0, A, 0), Quaternion.identity, Vector3.one);
        var r = Copiar(IdSilo, Mesa, "silo", T("Silo", "Silo"), StructureRecipe.CategoryType.Utility, out var nodo, out var hecho);
        var ing = nodo.Find("Ingredients");
        Borrar(ing);
        Pide(r, nodo, (Palo, new[] { "silo_pata0", "silo_pata1", "silo_pata2", "silo_pata3", "silo_escalera" }.Select(n => P(ing, n)).ToArray()), (Tabla, new[] { "silo_piso0", "silo_piso1", "silo_barril0", "silo_barril1", "silo_barril2", "silo_barril3", "silo_techo" }.Select(n => P(ing, n)).ToArray()), (Cinta, new[] { P(ing, "silo_aros") }));
        Medida(r, nodo, hecho, new Vector3(1.60f, 3.3f, 1.60f));
        r._maxDistanceMultiplier = 1.5f;
        var bn = nodo.GetComponent<BoxCollider>();
        bn.center = new Vector3(0, 1.85f, 0);
        bn.size = new Vector3(1.6f, 2.8f, 1.6f);
        var ui = nodo.Find("StructureInteractionObjects/UiLocator");
        if (ui != null)
            ui.localPosition = new Vector3(0, 1.35f, .85f);
        var ver = hecho.Find("Renderables");
        Borrar(ver);
        P(ver, "silo");
        Pieza(ver, "Cajon", Dibujo.Malla("cajon"), mat, new Vector3(0, -.02f, .10f), Quaternion.identity, new Vector3(1.7f, 1.5f, 1.7f));
        var m = new GameObject("Muestra");
        m.transform.SetParent(ver, false);
        m.transform.localPosition = new Vector3(0, .20f, .10f);
        hecho.GetComponent<ScrewStructureDestruction>()._structureHp *= 2;
        Marcar(hecho, Clase.Silo);
        _planos.Add(r);
    }

    /// <summary>Cuatro parales y cuatro travesaños: dos bandejas algo inclinadas, para que escurran.</summary>
    private static GameObject[] Parales(Transform t)
    {
        var l = new List<GameObject>();
        foreach (float x in new[] { -.68f, .68f })
            foreach (float z in new[] { -.30f, .30f })
                l.Add(PonPalo(t, new Vector3(x, -.15f, z), new Vector3(x, z < 0 ? 1.18f : 1.02f, z), 1.25f));
        foreach (float y in new[] { .42f, .86f })
            foreach (float z in new[] { -.30f, .30f })
            {
                float s = z < 0 ? 1 : -1;
                l.Add(PonPalo(t, new Vector3(-.78f * s, y + .05f * s, z), new Vector3(.78f * s, y + .05f * s, z), 1.1f));
            }
        return l.ToArray();
    }

    private static void HacerSecadero()
    {
        var mat = Dibujo.Fruto("tela", .08f);
        GameObject B(Transform a, float y) => Pieza(a, "Bandeja", Dibujo.Malla("bandeja"), mat, new Vector3(0, y + .028f, 0), Quaternion.Euler(9.46f, 0, 0), Vector3.one);
        GameObject C(Transform a) => Pieza(a, "Amarres", Dibujo.Malla("amarres"), mat, Vector3.zero, Quaternion.identity, Vector3.one);
        var r = Copiar(IdSecadero, Mesa, "secadero", T("Secadero", "Drying rack"), StructureRecipe.CategoryType.Utility, out var nodo, out var hecho);
        var ing = nodo.Find("Ingredients");
        Borrar(ing);
        Pide(r, nodo, (Palo, Parales(ing)), (Cuerda, new[] { C(ing) }), (Tela, new[] { B(ing, .42f), B(ing, .86f) }));
        Medida(r, nodo, hecho, new Vector3(1.5f, 1.12f, .72f));
        var ver = hecho.Find("Renderables");
        Borrar(ver);
        Parales(ver);
        C(ver);
        int k = 0;
        foreach (float y in new[] { .86f, .42f })
        {
            var b = B(ver, y).transform;
            foreach (float x in new[] { -.33f, .33f })
                foreach (float z in new[] { .145f, -.145f })
                {
                    var g = Pieza(b, "Tanda" + k++, Dibujo.Malla("rodajas"), Dibujo.Rodajas(Color.white), new Vector3(x, -.010f, z), Quaternion.Euler(0, k * 180f, 0), Vector3.one);
                    g.SetActive(false);
                }
        }
        Marcar(hecho, Clase.Secadero);
        _planos.Add(r);
    }

    private static void HacerSemillero()
    {
        var mat = Dibujo.Fruto("armario", .30f);
        GameObject P(Transform a, string n) => Pieza(a, n, Dibujo.Malla(n), mat, Vector3.zero, Quaternion.identity, Vector3.one);
        var r = Copiar(IdSemillero, Mesa, "semillero", T("Armario de semillas", "Seed cabinet"), StructureRecipe.CategoryType.Utility, out var nodo, out var hecho);
        var ing = nodo.Find("Ingredients");
        Borrar(ing);
        Pide(r, nodo, (Tabla, Enumerable.Range(0, 6).Select(i => P(ing, "armario" + i)).ToArray()));
        Medida(r, nodo, hecho, new Vector3(1.18f, 1.74f, .50f));
        var ver = hecho.Find("Renderables");
        Borrar(ver);
        P(ver, "armario");
        Marcar(hecho, Clase.Semillero);
        _planos.Add(r);
    }

    private static void HacerCosechadora()
    {
        var mat = Dibujo.Fruto("brazo", .42f);
        var caja = Dibujo.Fruto("control", .38f);
        const float A = .085f;
        var r = Electrico(IdCosechadora, "cosechadora", T("Cosechadora", "Harvester"), Clase.Cosechadora, 40f, new Vector3(1.15f, 1.7f, 1.15f), out var nodo, out var ing, out _, out var ver, out _, out var cable);
        GameObject P(Transform a, string n) => Pieza(a, n, Dibujo.Malla(n), mat, new Vector3(0, A, 0), Quaternion.identity, Vector3.one);
        GameObject K(Transform a) => Pieza(a, "Caja", Dibujo.Malla("control_caja"), caja, new Vector3(.36f, A + .02f, -.36f), Quaternion.Euler(0, 135, 0), Vector3.one * .42f);
        GameObject[] Base(Transform a) => new[] { PonPalo(a, new Vector3(-.40f, .005f, -.60f), new Vector3(-.40f, .01f, .60f), 1.3f), PonPalo(a, new Vector3(.40f, .005f, .60f), new Vector3(.40f, .01f, -.60f), 1.3f), PonPalo(a, new Vector3(-.64f, .052f, -.32f), new Vector3(.64f, .052f, -.32f), 1.3f), PonPalo(a, new Vector3(.64f, .052f, .32f), new Vector3(-.64f, .052f, .32f), 1.3f) };
        Pide(r, nodo, (Palo, Base(ing)), (Cinta, new[] { P(ing, "cos_base"), P(ing, "cos_cuerpo") }), (Circuito, new[] { P(ing, "cos_junta"), K(ing) }), (Cable, new[] { cable }));
        Base(ver);
        P(ver, "cos_base");
        K(ver);
        P(ver, "cos_brazo").name = "Brazo";
        r._maxDistanceMultiplier = 1.3f;
    }

    // ---------- el libro de planos ----------
    private static readonly string[] _fotos = { "pagina_huerto", "pagina_huerto2", "pagina_huerto3", "pagina_huerto4", "pagina_huerto5", "pagina_huerto6" };

    /// <summary>Nuestras hojas van en su propia pestaña, al final del libro.</summary>
    /// <summary>Lo que se lee en el cuaderno debajo de cada dibujo.</summary>
    private static void Dichos()
    {
        void D(int id, string es, string en) => Comun.Libro.Dice(id, () => T(es, en));
        void M(int id, string es, string en) => D(100000 + id, es, en);
        M(Azada.Id, "|Labra la tierra. Tres golpes hacen una parcela.", "|Tills the soil. Three hits make a plot.");
        M(Objetos.Bolsa, "Guarda semillas y abonos, y con ella siembras.", "Holds seeds and fertilizer; use it to plant.");
        M(Objetos.Regadera, "Riega las matas. Llénala en un río o un bidón.", "Waters plants. Fill it at a river or barrel.");
        M(Objetos.Rociador, "Cura las matas con hongo o pulgón.", "Cures plants with fungus or aphids.");
        M(Objetos.Medidor, "|Dice qué nutrientes y acidez tiene cada parcela.", "|Shows the nutrients and acidity of a plot.");
        D(IdAspersor, "Riega solo alrededor, con agua y corriente.", "Waters around it, using water and power.");
        D(IdBomba, "Sube agua del río al depósito, con corriente.", "Pumps river water to the tank, using power.");
        D(IdControl, "Prende el riego solo cuando la tierra está seca.", "Turns watering on only when the soil is dry.");
        D(IdFogon, "Dos fuegos para cocinar varias cosas a la vez.", "Two fires to cook several things at once.");
        D(IdCompostera, "Convierte hojas y restos en abono.", "Turns leaves and scraps into fertilizer.");
        D(IdBidon, "Junta agua de lluvia para llenar la regadera.", "Collects rainwater to fill your watering can.");
        D(IdDeposito, "Guarda agua para la regadera y los aspersores.", "Stores water for the can and the sprinklers.");
        D(IdInvernadero, "Protege nueve parcelas del frío.", "Shields nine plots from the cold.");
        D(IdSilo, "Guarda la cosecha sin que se dañe.", "Stores your harvest without spoiling.");
        D(IdSecadero, "Seca verduras para que duren más.", "Dries vegetables so they last longer.");
        D(IdSemillero, "Guarda tus semillas ordenadas por variedad.", "Keeps your seeds sorted by variety.");
        D(IdCosechadora, "Cosecha sola, lleva al silo y resiembra.", "Harvests alone, fills the silo and replants.");
    }

    private static void Pagina()
    {
        AMano();
        Dichos();
        Textos();
        var l = new List<(StructureRecipe, StructureRecipe, Texture2D)>();
        for (int i = 0; i < _mano.Count; i += 2)
            l.Add((_mano[i].R, i + 1 < _mano.Count ? _mano[i + 1].R : null, Dibujo.IconoDe("pagina_mano" + (i / 2 + 1))));
        int mano = l.Count;
        for (int i = 0; i < _fotos.Length; i++)
            l.Add((_planos[2 * i], _planos[2 * i + 1], Dibujo.IconoDe(_fotos[i])));
        Comun.Idioma.Apunta = false;
        Comun.Libro.Poner("Agricultura", l, Textos, i => i < mano ? "~mano" : "");
    }

    // Lo que se fabrica en la manta de la mochila también va en el cuaderno: las herramientas, en el mismo orden de las imágenes pagina_mano1..3. La panela y la arepa no: se descubren al poner la caña o el maíz en la manta. No son construcciones, así que al tocarlas dicen qué falta en vez de sacar una silueta.
    private static readonly List<(StructureRecipe R, int Id)> _mano = new();
    private static readonly int[] _aMano = { Azada.Id, Objetos.Bolsa, Objetos.Regadera, Objetos.Rociador, Objetos.Medidor };

    private static void AMano()
    {
        var b = ConstructionTools.GetRecipe(Mesa);
        foreach (int id in _aMano)
        {
            var r = UnityEngine.Object.Instantiate(b);
            r.name = "Agro_mano_" + id;
            r.hideFlags = HideFlags.DontUnloadUnusedAsset;
            r._id = 100000 + id;
            r._boltPrefabId = 0;
            r._isDiscovered = r._isDiscoveredInCreative = true;
            r._category = StructureRecipe.CategoryType.Utility;
            r._recipePageId = 0;
            r._structureNodePrefab = null;
            r._builtPrefab = null;
            r._recipeImage = null;
            r._ingredients = new();
            _mano.Add((r, id));
        }
        new HarmonyLib.Harmony("agricultura.amano").Patch(HarmonyLib.AccessTools.Method(typeof(Sons.Weapon.BlueprintBookController), nameof(Sons.Weapon.BlueprintBookController.OnInteractWithLayout)), prefix: new HarmonyLib.HarmonyMethod(typeof(Obras), nameof(AlTocarHoja)));
    }

    public static bool AlTocarHoja(Sons.Weapon.BlueprintBookController __instance, Sons.Crafting.HeldBookInteraction heldBookInteraction)
    {
        try
        {
            if (heldBookInteraction == null)
                return true;
            var t = __instance._tabs;
            for (int i = 0; i < t.Count; i++)
                if (t[i] != null && t[i].Pointer == heldBookInteraction.Pointer)
                    return true;     // una pestaña: que pase de hoja
            var h = __instance._pages._pages[__instance._currentPageIndex];
            var r = heldBookInteraction.PageSlot == 0 ? h._topRecipe : h._bottomRecipe;
            foreach (var (mia, id) in _mano) if (r != null && r.Pointer == mia.Pointer)
            {
                Huerto.Avisar(Falta(id));
                return false;
            }
        }
        catch (Exception ex) { RLog.Warning("[Agro] hoja a mano: " + ex.Message); }
        return true;
    }

    /// <summary>Lo que lleva y cuánto hay en la mochila, leído de la receta de la manta.</summary>
    private static string Falta(int id)
    {
        var b = GameState.CraftingSystem._recipeDatabase._recipes;
        string pide = "";
        bool todo = true;
        for (int i = 0; i < b.Count; i++)
        {
            if (b[i]._resultingItems is not { Count: > 0 } q || q[0].Id != id)
                continue;
            for (int k = 0; k < b[i]._ingredients.Count; k++)
            {
                var g = b[i]._ingredients[k];
                int hay = Objetos.Tengo(g.ItemId);
                todo &= hay >= g.Count;
                pide += (pide == "" ? "" : ", ") + $"{Nombre(g.ItemId)} {Math.Min(hay, 99)}/{g.Count}";
            }
            break;
        }
        return todo
            ? (Chino
            ? $"{Nombre(id)}：材料已齐。打开背包，把材料放在垫子上并点击齿轮。"
            : T($"{Nombre(id)}: tienes todo. Abre la mochila, pon los materiales en la manta y pulsa la tuerca.", $"{Nombre(id)}: you have everything. Open your backpack, put the materials on the mat and press the gear."))
            : (Chino
            ? $"{Nombre(id)}。你有：{pide}。"
            : T($"{Nombre(id)}. Tienes: {pide}.", $"{Nombre(id)}. You have: {pide}."));
    }

    private static string Nombre(int id)
    {
        if (Objetos.De(id) is { } o)
            return T(o.Es, o.En);
        if (id == Azada.Id)
            return T("Azada de piedra", "Stone hoe");
        if (id == Arepa.Id)
            return T("Arepa cruda", "Raw arepa");
        var d = Sons.Items.Core.ItemDatabaseManager.ItemById(id);
        if (d == null)
            return "?";
        var k = d._uiData._translationKey;
        try
        {
            var x = LocalizationTools.ItemsTable?.GetEntry(k)?.GetLocalizedString();
            if (!string.IsNullOrEmpty(x))
                return x;
        }
        catch { }
        return d._uiData._title;
    }

    private static TheForest.Player.Actions.PlayerStructurePlaceAction _poner;

    /// <summary>Si el jugador tiene la silueta de una construcción por poner. Solo se pregunta al sostener la tecla.</summary>
    internal static bool Poniendo()
    {
        if (_poner == null)
            _poner = UnityEngine.Object.FindObjectOfType<TheForest.Player.Actions.PlayerStructurePlaceAction>(true);
        var n = _poner?._defaultPlaceOperation?.PreviewStructureNode;
        return n != null && n.gameObject.activeInHierarchy;
    }

    /// <summary>Lo que se puede construir y lo que pide, leído de los planos. El fogón no guarda nada: va sin clase.</summary>
    internal static IEnumerable<(string Nombre, Clase? Tipo, (int, int)[] Pide)> ParaGuia()
    {
        foreach (var r in _planos)
        {
            var l = new List<(int, int)>();
            for (int i = 0; i < r._ingredients.Count; i++)
                l.Add((r._ingredients[i].ItemId, r._ingredients[i].Count));
            yield return (Comun.Idioma.Pasa(r._displayName), r._id switch { IdCompostera => Clase.Compostera, IdBidon => Clase.Bidon, IdDeposito => Clase.Deposito, IdAspersor => Clase.Aspersor, IdBomba => Clase.Bomba, IdControl => Clase.Control, IdInvernadero => Clase.Invernadero, IdSilo => Clase.Silo, IdSecadero => Clase.Secadero, IdSemillero => Clase.Semillero, IdCosechadora => Clase.Cosechadora, _ => null }, l.ToArray());
        }
    }

    private static void Textos()
    {
        foreach (var t in new[] { LocalizationTools.ItemsTable, LocalizationTools.BlueprintBookTable })
        {
            if (t == null)
                continue;
            foreach (var r in _planos)
            {
                r._localizationId = "AGRO_PLANO_" + r._id;
                t.AddEntry(r._localizationId, Comun.Idioma.Pasa(r._displayName));
            }
            foreach (var (r, id) in _mano)
            {
                r._displayName = Nombre(id);
                r._localizationId = "AGRO_MANO_" + id;
                t.AddEntry(r._localizationId, r._displayName);
            }
            t.AddEntry(Comun.Libro.Clave("Agricultura") + "~mano", T("Se hace a mano", "Made by hand"));
            t.AddEntry(Comun.Libro.Clave("Agricultura"), T("Huerto", "Garden"));
        }
    }
}
