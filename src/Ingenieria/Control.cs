// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// La ventana del controlador: arriba lo que pasa ahora, a la izquierda las reglas juntas por lo que mandan y a la derecha la que se está cambiando.
using System;
using System.Collections.Generic;
using System.Linq;
using Comun;
using UnityEngine;
using static Comun.Idioma;
using static Comun.Lienzo;
using static Comun.Flujo;
namespace Ingenieria;

internal static partial class Ventana
{
    private const float CW = 1240, CH = 760;
    private static int _cual, _rueda;
    private static bool _cosa;
    private static List<(int Id, int N)> _cuales = new();
    private static readonly Dictionary<(Var, int), float> _mide = new();
    private static float _proxMide;

    /// <summary>Lo que se mide se guarda medio segundo: la ventana se dibuja muchas veces por segundo.</summary>
    private static float Mide_(Aparato a, Var v, int item = 0)
    {
        if (Time.unscaledTime > _proxMide)
        {
            _proxMide = Time.unscaledTime + .5f;
            _mide.Clear();
        }
        return _mide.TryGetValue((v, item), out float x)
        ? x
        : _mide[(v, item)] = Planta.Medir(Inge.M, a, v, item);
    }

    private static bool Pasa(Aparato a, Regla g) =>
        new Regla { Que = g.Que, Mayor = g.Mayor, Valor = g.Valor, Item = g.Item }.Mirar(Mide_(a, g.Que, g.Que == Var.Cosas ? g.Item : 0));

    // ---------- cómo se dice ----------
    private static readonly Var[] _vars = { Var.Noche, Var.Hora, Var.Lluvia, Var.Bateria, Var.Enemigo, Var.Jugador, Var.Viento, Var.Temperatura, Var.Deposito, Var.Genera, Var.Gasta, Var.Cosas };
    private static Color Tono(Var v) =>
        v switch { Var.Noche => new Color(.60f, .56f, 1f), Var.Hora => new Color(.40f, .76f, 1f), Var.Lluvia or Var.Deposito => new Color(.36f, .68f, 1f), Var.Bateria => new Color(.40f, .90f, .62f), Var.Enemigo => new Color(1f, .45f, .47f), Var.Jugador => new Color(.72f, .82f, 1f), Var.Viento => new Color(.30f, .88f, .90f), Var.Temperatura => new Color(1f, .52f, .76f), Var.Genera or Var.Gasta => new Color(.76f, .57f, 1f), _ => new Color(.84f, .87f, .95f) };
    private static string Dibujo(Regla g) =>
        g.Que == Var.Noche && !g.Mayor ? "Dia" : g.Que.ToString();
    private static string Dibujo(Dest d) =>
    d >= Dest.GrupoA ? "Otros" : d.ToString();
    private static Color Tono(Dest d) =>
    d >= Dest.GrupoA ? Letra(d - Dest.GrupoA + 1) : Oro;
    private static string Corta(Var v) =>
        v switch { Var.Noche => T("Día o noche", "Day or night", "昼夜"), Var.Hora => T("Horario", "Schedule", "时间段"), Var.Genera => T("Entra", "Power in"), Var.Gasta => T("Se gasta", "Power used"), Var.Deposito => T("Depósito", "Water tank"), Var.Cosas => T("Almacén", "Storage"), Var.Enemigo => T("Enemigo", "Enemy"), Var.Jugador => T("Jugador", "Player"), _ => Mayus(Textos.De(v)) };

    /// <summary>De qué hora a qué hora. Las reglas viejas de «más de» y «menos de» también se leen así.</summary>
    private static (int A, int B) Rango(Regla g) =>
        g.Horario ? g.Mayor ? (g.Valor, g.Item - 1) : (g.Item - 1, g.Valor)
        : g.Mayor ? (g.Valor, 0)
        : (0, g.Valor);

    private static string Hora_(int h) => $"{h}:00";

    /// <summary>La condición, en una frase corta.</summary>
    internal static string Cond(Regla g)
    {
        string n = g.Item == 0 ? T("cosas guardadas", "stored items", "存放物品")
            : g.Que == Var.Cosas ? (Chino ? "" : "× ") + Modelos.Nombre(g.Item)
            : "";
        switch (g.Que)
        {
            case Var.Noche:
                return g.Mayor ? T("Es de noche", "It is night", "夜晚") : T("Es de día", "It is day", "白天");
            case Var.Lluvia:
                return g.Mayor ? T("Llueve", "It is raining", "下雨") : T("No llueve", "It is not raining", "不下雨");
            case Var.Enemigo:
                return g.Mayor
                ? T("Hay un enemigo cerca", "An enemy is near", "附近有敌人")
                : T("No hay enemigos cerca", "No enemies are near", "附近没有敌人");
            case Var.Jugador:
                return g.Mayor
                ? T("Hay un jugador cerca", "A player is near", "附近有玩家")
                : T("No hay jugadores cerca", "No players are near", "附近没有玩家");
            case Var.Hora:
                {
                    var (a, b) = Rango(g);
                    return a == b ? T("Todo el día", "All day", "全天")
                    : Chino ? $"{Hora_(a)} 至 {Hora_(b)}"
                    : T($"De {Hora_(a)} a {Hora_(b)}", $"From {Hora_(a)} to {Hora_(b)}");
                }
            case Var.Cosas:
                return Chino
                ? $"{n}{(g.Mayor ? "多于" : "少于")} {g.Valor}"
                : T($"Hay {(g.Mayor ? "más" : "menos")} de {g.Valor} {n}", $"{(g.Mayor ? "More" : "Fewer")} than {g.Valor} {n}");
            default:
                {
                    string q = g.Que switch { Var.Genera => T("Entra", "Power in", "供电"), Var.Gasta => T("Se gasta", "Power used", "用电"), _ => Mayus(Textos.De(g.Que)) };
                    bool co = g.Que is Var.Genera or Var.Gasta;
                    return Chino
                    ? $"{q}{(g.Mayor ? "高于" : "低于")} {g.Valor}{Textos.Unidad(g.Que)}"
                    : T(co
                    ? $"{q} {(g.Mayor ? "más" : "menos")} de {g.Valor}{Textos.Unidad(g.Que)}"
                    : $"{(g.Que is Var.Bateria or Var.Temperatura ? "La" : "El")} {Textos.De(g.Que)} {(g.Mayor ? "pasa" : "baja")} de {g.Valor}{Textos.Unidad(g.Que)}", $"{q} {(g.Mayor ? "above" : "below")} {g.Valor}{Textos.Unidad(g.Que)}");
                }
        }
    }

