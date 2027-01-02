// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// El letrero de las vetas, la ventana de la fundidora y la del yunque (recubrir armas y fabricar piezas).
using System;
using System.Collections.Generic;
using System.Linq;
using Comun;
using RedLoader;
using SonsSdk;
using TheForest.Utils;
using UnityEngine;
using static Comun.Idioma;
using static Comun.Lienzo;
using static Comun.Flujo;
namespace Minerales;

public class Pantalla : MonoBehaviour
{
    public Pantalla(IntPtr p) : base(p) { }
    private void OnGUI() =>
    Ventana.Dibujar();
}
internal readonly struct Fabrica
{
    internal readonly int Da, N;
    internal readonly (int Id, int N)[] De;

    internal Fabrica(int da, int n, params (int, int)[] de)
    {
        Da = da;
        N = n;
        De = de;
    }
}
internal static partial class Ventana
{
    private static Puesta _p, _mira;
    private static Vetas.Vista _veta;
    internal static bool Abierta =>
    _p != null;
    internal static int Mirando =>
    _veta != null ? 0 : _mira != null ? _mira.Funde ? 0 : 2 : -1;
    private static GameObject _pan;
    private static bool _fallo;
    private static float _abrio, _espera;
    internal static int Hoja, Elegida;
    private static string _dice;
    private static float _diceHasta;
    private static int _pag;
    internal static readonly Fabrica[] Fabricas = { new(663, 1, (Motor.Hierro, 4), (392, 2)), new(380, 1, (Motor.Hierro, 2), (392, 1)), new(359, 1, (Motor.Hierro, 4), (415, 1)), new(379, 1, (Motor.Hierro, 5), (392, 1), (419, 1)), new(367, 1, (Motor.Hierro, 6), (Motor.Carbon, 3), (415, 1)), new(502, 10, (Motor.Oro, 1)), new(517, 1, (Motor.Hierro, 4)), new(432, 1, (Motor.Hierro, 1)), new(560, 1, (Motor.Hierro, 3), (403, 1)), new(374, 1, (Motor.Acero, 3), (Motor.Hierro, 2)), new(376, 1, (Motor.Acero, 2)), new(346, 1, (Motor.Acero, 2)), new(383, 1, (Motor.Acero, 2)) };

    internal static void Olvidar()
    {
        Cerrar();
        _mira = null;
        _veta = null;
        if (_pan != null)
            UnityEngine.Object.Destroy(_pan);
        _pan = null;
        _ic.Clear();
        _tengo.Clear();
    }

    internal static void Dice(string s)
    {
        _dice = s;
        _diceHasta = Time.unscaledTime + 3.2f;
    }

    internal static void Abrir(Puesta p)
    {
        if (Abierta || p == null || LocalPlayer.IsInInventory)
            return;
        Ingenieria.Buscador.Nuevo();
        _p = p;
        _dice = _bien = null;
        _deQuien = 0;
        _abrio = Time.unscaledTime;
        _proxTengo = 0;
        _pag = 0;
        Soltar(true);
    }

    internal static void Cerrar()
    {
        if (_p is null)
            return;
        _p = null;
        Soltar(false);
    }

    private static readonly Dictionary<int, Texture> _ic = new();
    private static Texture Icon(int id) =>
    Ingenieria.Retrato.De(id, Silueta(id));

    private static Texture Silueta(int id)
    {
        if (_ic.TryGetValue(id, out var t) && t != null)
            return t;
        try
        {
            t = ItemTools.GetIcon(id).Item1;
        }
        catch
        {
            t = null;
        }
        return _ic[id] = t;
    }

    private static readonly Dictionary<int, int> _tengo = new();
    private static float _proxTengo;

    private static int Tengo(int id)
    {
        if (Time.unscaledTime > _proxTengo)
        {
            _proxTengo = Time.unscaledTime + .5f;
            _tengo.Clear();
        }
        return _tengo.TryGetValue(id, out int n) ? n : _tengo[id] = Cosas.Tengo(id);
    }

