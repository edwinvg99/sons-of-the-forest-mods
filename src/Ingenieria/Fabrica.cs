// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// La ventana de las máquinas que fabrican: qué se hace, qué le falta, cómo va y a dónde sale. Se lee de izquierda a derecha y termina en la mochila.
using System;
using System.Collections.Generic;
using System.Linq;
using Comun;
using TheForest.Utils;
using UnityEngine;
using static Comun.Idioma;
using static Comun.Lienzo;
using static Comun.Flujo;
namespace Ingenieria;

internal static partial class Ventana
{
    private const float FW = 1200, FH = 700;
    private static int _ve = -1, _pagR;
    private static float _av, _avAntes;
    private static Marcha _comoAntes;
    private static ushort _deQuien;
    private static string _bien;
    private static float _bienHasta;
    private static GUIStyle _chico;
    private static Rect _rMochila, _rMaquina, _rSale;
    private static readonly Dictionary<ushort, (Marcha Como, float Av)> _marchas = new();
    private static float _proxOido;
    private static readonly Dictionary<ushort, int> _avisaba = new();
    private static string Verbo(Tipo t) =>
        t switch { Tipo.Sierra => T("Cortando", "Cutting"), Tipo.Trituradora => T("Triturando", "Crushing"), Tipo.Horno => T("Fundiendo", "Smelting"), Tipo.Taladro => T("Perforando", "Drilling"), _ => T("Armando", "Building") };
    private static string Motor_(Tipo t) =>
        t switch { Tipo.Sierra => "sierra", Tipo.Trituradora => "trituradora", Tipo.Horno => "horno", Tipo.Taladro => "taladro", _ => "ensambladora" };
    private static List<Receta> De(Tipo t) => Inge.M.Recetas.Where(r => r.Maq == t).ToList();

    /// <summary>El nombre de lo que hace. Si dos se llaman igual, dice con qué se hace cada una.</summary>
    private static string Nom(Receta r, List<Receta> l)
    {
        string n = Modelos.Nombre(r.Sale[0].Id);
        var otra = l.FirstOrDefault(x => x != r && Modelos.Nombre(x.Sale[0].Id) == n);
        if (otra == null)
            return n;
        var con = r.Entra.FirstOrDefault(e => otra.Entra.All(o => o.Id != e.Id));
        return con.Id == 0 ? n : n + T(" (con ", " (from ") + Modelos.Nombre(con.Id).ToLower() + ")";
    }

    private static int Hay(Aparato a, int id) =>
        a.Entra.TryGetValue(id, out int n) ? n : 0;
    private static bool Dentro(Aparato a, Receta r) =>
    r.Entra.All(e => Hay(a, e.Id) >= e.N);
    private static bool Junto_(Aparato a, Receta r) =>
    r.Entra.All(e => Hay(a, e.Id) + Tengo(e.Id) >= e.N);
    private static int _bienCuadro;

    private static void Bien(string s)
    {
        _bien = _bien != null && _bienCuadro == Time.frameCount ? _bien + ",  " + s : s;
        _bienCuadro = Time.frameCount;
        _bienHasta = Time.unscaledTime + 3.2f;
    }

    /// <summary>Lo que suena mientras se mira la ventana: empieza, tres avisos que van subiendo de tono y terminado.</summary>
    private static void Oir(Aparato a)
    {
        if (_deQuien != a.Num)
        {
            _deQuien = a.Num;
            _comoAntes = a.Como;
            _avAntes = _av = a.Avance;
            return;
        }
        bool anda = a.Como == Marcha.Andando;
        if (anda && _comoAntes != Marcha.Andando)
            Ruidos.Golpe("empieza", .8f);
        if (anda)
            for (int k = 1; k <= 3; k++)
                if (_avAntes < k * .25f && a.Avance >= k * .25f && a.Avance - _avAntes < .5f)
                    Ruidos.Golpe("paso", .55f, null, .74f + k * .12f);
        if (_avAntes > .5f
            && a.Avance < _avAntes - .4f
            && a.Como is (Marcha.Andando or Marcha.SinMaterial or Marcha.Lleno or Marcha.Listo))
        {
            Ruidos.Golpe("listo", .9f);
            if (a.Sale.Count > 0 && _rMaquina.width > 0)
                Vuela(Icon(a.Sale.Keys.First()), _rMaquina, _rSale);
        }
        _comoAntes = a.Como;
        _avAntes = a.Avance;
    }

    private static readonly Dictionary<ushort, int> _habia = new();
    private static float _golpe;