    private static string Junta(Regla g) =>
        g.Y == null
        ? Cond(g)
        : Cond(g) + T(" y ", " and ", " 且 ") + char.ToLower(Cond(g.Y)[0]) + Cond(g.Y)[1..];

    private static string Manda(Dest d, bool si) =>
        Chino ? Textos.Accion(d, si) + Textos.De(d) : $"{Textos.Accion(d, si)} {Textos.De(d)}";

    private static string Hecho(Dest d, bool si) =>
    d == Dest.Puertas ? si ? T("ABRE", "OPENS", "打开") : T("CIERRA", "CLOSES", "关闭")
    : d == Dest.Sirenas ? si ? T("SUENA", "SOUNDS", "鸣响") : T("CALLA", "SILENT", "静音")
    : si ? T("PRENDE", "ON", "开启")
    : T("APAGA", "OFF", "关闭");

    private static string Esta(Dest d, bool si) =>
        d == Dest.Puertas ? si ? T("abierto", "open", "打开") : T("cerrado", "closed", "关闭")
        : d == Dest.Sirenas ? si ? T("sonando", "sounding", "鸣响") : T("en silencio", "silent", "静音")
        : si ? T("prendido", "on", "开启")
        : T("apagado", "off", "关闭");

    /// <summary>Cómo empieza la frase: un horario no lleva «si».</summary>
    private static string Empieza_(Regla g) =>
        g.Que == Var.Hora
        ? Junta(g)
        : T("Si ", "If ", "") + char.ToLower(Junta(g)[0]) + Junta(g)[1..];

    internal static string Frase(Regla g) =>
        Chino
        ? $"如果{Junta(g)} → {Manda(g.A, g.Prender)}"
        : $"{Empieza_(g)}: {Manda(g.A, g.Prender)}";

    private static string SiNo_(Regla g) =>
        g.Contrario
        ? Chino ? $"否则{Manda(g.A, !g.Prender)}" : T($"Si no: {Manda(g.A, !g.Prender)}", $"Otherwise: {Manda(g.A, !g.Prender)}")
        : T("Si no: no hace nada", "Otherwise: does nothing", "否则：不操作");

    private static Regla Copia_(Regla g) => g.Copia();
    private static Regla N_(Var q, bool may, int v, Dest d, bool prende, bool contra = true, int hasta = -1, Regla y = null) =>
        new() { Que = q, Mayor = may, Valor = (short)v, A = d, Prender = prende, Contrario = contra, Item = (ushort)(hasta + 1), Y = y };

    private static (string Titulo, Regla G)[] Listas() => new[]
    {
        (T("Luces de noche", "Lights at night", "夜间照明"), N_(Var.Noche, true, 0, Dest.Luces, true)), (T("Luces con horario", "Lights on a schedule", "定时照明"), N_(Var.Hora, true, 18, Dest.Luces, true, true, 6)), (T("De noche, si hay batería", "At night, if there is battery", "夜间且有电量"), N_(Var.Noche, true, 0, Dest.Reflectores, true, true, -1, N_(Var.Bateria, true, 30, 0, true))),
        (T("Ahorrar batería", "Save battery", "节省电量"), N_(Var.Bateria, false, 20, Dest.Maquinas, false, false)), (T("Generador de respaldo", "Backup generator", "备用发电机"), N_(Var.Bateria, false, 25, Dest.Generadores, true)), (T("Alarma de enemigos", "Enemy alarm", "敌人警报"), N_(Var.Enemigo, true, 0, Dest.Sirenas, true)),
        (T("Llenar el depósito", "Fill the water tank", "给水箱加水"), N_(Var.Deposito, false, 30, Dest.Bombas, true)), (T("Regar solo en la mañana", "Water in the morning only", "仅早晨浇水"), N_(Var.Hora, true, 6, Dest.Aspersores, true, true, 9)), (T("No regar si llueve", "No watering in the rain", "下雨不浇水"), N_(Var.Lluvia, true, 0, Dest.Aspersores, false, false)), (T("Cerrar puertas si atacan", "Close doors when attacked", "遇袭关门"), N_(Var.Enemigo, true, 0, Dest.Puertas, false)),
    };

