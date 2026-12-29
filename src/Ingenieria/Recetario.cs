// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// Qué sabe hacer cada máquina y qué se puede guardar. Otros mods míos pueden sumar recetas por «edwingg.recetas».
using System;
using System.Collections.Generic;
using System.Linq;
using RedLoader;
using Sons.Items.Core;
namespace Ingenieria;

internal static class Recetario
{
    private static Receta R(Tipo m, float seg, (int, int)[] e, params (int, int)[] s) =>
        new() { Maq = m, Seg = seg, Entra = e, Sale = s };
    private static (int, int)[] E(params (int, int)[] e) =>
    e;

    private static bool Hay(int id)
    {
        try { return ItemDatabaseManager.ItemById(id) != null; } catch { return false; }
    }

    internal static List<Receta> Hacer()
    {
        // la electrónica pide metal, que sale de las vetas
        const int Cu = Motor.Cobre, Fe = Motor.Hierro, Au = Motor.Oro, Co = Motor.Carbon, Di = Motor.Diamante;
        var l = new List<Receta>
        {
            R(Tipo.Sierra, 12, E((78, 1)), (395, 4), (392, 2)), R(Tipo.Sierra, 5, E((395, 1)), (392, 3)),
            R(Tipo.Trituradora, 7, E((640, 1)), (476, 4)), R(Tipo.Trituradora, 5, E((393, 1)), (476, 2)), R(Tipo.Trituradora, 5, E((430, 1)), (405, 2)), R(Tipo.Trituradora, 9, E((590, 1)), (416, 1), (418, 1), (527, 1)), R(Tipo.Trituradora, 9, E((486, 1)), (416, 1), (418, 1)), R(Tipo.Trituradora, 7, E((410, 1)), (418, 1), (502, 2)), R(Tipo.Trituradora, 7, E((506, 1)), (405, 3)),
            R(Tipo.Horno, 10, E((502, 5)), (368, 3)), R(Tipo.Horno, 14, E((504, 1)), (390, 50)), R(Tipo.Horno, 12, E((476, 8)), (640, 1)),
            // el orden de las de la ensambladora se guarda en la partida: las nuevas, al final
            R(Tipo.Ensambladora, 8, E((392, 2), (479, 2), (476, 2)), (507, 5)), R(Tipo.Ensambladora, 12, E((392, 2), (419, 1), (380, 1)), (474, 1)), R(Tipo.Ensambladora, 10, E((415, 1), (414, 1)), (388, 1)), R(Tipo.Ensambladora, 10, E((415, 7)), (403, 1)), R(Tipo.Ensambladora, 25, E((Cu, 3), (Fe, 2), (Co, 3)), (527, 1)), R(Tipo.Ensambladora, 25, E((418, 1), (Cu, 1), (476, 6)), (635, 1)), R(Tipo.Ensambladora, 40, E((Cu, 5), (Au, 3), (390, 30)), (416, 1)), R(Tipo.Ensambladora, 20, E((416, 1), (420, 1), (502, 5), (410, 1), (419, 1)), (417, 1)),
            R(Tipo.Ensambladora, 14, E((405, 4), (403, 1), (419, 1)), (494, 1)), R(Tipo.Ensambladora, 12, E((484, 10), (415, 1)), (473, 1)), R(Tipo.Ensambladora, 24, E((553, 1), (527, 1), (416, 1), (418, 1), (419, 5)), (554, 1)), R(Tipo.Ensambladora, 12, E((390, 50)), (618, 5)), R(Tipo.Ensambladora, 25, E((Fe, 3), (392, 2)), (368, 6)), R(Tipo.Ensambladora, 90, E((635, 4), (416, 2), (418, 4), (Au, 4), (Di, 1)), (634, 1)), R(Tipo.Ensambladora, 60, E((Cu, 14), (Fe, 12), (Co, 10), (416, 1)), (661, 1)), R(Tipo.Ensambladora, 10, E((390, 30), (415, 1)), (419, 1)),
            R(Tipo.Ensambladora, 60, E((390, 120), (414, 2), (418, 1), (Co, 6)), (420, 1)), R(Tipo.Ensambladora, 30, E((420, 1), (476, 10), (418, 1)), (381, 2)), R(Tipo.Ensambladora, 25, E((416, 1), (527, 1), (502, 4)), (410, 1)), R(Tipo.Ensambladora, 12, E((390, 15), (415, 1), (418, 1)), (440, 3)),
        };
        l.Add(R(Tipo.Ensambladora, 20, E((Cu, 3)), (418, 2)));
        l.InsertRange(0, new[] { R(Tipo.Horno, 12, E((21902, 1)), (Cu, 1)), R(Tipo.Horno, 16, E((21903, 1)), (Fe, 1)), R(Tipo.Horno, 14, E((21904, 1)), (Au, 1)), R(Tipo.Horno, 30, E((Fe, 2), (Co, 2)), (Motor.Acero, 1)) });
        foreach (var r in l)
            if (r.Sale.Concat(r.Entra).Any(x => !Hay(x.Item1)))
                RLog.Warning($"[Inge] receta de {Obra.Nombre(r.Maq)} con algo que el juego no tiene: {string.Join(",", r.Sale.Concat(r.Entra).Select(x => x.Item1).Where(i => !Hay(i)))}");
        // de otros mods: máquina, segundos, cuántos entran, (objeto, cantidad)..., cuántos salen, (objeto, cantidad)...
        try
        {
            if (AppDomain.CurrentDomain.GetData("edwingg.recetas") is Func<List<int[]>> f)
                foreach (var v in f())
                {
                    int k = 2;
                    (int, int)[] Lee()
                    {
                        var r = new (int, int)[v[k++]];
                        for (int i = 0; i < r.Length; i++)
                            r[i] = (v[k++], v[k++]);
                        return r;
                    }
                    var e = Lee();
                    var s = Lee();
                    if (e.Concat(s).All(x => Hay(x.Item1)))
                        l.Insert(v[0] == (int)Tipo.Ensambladora ? l.Count : 0, R((Tipo)v[0], v[1], e, s));
                }
        }
        catch (Exception ex)
        {
            RLog.Warning("[Inge] recetas de otro mod: " + ex.Message);
        }
        foreach (var r in Nuevas())
            if (r.Entra.Concat(r.Sale).All(x => Hay(x.Item1)))
                l.Add(r);
            else
                RLog.Warning($"[Inge] receta nueva con algo que el juego no tiene: {string.Join(",", r.Entra.Concat(r.Sale).Select(x => x.Item1).Where(i => !Hay(i)))}");     // al final siempre: así no se corren las guardadas
        _receta.Clear();
        foreach (var r in l) foreach (var (i, _) in r.Entra.Concat(r.Sale)) _receta.Add(i);
        Olvidar();
        Motor.Otros.Clear();
        Motor.Otros[Co] = .10f;
        try
        {
            if (AppDomain.CurrentDomain.GetData("edwingg.combustibles") is Func<List<(int, float)>> f)
                foreach (var (id, c) in f()) if (Hay(id) && c > 0 && c <= 1)
                    Motor.Otros[id] = c;
        }
        catch (Exception ex)
        {
            RLog.Warning("[Inge] combustibles de otro mod: " + ex.Message);
        }
        return l;
    }

