// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// Las hojas nuevas del libro de planos. Van al final, en pestañas propias con su icono: cada mod con varias hojas tiene la suya y los de una o dos comparten otra. Así las pestañas del juego quedan como vienen.
using System;
using System.Collections.Generic;
using HarmonyLib;
using RedLoader;
using Sons.Crafting;
using Sons.Crafting.Structures;
using Sons.Weapon;
using SonsSdk;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
namespace Comun;

internal static class Libro
{
    // La clave del título dice de qué mod es la hoja: así cualquiera de los mods arma las pestañas de todos, aunque cada uno venga compilado aparte.
    private const string Mio = "EDWINGG_HOJA_", Marca = "Mod_";
    private const int Grande = 3;
    private static string _pre;
    internal static string Clave(string pre) =>
        Mio + pre;
    private static BlueprintBookController Molde =>
    ItemTools.GetHeldPrefab(552).GetComponent<BlueprintBookController>();

    private static string De(BlueprintBookPageData h)
    {
        var s = h._pageTitleLocalizationId ?? "";
        return s.StartsWith(Mio) ? s[Mio.Length..].Split('~')[0] : null;
    }     // detrás de «~», otro título dentro de la misma sección

    private static int Cuantas(Il2CppSystem.Collections.Generic.List<BlueprintBookPageData> h, string de)
    {
        int n = 0;
        for (int i = 0; i < h.Count; i++)
            if (De(h[i]) == de)
                n++;
        return n;
    }

    /// <summary>Una vez por sesión. Los grandes van antes que los pequeños, para que los pequeños queden seguidos.</summary>
    internal static void Poner(string pre, List<(StructureRecipe Arriba, StructureRecipe Abajo, Texture2D Foto)> hojas, Action textos, Func<int, string> titulo = null)
    {
        _pre = pre;
        _textos = textos;
        _idioma = Idioma.Codigo;
        var h = Molde._pages._pages;
        int en = h.Count;
        if (hojas.Count >= Grande)
            for (int i = 0; i < h.Count; i++)
                if (De(h[i]) is { } d && Cuantas(h, d) < Grande)
                {
                    en = i;
                    break;
                }
        for (int i = 0; i < hojas.Count; i++)
            h.Insert(en + i, new BlueprintBookPageData { _topRecipe = hojas[i].Arriba, _bottomRecipe = hojas[i].Abajo, _pageTitleLocalizationId = Clave(pre) + titulo?.Invoke(i), _pageImage = hojas[i].Foto });
        new HarmonyLib.Harmony(pre + ".libro").Patch(AccessTools.Method(typeof(BlueprintBookController), nameof(BlueprintBookController.Initialize)), prefix: new HarmonyMethod(typeof(Libro), nameof(AlSacar)) { priority = Priority.First });
        new HarmonyLib.Harmony(pre + ".libro").Patch(AccessTools.Method(typeof(BlueprintBookController), nameof(BlueprintBookController.Update)), postfix: new HarmonyMethod(typeof(Libro), nameof(Recoge)));
    }

    // ---------- para qué sirve cada cosa ----------
    // Cada mod apunta lo suyo por el número del plano, y uno solo lo escribe en la hoja: dos renglones debajo de cada dibujo, en el idioma del juego.
    private const string Dichos = "edwingg.libro.para", Escribe = "edwingg.libro.escribe";

    private static Dictionary<int, Func<string>> Para
    {
        get
        {
            var d = AppDomain.CurrentDomain;
            if (d.GetData(Dichos) is not Dictionary<int, Func<string>> l)
                d.SetData(Dichos, l = new());
            return l;
        }
    }

    internal static void Dice(int plano, Func<string> para) => Para[plano] = para;

    // Cada jugador que saca su libro tiene uno en este PC. Lo de cada libro va aparte: con uno solo para todos, dos libros abiertos a la vez se quitaban el puesto, el texto se escribía encima en cada cuadro y las lengüetas quedaban cerradas.
    private sealed class Abierto
    {
        internal BlueprintBookController B;
        internal bool Mio;
        internal readonly TextMeshProUGUI[] Dice = new TextMeshProUGUI[2];
        internal int Hoja = -1;
        internal string Idioma;
        internal readonly List<(int De, int A, List<Transform> Hojas)> Hojas = new();
    }

