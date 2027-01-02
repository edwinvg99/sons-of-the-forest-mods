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
    private static bool Metal => !Minerales.Minas.Doble;
    private static readonly Tipo[] _energia = { Tipo.Generador, Tipo.Eolico, Tipo.Bateria, Tipo.Transformador, Tipo.Fusibles, Tipo.PosteBajo, Tipo.PosteBajoDoble, Tipo.Poste, Tipo.PosteDoble }, _control = { Tipo.Palanca, Tipo.Boton, Tipo.Interruptor, Tipo.Controlador, Tipo.Computadora, Tipo.Farol, Tipo.FarolBajo, Tipo.Reflector, Tipo.Sensor, Tipo.Sirena, Tipo.Camara, Tipo.CamaraPared, Tipo.CamaraMini, Tipo.Puerta, Tipo.Bobina }, _fabrica = { Tipo.Taladro, Tipo.Cinta, Tipo.CurvaD, Tipo.CurvaI, Tipo.Clasificador, Tipo.Compuerta, Tipo.Almacen, Tipo.Estante, Tipo.Repisa, Tipo.Bodega, Tipo.Trituradora, Tipo.Sierra, Tipo.Horno, Tipo.Ensambladora };

    internal static void Crear()
    {
        Accesos_();
        Manual.Crear("Ingenieria", () => T("Ingeniería", "Engineering"), () => new[] { T("Primeros pasos", "First steps"), T("Energía", "Power"), T("Control y defensa", "Control and defence"), T("Fábrica", "Factory"), T("Qué fabrica cada máquina", "What machines make"), T("Reglas", "Rules") }.Concat(Metal ? Minerales.Ayuda.Hojas : Array.Empty<string>()).ToArray(), Arma, () => Ventana.Mirando is { } t ? Array.IndexOf(_energia, t) >= 0 ? 1 : Array.IndexOf(_control, t) >= 0 ? 2 : 3
        : Metal && Minerales.Ventana.Mirando is >= 0 and var q ? 6 + q
        : -1);
        ParaQue.Crear("Ingenieria", Cuenta);
    }

    /// <summary>Lo que dice el letrero de la mochila: en qué máquina entra cada cosa. Lo de recoger a cada paso (palos, piedras, troncos) no lo muestra.</summary>
    private static (int, List<(string, string)>) Cuenta(int id)
    {
        var min = Minerales.Minas.Activo ? Minerales.Ayuda.Cuenta(id).Item2 : null;
        if (min != null)
        {
            var (o, l0) = Maquinas(id);
            if (l0 != null)
                min.AddRange(l0);
            return (0, min);
        }
        return Maquinas(id);
    }

    private static (int, List<(string, string)>) Maquinas(int id)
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
        var mejo = new[] { Tipo.Ensambladora, Tipo.Taladro, Tipo.Bateria }.Where(t => Motor.CuestaMejora(t).Any(c => c.Id == id)).ToList();
        if (mejo.Count > 0)
            l.Add((T("Mejora de aparatos", "Device upgrades"), string.Join("\n", mejo.Select(t => ParaQue.Suma(Motor.CuestaMejora(t)) + "  →  " + Ventana.Mejora_(t).ToLower()))));
        return (4, l);
    }

    private static void Accesos_()
    {
        Accesos.Crear("Ingenieria", "usar", () => T("Usar un aparato", "Use a device"), null, Config.Tecla, UnityEngine.KeyCode.E, UnityEngine.KeyCode.E, aqui: true);
    }

    private static void Arma(int i, Hojas p)
    {
        if (i > 5)
        {
            Minerales.Ayuda.Arma(i - 6, p);
            return;
        }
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
                p.P(T("Busca las hojas en el libro", "Find the pages in the book"), T("Todo se construye con el libro de planos, pestañas azules y moradas del final: energía, postes, luces, cintas, almacenes, máquinas y control.", "Everything is built with the blueprint book, blue and purple tabs at the end: power, poles, lights, belts, storage, machines and control."), 0, null, H(L.Count > 0));
                p.P(T("Pon algo que dé corriente", "Build something that gives power"), (Comun.Idioma.Chino
                    ? $"发电机最简单：看向它，按 [{e}] 并加入木材。风力涡轮机不需要任何东西，但取决于风力。"
                    : T($"El generador es lo más fácil: míralo, pulsa [{e}] y échale leña. El molino no pide nada, pero depende del viento.", $"The generator is the easiest: look at it, press [{e}] and add wood. The wind turbine needs nothing, but it depends on the wind.")), 0, null, H(da));
                p.P(T("Pon otro aparato a su lado", "Build another device next to it"), T("A menos de 3 metros se conectan solos. El cable va por el piso; para llevarlo por arriba, usa postes.", "Within 3 metres they connect by themselves. The wire runs along the floor; to take it overhead, use poles."), 0, null, H(usa));
                p.P(T("Más lejos, con postes", "Farther away, with poles"), T("Un poste se une solo a los aparatos que tenga a 5 metros y a los otros postes. Los hay altos para afuera y bajos para adentro.", "A pole links by itself to devices within 5 metres and to other poles. There are tall ones for outdoors and low ones for indoors."), 0, null, H(L.Any(a => a.EsPoste)));
                p.P(T("O a mano, con el cable del juego", "Or by hand, with the game's wire"), T("Con el cable en la mano, haz clic en la cajita donde entra el cable de un aparato y luego en la del otro.", "With the wire in hand, click the small box where the wire goes into one device, then the one on the other."), 418);
                p.P(T("Abre cualquier aparato", "Open any device"), (Comun.Idioma.Chino
                    ? $"看向它并按 [{e}]。它会告诉你是否缺少电力、木材或材料。"
                    : T($"Míralo y pulsa [{e}]. Ahí ves si le falta corriente, leña o material.", $"Look at it and press [{e}]. It tells you if it lacks power, wood or materials.")), 0, e);
                p.P(T("Prender y apagar", "Turning on and off"), (Comun.Idioma.Chino
                    ? $"每台设备都有带绿灯或红灯的开关：看向它并按住 [{e}]。"
                    : T($"Cada aparato tiene su interruptor con una luz verde o roja: míralo y mantén [{e}].", $"Each device has its own switch with a green or red light: look at it and hold [{e}].")), 0, e);
                p.P(Comun.Mover.Titulo, Comun.Mover.Texto);
                p.P(T("Los materiales", "Materials"), T("Casi todo pide cable y circuitos. Salen de campamentos y búnkeres, de triturar aparatos viejos, o de la ensambladora, con cobre y oro.", "Almost everything needs wire and circuits. Get them from camps and bunkers, by crushing old devices, or from the assembler, with copper and gold."), 416);
                break;
            case 1: Obras(_energia); break;
            case 2:
                Obras(_control);
                p.P(T("Las tres vistas", "The three views", "三种视图"), T("Cada cámara tiene zoom y vista normal, nocturna e infrarroja. Su color dice cuál lleva: gris, verde o roja. La infrarroja muestra cuerpos detrás de las paredes, hasta 45 metros.", "Every camera has zoom and a normal, night and infrared view. Its colour tells which: grey, green or red. Infrared shows bodies behind walls, up to 45 metres.", "每个摄像头都有变焦以及普通、夜视和红外视图。颜色表示当前视图：灰、绿或红。红外可显示墙后 45 米内的身体。"));
                p.P(T("Cámaras y energía en el celular", "Cameras and power on the phone", "手机上的摄像头与电力"), T("Saca el GPS del juego: abre un menú. La rueda se mueve, el clic abre y el clic derecho vuelve. Si sostienes el clic derecho, la app se abre en una ventana grande. En «Mods» está este mismo panel. La cámara dice qué aparatos, cultivos o enemigos enfoca.", "Take out the game's GPS: it opens a menu. The wheel moves, click opens and right click goes back. Hold right click to open the app in a large window. “Mods” holds this same panel. The camera tells which devices, crops or enemies it sees.", "拿出游戏的 GPS：会打开菜单。滚轮移动，左键打开，右键返回。按住右键可在大窗口中打开应用。“模组”里就是这个面板。摄像头会显示它看到的设备、作物或敌人。"));
                break;
            case 3:
                Obras(_fabrica);
                p.P(T("Mandos de color", "Colour controls", "颜色控制"), T("Pon una compuerta en la cinta y una palanca o un botón al lado, los tres del mismo color. La palanca abre y cierra; el botón deja pasar unos segundos. Sirve igual para máquinas, cintas y luces: ábrelas y dales la misma letra.", "Put a gate on the belt and a lever or button next to it, all the same colour. The lever opens and closes; the button lets things through for a few seconds. It works for machines, belts and lights too: open them and give them the same letter.", "在传送带上放闸门，旁边放同色的拉杆或按钮。拉杆开关闸门；按钮放行几秒。机器、传送带和灯也一样：打开它们并设置相同字母。"));
                p.P(T("Señales", "Signals", "信号"), T("Un almacén puede avisar cuando se llena, se vacía o llega a cierta cantidad, y así parar o arrancar lo de su letra. Ábrelo y entra a «Señales». La torre de luces al lado muestra cuál está avisando.", "A storage can tell when it is full, empty or reaches an amount, and so stop or start whatever has its letter. Open it and go to “Signals”. The light tower beside it shows which one is active.", "存储可以在装满、变空或达到一定数量时发出信号，从而停止或启动相同字母的设备。打开它并进入“信号”。旁边的灯塔显示哪个信号已触发。"));
                p.P(T("Pedidos en orden", "Orders in sequence", "按顺序的订单"), T("En cada máquina, la pestaña «Pedidos» guarda hasta 8 encargos: los hace uno tras otro y, si quieres, vuelve a empezar. Las cintas traen solo lo que pide el encargo de turno.", "In every machine, the “Orders” tab holds up to 8 jobs: it makes them one after another and can start over. Belts bring only what the current job needs.", "每台机器的“订单”标签页最多可存 8 个任务：依次完成，也可循环。传送带只运送当前任务所需的材料。"));
                p.P(T("Cómo se arma una línea", "How to set up a line"), T("Taladro → cinta → horno o trituradora → cinta → almacén. Cada máquina va montada sobre su pedazo de cinta: el material entra por atrás y el producto sale por el frente, según las flechas.", "Drill → belt → furnace or crusher → belt → storage. Each machine sits on its own piece of belt: material goes in at the back and the product comes out the front, following the arrows."));
                p.P(T("Las piezas encajan solas", "Pieces snap together"), T("Cintas, máquinas y almacenes: apunta cerca del final de una cinta y el plano se pega en fila y gira solo. Donde una cinta toca un almacén aparece su boca, con luz azul si mete y morada si saca. Si lo quieres suelto, aléjalo un poco o apágalo en los ajustes.", "Belts, machines and storage: aim near the end of a belt and the plan snaps in line and turns by itself. Where a belt meets a storage its hatch appears, with a blue light when it loads and a purple one when it unloads. To place it freely, move it away a little or turn this off in the settings."));
                p.P(T("Los soportes del juego", "The game's own holders"), T("Una cinta que empieza junto a un soporte de troncos, piedras o palos le saca; una que termina junto a uno lo llena.", "A belt that starts next to a log, stone or stick holder takes from it; one that ends next to a holder fills it."));
                p.P(Soplete.Nombre, T("Se fabrica en la manta y se lleva en la mano. Clic en una cinta o máquina: pega toda la línea y se ve encendida. Clic en otra pieza: la suma. Clic derecho: suelta la pieza; sostenido, todas.", "Made on the crafting mat and held in your hand. Click a belt or machine: the whole line is glued and lights up. Click another piece to add it. Right click frees the piece; hold it to free them all.", "在制作垫上制作，拿在手中使用。左键点击传送带或机器：整条生产线会粘合并发亮。点击其他部件可加入。右键松开该部件；按住则全部松开。"), Soplete.Id, null, H(L.Any(a => a.Linea != 0)));
                p.P(T("Repetir o compartir una línea", "Repeating or sharing a line", "重复或分享生产线"), T("Con el mod Esquemas de construcción: mira la línea, abre su ventana y guárdala. Queda con foto y lista de materiales, y en un archivo para pasárselo a otros.", "With the Build Schematics mod: look at the line, open its window and save it. It keeps a picture, a material list and a file you can send to others.", "配合建筑图纸模组：看向生产线，打开其窗口并保存。会保留图片、材料清单和可分享的文件。"));
                p.P(T("Mover una línea entera", "Moving a whole line", "移动整条生产线"), T("Sostén la C en cualquier pieza pegada, con el soplete o sin él. Verás la línea completa: rueda para girarla, clic para ponerla, clic derecho para dejarla donde estaba. Lo rojo no cabe. Conserva lo que lleva adentro, los filtros y las reglas. Los cables del juego puestos a mano hay que volver a tenderlos.", "Hold C on any glued piece, with or without the blowtorch. You will see the whole line: wheel to turn it, click to place it, right click to leave it where it was. Red pieces do not fit. It keeps its contents, filters and rules. The game's own hand-laid wires must be laid again.", "对任意已粘合的部件按住 C，无论是否手持喷枪。你会看到整条生产线：滚轮旋转，左键放置，右键留在原处。红色表示放不下。内部物品、筛选和规则都会保留。游戏自带的手拉电线需要重新铺设。"));
                p.P(T("Cambiar la dirección", "Reversing a line", "改变方向"), T("Abre cualquier cinta y pulsa «Invertir toda la línea»: cambia todo el tramo, hasta la primera máquina o almacén. No hay que volver a construir nada.", "Open any belt and press “Reverse the whole line”: the whole run turns around, up to the first machine or storage. Nothing to rebuild.", "打开任意传送带并按“反转整条线”：整段都会反向，直到第一台机器或存储。无需重建。"));
                p.P(T("Reciclar", "Recycling", "回收"), T("La trituradora desarma aparatos, armas y ropa vieja y da metal, cable y circuitos. El horno derrite plástico y saca carbón de los troncos. Lo impreso devuelve media resina y un premio: monedas, tela o flechas. Las monedas se cambian en la ensambladora por tela, cable, cinta, pilas, cuerda o circuitos. Con todo eso la ensambladora también arma radios, linternas, visores, munición y más.", "The crusher takes apart old devices, weapons and gear into metal, wire and circuits. The furnace melts plastic and turns logs into coal. Printed items give back half the resin plus a reward: coins, cloth or arrows. In the assembler, coins turn into cloth, wire, tape, batteries, rope or circuits. It also builds radios, flashlights, goggles, ammo and more.", "粉碎机可将旧设备、武器和装备拆解为金属、电线和电路板。熔炉可熔化塑料，并把原木变成煤炭。打印物品会返还一半树脂，并附赠硬币、布料或箭。在装配机中，硬币可换成布料、电线、胶带、电池、绳子或电路板。装配机还能制作收音机、手电筒、夜视仪、弹药等。"), 416);
                p.P(T("Buscar en las listas", "Searching the lists", "搜索列表"), T("Toca la barra y escribe: «cable» en la trituradora muestra todo lo que da cable. Debajo eliges una clase, o «Ya puedo» para ver solo lo que te alcanza.", "Click the bar and type: “wire” in the crusher shows everything that gives wire. Below, pick a kind, or “Ready” to see only what you can make now.", "点击搜索栏并输入：在粉碎机中输入“电线”会显示所有能产出电线的物品。下方可选择类别，或选“可制作”只看现在能做的。"));
                p.P(T("Separar cosas", "Sorting items"), T("Pon un clasificador en la línea y ábrelo: hay una tarjeta por cada lado. Toca un lado y después las cosas que deben salir por ahí. Lo demás se reparte por los lados sin nada elegido. Si algo no puede irse, la tarjeta te dice por qué. También puedes hacer que un almacén reciba una sola cosa.", "Put a sorter in the line and open it: there is a card for each side. Click a side, then the items that should leave by it. The rest is shared among the sides with nothing picked. If something cannot leave, the card tells you why. You can also make a storage accept a single item."));
                break;
            case 4:
                foreach (var t in new[] { Tipo.Ensambladora, Tipo.Taladro, Tipo.Bateria })
                    p.P(Ventana.Mejora_(t), t switch { Tipo.Taladro => T("Mejora del taladro: saca más mineral de la veta. Se pone en su pestaña «Mejora».", "Drill upgrade: gets more ore from the vein. Install it in its “Upgrade” tab."), Tipo.Bateria => T("Mejora del banco de baterías: pierde menos al cargar.", "Battery bank upgrade: loses less while charging."), _ => T("Mejora de máquina: trabaja más rápido y gasta más corriente. Se pone en su pestaña «Mejora».", "Machine upgrade: works faster and uses more power. Install it in its “Upgrade” tab.") }, Motor.CuestaMejora(t)[0].Id, null, -1, Motor.CuestaMejora(t));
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
                p.P(T("Ahorrar", "Saving power"), T("SI batería < 20 % → apagar reflectores.", "IF battery < 20% → switch floodlights off.") + " " + T("Con «Y además» una regla puede pedir dos cosas a la vez, y con «Horario» va de una hora a otra.", "“And also” lets a rule ask for two things at once, and “Schedule” runs it from one hour to another.", "“并且”可让一条规则同时要求两个条件，“时间段”可设定起止时间。"));
                p.P(T("Si dos reglas se contradicen", "If two rules disagree"), T("Manda la que se está cumpliendo. Si se cumplen varias, la de más abajo. La ventana dice cuál manda ahora.", "The one that is true decides. If several are true, the lowest one. The window shows which one decides now.", "条件成立的规则生效；若有多条成立，以最下方的为准。窗口会显示当前生效的规则。"));
                break;
        }
    }
}