    /// <summary>Lo que llegó en la 2.2. Reciclar devuelve siempre menos de lo que cuesta armar: lo revisa «economia/ciclos.py».</summary>
    private static List<Receta> Nuevas()
    {
        const int Cu = Motor.Cobre, Fe = Motor.Hierro, Au = Motor.Oro, Co = Motor.Carbon, Di = Motor.Diamante, Ac = Motor.Acero, Mo = 502;
        const Tipo Tr = Tipo.Trituradora, Ho = Tipo.Horno, En = Tipo.Ensambladora;
        return new()
        {
            // reciclar: electrónica
            R(Tr, 9, E((416, 1)), (Cu, 2), (Au, 1)), R(Tr, 5, E((418, 1)), (Cu, 1)), R(Tr, 6, E((635, 1)), (Cu, 1)), R(Tr, 7, E((527, 1)), (Cu, 1), (Co, 1)), R(Tr, 20, E((661, 1)), (Cu, 6), (Fe, 5), (Co, 3)), R(Tr, 16, E((634, 1)), (416, 1), (418, 2), (Au, 1)), R(Tr, 7, E((529, 1)), (418, 1), (Cu, 1), (Mo, 3)), R(Tr, 12, E((554, 1)), (416, 1), (418, 1), (419, 2)), R(Tr, 9, E((553, 1)), (390, 125), (Mo, 8), (Cu, 1)), R(Tr, 10, E((396, 1)), (418, 1), (527, 1), (Fe, 1)), R(Tr, 10, E((353, 1)), (416, 1), (418, 1), (Fe, 1)),
            // reciclar: metal
            R(Tr, 7, E((380, 1)), (Fe, 1), (Mo, 2)), R(Tr, 9, E((359, 1)), (Fe, 2), (Mo, 3)), R(Tr, 9, E((379, 1)), (Fe, 3), (Mo, 4)), R(Tr, 9, E((367, 1)), (Fe, 3), (Mo, 6)), R(Tr, 9, E((663, 1)), (Fe, 2), (392, 1)), R(Tr, 7, E((517, 1)), (Fe, 2), (Mo, 2)), R(Tr, 7, E((469, 1)), (Fe, 2), (Mo, 2)), R(Tr, 7, E((525, 1)), (Fe, 1), (Mo, 2)), R(Tr, 5, E((368, 4)), (Fe, 1)),
            // reciclar: tela, cuero y hueso
            R(Tr, 5, E((403, 1)), (415, 4)), R(Tr, 6, E((523, 1)), (403, 1), (415, 2)), R(Tr, 6, E((472, 1)), (415, 3)), R(Tr, 6, E((592, 1)), (415, 2)), R(Tr, 6, E((494, 1)), (405, 2), (415, 3)), R(Tr, 5, E((473, 1)), (484, 5)), R(Tr, 6, E((519, 1)), (415, 2), (Mo, 4)),
            // lo impreso devuelve la mitad de la resina y además algo que sirve: monedas (se cambian por muchas cosas en la ensambladora), flechas o tela. La máscara no se recicla: se hace una sola
            // derretir plástico y sacar carbón o resina de la madera
            R(Ho, 10, E((618, 5)), (390, 25), (507, 3)), R(Ho, 10, E((426, 1)), (390, 50), (Mo, 6)), R(Ho, 14, E((428, 1)), (390, 500), (Mo, 50), (415, 4)), R(Ho, 10, E((560, 1)), (390, 50), (Mo, 8)), R(Ho, 10, E((657, 1)), (390, 35), (Mo, 4)), R(Ho, 10, E((524, 4)), (390, 10), (Mo, 1)), R(Ho, 16, E((78, 1)), (Co, 1)), R(Ho, 14, E((392, 10), (Co, 1)), (390, 20)),
            // armar: electrónica
            R(En, 30, E((416, 2), (418, 2), (527, 1), (390, 40)), (590, 1)), R(En, 30, E((416, 2), (418, 1), (527, 1), (390, 30)), (486, 1)), R(En, 22, E((416, 1), (527, 1), (390, 20)), (529, 1)), R(En, 24, E((635, 1), (416, 1), (527, 2), (390, 30)), (471, 1)), R(En, 30, E((635, 1), (416, 1), (527, 1), (Ac, 1)), (378, 1)), R(En, 50, E((416, 2), (418, 1), (527, 1), (Di, 1)), (375, 1)), R(En, 90, E((416, 4), (418, 3), (527, 2), (Di, 2), (390, 60)), (354, 1)), R(En, 40, E((Fe, 2), (Di, 1), (390, 30)), (341, 1)), R(En, 35, E((416, 1), (418, 3), (527, 2), (Fe, 2)), (396, 1)), R(En, 60, E((416, 2), (418, 3), (527, 2), (Fe, 3), (390, 40)), (353, 1)), R(En, 20, E((Cu, 2), (418, 1), (390, 10)), (369, 6)), R(En, 30, E((390, 180), (Cu, 2), (418, 1)), (553, 1)),
            // armar: materiales
            R(En, 14, E((484, 40), (392, 1)), (415, 1)), R(En, 20, E((390, 100), (415, 3)), (504, 1)), R(En, 16, E((403, 2), (Fe, 1)), (523, 1)), R(En, 24, E((Fe, 3), (Cu, 1), (390, 10)), (469, 1)),
            // gastar monedas (10 monedas = 1 oro): cada precio sale algo más caro que hacerlo con metal
            R(En, 8, E((Mo, 3)), (415, 1)), R(En, 10, E((Mo, 5)), (418, 1)), R(En, 10, E((Mo, 6)), (419, 1)), R(En, 12, E((Mo, 8)), (635, 1)), R(En, 14, E((Mo, 10)), (527, 1)), R(En, 16, E((Mo, 18)), (403, 1)), R(En, 30, E((Mo, 35)), (416, 1)),
            // armar: munición
            R(En, 25, E((Cu, 2), (Fe, 1), (Co, 2)), (362, 10)), R(En, 25, E((Cu, 1), (Fe, 2), (Co, 2), (390, 5)), (364, 6)), R(En, 25, E((Cu, 1), (Fe, 3), (Co, 2), (390, 5)), (363, 6)), R(En, 30, E((Cu, 3), (Fe, 1), (Co, 3)), (387, 5)), R(En, 20, E((Fe, 2), (479, 4), (390, 10)), (373, 5)), R(En, 40, E((420, 1), (Fe, 3), (Co, 4)), (382, 3)),
        };
    }

