// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// La guía de Minerales: para qué sirve cada uno. Los usos se arman con los mismos datos del yunque, así nunca quedan viejos.
using System;
using System.Collections.Generic;
using System.Linq;
using Comun;
using TheForest.Utils;
using static Comun.Idioma;
namespace Minerales;

internal static class Ayuda
{
    private static readonly Metal[] _metales = { Metal.Cobre, Metal.Hierro, Metal.Oro, Metal.Diamante, Metal.Solafita };
    /// <summary>Sus hojas van dentro de la guía de Ingeniería.</summary>
    internal static string[] Hojas =>
        new[] { T("Minerales", "Ores"), T("Fundidora y yunque", "Smelter and anvil"), T("Recubrir armas", "Coating weapons"), T("Yunque: fabricar", "Anvil: making things"), T("Minerales con amigos", "Ores with friends") };

    /// <summary>Lo que dice el letrero de la mochila.</summary>
    internal static (int, List<(string, string)>) Cuenta(int id)
    {
        if (!Minas.Activo)
            return (0, null);
        var l = new List<(string, string)>();
        int k = Array.IndexOf(Motor.Crudos, id);
        string donde = T("Se construye con el libro de planos (B), pestaña azul o morada del final.", "Built with the blueprint book (B), blue or purple tab at the end.");
        if (k >= 0)
        {
            l.Add((T("Qué hacer con él", "What to do with it"), T($"Fúndelo: 1 mineral da 1 {ParaQue.Nombre(Motor.Lingotes[k]).ToLower()}, en {Motor.Dura(k):F0} segundos.", $"Smelt it: 1 ore gives 1 {ParaQue.Nombre(Motor.Lingotes[k]).ToLower()} in {Motor.Dura(k):F0} seconds.", $"熔炼：1 个矿石产出 1 个{ParaQue.Nombre(Motor.Lingotes[k])}，需 {Motor.Dura(k):F0} 秒。")));
            l.Add((T("Máquina: fundidora", "Machine: smelter"), T("Échale también leña o carbón. ", "Add wood or coal too. ") + (Puesta.Todas.Any(o => o != null && o.Funde) ? "" : donde)));
            l.Add((T("El lingote sirve para", "The ingot is for"), Usos(Motor.Lingotes[k])));
            return (0, l);
        }
        if (Cosas.De(id) == null && id != Motor.Solafita) return (0, null);
        if (id == Motor.Carbon)
            l.Add((T("Combustible", "Fuel"), T($"Échalo a la fundidora: arde {Motor.Quema(id):F0} segundos, y un palo {Motor.Quema(392):F0}.", $"Put it in the smelter: it burns {Motor.Quema(id):F0} seconds, a stick {Motor.Quema(392):F0}.", $"放入熔炉：可燃烧 {Motor.Quema(id):F0} 秒，木棍为 {Motor.Quema(392):F0} 秒。")));
        foreach (var m in _metales)
        {
            var c = Motor.Cuesta(m);
            if (c.Any(x => x.Id == id))
                l.Add((T($"Yunque: recubrir un arma con {Forja.Nombre(m).ToLower()}", $"Anvil: coat a weapon with {Forja.Nombre(m).ToLower()}", $"铁砧：给武器镀{Forja.Nombre(m)}"), ParaQue.Suma(c) + T($"  →  +{(Motor.De(m).Dano - 1) * 100:F0} % de daño", $"  →  +{(Motor.De(m).Dano - 1) * 100:F0}% damage", $"  →  伤害 +{(Motor.De(m).Dano - 1) * 100:F0}%")));
        }
        var f = Ventana.Fabricas.Where(x => x.De.Any(d => d.Id == id)).ToList();
        if (f.Count > 0)
            l.Add((T("Yunque: fabricar", "Anvil: make"), string.Join("\n", f.Select(x => ParaQue.Suma(x.De) + "  →  " + (x.N > 1 ? x.N + " × " : "") + ParaQue.Nombre(x.Da)))));
        if (!Puesta.Todas.Any(o => o != null && !o.Funde))
            l.Add((T("Te falta el yunque", "You need the anvil"), donde));
        return (0, l);
    }

    /// <summary>Lo que se lee al mirar una veta.</summary>
    internal static string Corto(Mineral m) => m switch
    {
        Mineral.Carbon => T("Combustible, acero, pilas y C4", "Fuel, steel, batteries and C4"),
        Mineral.Cobre => T("Cable, circuitos, pilas y bombillos", "Wire, circuits, batteries and bulbs"),
        Mineral.Hierro => T("Armas, picos, acero y baterías", "Weapons, pickaxes, steel and batteries"),
        Mineral.Oro => T("Placas, paneles, monedas y armas rápidas", "Circuits, panels, coins and fast weapons"),
        _ => T("Armas, paneles y punta del taladro", "Weapons, panels and the drill tip")
    };