    private static readonly List<Abierto> _libros = new();

    private static Abierto El(BlueprintBookController b)
    {
        for (int i = 0; i < _libros.Count; i++)
            if (_libros[i].B != null && _libros[i].B.Pointer == b.Pointer)
                return _libros[i];
        _libros.RemoveAll(x => x.B == null);
        var y = TheForest.Utils.LocalPlayer.Transform;
        var e = new Abierto { B = b, Mio = y != null && b.transform.root == y.root };
        _libros.Add(e);
        return e;
    }

    private static bool _diceMal;

    private static void Decir(BlueprintBookController b, Abierto e)
    {
        if (_diceMal)
            return;
        var d = AppDomain.CurrentDomain;
        if (d.GetData(Escribe) is not string y)
            d.SetData(Escribe, y = _pre);
        if (y != _pre)
            return;
        int p = b._currentPageIndex;
        var dice = e.Dice;
        if (e.Hoja == p && dice[0] != null)
            return;
        try
        {
            var a = b._topBlueprintName;
            var c = b._bottomBlueprintName;
            if (a == null || c == null || p < 0 || p >= b._pages._pages.Count)
                return;
            if (dice[0] == null)
                for (int i = 0; i < 2; i++)
                {
                    var de = i == 0 ? a : c;
                    var g = UnityEngine.Object.Instantiate(de.gameObject, de.transform.parent);
                    g.name = "Mod_para" + i;
                    dice[i] = g.GetComponent<TextMeshProUGUI>();
                    foreach (var o in g.GetComponents<MonoBehaviour>())
                        if (o.TryCast<TMP_Text>() == null)
                            o.enabled = false;
                }
            e.Hoja = p;
            var h = b._pages._pages[p];
            for (int i = 0; i < 2; i++)
            {
                var r = i == 0 ? h._topRecipe : h._bottomRecipe;
                string s = r != null && Para.TryGetValue(r._id, out var f) ? f() : null;
                dice[i].gameObject.SetActive(!string.IsNullOrEmpty(s));
                if (!string.IsNullOrEmpty(s))
                {
                    bool an = s[0] == '|';
                    Acomodar(dice[i], i == 0 ? a : c, a.rectTransform, c.rectTransform, i == 1 ? Dos : h._bottomRecipe == null ? Sola : Uno, an);
                    dice[i].text = an ? s[1..] : s;
                }
            }
        }
        catch (Exception ex)
        {
            _diceMal = true;
            RLog.Warning($"[{_pre}] para qué sirve: {ex}");
        }
    }

    // Todo sale de la distancia entre los dos nombres («paso»), así cae bien aunque el juego cambie el tamaño de la hoja: dónde empieza bajo cada dibujo, cuánto baja, los bordes de la hoja y la letra.
    // Un texto que empieza por «|» es angosto: cabe bajo el dibujo, cuando la columna de materiales llega hasta abajo. Con la hoja para una sola cosa hay sitio de sobra y baja un poco.
    private const float Uno = .850f, Dos = .925f, Sola = .96f, Alto = .125f, Izq = .60f, Der = .90f, Angosto = .10f, Letra = .78f;
    private static float _enMano = -9;
    internal static bool EnMano =>
    Time.unscaledTime - _enMano < .15f;

    private static void Acomodar(TextMeshProUGUI t, TextMeshProUGUI de, RectTransform a, RectTransform c, float baja, bool angosto)
    {
        var q = t.rectTransform;
        var o = de.rectTransform;
        q.localPosition = o.localPosition;
        q.localRotation = o.localRotation;
        q.localScale = o.localScale;
        float paso = Mathf.Abs(a.localPosition.y - c.localPosition.y) / Mathf.Max(.0001f, o.localScale.y), an = q.rect.width / 2, al = q.rect.height / 2;
        t.margin = new Vector4(an - paso * Izq, al + paso * baja, an - paso * (angosto ? Angosto : Der), al - paso * (baja + (baja == Sola ? Alto * 2 : Alto)));
        t.enableAutoSizing = true;
        t.fontSizeMax = de.fontSize * Letra;
        t.fontSizeMin = t.fontSizeMax * .85f;
        t.enableWordWrapping = true;
        t.fontStyle = FontStyles.Normal;
        t.alignment = TextAlignmentOptions.TopLeft;
        t.lineSpacing = -14;
        t.characterSpacing = 0;
        t.raycastTarget = false;
    }

