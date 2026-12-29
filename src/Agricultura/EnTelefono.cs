// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// El huerto en el celular del juego, y lo que dice cada parcela cuando la enfoca una cámara de Ingeniería.
using System;
using System.Collections.Generic;
using System.Linq;
using Comun;
using UnityEngine;
using static Comun.Idioma;
using static Comun.Lienzo;
namespace Agricultura;

internal static class EnTelefono
{
    private static readonly Color Verde_ = new(.36f, .82f, .56f), Azul = Cartas.Agua;
    private static int _fila, _tope;

    internal static void Crear()
    {
        Visor.Crear("Agricultura", Digo);
        Telefono.Crear("huerto", 30, () => T("Huerto", "Farm", "农场"), "Agricultura", Pinta, () => _fila = _fila >= _tope ? 0 : _fila + 1, null, () => Todas().Count > 0, d => _fila = Mathf.Clamp(_fila - d, 0, _tope), pie: () => T("Rueda: subir y bajar\nClic derecho: menú (sostenido: grande)", "Wheel: scroll\nRight click: menu (hold: enlarge)", "滚轮：滚动\n右键：菜单（按住：放大）"), dato: Dato);
    }

    private static List<Parcela> Todas() =>
        Huerto.M?.Parcelas.Where(p => p.Lista && p.Tipo != Clase.Invernadero).ToList() ?? new();

    private static (string N, string D) Parte(Parcela p)
    {
        var s = Cartel.Texto(p);
        int i = s.IndexOf(" · ", StringComparison.Ordinal);
        return i < 0 ? (s, "") : (s[..i], s[(i + 3)..]);
    }

    private static bool Pide(Parcela p) =>
        p.Tipo == Clase.Bancal
        ? p.Cultivo != 0
        && (p.Muerta || p.Plaga != 0 || Huerto.M.ConSed && p.Agua < .25 && Motor.Etapa(p) < 3)
        : p.Como is Marcha.Apagado
        && p.Tipo is Clase.Aspersor or Clase.Bomba or Clase.Control or Clase.Cosechadora
        && p.Como == Marcha.Apagado
        || p.Como is Marcha.SinAgua or Marcha.SinSilo;

    private static bool Madura(Parcela p) =>
        p.Tipo == Clase.Bancal && p.Cultivo != 0 && !p.Muerta && Motor.Etapa(p) == 3;
    private static Color Color_(Parcela p) => Pide(p) ? Lienzo.Rojo : Madura(p) ? Verde_ : Azul;

    private static List<object[]> Digo(Vector3 o, float r)
    {
        var s = new List<object[]>();
        foreach (var p in Todas())
        {
            var q = new Vector3(p.X, p.Y, p.Z);
            if ((q - o).sqrMagnitude > r * r)
                continue;
            var (n, d) = Parte(p);
            if (p.Tipo == Clase.Bancal && p.Cultivo != 0 && !p.Muerta)
            {
                if (Huerto.M.ConSed)
                    d += "\n" + T("Agua", "Water", "水分") + $": {p.Agua * 100:F0} %";
                d += "\n" + T("Salud", "Health", "健康") + $": {p.Salud * 100:F0} %";
            }
            s.Add(new object[] { q + Vector3.up * (p.Tipo == Clase.Bancal ? .5f : 1f), n, d, Color_(p), Foto(p.Tipo, p.Cultivo), Tinte(p.Tipo, p.Cultivo) });
        }
        return s;
    }

    private static string Dato()
    {
        int c = 0, m = 0;
        foreach (var p in Huerto.M.Parcelas)
        {
            if (p.Lista && p.Tipo == Clase.Bancal && p.Cultivo != 0)
                c++;
            if (p.Lista && Madura(p))
                m++;
        }
        return m > 0 ? Chino ? $"{m} 可收获" : T($"{m} para cosechar", $"{m} ready")
        : Chino ? $"{c} 块作物"
        : T($"{c} cultivos", $"{c} crops");
    }

