// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// La compostera y el secadero: qué se echa, cómo va y a dónde sale. Se lee de izquierda a derecha, igual que las máquinas.
using System;
using System.Collections.Generic;
using Comun;
using UnityEngine;
using static Comun.Idioma;
using static Comun.Flujo;
using L = Comun.Lienzo;
namespace Agricultura;

public partial class Bolsa
{
    private static string _bien, _bienSub;
    private static float _bienHasta;
    private static Rect _rCentro, _rFin;
    private static int _pagT;

    private static void Bien(string s, string sub)
    {
        _bien = s;
        _bienSub = sub;
        _bienHasta = Time.unscaledTime + 4f;
    }

    private static Texture Ic(int id) =>
    Dibujo.IconoDe("icono_" + Objetos.De(id).Clave);

    private static bool Toco(Rect r)
    {
        var e = Event.current;
        if (e.type != EventType.MouseDown || e.button != 0 || !r.Contains(e.mousePosition))
            return false;
        e.Use();
        return true;
    }

    private static (Rect A, Rect B, Rect C) Pasos(Rect r, string s, string sub, Color c, string t1, string t2, string t3, bool lleno, bool anda, bool sale)
    {
        Estilos_();
        if (_bien != null && Time.unscaledTime < _bienHasta)
        {
            s = _bien;
            sub = _bienSub;
            c = Tuyo;
        }
        Titular(new Rect(r.x + 20, r.y + 54, W - 40, 68), s, sub, c);
        float y = r.y + 134, h = H - 134 - 48, x = r.x + 20;
        var a = Columna(new Rect(x, y, 440, h), 1, t1, Pone);
        var b = Columna(new Rect(x + 496, y, 196, h), 2, t2, Hace);
        var d = Columna(new Rect(x + 748, y, 212, h), 3, t3, Tuyo);
        Flecha(new Rect(x + 442, y + 116, 52, 34), lleno ? 1 : 0, Pone, anda);
        Flecha(new Rect(x + 694, y + 116, 52, 34), sale ? 1 : 0, Tuyo, sale);
        _rCentro = new Rect(b.x + 36, b.y + 30, 100, 100);
        _rFin = new Rect(d.x + 44, d.y + 20, 100, 100);
        return (a, b, d);
    }