    // ---------- piezas ----------
    private static bool Toco(Rect r)
    {
        var e = Event.current;
        if (e.type != EventType.MouseDown || e.button != 0 || !r.Contains(e.mousePosition))
            return false;
        e.Use();
        Ruidos.Golpe("clic", .7f);
        return true;
    }

    private static bool Encima(Rect r) => r.Contains(Event.current.mousePosition);
    private static void Dibu(Rect r, string n, Color c) => Icono(r, IconosReglas.De(n), c);

    private static bool Pieza(Rect r, string ic, string n, Color c, bool va)
    {
        if (va)
            Brillo(r);
        else
            Redonda(r, Encima(r) ? Viva : Gris);
        Dibu(new Rect(r.x + r.width / 2 - 12, r.y + 6, 24, 24), ic, va ? Color.white : c);
        Di(new Rect(r.x + 2, r.y + 31, r.width - 4, 18), n, MenorC, va ? Color.white : Claro);
        return Toco(r) && !va;
    }

    private static bool Opcion(Rect r, string s, bool va)
    {
        if (va)
            Brillo(r);
        else
            Redonda(r, Encima(r) ? Viva : Gris);
        Di(new Rect(r.x + 6, r.y, r.width - 12, r.height), s, Centro, va ? Color.white : Claro);
        return Toco(r) && !va;
    }

    private static bool Accion_(Rect r, string ic, string s, bool puede, Color c)
    {
        Redonda(r, puede && Encima(r) ? Viva : Gris);
        var t = puede ? c : new Color(1, 1, 1, .22f);
        float x = r.x + 10;
        if (ic != null)
        {
            Dibu(new Rect(x, r.y + (r.height - 18) / 2, 18, 18), ic, t);
            x += 26;
            Di(new Rect(x, r.y, r.xMax - x - 4, r.height), s, Texto, t);
        }
        else
            Di(r, s, Centro, t);
        return puede && Toco(r);
    }

    private static int Sube_(Rect r, string s, bool menos, bool mas)
    {
        int n = 0, m = Input.GetKey(KeyCode.LeftShift) ? 5 : 1;
        Redonda(r, Hueco);
        if (Boton(new Rect(r.x + 3, r.y + 3, 34, r.height - 6), "−", menos))
            n = -m;
        if (Boton(new Rect(r.xMax - 37, r.y + 3, 34, r.height - 6), "+", mas))
            n = m;
        Di(new Rect(r.x + 38, r.y, r.width - 76, r.height), s, Centro, Color.white);
        if (n != 0)
            Ruidos.Golpe("clic", .6f);
        return n;
    }

    // ---------- la ventana ----------
    private static void Control(float an, float al)
    {
        Estilos_();
        var a = A;
        var l = a.Reglas;
        if (_regla >= l.Count)
            _regla = -1;
        var r = new Rect((an - CW) / 2, (al - CH) / 2, CW, CH);
        Caja(r, Fondo);
        Raya(new Rect(r.x, r.y, CW, 3));
        void Pon(List<Regla> n)
        {
            if (!Inge.Mando)
            {
                l.Clear();
                l.AddRange(n);
            }
            Inge.Pedir(Pide.Reglas, a, w =>
            {
                w.Write((byte)n.Count);
                foreach (var g in n)
                    g.Escribir(w);
            }, null);
        }
        bool manda = a.Prende && a.Corriente && a.Red != 0;
        Ficha(new Rect(r.x + 20, r.y + 18, 50, 50), .45f, manda ? 1 : .55f);
        Icono(new Rect(r.x + 32, r.y + 30, 26, 26), Iconos.De("_ajustes"), Color.white);
        Di(new Rect(r.x + 84, r.y + 14, 420, 32), Obra.Nombre(a.Tipo), Titulo, Color.white);
        Di(new Rect(r.x + 84, r.y + 46, 640, 22), a.Red == 0 ? T("Sin conectar: ponlo junto a otro aparato o tráele cable. Las reglas no mandan.", "Not connected: place it next to another device or bring wire. The rules are not running.", "未连接：请放在其他设备旁或接上电线。规则未运行。")
            : !a.Prende ? T("Apagado: las reglas no mandan.", "Off: the rules are not running.", "已关闭：规则未运行。")
            : !a.Corriente ? T("Sin corriente: las reglas no mandan.", "No power: the rules are not running.", "没有电力：规则未运行。")
            : T("Funcionando: manda en toda la red conectada.", "Running: it controls the whole connected network.", "运行中：控制整个已连接的电网。"), Texto, manda ? Tuyo : Falta);
        var sw = new Rect(r.xMax - 330, r.y + 26, 150, 34);
        Interruptor_(new Rect(sw.x, sw.y + 5, 44, 24), a.Prende, Encima(sw));
        Di(new Rect(sw.x + 54, sw.y, 100, 34), a.Prende ? T("Prendido", "On") : T("Apagado", "Off"), Texto, a.Prende ? Color.white : Tenue);
        if (Toco(sw))
            Alternar(a);
        Di(new Rect(r.xMax - 164, r.y + 26, 144, 34), T("Esc para cerrar", "Esc to close"), Derecha, Tenue);
        Ahora(new Rect(r.x + 20, r.y + 84, CW - 40, 54), a);
        Lista_(new Rect(r.x + 20, r.y + 152, 470, CH - 172), a, l, Pon);
        var z = new Rect(r.x + 506, r.y + 152, CW - 526, CH - 172);
        Redonda(z, Tarjeta, true);
        if (_regla < 0)
            Empieza(z, l, Pon);
        else if (_cosa)
            Escoge_(z, l, Pon);
        else
            Edita(z, a, l, Pon);
        if (_dice != null && Time.unscaledTime < _diceHasta)
            Di(new Rect(r.x + 760, r.y + 46, 140, 22), _dice, Menor, Falta);
    }

