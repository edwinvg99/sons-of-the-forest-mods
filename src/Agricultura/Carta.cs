// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// La lista de recetas de la olla se puede usar: se señala una (o se cambia con la rueda), clic, y el personaje echa todo lo que lleva y la pone a cocinar.
using System;
using System.Collections.Generic;
using RedLoader;
using Sons.Gameplay.Cooking;
using Sons.Gameplay.GrabBag;
using Sons.UI;
using TheForest.Utils;
using UnityEngine;
namespace Agricultura;

internal static class Carta
{
    private static bool _parche, _mal;
    private static CookingRecipe _elegida;
    private static HudGui _hud;
    private static readonly Queue<int> _echar = new();
    private static CookingRecipe _haciendo;
    private static int _van, _intentos;
    private static float _prox, _limite;
    private static readonly Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<Vector3> _esq = new(4);     // del juego: a un arreglo de C# no le llega lo que el juego escribe

    internal static void Poner()
    {
        if (_parche)
            return;
        _parche = true;
        var h = new HarmonyLib.Harmony("agricultura.carta");
        var t = typeof(CookingCog);
        h.Patch(HarmonyLib.AccessTools.Method(t, "OnMouseExit"), prefix: new HarmonyLib.HarmonyMethod(typeof(Carta), nameof(AlSalir)));
        h.Patch(HarmonyLib.AccessTools.Method(t, "OnInteract"), prefix: new HarmonyLib.HarmonyMethod(typeof(Carta), nameof(AlPulsar)));
    }

    private static CookingPot Olla(GrabBagController b)
    {
        var c = b != null ? b._cookingSurface : null;
        return c != null && c.HasCookingPot ? c.GetCookingPot : null;
    }

    private static HudGui Hud
    {
        get
        {
            if (_hud == null)
                foreach (var x in Resources.FindObjectsOfTypeAll<HudGui>())
                    if (x.gameObject.scene.IsValid())
                        _hud = x;
            return _hud;
        }
    }

    private static bool Abierta(HudGui h) =>
        h != null
        && h._cookingRecipeInfoView != null
        && h._cookingRecipeInfoView.gameObject.activeInHierarchy;

    internal static string Estado =>
        $"elegida {_elegida?.name} haciendo {_haciendo?.name} faltan {_echar.Count} suelta {_suelta != null} mal {_mal}";

    internal static Rect Caja(RectTransform r)
    {
        r.GetWorldCorners(_esq);
        var c = r.GetComponentInParent<Canvas>();
        var k = c != null && c.renderMode != RenderMode.ScreenSpaceOverlay ? c.worldCamera : null;
        var a = RectTransformUtility.WorldToScreenPoint(k, _esq[0]);
        var b = RectTransformUtility.WorldToScreenPoint(k, _esq[2]);
        return Rect.MinMaxRect(a.x, a.y, b.x, b.y);
    }

    /// <summary>La fila mide cero en el juego: lo que se ve son sus fondos.</summary>
    internal static Rect De(CookingRecipeView v)
    {
        Rect t = default;
        bool hay = false;
        var l = v._backgroundPanels;
        if (l != null)
            foreach (var x in l)
            {
                if (x == null)
                    continue;
                var c = Caja(x.rectTransform);
                if (c.width < 2 || c.height < 2)
                    continue;
                t = hay
                ? Rect.MinMaxRect(Mathf.Min(t.xMin, c.xMin), Mathf.Min(t.yMin, c.yMin), Mathf.Max(t.xMax, c.xMax), Mathf.Max(t.yMax, c.yMax))
                : c;
                hay = true;
            }
        return t;
    }

    // Con muchas recetas la lista se salía por debajo de la pantalla: se encoge lo justo y se deja con el borde de arriba donde estaba.
    private static int _filas = -1;
    private static Vector3 _pos0;
    private static float _esc0;
    internal static Rect Todo;