    /// <summary>Qué hace falta para picar un mineral.</summary>
    internal static string Pide_(Mineral m) =>
        Motor.Dureza(m) switch { 1 or 2 => T("un pico", "a pickaxe"), _ => T("un pico recubierto de hierro u oro", "a pickaxe coated in iron or gold") };
    internal static string De(Mineral m) =>
    m switch { Mineral.Carbon => T("Veta de carbón", "Coal vein"), Mineral.Cobre => T("Veta de cobre", "Copper vein"), Mineral.Hierro => T("Veta de hierro", "Iron vein"), Mineral.Oro => T("Veta de oro", "Gold vein"), _ => T("Veta de diamante", "Diamond vein") };

    internal static void Paso(float t)
    {
        var k = Config.Tecla.Value;
        bool usa = Input.GetKeyDown(k);
        if (!(_p is null))
        {
            bool escribe = Ingenieria.Buscador.Paso();
            if (escribe)
                usa = false;
            if (_p == null
            || !escribe && Input.GetKeyDown(KeyCode.Escape)
            || t > _abrio + .3f && usa
            || (LocalPlayer.Transform.position - _p.transform.position).sqrMagnitude > 30f)
                Cerrar();
            usa = false;
        }
        var c = LocalPlayer.MainCamTr;
        _mira = null;
        _veta = null;
        bool libre = !Abierta
        && !Ingenieria.Linea.Lleva
        && !Ingenieria.Ventana.Abierta
        && Ingenieria.Ventana.Mirando == null
        && c != null
        && Cursor.lockState == CursorLockMode.Locked
        && !LocalPlayer.IsInInventory;
        if (libre)
        {
            float m = 32f;
            foreach (var o in Puesta.Todas)
            {
                if (o == null)
                    continue;
                var d = o.transform.position - c.position;
                if (d.x * d.x + d.z * d.z > 9f || Mathf.Abs(d.y + 1) > 3f)
                    continue;
                float an = Vector3.Angle(c.forward, d + Vector3.up * (o.Funde ? .95f : .7f));
                if (an < m)
                {
                    m = an;
                    _mira = o;
                }
            }
            if (_mira != null && usa)
                Abrir(_mira);
            if (_mira == null && Config.Letrero.Value)
                _veta = Vetas.Mirada(4.2f);
        }
        bool hace = Abierta || _mira != null || _veta != null || _dice != null && t < _diceHasta;
        if (hace && _pan == null)
        {
            _pan = new GameObject("MineralesPantalla");
            UnityEngine.Object.DontDestroyOnLoad(_pan);
            _pan.AddComponent<Pantalla>().useGUILayout = false;
        }
        else if (_pan != null && _pan.activeSelf != hace)
            _pan.SetActive(hace);
    }