    /// <summary>Lo que el controlador está viendo.</summary>
    private static void Ahora(Rect z, Aparato a)
    {
        bool noche = Mide_(a, Var.Noche) > .5f;
        float h = Mide_(a, Var.Hora);
        var f = new (string, Color, string, string)[] {
            (noche ? "Noche" : "Dia", Tono(Var.Noche), noche ? T("De noche", "Night", "夜晚") : T("De día", "Day", "白天"), $"{(int)h}:{(int)(h % 1 * 60):00}"), ("Lluvia", Tono(Var.Lluvia), T("Lluvia", "Rain", "降雨"), Mide_(a, Var.Lluvia) > .5f ? T("Llueve", "Raining", "下雨") : T("No llueve", "Dry", "无雨")),
            ("Bateria", Tono(Var.Bateria), T("Batería", "Battery", "电池"), a.Red != 0 && Inge.M.Redes.TryGetValue(a.Red, out var red) && red.Cabe > .5f
                ? $"{Mide_(a, Var.Bateria):F0} %"
                : T("No hay", "None", "无")), ("Genera", Tono(Var.Genera), T("Entra", "Power in"), $"{Mide_(a, Var.Genera):F0} W"), ("Gasta", Tono(Var.Gasta), T("Se gasta", "Power used"), $"{Mide_(a, Var.Gasta):F0} W"),
            ("Enemigo", Tono(Var.Enemigo), T("Enemigo", "Enemy"), Sensor(a)
                ? Mide_(a, Var.Enemigo) > .5f ? T("¡Cerca!", "Near!", "靠近！") : T("Ninguno", "None", "无")
                : T("Sin sensor", "No sensor", "无传感器")), ("Viento", Tono(Var.Viento), T("Viento", "Wind", "风力"), $"{Mide_(a, Var.Viento):F0} %"), ("Temperatura", Tono(Var.Temperatura), T("Temperatura", "Temperature", "温度"), $"{Mide_(a, Var.Temperatura):F0} °C") };
        float w = (z.width - 7 * 8) / 8;
        for (int i = 0; i < f.Length; i++)
        {
            var c = new Rect(z.x + i * (w + 8), z.y, w, z.height);
            Redonda(c, Tarjeta);
            Dibu(new Rect(c.x + 10, c.y + 14, 26, 26), f[i].Item1, f[i].Item2);
            Di(new Rect(c.x + 44, c.y + 6, w - 48, 18), f[i].Item3, Menor, Tenue);
            Di(new Rect(c.x + 44, c.y + 25, w - 48, 22), f[i].Item4, Texto, Color.white);
        }
    }

    private static bool Sensor(Aparato a)
    {
        foreach (var x in Inge.M.L)
            if (x.Tipo == Tipo.Sensor && x.Red == a.Red && a.Red != 0)
                return true;
        return false;
    }