    /// <summary>Las cintas: el rodar de la más cercana, el golpe de lo que cae en un almacén y el del clasificador cuando manda algo. Sale de lo que se ve, así también suena para los invitados.</summary>
    private static void Linea(Vector3 y, float t)
    {
        Aparato rueda = null;
        float m = 196f;
        foreach (var a in Inge.M.L)
        {
            if (!a.EsCinta && !a.EsAlmacen)
                continue;
            float d = (new Vector3(a.X, a.Y, a.Z) - y).sqrMagnitude;
            if (d > 256f)
            {
                _habia.Remove(a.Num);
                continue;
            }
            if (a.EsCinta && a.Anda && a.Lleva.Count > 0 && d < m)
            {
                m = d;
                rueda = a;
            }
            if (a.EsCinta && a.Tipo != Tipo.Clasificador)
                continue;
            int n = a.EsAlmacen ? a.Entra.Values.Sum() : a.Lleva.Count;
            bool tenia = _habia.TryGetValue(a.Num, out var antes);
            _habia[a.Num] = n;
            if (!tenia || a == A || t < _golpe)
                continue;
            if (a.EsAlmacen ? n > antes : n < antes)
            {
                _golpe = t + .5f;
                Ruidos.Golpe(a.EsAlmacen ? "cae" : "desvia", a.EsAlmacen ? .5f : .4f, new Vector3(a.X, a.Y + .7f, a.Z), .94f + UnityEngine.Random.value * .12f);
            }
        }
        if (rueda != null) Ruidos.Motor("cinta", new Vector3(rueda.X, rueda.Y + .6f, rueda.Z), .38f);
    }

    /// <summary>Lo que se oye en el mundo: el motor de las que trabajan cerca y un timbre cuando a una se le acaba la tanda.</summary>
    internal static void Oido(float t)
    {
        if (t < _proxOido)
            return;
        _proxOido = t + .3f;
        if (Config.Ruido.Value <= 0)
            return;
        var y = LocalPlayer.Transform.position;
        var cerca = new Dictionary<Tipo, (float D, Aparato A)>();
        foreach (var a in Inge.M.L)
        {
            if (!a.EsMaquina)
                continue;
            float d = (new Vector3(a.X, a.Y, a.Z) - y).sqrMagnitude;
            if (d > 400f)
            {
                _marchas.Remove(a.Num);
                continue;
            }
            if (_marchas.TryGetValue(a.Num, out var v)
            && v.Como == Marcha.Andando
            && a.Como is (Marcha.SinMaterial or Marcha.Lleno or Marcha.Listo)
            && a != A)
                Ruidos.Golpe("listo", .8f, new Vector3(a.X, a.Y + 1, a.Z));
            _marchas[a.Num] = (a.Como, a.Avance);
            if (a.Como == Marcha.Andando && (!cerca.TryGetValue(a.Tipo, out var c) || d < c.D))
                cerca[a.Tipo] = (d, a);
        }
        foreach (var a in Inge.M.L)
            if (a.DaSeñal && a.Reglas.Count > 0)
            {
                int v = 0;
                for (int i = 0; i < a.Reglas.Count; i++)
                    if (a.Reglas[i].Cumple)
                        v |= 1 << i;
                bool tenia = _avisaba.TryGetValue(a.Num, out int an);
                _avisaba[a.Num] = v;
                if (tenia && an != v && (new Vector3(a.X, a.Y, a.Z) - y).sqrMagnitude < 400f)
                {
                    Ruidos.Golpe("clic", .6f, new Vector3(a.X, a.Y + .8f, a.Z), 1.1f);
                    Ruidos.Golpe("paso", .5f, new Vector3(a.X, a.Y + .8f, a.Z), (v & ~an) != 0 ? 1.25f : .85f);
                }
            }
        Linea(y, t);
        foreach (var (k, v) in cerca) Ruidos.Motor(Motor_(k), new Vector3(v.A.X, v.A.Y + 1, v.A.Z), v.A == A ? .5f : .55f);
    }

