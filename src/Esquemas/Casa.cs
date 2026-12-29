// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// Lo que se escoge en la ventana, y cómo se convierte en piezas. Todo cabe en un número: así cada PC arma lo mismo sin mandarse nada.
using System;
using UnityEngine;
namespace Esquemas;

internal enum Clase { Piso, Pared, Techo, Casa, Torre, Porche, Rampa }
internal struct Plan
{
    // ancho, largo, pisos; techo 0 sin, 1 plano, 2 dos aguas, 3 plano con baranda; ventanas 0 ninguna, 1 una sí y una no, 2 todas; puerta 0 no, 1 puerta, 2 paso libre; sobre 0 el suelo, 1 vigas que ya están, 2 un piso que ya está; sube 1 con escalera por dentro
    internal Clase K;
    internal int An, La, Pi, Techo, Vent, Puerta, Sobre, Sube;
    internal const int Todos = 8 * 8 * 8 * 4 * 4 * 9 * 3 * 2;
    internal readonly int Id =>
        1 + (int)K + 8 * (An - 1 + 8 * (La - 1 + 8 * (Pi - 1 + 4 * (Techo + 4 * (Vent + 3 * Puerta + 9 * Sobre + 27 * Sube)))));

    internal static Plan De(int id)
    {
        int n = id - 1;
        var p = new Plan { K = (Clase)(n % 8) };
        n /= 8;
        p.An = n % 8 + 1;
        n /= 8;
        p.La = n % 8 + 1;
        n /= 8;
        p.Pi = n % 4 + 1;
        n /= 4;
        p.Techo = n % 4;
        n /= 4;
        p.Vent = n % 3;
        n /= 3;
        p.Puerta = n % 3;
        n /= 3;
        p.Sobre = n % 3;
        p.Sube = n / 3;
        return p;
    }

    /// <summary>Deja en cero lo que esa clase no usa: así dos planos iguales tienen el mismo número.</summary>
    internal readonly Plan Limpio()
    {
        var p = this;
        p.An = Math.Clamp(p.An, 1, 8);
        p.La = Math.Clamp(p.La, 1, 8);
        p.Pi = Math.Clamp(p.Pi, 1, 4);
        if (K == Clase.Pared)
            p.La = 1;
        if (K is Clase.Piso or Clase.Techo or Clase.Rampa)
            p.Pi = 1;
        if (K is Clase.Piso or Clase.Pared or Clase.Rampa)
            p.Techo = 0;
        if (K == Clase.Techo && p.Techo == 0)
            p.Techo = 1;
        if (K is Clase.Torre && p.Techo is 0)
            p.Techo = 3;
        if (K == Clase.Porche && p.Techo == 0)
            p.Techo = 1;
        if (p.Techo == 2 && p.An % 2 != 0 && p.La % 2 != 0)
            p.Techo = 1;
        if (K is not (Clase.Pared or Clase.Casa))
            p.Vent = p.Puerta = 0;
        if (!p.CabeEscalera)
            p.Sube = 0;
        return p;
    }

    internal readonly Plan Con(int sobre)
    {
        var p = this;
        p.Sobre = sobre;
        return p;
    }

    /// <summary>Una escalera ocupa dos cuadros a lo largo y necesita uno más para llegar.</summary>
    internal readonly bool CabeEscalera =>
        (K is Clase.Casa or Clase.Porche or Clase.Torre)
        && (La >= 3 && An >= 2 || An >= 3 && La >= 2)
        && (Pi > 1 || Techo is 1 or 3);

    /// <summary>Cuántos cuadros mide de fondo de verdad.</summary>
    internal readonly int Fondo => K == Clase.Pared ? 0 : La;
    /// <summary>El plano se cuelga cerca de su frente, para que al ponerlo no quede encima de quien lo pone.</summary>
    internal readonly float Atras => Math.Max(0, Fondo / 2f - 1) * Molde.C;
}
internal static class Casa
{
    private const float C = Molde.C, H = Molde.H;

