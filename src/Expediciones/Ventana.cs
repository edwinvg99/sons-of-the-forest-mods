// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// La ventana del tablero: encargos, tienda, talentos, bitácora y guía. Lejos del tablero se puede leer todo, pero no aceptar ni comprar.
using System;
using System.Collections.Generic;
using System.Linq;
using Comun;
using SonsSdk;
using TheForest.Utils;
using UnityEngine;
using static Comun.Idioma;
using static Comun.Lienzo;
namespace Expediciones;

internal static class Ventana
{
    internal static bool Abierta;
    private static int _hoja;
    private static ushort _sel;
    private static float _abrio, _proxCuenta, _espera;
    private static bool _junto;
    private static string _dice;
    private static float _diceHasta;
    private static Color _diceColor;
    private static readonly Dictionary<int, int> _tengo = new();
    private static readonly Dictionary<int, Texture> _ic = new();

    internal static void Abrir(int hoja = -1)
    {
        if (Abierta || LocalPlayer.IsInInventory)
            return;
        Abierta = true;
        if (hoja >= 0)
            _hoja = hoja;
        _abrio = Time.unscaledTime;
        _proxCuenta = 0;
        _dice = null;
        Soltar(true);
    }

    internal static void Cerrar()
    {
        if (!Abierta) return;
        Abierta = false;
        Soltar(false);
    }

    internal static void Paso()
    {
        float t = Time.unscaledTime;
        if (Abierta)
        {
            if (Input.GetKeyDown(KeyCode.Escape)
                || t > _abrio + .3f
                && (Input.GetKeyDown(Config.Tecla.Value) || Input.GetKeyDown(Config.TeclaUsar.Value))
                || LocalPlayer.Transform == null)
            {
                Cerrar();
                return;
            }
            if (Input.GetKeyDown(KeyCode.Tab))
                _hoja = (_hoja + 1) % 5;
            for (int i = 0; i < 5; i++)
                if (Input.GetKeyDown(KeyCode.Alpha1 + i))
                    _hoja = i;
            if (t > _proxCuenta)
            {
                _proxCuenta = t + .5f;
                _junto = Expe.JuntoAlTablero();
                _tengo.Clear();
            }
            return;
        }
        if (Cursor.lockState != CursorLockMode.Locked || LocalPlayer.IsInInventory)
        {
            Vista.Cerca = false;
            return;
        }
        if (Input.GetKeyDown(Config.Tecla.Value))
        {
            Abrir();
            return;
        }
        if (Tablero.Todos.Count == 0)
        {
            Vista.Cerca = false;
            return;
        }
        bool c = false;
        var cam = LocalPlayer.MainCamTr;
        foreach (var o in Tablero.Todos)
            if (o != null)
            {
                var p = o.transform.position + Vector3.up * 1.2f;
                if ((p - cam.position).sqrMagnitude < 3.2f * 3.2f && Vector3.Angle(cam.forward, p - cam.position) < 42f)
                    c = true;
            }
        Vista.Cerca = c;
        if (c && Input.GetKeyDown(Config.TeclaUsar.Value))
            Abrir(0);
    }

    private static int Tengo(int id)
    {
        if (!_tengo.TryGetValue(id, out int n))
        {
            try
            {
                n = LocalPlayer.Inventory.AmountOf(id);
            }
            catch { }
            _tengo[id] = n;
        }
        return n;
    }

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

    private static void Dice(string s, Color c)
    {
        _dice = s;
        _diceColor = c;
        _diceHasta = Time.unscaledTime + 4f;
    }

    private static void Pide_(Pide q, ushort n, int a, int b, Action<int> bien)
    {
        if (Time.unscaledTime < _espera)
            return;
        _espera = Time.unscaledTime + .35f;
        Expe.Pedir(q, n, a, b, r =>
        {
            _proxCuenta = 0;
            if (r == null)
                Dice(T("No se pudo hacer.", "It could not be done."), Rojo);
            else
                bien?.Invoke(r.Value);
        });
    }