    /// <summary>Lo que se lee arriba en grande.</summary>
    private static (string S, string Sub, Color C) Cuenta_(Aparato a, Receta r, List<Receta> l)
    {
        if (_bien != null && Time.unscaledTime < _bienHasta)
            return (_bien, T("Ya está en tu mochila.", "It is in your backpack now."), Tuyo);
        if (_dice != null && Time.unscaledTime < _diceHasta)
            return (_dice, null, _dice == T("Mejora puesta", "Upgrade installed") ? Tuyo : Falta);
        if (Hoja == (a.Tipo == Tipo.Taladro ? 2 : 3))
            return DeMejora(a);
        if (Cortado(a))
            return (T("Sin corriente: la cortaron los fusibles", "No power: the fuse box cut it"), T("La corriente no alcanza para todo. Vuelve sola cuando alcance.", "There is not enough power for everything. It comes back on its own."), Falta);
        if (!a.Activo)
            return (T("Está apagada", "It is off"), a.Manda >= 0
            ? T("La apagó el controlador de la red.", "The network controller turned it off.")
            : T("Préndela con el botón de abajo.", "Turn it on with the button below."), Falta);
        if (DePedidos(a, l) is { } dp)
            return dp;
        if (a.Como == Marcha.Lleno)
            return (T("Está llena", "It is full"), T("Pasa a tu mochila lo que ya hizo y sigue sola.", "Move what it made to your backpack and it goes on."), Falta);
        if (a.Tipo == Tipo.Taladro)
            return a.Como == Marcha.Andando
            ? (Verbo(a.Tipo) + ": " + (a.Veta != 0 ? Modelos.Nombre(a.Veta) : T("piedra", "stone")), T("Trabaja sin parar mientras tenga corriente.", "Works on its own while it has power."), Hace)
            : (T("No tiene corriente", "It has no power"), SinLuz(a), Falta);
        if (r == null)
            return (T("Elige qué quieres armar", "Pick what to build"), T("Toca algo de la lista de la izquierda.", "Click something in the list on the left."), Pone);
        string n = Nom(r, l);
        bool anda = a.Como == Marcha.Andando && a.Corriente;
        var en = l.FirstOrDefault(x => (a.Tipo != Tipo.Ensambladora && a.Cola.Count == 0 || x == r) && Dentro(a, x));
        if (anda && en != null)
        {
            int s = Mathf.Max(1, Mathf.CeilToInt((1 - _av) * Motor.Seg(a, en))), mas = en.Entra.Min(e => Hay(a, e.Id) / e.N) - 1;
            return ($"{Verbo(a.Tipo)}: {(en.Sale[0].N > 1 ? en.Sale[0].N + " × " : "")}{Nom(en, l)}", (Comun.Idioma.Chino ? $"{s} 秒后完成" : T($"Sale en {s} s", $"Done in {s} s")) + (mas > 0
            ? (Comun.Idioma.Chino
            ? $"  ·  之后还有 {mas} 个"
            : T($"  ·  después hace {mas} más", $"  ·  then {mas} more"))
            : T("  ·  es la última con lo que tiene", "  ·  last one with what it has")), Hace);
        }
        if (!Dentro(a, r))
        {
            bool si = Junto_(a, r);
            int Le(int id, int pide) => pide - Hay(a, id) - (si ? 0 : Tengo(id));
            var s = string.Join(", ", r.Entra.Where(e => Le(e.Id, e.N) > 0).Select(e => $"{Le(e.Id, e.N)} × {Modelos.Nombre(e.Id)}"));
            return ((si ? T("Échale ", "Add ") : T("Te falta conseguir ", "You still need ")) + s, si
            ? (Comun.Idioma.Chino
            ? $"你已携带。可制作：{n}。"
            : T($"Ya lo llevas en la mochila. Con eso hace: {n}.", $"You are carrying it. With that it makes: {n}."))
            : (Comun.Idioma.Chino
            ? $"要制作：{n}。缺少的以粉色显示。"
            : T($"Para hacer: {n}. Lo que falta sale en rosado.", $"To make: {n}. What is missing shows in pink.")), si ? Pone : Falta);
        }
        return (T("No tiene corriente", "It has no power"), SinLuz(a), Falta);
    }

    private static string SinLuz(Aparato a) =>
        a.Red == 0
        ? T("Ponla junto a otro aparato eléctrico o tráele cable desde un generador.", "Place it next to another electric device or bring wire from a generator.")
        : T("La red no alcanza: prende un generador o apaga algo.", "The network falls short: start a generator or turn something off.");