    // ---------- las reglas, juntas por lo que mandan ----------
    private static void Lista_(Rect z, Aparato a, List<Regla> l, Action<List<Regla>> pon)
    {
        Redonda(z, Tarjeta, true);
        Di(new Rect(z.x + 16, z.y + 10, 300, 26), T("Reglas", "Rules", "规则"), Nombre, Color.white);
        Di(new Rect(z.xMax - 116, z.y + 10, 100, 26), $"{l.Count} / {Motor.MaxReglas}", Derecha, Tenue);
        bool manda = a.Prende && a.Corriente && a.Red != 0;
        var f = new List<(Dest D, int I)>();
        foreach (var d in l.Select(g => g.A).Distinct())
        {
            f.Add((d, -1));
            for (int i = 0; i < l.Count; i++)
                if (l[i].A == d)
                    f.Add((d, i));
        }
        const float hc = 36, hr = 62;
        float cabe = z.height - 104;
        int max = f.Count;
        for (float s = 0; max > 0;)
        {
            s += f[max - 1].I < 0 ? hc : hr;
            if (s > cabe)
                break;
            max--;
        }
        _rueda = Mathf.Clamp(_rueda, 0, max);
        var e = Event.current;
        if (e.type == EventType.ScrollWheel && z.Contains(e.mousePosition))
        {
            _rueda = Mathf.Clamp(_rueda + (e.delta.y > 0 ? 1 : -1), 0, max);
            e.Use();
        }
        if (l.Count == 0)
            Di(new Rect(z.x + 50, z.y + 150, z.width - 100, 120), T("Todavía no hay reglas.\n\nEscoge una lista a la derecha o agrega la tuya.", "There are no rules yet.\n\nPick a ready-made one on the right or add your own.", "还没有规则。\n\n从右侧选择现成的规则，或自行添加。"), MedioC, Tenue);
        float y = z.y + 42, fin = z.y + 42 + cabe;
        int k = _rueda;
        for (; k < f.Count; k++)
        {
            var (d, i) = f[k];
            float h = i < 0 ? hc : hr;
            if (y + h > fin + 1)
                break;
            int va = Regla.Manda(l, d);
            if (i < 0)
            {
                Dibu(new Rect(z.x + 16, y + 9, 20, 20), Dibujo(d), Tono(d));
                Di(new Rect(z.x + 44, y + 4, 200, 30), Mayus(Textos.De(d)), Nombre, Color.white);
                bool si = va >= 0 && l[va].Cumple == l[va].Prender;
                string s = !manda || va < 0
                ? T("nadie manda ahora", "nothing decides now", "当前无规则生效")
                : T("Ahora: ", "Now: ", "当前：") + Esta(d, si);
                Di(new Rect(z.xMax - 226, y + 4, 210, 30), s, Derecha, !manda || va < 0 ? Tenue : si ? Tuyo : Claro);
                y += h;
                continue;
            }
            var g = l[i];
            var r = new Rect(z.x + 10, y, z.width - 20, hr - 6);
            y += h;
            bool es = _regla == i, ma = manda && va == i;
            Redonda(r, es ? new Color(.200f, .215f, .400f) : Encima(r) ? Viva : Gris);
            if (ma)
                Caja(new Rect(r.x + 5, r.y + 10, 3, r.height - 20), Tuyo);
            var t = Tono(g.Que);
            Redonda(new Rect(r.x + 14, r.y + 8, 40, 40), new Color(t.r, t.g, t.b, .18f));
            Dibu(new Rect(r.x + 22, r.y + 16, 24, 24), Dibujo(g), t);
            Di(new Rect(r.x + 64, r.y + 5, r.width - 168, 24), Junta(g), g.Y == null ? Texto : Menor, Color.white);
            Di(new Rect(r.x + 64, r.y + 29, r.width - 168, 20), ma ? g.Cumple ? T("Se cumple y manda ahora", "True, and it decides now", "条件成立，当前生效") : T("No se cumple: hace lo contrario", "Not true: does the opposite", "条件不成立：执行相反操作")
            : g.Cumple ? T("Se cumple, pero manda una de más abajo", "True, but a lower rule decides", "条件成立，但由下方规则决定")
            : SiNo_(g), Menor, ma ? Tuyo : g.Cumple ? Morado : Tenue);
            var p = new Rect(r.xMax - 94, r.y + 14, 84, 28);
            if (g.Prender)
                Brillo(p);
            else
                Redonda(p, new Color(.25f, .28f, .40f));
            Di(p, Hecho(g.A, g.Prender), MenorC, Color.white);
            if (Toco(r))
            {
                _regla = es ? -1 : i;
                _cual = 0;
                _cosa = false;
            }
        }
        if (max > 0)
        {
            if (Accion_(new Rect(z.xMax - 104, z.yMax - 50, 42, 36), null, "↑", _rueda > 0, Color.white))
                _rueda = Mathf.Max(0, _rueda - 3);
            if (Accion_(new Rect(z.xMax - 56, z.yMax - 50, 42, 36), null, "↓", k < f.Count, Color.white))
                _rueda = Mathf.Min(max, _rueda + 3);
        }
        if (Accion_(new Rect(z.x + 12, z.yMax - 50, 190, 36), "Mas", T("Agregar regla", "Add rule"), l.Count < Motor.MaxReglas, Color.white))
        {
            var c = l.Select(Copia_).ToList();
            c.Add(N_(Var.Noche, true, 0, Dest.Luces, true));
            pon(c);
            _regla = c.Count - 1;
            _cual = 0;
            _cosa = false;
            _rueda = 99;
        }
    }

    // ---------- para empezar ----------
    private static void Empieza(Rect z, List<Regla> l, Action<List<Regla>> pon)
    {
        Di(new Rect(z.x + 18, z.y + 12, z.width - 36, 26), T("Reglas listas: toca una y queda puesta", "Ready-made rules: click one to add it", "现成规则：点击即可添加"), Nombre, Color.white);
        var p = Listas();
        float w = (z.width - 46) / 2;
        bool cabe = l.Count < Motor.MaxReglas;
        for (int i = 0; i < p.Length; i++)
        {
            var (n, g) = p[i];
            var r = new Rect(z.x + 18 + i % 2 * (w + 10), z.y + 48 + i / 2 * 76, w, 68);
            Redonda(r, cabe && Encima(r) ? Viva : Gris);
            var t = Tono(g.Que);
            Redonda(new Rect(r.x + 10, r.y + 12, 44, 44), new Color(t.r, t.g, t.b, .18f));
            Dibu(new Rect(r.x + 19, r.y + 21, 26, 26), Dibujo(g), t);
            Di(new Rect(r.x + 66, r.y + 7, w - 110, 24), n, Texto, cabe ? Color.white : Tenue);
            Di(new Rect(r.x + 66, r.y + 30, w - 112, 34), Frase(g), Chico, Tenue);
            Dibu(new Rect(r.xMax - 36, r.y + 22, 24, 24), Dibujo(g.A), Tono(g.A));
            if (cabe && Toco(r))
            {
                var c = l.Select(Copia_).ToList();
                c.Add(g);
                pon(c);
                _regla = c.Count - 1;
                _cual = 0;
                _rueda = 99;
                return;
            }
        }
        float y = z.y + 444;
        Redonda(new Rect(z.x + 18, y, z.width - 36, 108), Hueco);
        Di(new Rect(z.x + 34, y + 8, z.width - 68, 24), T("Cuando varias reglas mandan lo mismo", "When several rules control the same thing", "多条规则控制同一设备时"), Texto, Oro);
        Di(new Rect(z.x + 34, y + 34, z.width - 68, 86), T("1. Manda la que se está cumpliendo. Si se cumplen varias, la de más abajo.\n2. Si no se cumple ninguna, se hace lo contrario de la que lo tenga puesto.\n3. Toca una regla para cambiarla, subirla o bajarla.", "1. The one that is true decides. If several are true, the lowest one.\n2. If none is true, the opposite is done for the one set that way.\n3. Click a rule to change it or move it up or down.", "1. 条件成立的规则生效；若有多条成立，以最下方的为准。\n2. 若都不成立，则执行设置了相反操作的规则。\n3. 点击规则即可修改或上下移动。"), Parrafo, Claro);
    }

