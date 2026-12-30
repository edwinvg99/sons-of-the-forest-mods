// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// Lo que de verdad lleva el jugador. Los troncos, tablones y piedras van en las manos y el juego solo cuenta dos; los mods para cargar más
// guardan el resto en su propia cuenta. Aquí se suma y se saca de las dos partes. Sin esos mods, todo sigue como en el juego.
global using Carga = Ingenieria.Carga;
using System;
using System.Collections.Generic;
using System.Reflection;
using RedLoader;
using TheForest.Items.Special;
using TheForest.Utils;
namespace Ingenieria;

internal static class Carga
{
    private const BindingFlags Fijo = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
    private static bool _busco, _mal;
    private static Dictionary<int, int> _neb;
    private static Func<bool> _nebOn, _locOn;
    private static Func<int, bool> _nebDe;
    private static Func<int> _nebTope;
    private static FieldInfo _locN, _locId;
    private static Func<int> _locTope;

    private static void Buscar()
    {
        if (_busco) return;
        _busco = true;
        foreach (var a in AppDomain.CurrentDomain.GetAssemblies()) try
            {
                var n = a.GetName().Name;
                if (n == "NebulaMenu")
                {
                    var t = a.GetType("NebulaMenu.Logs");
                    if (t?.GetField("Stash", Fijo)?.GetValue(null) is not Dictionary<int, int> d)
                        continue;
                    var on = t.GetProperty("On", Fijo);
                    var cap = t.GetField("Cap", Fijo);
                    _nebOn = () => on?.GetValue(null) is true;
                    _nebTope = () => cap?.GetValue(null) is { } c && c.GetType().GetProperty("Value")?.GetValue(c) is int v
                    ? v
                    : 2;
                    var de = t.GetMethod("IsLogItem", Fijo);
                    _nebDe = i => de?.Invoke(null, new object[] { i }) is true;
                    _neb = d;
                }
                else if (n == "LogCarryAmount")
                {
                    var t = a.GetType("LogCarryAmount.LogCarryAmount");
                    var c = a.GetType("LogCarryAmount.Config")?.GetProperty("HoldLogCapacity", Fijo);
                    var nn = t?.GetField("bufferw", Fijo);
                    var id = t?.GetField("helditem", Fijo);
                    if (nn == null || id == null)
                        continue;
                    _locTope = () => c?.GetValue(null) is { } e && e.GetType().GetProperty("Value")?.GetValue(e) is int v
    ? v
    : 2;
                    var si = a.GetType("LogCarryAmount.Config")?.GetProperty("SoftDisableMod", Fijo);
                    _locOn = () => si?.GetValue(null) is { } e && e.GetType().GetProperty("Value")?.GetValue(e) is true;
                    _locId = id;
                    _locN = nn;
                }
            }
            catch (Exception ex) { RLog.Warning("[Inge] carga: " + ex.Message); }
    }

    private static HeldOnlyItemController Manos()
    {
        var h = LocalPlayer.Inventory?.HeldOnlyItemController;
        return h?.TryCast<HeldOnlyItemController>();
    }

    /// <summary>Lo que se lleva en las manos y no en la mochila: troncos, medios troncos, tablones, piedras.</summary>
    private static bool DeMano(int id) => id is 78 or 395 or 640 or 406 or 408 or 409 or 576 or 577 or 578;

    private static int Aparte(int id)
    {
        if (_mal || !DeMano(id))
            return 0;
        try
        {
            Buscar();
            int n = 0;
            if (_neb != null && _nebOn() && _neb.TryGetValue(id, out int k))
                n += Math.Max(0, k);
            if (_locN != null && (int)_locId.GetValue(null) == id)
                n += Math.Max(0, (int)_locN.GetValue(null));
            return n;
        }
        catch (Exception ex)
        {
            _mal = true;
            RLog.Warning("[Inge] carga: " + ex.Message);
            return 0;
        }
    }

    internal static int Tengo(int id)
    {
        int n = 0;
        try
        {
            n = LocalPlayer.Inventory.AmountOf(id);
        }
        catch { }
        return n + Aparte(id);
    }

