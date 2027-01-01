// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
using System;
using System.Linq;
using Il2CppInterop.Runtime.Injection;
using RedLoader;
using Sons.Crafting;
using Sons.Inventory;
using Sons.Items.Core;
using SonsSdk;
using TheForest.Utils;
using UnityEngine;
namespace Agricultura;

internal static class Azada
{
    internal const int Id = 21701;
    internal const int Hacha = 431;
    private const int Garrote = 477, Palo = 392, Piedra = 476, Cuerda = 403;    // golpea como el hacha de bombero; en la mesa se arma como el garrote
    internal static ItemData Datos;
    private static GameObject _guardado;
    private static IntPtr _armada;

    internal static int Tengo()
    {
        try
        {
            return LocalPlayer.Inventory != null ? LocalPlayer.Inventory.AmountOf(Id) : -1;
        }
        catch
        {
            return -2;
        }
    }

    internal static bool Registrar()
    {
        if (ItemDatabaseManager._instance == null
            || ItemDatabaseManager._itemsCache == null
            || ItemDatabaseManager._itemsCache.Count == 0)
            return false;
        if (Datos != null && ItemTools.IsItemRegistered(Id)) return true;
        if (_guardado == null)
        {
            ClassInjector.RegisterTypeInIl2Cpp<AzadaVista>();
            _guardado = new GameObject("AgriculturaGuardado");
            _guardado.SetActive(false);
            UnityEngine.Object.DontDestroyOnLoad(_guardado);
            _guardado.hideFlags = HideFlags.HideAndDontSave;
            Datos = UnityEngine.Object.Instantiate(ItemDatabaseManager.ItemById(Hacha));
            Datos.name = "AzadaDePiedra";
            Datos.hideFlags = HideFlags.DontUnloadUnusedAsset;
            Datos._id = Id;
            Datos._name = "AzadaDePiedra";
            Datos._editorName = "AzadaDePiedra";
            Datos._maxAmount = 1;
            Datos._hasFirstLook = false;
            Datos._playFirstLookAtBeforeEveryEquip = false;
            Datos._type = Datos._type | Sons.Items.Core.Types.Craftable;
            var u = Datos._uiData;
            u._itemId = Id;
            u._title = Comun.Idioma.T("Azada de piedra", "Stone hoe");
            u._titlePlural = Comun.Idioma.T("Azadas de piedra", "Stone hoes");
            u._translationKey = "AZADA_DE_PIEDRA";
            u._description = Comun.Idioma.T("Para preparar la tierra.", "For tilling the soil.");
            Dibujo.Iconos(u, "icono_azada");
            Datos._heldPrefab = Copia(ItemDatabaseManager.ItemById(Hacha)._heldPrefab);
            Datos._pickupPrefab = Copia(ItemDatabaseManager.ItemById(Hacha)._pickupPrefab);
            var p = Datos._pickupPrefab.GetComponent<Sons.Gameplay.PickUp>();
            p._itemId = Id;
            Dibujo.Letreros(Datos._pickupPrefab, u);
            Red.Suelto(Datos._pickupPrefab, Id);
            var h = Datos._heldPrefab.GetComponent<TheForest.Items.Inventory.HeldItemIdentifier>();
            if (h != null)
                h._itemId = Id;
        }
        ItemTools.RegisterItem(Datos, true);
        Objetos.Plural(Datos, "Azadas de piedra");
        return true;
    }

    /// <summary>Copia apagada de una pieza del juego, con nuestra vista puesta.</summary>
    private static Transform Copia(Transform t)
    {
        var c = UnityEngine.Object.Instantiate(t.gameObject, _guardado.transform);
        c.name = "Azada_" + t.name;
        Vestir(c);
        return c.transform;
    }

    private static void Vestir(GameObject g)
    {
        foreach (var r in g.GetComponentsInChildren<ItemRenderable>(true))
        {
            r._itemId = Id;
            if (r.GetComponent<AzadaVista>() == null)
                r.gameObject.AddComponent<AzadaVista>();
        }
        foreach (var l in g.GetComponentsInChildren<ItemLocatorTag>(true))
        {
            l._itemId = Id;
            l._name = "AzadaDePiedra";
        }
    }