    // ---------- cambiar una ----------
    private static void Edita(Rect z, Aparato a, List<Regla> l, Action<List<Regla>> pon)
    {
        var k = Copia_(l[_regla]);
        bool toco = false;
        if (_cual == 1 && k.Y == null)
            _cual = 0;
        var c = _cual == 1 ? k.Y : k;
        float x = z.x + 16, an = z.width - 32, y = z.y + 12;
        Di(new Rect(x, y, 90, 38), T("CUANDO", "WHEN", "当"), Nombre, Oro);
        float wt = (an - 100) / 2;
        for (int i = 0; i < 2; i++)
        {
            var r = new Rect(x + 96 + i * (wt + 4), y, wt, 38);
            var q = i == 0 ? k : k.Y;
            if (q == null)
            {
                if (Accion_(r, "Mas", T("Y además… (opcional)", "And also… (optional)", "并且……（可选）"), true, Claro))
                {
                    k.Y = k.Que == Var.Bateria
                    ? N_(Var.Noche, true, 0, 0, true)
                    : N_(Var.Bateria, true, 30, 0, true);
                    _cual = 1;
                    toco = true;
                }
                break;
            }
            Redonda(r, _cual == i ? new Color(.200f, .215f, .400f) : Encima(r) ? Viva : Gris);
            if (_cual == i)
                Raya(new Rect(r.x + 6, r.yMax - 3, r.width - 12, 2));
            Dibu(new Rect(r.x + 8, r.y + 8, 22, 22), Dibujo(q), Tono(q.Que));
            Di(new Rect(r.x + 38, r.y, r.width - (i == 1 ? 72 : 44), 38), Cond(q), Chico, Color.white);
            if (i == 1)
            {
                var b = new Rect(r.xMax - 32, r.y + 6, 26, 26);
                Di(b, "✕", Centro, Encima(b) ? Falta : Tenue);
                if (Toco(b))
                {
                    k.Y = null;
                    _cual = 0;
                    toco = true;
                    break;
                }
            }
            if (Toco(r))
                _cual = i;
        }
        y += 48;
        float w = (an - 30) / 6;
        for (int i = 0; i < _vars.Length; i++)
        {
            var v = _vars[i];
            if (!toco
            && Pieza(new Rect(x + i % 6 * (w + 6), y + i / 6 * 58, w, 52), v == Var.Noche && c.Que == Var.Noche ? Dibujo(c) : v.ToString(), Corta(v), Tono(v), c.Que == v))
            {
                c.Que = v;
                c.Item = 0;
                c.Mayor = Regla.SiNo(v) || v is Var.Hora or Var.Viento or Var.Gasta;
                c.Valor = v switch { Var.Bateria => 20, Var.Hora => 18, Var.Viento => 60, Var.Temperatura => 0, Var.Genera => 100, Var.Gasta => 200, Var.Deposito => 30, Var.Cosas => 50, _ => 0 };
                if (v == Var.Hora)
                    c.Item = 7;
                toco = true;
            }
        }
        y += 120;
        Redonda(new Rect(x, y, an, 72), Hueco);
        if (!toco)
            toco = Cuanto_(new Rect(x + 12, y + 8, an - 24, 56), a, c);
        y += 84;
        Di(new Rect(x, y, 110, 34), T("ENTONCES", "THEN"), Nombre, Oro);
        if (Opcion(new Rect(x + 116, y, 150, 34), Mayus(Textos.Accion(k.A, true)), k.Prender))
        {
            k.Prender = true;
            toco = true;
        }
        if (Opcion(new Rect(x + 272, y, 150, 34), Mayus(Textos.Accion(k.A, false)), !k.Prender))
        {
            k.Prender = false;
            toco = true;
        }
        y += 42;
        for (int i = 0; i <= (int)Dest.Otros; i++)
        {
            var d = (Dest)i;
            if (Pieza(new Rect(x + i % 6 * (w + 6), y + i / 6 * 58, w, 52), Dibujo(d), Mayus(d == Dest.Otros ? T("otros", "other", "其他") : Textos.De(d)), Oro, k.A == d))
            {
                k.A = d;
                toco = true;
            }
        }
        var gr = new Rect(x + 5 * (w + 6), y + 58, w, 52);
        Redonda(gr, Hueco);
        Di(new Rect(gr.x, gr.y + 1, gr.width, 16), T("o un grupo", "or a group", "或分组"), MenorC, Tenue);
        for (int i = 1; i <= Motor.MaxGrupo; i++)
        {
            var b = new Rect(gr.x + 4 + (i - 1) % 4 * (gr.width - 6) / 4, gr.y + 17 + (i - 1) / 4 * 17, (gr.width - 6) / 4 - 2, 16);
            var d = (Dest)((int)Dest.GrupoA + i - 1);
            bool va = k.A == d;
            var t = Letra(i);
            Redonda(b, va ? t : new Color(t.r, t.g, t.b, Encima(b) ? .45f : .22f));
            Di(b, Nombre_(i), MenorC, va ? Hueco : Color.white);
            if (Toco(b) && !va)
            {
                k.A = d;
                toco = true;
            }
        }
        y += 122;
        Di(new Rect(x, y, 110, 34), T("SI NO", "IF NOT", "否则"), Nombre, Oro);
        if (Opcion(new Rect(x + 116, y, 270, 34), Mayus(Manda(k.A, !k.Prender)), k.Contrario))
        {
            k.Contrario = true;
            toco = true;
        }
        if (Opcion(new Rect(x + 392, y, an - 392, 34), T("No hacer nada", "Do nothing", "不操作"), !k.Contrario))
        {
            k.Contrario = false;
            toco = true;
        }
        y += 42;
        bool falta = (k.Que is Var.Enemigo or Var.Jugador || k.Y?.Que is Var.Enemigo or Var.Jugador) && !Sensor(a), solo = k.A >= Dest.GrupoA
        && a.Red != 0
        && !Inge.M.L.Any(q => q.Red == a.Red && q.Grupo == k.A - Dest.GrupoA + 1);
        Di(new Rect(x, y, an, 36), falta ? T("Falta un sensor en esta red: sin él no se sabe quién está cerca.", "This network needs a sensor: without it nobody is detected.", "此电网缺少传感器：没有它就无法检测附近的人。")
            : solo ? T("Nadie tiene esa letra todavía: abre el aparato y ponle su grupo.", "Nothing has that letter yet: open the device and set its group.", "还没有设备使用该字母：打开设备并设置分组。")
            : Frase(k) + ". " + SiNo_(k) + ".", Parrafo, falta || solo ? Falta : Claro);
        y = z.yMax - 46;
        int ar = l.FindLastIndex(_regla - 1 < 0 ? 0 : _regla - 1, _regla, g => g.A == k.A), ab = l.FindIndex(_regla + 1, g => g.A == k.A);
        List<Regla> Copia() => l.Select(Copia_).ToList();
        if (Accion_(new Rect(x, y, 100, 34), "Quita", T("Quitar", "Remove"), true, Falta))
        {
            var n = Copia();
            n.RemoveAt(_regla);
            pon(n);
            _regla = -1;
            return;
        }
        if (Accion_(new Rect(x + 106, y, 116, 34), "Copia", T("Duplicar", "Duplicate", "复制"), l.Count < Motor.MaxReglas, Claro))
        {
            var n = Copia();
            n.Insert(_regla + 1, Copia_(k));
            pon(n);
            _regla++;
            return;
        }
        if (Accion_(new Rect(x + 228, y, 104, 34), null, T("↑ Subir", "↑ Up", "↑ 上移"), ar >= 0, Claro))
        {
            var n = Copia();
            (n[ar], n[_regla]) = (n[_regla], n[ar]);
            pon(n);
            _regla = ar;
            return;
        }
        if (Accion_(new Rect(x + 338, y, 104, 34), null, T("↓ Bajar", "↓ Down", "↓ 下移"), ab >= 0, Claro))
        {
            var n = Copia();
            (n[ab], n[_regla]) = (n[_regla], n[ab]);
            pon(n);
            _regla = ab;
            return;
        }
        var li = new Rect(z.xMax - 156, y, 140, 34);
        Brillo(li, Encima(li) ? 1 : .85f);
        Di(li, T("Listo", "Done"), Centro, Color.white);
        if (Toco(li))
        {
            _regla = -1;
            return;
        }
        if (toco)
        {
            var n = Copia();
            n[_regla] = k;
            pon(n);
        }
    }

