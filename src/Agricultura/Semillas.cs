// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// Las semillas de cada jugador. No son objetos sueltos: van contadas dentro de la bolsa de cultivo, para no llenar la mochila. Se guardan con el jugador, también si es invitado.
using System;
using System.Collections.Generic;
using System.Linq;
using RedLoader;
using Sons.Gameplay;
using Sons.Inventory;
using SonsSdk;
using TheForest.Utils;
using UnityEngine;
using static Comun.Idioma;
namespace Agricultura;

public class DatosSemillas { public string Bolsa; }
public class GuardadoSemillas : ICustomSaveable<DatosSemillas>
{
    public string Name => "AgriculturaSemillas";
    public bool IncludeInPlayerSave => true;
    public DatosSemillas Save() =>
        new() { Bolsa = Semillas.ParaGuardar() };
    public void Load(DatosSemillas d) =>
    Semillas.Recibir(d?.Bolsa);
}
internal static class Semillas
{
    /// <summary>Un puñado de semillas de la misma variedad.</summary>
    internal sealed class Lote { internal ushort G; internal int N; }
    internal const int Tope = 99, Regalo = 2, MaxLotes = 8, Compost = 1, Ceniza = 2, Hueso = 3, RemCebolla = 4, RemAji = 5;
    private static readonly List<Lote>[] _l = Enumerable.Range(0, Motor.Fichas.Length + 1).Select(_ => new List<Lote>()).ToArray();
    private static readonly ushort[] _puesta = new ushort[Motor.Fichas.Length + 1];
    private static readonly bool[] _aMano = new bool[Motor.Fichas.Length + 1];
    private static readonly int[] _dosis = new int[RemAji + 1];
    private static bool _regalada, _parche, _registrado;
    private static string _futuro;
    private static readonly GuardadoSemillas _guardado = new();
    private static readonly System.Random _azar = new();
    /// <summary>El cultivo que se va a sembrar.</summary>
    internal static byte Elegida = 1;
    /// <summary>Qué se echa en la parcela: 0 semillas, 1 a 3 el abono de ese número.</summary>
    internal static int Modo;
    internal static bool TengoBolsa =>
        Objetos.Tengo(Objetos.Bolsa) > 0;
    internal static List<Lote> Lotes(byte c) =>
    _l[c];

    internal static int Hay(byte c)
    {
        int n = 0;
        if (c < _l.Length) foreach (var x in _l[c]) n += x.N;
        return n;
    }

    /// <summary>La variedad puesta para sembrar de ese cultivo: la que se escogió, o la mejor.</summary>
    internal static Lote Puesta(byte c)
    {
        foreach (var x in _l[c])
            if (x.G == _puesta[c])
                return x;
        return _l[c].Count > 0 ? _l[c][0] : null;
    }

    /// <summary>Pasa a otra variedad del mismo cultivo.</summary>
    internal static void OtraVariedad(byte c, int paso)
    {
        var l = _l[c];
        if (l.Count == 0)
            return;
        int i = l.IndexOf(Puesta(c));
        _puesta[c] = l[(i + paso + l.Count) % l.Count].G;
        _aMano[c] = _puesta[c] != l[0].G;
    }     // si nadie escogió otra, se siembra siempre la mejor

    internal static void Sumar(byte c, int n, ushort g = 0)
    {
        if (c == 0 || c >= _l.Length || n == 0)
            return;
        g = Genes.Limpios(g);
        var l = _l[c];
        if (n > 0)
            n = Math.Min(n, Tope - Hay(c));
        if (n == 0)
            return;
        Lote x = l.Find(q => q.G == g);
        if (x == null)
        {
            if (n < 0)
                return;
            if (l.Count == 0 || !_aMano[c] && Genes.Suma(g) > Genes.Suma(_puesta[c]))
                _puesta[c] = g;
            l.Add(x = new Lote { G = g });
            l.Sort((a, b) => Genes.Suma(a.G) != Genes.Suma(b.G)
            ? Genes.Suma(b.G) - Genes.Suma(a.G)
            : a.G.CompareTo(b.G));
        }
        x.N += n;
        if (x.N <= 0)
            l.Remove(x);
        while (l.Count > MaxLotes)
        {
            var p = l[^1];
            var q = l[^2];
            ushort m = 0;
            for (int i = 0; i < Genes.Cuantos; i++)
                m = Genes.Con(m, i, Math.Min(Genes.De(p.G, i), Genes.De(q.G, i)));
            l.RemoveRange(l.Count - 2, 2);
            int van = p.N + q.N;
            var ya = l.Find(z => z.G == m);
            if (ya != null)
                ya.N += van;
            else
                l.Add(new Lote { G = m, N = van });
        }     // demasiadas variedades: las dos peores se mezclan
        if (Hay(Elegida) == 0 && Hay(c) > 0) Elegida = c;
    }