    private const float W = 1060, H = 700;

    internal static void Dibujar(float an, float al)
    {
        var M = Expe.M;
        var r = new Rect((an - W) / 2, (al - H) / 2, W, H);
        Caja(r, Fondo);
        Caja(new Rect(r.x, r.y, W, 3), Oro);
        Di(new Rect(r.x + 24, r.y + 14, 260, 34), T("Expediciones", "Expeditions"), Titulo, Color.white);
        string[] h = { T("Encargos", "Contracts"), T("Tienda", "Shop"), T("Talentos", "Talents"), T("Bitácora", "Journal"), T("Guía", "Guide") };
        float x = r.x + 250;
        for (int i = 0; i < 5; i++)
        {
            if (Boton(new Rect(x, r.y + 16, 112, 30), h[i], true, _hoja == i))
                _hoja = i;
            x += 120;
        }
        Di(new Rect(r.xMax - 164, r.y + 14, 140, 34), T("Esc para cerrar", "Esc to close"), Derecha, Tenue);
        // el rango y las fichas, siempre a la vista
        int ra = M.Rango;
        float y = r.y + 60;
        Caja(new Rect(r.x + 20, y, W - 40, 46), Tarjeta);
        Di(new Rect(r.x + 34, y + 4, 420, 22), (Comun.Idioma.Chino
        ? $"{ra} 级 · {Textos.Rango(ra)}"
        : T($"Rango {ra} · {Textos.Rango(ra)}", $"Rank {ra} · {Textos.Rango(ra)}")), Nombre, Oro);
        int de = Motor.Pide(ra), a = ra >= Motor.Rangos ? de : Motor.Pide(ra + 1);
        Barra(new Rect(r.x + 34, y + 32, 420, 5), ra >= Motor.Rangos ? 1 : (M.Fama - de) / (float)(a - de), Oro);
        Di(new Rect(r.x + 466, y + 22, 200, 20), ra >= Motor.Rangos
        ? T("Rango máximo", "Top rank")
        : (Comun.Idioma.Chino
        ? $"{M.Fama} / {a} 声望"
        : T($"{M.Fama} de {a} de fama", $"{M.Fama} of {a} fame")), Menor, Tenue);
        Di(new Rect(r.xMax - 420, y + 10, 150, 26), (Comun.Idioma.Chino ? $"{M.Fichas} 代币" : T($"{M.Fichas} fichas", $"{M.Fichas} tokens")), Nombre, Color.white);
        int cu = M.CuestaExtraer;
        if (Boton(new Rect(r.xMax - 250, y + 8, 216, 30), cu == 0
        ? T("Extracción gratis", "Free extraction")
        : (Comun.Idioma.Chino
        ? $"撤离 · {cu} 代币"
        : T($"Extracción · {cu} fichas", $"Extraction · {cu} tokens")), M.Fichas >= cu && Expe.Tableros.Count > 0 && !_junto))
            Extraer();
        y += 58;
        var z = new Rect(r.x + 20, y, W - 40, r.yMax - y - 46);
        switch (_hoja)
        {
            case 0:
                Encargos(z);
                break;
            case 1:
                Tienda(z);
                break;
            case 2:
                Talento(z);
                break;
            case 3:
                Bitacora(z);
                break;
            default:
                Guia(z);
                break;
        }
        string pie = _dice != null && Time.unscaledTime < _diceHasta ? _dice
            : Expe.Tableros.Count == 0 ? T("Construye un tablero de expediciones para empezar (libro de planos, hoja Expediciones).", "Build an expeditions board to begin (blueprint book, Expeditions page).")
            : !_junto ? T("Para aceptar, entregar y comprar hay que estar junto al tablero.", "You need to be next to the board to accept, deliver and buy.")
            : "";
        Di(new Rect(r.x + 24, r.yMax - 36, W - 48, 24), pie, Texto, pie == _dice ? _diceColor : Ambar);
    }

