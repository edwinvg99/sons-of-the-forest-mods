// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// El letrero de la mochila: al señalar un objeto dice para qué sirve, qué máquina pide y con qué se combina. Cada mod cuenta lo suyo y lo dibuja uno solo.
using System;
using System.Collections.Generic;
using System.Linq;
using RedLoader;
using TheForest.Utils;
using UnityEngine;
using static Comun.Idioma;
using static Comun.Lienzo;
namespace Comun;

public class ParaQueVista : MonoBehaviour
{
    public ParaQueVista(IntPtr p) : base(p) { }
    private void OnGUI() =>
    ParaQue.Dibujar();
}
internal static class ParaQue
{
    private const string Lista = "edwingg.paraque", Dueno = "edwingg.paraque.dueno", Ir = "edwingg.manual.ir";

    /// <summary>«de» recibe un objeto y devuelve la hoja de la guía donde se explica y sus renglones (rótulo, texto), o renglones nulos si no tiene nada que decir.</summary>
    internal static void Crear(string id, Func<int, (int Tema, List<(string, string)> L)> de)
    {
        try
        {
            var d = AppDomain.CurrentDomain;
            if (d.GetData(Lista) is not List<object[]> l)
                d.SetData(Lista, l = new List<object[]>());
            l.RemoveAll(x => (string)x[0] == id);
            l.Add(new object[] { id, (Func<int, object[]>)(i =>
            {
            if (!EnPantalla.Si)
            return null;
            var (t, r) = de(i);
            return r == null || r.Count == 0
                ? null
                : new object[] { t, r.SelectMany(x => new[] { x.Item1, x.Item2 }).ToArray() };
            }) });
            if (d.GetData(Dueno) != null)
                return;
            d.SetData(Dueno, id);
            var ar = new HarmonyLib.Harmony("edwingg.paraque");
            ar.Patch(HarmonyLib.AccessTools.Method(typeof(Sons.Inventory.InventoryLayoutItemGroup), "OnLayoutItemHovered"), postfix: new HarmonyLib.HarmonyMethod(typeof(ParaQue), nameof(Encima)));
            GlobalEvents.OnUpdate.Subscribe(Paso);
        }
        catch (Exception ex) { RLog.Warning($"[{id}] letrero: {ex.Message}"); }
    }

    /// <summary>«4 de hierro + 2 palos».</summary>
    internal static string Suma(IEnumerable<(int Id, int N)> l) =>
        string.Join(" + ", l.Select(x => $"{x.N} × {Nombre(x.Id)}"));
    private static readonly Dictionary<int, string> _nom = new();

    internal static string Nombre(int id)
    {
        if (_nom.TryGetValue(id, out var n))
            return n;
        try
        {
            var d = Sons.Items.Core.ItemDatabaseManager.ItemById(id);
            if (d == null)
                return "?";
            try
            {
                n = d.UiData?.GetTitleLocalized();
            }
            catch { }
            n = n?.Replace("\u200b", "").Trim();
            if (string.IsNullOrEmpty(n) || n.Contains("LOC_"))
                n = d._uiData?._title;
            if (string.IsNullOrEmpty(n))
                n = d._name;
        }
        catch
        {
            n = "?";
        }
        return _nom[id] = n;
    }

    private static int _sobre;
    private static Sons.Inventory.LayoutItem _cual;

    // el juego avisa una vez al llegar el cursor a un objeto de la mochila; de ahí en adelante se mira si sigue resaltado
    private static void Encima(Sons.Inventory.InventoryLayoutItemGroup __instance, Sons.Inventory.LayoutItem layoutItem)
    {
        _sobre = __instance._itemId;
        _cual = layoutItem;
    }

    private static int _id;
    private static float _prox, _alto;
    private static List<(string, string)> _l = new();
    private static string _titulo, _mod;
    private static int _tema;
    private static GameObject _pan;
    private static bool _fallo;
    private static (string, int)? _pide;
    private static float _hasta;
    internal static int Viendo =>
        _pan != null && _pan.activeSelf ? _id : 0;
    internal static string Texto_ =>
    _titulo + ": " + string.Join(" | ", _l.Select(x => x.Item1 + " = " + x.Item2));