    private static void Ajustar(HudGui h)
    {
        var c = h._cookingRecipeInfoView;
        int n = 0;
        foreach (var v in h._cookingRecipeViews)
            if (v != null && v.gameObject.activeInHierarchy)
                n++;
        if (_filas < 0)
        {
            _filas = 0;
            _pos0 = c.position;
            _esc0 = c.localScale.x;
        }
        if (n != _filas)
        {
            c.position = _pos0;
            c.localScale = Vector3.one * _esc0;
            _filas = n;
            _prontoAjuste = Time.frameCount + 2;
        }
        if (_prontoAjuste == 0 || Time.frameCount < _prontoAjuste)
            return;
        _prontoAjuste = 0;
        Medir(h);
        float abajo = 14f * Screen.height / 1080f;
        if (Todo.height < 50 || Todo.yMin >= abajo)
            return;
        float arriba = Todo.yMax, der = Todo.xMax;
        c.localScale = Vector3.one * _esc0 * ((arriba - abajo) / Todo.height);
        Medir(h);
        var esc = c.GetComponentInParent<Canvas>();
        var d = new Vector3(der - Todo.xMax, arriba - Todo.yMax, 0);
        if (esc != null && esc.renderMode != RenderMode.ScreenSpaceOverlay && esc.worldCamera != null)
        {
            var k = esc.worldCamera;
            var q = k.WorldToScreenPoint(c.position);
            c.position = k.ScreenToWorldPoint(q + d);
        }
        else
            c.position += d;
        Medir(h);
    }

    private static int _prontoAjuste;

    private static void Medir(HudGui h)
    {
        bool hay = false;
        Todo = default;
        foreach (var v in h._cookingRecipeViews)
        {
            if (v == null || !v.gameObject.activeInHierarchy)
                continue;
            var x = De(v);
            if (x.height < 1)
                continue;
            Todo = hay
            ? Rect.MinMaxRect(Mathf.Min(Todo.xMin, x.xMin), Mathf.Min(Todo.yMin, x.yMin), Mathf.Max(Todo.xMax, x.xMax), Mathf.Max(Todo.yMax, x.yMax))
            : x;
            hay = true;
        }
    }

    private static void Pintar(CookingRecipeView v, bool si)
    {
        var c = si ? new Color(.36f, .41f, .86f, .92f) : v.GetPanelColor(v.IsCraftable, false);
        if (v._backgroundPanels != null)
            foreach (var x in v._backgroundPanels)
                if (x != null)
                    x.color = c;
        if (v._selectedGameObject != null && v._selectedGameObject.activeSelf != si)
            v._selectedGameObject.SetActive(si);
    }

    private static CookingRecipe _pintada;
    private static CartaVista _vista;

    private static void Ayuda(bool si)
    {
        if (_vista == null)
        {
            if (!si)
                return;
            Il2CppInterop.Runtime.Injection.ClassInjector.RegisterTypeInIl2Cpp<CartaVista>();
            var g = new GameObject("AgroCarta");
            UnityEngine.Object.DontDestroyOnLoad(g);
            g.hideFlags = HideFlags.HideAndDontSave;
            _vista = g.AddComponent<CartaVista>();
            _vista.useGUILayout = false;
        }
        if (_vista.enabled != si)
            _vista.enabled = si;
    }

    private static Vector2 Raton(GrabBagController b) => b._mouseScreenPosition;

    /// <summary>Con el cursor sobre la lista, la tuerca sigue «señalada» y la lista no se cierra.</summary>
    public static bool AlSalir(CookingCog __instance)
    {
        try
        {
            var b = Objetos.BolsaDelFuego;
            var h = _hud;
            if (_mal || b == null || !Abierta(h) || Olla(b)?._cookingCog != __instance)
                return true;
            if (Fila(h, Raton(b)) != null)
            {
                _suelta = __instance;
                return false;
            }
        }
        catch (Exception ex)
        {
            Mal(ex);
        }
        return true;
    }
#if PRUEBA
    internal static void Elegir(string n)
    {
        foreach (var v in Hud._cookingRecipeViews)
            if (v != null && v.gameObject.activeInHierarchy && v._recipe?.name == n)
                _elegida = v._recipe;
    }
#endif
    private static CookingCog _suelta;

    private static CookingRecipeView Fila(HudGui h, Vector2 p)
    {
        foreach (var v in h._cookingRecipeViews)
            if (v != null && v.gameObject.activeInHierarchy && De(v).Contains(p))
                return v;
        return null;
    }

    /// <summary>El clic en la tuerca o en la lista. Si a la receta elegida le falta algo en la olla, se echa; si no, sigue el clic del juego.</summary>
    public static bool AlPulsar(CookingCog __instance)
    {
        try
        {
            if (_mal)
                return true;
            if (_haciendo != null)
                return false;
            var b = Objetos.BolsaDelFuego;
            var o = Olla(b);
            if (o == null || o._cookingCog != __instance || _elegida == null || o.IsCooking)
                return true;
            var en = Fila(_hud, Raton(b));
            if (en != null && !en.IsCraftable)
                return false;
            if (_suelta != null && en == null)
                return true;
            return !Empezar(b, o, _elegida);
        }
        catch (Exception ex)
        {
            Mal(ex);
            return true;
        }
    }