    private static void Extraer()
    {
        var y = LocalPlayer.Transform.position;
        if (Expe.Hostil(y, 35f))
        {
            Dice(T("Hay enemigos demasiado cerca.", "Enemies are too close."), Rojo);
            return;
        }
        if (!LocalPlayer.FpCharacter.Grounded)
        {
            Dice(T("Hay que estar en el suelo.", "You need to be on the ground."), Rojo);
            return;
        }
        Pide_(Pide.Extraer, 0, 0, 0, _ =>
        {
            Vector3 m = Expe.Tableros[0];
            foreach (var b in Expe.Tableros)
                if ((b - y).sqrMagnitude < (m - y).sqrMagnitude)
                    m = b;
            Cerrar();
            PlayerTeleportUtil.GotoPosition(m + new Vector3(1.6f, 1.1f, 1.6f));
            var c = LocalPlayer.Rigidbody;
            if (c != null)
                c.velocity = Vector3.zero;
            Vista.Cartel(T("De vuelta en la base", "Back at the base"), T("Extracción completa", "Extraction complete"));
        });
    }

    // ---------- encargos ----------
    private static void Encargos(Rect z)
    {
        var M = Expe.M;
        float y = z.y, w = 400;
        Di(new Rect(z.x, y, w, 20), (Comun.Idioma.Chino
        ? $"进行中（{M.Activas.Count} / {Motor.MaxActivas}）"
        : T($"En curso ({M.Activas.Count} de {Motor.MaxActivas})", $"Active ({M.Activas.Count} of {Motor.MaxActivas})")), Texto, Tenue);
        y += 24;
        foreach (var e in M.Activas)
        {
            Ficha(new Rect(z.x, y, w, 52), e, true);
            y += 57;
        }
        if (M.Activas.Count == 0)
        {
            Di(new Rect(z.x + 4, y, w, 24), T("Ninguno. Escoge uno de abajo.", "None. Pick one below."), Texto, Tenue);
            y += 30;
        }
        y += 8;
        Di(new Rect(z.x, y, w, 20), T("En el tablero", "On the board"), Texto, Tenue);
        if (Boton(new Rect(z.x + w - 170, y - 4, 170, 25), (Comun.Idioma.Chino
        ? $"更换 · {Motor.CuestaRenovar} 代币"
        : T($"Cambiarlos · {Motor.CuestaRenovar} fichas", $"Replace · {Motor.CuestaRenovar} tokens")), _junto && M.Fichas >= Motor.CuestaRenovar))
            Pide_(Pide.Renovar, 0, 0, 0, null);
        y += 26;
        foreach (var e in M.Ofertas)
        {
            if (y > z.yMax - 50)
                break;
            Ficha(new Rect(z.x, y, w, 52), e, false);
            y += 57;
        }
        var s = M.Activas.Find(e => e.Num == _sel) ?? M.Ofertas.Find(e => e.Num == _sel) ?? M.Activas.FirstOrDefault() ?? M.Ofertas.FirstOrDefault();
        var d = new Rect(z.x + w + 16, z.y, z.width - w - 16, z.height);
        Caja(d, Tarjeta);
        if (s == null)
        {
            Di(new Rect(d.x + 20, d.y + 20, d.width - 40, 24), T("El tablero está vacío por ahora.", "The board is empty for now."), Texto, Tenue);
            return;
        }
        Detalle(d, s, M.Activas.Contains(s));
    }

    private static string Estrellas(int n) => new string('★', n) + new string('☆', 5 - n);