    internal static Molde Armar(Plan p)
    {
        var m = new Molde();
        switch (p.K)
        {
            case Clase.Pared:
                Paredes(m, p);
                break;
            case Clase.Techo:
                m.Ya = true;
                Patas(m, p);
                m.Ya = p.Sobre > 0;
                Orilla(m, p, 0);
                m.Ya = false;
                if (p.Techo == 2)
                {
                    if (p.Sobre == 0)
                        Cruces(m, p, 0);
                    Tejado(m, p, 0, true);
                }
                else
                {
                    Cruces(m, p, 0);
                    Entablar(m, p, 0);
                    if (p.Techo == 3)
                        Cerco(m, p, 0, -1);
                }
                break;
            case Clase.Rampa:
                Rampas(m, p);
                break;
            default:
                Entera(m, p);
                break;
        }
        if (p.Atras > 0)
        {
            var a = new Vector3(0, 0, -p.Atras);
            foreach (var x in m.Piezas)
            {
                x.P += a;
                for (int i = 0; i < x.E.Count; i++)
                {
                    var e = x.E[i];
                    e.P += a;
                    x.E[i] = e;
                }
            }
        }
        m.Unir();
        return m;
    }

    private static Vector3 N(Plan p, int i, int j, float y) => new((i - p.An / 2f) * C, y, (j - p.Fondo / 2f) * C);

    private static void Patas(Molde m, Plan p, int hasta = 99)
    {
        for (int i = 0; i <= p.An; i++)
            for (int j = 0; j <= p.La && j <= hasta; j++)
                m.Pata(N(p, i, j, 0));
    }

    /// <summary>Las vigas del borde de un nivel; las de «frente» son las del lado que mira a quien lo pone.</summary>
    private static void Orilla(Molde m, Plan p, float y, bool frente = true)
    {
        for (int i = 0; i < p.An; i++)
        {
            m.Tronco(N(p, i, 0, y), 90);
            if (frente)
                m.Tronco(N(p, i, p.La, y), 90);
        }
        for (int j = 0; j < p.La; j++)
        {
            m.Tronco(N(p, 0, j, y), 0);
            m.Tronco(N(p, p.An, j, y), 0);
        }
    }

    /// <summary>Las vigas de adentro, que cargan las tablas.</summary>
    private static void Cruces(Molde m, Plan p, float y, int hueco = -1)
    {
        for (int j = 1; j < p.La; j++)
            for (int i = 0; i < p.An; i++)
                if (hueco < 0 || !(Hueco(p, hueco, i, j) && Hueco(p, hueco, i, j - 1)))
                    m.Tronco(N(p, i, j, y), 90);
    }

    private static void Entablar(Molde m, Plan p, float y, int hueco = -1)
    {
        for (int i = 0; i < p.An; i++)
            for (int j = 0; j < p.La; j++)
                if (hueco < 0 || !Hueco(p, hueco, i, j))
                    m.Tablas(N(p, i, j, y) + new Vector3(C / 2, 0, C / 2));
    }

    // la escalera va pegada a un costado y cada piso cambia de lado; «u» es a lo ancho de ella y «v» a lo largo, de lo alto a lo bajo
    private static void Lugar(Plan p, int k, out bool z, out int u, out int v)
    {
        z = p.La >= 3 && p.An >= 2;
        int ancho = z ? p.An : p.La, largo = z ? p.La : p.An;
        u = k % 2 == 0 ? 0 : ancho - 1;
        v = largo > 3 ? 1 : 0;
    }

    private static bool Hueco(Plan p, int k, int i, int j)
    {
        Lugar(p, k, out bool z, out int u, out int v);
        int a = z ? i : j, b = z ? j : i;
        return a == u && (b == v || b == v + 1);
    }