    internal static int Dosis(int cual) => cual >= 1 && cual < _dosis.Length ? _dosis[cual] : 0;

    internal static void SumarDosis(int cual, int n)
    {
        _dosis[cual] = Math.Clamp(_dosis[cual] + n, 0, Tope);
        if (Modo > 0 && _dosis[Modo] == 0)
            Modo = 0;
    }

    /// <summary>Qué remedio cura esa plaga.</summary>
    internal static int Remedio(Plaga p) => p == Plaga.Hongo ? RemCebolla : p == Plaga.Pulgon ? RemAji : 0;

    internal static void Entrar()
    {
        if (!_registrado)
        {
            SonsSaveTools.Register(_guardado);
            _registrado = true;
        }
        if (_parche)
            return;
        _parche = true;
        var h = new HarmonyLib.Harmony("agricultura.semillas");
        h.Patch(HarmonyLib.AccessTools.Method(typeof(PickUp), "Collect"), prefix: new HarmonyLib.HarmonyMethod(typeof(Semillas), nameof(AlRecoger)));
        h.Patch(HarmonyLib.AccessTools.Method(typeof(InventoryEdibleItem), "TryPerformAction"), prefix: new HarmonyLib.HarmonyMethod(typeof(Semillas), nameof(AlAbrir)));
    }

    private static void Nada()
    {
        foreach (var l in _l)
            l.Clear();
        Array.Clear(_puesta);
        Array.Clear(_aMano);
        Array.Clear(_dosis);
        _regalada = false;
        Elegida = 1;
        Modo = 0;
    }

    internal static void Olvidar()
    {
        Nada();
        _futuro = null;
        if (_registrado)
        {
            SonsSaveTools.Unregister(_guardado);
            _registrado = false;
        }
    }

    // versión | elegida | regalada | cultivo:variedad:cantidad,... | dosis de cada abono y remedio | variedad puesta de cada cultivo
    internal static string ParaGuardar() =>
        _futuro ?? $"2|{Elegida}|{(_regalada ? 1 : 0)}|{string.Join(",", Enumerable.Range(1, _l.Length - 1).SelectMany(c => _l[c].Select(x => $"{c}:{x.G}:{x.N}")))}|{string.Join(",", _dosis.Skip(1))}|{string.Join(",", _puesta.Skip(1))}";

    internal static void Recibir(string s)
    {
        try
        {
            if (string.IsNullOrEmpty(s))
                return;
            var a = s.Split('|');
            int v = int.Parse(a[0]);
            if (v > 2)
            {
                _futuro = s;
                return;
            }
            Nada();
            _regalada = a[2] == "1";
            var c = a[3].Split(',', StringSplitOptions.RemoveEmptyEntries);
            if (v == 1)
                for (int i = 0; i < c.Length && i + 1 < _l.Length; i++)
                    Sumar((byte)(i + 1), Math.Max(0, int.Parse(c[i])));     // la primera versión no tenía variedades
            else
            {
                foreach (var x in c)
                {
                    var q = x.Split(':');
                    int cual = int.Parse(q[0]);
                    if (cual >= 1 && cual < _l.Length)
                        Sumar((byte)cual, Math.Max(0, int.Parse(q[2])), ushort.Parse(q[1]));
                }
                var d = a[4].Split(',');
                for (int i = 0; i < d.Length && i + 1 < _dosis.Length; i++)
                    _dosis[i + 1] = Math.Clamp(int.Parse(d[i]), 0, Tope);
                if (a.Length > 5)
                {
                    d = a[5].Split(',');
                    for (int i = 0; i < d.Length && i + 1 < _puesta.Length; i++)
                    {
                        _puesta[i + 1] = ushort.Parse(d[i]);
                        _aMano[i + 1] = _l[i + 1].Count > 0 && Puesta((byte)(i + 1)) != _l[i + 1][0];
                    }
                }
            }
            byte e = byte.Parse(a[1]);
            if (e >= 1 && e < _l.Length)
                Elegida = e;
            RLog.Msg("[Agro] semillas: " + ParaGuardar());
        }
        catch (Exception ex) { RLog.Warning("[Agro] semillas guardadas: " + ex.Message); }
    }

