// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// El diario de la noche roja: encantar armas, la próxima luna, las tumbas y los jefes. Lejos del altar se puede leer todo, pero no encantar.
using System;
using System.Collections.Generic;
using System.Linq;
using Comun;
using SonsSdk;
using TheForest.Utils;
using UnityEngine;
using static Comun.Idioma;
using static Comun.Lienzo;
namespace NocheRoja;

internal static class Ventana
{
    private static (int, int) _seguro;
    private static float _seguroHasta;
    internal static bool Abierta;
    internal static int Hoja;
    private static int _sel;
    private static float _abrio, _proxCuenta, _diceHasta, _llama;
    private static bool _junto;
    private static string _dice;
    private static Color _diceColor;
    private static readonly Dictionary<int, Texture> _ic = new();
    private static readonly List<int> _armas = new();

    internal static Texture Icon(int id)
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

    private static GUIStyle _chica;

    internal static void Abrir(int hoja = -1)
    {
        if (Abierta || LocalPlayer.IsInInventory || !Juego.Activo)
            return;
        Modelos.Cargar("NocheRoja", "NocheRoja.bin");
        Abierta = true;
        if (hoja >= 0)
            Hoja = hoja;
        _abrio = Time.unscaledTime;
        _proxCuenta = 0;
        _llama = 0;
        _dice = null;
        Soltar(true);
    }

    internal static void Cerrar()
    {
        if (!Abierta)
            return;
        Abierta = false;
        Soltar(false);
    }

    internal static void Paso(float t)
    {
        if (Abierta)
        {
            if (Input.GetKeyDown(KeyCode.Escape)
                || t > _abrio + .3f
                && (Input.GetKeyDown(Config.Tecla.Value) || Input.GetKeyDown(Config.TeclaUsar.Value)))
            {
                Cerrar();
                return;
            }
            if (Input.GetKeyDown(KeyCode.Tab))
                Hoja = (Hoja + 1) % 5;
            for (int i = 0; i < 5; i++)
                if (Input.GetKeyDown(KeyCode.Alpha1 + i))
                    Hoja = i;
            if (t > _proxCuenta)
            {
                _proxCuenta = t + .7f;
                _junto = Altar.Junto();
                _armas.Clear();
                foreach (int id in Encantos.Todas)
                {
                    try
                    {
                        if (Juego.Existe(id) && LocalPlayer.Inventory.AmountOf(id) > 0)
                            _armas.Add(id);
                    }
                    catch { }
                }
                if (!_armas.Contains(_sel))
                    _sel = _armas.Count > 0 ? _armas[0] : 0;
                if (Hoja == 4)
                    foreach (var a in Motor.Tienda)
                        _bolsa[a.Id] = Encantos.Cuantos(a.Id);
            }
            return;
        }
        if (Cursor.lockState != CursorLockMode.Locked || LocalPlayer.IsInInventory)
            return;
        if (Input.GetKeyDown(Config.Tecla.Value))
            Abrir();
        else if (Input.GetKeyDown(Config.TeclaUsar.Value) && Altar.Cerca())
            Abrir(0);
    }

    private static void Dice(string s, Color c)
    {
        _dice = s;
        _diceColor = c;
        _diceHasta = Time.unscaledTime + 4f;
    }

    private static readonly Color Rojo_ = Vista.Sangre, Carta = new(.115f, .075f, .070f, 1f), Papel = new(.065f, .040f, .038f, .975f), Fila_ = new(.19f, .10f, .09f, 1f);
    private const float W = 1040, H = 660;