    private static void Escalera(Molde m, Plan p, float y, int k)
    {
        Lugar(p, k, out bool z, out int u, out int v);
        float g = z ? 0 : 90;
        Vector3 E(int a, int b, float alto) => z ? N(p, a, b, y + alto) : N(p, b, a, y + alto);
        var medio = z ? new Vector3(C / 2, 0, 0) : new Vector3(0, 0, C / 2);
        for (int s = 0; s < 2; s++)
        {
            float a = (2 - s) * H / 2;
            for (int d = 0; d < 2; d++)
            {
                Postes(m, E(u + d, v + s, 0), a);
                m.Caida(E(u + d, v + s, a), g);
            }
            if (s == 1)
                m.Tronco(E(u, v + s, a), g + 90 == 180 ? 0 : 90);
            m.Faldon(E(u, v + s, a) + medio, g, s == 1 ? 7 : 6);
        }
    }

    private static void Entera(Molde m, Plan p)
    {
        // un piso que se agrega a otro usa el borde que ya está; lo que va encima de algo usa sus vigas o su piso
        if (p.K == Clase.Piso && p.Sobre == 1)
        {
            Patas(m, p, p.La - 1);
            Orilla(m, p, 0, false);
            m.Ya = true;
            for (int i = 0; i <= p.An; i++)
                m.Pata(N(p, i, p.La, 0));
            for (int i = 0; i < p.An; i++)
                m.Tronco(N(p, i, p.La, 0), 90);
        }
        else
        {
            m.Ya = p.Sobre > 0;
            Patas(m, p);
            Orilla(m, p, 0);
        }
        m.Ya = p.Sobre == 2;
        Cruces(m, p, 0);
        Entablar(m, p, 0);
        m.Ya = false;
        if (p.K == Clase.Piso)
            return;
        bool casa = p.K == Clase.Casa;
        for (int k = 0; k < p.Pi; k++)
        {
            float y = k * H;
            bool fin = k == p.Pi - 1, plano = fin ? p.Techo is 1 or 3 : p.K != Clase.Torre || p.Sube == 1;
            int hueco = p.Sube == 1 && plano ? k : -1;
            if (hueco >= 0)
                Escalera(m, p, y, k);
            if (casa)
                Cerco(m, p, y, k);
            for (int i = 0; i <= p.An; i++)
                for (int j = 0; j <= p.La; j++)
                {
                    bool orilla = i == 0 || j == 0 || i == p.An || j == p.La;
                    if (casa
                    ? !orilla && (i % 2 == 0 || p.An < 3) && (j % 2 == 0 || p.La < 3)
                    : (i % 2 == 0 || i == p.An) && (j % 2 == 0 || j == p.La))
                        m.Columna(N(p, i, j, y));
                }
            Orilla(m, p, y + H);
            if (plano || fin) Cruces(m, p, y + H, hueco);
            if (plano) Entablar(m, p, y + H, hueco);
        }
        if (p.Techo == 2) Tejado(m, p, p.Pi * H, casa);
        if (p.Techo == 3) Cerco(m, p, p.Pi * H, -1);
    }

    /// <summary>Las cuatro paredes de un piso. k = -1: solo baranda.</summary>
    private static void Cerco(Molde m, Plan p, float y, int k)
    {
        for (int i = 0; i < p.An; i++)
        {
            m.Muro(N(p, i, p.La, y) + new Vector3(C / 2, 0, 0), 90, Que(p, i, p.An, k, true));
            m.Muro(N(p, i, 0, y) + new Vector3(C / 2, 0, 0), 270, Que(p, i, p.An, k, false));
        }
        for (int j = 0; j < p.La; j++)
        {
            m.Muro(N(p, p.An, j, y) + new Vector3(0, 0, C / 2), 180, Que(p, j, p.La, k, false));
            m.Muro(N(p, 0, j, y) + new Vector3(0, 0, C / 2), 0, Que(p, j, p.La, k, false));
        }
    }

    private static int Que(Plan p, int i, int n, int k, bool frente) =>
        k < 0 ? 4
        : frente && k == 0 && i == n / 2 && p.Puerta > 0 ? 1 + p.Puerta
        : p.Vent == 2 || p.Vent == 1 && i % 2 == (n > 2 ? 1 : 0) ? 1
        : 0;

