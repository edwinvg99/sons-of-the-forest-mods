// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// La guía de Ingeniería: qué hace cada aparato, cuánto cuesta y qué fabrica cada máquina.
using System;
using System.Collections.Generic;
using System.Linq;
using Comun;
using static Comun.Idioma;
namespace Ingenieria;

internal static class Ayuda
{
    private static readonly Tipo[] _energia = { Tipo.Generador, Tipo.Eolico, Tipo.Bateria, Tipo.Transformador, Tipo.Fusibles }, _control = { Tipo.Interruptor, Tipo.Controlador, Tipo.Computadora, Tipo.Reflector, Tipo.Sensor, Tipo.Sirena, Tipo.Camara, Tipo.Puerta, Tipo.Bobina }, _fabrica = { Tipo.Taladro, Tipo.Cinta, Tipo.Almacen, Tipo.Trituradora, Tipo.Sierra, Tipo.Horno, Tipo.Ensambladora };

    internal static void Crear()
    {
        Accesos_();
        Manual.Crear("Ingenieria", () => T("Ingeniería", "Engineering"), () => new[] { T("Primeros pasos", "First steps"), T("Energía", "Power"), T("Control y defensa", "Control and defence"), T("Fábrica", "Factory"), T("Qué fabrica cada máquina", "What machines make"), T("Reglas", "Rules") }, Arma, () => Ventana.Mirando is { } t
        ? Array.IndexOf(_energia, t) >= 0 ? 1 : Array.IndexOf(_control, t) >= 0 ? 2 : 3
        : -1);
        ParaQue.Crear("Ingenieria", Cuenta);
    }

    /// <summary>Lo que dice el letrero de la mochila: en qué máquina entra cada cosa. Lo de recoger a cada paso (palos, piedras, troncos) no lo muestra.</summary>
    private static (int, List<(string, string)>) Cuenta(int id)
    {
        if (!Inge.Activo || id is 392 or 640 or 393 or 476 or 78 or 395)
            return (4, null);
        var l = new List<(string, string)>();
        foreach (var g in Inge.M.Recetas.Where(r => r.Entra.Any(x => x.Id == id)).GroupBy(r => r.Maq).OrderBy(g => Array.IndexOf(_fabrica, g.Key)))
        {
            var a = g.ToList();
            string s = string.Join("\n", a.Take(4).Select(r => ParaQue.Suma(r.Entra) + "  →  " + string.Join(" + ", r.Sale.Select(x => (x.N > 1 ? x.N + " × " : "") + ParaQue.Nombre(x.Id)))));
            if (a.Count > 4)
                s += (Comun.Idioma.Chino
                ? $"\n以及另外 {a.Count - 4} 个"
                : T($"\ny {a.Count - 4} más", $"\nand {a.Count - 4} more"));
            l.Add((T("Máquina: ", "Machine: ") + Obra.Nombre(g.Key).ToLower(), s));
        }
        float c = Motor.Combustible(id);
        if (c > 0)
            l.Add((T("Combustible del generador", "Generator fuel"), (Comun.Idioma.Chino
            ? $"每个可填充燃料箱的 {c * 100:0.#}%。"
            : T($"Cada uno llena el {c * 100:0.#} % del tanque.", $"Each one fills {c * 100:0.#}% of the tank."))));
        return (4, l);
    }

    private static void Accesos_()
    {
        Accesos.Crear("Ingenieria", "usar", () => T("Usar un aparato", "Use a device"), null, Config.Tecla, UnityEngine.KeyCode.E, UnityEngine.KeyCode.E, aqui: true);
    }