    internal static void Dibujar(float an, float al)
    {
        var r = new Rect((an - W) / 2, (al - H) / 2, W, H);
        Caja(r, Papel);
        Caja(new Rect(r.x, r.y, W, 3), Rojo_);
        Icono(new Rect(r.x + 22, r.y + 14, 34, 34), Modelos.Tex("ic_luna", false), Rojo_);
        Di(new Rect(r.x + 66, r.y + 14, 260, 34), T("Noche roja", "Blood moon"), Titulo, Color.white);
        string[] h = { T("Armas", "Weapons"), T("La luna", "The moon"), T("Tumbas", "Graves"), T("Jefes", "Bosses"), T("Tienda", "Shop") };
        for (int i = 0; i < 5; i++)
            if (Boton(new Rect(r.x + 262 + i * 118, r.y + 16, 112, 30), h[i], true, Hoja == i))
            {
                Hoja = i;
                _proxCuenta = 0;
            }
        Di(new Rect(r.xMax - 164, r.y + 14, 140, 34), T("Esc para cerrar", "Esc to close"), Derecha, Tenue);
        float y = r.y + 60;
        Caja(new Rect(r.x + 20, y, W - 40, 44), Carta);
        Icono(new Rect(r.x + 32, y + 8, 28, 28), Modelos.Tex("ic_alma", false), new Color(1f, .45f, .38f));
        Di(new Rect(r.x + 68, y + 8, 200, 28), T($"{Encantos.Almas} almas", $"{Encantos.Almas} souls"), Nombre, Color.white);
        for (byte i = 1; i <= 5; i++)
        {
            float x = r.x + 250 + (i - 1) * 152;
            int n = Encantos.Reliquias[i];
            Icono(new Rect(x, y + 9, 26, 26), Modelos.Tex("ic_r" + i, false), n > 0 ? Textos.Color_(i) : new Color(1, 1, 1, .22f));
            Di(new Rect(x + 32, y + 8, 116, 28), $"{Textos.Reliquia((Jefe)i)}: {n}", Texto, n > 0 ? Color.white : Tenue);
        }
        var z = new Rect(r.x + 20, y + 56, W - 40, r.yMax - y - 56 - 44);
        switch (Hoja)
        {
            case 0:
                Armas(z);
                break;
            case 1:
                Luna(z);
                break;
            case 2:
                Tumbas(z);
                break;
            case 3:
                Jefes(z);
                break;
            default:
                Tienda(z);
                break;
        }
        string pie = _dice != null && Time.unscaledTime < _diceHasta ? _dice
            : Hoja is not (0 or 4) ? ""
            : Juego.Altares.L.Count == 0 && !_junto ? T("Construye un altar de sangre para encantar y comprar (libro de planos, hoja Noche roja).", "Build a blood altar to enchant and buy (blueprint book, Blood moon page).")
            : !_junto ? T("Para encantar y comprar hay que estar junto al altar.", "You need to be next to the altar to enchant and buy.")
            : "";
        Di(new Rect(r.x + 24, r.yMax - 36, W - 48, 24), pie, Texto, pie == _dice ? _diceColor : Ambar);
    }