    private static void Taller_(float an, float al)
    {
        var a = A;
        Estilos_();
        var r = new Rect((an - FW) / 2, (al - FH) / 2, FW, FH);
        Caja(r, Fondo);
        Raya(new Rect(r.x, r.y, FW, 3));
        Di(new Rect(r.x + 24, r.y + 12, 600, 34), Obra.Nombre(a.Tipo), Titulo, Color.white);
        Di(new Rect(r.xMax - 224, r.y + 12, 200, 34), T("Esc para cerrar", "Esc to close"), Derecha, Tenue);
        var l = De(a.Tipo);
        bool arma = a.Tipo == Tipo.Ensambladora, tal = a.Tipo == Tipo.Taladro;
        bool ped = a.Cola.Count > 0;
        var toca = ped && !a.Termino ? Inge.M.De(a, a.Cola[a.Va]) : null;
        Pestanas(r.x + 330, r.y + 14, Con_(a, tal
        ? new[] { T("Trabajo", "Work", "工作"), T("Señales", "Signals", "信号") }
        : new[] { T("Fabricar", "Make", "制作"), T("Pedidos", "Orders", "订单") + (ped ? $" · {a.Cola.Count}" : ""), T("Señales", "Signals", "信号") + (a.Reglas.Count > 0 ? $" · {a.Reglas.Count}" : "") }));
        int es = ped ? toca == null ? _ve : l.IndexOf(toca) : arma ? a.Elige - 1 : _ve;
        if (!arma && !tal && (es < 0 || es >= l.Count))
        {
            es = l.FindIndex(x => Dentro(a, x));
            if (es < 0)
                es = l.FindIndex(x => Junto_(a, x));
            if (es < 0)
                es = 0;
        }
        var x_ = es >= 0 && es < l.Count ? l[es] : null;
        var marcha = a.Como == Marcha.Andando
        ? l.FirstOrDefault(x => (!arma && !ped || x == x_) && Dentro(a, x))
        : null;
        _av = Sigue(_av, a.Avance, Motor.Seg(a, marcha), a.Como == Marcha.Andando);
        var (s, sub, c) = Cuenta_(a, x_, l);
        Titular(new Rect(r.x + 20, r.y + 54, FW - 40, 68), s, sub, c);
        float y = r.y + 134, h = FH - 134 - 66;
        if (Hoja > 0)
        {
            var hz = new Rect(r.x + 20, y, FW - 40, h);
            if (Hoja == (tal ? 2 : 3))
                Mejoras(hz, a);
            else if (Hoja == 1 && !tal)
                Pedidos(hz, a, l);
            else
                Senales(hz, a);
            Pie(new Rect(r.x + 20, r.yMax - 54, FW - 40, 42), a);
            Vuelos();
            return;
        }
        var z = new Rect(r.x + 20, y, 312, h);
        if (arma)
        {
            var van = Enumerable.Range(0, l.Count).Where(i => Buscador.Va(l[i].Sale[0].Id, l[i].Sale.Concat(l[i].Entra).Select(q => q.Id), Junto_(a, l[i]))).ToList();
            var o = van.Select(i => l[i]).Select(x => (Icon(x.Sale[0].Id), Nom(x, l), Junto_(a, x), x == marcha)).ToList();
            int k = Escoger(z, T("¿Qué quieres armar?", "What to build?"), o, van.IndexOf(es), ref _pagR, T("en verde: ya te alcanza el material", "green: you have the materials"), Buscador.Alto);
            Buscador.Barra(z, ref _pagR);
            if (van.Count == 0)
                Di(new Rect(z.x + 14, z.y + 156, z.width - 28, 44), Buscador.Nada, ChicoC, Tenue);
            if (k >= 0)
                k = van[k];
            if (k >= 0 && ped)
            {
                Ruidos.Golpe("falta", .7f);
                Dice(T("Tiene pedidos: cámbialos en la pestaña de al lado", "It has orders: change them in the next tab", "有订单：请在旁边的标签页修改"));
            }
            else if (k >= 0)
            {
                Ruidos.Golpe("clic", .7f);
                ushort q = (ushort)(k == es ? 0 : k + 1);
                Inge.Pedir(Pide.Elige, a, w => w.Write(q), _ => _proxCont = 0);
            }
        }
        else if (tal)
        {
            Redonda(z, Tarjeta, true);
            Di(new Rect(z.x + 14, z.y + 12, z.width - 28, 28), T("Qué hace", "What it does"), Nombre, Color.white);
            Di(new Rect(z.x + 14, z.y + 50, z.width - 28, 200), Textos.Hace(a.Tipo), Parrafo, Claro);
        }
        else Pares(z, a, l, es, marcha);
        float x0 = r.x + 344;
        var c1 = Columna(new Rect(x0, y, 340, h), 1, tal ? T("De dónde saca", "Where it digs") : T("Echa los materiales", "Add the materials"), Pone);
        var c2 = Columna(new Rect(x0 + 396, y, 212, h), 2, tal ? T("Perfora", "It drills") : T("Se hace", "It gets made"), Hace);
        var c3 = Columna(new Rect(x0 + 664, y, 172, h), 3, T("Recoge", "Collect"), Tuyo);
        bool anda = a.Como == Marcha.Andando;
        float fy = y + 96;
        Flecha(new Rect(x0 + 342, fy, 52, 34), tal ? anda ? 1 : 0
        : x_ == null ? 0
        : x_.Entra.Average(e => Mathf.Clamp01(Hay(a, e.Id) / (float)e.N)), Pone, anda);
        Flecha(new Rect(x0 + 610, fy, 52, 34), a.Sale.Count > 0 ? 1 : 0, Tuyo, a.Sale.Count > 0);
        if (tal)
        {
            var q = new Rect(c1.x + 98, c1.y + 20, 120, 120);
            int id = a.Veta != 0 ? a.Veta : 640;
            Cuadro(q, Icon(id), null, Pone, Color.white);
            Di(new Rect(c1.x, q.yMax + 10, c1.width, 44), a.Veta != 0
            ? T("Una veta de ", "A vein of ") + Modelos.Nombre(id).ToLower()
            : T("El suelo: solo piedra", "Plain ground: only stone"), MedioC, Color.white);
            Di(new Rect(c1.x, q.yMax + 60, c1.width, 60), a.Veta != 0
            ? T("La mitad de las veces saca el mineral; el resto, piedra.", "Half the time it brings up ore; the rest is stone.")
            : T("Ponlo sobre una veta para que saque mineral.", "Place it over a vein to bring up ore."), ChicoC, Tenue);
        }
        else if (x_ == null)
            Di(c1, T("Aquí verás qué materiales pide lo que elijas.", "The materials for what you pick show up here."), ChicoC, Tenue);
        else
            Materiales(c1, a, x_, l);
        Resultado(c2, a, x_, marcha, l, anda, tal);
        Salida(c3, a, x_);
        Pie(new Rect(r.x + 20, r.yMax - 54, FW - 40, 42), a);
        Vuelos();
    }