    /// <summary>El renglón de cuánto: sí o no, de qué hora a qué hora, o más y menos de un número.</summary>
    private static bool Cuanto_(Rect z, Aparato a, Regla c)
    {
        bool toco = false, pasa = Pasa(a, c);
        void Va(float x)
        {
            Redonda(new Rect(x, z.y + 24, 8, 8), pasa ? Tuyo : new Color(1, 1, 1, .25f));
            Di(new Rect(x + 14, z.y, z.xMax - x - 14, z.height), pasa
            ? T("Está pasando ahora", "Happening now", "正在发生")
            : T("Ahora no pasa", "Not happening now", "现在没有发生"), Chico, pasa ? Tuyo : Tenue);
        }
        if (Regla.SiNo(c.Que))
        {
            var si = new Regla { Que = c.Que, Mayor = true };
            var no = new Regla { Que = c.Que };
            if (Opcion(new Rect(z.x, z.y + 10, 230, 36), Cond(si), c.Mayor))
            {
                c.Mayor = true;
                toco = true;
            }
            if (Opcion(new Rect(z.x + 238, z.y + 10, 230, 36), Cond(no), !c.Mayor))
            {
                c.Mayor = false;
                toco = true;
            }
            Va(z.x + 490);
            return toco;
        }
        if (c.Que == Var.Hora)
        {
            var (d, h) = Rango(c);
            int s = Sube_(new Rect(z.x + 50, z.y + 1, 150, 32), Hora_(d), true, true), t = Sube_(new Rect(z.x + 256, z.y + 1, 150, 32), Hora_(h), true, true);
            Di(new Rect(z.x, z.y + 1, 50, 32), T("Desde", "From", "从"), Texto, Claro);
            Di(new Rect(z.x + 210, z.y + 1, 46, 32), T("hasta", "to", "到"), Texto, Claro);
            if (s != 0 || t != 0)
            {
                c.Mayor = true;
                c.Valor = (short)((d + s + 24) % 24);
                c.Item = (ushort)((h + t + 24) % 24 + 1);
                toco = true;
            }
            float w = 440f / 24;
            for (int i = 0; i < 24; i++)
            {
                bool en = d == h || (d < h ? i >= d && i < h : i >= d || i < h);
                Caja(new Rect(z.x + i * w, z.y + 40, w - 2, 12), en ? Color.Lerp(new Color(.36f, .68f, 1f), new Color(.72f, .52f, 1f), i / 23f)
                : i is < 6 or >= 19 ? new Color(.13f, .13f, .26f)
                : new Color(.24f, .28f, .42f));
            }
            Caja(new Rect(z.x + Mide_(a, Var.Hora) * w - 1, z.y + 36, 3, 20), Color.white);
            Va(z.x + 460);
            return toco;
        }
        var (pa, mi, ma) = Textos.Pasos(c.Que);
        float x = z.x;
        if (c.Que == Var.Cosas)
        {
            var b = new Rect(x, z.y + 8, 40, 40);
            Redonda(b, Encima(b) ? Viva : Gris);
            if (c.Item == 0)
                Dibu(new Rect(b.x + 7, b.y + 7, 26, 26), "Cosas", Claro);
            else
                Icono(new Rect(b.x + 3, b.y + 3, 34, 34), Icon(c.Item), Color.white);
            var q = new Rect(x + 46, z.y + 11, 84, 34);
            if (Opcion(q, T("Cambiar", "Change", "更换"), false) || Toco(b))
            {
                _cosa = true;
                _pag = 0;
                Buscador.Nuevo();
                _cuales = Conocidos().Select(i => ((int)i, (int)Mide_(a, Var.Cosas, i))).OrderByDescending(i => i.Item2).ToList();
            }
            x += 140;
        }
        float wo = c.Que == Var.Cosas ? 96 : 112;
        if (Opcion(new Rect(x, z.y + 10, wo, 36), T("Menos de", "Less than", "少于"), !c.Mayor))
        {
            c.Mayor = false;
            toco = true;
        }
        if (Opcion(new Rect(x + wo + 6, z.y + 10, wo, 36), T("Más de", "More than", "多于"), c.Mayor))
        {
            c.Mayor = true;
            toco = true;
        }
        x += wo * 2 + 18;
        int m = Sube_(new Rect(x, z.y + 10, 172, 36), c.Valor + Textos.Unidad(c.Que), c.Valor > mi, c.Valor < ma);
        if (m != 0)
        {
            c.Valor = (short)Mathf.Clamp(c.Valor + m * pa, mi, ma);
            toco = true;
        }
        x += 184;
        Redonda(new Rect(x, z.y + 24, 8, 8), pasa ? Tuyo : new Color(1, 1, 1, .25f));
        Di(new Rect(x + 14, z.y, z.xMax - x - 14, z.height), T("Ahora: ", "Now: ", "当前：") + $"{Mide_(a, c.Que, c.Item):F0}" + Textos.Unidad(c.Que), Chico, pasa ? Tuyo : Tenue);
        return toco;
    }