    private static void Ficha(Rect r, Encargo e, bool activa)
    {
        bool p = _sel == e.Num;
        var ev = Event.current;
        bool enc = r.Contains(ev.mousePosition);
        Caja(r, p ? Viva : enc ? new Color(.110f, .125f, .195f) : Tarjeta);
        Caja(new Rect(r.x, r.y, 4, r.height), e.Capitulo > 0 ? Azul : activa ? Verde : Oro);
        Di(new Rect(r.x + 16, r.y + 5, r.width - 110, 22), Textos.Titulo(e), Nombre, Color.white);
        Di(new Rect(r.x + 16, r.y + 28, r.width - 40, 18), activa ? Textos.Paso(e, e.Ahora)
        : e.Tipo == Tipo.Encargo ? T("en la base", "at the base")
        : Lejos(e), Menor, Tenue);
        Di(new Rect(r.xMax - 100, r.y + 6, 90, 20), Estrellas(e.Estrellas), Derecha, Oro);
        if (enc && ev.type == EventType.MouseDown)
        {
            _sel = e.Num;
            ev.Use();
        }
    }

    private static string Lejos(Encargo e)
    {
        string s = Expe.Nombre(e.Lugar);
        var l = Expe.M.Lugares[Math.Min(e.Lugar, Expe.M.Lugares.Count - 1)];
        if (Expe.Tableros.Count == 0)
            return s;
        var b = Expe.Tableros[0];
        float d = new Vector2(l.X - b.x, l.Z - b.z).magnitude;
        return d < 1000 ? $"{s} · {Mathf.Round(d / 10) * 10:F0} m" : $"{s} · {d / 1000:F1} km";
    }

    private static void Detalle(Rect d, Encargo e, bool activa)
    {
        float x = d.x + 22, y = d.y + 16, w = d.width - 44;
        Di(new Rect(x, y, w, 30), Textos.Titulo(e), Titulo, Color.white);
        y += 34;
        Di(new Rect(x, y, w, 20), Estrellas(e.Estrellas) + (e.Tipo == Tipo.Encargo ? "" : "   " + Lejos(e)), Texto, Oro);
        y += 22;
        string ex = Textos.Extras(e.Extras);
        if (ex != "")
        {
            Di(new Rect(x, y, w, 20), ex, Texto, Ambar);
            y += 22;
        }
        y += 4;
        string re = Textos.Resumen(e);
        float al = Parrafo.CalcHeight(new GUIContent(re), w);
        Di(new Rect(x, y, w, al), re, Parrafo, Claro);
        y += al + 12;
        Di(new Rect(x, y, w, 20), T("Qué hay que hacer", "What to do"), Texto, Tenue);
        y += 22;
        for (int i = 0; i < e.Etapas.Count && y < d.yMax - 170; i++)
        {
            var a = e.Etapas[i];
            bool ya = activa && i < e.Etapa, es = activa && i == e.Etapa;
            Di(new Rect(x, y, 18, 20), ya ? "✓" : "•", Texto, ya ? Verde : es ? Oro : Tenue);
            string q = a.Pista > 0 && !es && !ya
            ? (Comun.Idioma.Chino
            ? $"跟随线索 {a.Pista}"
            : T($"Seguir la pista {a.Pista}", $"Follow clue {a.Pista}"))
            : Textos.Paso(e, a);
            if (a.Bandos.Count > 0 && y < d.yMax - 200)
                q += "  ·  " + string.Join(", ", a.Bandos.Select(b => Textos.Enemigo(b.Quien)).Distinct());
            Di(new Rect(x + 20, y, w - (es && a.Que == Que.Entregar ? 160 : 20), 20), q, Texto, ya ? Tenue : es ? Color.white : Claro);
            if (es && a.Que == Que.Entregar)
                Entrega(new Rect(d.xMax - 160, y - 3, 138, 26), e, a);
            y += 24;
        }
        y = d.yMax - 132;
        Di(new Rect(x, y, w, 20), (Comun.Idioma.Chino
        ? $"报酬：{Motor.Paga(e)} 代币 · {Motor.DaFama(e)} 声望 · 每位玩家获得物品"
        : T($"Pago: {Motor.Paga(e)} fichas · {Motor.DaFama(e)} de fama · objetos para cada jugador", $"Pays: {Motor.Paga(e)} tokens · {Motor.DaFama(e)} fame · items for every player")), Texto, Oro);
        y += 24;
        if (activa && e.Quedan > 0)
            Di(new Rect(x, y, w, 20), (Comun.Idioma.Chino
            ? $"剩余 {Vista.Reloj(e.Quedan)}"
            : T($"Quedan {Vista.Reloj(e.Quedan)}", $"{Vista.Reloj(e.Quedan)} left")), Texto, e.Quedan < 60 ? Rojo : Ambar);
        else if (!activa && (e.Extras & Extra.Reloj) != 0)
            Di(new Rect(x, y, w, 20), (Comun.Idioma.Chino
            ? $"接受后你有 {8 + 3 * e.Estrellas} 分钟"
            : T($"Tendrán {8 + 3 * e.Estrellas} minutos desde que lo acepten", $"You get {8 + 3 * e.Estrellas} minutes once you accept")), Texto, Ambar);
        else if (!activa && e.Capitulo == 0)
            Di(new Rect(x, y, w, 20), (Comun.Idioma.Chino
            ? $"{Math.Max(1, (int)Math.Round(e.Vence - Expe.Hora()))} 游戏小时后从任务板移除"
            : T($"Sale del tablero en {Math.Max(1, (int)Math.Round(e.Vence - Expe.Hora()))} horas del juego", $"Leaves the board in {Math.Max(1, (int)Math.Round(e.Vence - Expe.Hora()))} game hours")), Texto, Tenue);
        var b = new Rect(x, d.yMax - 60, 220, 38);
        if (activa)
        {
            if (Boton(b, T("Dejar el encargo", "Abandon contract"), true))
                Pide_(Pide.Dejar, e.Num, 0, 0, null);
        }
        else if (Boton(b, Expe.M.Activas.Count >= Motor.MaxActivas
        ? T("Ya hay dos en curso", "Two already active")
        : T("Aceptar", "Accept"), _junto && Expe.M.Activas.Count < Motor.MaxActivas))
            Pide_(Pide.Aceptar, e.Num, 0, 0, _ =>
            {
                Dice(T("Aceptado. La marca en pantalla dice a dónde ir.", "Accepted. The on-screen marker shows where to go."), Verde);
                _sel = e.Num;
            });
    }