    private static void Armas(Rect z)
    {
        const float A = 330;
        if (_armas.Count == 0)
        {
            Di(new Rect(z.x + 8, z.y + 10, 700, 24), T("No llevas ninguna arma que se pueda encantar.", "You are not carrying any weapon that can be enchanted."), Texto, Tenue);
            return;
        }
        int cols = _armas.Count > 12 ? 2 : 1;
        float al = 37.5f, w = cols == 1 ? A : (A - 6) / 2;
        for (int i = 0; i < _armas.Count; i++)
        {
            int id = _armas[i];
            var c = new Rect(z.x + i / 12 * (w + 6), z.y + i % 12 * al, w, al - 4);
            bool es = id == _sel, enc = c.Contains(Event.current.mousePosition);
            Caja(c, es ? Fila_ : enc ? new Color(.15f, .09f, .085f) : Carta);
            if (es)
                Caja(new Rect(c.x, c.y, 3, c.height), Rojo_);
            Icono(new Rect(c.x + 8, c.y + 3, 27, 27), Icon(id), Color.white);
            bool tiene = Encantos.Mias.TryGetValue(id, out var m);
            Di(new Rect(c.x + 42, c.y + 6, w - (tiene ? 100 : 48), 20), Modelos.Nombre(id), cols == 1 ? Texto : Menor, Color.white);
            if (tiene)
            {
                Icono(new Rect(c.xMax - 52, c.y + 6, 20, 20), Modelos.Tex("ic_e" + (byte)m.E, false), Textos.Color_((byte)m.E));
                Di(new Rect(c.xMax - 30, c.y + 6, 26, 20), Textos.Romano(m.N), Centro, Textos.Color_((byte)m.E));
            }
            if (enc && Event.current.type == EventType.MouseDown)
            {
                _sel = id;
                Event.current.Use();
            }
        }
        float x = z.x + A + 20, y = z.y, an = z.width - A - 20;
        Encantos.Mias.TryGetValue(_sel, out var ya);
        Caja(new Rect(x, y, an, 98), Carta);
        Icono(new Rect(x + 14, y + 10, 52, 52), Icon(_sel), Color.white);
        Di(new Rect(x + 80, y + 10, an - 90, 24), Modelos.Nombre(_sel), Nombre, Color.white);
        Di(new Rect(x + 80, y + 38, an - 90, 20), ya.E == 0
        ? T("Sin encantar", "Not enchanted")
        : $"{Textos.De(ya.E)} {Textos.Romano(ya.N)}: {Textos.Hace(ya.E, ya.N)}", Texto, ya.E == 0 ? Tenue : Textos.Color_((byte)ya.E));
        int re = Encantos.Reforzada(_sel);
        bool lleno = re >= Motor.Refuerzos;
        int cu = Motor.CuestaRefuerzo(re + 1);
        for (int i = 0; i < Motor.Refuerzos; i++)
            Caja(new Rect(x + 14 + i * 11, y + 74, 8, 12), i < re ? Metal : new Color(1, 1, 1, .12f));
        Di(new Rect(x + 80, y + 69, 330, 20), re == 0
        ? T("Sin reforzar", "Not reinforced")
        : T($"Refuerzo {re}: +{Mas(re)} % de daño", $"Reinforced {re}: +{Mas(re)}% damage"), Texto, re == 0 ? Tenue : Metal);
        if (lleno)
            Di(new Rect(x + an - 236, y + 62, 220, 30), T("Al máximo", "Maxed out"), Derecha, Metal);
        else
        {
            Icono(new Rect(x + an - 262, y + 66, 20, 20), Modelos.Tex("ic_alma", false), new Color(1f, .45f, .38f));
            Di(new Rect(x + an - 238, y + 65, 60, 22), cu.ToString(), Texto, Encantos.Almas >= cu ? Color.white : Rojo);
            if (Boton(new Rect(x + an - 170, y + 60, 154, 32), T($"Reforzar: +{Mas(re + 1)} %", $"Reinforce: +{Mas(re + 1)}%"), _junto && Encantos.Almas >= cu)
            && Encantos.Reforzar(_sel))
                Dice(T($"{Modelos.Nombre(_sel)}: +{Mas(re + 1)} % de daño", $"{Modelos.Nombre(_sel)}: +{Mas(re + 1)}% damage"), Metal);
        }
        y += 104;
        for (byte i = 1; i <= 5; i++)
        {
            var e = (Encanto)i;
            var col = Textos.Color_(i);
            var p = Encantos.Precio(_sel, e);
            bool tope = p.Nivel > 3;
            int n = Math.Min(p.Nivel, 3);
            var c = new Rect(x, y, an, 72);
            Caja(c, Carta);
            Caja(new Rect(c.x, c.y, 3, c.height), col);
            Icono(new Rect(c.x + 14, c.y + 15, 42, 42), Modelos.Tex("ic_e" + i, false), col);
            Di(new Rect(c.x + 70, c.y + 9, 330, 22), $"{Textos.De(e)} {Textos.Romano(n)}", Nombre, Color.white);
            Di(new Rect(c.x + 70, c.y + 31, 330, 18), Textos.Hace(e, n), Menor, Claro);
            Di(new Rect(c.x + 70, c.y + 49, 330, 18), T("Reliquia de ", "Relic from ") + Textos.De((Jefe)i), Menor, Tenue);
            if (tope)
                Di(new Rect(c.xMax - 236, c.y + 20, 220, 30), T("Al máximo", "Maxed out"), Derecha, col);
            else
            {
                Icono(new Rect(c.xMax - 262, c.y + 14, 20, 20), Modelos.Tex("ic_alma", false), new Color(1f, .45f, .38f));
                Di(new Rect(c.xMax - 238, c.y + 13, 60, 22), p.Almas.ToString(), Texto, Encantos.Almas >= p.Almas ? Color.white : Rojo);
                Icono(new Rect(c.xMax - 262, c.y + 38, 20, 20), Modelos.Tex("ic_r" + i, false), col);
                Di(new Rect(c.xMax - 238, c.y + 37, 60, 22), p.Reliquias.ToString(), Texto, Encantos.Reliquias[i] >= p.Reliquias ? Color.white : Rojo);
                bool cambia = p.Nivel == 1 && ya.E != 0, seguro = cambia && _seguro == (_sel, i) && Time.unscaledTime < _seguroHasta;
                if (Boton(new Rect(c.xMax - 170, c.y + 20, 154, 32), p.Nivel > 1 ? T("Mejorar", "Upgrade")
                : seguro ? T("¿Seguro?", "Sure?")
                : cambia ? T("Reemplazar", "Replace")
                : T("Encantar", "Enchant"), _junto && Encantos.Puede(_sel, e)))
                    if (cambia && !seguro)
                    {
                        _seguro = (_sel, i);
                        _seguroHasta = Time.unscaledTime + 4f;
                        Dice(T($"Se pierde {Textos.De(ya.E)} {Textos.Romano(ya.N)}. Pulsa otra vez para cambiarlo.", $"You lose {Textos.De(ya.E)} {Textos.Romano(ya.N)}. Click again to change it."), Rojo);
                    }
                    else if (Encantos.Encantar(_sel, e))
                        Dice(T($"{Modelos.Nombre(_sel)}: {Textos.De(e)} {Textos.Romano(n)}", $"{Modelos.Nombre(_sel)}: {Textos.De(e)} {Textos.Romano(n)}"), col);
            }
            y += 78;
        }
    }