    private static Action _textos;
    private static string _idioma;
    private static float _mira;

    /// <summary>Si cambiaron el idioma con la partida abierta, los nombres de las hojas se escriben otra vez.</summary>
    private static bool Traducir()
    {
        try
        {
            if (Idioma.Codigo is not { } id || id == _idioma)
                return false;
            _idioma = id;
            _textos?.Invoke();
            return true;
        }
        catch
        {
            return false;
        }
    }

    private const float Abierta = -.016f, Cerrada = -.010f;

    /// <summary>El juego abre y recoge las lengüetas con una animación que solo conoce las suyas. Las nuestras se mueven aquí, y solo con el libro en la mano.</summary>
    private static void Recoge(BlueprintBookController __instance)
    {
        var e = El(__instance);
        if (!e.Mio)
            return;
        _enMano = Time.unscaledTime;
        if (Time.unscaledTime > _mira)
        {
            _mira = Time.unscaledTime + 1f;
            if (Traducir())
                __instance.UpdatePageLocalization();
            if (Idioma.Codigo != e.Idioma)
            {
                e.Idioma = Idioma.Codigo;
                e.Hoja = -1;
            }
        }
        Decir(__instance, e);
        if (e.Hojas.Count == 0) return;
        int p = __instance._currentPageIndex;
        float k = Time.unscaledDeltaTime * .04f;
        foreach (var (de, a, l) in e.Hojas)
        {
            float x = p >= de && p <= a ? Abierta : Cerrada;
            foreach (var t in l)
            {
                if (t == null)
                {
                    e.Hojas.Clear();
                    return;
                }
                var v = t.localPosition;
                if (v.x == x)
                    continue;
                v.x = Mathf.MoveTowards(v.x, x, k);
                t.localPosition = v;
            }
        }
    }

    /// <summary>El juego apunta por número de hoja qué dibujos lleva cada hoja de notas. Si otro mod pone hojas antes, esos números quedan viejos: apagaban los nombres de otras hojas y las notas salían vacías.</summary>
    private static void Notas(BlueprintBookController libro)
    {
        var o = libro._pageObjectsList;
        var h = libro._pages._pages;
        if (o == null || o.Count == 0)
            return;
        int va = -1, son = 0, esta = int.MaxValue;
        for (int i = 0; i < h.Count; i++)
            if (h[i]._pageTitleLocalizationId == "BLUEPRINT_PAGE_NOTES")
            {
                if (va < 0)
                    va = i;
                son++;
            }
        for (int i = 0; i < o.Count; i++)
            esta = Math.Min(esta, o[i]._pageIndex);
        if (va < 0 || son != o.Count || esta == va)
            return;
        for (int i = 0; i < o.Count; i++)
            o[i]._pageIndex += va - esta;
    }