    private static void Entrega(Rect r, Encargo e, Etapa a)
    {
        int hay = Tengo(a.Item), n = Math.Min(hay, a.Meta - a.Lleva);
        if (!Boton(r, (Comun.Idioma.Chino ? $"交付 {n}" : T($"Entregar {n}", $"Deliver {n}")), _junto && n > 0))
            return;
        int id = a.Item;
        byte et = e.Etapa;
        // primero se sacan de la mochila; lo que el anfitrión no reciba se devuelve
        if (Time.unscaledTime < _espera)
            return;
        _espera = Time.unscaledTime + .35f;
        int van = 0;
        var inv = LocalPlayer.Inventory;
        for (int i = 0; i < n; i++)
        {
            int antes = inv.AmountOf(id);
            inv.RemoveItem(id, 1);
            if (inv.AmountOf(id) < antes)
                van++;
        }
        if (van == 0)
        {
            Dice(T("No pude sacarlo de la mochila.", "I could not take it from the inventory."), Rojo);
            return;
        }
        _proxCuenta = 0;
        Expe.Pedir(Pide.Entregar, e.Num, et, van, k =>
        {
            int s = k ?? 0;
            if (s < van)
                Expe.Dar(id, van - s);
            Dice(s > 0
            ? (Comun.Idioma.Chino ? $"你交付了 {s}。" : T($"Entregaste {s}.", $"You delivered {s}."))
            : T("No se pudo entregar; te lo devolví.", "It could not be delivered; you got it back."), s > 0 ? Verde : Rojo);
            _proxCuenta = 0;
        });
    }