    /// <summary>La primera bolsa trae maíz, para poder empezar.</summary>
    internal static void Regalar()
    {
        if (_regalada || !TengoBolsa)
            return;
        _regalada = true;
        Sumar(1, Regalo);
        Huerto.Avisar(T("La bolsa trae 2 semillas de maíz.", "The bag comes with 2 corn seeds."));
    }

    /// <summary>Pasa a lo siguiente que se le pueda echar a esa parcela: en una vacía, las semillas y luego los abonos; en una sembrada, los abonos o nada.</summary>
    internal static void Siguiente(Parcela p)
    {
        bool vacia = p.Cultivo == 0;
        int n = Motor.Fichas.Length, todo = n + 4, yo = Modo > 0 ? n + Modo : vacia ? Elegida : 0;
        for (int i = 1; i <= todo; i++)
        {
            int k = (yo + i) % todo;
            if (!(k == 0 ? !vacia : k <= n ? vacia && Hay((byte)k) > 0 : Dosis(k - n) > 0))
                continue;
            if (k > n)
                Modo = k - n;
            else
            {
                Modo = 0;
                if (k > 0)
                    Elegida = (byte)k;
            }
            return;
        }
        if (vacia) Modo = 0;
    }

    /// <summary>De un fruto salen dos semillas comunes: las variedades solo pasan de la mata a su semilla al cosechar.</summary>
    internal static bool Sacar(byte c)
    {
        int id = Objetos.DeCultivo(c);
        if (Objetos.Tengo(id) < 1 || Hay(c) >= Tope)
            return false;
        LocalPlayer.Inventory.RemoveItem(id, 1);
        Sumar(c, 2);
        return true;
    }

    // ---------- abonos y remedios que se preparan en la bolsa ----------
    internal sealed class Mezcla
    {
        internal int Cual, De, Cuantos, Salen;
        internal bool ConFuego;
        internal string Clave, Es, En, HaceEs, HaceEn, OjoEs, OjoEn, DeEs, DeEn;
    }

    internal static readonly Mezcla[] Mezclas = {
        new() { Cual = Compost, Clave = "compost", Es = "Compost", En = "Compost", HaceEs = "Mejora todo: nutrientes, materia y acidez.", HaceEn = "Improves everything: nutrients, matter and acidity.", OjoEs = "Hay que esperar a que la compostera lo haga.", OjoEn = "You have to wait for the compost bin.", DeEs = "sale de la compostera", DeEn = "from the compost bin" },
        new() { Cual = Ceniza, De = 392, Cuantos = 3, Salen = 2, ConFuego = true, Clave = "ceniza", Es = "Ceniza", En = "Ash", HaceEs = "Le quita la acidez a la tierra.", HaceEn = "Makes acidic soil sweeter.", OjoEs = "Casi no alimenta, y de más la daña.", OjoEn = "Barely feeds it, and too much is harmful.", DeEs = "3 palos, junto a un fuego", DeEn = "3 sticks, next to a fire" },
        new() { Cual = Hueso, De = 405, Cuantos = 2, Salen = 2, Clave = "hueso", Es = "Harina de huesos", En = "Bone meal", HaceEs = "El que más alimenta, y de una vez.", HaceEn = "The strongest one, and it works at once.", OjoEs = "En tierra ya buena, quema las matas.", OjoEn = "On good soil it burns the plants.", DeEs = "2 huesos", DeEn = "2 bones" },
        new() { Cual = RemCebolla, De = Objetos.Cebolla, Cuantos = 1, Salen = 4, Clave = "cebolla", Es = "Remedio de cebolla", En = "Onion remedy", HaceEs = "Cura el hongo: las manchas blancas.", HaceEn = "Cures fungus: the white patches.", OjoEs = "Se echa con el rociador.", OjoEn = "Applied with the sprayer.", DeEs = "1 cebolla", DeEn = "1 onion" },
        new() { Cual = RemAji, De = Objetos.Aji, Cuantos = 1, Salen = 4, Clave = "aji", Es = "Remedio de ají", En = "Chili remedy", HaceEs = "Mata el pulgón: hojas amarillas con puntos.", HaceEn = "Kills aphids: yellow leaves with dots.", OjoEs = "Se echa con el rociador.", OjoEn = "Applied with the sprayer.", DeEs = "1 ají", DeEn = "1 chili pepper" } };