    private static void Paredes(Molde m, Plan p)
    {
        Vector3 X(float i, float y) => new((i - p.An / 2f) * C, y, 0);
        m.Ya = p.Sobre > 0;
        for (int i = 0; i <= p.An; i++)
            m.Pata(X(i, 0));
        for (int i = 0; i < p.An; i++)
            m.Tronco(X(i, 0), 90);
        m.Ya = false;
        for (int k = 0; k < p.Pi; k++)
            for (int i = 0; i < p.An; i++)
            {
                m.Muro(X(i + .5f, k * H), 90, Que(p, i, p.An, k, true));
                m.Tronco(X(i, (k + 1) * H), 90);
            }
    }

    /// <summary>Dos aguas: la cumbrera va por el lado largo si el otro es par.</summary>
    internal static bool Girado(Plan p) => p.La % 2 != 0 || p.An % 2 == 0 && p.An < p.La;

    private static void Postes(Molde m, Vector3 p, float alto)
    {
        float b = 0;
        for (; alto - b > H / 2 + .1f; b += H)
            m.Columna(p + new Vector3(0, b, 0));
        if (alto - b > .1f)
            m.Columna(p + new Vector3(0, b, 0), H / 2);
    }

    private static void Tejado(Molde m, Plan p, float y, bool cierra)
    {
        bool g = Girado(p);
        int largo = g ? p.La : p.An, mitad = (g ? p.An : p.La) / 2;
        float giro = g ? 90 : 0;
        var q = Molde.Giro(giro);
        Vector3 L(float x, float alto, float z) => q * new Vector3(x, 0, z) + new Vector3(0, y + alto, 0);
        float A(int s) => (mitad - s) * H / 2;
        for (int i = 0; i <= largo; i++)
        {
            float x = (i - largo / 2f) * C;
            for (int s = 0; s < mitad; s++)
            {
                Postes(m, L(x, 0, s * C), A(s));
                if (s > 0)
                    Postes(m, L(x, 0, -s * C), A(s));
                m.Caida(L(x, A(s), s * C), giro);
                m.Caida(L(x, A(s), -s * C), giro + 180);
            }
            if (cierra && i % largo == 0)
                for (int s = 0; s < mitad; s++)
                {
                    m.Hastial(L(x, 0, (s + .5f) * C), giro, A(s));
                    m.Hastial(L(x, 0, -(s + .5f) * C), giro + 180, A(s));
                }
        }
        for (int i = 0; i < largo; i++)
        {
            float x = (i - largo / 2f) * C;
            m.Tronco(L(x, A(0), 0), giro + 90);
            for (int s = 0; s < mitad; s++)
            {
                int n = s == mitad - 1 ? 7 : 6;
                m.Faldon(L(x + C / 2, A(s), s * C), giro, n);
                m.Faldon(L(x + C / 2, A(s), -s * C), giro + 180, n);
            }
        }
    }

    /// <summary>Sube medio piso por cuadro. Lo alto queda atrás y lo bajo, hacia quien la pone. Pegada a un piso, lo alto es el borde de ese piso.</summary>
    private static void Rampas(Molde m, Plan p)
    {
        int f = p.Fondo;
        for (int j = 0; j <= f; j++)
        {
            float a = (f - j) * H / 2;
            m.Ya = j == 0 && p.Sobre > 0;
            for (int i = 0; i <= p.An; i++)
            {
                m.Pata(N(p, i, j, 0));
                if (j < f)
                    Postes(m, N(p, i, j, 0), a);
            }
            for (int i = 0; i < p.An; i++)
            {
                if (j == 0 || j == f)
                    m.Tronco(N(p, i, j, 0), 90);
                if (j < f)
                    m.Tronco(N(p, i, j, a), 90);
            }
            m.Ya = false;
            if (j < f)
            {
                for (int i = 0; i <= p.An; i++)
                {
                    m.Tronco(N(p, i, j, 0), 0);
                    m.Caida(N(p, i, j, a), 0);
                }
                for (int i = 0; i < p.An; i++)
                    m.Faldon(N(p, i, j, a) + new Vector3(C / 2, 0, 0), 0, j == f - 1 ? 7 : 6);
            }
        }
    }
}