    /// <summary>Lo que se le puede echar. Se mueve por la lista ya filtrada, pero escoge el número de siempre.</summary>
    private static void Pares(Rect z, Aparato a, List<Receta> l, int es, Receta marcha)
    {
        Redonda(z, Tarjeta, true);
        Di(new Rect(z.x + 14, z.y + 12, z.width - 110, 28), T("¿Qué le vas a echar?", "What will you add?"), Nombre, Color.white);
        Buscador.Barra(z, ref _pagR);
        const float h = 50, ini = 50 + Buscador.Alto;
        var o = Enumerable.Range(0, l.Count).Where(i => Buscador.Va(l[i].Entra[0].Id, l[i].Entra.Concat(l[i].Sale).Select(q => q.Id), Junto_(a, l[i]))).ToList();
        int por = Math.Max(1, (int)((z.height - 32 - ini) / (h + 5)));
        Paginas(z, o.Count, por, ref _pagR);
        var e = Event.current;
        if (o.Count == 0)
            Di(new Rect(z.x + 14, z.y + ini + 6, z.width - 28, 44), Buscador.Nada, ChicoC, Tenue);
        for (int v = _pagR * por; v < o.Count && v < (_pagR + 1) * por; v++)
        {
            int i = o[v];
            var x = l[i];
            var c = new Rect(z.x + 12, z.y + ini + (v - _pagR * por) * (h + 5), z.width - 24, h);
            bool enc = c.Contains(e.mousePosition), si = Junto_(a, x);
            if (i == es)
                Brillo(c);
            else
                Redonda(c, enc ? new Color(.190f, .218f, .350f) : Gris);
            var t = si || i == es ? Color.white : new Color(1, 1, 1, .62f);
            Icono(new Rect(c.x + 5, c.y + 5, 40, 40), Icon(x.Entra[0].Id), t);
            Di(new Rect(c.x + 49, c.y, 80, h), Modelos.Nombre(x.Entra[0].Id), Chico, si || i == es ? Color.white : Tenue);
            Flecha(new Rect(c.x + 130, c.y + 17, 26, 16), 1, i == es ? Color.white : si ? Tuyo : Tenue, false);
            int n = Math.Min(3, x.Sale.Length);
            if (n == 1)
            {
                Icono(new Rect(c.x + 160, c.y + 5, 40, 40), Icon(x.Sale[0].Id), t);
                Di(new Rect(c.x + 204, c.y, 74, h), Modelos.Nombre(x.Sale[0].Id), Chico, si || i == es ? Color.white : Tenue);
            }
            else
                for (int k = 0; k < n; k++)
                {
                    Icono(new Rect(c.x + 160 + k * 38, c.y + 3, 34, 34), Icon(x.Sale[k].Id), t);
                    Di(new Rect(c.x + 160 + k * 38, c.y + 34, 34, 15), "× " + x.Sale[k].N, MenorC, si || i == es ? Color.white : Tenue);
                }
            if (x == marcha || si)
                Caja(new Rect(c.xMax - 9, c.y + 10, 4, h - 20), x == marcha ? Hace : Tuyo);
            if (enc && e.type == EventType.MouseDown && e.button == 0)
            {
                e.Use();
                _ve = i;
                Ruidos.Golpe("clic", .7f);
            }
        }
        Caja(new Rect(z.x + 16, z.yMax - 22, 4, 12), Tuyo);
        Di(new Rect(z.x + 26, z.yMax - 28, z.width - 40, 24), T("en verde: ya tienes con qué", "green: you have what it needs"), Menor, Tenue);
    }

