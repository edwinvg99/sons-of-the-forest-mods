// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// Reparto de casillas. No toca el juego: solo cuentas, para poder probarlo aparte.
using System;
using System.Collections.Generic;
using System.Linq;
namespace ExtraMat;

internal class Casilla
{
    internal int Id, Columnas, Filas, C, F;
    internal string Mod;
    internal bool Puesto;
    internal float X, Z;
}
internal static class Reparto
{
    // Un panel mide 1,08 x 0,41 m y se reparte en 8 x 3 casillas. Los paneles siguen uno tras otro hacia el jugador.
    internal const int Columnas = 8, FilasPanel = 3, Paneles = 6, Filas = FilasPanel * Paneles;
    internal const float Celda = .127f, Paso = .415f, Holgura = .02f;
    // Hueco libre con la mochila llena: a la derecha llega hasta el cuerpo del jugador y a la izquierda hasta el ala delta.
    internal const float X = -1.14f, Arriba = .285f;

    internal static int Celdas(float m, int tope) => Math.Clamp((int)MathF.Ceiling((m - Holgura) / Celda), 1, tope);
    internal static (float x, float z) Centro(int c, int f, int columnas, int filas) =>
        (X + (c + columnas / 2f - Columnas / 2f) * Celda, (Fila(f) + Fila(f + filas - 1)) / 2f);

    private static float Fila(int f)
    {
        int p = f / FilasPanel;
        return Arriba - Paso * p - Paso / 2 - (f % FilasPanel - (FilasPanel - 1) / 2f) * Celda;
    }

    /// <summary>Pone cada pedido en la primera casilla libre. El orden no depende de qué mod cargó primero, así todos ven lo mismo. Devuelve los paneles usados.</summary>
    internal static int Hacer(IEnumerable<Casilla> pedidos)
    {
        var ocupada = new bool[Filas, Columnas];
        int ultima = -1;
        foreach (var p in pedidos.OrderByDescending(p => p.Columnas * p.Filas).ThenBy(p => p.Mod, StringComparer.Ordinal).ThenBy(p => p.Id))
        {
            p.Puesto = false;
            for (int f = 0; f + p.Filas <= Filas && !p.Puesto; f++)
            {
                if (p.Filas <= FilasPanel && f % FilasPanel + p.Filas > FilasPanel)
                    continue;    // que no quede sobre la unión de dos paneles
                for (int c = 0; c + p.Columnas <= Columnas && !p.Puesto; c++)
                {
                    bool libre = true;
                    for (int i = 0; i < p.Filas && libre; i++)
                        for (int j = 0; j < p.Columnas && libre; j++)
                            libre = !ocupada[f + i, c + j];
                    if (!libre)
                        continue;
                    for (int i = 0; i < p.Filas; i++)
                        for (int j = 0; j < p.Columnas; j++)
                            ocupada[f + i, c + j] = true;
                    p.Puesto = true;
                    p.C = c;
                    p.F = f;
                    (p.X, p.Z) = Centro(c, f, p.Columnas, p.Filas);
                    ultima = Math.Max(ultima, f + p.Filas - 1);
                }
            }
        }
        return ultima < 0 ? 0 : ultima / FilasPanel + 1;
    }
}