    private static string Lista(IEnumerable<string> l)
    {
        var a = l.Where(x => x != "?").Distinct().ToList();
        return a.Count switch { 0 => "", 1 => a[0], _ => string.Join(", ", a.Take(a.Count - 1)) + T(" y ", " and ") + a[^1] };
    }

    private static string Usos(int id)
    {
        var s = new List<string>();
        var re = _metales.Where(m => Motor.Cuesta(m).Any(c => c.Id == id)).Select(m => Forja.Nombre(m).ToLower()).ToList();
        if (re.Count > 0)
            s.Add(T("Recubrir armas con ", "Coating weapons with ") + Lista(re) + ".");
        var fa = Ventana.Fabricas.Where(f => f.De.Any(d => d.Id == id)).Select(f => Modelos.Nombre(f.Da)).ToList();
        if (fa.Count > 0)
            s.Add(T("En el yunque: ", "At the anvil: ") + Lista(fa) + ".");
        var en = Ingenieria.Inge.M.Recetas.Where(r => r.Maq == Ingenieria.Tipo.Ensambladora && r.Entra.Any(d => d.Id == id)).Select(r => Modelos.Nombre(r.Sale[0].Id)).ToList();
        if (en.Count > 0)
            s.Add(T("En la ensambladora: ", "At the assembler: ") + Lista(en) + ".");
        return string.Join(" ", s);
    }

    private static string Mejora(Metal m)
    {
        var d = Motor.De(m);
        return T($"Daño +{(d.Dano - 1) * 100:F0} %, rapidez +{(d.Vel - 1) * 100:F0} %. Hachas: tala +{(d.Tala - 1) * 100:F0} %. Pico: picar +{(d.Pico - 1) * 100:F0} %.", $"Damage +{(d.Dano - 1) * 100:F0}%, speed +{(d.Vel - 1) * 100:F0}%. Axes: felling +{(d.Tala - 1) * 100:F0}%. Pickaxe: mining +{(d.Pico - 1) * 100:F0}%.", $"伤害 +{(d.Dano - 1) * 100:F0}%，速度 +{(d.Vel - 1) * 100:F0}%。斧头和镐：伐木 +{(d.Tala - 1) * 100:F0}%，采矿 +{(d.Pico - 1) * 100:F0}%。");
    }