    private static void Echar_(Aparato a, int id, int n, Rect de)
    {
        if (n <= 0)
            return;
        int antes = Tengo(id);
        _espera = 0;
        Meter(a, id, n);
        if (Carga.Tengo(id) < antes)
        {
            Ruidos.Golpe("echa", .9f);
            Vuela(Icon(id), de, _rMaquina);
        }
    }

    private static int Entra_(Aparato a, int id, int n) =>
        Math.Min(Math.Min(n, Tengo(id)), Inge.Mando ? Inge.M.CabeAMano(a, id) : 999);

    private static void Materiales(Rect z, Aparato a, Receta x, List<Receta> l)
    {
        var sobra = a.Entra.Where(k => x.Entra.All(e => e.Id != k.Key)).ToList();
        float abajo = sobra.Count > 0 ? 112 : 56, h = Mathf.Min(82, (z.height - abajo) / x.Entra.Length);
        bool falta = !Dentro(a, x);
        for (int i = 0; i < x.Entra.Length; i++)
        {
            var (id, n) = x.Entra[i];
            int hay = Hay(a, id), ll = Tengo(id), pon = Entra_(a, id, hay < n ? n - hay : 999);
            var f = new Rect(z.x, z.y + i * h, z.width, h - 6);
            int k = Material(f, Icon(id), Modelos.Nombre(id), hay, n, ll, ll > 0 ? (Comun.Idioma.Chino ? $"背包中：{ll}" : T($"en tu mochila: {ll}", $"in your backpack: {ll}"))
            : hay >= n ? T("completo", "complete")
            : T("no llevas: consíguelo", "none on you: find some"), pon > 0 ? (Comun.Idioma.Chino ? $"加入 {pon}" : T($"Echar {pon}", $"Add {pon}"))
            : hay >= n ? T("Listo", "Ready")
            : T("Falta", "Missing"), pon > 0, hay > 0 ? (Comun.Idioma.Chino ? $"拿取 {hay}" : T($"Sacar {hay}", $"Take {hay}")) : null);
            if (k == 1)
                Echar_(a, id, pon, f);
            else if (k == 2)
            {
                Ruidos.Golpe("toma", .9f);
                Vuela(Icon(id), f, _rMochila);
                _espera = 0;
                Sacar(a, false, id, hay);
            }
        }
        if (sobra.Count > 0)
        {
            float q = z.yMax - 104;
            Di(new Rect(z.x, q, z.width, 18), T("También tiene adentro (toca para sacarlo):", "Also inside (click to take it):"), Menor, Tenue);
            for (int i = 0; i < sobra.Count && i < 6; i++)
            {
                var c = new Rect(z.x + i * 38, q + 20, 34, 34);
                Cuadro(c, Icon(sobra[i].Key), sobra[i].Value.ToString(), Gris, Color.white);
                if (Event.current.type == EventType.MouseDown && c.Contains(Event.current.mousePosition))
                {
                    Event.current.Use();
                    Ruidos.Golpe("toma", .9f);
                    Vuela(Icon(sobra[i].Key), c, _rMochila);
                    _espera = 0;
                    Sacar(a, false, sobra[i].Key, sobra[i].Value);
                }
            }
        }
        var van = x.Entra.Select(e => (e.Id, N: Entra_(a, e.Id, falta ? Math.Max(0, e.N - Hay(a, e.Id)) : e.N))).Where(e => e.N > 0).ToList();
        if (Grande(new Rect(z.x, z.yMax - 44, z.width, 44), van.Count == 0 ? falta ? T("No llevas lo que falta", "You lack the materials") : T("Tiene todo", "It has everything")
        : falta ? T("Echar lo que falta", "Add what is missing")
        : T("Echar para otra más", "Add for one more"), Pone, van.Count > 0))
            foreach (var (id, n) in van) Echar_(a, id, n, new Rect(z.x, z.yMax - 44, 60, 44));
    }