    // ---------- tienda y talentos ----------
    private static void Tienda(Rect z)
    {
        var M = Expe.M;
        int i = 0;
        float w = (z.width - 36) / 4, h = 78;
        for (int k = 0; k < Motor.Tienda.Length; k++)
        {
            var a = Motor.Tienda[k];
            if (!Sirve(a.Id))
                continue;
            var r = new Rect(z.x + i % 4 * (w + 12), z.y + i / 4 * (h + 9), w, h);
            i++;
            bool ab = M.Rango >= a.Rango, al = M.Fichas >= a.Precio;
            Caja(r, Tarjeta);
            Icono(new Rect(r.x + 10, r.y + 11, 52, 52), Icon(a.Id), ab ? Color.white : new Color(1, 1, 1, .3f));
            Di(new Rect(r.x + 74, r.y + 8, w - 78, 22), Textos.Objeto(a.Id), Textos.Objeto(a.Id).Length > 21 ? Menor : Texto, ab ? Color.white : Tenue);
            Di(new Rect(r.x + 74, r.y + 27, w - 80, 18), (Comun.Idioma.Chino
            ? $"{a.N} 个 · 你有 {Tengo(a.Id)}"
            : T($"son {a.N} · tienes {Tengo(a.Id)}", $"{a.N} units · you have {Tengo(a.Id)}")), Menor, Tenue);
            int kk = k;
            if (Boton(new Rect(r.x + 74, r.y + 45, 150, 23), ab
            ? (Comun.Idioma.Chino ? $"{a.Precio} 代币" : T($"{a.Precio} fichas", $"{a.Precio} tokens"))
            : (Comun.Idioma.Chino
            ? $"{a.Rango} 级起"
            : T($"desde el rango {a.Rango}", $"from rank {a.Rango}")), _junto && ab && al))
                Pide_(Pide.Comprar, 0, kk, 0, n =>
                {
                    Expe.Dar(a.Id, n);
                    Dice((Comun.Idioma.Chino
    ? $"你购买了 {Textos.Objeto(a.Id)} x{n}。"
    : T($"Compraste {Textos.Objeto(a.Id)} x{n}.", $"You bought {Textos.Objeto(a.Id)} x{n}.")), Verde);
                });
        }
    }

    private static readonly Dictionary<int, bool> _sirve = new();

    private static bool Sirve(int id)
    {
        if (!_sirve.TryGetValue(id, out bool b))
        {
            try
            {
                b = Sons.Items.Core.ItemDatabaseManager.ItemById(id) != null;
            }
            catch { }
            _sirve[id] = b;
        }
        return b;
    }

    private static void Talento(Rect z)
    {
        var M = Expe.M;
        float h = 74, y = z.y;
        for (int i = 0; i < Motor.Talentos; i++)
        {
            var r = new Rect(z.x, y, z.width, h);
            y += h + 8;
            int n = M.Nivel[i];
            Caja(r, n > 0 ? Viva : Tarjeta);
            Caja(new Rect(r.x, r.y, 4, h), n > 0 ? Oro : Tenue);
            Di(new Rect(r.x + 22, r.y + 12, 300, 24), Textos.Talento(i), Nombre, Color.white);
            Di(new Rect(r.x + 22, r.y + 38, 560, 20), Textos.TalentoHace(i), Texto, Claro);
            for (int k = 0; k < Motor.NivelMax; k++)
                Caja(new Rect(r.x + 600 + k * 34, r.y + 31, 28, 12), k < n ? Oro : new Color(1, 1, 1, .13f));
            bool max = n >= Motor.NivelMax;
            int c = Motor.CuestaTalento(n), ra = Motor.RangoTalento(n);
            int ii = i;
            if (Boton(new Rect(r.xMax - 236, r.y + 20, 216, 34), max ? T("Al máximo", "Maxed out")
            : M.Rango < ra ? (Comun.Idioma.Chino ? $"{ra} 级起" : T($"desde el rango {ra}", $"from rank {ra}"))
            : (Comun.Idioma.Chino ? $"升级 · {c} 代币" : T($"Mejorar · {c} fichas", $"Improve · {c} tokens")), !max && _junto && M.Rango >= ra && M.Fichas >= c))
                Pide_(Pide.Talento, 0, ii, 0, null);
        }
        Di(new Rect(z.x, y + 2, z.width, 20), T("Los talentos son del grupo: le sirven a cada jugador que tenga el mod.", "Talents belong to the group: they help every player who has the mod."), Texto, Tenue);
    }