    internal static bool Empezar(GrabBagController b, CookingPot o, CookingRecipe r)
    {
        if (r._ingredients == null || r._ingredients.Count == 0)
            return false;
        var hay = new Dictionary<int, int>();
        int dentro = 0;
        if (o._ingredients != null)
            foreach (var i in o._ingredients)
            {
                hay[i.ItemId] = hay.GetValueOrDefault(i.ItemId) + i.Count + 1;
                dentro += i.Count + 1;
            }     // la olla cuenta desde cero: una papa es «0»
        int sirve = 0;
        foreach (var i in r._ingredients)
            sirve += Math.Min(i.Count, hay.GetValueOrDefault(i.ItemId));
        if (dentro > sirve)
        {
            o.ReturnAllIngredientsToPlayer();
            o.UpdateRecipes();
            hay.Clear();
        }     // había otra cosa: vuelve a la mochila
        _echar.Clear();
        foreach (var i in r._ingredients)
        {
            int falta = i.Count - hay.GetValueOrDefault(i.ItemId);
            if (falta > LocalPlayer.Inventory.AmountOf(i.ItemId))
            {
                _echar.Clear();
                return false;
            }
            for (int k = 0; k < falta; k++)
                _echar.Enqueue(i.ItemId);
        }
        _haciendo = r;
        _van = -1;
        _intentos = 0;
        _prox = 0;
        _limite = Time.unscaledTime + 4f + _echar.Count * 2.5f;
        return true;
    }

    /// <summary>Cada cuadro, solo con la bolsa del fuego abierta.</summary>
    internal static void Paso(GrabBagController b)
    {
        if (_mal) return;
        try
        {
            var o = Olla(b);
            if (o == null)
            {
                Fuera();
                return;
            }
            if (_haciendo != null)
            {
                Echar(b, o);
                return;
            }
            var h = Hud;
            if (!Abierta(h))
            {
                _elegida = _pintada = null;
                Ayuda(false);
                if (_suelta != null)
                {
                    var s = _suelta;
                    _suelta = null;
                    s.OnMouseExit();
                }
                return;
            }
            Ajustar(h);
            Ayuda(true);
            var p = Raton(b);
            if (_suelta != null && Fila(h, p) == null && !SobreTuerca(_suelta, p))
            {
                var s = _suelta;
                _suelta = null;
                s.OnMouseExit();
                return;
            }
            var l = new List<CookingRecipeView>();
            foreach (var v in h._cookingRecipeViews)
                if (v != null && v.gameObject.activeInHierarchy && v.IsCraftable && v._recipe != null)
                    l.Add(v);
            if (l.Count == 0)
            {
                _elegida = null;
                return;
            }
            var en = Fila(h, p);
            if (en != null && en != _antes)
            {
                _antes = en;
                if (en.IsCraftable)
                    _elegida = en._recipe;
            }
            else if (en == null)
                _antes = null;
            float r = Input.mouseScrollDelta.y;
            if (r != 0)
            {
                int i = l.FindIndex(v => v._recipe == _elegida);
                i = i < 0 ? 0 : (i + (r < 0 ? 1 : l.Count - 1)) % l.Count;
                _elegida = l[i]._recipe;
            }
            if (_elegida != _pintada)
            {
                if (_elegida != null && _pintada != null)
                    Huerto.Sonar(Toque, LocalPlayer.Transform.position);
                _pintada = _elegida;
                foreach (var v in h._cookingRecipeViews)
                    if (v != null && v.gameObject.activeInHierarchy)
                        Pintar(v, v._recipe == _elegida);
            }
        }
        catch (Exception ex) { Mal(ex); }
    }

    private const string Toque = "event:/SotF Events/player sounds/ElectricGrid/Electric_LightSwitch";
    private static CookingRecipeView _antes;

    private static bool SobreTuerca(CookingCog c, Vector2 p)
    {
        var k = Camera.main;
        if (k == null)
            return false;
        var col = c.GetComponentInChildren<Collider>();
        return col != null && col.Raycast(k.ScreenPointToRay(p), out _, 6f);
    }