    private static void Resultado(Rect z, Aparato a, Receta x, Receta marcha, List<Receta> l, bool anda, bool tal)
    {
        var m = marcha ?? x;
        int id = tal ? a.Veta != 0 ? a.Veta : 476 : m?.Sale[0].Id ?? 0;
        var q = new Rect(z.x + (z.width - 132) / 2, z.y + 6, 132, 132);
        _rMaquina = q;
        if (id == 0)
        {
            Cuadro(q, null, null, Gris, Color.white);
            Di(q, "?", Enorme, Tenue);
            return;
        }
        Cuadro(q, Icon(id), !tal && m.Sale[0].N > 1 ? "× " + m.Sale[0].N : null, anda ? Hace : Gris, anda || x != null && Dentro(a, x) ? Color.white : new Color(1, 1, 1, .55f));
        Di(new Rect(z.x - 6, q.yMax + 8, z.width + 12, 46), tal ? Modelos.Nombre(id) : Nom(m, l), MedioC, Color.white);
        float y = q.yMax + 58;
        if (!tal && m.Sale.Length > 1)
        {
            Di(new Rect(z.x, y, z.width, 18), T("y además", "and also"), ChicoC, Tenue);
            float w = (m.Sale.Length - 1) * 48;
            for (int i = 1; i < m.Sale.Length; i++)
                Cuadro(new Rect(z.x + (z.width - w) / 2 + (i - 1) * 48, y + 20, 42, 42), Icon(m.Sale[i].Id), m.Sale[i].N.ToString(), Gris, Color.white);
            y += 72;
        }
        y = z.yMax - 118;
        Di(new Rect(z.x, y, z.width, 42), anda ? $"{Mathf.FloorToInt(_av * 100)} %" : "—", Enorme, anda ? Hace : Tenue);
        Flecha(new Rect(z.x + 24, y + 44, z.width - 48, 46), anda ? _av : 0, Hace, anda);
        Di(new Rect(z.x, y + 94, z.width, 20), anda
        ? (Comun.Idioma.Chino
        ? $"{Mathf.Max(1, Mathf.CeilToInt((1 - _av) * Motor.Seg(a, m)))} 秒后完成"
        : T($"sale en {Mathf.Max(1, Mathf.CeilToInt((1 - _av) * Motor.Seg(a, m)))} s", $"done in {Mathf.Max(1, Mathf.CeilToInt((1 - _av) * Motor.Seg(a, m)))} s"))
        : (Comun.Idioma.Chino
        ? $"需要 {Motor.Seg(a, m):F0} 秒"
        : T($"tarda {Motor.Seg(a, m):F0} s", $"takes {Motor.Seg(a, m):F0} s")), ChicoC, Tenue);
    }

    private static void Tomar_(Aparato a, int id, int n, Rect de)
    {
        int cabe = 0;
        try
        {
            cabe = Carga.Caben(id);
        }
        catch
        {
            cabe = n;
        }
        n = Math.Min(n, cabe);
        if (n <= 0)
        {
            Ruidos.Golpe("falta", .8f);
            Dice((Comun.Idioma.Chino
            ? $"你的背包装不下更多{Modelos.Nombre(id)}"
            : T($"No te cabe más {Modelos.Nombre(id).ToLower()} en la mochila", $"Your backpack cannot hold more {Modelos.Nombre(id).ToLower()}")));
            return;
        }
        _espera = 0;
        Sacar(a, true, id, n);
        Ruidos.Golpe("toma", 1f);
        Vuela(Icon(id), de, _rMochila);
        Bien($"+ {n}  {Modelos.Nombre(id)}");
    }