    internal static void Dibujar()
    {
        if (AppDomain.CurrentDomain.GetData("edwingg.foto") is true) return;
        if (LocalPlayer.Transform == null) return;
        Estilos();
        Escala(out float an, out float al);
        try
        {
            if (Abierta)
            {
                if (_p.Funde)
                    Fundidora(an, al);
                else
                    Yunque(an, al);
                return;
            }
            if (Event.current.type != EventType.Repaint || LocalPlayer.IsInInventory || !Comun.EnPantalla.Si)
                return;
            if (_mira != null && !Ingenieria.Linea.Muestra)
            {
                string s = _mira.Funde
                ? Como(_mira.H)
                : T("Recubrir armas y fabricar", "Coat weapons and make parts");
                var col = _mira.Funde && _mira.H != null && _mira.H.Arde ? Ambar : Tenue;
                float w = Mathf.Max(230, Texto.CalcSize(new GUIContent(s)).x + 66), x = an / 2 - w / 2, y = al * .66f;
                Caja(new Rect(x, y, w, 48), new Color(.035f, .042f, .078f, .76f));
                Caja(new Rect(x, y, 3, 48), Oro);
                Caja(new Rect(x + 13, y + 11, 26, 26), new Color(.90f, .88f, .82f));
                Di(new Rect(x + 13, y + 11, 26, 26), Comun.Manual.Tecla(Config.Tecla.Value), Centro, new Color(.1f, .1f, .1f));
                Di(new Rect(x + 50, y + 5, w - 56, 20), _mira.Funde ? T("Fundidora", "Smelter") : T("Yunque de herrero", "Blacksmith's anvil"), Texto, Color.white);
                Di(new Rect(x + 50, y + 25, w - 56, 18), s, Menor, col);
            }
            else if (_veta != null)
            {
                var v = _veta.V;
                int id = 0;
                try
                {
                    var h = LocalPlayer.Inventory.RightHandItem;
                    if (h != null)
                        id = h._itemID;
                }
                catch { }
                bool puede = Motor.Pica(id, Forja.Lleva(id)).Nivel >= Motor.Dureza(v.De);
                string s = puede ? T("Golpéala", "Hit it") : T("Necesitas ", "You need ") + Pide_(v.De);
                string u = Ayuda.Corto(v.De);
                float w = Mathf.Max(220, Mathf.Max(Menor.CalcSize(new GUIContent(s)).x, Menor.CalcSize(new GUIContent(u)).x) + 36), x = an / 2 - w / 2, y = al * .62f;
                int de = Motor.Unidades(v.De);
                Caja(new Rect(x, y, w, 80), new Color(.035f, .042f, .078f, .72f));
                var col = Color.Lerp(Vetas.De(v.De), Color.white, v.De == Mineral.Carbon ? .45f : .2f);
                Caja(new Rect(x, y, 3, 80), col);
                Di(new Rect(x + 16, y + 6, w - 24, 20), De(v.De), Texto, Color.white);
                float l = (w - 32) / de;
                for (int i = 0; i < de; i++)
                    Caja(new Rect(x + 16 + i * l, y + 30, l - 3, 6), i < v.Quedan ? col : new Color(1, 1, 1, .12f));
                Di(new Rect(x + 16, y + 40, w - 24, 18), s, Menor, puede ? Verde : Ambar);
                Di(new Rect(x + 16, y + 57, w - 24, 18), u, Menor, Claro);
            }
            if (_dice != null && Time.unscaledTime < _diceHasta)
                DiS(new Rect(an / 2 - 400, al * .74f, 800, 26), _dice, Centro, Ambar);
        }
        catch (Exception ex)
        {
            if (!_fallo)
            {
                _fallo = true;
                RLog.Error("[Minas] pantalla: " + ex);
            }
        }
        finally
        {
            GUI.matrix = Matrix4x4.identity;
        }
    }

    private static string Como(Horno h)
    {
        if (h == null)
            return "…";
        int k = h.Toca, listos = h.Listo.Sum(x => x);
        if (h.Arde && k >= 0)
            return T($"Fundiendo {Metal_(k).ToLower()} · {h.Avance * 100:F0} %", $"Melting {Metal_(k).ToLower()} · {h.Avance * 100:F0}%", $"正在熔炼{Metal_(k)} · {h.Avance * 100:F0}%");
        if (k >= 0)
            return T("Falta leña o carbón", "Needs wood or coal");
        return listos > 0
        ? T($"{listos} lingotes listos", $"{listos} ingots ready", $"{listos} 个锭已就绪")
        : T("Vacía", "Empty");
    }

    private static string Metal_(int k) =>
    k switch { 0 => T("Cobre", "Copper"), 1 => T("Hierro", "Iron"), _ => T("Oro", "Gold") };
    private static Color Color_(int k) =>
    k switch { 0 => new Color(.92f, .50f, .28f), 1 => new Color(.72f, .72f, .75f), _ => Oro };

    // ---------- fundidora ----------
    private static readonly int[] _lena = { Motor.Carbon, 78, 395, 392 };

