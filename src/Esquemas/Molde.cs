// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// Las piezas de una construcción en el mismo idioma en que el juego guarda lo construido. Aquí se arman, se unen entre sí y se escriben.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;
namespace Esquemas;
/// <summary>Una pieza del juego: un piso son 5 tablas, una pared 5 troncos, una viga un tronco.</summary>
internal sealed class Pieza
{
    internal int T;
    internal Vector3 P;
    internal Quaternion Q;
    internal readonly List<(int Perfil, Vector3 P, Quaternion Q, float L)> E = new();
    internal int[] Une;
    internal bool Ya; // Ya: es de la construcción a la que se pega; solo sirve para ordenar las etapas y luego se quita

    internal Pieza(int t, Vector3 p, Quaternion q)
    {
        T = t;
        P = p;
        Q = q;
    }

    internal Pieza Con(int perfil, Vector3 p, Quaternion q, float l = 1)
    {
        E.Add((perfil, P + Q * p, Q * q, l));
        return this;
    }
}
internal sealed class Molde
{
    internal const float C = 2.26f, H = 2.7f, F = .45f;
    internal const int Apoyo = 1, Poste = 2, Viga = 3, Piso = 4, Tejado = 5, Pared = 8, Preset = 11, Puerta = 16, VigaPiedra = 20, PostePiedra = 21;
    internal readonly List<Pieza> Piezas = new();
    internal bool Ya;

    internal Pieza Pon(int t, Vector3 p, Quaternion q)
    {
        var x = new Pieza(t, p, q) { Ya = Ya };
        Piezas.Add(x);
        return x;
    }

    private static readonly Quaternion DePie = Quaternion.Euler(-90, 0, 0);
    internal static Quaternion Giro(float y) => Quaternion.Euler(0, y, 0);

    // ---------- piezas sueltas, con las medidas que usa el juego ----------
    internal void Pata(Vector3 p) =>
        Pon(Apoyo, p, Quaternion.identity).Con(66, Vector3.zero, new Quaternion(0, .7071068f, .7071068f, 0));

    internal void Columna(Vector3 p, float alto = H)
    {
        foreach (var x in Piezas)
            if (x.T == Poste && (x.P - p).sqrMagnitude < .01f)
                return;
        int f = alto > 2 ? 2 : alto > 1 ? 41 : 42;
        Pon(Poste, p, Quaternion.identity).Con(f, new Vector3(0, alto / 2, 0), DePie);
    }

    /// <summary>Una viga de «p» hacia donde mira «y», de un cuadro de largo.</summary>
    internal void Tronco(Vector3 p, float y) =>
        Pon(Viga, p, Giro(y)).Con(1, new Vector3(0, 0, C / 2), Quaternion.identity);

    /// <summary>La viga inclinada del tejado: sale de lo alto y baja medio piso en un cuadro.</summary>
    internal void Caida(Vector3 alto, float y)
    {
        float l = Mathf.Sqrt(C * C + H * H / 4);
        Pon(Viga, alto, Giro(y)).Con(1, new Vector3(0, -H / 4, C / 2), Quaternion.Euler(Mathf.Atan2(H / 2, C) * Mathf.Rad2Deg, 0, 0), l / C);
    }

    internal void Tablas(Vector3 centro)
    {
        var p = Pon(Piso, centro + new Vector3(0, .1625f, 0), Quaternion.identity);
        for (int i = 0; i < 5; i++)
            p.Con(6, new Vector3((2 - i) * C / 5, 0, 0), Giro(i % 2 * 180));
    }

    /// <summary>«tipo»: 0 pared entera, 1 ventana, 2 puerta, 3 paso libre, 4 baranda. «y»: hacia dónde corre; su izquierda es afuera.</summary>
    internal void Muro(Vector3 centro, float y, int tipo)
    {
        var p = Pon(Pared, centro + new Vector3(0, F, 0), Giro(y));
        int n = tipo == 4 ? 2 : 5;
        for (int i = 0; i < n; i++)
            p.Con(tipo is 2 or 3 || tipo == 1 && i is 2 or 3 ? 4 : 5, new Vector3(0, i * F, 0), Quaternion.identity);
        if (tipo == 2)
            Pon(Puerta, centro + new Vector3(0, .225f, 0), Giro(y)).Con(23, Vector3.zero, Quaternion.identity);
    }