    private static readonly HashSet<int> _si = new() { 78, 392, 393, 405, 474, 476, 388, 440, 417, 381, 480, 481, 494, 473, 554, 519, 390 }, _no = new() { 402, 483, 552, 433, 436, 508, 426, 517, 412, 520, 637, 589, 7391, 21704, 21705, 21715, 21716, 469, 529, 657, 707, 471, 413, 432, 444, 428, 626, 572 };
    private static readonly Dictionary<int, bool> _vale = new();
    private static readonly HashSet<int> _receta = new();
    /// <summary>Al almacén va lo que se junta (materiales, comida, munición) y todo lo que alguna máquina recibe o hace, aunque sea un arma o una herramienta.</summary>
    internal static bool SeGuarda(int id) => _receta.Contains(id) || SeJunta(id);

    /// <summary>Materiales, comida, munición. No armas, ropa, papeles ni lo que se daña con el tiempo. Es lo que las cintas sacan solas de los estantes del juego: así no se llevan las armas colgadas.</summary>
    internal static bool SeJunta(int id)
    {
        if (_vale.TryGetValue(id, out bool v))
            return v;
        if (_no.Contains(id))
            return _vale[id] = false;
        if (_si.Contains(id))
            return _vale[id] = true;
        try
        {
            var d = ItemDatabaseManager.ItemById(id);
            int t = d == null ? -1 : (int)d._type;
            v = d != null && (t & (2 | 512 | 1024 | 4096 | 16384)) == 0 && t > 2;
        }
        catch
        {
            v = false;
        }
        return _vale[id] = v;
    }

    private static int[] _todos;

    internal static int[] Todos
    {
        get
        {
            if (_todos == null)
            {
                var l = new List<int>();
                try
                {
                    foreach (var d in ItemDatabaseManager.Items)
                        if (d != null && SeGuarda(d._id))
                            l.Add(d._id);
                }
                catch (Exception ex)
                {
                    RLog.Warning("[Inge] objetos: " + ex.Message);
                }
                _todos = l.Distinct().ToArray();
            }
            return _todos;
        }
    }

    internal static void Olvidar()
    {
        _todos = null;
        _vale.Clear();
    }
}