    private static void Meter(Horno h, int id, int n)
    {
        if (Time.unscaledTime < _espera)
            return;
        _espera = Time.unscaledTime + .12f;
        n = Math.Min(n, Carga.Tengo(id));
        if (n <= 0)
            return;
        int van = Carga.Quitar(id, n);
        if (van <= 0)
        {
            Dice(T("No pude sacarlo de la mochila.", "Could not take it from your backpack."));
            return;
        }
        Minas.Meter(h, id, van, ok =>
        {
            if (ok < van)
            {
                Cosas.Dar(id, van - Math.Max(0, ok));
                Dice(ok < 0
        ? T("Quien aloja no contestó: te lo devolví.", "The host did not answer: you got it back.")
        : T("No le cabe más.", "It cannot hold more."));
            }
            _proxTengo = 0;
        });
        _proxTengo = 0;
    }

    private static void Sacar(Horno h, int id, int n)
    {
        if (Time.unscaledTime < _espera)
            return;
        _espera = Time.unscaledTime + .12f;
        int cabe = n;
        try
        {
            cabe = Carga.Caben(id);
        }
        catch { }
        n = Math.Min(n, cabe);
        if (n <= 0)
        {
            Dice(T("No te cabe más de eso en la mochila.", "Your backpack cannot hold more of that."));
            return;
        }
        Minas.Sacar(h, id, n, ok =>
        {
            Cosas.Dar(id, ok);
            _proxTengo = 0;
        });
    }

    // ---------- yunque ----------
    private static void Yunque(float an, float al)
    {
        Estilos_();
        var r = Marco_(an, al, 1140, 700, T("Yunque de herrero", "Blacksmith's anvil"));
        float y = r.y + 60;
        if (Boton(new Rect(r.x + 24, y, 190, 32), T("Recubrir armas", "Coat weapons"), true, Hoja == 0))
            Hoja = 0;
        if (Boton(new Rect(r.x + 222, y, 190, 32), T("Fabricar", "Make parts"), true, Hoja == 1))
            Hoja = 1;
        float qx = r.x + 440;
        foreach (int id in new[] { Motor.Carbon, Motor.Cobre, Motor.Hierro, Motor.Oro, Motor.Diamante, Motor.Solafita })
        {
            Icono(new Rect(qx, y, 30, 30), Icon(id), Tinta(id));
            Di(new Rect(qx + 34, y, 50, 30), Tengo(id).ToString(), Texto, Tengo(id) > 0 ? Color.white : Tenue);
            qx += 98;
        }
        var z = new Rect(r.x + 24, y + 46, r.width - 48, r.yMax - y - 90);
        if (Hoja == 0)
            Recubrir(z);
        else Fabricar(z);
    }

    private static Color Tinta(int id) =>
        Ingenieria.Retrato.Listo(id)
        ? Color.white
        : Color.Lerp(Color.white, id switch { Motor.Cobre or Motor.CobreCrudo => Color_(0), Motor.Hierro or Motor.HierroCrudo => Color_(1), Motor.Oro or Motor.OroCrudo or Motor.Solafita => Oro, Motor.Diamante => new Color(.5f, .9f, 1f), _ => Color.white }, .6f);

    private static bool Alcanza((int Id, int N)[] c)
    {
        foreach (var (id, n) in c) if (Tengo(id) < n)
            return false;
        return true;
    }

    private static float Costo(float x, float y, (int Id, int N)[] c)
    {
        foreach (var (id, n) in c)
        {
            bool hay = Tengo(id) >= n;
            Icono(new Rect(x, y, 30, 30), Icon(id), hay ? Tinta(id) : new Color(1, 1, 1, .35f));
            var s = $"{Tengo(id)}/{n}";
            Di(new Rect(x + 34, y, 60, 30), s, Texto, hay ? Verde : Lienzo.Rojo);
            x += 40 + Texto.CalcSize(new GUIContent(s)).x + 14;
        }
        return x;
    }

    private static bool Pagar((int Id, int N)[] c)
    {
        for (int i = 0; i < c.Length; i++)
            if (!Cosas.Quitar(c[i].Id, c[i].N))
            {
                for (int k = 0; k < i; k++)
                    Cosas.Dar(c[k].Id, c[k].N);
                Dice(T("No te alcanza el material.", "You do not have enough material."));
                return false;
            }
        return true;
    }