    private static void Compostera(Rect r)
    {
        var p = _comp;
        int listas = Motor.Listas(p), cabe = Motor.Cabe(p), llevo = Semillas.Dosis(Semillas.Compost);
        float m = (float)p.Materia, f = (float)p.Nutri;
        double falta = f / (new[] { .35, .5, .35, .14 }[_estacion] * Math.Max(.01, Huerto.M.Ritmo));
        bool pudre = f > .01f;
        string d(int n) => (Chino ? $"{n} 份" : T(n == 1 ? "1 dosis" : $"{n} dosis", n == 1 ? "1 dose" : $"{n} doses"));
        string s = listas > 0 ? (Chino
            ? $"{d(listas)}堆肥可领取"
            : T($"Hay {d(listas)} de compost para recoger", $"{d(listas)} of compost to collect"))
            : pudre ? (Chino
            ? $"残渣正在腐熟：还需 {Tiempo(falta)}"
            : T($"Los restos se están pudriendo: listos en {Tiempo(falta)}", $"The scraps are rotting: ready in {Tiempo(falta)}"))
            : T("Échale restos para hacer compost", "Add scraps to make compost"), sub = listas > 0 ? T("Pásalo a tu bolsa de cultivo y de ahí se lo echas a las parcelas.", "Move it to your seed bag, then use it on your plots.")
            : pudre ? cabe > 0 ? T("Puedes seguir echándole. En verano va más rápido.", "You can keep adding. Summer is faster.") : T("Está llena: solo queda esperar. En verano va más rápido.", "It is full: just wait. Summer is faster.")
            : (Chino
            ? $"树叶、植物和不需要的食物。装满可得 {Motor.Dosis} 份。"
            : T($"Hojas, plantas y comida que no uses. Llena da {Motor.Dosis} dosis de abono.", $"Leaves, plants and food you don't need. A full bin gives {Motor.Dosis} doses."));
        var (a, b, c) = Pasos(r, s, sub, listas > 0 ? Tuyo : pudre ? Hace : Pone, T("Echa restos", "Add scraps"), T("Se pudre", "It rots"), T("A tu bolsa", "Your bag"), m + f > .01f, pudre, listas > 0);
        // 1: lo que llevas
        var l = new List<(int Id, int Pt)>();
        foreach (var (id, pt) in Restos)
        {
            if (Tengo(id) > 0)
                _vistos.Add(id);
            if (_vistos.Contains(id))
                l.Add((id, pt));
        }
        const float h = 54;
        int por = Math.Max(1, (int)((a.height - 4) / (h + 6)));
        Paginas(new Rect(a.x - 12, a.y - 50, a.width + 24, a.height + 50), l.Count, por, ref _pagT);
        if (l.Count == 0)
            Di(new Rect(a.x + 20, a.y + 60, a.width - 40, 80), T("No llevas nada que sirva. Recoge hojas o plantas silvestres, o trae arepas o cosecha del huerto.", "You carry nothing useful. Pick up leaves or wild plants, or bring arepas or crops."), ChicoC, Flujo.Falta);
        for (int i = _pagT * por; i < l.Count && i < (_pagT + 1) * por; i++)
        {
            var (id, pt) = l[i];
            int n = Tengo(id), van = Math.Min(Math.Min(n, cabe / pt), 200 / pt);
            var (ic, nom) = Cosa(id);
            var q = new Rect(a.x, a.y + (i - _pagT * por) * (h + 6), a.width, h);
            int k = Flujo.Fila(q, ic, Color.white, nom, n == 0
            ? T("se te acabó", "none left")
            : (Chino
            ? $"你有 {n}  ·  每个 {pt * 2.5f:0.#}%"
            : T($"llevas {n}  ·  {pt * 2.5f:0.#} % cada una", $"you have {n}  ·  {pt * 2.5f:0.#}% each")), n == 0 ? Flujo.Falta : Tenue, n > 0 && van == 0 ? T("No cabe", "Full") : T("Echar 1", "Add 1"), van > 0, van > 1 ? (Chino ? $"添加 {van}" : T($"Echar {van}", $"Add {van}")) : null, van > 1, 88);
            if (k > 0)
            {
                Ruidos.Golpe("echa", .8f);
                Vuela(ic, q, _rCentro);
                Echar(p, id, k == 1 ? 1 : van, pt);
            }
        }
        // 2: el cajón, que se va llenando
        var g = new Rect(b.x + 26, b.y + 6, b.width - 52, b.height - 128);
        L.Redonda(g, Gris, true);
        var v = new Rect(g.x + 5, g.y + 5, g.width - 10, g.height - 10);
        Caja(v, Hueco);
        float hm = v.height * m, hf = v.height * f;
        Caja(new Rect(v.x, v.yMax - hm, v.width, hm), Tuyo * new Color(.75f, .75f, .75f, 1));
        Caja(new Rect(v.x, v.yMax - hm - hf, v.width, hf), Hace * new Color(.62f, .62f, .62f, 1));
        if (hm > 26)
            DiS_(new Rect(v.x, v.yMax - hm, v.width, hm), T("hecho", "ready"));
        if (hf > 26)
            DiS_(new Rect(v.x, v.yMax - hm - hf, v.width, hf), T("pudriéndose", "rotting"));
        if (m + f < .01f)
            Di(v, T("vacía", "empty"), ChicoC, Tenue);
        float y = b.yMax - 112;
        Di(new Rect(b.x, y, b.width, 40), $"{(m + f) * 100:F0} %", Enorme, pudre ? Hace : m > 0 ? Tuyo : Tenue);
        Di(new Rect(b.x, y + 40, b.width, 20), cabe > 0 ? T("llena", "full") : T("llena del todo", "completely full"), ChicoC, Tenue);
        Di(new Rect(b.x - 6, y + 64, b.width + 12, 40), pudre
        ? (Chino
        ? $"其余还需 {Tiempo(falta)}"
        : T($"lo que falta sale en {Tiempo(falta)}", $"the rest is ready in {Tiempo(falta)}"))
        : "", ChicoC, Claro_);
        // 3: a dónde va
        var ico = Dibujo.IconoDe("dosis_compost");
        var t = _rFin;
        Cuadro(t, ico, listas > 0 ? listas.ToString() : null, listas > 0 ? Tuyo : Gris, new Color(1, 1, 1, listas > 0 ? 1 : .35f));
        Di(new Rect(c.x, t.yMax + 6, c.width, 22), T("Compost", "Compost"), MedioC, Color.white);
        Di(new Rect(c.x, t.yMax + 28, c.width, 20), listas > 0 ? T("listo para recoger", "ready to collect") : T("todavía no hay", "none yet"), ChicoC, listas > 0 ? Tuyo : Tenue);
        bool lleno = llevo + listas > Semillas.Tope;
        if (Grande(new Rect(c.x - 4, t.yMax + 58, c.width + 8, 46), listas == 0 ? T("Nada todavía", "Nothing yet")
        : lleno ? T("No te cabe más", "Bag is full")
        : T("Pasar a mi bolsa", "Move to my bag"), Tuyo, listas > 0 && !lleno))
        {
            Ruidos.Golpe("toma");
            Vuela(ico, t, new Rect(c.x + c.width / 2 - 26, c.yMax - 150, 52, 52));
            Bien((Chino
            ? $"种子袋增加 {d(listas)}堆肥"
            : T($"+ {d(listas)} de compost en tu bolsa de cultivo", $"+ {d(listas)} of compost in your seed bag")), (Chino
            ? $"在“肥料与药剂”中查看。你有 {llevo + listas} 份。"
            : T($"Está en la hoja «Abonos y remedios». Llevas {llevo + listas}.", $"Find it under “Soil & remedies”. You have {llevo + listas}.")));
            Sacar(p);
        }
        var bo = new Rect(c.x + c.width / 2 - 26, c.yMax - 150, 52, 52);
        GUI.color = Color.white;
        var ib = Ic(Objetos.Bolsa);
        if (ib != null)
            GUI.DrawTexture(bo, ib, ScaleMode.ScaleToFit);
        Di(new Rect(c.x - 6, c.yMax - 94, c.width + 12, 40), (Chino
        ? $"种子袋中有 {d(llevo)}堆肥"
        : T($"En tu bolsa llevas {d(llevo)} de compost", $"Your bag holds {d(llevo)} of compost")), ChicoC, llevo > 0 ? Color.white : Tenue);
        if (Boton(new Rect(c.x, c.yMax - 44, c.width, 36), T("Ver mis abonos", "See my fertilizers"), Semillas.TengoBolsa))
        {
            Ruidos.Golpe("clic");
            _comp = null;
            _hoja = 1;
            _bien = null;
            return;
        }
        Ojo(r);
        Vuelos();
    }