    private static void Escoge_(Rect z, List<Regla> l, Action<List<Regla>> pon)
    {
        Di(new Rect(z.x + 18, z.y + 12, 400, 26), T("¿Qué cosa se cuenta?", "Which item is counted?", "统计哪种物品？"), Nombre, Color.white);
        if (Accion_(new Rect(z.xMax - 116, z.y + 10, 100, 32), null, T("Volver", "Back", "返回"), true, Claro))
        {
            _cosa = false;
            return;
        }
        void Pone(int id)
        {
            var n = l.Select(Copia_).ToList();
            var g = n[_regla];
            var c = _cual == 1 && g.Y != null ? g.Y : g;
            c.Item = (ushort)id;
            pon(n);
            _cosa = false;
            Ruidos.Golpe("clic", .7f);
        }
        if (Accion_(new Rect(z.x + 18, z.y + 50, 260, 36), "Cosas", T("Todas las cosas juntas", "All items together", "所有物品合计"), true, Color.white))
        {
            Pone(0);
            return;
        }
        Buscador.Larga(new Rect(z.x + 18, z.y + 96, z.width - 36, 27), ref _pag);
        Lista(new Rect(z.x + 18, z.y + 134, z.width - 36, z.height - 146), T("Al lado, cuántas hay guardadas cerca", "Next to it, how many are stored nearby", "旁边显示附近存放的数量"), _cuales.Where(q => Buscador.Va(q.Id, Tengo(q.Id) > 0)).ToList(), ref _pag, 3, (id, _) => Pone(id), null, Buscador.Nada);
    }
}