    /// <summary>La cosecha si hay algo sembrado, la azada si la tierra está vacía, y cada aparato con la suya.</summary>
    private static Texture Foto(Clase t, byte c) =>
        t != Clase.Bancal
        ? Cartas.Ficha_((int)t)
        : Dibujo.IconoDe(c == 0 ? "icono_azada" : "icono_" + Objetos.De(Objetos.DeCultivo(c)).Clave);

    private static Color Tinte(Clase t, byte c) => t != Clase.Bancal || c == 0 ? Color.white : Bolsa.DeColor(c, true);

    // Las parcelas iguales van juntas en una tarjeta: qué son, cuántas y cómo van.
    private sealed class Monton
    {
        internal Clase Tipo;
        internal byte Cultivo;
        internal int N, Orden;
        internal double Avance, Agua, Salud;
        internal string Dice;
        internal Color C;
        internal bool Planta;
    }

    private static List<Monton> _l = new();
    private static int _cu, _ma, _pi;
    private static float _prox;

    private static void Juntar()
    {
        if (Time.unscaledTime < _prox)
            return;
        _prox = Time.unscaledTime + 1;
        var d = new Dictionary<(Clase, byte, string), Monton>();
        _cu = _ma = _pi = 0;
        foreach (var p in Todas())
        {
            bool b = p.Tipo == Clase.Bancal, pl = b && p.Cultivo != 0 && !p.Muerta, pi = Pide(p), ma = Madura(p);
            if (b && p.Cultivo != 0)
                _cu++;
            if (ma)
                _ma++;
            if (pi)
                _pi++;
            string s = !b ? Parte(p).D
                : p.Cultivo == 0 ? T("Vacía", "Empty", "空地")
                : p.Muerta ? T("Marchita", "Withered", "枯萎")
                : p.Plaga != Plaga.Nada ? p.Plaga switch { Plaga.Hongo => T("Con hongo", "Fungus", "真菌"), Plaga.Pulgon => T("Con pulgón", "Aphids", "蚜虫"), _ => T("Con maleza", "Weeds", "杂草") }
                : pi ? T("Con sed", "Thirsty", "缺水")
                : ma ? T("Lista", "Ready", "可收获")
                : T("Creciendo", "Growing", "生长中");
            var k = (p.Tipo, p.Cultivo, s);
            if (!d.TryGetValue(k, out var m))
                d[k] = m = new Monton { Tipo = p.Tipo, Cultivo = p.Cultivo, Dice = s, C = Color_(p), Planta = pl, Orden = pi ? 0 : ma ? 1 : pl ? 2 : !b ? 3 : 4 };
            m.N++;
            m.Avance += p.Avance;
            m.Agua += p.Agua;
            m.Salud += p.Salud;
        }
        _l = d.Values.OrderBy(m => m.Orden).ThenByDescending(m => m.N).ToList();
    }

    private static void Pinta(float an, float al)
    {
        Juntar();
        float y = Cartas.Datos(an, 0, ($"{_cu}", T("cultivos", "crops", "作物"), Color.white), ($"{_ma}", T("listos", "ready", "可收获"), Verde_), ($"{_pi}", T("por atender", "need care", "需照料"), _pi == 0 ? Cartas.Suave : Lienzo.Rojo));
        Cartas.Rejilla(an, y, al, _l.Count, 220, 200, ref _fila, out _tope, (i, r) =>
        {
            var m = _l[i];
            float v = Cartas.Cosa(r, Foto(m.Tipo, m.Cultivo), m.N, m.Dice, m.C, Tinte(m.Tipo, m.Cultivo));
            if (!m.Planta)
                return;
            void Mide(string q, double n, Color c)
            {
                Di(new Rect(r.x + 14, v, 80, 24), q, Cartas.Chica, Cartas.Suave);
                Cartas.Medida(new Rect(r.x + 96, v + 8, r.width - 112, 9), (float)(n / m.N), c);
                v += 25;
            }
            if (Huerto.M.ConSed)
                Mide(T("Agua", "Water", "水分"), m.Agua, m.Agua / m.N < .25 ? Lienzo.Rojo : Azul);
            if (m.Orden == 2)
                Mide(T("Crece", "Growth", "生长"), m.Avance, Verde_);
            else
                Mide(T("Salud", "Health", "健康"), m.Salud, Verde_);
        });
    }
}