    internal static void Arma(int i, Hojas p)
    {
        string e = p.E(Config.Tecla.Value);
        switch (i)
        {
            case 0:
                p.P(T("Carbón", "Coal"), T("Se usa tal como sale. Es el mejor combustible de la fundidora después del tronco. ", "Used as it is. The best smelter fuel after logs. ") + Usos(Motor.Carbon) + T($" Se pica con {Ventana.Pide_(Mineral.Carbon)}.", $" Mined with {Ventana.Pide_(Mineral.Carbon)}.", $"开采工具：{Ventana.Pide_(Mineral.Carbon)}。"), Motor.Carbon);
                void M(string n, Mineral m, int crudo, int lingote) => p.P(n, T("Primero va a la fundidora. ", "Take it to the smelter first. ") + Usos(lingote) + T($" Se pica con {Ventana.Pide_(m)}.", $" Mined with {Ventana.Pide_(m)}.", $"开采工具：{Ventana.Pide_(m)}。"), crudo, null, -1, new[] { (crudo, 1) }, new[] { (lingote, 1) });
                M(T("Cobre", "Copper"), Mineral.Cobre, Motor.CobreCrudo, Motor.Cobre);
                M(T("Hierro", "Iron"), Mineral.Hierro, Motor.HierroCrudo, Motor.Hierro);
                M(T("Oro", "Gold"), Mineral.Oro, Motor.OroCrudo, Motor.Oro);
                p.P(T("Diamante", "Diamond"), T("No se funde: se usa tal como sale. ", "No smelting needed: used as it is. ") + Usos(Motor.Diamante) + T($" Se pica con {Ventana.Pide_(Mineral.Diamante)}.", $" Mined with {Ventana.Pide_(Mineral.Diamante)}.", $"开采工具：{Ventana.Pide_(Mineral.Diamante)}。"), Motor.Diamante);
                p.P(T("Solafita", "Solafite"), T("Es la del propio juego, de las cuevas. No se funde. ", "The game's own ore, from the caves. No smelting needed. ") + Usos(Motor.Solafita), Motor.Solafita);
                break;
            case 1:
                {
                    int Hay(int id) => Cosas.Tengo(id);
                    int H(bool b) => b ? 1 : 0;
                    bool funde = Puesta.Todas.Any(o => o != null && o.Funde), yunque = Puesta.Todas.Any(o => o != null && !o.Funde), cubre = Forja.Todas.Any(x => Forja.Lleva(x) != Metal.Nada), lingote = cubre || Hay(Motor.Cobre) + Hay(Motor.Hierro) + Hay(Motor.Oro) > 0, crudo = lingote || Hay(Motor.CobreCrudo) + Hay(Motor.HierroCrudo) + Hay(Motor.OroCrudo) > 0;
                    p.P(T("Busca una veta de cobre", "Find a copper vein"), T("Las vetas salen en las laderas de toda la isla. Las mejores están arriba y cerca de las cuevas. Golpéala con un pico: solo él saca mineral. Si no tienes, se arma en la manta con 4 piedras pequeñas, 2 palos y una cuerda.", "Veins show up on slopes all over the island. The best ones are high up and near caves. Hit it with a pickaxe: nothing else gets ore. If you have none, craft one on the mat with 4 small rocks, 2 sticks and a rope."), 0, null, H(crudo));
                    p.P(T("Construye la fundidora", "Build the smelter"), T("Está en el libro de planos, hoja «Minerales y metales».", "It is in the blueprint book, on the “Ores and Metals” page."), 0, null, H(funde), ManualPlanos.Cuesta(Obra.Fundidora));
                    p.P(T("Funde el mineral", "Smelt the ore"), T($"Mira la fundidora y pulsa [{e}]. Échale leña o carbón y el mineral, y vuelve por los lingotes.", $"Look at the smelter and press [{e}]. Add wood or coal and the ore, then come back for the ingots.", $"看向熔炉并按 [{e}]。加入木材或煤和矿石，稍后回来取锭。"), 0, null, H(lingote));
                    p.P(T("Construye el yunque", "Build the anvil"), T("Está en la misma hoja del libro.", "It is on the same page of the book."), 0, null, H(yunque), ManualPlanos.Cuesta(Obra.Yunque));
                    p.P(T("Recubre una herramienta", "Coat a tool"), T("A cada una le mejora aquello para lo que sirve: el hacha tala más rápido y bloquea mejor, el pico saca más, y las pesadas se sienten livianas. El pico con hierro ya saca oro y diamante.", "Each one gets better at its job: axes fell faster and block better, the pickaxe mines more, and heavy ones feel light. An iron pickaxe mines gold and diamond."), 0, null, H(cubre), Motor.Cuesta(Metal.Cobre));
                    break;
                }
            case 2:
                foreach (var m in _metales)
                    p.P(Forja.Nombre(m), Mejora(m), Motor.Cuesta(m)[0].Id, null, -1, Motor.Cuesta(m));
                p.P(T("Un solo metal por arma", "One metal per weapon"), T("Cambiarlo no devuelve el anterior. Sirve para armas de mano, hachas y picos.", "Replacing it does not return the old one. Works on melee weapons, axes and pickaxes."));
                break;
            case 3:
                foreach (var f in Ventana.Fabricas)
                    p.P(Modelos.Nombre(f.Da) + (f.N > 1 ? $" ×{f.N}" : ""), "", f.Da, null, -1, f.De);
                break;
            default:
                p.P(T("Cada jugador saca los suyos", "Everyone mines their own"), Config.Dias.Value > 0
                    ? T($"Todos ven las mismas vetas, pero lo que saca uno no se le gasta a los demás. La tuya vuelve a los {Config.Dias.Value} días. Eso lo decide quien aloja.", $"Everyone sees the same veins, but what one player mines is not used up for the others. Yours returns after {Config.Dias.Value} days. The host decides that.", $"所有人看到相同的矿脉，但一人开采不会消耗别人的份额。你的份额 {Config.Dias.Value} 天后恢复。由主机决定。")
                    : T("Todos ven las mismas vetas, pero lo que saca uno no se le gasta a los demás. La tuya no vuelve. Eso lo decide quien aloja.", "Everyone sees the same veins, but what one player mines is not used up for the others. Yours does not return. The host decides that."));
                p.P(T("La fundidora es de todos", "The smelter is shared"), T("Cualquiera puede echarle mineral, leña o recoger los lingotes.", "Anyone can add ore or fuel, or collect the ingots."));
                p.P(Comun.Mover.Titulo, Comun.Mover.Texto);
                p.P(T("Las armas son de cada uno", "Weapons are yours"), T("Los demás ven tu arma con su metal si también tienen el mod.", "Others see the metal on your weapon if they have the mod too."));
                p.P(T("La misma versión", "Same version"), T("Todos necesitan el mod en la misma versión. Si a alguien le falta, sale un aviso.", "Everyone needs the same version of the mod. You are told if someone is missing it."));
                break;
        }
    }
}