    private static void Arma(int i, Hojas p)
    {
        string e = p.E(Config.Tecla.Value);
        void Obras(Tipo[] l)
        {
            foreach (var t in l)
                p.P(Obra.Nombre(t), Textos.Hace(t), 0, null, -1, ManualPlanos.Cuesta(Obra.Id(t)));
        }
        int H(bool b) => b ? 1 : 0;
        var L = Inge.M.L;
        switch (i)
        {
            case 0:
                bool da = L.Any(a => a.Tipo is Tipo.Generador or Tipo.Eolico), usa = L.Any(a => a.Tipo is not (Tipo.Generador or Tipo.Eolico or Tipo.Bateria) && a.Corriente);
                p.P(T("Busca las hojas en el libro", "Find the pages in the book"), T("Todo se construye con el libro de planos, pestañas azules y moradas del final, hojas «Ingeniería».", "Everything is built with the blueprint book, blue and purple tabs at the end, “Engineering” pages."), 0, null, H(L.Count > 0));
                p.P(T("Pon algo que dé corriente", "Build something that gives power"), (Comun.Idioma.Chino
                    ? $"发电机最简单：看向它，按 [{e}] 并加入木材。风力涡轮机不需要任何东西，但取决于风力。"
                    : T($"El generador es lo más fácil: míralo, pulsa [{e}] y échale leña. El molino no pide nada, pero depende del viento.", $"The generator is the easiest: look at it, press [{e}] and add wood. The wind turbine needs nothing, but it depends on the wind.")), 0, null, H(da));
                p.P(T("Pon otro aparato a su lado", "Build another device next to it"), T("A menos de 3 metros se conectan solos con un cable que los une.", "Within 3 metres they connect by themselves with a visible wire."), 0, null, H(usa));
                p.P(T("Más lejos, con cable", "Farther away, with wire"), T("Con el cable en la mano, haz clic en la cajita gris con cobre de un aparato y luego en la del otro.", "With the wire in hand, click the small grey box with copper on one device, then the one on the other."), 418);
                p.P(T("Abre cualquier aparato", "Open any device"), (Comun.Idioma.Chino
                    ? $"看向它并按 [{e}]。它会告诉你是否缺少电力、木材或材料。"
                    : T($"Míralo y pulsa [{e}]. Ahí ves si le falta corriente, leña o material.", $"Look at it and press [{e}]. It tells you if it lacks power, wood or materials.")), 0, e);
                p.P(T("Prender y apagar", "Turning on and off"), (Comun.Idioma.Chino
                    ? $"每台设备都有带绿灯或红灯的开关：看向它并按住 [{e}]。"
                    : T($"Cada aparato tiene su interruptor con una luz verde o roja: míralo y mantén [{e}].", $"Each device has its own switch with a green or red light: look at it and hold [{e}].")), 0, e);
                p.P(Comun.Mover.Titulo, Comun.Mover.Texto);
                p.P(T("Los materiales", "Materials"), T("Casi todo pide cable y circuitos. Salen de campamentos y búnkeres, de triturar aparatos viejos, o del cobre y el oro si tienes el mod de minerales.", "Almost everything needs wire and circuits. Get them from camps and bunkers, by crushing old devices, or from copper and gold if you have the ores mod."), 416);
                break;
            case 1:
                Obras(_energia);
                break;
            case 2:
                Obras(_control);
                break;
            case 3:
                Obras(_fabrica);
                p.P(T("Cómo se arma una línea", "How to set up a line"), T("Taladro → cinta → horno o trituradora → cinta → almacén. La cinta lleva de lo que tenga atrás a lo que tenga adelante.", "Drill → belt → furnace or crusher → belt → storage. The belt moves things from what is behind it to what is in front of it."));
                break;
            case 4:
                foreach (var g in Inge.M.Recetas.GroupBy(r => r.Maq).OrderBy(g => Array.IndexOf(_fabrica, g.Key)))
                    foreach (var r in g)
                        p.P(Obra.Nombre(r.Maq), (Comun.Idioma.Chino ? $"{r.Seg:F0} 秒" : T($"{r.Seg:F0} segundos", $"{r.Seg:F0} seconds")), r.Sale[0].Id, null, -1, r.Entra, r.Sale);
                if (Inge.M.Recetas.Count == 0)
                    p.P(T("Este mod está apagado en esta partida", "This mod is off in this save"));
                break;
            default:
                p.P(T("Qué es una regla", "What a rule is"), T("El controlador revisa algo y manda: SI pasa esto, ENTONCES prende o apaga aquello. Vale para toda la red conectada.", "The controller checks something and acts: IF this happens, THEN switch that on or off. It works across the whole connected network."));
                p.P(T("Luces de noche", "Lights at night"), T("SI es de noche → prender reflectores.", "IF it is night → switch floodlights on."));
                p.P(T("Alarma", "Alarm"), T("SI hay un enemigo cerca → sonar sirenas. Necesita un sensor en la misma red.", "IF an enemy is near → sound the sirens. It needs a sensor on the same network."));
                p.P(T("Ahorrar", "Saving power"), T("SI batería < 20 % → apagar reflectores.", "IF battery < 20% → switch floodlights off."));
                p.P(T("Si dos reglas se contradicen", "If two rules disagree"), T("Gana la de más abajo en la lista.", "The lower one on the list wins."));
                break;
        }
    }
}