    /// <summary>Cuántos más puede recibir el jugador.</summary>
    internal static int Caben(int id)
    {
        var inv = LocalPlayer.Inventory;
        int n = inv.GetMaxAmountOf(id) - inv.AmountOf(id);
        if (_mal || !DeMano(id))
            return n;
        try
        {
            var m = Manos();
            int van = m != null ? m.Amount : 0;
            bool otra = van > 0 && m._heldItemId != id;
            return Math.Max(otra ? 0 : n, Hueco(id, van, otra));
        }
        catch (Exception ex)
        {
            _mal = true;
            RLog.Warning("[Inge] carga: " + ex.Message);
            return n;
        }
    }

    /// <summary>Lo que falta para llegar al tope del mod de cargar más, contando las manos.</summary>
    private static int Hueco(int id, int manos, bool otra)
    {
        if (_mal)
            return 0;
        Buscar();
        if (_neb != null && _nebOn() && _nebDe(id))
        {
            int hay = manos;
            foreach (var x in _neb.Values)
                hay += x;
            return Math.Max(0, _nebTope() - hay);
        }
        if (!otra && manos > 0 && _locN != null && _locOn() && (int)_locId.GetValue(null) == id)
            return Math.Max(0, _locTope() - manos - Math.Max(0, (int)_locN.GetValue(null)));
        return 0;
    }

    /// <summary>Le da n al jugador y dice cuántos recibió. Con las manos llenas el juego dice que sí y el tronco se pierde: por eso se cuenta antes.</summary>
    internal static int Dar(int id, int n)
    {
        int van = 0;
        var inv = LocalPlayer.Inventory;
        if (!DeMano(id))
        {
            while (van < n && inv.AddItem(id, 1, true, false, null))
                van++;
            return van;
        }
        var m = Manos();
        bool Otra() => m != null && m.Amount > 0 && m._heldItemId != id;
        while (van < n
        && !Otra()
        && inv.AmountOf(id) < inv.GetMaxAmountOf(id)
        && inv.AddItem(id, 1, true, false, null))
            van++;
        if (van < n && !_mal) try
            {
                int q = Math.Min(n - van, Hueco(id, m != null ? m.Amount : 0, Otra()));
                if (q <= 0)
                    return van;
                if (_neb != null && _nebOn() && _nebDe(id))
                {
                    _neb.TryGetValue(id, out int k);
                    _neb[id] = k + q;
                }
                else
                    _locN.SetValue(null, Math.Max(0, (int)_locN.GetValue(null)) + q);
                van += q;
            }
            catch (Exception ex)
            {
                _mal = true;
                RLog.Warning("[Inge] carga: " + ex.Message);
            }
        return van;
    }

    /// <summary>Le quita hasta n al jugador y dice cuántos. Primero lo que va aparte: así las manos no se vuelven a llenar a mitad de camino.</summary>
    internal static int Quitar(int id, int n)
    {
        int van = 0;
        if (n <= 0) return 0;
        if (Aparte(id) > 0) try
            {
                if (_neb != null && _nebOn() && _neb.TryGetValue(id, out int k) && k > 0)
                {
                    int q = Math.Min(k, n);
                    _neb[id] = k - q;
                    van += q;
                }
                if (van < n && _locN != null && (int)_locId.GetValue(null) == id)
                {
                    int b = (int)_locN.GetValue(null), q = Math.Min(Math.Max(0, b), n - van);
                    _locN.SetValue(null, b - q);
                    van += q;
                }
            }
            catch (Exception ex)
            {
                _mal = true;
                RLog.Warning("[Inge] carga: " + ex.Message);
            }
        var inv = LocalPlayer.Inventory;
        while (van < n)
        {
            int hay = inv.AmountOf(id);
            if (hay <= 0 || !inv.RemoveItem(id, 1))
                break;
            van++;
            if (inv.AmountOf(id) >= hay)
                break;
        }     // con «troncos infinitos» el último nunca se gasta: vale por uno
        return van;
    }
}