    /// <summary>Lo que cierra el triángulo bajo el tejado en un cuadro: «y» mira cuesta abajo y «alto» es la altura de arriba (la de abajo es medio piso menos).</summary>
    internal void Hastial(Vector3 centro, float y, float alto)
    {
        for (float b = 0; alto - b > .1f; b += H)
        {
            float a = alto - b, baja = a - H / 2;
            if (b > 0)
                Tronco(centro + new Vector3(0, b, 0) - Giro(y) * new Vector3(0, 0, C / 2), y);
            var p = Pon(Pared, centro + new Vector3(0, b + F, 0), Giro(y));
            int k = 1;
            for (; k <= 5 && k * F + F / 2 <= baja + .01f; k++)
                p.Con(5, new Vector3(0, (k - 1) * F, 0), Quaternion.identity);
            foreach (int c in baja > .1f ? new[] { 3, 2, 1 } : new[] { 2, 1 })
            {
                if (k > 5)
                    break;
                p.Con(6 + c, new Vector3(0, (k - 1) * F, -C / 2 + c * C / 8), Quaternion.identity);
                k++;
            }
        }
    }

    /// <summary>El tejado de un cuadro: tablas entre dos vigas inclinadas. «alto» es el centro de su borde de arriba y «y» hacia dónde cae.</summary>
    internal void Faldon(Vector3 alto, float y, int n)
    {
        float g = Mathf.Atan2(H / 2, C), paso = Mathf.Sqrt(C * C + H * H / 4) / 6;
        var baja = new Vector3(0, -Mathf.Sin(g), Mathf.Cos(g));
        var sube = new Vector3(0, Mathf.Cos(g), Mathf.Sin(g));
        var q = Quaternion.LookRotation(Vector3.right, sube);
        var p0 = sube * .163f + baja * (paso / 2);
        var p = Pon(Tejado, alto + Giro(y) * p0, Giro(y) * q);
        for (int i = 0; i < n; i++)
            p.Con(6, Quaternion.Inverse(q) * (baja * (paso * i)), Giro(i % 2 * 180));
    }

    // ---------- quién sostiene a quién ----------
    // Cada renglón: lado, tipo del vecino, dónde queda su centro respecto a la pieza. Sacado de una base de verdad del juego.
    private static Vector3 Centro(Pieza p) =>
        p.T == Viga ? p.P + p.Q * new Vector3(0, 0, C / 2) : p.P;
    private static readonly Dictionary<int, (int Lado, int T, Vector3 D)[]> Vecinos = Tabla();

    private static Dictionary<int, (int, int, Vector3)[]> Tabla()
    {
        const float m = C / 2;
        Vector3 v(float x, float y, float z) => new(x, y, z);
        (int, int, Vector3)[] poste(float h) => new[] { (0, Viga, v(0, h, -m)), (1, Viga, v(0, h, m)), (2, Viga, v(-m, h, 0)), (3, Viga, v(m, h, 0)) };
        var pie = new List<(int, int, Vector3)>(poste(H));
        pie.AddRange(poste(H / 2));
        pie.Add((5, Viga, v(0, 0, m)));
        pie.Add((5, Viga, v(0, 0, -m)));
        pie.Add((5, Viga, v(m, 0, 0)));
        pie.Add((5, Viga, v(-m, 0, 0)));
        var viga = new List<(int, int, Vector3)>();
        foreach (var (l, z) in new[] { (0, -m), (1, m) })
        {
            viga.Add((l, Apoyo, v(0, 0, z)));
            viga.Add((l, Poste, v(0, -H, z)));
            viga.Add((l, Poste, v(0, -H / 2, z)));
            viga.Add((l, Pared, v(0, F - H, 0)));
        }
        viga.AddRange(new[] { (3, Piso, v(-m, .1625f, 0)), (4, Piso, v(m, .1625f, 0)), (5, Pared, v(0, F, 0)), (6, Viga, v(-m, 0, m)), (7, Viga, v(m, 0, m)), (8, Viga, v(0, 0, C)), (9, Viga, v(-m, 0, -m)), (10, Viga, v(m, 0, -m)), (11, Viga, v(0, 0, -C)), (12, Poste, v(0, 0, -m)), (13, Poste, v(0, 0, m)), (14, Pared, v(0, F - H, 0)) });
        var piso = new[] { (0, Viga, v(0, -.1625f, -m)), (1, Viga, v(0, -.1625f, m)), (2, Pared, v(-m, F - .1625f, 0)), (3, Pared, v(m, F - .1625f, 0)), (4, Pared, v(0, F - .1625f, m)), (5, Pared, v(0, F - .1625f, -m)) };
        var muro = new[] { (4, Puerta, v(0, .225f - F, 0)), (5, Puerta, v(0, .225f - F, 0)), (6, Pared, v(-m, 0, m)), (7, Pared, v(m, 0, m)), (8, Pared, v(0, 0, C)), (9, Pared, v(-m, 0, -m)), (10, Pared, v(m, 0, -m)), (11, Pared, v(0, 0, -C)), (14, Viga, v(0, H - F, 0)), (15, Viga, v(0, -F, 0)) };
        return new() { [Apoyo] = poste(0), [Poste] = pie.ToArray(), [Viga] = viga.ToArray(), [Piso] = piso, [Pared] = muro, [Puerta] = new[] { (5, Pared, v(0, F - .225f, 0)) } };
    }