    private static readonly Color Metal = new(.62f, .72f, 1f);
    private static string Mas(int n) =>
    ((Motor.Refuerzo(n) - 1) * 100).ToString("0");

    private static void Tienda(Rect z)
    {
        float w = (z.width - 32) / 5;
        for (byte i = 1; i <= 5; i++)
        {
            var c = new Rect(z.x + (i - 1) * (w + 8), z.y, w, 92);
            var col = Textos.Color_(i);
            Caja(c, Carta);
            Caja(new Rect(c.x, c.y, 3, c.height), col);
            Icono(new Rect(c.x + 14, c.y + 10, 34, 34), Modelos.Tex("ic_r" + i, false), col);
            Di(new Rect(c.x + 58, c.y + 8, w - 62, 20), Textos.Reliquia((Jefe)i), Texto, Color.white);
            Di(new Rect(c.x + 58, c.y + 28, w - 62, 18), T("Para: ", "For: ") + Textos.De((Encanto)i), Menor, Tenue);
            if (Boton(new Rect(c.x + 14, c.y + 54, w - 26, 28), T($"1 por {Motor.PrecioReliquia} almas", $"1 for {Motor.PrecioReliquia} souls"), _junto && Encantos.Almas >= Motor.PrecioReliquia)
                && Encantos.Canjear((Jefe)i))
                Dice(T($"Reliquia: {Textos.Reliquia((Jefe)i)}", $"Relic: {Textos.Reliquia((Jefe)i)}"), col);
        }
        float y0 = z.y + 102, h = 72, a4 = (z.width - 24) / 4;
        int k = 0;
        for (int i = 0; i < Motor.Tienda.Length; i++)
        {
            var a = Motor.Tienda[i];
            if (!Juego.Existe(a.Id))
                continue;
            var c = new Rect(z.x + k % 4 * (a4 + 8), y0 + k / 4 * (h + 6), a4, h);
            k++;
            var (t, cabe) = _bolsa.TryGetValue(a.Id, out var b) ? b : (0, 0);
            bool si = t + a.N <= cabe;
            string n = Modelos.Nombre(a.Id);
            Caja(c, Carta);
            Icono(new Rect(c.x + 8, c.y + 12, 46, 46), Icon(a.Id), Color.white);
            Di(new Rect(c.x + 62, c.y + 5, a4 - 66, 20), $"{n} ×{a.N}", n.Length > 26 ? _chica ??= new GUIStyle(Menor) { fontSize = Menor.fontSize - 2 }
            : n.Length > 18 ? Menor
            : Texto, Color.white);
            Di(new Rect(c.x + 62, c.y + 23, a4 - 66, 17), T($"Llevas {t} de {cabe}", $"You have {t} of {cabe}"), Menor, Tenue);
            if (Boton(new Rect(c.x + 62, c.y + 42, a4 - 72, 24), si ? T($"{a.Precio} almas", $"{a.Precio} souls") : T("No te cabe", "No room"), _junto && si && Encantos.Almas >= a.Precio)
                && Encantos.Comprar(i))
            {
                _proxCuenta = 0;
                Dice($"+{a.N} {n}", Verde);
            }
        }
    }