    private static readonly Color Claro_ = new(.84f, .87f, .95f);
    private static void DiS_(Rect r, string s) =>
    Di(r, s, ChicoC, new Color(.03f, .05f, .08f));

    private static void Secadero(Rect r)
    {
        var p = _comp;
        int secas = p.Cosas[0], hay = Motor.Dentro_(p), crudas = hay - secas, libre = Motor.Libre(p), llevo = Tengo(Objetos.Seca), sale = Math.Min(secas, Objetos.De(Objetos.Seca).Tope - llevo);
        double falta = (1 - p.Avance) / (Motor.Orea[_estacion] * Math.Max(.01, Huerto.M.Ritmo));
        bool llueve = Huerto.Tiempo().Llueve, anda = crudas > 0 && !llueve;
        string s = secas > 0 ? (Chino
            ? $"{secas} 份干菜可领取"
            : T(secas == 1
            ? "Hay 1 porción seca para recoger"
            : $"Hay {secas} porciones secas para recoger", secas == 1 ? "1 dried portion to collect" : $"{secas} dried portions to collect"))
            : crudas > 0 ? llueve ? T("Está lloviendo: mientras tanto no se seca", "It's raining: nothing dries for now") : (Chino
            ? $"晾晒中：还需 {Tiempo(falta)}"
            : T($"Secándose: listo en {Tiempo(falta)}", $"Drying: ready in {Tiempo(falta)}"))
            : T("Pon verduras a secar", "Hang vegetables to dry"), sub = secas > 0 ? T("Pásalas a tu mochila: duran mucho más que la verdura fresca.", "Move them to your backpack: they last much longer than fresh ones.")
            : crudas > 0 ? llueve ? T("Sigue sola cuando escampe.", "It goes on when the rain stops.") : T("En verano va más rápido. Si llueve, se detiene.", "Summer is faster. Rain stops it.")
            : T("La verdura seca no se daña y sirve para el camino.", "Dried vegetables keep well and travel well.");
        var (a, b, c) = Pasos(r, s, sub, secas > 0 ? Tuyo : crudas > 0 ? llueve ? Flujo.Falta : Hace : Pone, T("Pon verduras", "Add vegetables"), T("Se seca", "It dries"), T("Tu mochila", "Your backpack"), crudas > 0, anda, secas > 0);
        int k = 0;
        const float h = 54;
        for (byte v = 1; v <= 9; v++)
        {
            int por = Motor.Porciones(v);
            if (por == 0)
                continue;
            int id = Objetos.DeCultivo(v), t = Tengo(id), van = Math.Min(t, libre / por);
            var fi = Motor.De(v);
            var q = new Rect(a.x, a.y + k++ * (h + 5), a.width, h);
            if (q.yMax > a.yMax + 4)
                break;
            int z = Flujo.Fila(q, Ic(id), DeColor(v, true), T(fi.Es, fi.En), t == 0
            ? T("no llevas", "none on you")
            : (Chino
            ? $"你有 {t}  ·  可得 {por}"
            : T($"llevas {t}  ·  da {(por == 1 ? "1 porción" : por + " porciones")}", $"you have {t}  ·  gives {por}")), t == 0 ? Tenue : Claro_, t > 0 && van == 0 ? T("No cabe", "Full") : T("Poner 1", "Add 1"), van > 0, van > 1 ? (Chino ? $"添加 {van}" : T($"Poner {van}", $"Add {van}")) : null, van > 1, 88);
            if (z > 0)
            {
                Ruidos.Golpe("echa", .8f);
                Vuela(Ic(id), q, _rCentro);
                Guardar(p, v, z == 1 ? 1 : van);
            }
        }
        var seca = Ic(Objetos.Seca);
        Cuadro(_rCentro, seca, crudas > 0 ? crudas.ToString() : null, anda ? Hace : Gris, new Color(1, 1, 1, crudas > 0 ? 1 : .35f));
        Di(new Rect(b.x - 6, _rCentro.yMax + 6, b.width + 12, 24), crudas > 0 ? T("secándose", "drying") : T("vacío", "empty"), MedioC, crudas > 0 ? Color.white : Tenue);
        Di(new Rect(b.x, _rCentro.yMax + 28, b.width, 20), (Chino
        ? $"已用 {hay} / {Motor.CabeSecadero}"
        : T($"ocupado {hay} de {Motor.CabeSecadero}", $"{hay} of {Motor.CabeSecadero} in use")), ChicoC, Tenue);
        if (crudas > 0)
        {
            float y0 = _rCentro.yMax + 56;
            Di(new Rect(b.x - 6, y0, b.width + 12, 18), T("toca para sacarla", "click to take it back"), ChicoC, Tenue);
            int i = 0;
            for (byte v = 1; v <= 9; v++)
            {
                int n = p.Cosas[v];
                if (n == 0 || i >= 8)
                    continue;
                int id = Objetos.DeCultivo(v);
                var q = new Rect(b.x + 2 + i % 4 * 43, y0 + 20 + i / 4 * 43, 39, 39);
                i++;
                Cuadro(q, Ic(id), n.ToString(), Pone, DeColor(v, true));
                if (Tengo(id) < Objetos.De(id).Tope && Toco(q))
                {
                    Ruidos.Golpe("toma", .8f);
                    Vuela(Ic(id), q, _rFin);
                    Retirar(p, v, 1, id);
                }
            }
        }
        float y = b.yMax - 104;
        float av = crudas > 0 ? (float)p.Avance : 0;
        Di(new Rect(b.x, y, b.width, 40), crudas > 0 ? $"{av * 100:F0} %" : "—", Enorme, anda ? Hace : Tenue);
        Flecha(new Rect(b.x + 18, y + 42, b.width - 36, 42), av, Hace, anda);
        Di(new Rect(b.x - 6, y + 86, b.width + 12, 20), crudas > 0
        ? (Chino
        ? $"还需 {Tiempo(falta)}"
        : T($"listo en {Tiempo(falta)}", $"ready in {Tiempo(falta)}"))
        : "", ChicoC, Tenue);
        Cuadro(_rFin, seca, secas > 0 ? secas.ToString() : null, secas > 0 ? Tuyo : Gris, new Color(1, 1, 1, secas > 0 ? 1 : .35f));
        Di(new Rect(c.x - 6, _rFin.yMax + 6, c.width + 12, 24), T("Verdura seca", "Dried vegetables"), MedioC, Color.white);
        Di(new Rect(c.x, _rFin.yMax + 30, c.width, 20), secas > 0 ? T("lista para recoger", "ready to collect") : T("todavía no hay", "none yet"), ChicoC, secas > 0 ? Tuyo : Tenue);
        var mo = new Rect(c.x + c.width / 2 - 34, c.yMax - 158, 68, 90);
        Mochila(mo, (Chino ? $"你有 {llevo}" : T($"llevas {llevo}", $"you have {llevo}")), secas > 0);
        if (Grande(new Rect(c.x - 4, c.yMax - 50, c.width + 8, 46), secas == 0 ? T("Nada todavía", "Nothing yet")
        : sale > 0 ? T("A mi mochila", "Take it")
        : T("No te cabe más", "Backpack full"), Tuyo, sale > 0))
        {
            Ruidos.Golpe("toma");
            Vuela(seca, _rFin, mo);
            Bien($"+ {sale}  {T("verdura seca", "dried vegetables")}", (Chino
            ? $"已放入背包。你有 {llevo + sale} 份。"
            : T($"Ya está en tu mochila. Llevas {llevo + sale}.", $"It is in your backpack now. You have {llevo + sale}.")));
            Retirar(p, 0, sale, Objetos.Seca);
        }
        Ojo(r);
        Vuelos();
    }
}