    internal static bool Preparar(Mezcla m)
    {
        if (m.De == 0
        || Objetos.Tengo(m.De) < m.Cuantos
        || Dosis(m.Cual) + m.Salen > Tope
        || m.ConFuego && !FuegoCerca())
            return false;
        LocalPlayer.Inventory.RemoveItem(m.De, m.Cuantos);
        SumarDosis(m.Cual, m.Salen);
        return true;
    }

    /// <summary>Solo se pregunta con la ventana abierta.</summary>
    internal static bool FuegoCerca()
    {
        try
        {
            var y = LocalPlayer.Transform.position;
            foreach (var f in UnityEngine.Object.FindObjectsOfType<Construction.CookingFireNew>())
                if (f != null && f.IsLit && (f.transform.position - y).sqrMagnitude < 7f * 7f)
                    return true;
        }
        catch (Exception ex)
        {
            RLog.Warning("[Agro] fuego cerca: " + ex.Message);
        }
        return false;
    }

    // ---------- semillas al recoger plantas silvestres ----------
    private static readonly int[] Silvestres = { 397, 398, 399, 400, 445, 446, 447, 448, 449, 450, 451, 452, 453, 454, 455, 465, 594 }, Peso = { 0, 3, 3, 3, 2, 2, 3, 3, 2, 3 };
    /// <summary>¿Es una planta silvestre de las que se recogen en el bosque?</summary>
    internal static IReadOnlyList<int> Plantas => Silvestres;
    internal static string Cualidad(int i) =>
        i switch { Genes.Rinde => T("rinde", "yield"), Genes.Rapida => T("rápida", "fast"), Genes.Frio => T("frío", "cold"), _ => T("sana", "hardy") };

    /// <summary>Lo bueno de una variedad, en palabras: «rinde +2, sana +1».</summary>
    internal static string Cualidades(ushort g)
    {
        string r = "";
        for (int i = 0; i < Genes.Cuantos; i++)
        {
            int v = Genes.De(g, i);
            if (v > 0)
                r += (r == "" ? "" : ", ") + Cualidad(i) + " +" + v;
        }
        return r;
    }

    private static float _ultima;
#if PRUEBA
    internal static void SinEspera() => _ultima = -9;
#endif
    public static void AlRecoger(PickUp __instance)
    {
        try
        {
            if (!Huerto.Activo
                || __instance == null
                || Array.IndexOf(Silvestres, __instance._itemId) < 0
                || Time.time - _ultima < .2f)
                return;
            _ultima = Time.time;
            if (!TengoBolsa || _azar.NextDouble() * 100 >= Config.Hallazgo.Value)
                return;
            int r = _azar.Next(Peso.Sum());
            byte c = 1;
            while (r >= Peso[c])
                r -= Peso[c++];
            double suerte = _azar.NextDouble();
            ushort g = suerte < .35 ? Genes.Con(0, _azar.Next(Genes.Cuantos), suerte < .08 ? 2 : 1) : (ushort)0;
            Sumar(c, 1, g);
            var f = Motor.De(c);
            Huerto.Avisar(T($"Encontraste una semilla de {f.Es.ToLowerInvariant()}" + (g != 0 ? $": {Cualidades(g)}." : "."), $"You found a {f.En.ToLowerInvariant()} seed" + (g != 0 ? $": {Cualidades(g)}." : ".")));
        }
        catch (Exception ex) { RLog.Warning("[Agro] semilla silvestre: " + ex.Message); }
    }

    /// <summary>Hacer clic en la bolsa dentro de la mochila la abre, en vez de "comerla".</summary>
    public static bool AlAbrir(ItemInstance itemInstance, ref bool __result)
    {
        try
        {
            if (itemInstance == null || itemInstance._itemID != Objetos.Bolsa)
                return true;
            __result = false;
            Bolsa.DesdeMochila();
            return false;
        }
        catch (Exception ex)
        {
            RLog.Warning("[Agro] bolsa: " + ex.Message);
            return true;
        }
    }
}