    private static readonly Dictionary<int, (int, int)> _bolsa = new();

    private static void Luna(Rect z)
    {
        var M = Juego.M;
        double h = Juego.Hora();
        int dia = (int)(h / 24);
        double hoy = h - dia * 24;
        int noche = hoy < Motor.Acaba ? dia - 1 : dia, q = M.Proxima - noche;
        string s, s2;
        if (M.Noche != null)
        {
            s = T("La luna está roja", "The moon is red");
            s2 = T("Aguanten hasta la última oleada para ganar el cofre.", "Hold out until the last wave to earn the chest.");
        }
        else if (M.Proxima < 0)
        {
            bool sin = !Tropas.SeSuelen();
            s = sin
            ? T("Esta partida no tiene enemigos", "This world has no enemies")
            : T("Las noches rojas están apagadas", "Blood moons are turned off");
            s2 = sin
            ? T("Sin ellos no hay noches rojas ni tumbas. Se prenden en la dificultad de la partida.", "Without them there are no blood moons or graves. Turn them on in the world's difficulty.")
            : T("Se prenden en el panel de los mods (F4), en Noche roja.", "Turn them on in the mod panel (F4), under Blood Moon.");
        }
        else if (q <= 0)
        {
            s = T("Es esta noche", "It is tonight");
            s2 = T("Empieza a las 8:30 de la noche, donde estén reunidos.", "It starts at 8:30 PM, wherever you are gathered.");
        }
        else
        {
            s = q == 1
            ? T("Es mañana en la noche", "It is tomorrow night")
            : T($"Faltan {q} noches", $"{q} nights to go");
            s2 = T("La mañana de ese día sale un aviso.", "You get a warning that morning.");
        }
        Caja(new Rect(z.x, z.y, z.width, 116), Carta);
        Icono(new Rect(z.x + 24, z.y + 18, 80, 80), Modelos.Tex("ic_luna", false), Rojo_);
        Di(new Rect(z.x + 128, z.y + 22, 500, 36), s, Titulo, Color.white);
        Di(new Rect(z.x + 128, z.y + 60, 620, 24), s2, Texto, Claro);
        bool pide = Time.unscaledTime < _llama;
        if (M.Noche == null
        && M.Proxima >= 0
        && q > 0
        && Boton(new Rect(z.xMax - 236, z.y + 40, 216, 34), pide
        ? T("¿Seguro? Será esta noche", "Sure? It will be tonight")
        : T("Adelantarla a esta noche", "Bring it to tonight"), true, pide))
        {
            if (!pide)
                _llama = Time.unscaledTime + 4f;
            else
            {
                _llama = 0;
                Juego.Pedir(Pide.Llamar, 0, x => Dice(x == null
                ? T("No se pudo.", "It could not be done.")
                : T("Listo: esta noche sale la luna roja.", "Done: the blood moon rises tonight."), x == null ? Rojo : Verde));
            }
        }
        float y = z.y + 128, w = (z.width - 24) / 4;
        (string, int, string)[] d = { (T("Noches aguantadas", "Nights survived"), M.Nivel, "ic_luna"), (T("Se les escaparon", "Got away"), M.Perdidas, "ic_calavera"), (T("Tumbas saqueadas", "Graves looted"), M.Saqueadas, "ic_tumba"), (T("Jefes caídos", "Bosses slain"), M.Jefes, "ic_jefe") };
        for (int i = 0; i < 4; i++)
        {
            var c = new Rect(z.x + i * (w + 8), y, w, 74);
            Caja(c, Carta);
            Icono(new Rect(c.x + 14, c.y + 18, 38, 38), Modelos.Tex(d[i].Item3, false), Rojo_);
            Di(new Rect(c.x + 64, c.y + 8, 100, 36), d[i].Item2.ToString(), Izq, Color.white);
            Di(new Rect(c.x + 64, c.y + 44, w - 70, 20), d[i].Item1, Menor, Claro);
        }
        y += 88;
        string[] g = { T("Cada noche roja que aguanten hace la siguiente más dura, y su cofre mejor.", "Every blood moon you survive makes the next one harder, and its chest better."), T("Salen de tumbas alrededor de donde estén reunidos. Si hay un altar cerca, van contra él.", "They rise from graves around wherever you are gathered. If an altar is near, they go for it."), T("Entre oleadas hay unos segundos para recargar. En la última viene un jefe con un poder.", "You get a few seconds to reload between waves. A boss with a power comes in the last one."), T("Si amanece antes de terminar, se queman, pero no dejan cofre.", "If dawn comes before you finish, they burn away but leave no chest."), T("Cada enemigo de estas peleas da almas a todos. Las reliquias salen de los cofres con jefe o se cambian por almas en el altar.", "Every enemy in these fights gives souls to everyone. Relics come from boss chests, or from trading souls at the altar.") };
        foreach (var l in g)
        {
            Caja(new Rect(z.x + 6, y + 9, 6, 6), Rojo_);
            Di(new Rect(z.x + 24, y, z.width - 30, 24), l, Texto, Claro);
            y += 30;
        }
    }