    private static int Lados(int t) =>
        t switch { Apoyo or Poste => 7, Viga => 16, Piso => 11, Tejado => 3, Pared => 18, Preset => 1, Puerta => 6, _ => 6 };
    private static bool Inclinada(Pieza p) =>
        p.T == Viga && Mathf.Abs((Quaternion.Inverse(p.Q) * (p.E[0].P - p.P)).y) > .1f;

    /// <summary>Une todo con sus vecinos. Una viga sin nada debajo se apoya en la viga que la cruza.</summary>
    internal void Unir()
    {
        var donde = new Dictionary<(int, int, int, int), int>();
        (int, int, int, int) K(int t, Vector3 p) => (t, Mathf.RoundToInt(p.x * 8), Mathf.RoundToInt(p.y * 8), Mathf.RoundToInt(p.z * 8));
        int Busca(int t, Vector3 p)
        {
            var k = K(t, p);
            for (int a = -1; a < 2; a++)
                for (int b = -1; b < 2; b++)
                    for (int c = -1; c < 2; c++)
                        if (donde.TryGetValue((k.Item1, k.Item2 + a, k.Item3 + b, k.Item4 + c), out int i))
                            return i;
            return -1;
        }
        var rampas = new List<int>();
        var caidas = new List<int>();
        for (int i = 0; i < Piezas.Count; i++)
        {
            var p = Piezas[i];
            p.Une = new int[Lados(p.T)];
            Array.Fill(p.Une, -1);
            if (Inclinada(p))
                caidas.Add(i);
            else if (p.T == Tejado)
                rampas.Add(i);
            else
                donde[K(p.T, Centro(p))] = i;
        }
        for (int i = 0; i < Piezas.Count; i++)
        {
            var p = Piezas[i];
            if (Inclinada(p) || !Vecinos.TryGetValue(p.T, out var l))
                continue;
            foreach (var (lado, t, d) in l) if (p.Une[lado] < 0)
            {
                int j = Busca(t, Centro(p) + p.Q * d);
                if (j >= 0 && j != i)
                    p.Une[lado] = j;
            }
        }
        // solo se apoya en una que ya esté sostenida: si dos se sostienen entre sí, el juego se queda dando vueltas al ordenar las etapas
        var firme = new HashSet<int>();
        for (int i = 0; i < Piezas.Count; i++)
        {
            var p = Piezas[i];
            if (p.T == Viga && !Inclinada(p) && (p.Une[0] >= 0 || p.Une[1] >= 0))
                firme.Add(i);
        }
        for (bool mas = true; mas;)
        {
            mas = false;
            var nuevas = new List<int>();
            for (int i = 0; i < Piezas.Count; i++)
            {
                var p = Piezas[i];
                if (p.T != Viga || Inclinada(p) || firme.Contains(i))
                    continue;
                p.Une[0] = Primera(p, firme, 9, 10, 11);
                p.Une[1] = Primera(p, firme, 6, 7, 8);
                if (p.Une[0] >= 0 || p.Une[1] >= 0)
                    nuevas.Add(i);
            }
            foreach (int i in nuevas)
            {
                firme.Add(i);
                mas = true;
            }
        }
        foreach (int i in caidas)
        {
            var p = Piezas[i];
            int a = Busca(Poste, p.P - new Vector3(0, H / 2, 0));
            if (a < 0)
                a = Busca(Poste, p.P - new Vector3(0, H, 0));
            p.Une[0] = a;
            var fin = p.P + p.Q * new Vector3(0, -H / 2, C);
            int b = Busca(Poste, fin - new Vector3(0, H / 2, 0));
            if (b < 0)
                foreach (var o in new[] { new Vector3(C / 2, 0, 0), new Vector3(-C / 2, 0, 0), new Vector3(0, 0, C / 2), new Vector3(0, 0, -C / 2) })
                {
                    b = Busca(Viga, fin + p.Q * o);
                    if (b >= 0)
                        break;
                }
            p.Une[1] = b;
            if (a >= 0)
            {
                var q = Piezas[a];
                var d = Quaternion.Inverse(q.Q) * (p.Q * Vector3.forward);
                int lado = d.z < -.7f ? 0 : d.z > .7f ? 1 : d.x < -.7f ? 2 : 3;
                if (q.Une[lado] < 0)
                    q.Une[lado] = i;
            }
        }
        foreach (int i in rampas)
        {
            var p = Piezas[i];
            foreach (int j in caidas)
            {
                var v = Piezas[j];
                var d = Quaternion.Inverse(v.Q) * (p.P - v.P);
                if (Mathf.Abs(Mathf.Abs(d.x) - C / 2) > .1f || d.z < 0 || d.z > C || Mathf.Abs(d.y) > .6f)
                    continue;
                var e = Quaternion.Inverse(p.Q) * (v.P - p.P);
                p.Une[e.z > 0 ? 0 : 1] = j;
                v.Une[d.x < 0 ? 3 : 4] = i;
            }
        }
    }