    private static void Paso()
    {
        if (_pide is { } q)
        {
            if (Time.unscaledTime > _hasta)
                _pide = null;
            else if (LocalPlayer.Transform != null
            && !LocalPlayer.IsInInventory
            && Cursor.lockState == CursorLockMode.Locked)
            {
                _pide = null;
                if (AppDomain.CurrentDomain.GetData(Ir) is Action<string, int> f)
                    f(q.Item1, q.Item2);
            }
        }
        int id = 0;
        try
        {
            if (LocalPlayer.Transform != null && LocalPlayer.IsInInventory && !Interruptor.Apagados)
            {
                if (_cual is not null && (_cual == null || !_cual.IsHighlighted || !_cual.isActiveAndEnabled))
                    _cual = null;
                id = _cual is null ? 0 : _sobre;
            }
        }
        catch { }
        if (id != _id || id != 0 && Time.unscaledTime > _prox)
        {
            _id = id;
            _prox = Time.unscaledTime + 1f;
            Llenar();
        }
        bool ve = _id != 0 && _l.Count > 0;
        if (ve && _pan == null)
        {
            Il2CppInterop.Runtime.Injection.ClassInjector.RegisterTypeInIl2Cpp<ParaQueVista>();
            _pan = new GameObject("ModParaQue") { hideFlags = HideFlags.HideAndDontSave };
            UnityEngine.Object.DontDestroyOnLoad(_pan);
            _pan.AddComponent<ParaQueVista>().useGUILayout = false;
        }
        if (_pan != null && _pan.activeSelf != ve)
            _pan.SetActive(ve);
        if (ve && Guia && Input.GetKeyDown(Llave))
        {
            _pide = (_mod, _tema);
            _hasta = Time.unscaledTime + 4f;
            LocalPlayer.Inventory.Close(false);
        }
    }

    private static bool Guia =>
        AppDomain.CurrentDomain.GetData(Ir) != null;
    private static KeyCode Llave =>
    (KeyCode)(AppDomain.CurrentDomain.GetData("edwingg.panel.tecla") is int i ? i : (int)KeyCode.F4);

    private static void Llenar()
    {
        _l.Clear();
        _mod = null;
        _alto = 0;
        if (_id == 0 || AppDomain.CurrentDomain.GetData(Lista) is not List<object[]> l)
            return;
        foreach (var m in l.OrderBy(x => (string)x[0] == "Ingenieria" ? 1 : 0))
            try
            {   // primero el mod dueño del objeto, después las máquinas
                if (((Func<int, object[]>)m[1])(_id) is not { } r)
                    continue;
                if (_mod == null)
                {
                    _mod = (string)m[0];
                    _tema = (int)r[0];
                }
                var t = (string[])r[1];
                for (int i = 0; i + 1 < t.Length; i += 2)
                    _l.Add((t[i], t[i + 1]));
            }
            catch (Exception ex)
            {
                if (!_fallo)
                {
                    _fallo = true;
                    RLog.Warning($"[{m[0]}] letrero: {ex}");
                }
            }
        _titulo = Nombre(_id);
    }

    internal static void Dibujar()
    {
        if (Event.current.type != EventType.Repaint || _l.Count == 0) return;
        try
        {
            Estilos();
            Escala(out float an, out float al);
            const float W = 400, B = 18;
            float w = W - B * 2;
            if (_alto == 0)
            {
                _alto = 60;
                foreach (var (_, t) in _l) _alto += 20 + Parrafo.CalcHeight(new GUIContent(t), w) + 9;
                if (Guia)
                    _alto += 32;
            }
            var r = new Rect(an - W - 26, Mathf.Max(20, al * .40f - _alto / 2), W, _alto);
            Redonda(r, Fondo, true);
            Raya(new Rect(r.x + 12, r.y, W - 24, 3));
            Di(new Rect(r.x + B, r.y + 14, w, 28), _titulo, Lienzo.Nombre, Color.white);
            float y = r.y + 50;
            foreach (var (n, t) in _l)
            {
                Di(new Rect(r.x + B, y, w, 18), n, Menor, Oro);
                float h = Parrafo.CalcHeight(new GUIContent(t), w);
                Di(new Rect(r.x + B, y + 19, w, h), t, Parrafo, Claro);
                y += 29 + h;
            }
            if (Guia)
            {
                string k = Llave.ToString();
                float kw = Mathf.Max(30, Centro.CalcSize(new GUIContent(k)).x + 16);
                Redonda(new Rect(r.x + B, y, kw, 24), new Color(.90f, .91f, .95f));
                Di(new Rect(r.x + B, y, kw, 24), k, Centro, new Color(.08f, .09f, .14f));
                Di(new Rect(r.x + B + kw + 10, y, w - kw, 24), T("ver la guía completa", "open the full guide"), Texto, Tenue);
            }
        }
        catch (Exception ex)
        {
            if (!_fallo)
            {
                _fallo = true;
                RLog.Error("[ParaQue] " + ex);
            }
        }
        finally
        {
            GUI.matrix = Matrix4x4.identity;
        }
    }
}