    private static GUIStyle _iz;
    private static GUIStyle Izq =>
    _iz ??= new GUIStyle(Numero) { alignment = TextAnchor.MiddleLeft };
    private static int _pag;

    private static void Tumbas(Rect z)
    {
        var yo = LocalPlayer.Transform.position;
        var l = Juego.M.Tumbas.Where(t => t.Estado != Estado.Vacia).OrderBy(t => Motor.Lejos(t.X, t.Z, yo.x, yo.z)).ToList();
        if (l.Count == 0)
        {
            Di(new Rect(z.x + 8, z.y + 10, 800, 24), !Tropas.SeSuelen() ? T("Esta partida no tiene enemigos, así que tampoco hay tumbas malditas.", "This world has no enemies, so there are no cursed graves either.")
            : Juego.M.Tumbas.Count == 0 && !Config.Tumbas.Value ? T("Las tumbas malditas están apagadas en los ajustes.", "Cursed graves are turned off in the settings.")
            : T("No hay tumbas por ahora. Van apareciendo por la isla.", "No graves for now. They keep appearing across the island."), Texto, Tenue);
            return;
        }
        const int N = 8;
        int pags = (l.Count + N - 1) / N;
        _pag = Mathf.Clamp(_pag, 0, pags - 1);
        float y = z.y;
        foreach (var t in l.Skip(_pag * N).Take(N))
        {
            var c = new Rect(z.x, y, z.width, 52);
            Caja(c, t.Num == Vista.Rastro ? Fila_ : Carta);
            for (int i = 0; i < 3; i++)
                Icono(new Rect(c.x + 12 + i * 26, c.y + 14, 24, 24), Modelos.Tex("ic_calavera", false), i < t.Calaveras ? Rojo_ : new Color(1, 1, 1, .12f));
            Di(new Rect(c.x + 104, c.y + 6, 260, 22), Textos.Tumba(t.Calaveras), Nombre, Color.white);
            Di(new Rect(c.x + 104, c.y + 28, 420, 18), Textos.Botin(t.Calaveras), Menor, Claro);
            float d = (float)Motor.Lejos(t.X, t.Z, yo.x, yo.z);
            Di(new Rect(c.x + 540, c.y + 14, 260, 24), T($"{Textos.Metros(d)} al {Textos.Rumbo(t.X - yo.x, t.Z - yo.z)}", $"{Textos.Metros(d)} {Textos.Rumbo(t.X - yo.x, t.Z - yo.z)}"), Texto, Hueso_);
            if (t.Estado == Estado.Peleando)
                Di(new Rect(c.xMax - 180, c.y + 11, 164, 30), T("En pelea", "Fighting"), Derecha, Rojo_);
            else if (Boton(new Rect(c.xMax - 146, c.y + 11, 130, 30), t.Num == Vista.Rastro ? T("Siguiendo", "Tracking") : T("Seguir", "Track"), true, t.Num == Vista.Rastro))
                Vista.Rastro = t.Num == Vista.Rastro ? (ushort)0 : t.Num;
            y += 56;
        }
        if (pags > 1)
        {
            if (Boton(new Rect(z.x, y + 2, 40, 26), "‹", _pag > 0))
                _pag--;
            Di(new Rect(z.x + 44, y + 2, 60, 26), $"{_pag + 1} / {pags}", Centro, Claro);
            if (Boton(new Rect(z.x + 108, y + 2, 40, 26), "›", _pag < pags - 1))
                _pag++;
        }
    }

    private static readonly Color Hueso_ = Vista.Hueso;

    private static void Jefes(Rect z)
    {
        float y = z.y;
        for (byte i = 1; i <= 5; i++)
        {
            var j = (Jefe)i;
            var col = Textos.Color_(i);
            var c = new Rect(z.x, y, z.width, 84);
            Caja(c, Carta);
            Caja(new Rect(c.x, c.y, 3, c.height), col);
            Icono(new Rect(c.x + 18, c.y + 18, 48, 48), Modelos.Tex("ic_jefe", false), col);
            Di(new Rect(c.x + 86, c.y + 12, 400, 26), Textos.De(j), Nombre, Color.white);
            Di(new Rect(c.x + 86, c.y + 42, 560, 22), Textos.Poder(j), Texto, Claro);
            Icono(new Rect(c.xMax - 318, c.y + 24, 36, 36), Modelos.Tex("ic_r" + i, false), col);
            Di(new Rect(c.xMax - 272, c.y + 18, 256, 22), Textos.Reliquia(j), Nombre, col);
            Di(new Rect(c.xMax - 272, c.y + 44, 256, 20), T("Sirve para: ", "Used for: ") + Textos.De((Encanto)i), Menor, Claro);
            y += 90;
        }
    }
}