    private static void Recubrir(Rect z)
    {
        var l = Forja.Todas.Where(id => Forja.Sirve(id) && Tengo(id) > 0).ToList();
        Caja(new Rect(z.x, z.y, 290, z.height), Tarjeta);
        if (l.Count == 0)
        {
            Di(new Rect(z.x + 16, z.y + 16, 258, 80), T("No llevas armas de mano ni herramientas.", "You carry no melee weapons or tools."), Parrafo, Tenue);
            return;
        }
        if (!l.Contains(Elegida))
            Elegida = l[0];
        const int por = 9;
        int pags = (l.Count + por - 1) / por;
        _pag = Mathf.Clamp(_pag, 0, pags - 1);
        if (pags > 1)
        {
            if (Boton(new Rect(z.x + 8, z.yMax - 32, 40, 24), "<", _pag > 0))
                _pag--;
            Di(new Rect(z.x + 48, z.yMax - 32, 194, 24), $"{_pag + 1}/{pags}", MenorC, Tenue);
            if (Boton(new Rect(z.x + 242, z.yMax - 32, 40, 24), ">", _pag < pags - 1))
                _pag++;
        }
        for (int i = _pag * por; i < Math.Min(l.Count, (_pag + 1) * por); i++)
        {
            var c = new Rect(z.x + 8, z.y + 8 + (i - _pag * por) * 50, 274, 46);
            var e = Event.current;
            bool es = l[i] == Elegida, enc = c.Contains(e.mousePosition);
            Caja(c, es ? new Color(.27f, .30f, .54f) : enc ? new Color(.165f, .190f, .310f) : Viva);
            var m = Forja.Lleva(l[i]);
            Icono(new Rect(c.x + 6, c.y + 4, 38, 38), Icon(l[i]), m == Metal.Nada ? Color.white : Color.Lerp(Color.white, Forja.De(m), .7f));
            Di(new Rect(c.x + 52, c.y + 4, 216, 20), Modelos.Nombre(l[i]), Texto, Color.white);
            Di(new Rect(c.x + 52, c.y + 24, 216, 18), Forja.Nombre(m), Menor, m == Metal.Nada ? Tenue : Color.Lerp(Color.white, Forja.De(m), .7f));
            if (enc && e.type == EventType.MouseDown)
            {
                Elegida = l[i];
                e.Use();
            }
        }
        float x = z.x + 306, w = z.width - 306;
        var hoy = Forja.Lleva(Elegida);
        var uso = Motor.Para(Elegida);
        for (int i = 1; i <= 5; i++)
        {
            var m = (Metal)i;
            var d = Motor.Da(Elegida, m);
            var c = new Rect(x, z.y + (i - 1) * 92, w, 86);
            bool es = hoy == m;
            var tinte = Color.Lerp(Color.white, Forja.De(m), .75f);
            Caja(c, es ? Viva : Tarjeta);
            Caja(new Rect(c.x, c.y, 4, c.height), Forja.De(m));
            Di(new Rect(c.x + 18, c.y + 8, 150, 24), Forja.Nombre(m), Nombre, tinte);
            Di(new Rect(c.x + 18, c.y + 34, 160, 44), Para(m), Menor_, Tenue);
            float g = c.x + 190;
            void Dato(string n, float v, float tope)
            {
                Di(new Rect(g, c.y + 8, 82, 16), n, Menor, Tenue);
                Di(new Rect(g, c.y + 22, 82, 22), $"+{(v - 1) * 100:F0} %", Texto, Color.white);
                Barra(new Rect(g, c.y + 46, 68, 4), (v - 1) / tope, tinte);
                g += 86;
            }
            void Dan() => Dato(T("Daño", "Damage"), d.Dano, 1f);
            void Rap() => Dato(T("Rapidez", "Speed"), d.Vel, .6f);
            void Blo() => Dato(T("Bloqueo", "Blocking"), 1 + d.Bloqueo, .5f);
            void Can()
            {
                Di(new Rect(g, c.y + 8, 82, 16), T("Cansancio", "Effort"), Menor, Tenue);
                Di(new Rect(g, c.y + 22, 82, 22), $"−{(1 - d.Esfuerzo) * 100:F0} %", Texto, Color.white);
                Barra(new Rect(g, c.y + 46, 68, 4), (1 - d.Esfuerzo) / .5f, tinte);
                g += 86;
            }
            switch (uso)
            {
                case Uso.Pico:
                    Dato(T("Picar", "Mining"), d.Pico, 2.6f);
                    Rap();
                    Can();
                    Dan();
                    break;
                case Uso.Hacha:
                    Dato(T("Tala", "Felling"), d.Tala, 3.5f);
                    Dan();
                    Rap();
                    Blo();
                    break;
                case Uso.Filo:
                    Dan();
                    Rap();
                    Dato(T("Corte", "Cutting"), d.Corte, .6f);
                    Blo();
                    break;
                case Uso.Golpe:
                    Dan();
                    Dato(T("Derribo", "Knockdown"), 1 + d.Derriba, .22f);
                    Rap();
                    Blo();
                    break;
                case Uso.Lanza:
                    Dan();
                    Can();
                    Rap();
                    Blo();
                    break;
                default:
                    Rap();
                    Dan();
                    break;
            }
            var co = Motor.Cuesta(m);
            Costo(c.x + 188, c.y + 53, co);
            bool si = Alcanza(co);
            if (Flujo.Grande(new Rect(c.xMax - 176, c.y + 24, 160, 38), es ? T("Puesto", "Applied")
            : !si ? T("Te falta metal", "Not enough")
            : hoy == Metal.Nada ? T("Recubrir", "Coat")
            : T("Cambiar", "Replace"), Flujo.Tuyo, si && !es)
            && Time.unscaledTime > _espera)
            {
                _espera = Time.unscaledTime + .3f;
                if (Pagar(co))
                {
                    Forja.Forjar(Elegida, m);
                    Ruidos.Golpe("martillo", .8f);
                    Ruidos.Golpe("listo", .6f);
                    Bien(T($"{Modelos.Nombre(Elegida)}: ahora es de {Forja.Nombre(m).ToLower()}", $"{Modelos.Nombre(Elegida)}: now {Forja.Nombre(m).ToLower()}", $"{Modelos.Nombre(Elegida)}：现在是{Forja.Nombre(m)}"));
                }
                _proxTengo = 0;
            }
        }
        Di(new Rect(x, z.y + 5 * 92 + 2, w, 20), T("Un arma lleva un solo metal: cambiarlo no devuelve el anterior.", "A weapon holds one metal: replacing it does not return the old one."), Menor, Tenue);
    }