    internal void Quita(int i)
    {
        Piezas.RemoveAt(i);
        foreach (var p in Piezas)
            for (int k = 0; k < p.Une.Length; k++)
                if (p.Une[k] == i)
                    p.Une[k] = -1;
                else if (p.Une[k] > i)
                    p.Une[k]--;
    }

    /// <summary>En una construcción ajena puede haber vigas que se sostienen en redondo: se suelta la unión que cierra la vuelta.</summary>
    internal void SinVueltas()
    {
        var va = new byte[Piezas.Count];
        void Baja(int i)
        {
            va[i] = 1;
            var p = Piezas[i];
            for (int k = 0; k < 2 && k < p.Une.Length; k++)
            {
                int j = p.Une[k];
                if (j < 0 || Piezas[j].T is not (Viga or VigaPiedra))
                    continue;
                if (va[j] == 1)
                    p.Une[k] = -1;
                else if (va[j] == 0)
                    Baja(j);
            }
            va[i] = 2;
        }
        for (int i = 0; i < Piezas.Count; i++)
            if (Piezas[i].T is Viga or VigaPiedra && va[i] == 0)
                Baja(i);
    }

    private static int Primera(Pieza p, HashSet<int> firme, params int[] l)
    {
        foreach (int k in l)
            if (p.Une[k] >= 0 && firme.Contains(p.Une[k]))
                return p.Une[k];
        return -1;
    }

    /// <summary>La primera que escribe el juego: él corre y gira todo según ella, y con esta se devuelve a su sitio.</summary>
    internal Pieza Primera()
    {
        Pieza r = null;
        foreach (var p in Piezas) if (r == null || p.T < r.T) r = p;
        return r;
    }

    // ---------- el texto que entiende el juego ----------
    private static int Max(List<Pieza> l)
    {
        int m = 0;
        foreach (var p in l) m = Math.Max(m, p.T);
        return m;
    }

    internal string Json()
    {
        var c = CultureInfo.InvariantCulture;
        var s = new StringBuilder("{\"Version\":\"0.0.16\",\"Structures\":[");
        var num = new int[Piezas.Count];
        var por = new List<int>[Math.Max(54, Max(Piezas) + 1)];
        for (int i = 0; i < Piezas.Count; i++)
        {
            var l = por[Piezas[i].T] ??= new();
            num[i] = l.Count;
            l.Add(i);
        }
        string V(Vector3 v) => string.Format(c, "{{\"x\":{0:0.#####},\"y\":{1:0.#####},\"z\":{2:0.#####}}}", v.x, v.y, v.z);
        string Q(Quaternion q) => string.Format(c, "{{\"x\":{0:0.######},\"y\":{1:0.######},\"z\":{2:0.######},\"w\":{3:0.######}}}", q.x, q.y, q.z, q.w);
        for (int t = 0; t < por.Length; t++)
        {
            if (t > 0) s.Append(',');
            s.Append('[');
            if (por[t] != null) for (int n = 0; n < por[t].Count; n++)
            {
                var p = Piezas[por[t][n]];
                if (n > 0)
                    s.Append(',');
                s.Append("{\"TypeID\":").Append(t).Append(",\"InstanceID\":").Append(n).Append(",\"Position\":").Append(V(p.P)).Append(",\"Rotation\":").Append(Q(p.Q)).Append(",\"LinkedStructures\":[");
                for (int k = 0; k < p.Une.Length; k++)
                {
                    if (k > 0)
                        s.Append(',');
                    int j = p.Une[k];
                    if (j < 0)
                        s.Append("null");
                    else
                        s.Append("{\"TypeID\":").Append(Piezas[j].T).Append(",\"InstanceID\":").Append(num[j]).Append('}');
                }
                s.Append("],\"Elements\":[");
                for (int k = 0; k < p.E.Count; k++)
                {
                    var e = p.E[k];
                    if (k > 0)
                        s.Append(',');
                    s.Append("{\"ProfileID\":").Append(e.Perfil).Append(",\"Position\":").Append(V(e.P)).Append(",\"Rotation\":").Append(Q(e.Q)).Append(",\"LengthScale\":").Append(e.L.ToString("0.####", c)).Append('}');
                }
                s.Append("],\"Storages\":[]}");
            }
            s.Append(']');
        }
        return s.Append("]}").ToString();
    }
}