    /// <summary>Mochila, resultado, mano y receta. Se repite en cada partida, porque el jugador es nuevo, y va ANTES de cargar para que la partida encuentre el objeto.</summary>
    internal static void EnElMundo(string cuando)
    {
#if PRUEBA
        if (System.IO.File.Exists(System.IO.Path.Combine(Application.dataPath, "..", "UserData", "Agro_SinAzada.txt")))
        {
            RLog.Msg("[Agro] sin azada (prueba de quitar el mod)");
            return;
        }
#endif
        try
        {
            var inv = LocalPlayer.Inventory;
            if (inv == null || LocalPlayer.Transform == null || _armada == LocalPlayer.Transform.Pointer)
                return;
            if (!Vale())
            {
                RLog.Msg("[Agro] partida sin huerto: no hago nada");
                return;
            }
            if (!Registrar())
            {
                RLog.Msg($"[Agro] todavía no hay base de objetos ({cuando})");
                return;
            }
            _armada = LocalPlayer.Transform.Pointer;
            var fab = GameState.CraftingSystem;
            Transform y = LocalPlayer.Transform.Find("InventorySystem");
            var g = Buscar<InventoryLayoutItemGroup>(y, x => x._itemId == Hacha);
            var m = Clonar(g.gameObject).GetComponent<InventoryLayoutItemGroup>();
            m._itemId = Id;
            m._itemData = Datos;
            m._startDisabled = false;
            m.gameObject.SetActive(true);
            m.transform.SetParent(g.transform.parent, false);
            m.transform.localPosition = Sitio;
            m.transform.localEulerAngles = Giro;
            var r = Buscar<CraftingResultLayoutItemGroup>(y, x => x._itemId == Garrote);
            var n = Clonar(r.gameObject).GetComponent<CraftingResultLayoutItemGroup>();
            n._itemId = Id;
            n._itemData = Datos;
            n.transform.SetParent(r.transform.parent, false);
            var ip = inv.InventoryProps;
            Transform mano = null;
            for (int i = 0; i < ip._propDefinitions.Count; i++)
                if (ip._propDefinitions[i]._itemId == Hacha)
                    mano = ip._propDefinitions[i]._heldLocator;
            ip._propDefinitions.Add(new Sons.Player.InventoryProps.PropDefinition { _heldLocator = mano, _itemId = Id });
            var b = fab._recipeDatabase._recipes;
            bool ya = false;
            for (int i = 0; i < b.Count; i++)
            {
                var q = b[i]._resultingItems;
                if (q != null && q.Count > 0 && q[0].Id == Id)
                    ya = true;
            }
            if (!ya)
                new ItemTools.RecipeBuilder().AddIngredient(Palo, 2).AddIngredient(Piedra, 1).AddIngredient(Cuerda, 1).AddResult(Id).Animation(ItemTools.CraftAnimations.CraftedClub).BuildAndAdd();
            var h = new HarmonyLib.Harmony("agricultura.azada");
            if (!_parche)
            {
                _parche = true;
                foreach (var n2 in new[] { "OnAttackStart", "OnGroundAttackStart", "OnTreeChopStart" })
                    h.Patch(HarmonyLib.AccessTools.Method(typeof(Sons.Weapon.GenericMeleeWeaponController), n2), postfix: new HarmonyLib.HarmonyMethod(typeof(Azada), nameof(Golpe)));
            }
            bool manta = Casilla(Id, .86f, .27f);
            Objetos.EnElMundo();
            Arepa.EnElMundo();
            Recetas.EnElMundo();
            Latas.EnElMundo();
            Barras.Poner();
            Accesos.EnElMundo();
            Objetos.AlInstante(Id, Objetos.Bolsa, Objetos.Regadera, Objetos.Panela, Objetos.Medidor, Objetos.Rociador, Arepa.Id);
            RLog.Msg($"[Agro] azada puesta en el mundo ({cuando}); mano {mano?.name}; receta {(ya ? "ya estaba" : "nueva")}; manta extra {(manta ? "sí" : "no")}");
        }
        catch (Exception ex) { RLog.Error("[Agro] en el mundo: " + ex); }
    }