    /// <summary>Cada libro que se saca es una copia nueva: aquí se le hacen las pestañas. Lo hace el primero de los mods que llegue y los demás ya las encuentran.</summary>
    private static void AlSacar(BlueprintBookController __instance)
    {
        try
        {
            Traducir();
            var l = __instance._tabs;
            var h = __instance._pages._pages;
            if (l == null)
                return;
            for (int i = 0; i < l.Count; i++)
                if (l[i] != null && l[i].name.StartsWith(Marca))
                    return;
            Notas(__instance);
            Ajenas(l, h);
            HeldBookInteraction molde = null, hoja = null;
            for (int i = 0; i < l.Count; i++)
                if (l[i] != null && l[i]._rootTab == null && (molde == null || l[i].name == "Tab_Utility"))
                    molde = l[i];
            if (molde == null)
                return;
            for (int i = 0; i < l.Count; i++)
                if (l[i] != null && l[i]._rootTab != null && Suelta(l[i]))
                {
                    hoja = l[i];
                    if (hoja._rootTab.name == molde.name)
                        break;
                }
            if (hoja == null)
                return;
            var chicos = new HashSet<string>();
            for (int p = 0; p < h.Count; p++)
                if (De(h[p]) is { } d && Cuantas(h, d) < Grande)
                    chicos.Add(d);
            string va = null;
            HeldBookInteraction raiz = null, ult = null;
            int c = 0;
            Color col = default;
            List<Transform> suyas = null;
            var mias = El(__instance).Hojas;
            mias.Clear();
            var puesto = molde.transform.parent;
            for (int p = 0; p < h.Count; p++)
            {
                var d = De(h[p]);
                if (d == null && (va == null || Tiene(l, p)))
                    continue;     // una hoja de otro mod detrás de las nuestras y sin lengüeta: se queda en la sección anterior. Sin lengüeta, el juego falla en cada cuadro al pararse en ella
                bool chico = d != null && chicos.Contains(d);
                string sec = d == null ? va : chico ? "Varios" : d;
                if (d == null)
                    mias[^1] = (mias[^1].De, p, suyas);
                if (sec != va)
                {
                    va = sec;
                    col = Tonos[c++ % Tonos.Length];
                    raiz = ult = Copia(molde, puesto, Marca + sec, null, p, col);
                    raiz.transform.SetAsLastSibling();
                    Dibujo(raiz, Iconos.De(chico && chicos.Count > 1 ? "_mod" : d));
                    __instance._categoryStartingPage.Add(p);
                    suyas = new();
                    int fin = p;
                    while (fin + 1 < h.Count && De(h[fin + 1]) is { } o && (chico ? chicos.Contains(o) : o == d))
                        fin++;
                    mias.Add((p, fin, suyas));
                }
                else
                {
                    var n = Copia(hoja, ult.transform.Find("AnimRoot"), Marca + sec + "_" + (p - raiz.GetTabPageIndex() + 1), raiz, p, col);
                    var x = n.GetComponentInChildren<TextMeshProUGUI>(true);
                    if (x != null)
                    {
                        int nu = p - raiz.GetTabPageIndex() + 1;
                        x.text = nu.ToString();
                        x.enableWordWrapping = false;
                        if (nu > 9)
                        {
                            x.enableAutoSizing = false;
                            x.fontSize *= .72f;
                        }
                    }
                    Caja(ult, molde);
                    Caja(n, hoja);
                    ult = n;
                    suyas.Add(n.transform);
                    var v = n.transform.localPosition;
                    v.x = Cerrada;
                    n.transform.localPosition = v;
                }
                l.Insert(Math.Min(p, l.Count), ult);
            }
            Cabe(puesto);
        }
        catch (Exception ex) { RLog.Warning($"[{_pre}] libro: {ex}"); }
    }

    /// <summary>La copia trae el avisador del mouse de la original, pero sin nadie escuchándolo: ni efecto al pasar ni clic. Sin él, el juego le pone uno nuevo y bien conectado al prenderla.</summary>
    private static void Oye(HeldBookInteraction t)
    {
        var g = t.gameObject;
        g.SetActive(false);
        foreach (var p in g.GetComponents<Endnight.Utilities.MouseEventsProxy>())
            UnityEngine.Object.DestroyImmediate(p);
        t._mouseEventsProxy = null;
        g.SetActive(true);
    }

    // En el juego solo la última lengüeta tiene la caja ancha; las demás llevan una angosta para que el cursor alcance cada número.
    private static void Caja(HeldBookInteraction t, HeldBookInteraction de)
    {
        var a = t.GetComponent<BoxCollider>();
        var b = de.GetComponent<BoxCollider>();
        if (a == null || b == null)
            return;
        a.size = b.size;
        a.center = b.center;
    }

    private static readonly Color[] Tonos = { new(.16f, .30f, .62f), new(.34f, .22f, .62f), new(.10f, .42f, .52f), new(.48f, .20f, .50f), new(.20f, .24f, .46f) };

    private static bool Suelta(HeldBookInteraction t)
    {
        var a = t.transform.Find("AnimRoot");
        if (a == null)
            return false;
        for (int i = 0; i < a.childCount; i++)
            if (a.GetChild(i).GetComponent<HeldBookInteraction>() != null)
                return false;
        return true;
    }