    private static void Echar(GrabBagController b, CookingPot o)
    {
        float t = Time.unscaledTime;
        if (t > _limite || o.IsCooking)
        {
            Fuera();
            return;
        }
        if (t < _prox)
            return;
        int dentro = 0;
        if (o._ingredients != null)
            foreach (var x in o._ingredients)
                dentro += x.Count + 1;
        if (_van >= 0 && dentro <= _van)
        {
            if (++_intentos > 25)
                Fuera();
            _prox = t + .1f;
            return;
        }     // el anterior todavía va por el aire
        if (_echar.Count == 0)
        {
            var r = _haciendo;
            _prox = t + .35f;
            if (_van != -2)
            {
                _van = -2;
                return;
            }
            o.UpdateRecipes();
            _haciendo = null;
            if (o.BestCompleteRecipe != null && o.BestCompleteRecipe._hashId == r._hashId)
                o.BeginCooking();
            return;
        }
        // se lanza la pieza que está sobre la lona, igual que con un clic; si está en otra hoja, primero se pasa a ella
        if (!b.IsItemIdle() || !o.IsItemIdle || b._itemInstanceToToss != null)
        {
            _prox = t + .05f;
            return;
        }
        int id = _echar.Peek();
        GrabBagController.GrabBagCategoryGroup h = null;
        GrabBagLayoutItemGroup g = null;
        var valen = b._cookingSurface.GetValidGrabBagCategories();
        foreach (var x in b._categoryGroups)
        {
            if (x._categoryType != Objetos.Hoja && (valen == null || !valen.Contains(x._categoryType)))
                continue;
            foreach (var y in x._layoutItemGroups)
                if (y != null && y._itemId == id)
                {
                    h = x;
                    g = y;
                    break;
                }
            if (g != null)
                break;
        }
        if (g == null)
        {
            Fuera();
            return;
        }
        if (b._activeCategory != h._categoryType)
        {
            Objetos.Directo = true;
            try
            {
                b.SetActiveCategory(h._categoryType);
            }
            finally
            {
                Objetos.Directo = false;
            }
            _prox = t + .3f;
            return;
        }
        foreach (var l in g._layoutItems)
        {
            if (l == null
            || !l.gameObject.activeInHierarchy
            || l.ItemInstance == null
            || l.ItemInstance._itemID != id)
                continue;
            if (l.ItemInstance.ItemObject == null)
                l.SetItemInstance(l.ItemInstance);
            if (l.ItemInstance.ItemObject == null)
                l.ItemInstance.ItemObject = l.gameObject;     // tras lanzar una, la siguiente queda sin su pieza
            try
            {
                g.OnItemInteraction.Invoke(l.ItemInstance, false, 1);
            }
            catch (Exception ex)
            {
                _prox = t + .15f;
                if (++_intentos > 12)
                {
                    RLog.Warning("[Agro] receta, al echar: " + ex.Message.Split('\n')[0]);
                    Fuera();
                }
                return;
            }     // la pieza aún se está acomodando: se intenta otra vez
            _echar.Dequeue();
            _van = dentro;
            _intentos = 0;
            _prox = t + .15f;
            return;
        }
        _prox = t + .15f;
        if (++_intentos > 12) Fuera();
    }

    private static void Fuera()
    {
        Ayuda(false);
        _pintada = null;
        _haciendo = null;
        _echar.Clear();
        _elegida = null;
        _suelta = null;
    }

    private static void Mal(Exception ex)
    {
        _mal = true;
        Fuera();
        RLog.Warning("[Agro] lista de recetas: " + ex);
    }
}
/// <summary>El renglón de ayuda encima de la lista.</summary>
public class CartaVista : MonoBehaviour
{
    public CartaVista(IntPtr p) : base(p) { }
    private static GUIStyle _e;

    private void OnGUI()
    {
        if (Event.current.type != EventType.Repaint || !Comun.EnPantalla.Si)
            return;
        float k = Screen.height / 1080f;
        _e ??= new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
        _e.fontSize = Mathf.RoundToInt(18 * k);
        var t = Carta.Todo;
        if (t.width < 10)
            return;
        var r = new Rect(t.xMin, Mathf.Max(2, Screen.height - t.yMax - 34 * k), t.width, 32 * k);
        Comun.Lienzo.Caja(r, new Color(.10f, .12f, .24f, .92f));
        Comun.Lienzo.DiS(r, Comun.Idioma.T("Elige con el cursor o la rueda. Clic: echar todo y cocinar", "Point or scroll to choose. Click: add everything and cook"), _e, Color.white);
    }
}