    private static void Bitacora(Rect z)
    {
        var M = Expe.M;
        float w = (z.width - 16) / 2, y = z.y;
        var a = new Rect(z.x, y, w, z.height);
        Caja(a, Tarjeta);
        Di(new Rect(a.x + 20, a.y + 14, w, 24), T("Lo que han hecho", "What you have done"), Nombre, Oro);
        y = a.y + 48;
        void F(string s, string v)
        {
            Di(new Rect(a.x + 20, y, w - 40, 22), s, Texto, Claro);
            Di(new Rect(a.x + 20, y, w - 40, 22), v, Derecha, Color.white);
            y += 27;
        }
        F(T("Encargos cumplidos", "Contracts completed"), M.Completas.ToString());
        F(T("Encargos perdidos", "Contracts failed"), M.Fallidas.ToString());
        foreach (Tipo t in Enum.GetValues(typeof(Tipo)))
            if (t != Tipo.Historia)
                F("   " + Textos.Tipo_(t), M.PorTipo[(int)t].ToString());
        var b = new Rect(z.x + w + 16, z.y, w, z.height);
        Caja(b, Tarjeta);
        Di(new Rect(b.x + 20, b.y + 14, w, 24), T("La historia", "The story"), Nombre, Azul);
        y = b.y + 48;
        for (int i = 1; i <= Motor.Capitulos; i++)
        {
            bool ya = M.Capitulo >= i, sig = M.Capitulo == i - 1;
            Di(new Rect(b.x + 20, y, w - 40, 22), (ya ? "✓ " : "") + (ya || sig
            ? Textos.Titulo(Tipo.Historia, i)
            : (Comun.Idioma.Chino ? $"第 {i} 章" : T($"Capítulo {i}", $"Chapter {i}"))), Texto, ya ? Verde : sig ? Color.white : Tenue);
            y += 22;
            string s = ya || sig && M.Rango >= i * 2 - 1
            ? Textos.Resumen(new Encargo { Tipo = Tipo.Historia, Capitulo = (byte)i })
            : (Comun.Idioma.Chino
            ? $"{i * 2 - 1} 级时解锁。"
            : T($"Se abre en el rango {i * 2 - 1}.", $"Unlocks at rank {i * 2 - 1}."));
            float al = Parrafo.CalcHeight(new GUIContent(s), w - 56);
            Di(new Rect(b.x + 36, y, w - 56, al), s, Parrafo, Tenue);
            y += al + 12;
        }
    }

    private static void Guia(Rect z)
    {
        float w = (z.width - 16) / 2, h = (z.height - 24) / 3;
        for (int i = 0; i < Textos.Guia.Length; i++)
        {
            var g = Textos.Guia[i];
            var r = new Rect(z.x + i % 2 * (w + 16), z.y + i / 2 * (h + 12), w, h);
            Caja(r, Tarjeta);
            Di(new Rect(r.x + 18, r.y + 12, w - 36, 24), T(g.TEs, g.TEn), Nombre, Oro);
            Di(new Rect(r.x + 18, r.y + 42, w - 36, h - 50), T(g.Es, g.En), Parrafo, Claro);
        }
    }
}