    private static GUIStyle _m2;
    private static GUIStyle Menor_ =>
    _m2 ??= new GUIStyle(Menor) { wordWrap = true, alignment = TextAnchor.UpperLeft };
    private static string Para(Metal m) =>
        m switch { Metal.Cobre => T("Barato. Un primer empujón para todo.", "Cheap. A first boost to everything."), Metal.Hierro => T("Fuerte. El pico ya saca oro y diamante.", "Strong. The pickaxe mines gold and diamond."), Metal.Oro => T("El más rápido y el más liviano.", "The fastest and the lightest."), Metal.Diamante => T("Mucho más daño. El hacha tala el triple.", "Far more damage. Axes fell three times faster."), _ => T("Lo mejor de lo mejor.", "The very best.") };
#if PRUEBA
    internal static void PMeter(Horno h, int id, int n)
    {
        _espera = 0;
        Meter(h, id, n);
    }

    internal static void PSacar(Horno h, int id, int n)
    {
        _espera = 0;
        Sacar(h, id, n);
    }

    internal static bool PFabricar(int k)
    {
        var f = Fabricas[k];
        if (!Pagar(f.De))
            return false;
        Cosas.Dar(f.Da, f.N);
        return true;
    }

    internal static bool PForjar(int id, Metal m)
    {
        if (!Pagar(Motor.Cuesta(m)))
            return false;
        Forja.Forjar(id, m);
        return true;
    }
#endif
}