    private static HeldBookInteraction Copia(HeldBookInteraction de, Transform en, string nombre, HeldBookInteraction raiz, int hoja, Color c)
    {
        var g = UnityEngine.Object.Instantiate(de.gameObject, en);
        g.name = nombre;
        var t = g.transform;
        t.localPosition = de.transform.localPosition;
        t.localRotation = de.transform.localRotation;
        t.localScale = de.transform.localScale;
        var a = t.Find("AnimRoot");
        for (int i = a.childCount - 1; i >= 0; i--)
            if (a.GetChild(i).GetComponent<HeldBookInteraction>() != null)
                UnityEngine.Object.DestroyImmediate(a.GetChild(i).gameObject);
        var n = g.GetComponent<HeldBookInteraction>();
        n._rootTab = raiz;
        n.OverrideTabPageIndex(hoja);
        var r = a.Find("TactiPadTab")?.GetComponent<MeshRenderer>();
        if (r != null)
        {
            var m = r.material;
            m.SetColor("_BaseColor", c);
        }
        Oye(n);
        return n;
    }

    private static void Dibujo(HeldBookInteraction t, Texture2D x)
    {
        foreach (var i in t.GetComponentsInChildren<Image>(true))
            if (i.name == "Icon")
            {
                i.sprite = Sprite.Create(x, new Rect(0, 0, x.width, x.height), new Vector2(.5f, .5f));
                i.color = new Color(.05f, .05f, .07f);
                i.preserveAspect = true;
                i.gameObject.SetActive(true);
            }
            else if (i.name == "BackgroundInner")
            {
                i.color = Color.white;
                i.gameObject.SetActive(true);
            }
    }

    /// <summary>Con muchas pestañas se achican todas por igual, para que ninguna se salga del libro.</summary>
    private static void Cabe(Transform puesto)
    {
        int n = 0;
        for (int i = 0; i < puesto.childCount; i++)
            if (puesto.GetChild(i).gameObject.activeSelf
            && puesto.GetChild(i).GetComponent<HeldBookInteraction>() != null)
                n++;
        if (n > Caben)
            puesto.localScale *= Caben / (float)n;
    }

    private const int Caben = 9;

    private static bool Tiene(Il2CppSystem.Collections.Generic.List<HeldBookInteraction> l, int p)
    {
        for (int i = 0; i < l.Count; i++)
            if (l[i] != null && l[i].GetTabPageIndex() == p)
                return true;
        return false;
    }

    /// <summary>La lengüeta de las hojas que otros mods meten en medio sin hacérsela.</summary>
    private static void Ajenas(Il2CppSystem.Collections.Generic.List<HeldBookInteraction> l, Il2CppSystem.Collections.Generic.List<BlueprintBookPageData> h)
    {
        for (int p = 1; p < h.Count; p++)
        {
            if (De(h[p]) != null)
                continue;
            int donde = -1;
            bool ya = false;
            for (int i = 0; i < l.Count; i++)
            {
                if (l[i] == null)
                    continue;
                int q = l[i].GetTabPageIndex();
                if (q == p)
                    ya = true;
                if (q == p - 1)
                    donde = i;
            }
            if (ya || donde < 0)
                continue;
            var otra = l[donde];
            var raiz = otra._rootTab;
            var de = otra.transform.Find("AnimRoot");
            if (raiz == null || de == null)
                continue;
            var g = UnityEngine.Object.Instantiate(otra.gameObject, de);
            g.name = "Tab_" + _pre;
            g.transform.localPosition = otra.transform.localPosition;
            g.transform.localRotation = otra.transform.localRotation;
            g.transform.localScale = otra.transform.localScale;
            var n = g.GetComponent<HeldBookInteraction>();
            n._rootTab = raiz;
            n.OverrideTabPageIndex(p);
            Oye(n);
            l.Insert(donde + 1, n);
            var x = g.GetComponentInChildren<TextMeshProUGUI>(true);
            if (x != null)
                x.text = (p - raiz.GetTabPageIndex() + 1).ToString();
        }
    }
}