    private static void Salida(Rect z, Aparato a, Receta x)
    {
        var l = a.Sale.ToList();
        float w = (z.width - 8) / 2;
        _rSale = new Rect(z.x, z.y + 6, w, w);
        if (l.Count == 0)
        {
            Redonda(new Rect(z.x + 18, z.y + 6, z.width - 36, z.width - 36), Hueco, true);
            Di(new Rect(z.x + 24, z.y + 6, z.width - 48, z.width - 36), T("Aquí sale lo que haga", "What it makes shows here"), ChicoC, Tenue);
        }
        else if (l.Count == 1)
        {
            var q = new Rect(z.x + 18, z.y + 6, z.width - 36, z.width - 36);
            _rSale = q;
            Cuadro(q, Icon(l[0].Key), l[0].Value.ToString(), Tuyo, Color.white);
            Di(new Rect(z.x - 6, q.yMax + 6, z.width + 12, 40), Modelos.Nombre(l[0].Key), MedioC, Color.white);
            if (Event.current.type == EventType.MouseDown && q.Contains(Event.current.mousePosition))
            {
                Event.current.Use();
                Tomar_(a, l[0].Key, l[0].Value, q);
                return;
            }
        }
        else
            for (int i = 0; i < l.Count && i < 4; i++)
            {
                var q = new Rect(z.x + i % 2 * (w + 8), z.y + 6 + i / 2 * (w + 30), w, w);
                Cuadro(q, Icon(l[i].Key), l[i].Value.ToString(), Tuyo, Color.white);
                Di(new Rect(q.x - 3, q.yMax + 1, w + 6, 28), Modelos.Nombre(l[i].Key), _chico ??= new GUIStyle(MenorC) { wordWrap = true, fontSize = 11 }, Claro);
                if (Event.current.type == EventType.MouseDown && q.Contains(Event.current.mousePosition))
                {
                    Event.current.Use();
                    Tomar_(a, l[i].Key, l[i].Value, q);
                    return;
                }
            }
        float y = z.yMax - 44;
        int id = l.Count > 0 ? l[0].Key : x?.Sale[0].Id ?? 0;
        bool hay = l.Count > 0;
        _rMochila = new Rect(z.x + z.width / 2 - 30, y - 94, 60, 60);
        Flecha_(new Rect(z.x + z.width / 2 - 13, y - 126, 26, 26), hay);
        Mochila(new Rect(z.x + z.width / 2 - 32, y - 96, 64, 86), id == 0 || l.Count > 1
        ? T("tu mochila", "your backpack")
        : (Comun.Idioma.Chino ? $"你有 {Tengo(id)}" : T($"llevas {Tengo(id)}", $"you have {Tengo(id)}")), hay);
        if (Grande(new Rect(z.x - 4, y, z.width + 8, 44), hay ? T("A mi mochila", "Take it") : T("Nada todavía", "Nothing yet"), Tuyo, hay))
            foreach (var (k, n) in l) Tomar_(a, k, n, _rSale);
    }

    /// <summary>Hacia abajo, a la mochila.</summary>
    private static void Flecha_(Rect r, bool viva)
    {
        var m = GUI.matrix;
        GUIUtility.RotateAroundPivot(90, r.center);
        Flecha(r, viva ? 1 : 0, Tuyo, false);
        GUI.matrix = m;
    }

    private static void Pie(Rect r, Aparato a)
    {
        Redonda(r, Tarjeta);
        var i = new Rect(r.x + 12, r.y + 9, 44, 24);
        bool enc = new Rect(r.x, r.y, 190, r.height).Contains(Event.current.mousePosition);
        Interruptor_(i, a.Activo, enc);
        Di(new Rect(r.x + 66, r.y, 120, r.height), a.Activo ? T("Prendida", "On") : T("Apagada", "Off"), Texto, a.Activo ? Color.white : Falta);
        if (enc && Event.current.type == EventType.MouseDown && Event.current.button == 0)
        {
            Event.current.Use();
            Alternar(a);
        }
        var de = Grupos(new Rect(r.xMax - 304, r.y + 6, 296, 30), a, false);
        bool red = Inge.M.Redes.TryGetValue(a.Red, out var q) && a.Red != 0;
        if (de != null)
            Di(new Rect(r.x + 200, r.y, 480, r.height), T("Grupo", "Group", "分组") + " " + de, Texto, Claro);
        else
            Di(new Rect(r.x + 200, r.y, 540, r.height), (Comun.Idioma.Chino
            ? $"耗电 {Motor.Gasta(a):F0} W"
            : T($"Gasta {Motor.Gasta(a):F0} W", $"Uses {Motor.Gasta(a):F0} W")) + (red ? (Comun.Idioma.Chino
            ? $"   ·   电网供电 {q.Da:F0} W，用电 {q.Pide:F0} W"
            : T($"   ·   la red da {q.Da:F0} W y se usan {q.Pide:F0} W", $"   ·   the network gives {q.Da:F0} W, {q.Pide:F0} W used"))
            : a.Red == 0 ? T("   ·   no está conectada a ninguna red", "   ·   not connected to any network")
            : ""), Texto, a.Red == 0 || red && q.Falta ? Falta : Tenue);
        Di(new Rect(r.xMax - 400, r.y, 86, r.height), T("Grupo", "Group", "分组"), Derecha, Tenue);
    }
}