    /// <summary>Pide una casilla en la manta extra, si ese mod está puesto. El manifiesto ya lo exige: sin la manta, la cámara no alcanza a la azada.</summary>
    internal static bool Casilla(int id, float ancho, float fondo)
    {
        try
        {
            var m = AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(a => a.GetName().Name == "ExtraMat")?.GetType("ExtraMat.Mat")?.GetMethod("Reserve");
            return m != null && (bool)m.Invoke(null, new object[] { id, "Agricultura", ancho, fondo });
        }
        catch (Exception ex)
        {
            RLog.Error("[Agro] manta: " + ex.Message);
            return false;
        }
    }

    /// <summary>¿Hay huerto en esta partida? Sí en todas, menos en las que estén anotadas (su número de carpeta, una por línea) en UserData/Agricultura_NoUsar.txt. A un invitado no le toca decidirlo: eso lo decide quien aloja.</summary>
    internal static bool Vale() => _vale ??= Mirar();
    /// <summary>Se decide una vez al entrar y se recuerda hasta volver al menú: el juego olvida el número de la partida en cuanto termina de cargarla.</summary>
    private static bool? _vale;
    internal static void OtraPartida() => _vale = null;

    private static bool Mirar()
    {
        try
        {
            if (BoltNetwork.isClient)
                return true;
            var f = System.IO.Path.Combine(Application.dataPath, "..", "UserData", "Agricultura_NoUsar.txt");
            if (!System.IO.File.Exists(f))
                return true;
            uint yo = Sons.Gameplay.GameSetup.GameSetupManager.GetSelectedSaveId();
            foreach (var x in System.IO.File.ReadAllLines(f))
                if (uint.TryParse(x.Trim(), out uint n) && n == yo)
                {
                    RLog.Msg($"[Agro] partida {yo} anotada en Agricultura_NoUsar.txt: sin huerto");
                    return false;
                }
            return true;
        }
        catch (Exception ex)
        {
            RLog.Warning("[Agro] partidas sin huerto: " + ex.Message);
            return true;
        }
    }

    private static bool _parche;

    /// <summary>Un golpe con la azada: mira qué suelo hay delante y lo labra.</summary>
    public static void Golpe(Sons.Weapon.GenericMeleeWeaponController __instance)
    {
        try
        {
            if (__instance.GetItemId() != Id || !__instance.IsLocalPlayer())
                return;
            var y = LocalPlayer.Transform;
            bool hay = Physics.Raycast(y.position + Vector3.up * 1.5f + y.forward * 1.35f, Vector3.down, out var q, 4f, LayerMask.GetMask("Terrain"));
            if (hay) Huerto.Golpe(q.point, q.normal, y.eulerAngles.y);
#if PRUEBA
            RLog.Msg($"[Agro] golpe de azada: {(hay
                ? $"tierra {q.collider.name} en {q.point.ToString("F1")}, inclinación {Vector3.Angle(q.normal, Vector3.up):F0}"
                : "sin tierra delante")}");
#endif
        }
        catch (Exception ex) { RLog.Error("[Agro] golpe: " + ex.Message); }
    }

    // Acostada en el pasto, a la izquierda de donde se arrodilla el jugador: con la mochila llena es la única zona libre a la vista (x de -1,7 a -0,6 y z de -1,05 a 0,3).
    internal static Vector3 Sitio = new(-1.215f, .018f, .10f), Giro = new(358f, 274f, 359f);

    private static GameObject Clonar(GameObject g)
    {
        var c = UnityEngine.Object.Instantiate(g, _guardado.transform);
        c.name = "AzadaDePiedra_" + g.name;
        Vestir(c);
        return c;
    }

    private static T Buscar<T>(Transform y, Func<T, bool> si) where T : Component
    {
        foreach (var x in y.GetComponentsInChildren<T>(true))
            if (si(x))
                return x;
        throw new Exception("no encuentro " + typeof(T).Name);
    }
}
