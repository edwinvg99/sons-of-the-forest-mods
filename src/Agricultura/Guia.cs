// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// La guía dentro del juego: una pestaña más de la ventana de la bolsa, que también se abre sin tener la bolsa. Los costos se leen de los planos y de las recetas, así nunca quedan viejos.
using System;
using System.Collections.Generic;
using RedLoader;
using Sons.Items.Core;
using TheForest.Utils;
using UnityEngine;
using static Comun.Idioma;
namespace Agricultura;

public partial class Bolsa
{
    private const int HojaGuia = 4, Temas = 8;
    private static int _tema;
    private static bool _forzada;
    private static readonly Color Claro = new(.82f, .80f, .74f);
    private static readonly List<Renglon> _renglones = new();
    private static GUIStyle _w;
    private static string _pie = "";

    /// <summary>Un renglón de la guía. Hecho: 1 listo, 0 pendiente, -1 no lleva marca.</summary>
    private sealed class Renglon
    {
        internal int Icono, Hecho = -1;
        internal string Tecla, Titulo, Texto;
        internal (int Id, int N)[] Pide;
    }

    private static bool SoloGuia => _comp == null && !Semillas.TengoBolsa;
    private static string[] Titulos() =>
        new[] { T("Primeros pasos", "First steps"), T("Teclas", "Keys"), T("Agua", "Water"), T("Tierra y plagas", "Soil and pests"), T("Cocina", "Cooking"), T("Qué construir", "What to build"), T("Riego automático", "Auto irrigation"), T("Con amigos", "With friends") };

    /// <summary>El nombre corto de un material, en singular o plural.</summary>
    private static string Material(int id, int n)
    {
        (string, string, string, string) q = id switch { 392 => ("palo", "palos", "stick", "sticks"), 640 => ("piedra", "piedras", "stone", "stones"), 403 => ("cuerda", "cuerdas", "rope", "ropes"), 415 => ("tela", "telas", "cloth", "cloth"), 419 => ("cinta", "cintas", "tape", "tape"), 414 => ("botella", "botellas", "bottle", "bottles"), 416 => ("circuito", "circuitos", "circuit", "circuits"), 418 => ("cable", "cables", "wire", "wires"), 504 => ("lona", "lonas", "tarp", "tarps"), 395 => ("tabla", "tablas", "plank", "planks"), 433 => ("carne", "carnes", "meat", "meat"), Objetos.Maiz => ("mazorca", "mazorcas", "corn cob", "corn cobs"), Objetos.Cana => ("caña", "cañas", "cane", "canes"), Objetos.Aji => ("ají", "ajíes", "chili", "chilis"), _ => Objetos.De(id) is { } o ? (o.Es, o.EsP, o.En, o.EnP) : ("", "", "", "") };
        return (n == 1 ? T(q.Item1, q.Item3) : T(q.Item2, q.Item4)).ToLowerInvariant();
    }

    /// <summary>Vuelve a armar el tema que se está viendo. Se llama al abrirlo y dos veces por segundo, para las marcas de los primeros pasos.</summary>
    private static void ArmarGuia()
    {
        _renglones.Clear();
        _pie = "";
        string e = Huerto.Tecla.ToString(), s = Huerto.TeclaB.ToString();
        void P(string titulo, string texto, int icono = 0, string tecla = null, int hecho = -1, params (int, int)[] pide) => _renglones.Add(new Renglon { Titulo = titulo, Texto = texto, Icono = icono, Tecla = tecla, Hecho = hecho, Pide = pide });
        switch (_tema)
        {
            case 0:
                {
                    var m = Huerto.M;
                    bool sembro = false, rego = false, cosecho = m.Libro.Cosechas > 0;
                    int parcelas = 0;
                    foreach (var p in m.Parcelas)
                    {
                        if (p.Tipo != Clase.Bancal)
                            continue;
                        parcelas++;
                        if (p.Cultivo == 0)
                            continue;
                        sembro = true;
                        if (p.Agua >= .5)
                            rego = true;
                    }
                    sembro |= cosecho;
                    rego |= cosecho;
                    int H(bool b) => b ? 1 : 0;
                    int azada = Azada.Tengo();
                    P(T("Fabrica la azada", "Craft the hoe"), T("Abre la mochila y combina los materiales sobre la manta.", "Open your backpack and combine the materials on the mat."), Azada.Id, null, H(azada > 0), (392, 2), (640, 1), (403, 1));
                    P(T("Fabrica la bolsa de cultivo", "Craft the seed bag"), T("Guarda tus semillas y abonos. La primera trae 2 semillas de maíz.", "It holds your seeds and fertilizers. The first one comes with 2 corn seeds."), Objetos.Bolsa, null, H(Semillas.TengoBolsa), (415, 2), (403, 1));
                    P(T("Haz una parcela", "Make a plot"), T("Con la azada en la mano, golpea la tierra 3 veces en el mismo sitio.", "With the hoe in hand, hit the soil 3 times in the same spot."), 0, null, H(parcelas > 0));
                    P(T("Siembra", "Plant"), (Chino
    ? $"手持种子袋，看向地块并点击。没拿在手上时按 [{e}]。[{s}] 切换种子。"
    : T($"Con la bolsa en la mano, mira la parcela y haz clic. Sin ella, pulsa [{e}]. Con [{s}] cambias de semilla.", $"With the seed bag in hand, look at the plot and click. Without it, press [{e}]. [{s}] switches seeds.")), 0, e, H(sembro));
                    P(T("Fabrica la regadera", "Craft the watering can"), T("Se llena en ríos y lagos, igual que la cantimplora.", "Fill it at rivers and lakes, just like the flask."), Objetos.Regadera, null, H(Tengo(Objetos.Regadera) > 0), (419, 1), (414, 2));
                    P(T("Riega", "Water it"), (Chino
    ? $"手持浇水壶，看向地块并按 [{e}]。雨水也会浇灌。"
    : T($"Con la regadera en la mano, mira la parcela y pulsa [{e}]. La lluvia también riega.", $"With the watering can in hand, look at the plot and press [{e}]. Rain waters it too.")), 0, e, H(rego));
                    P(T("Cosecha", "Harvest"), (Chino
    ? $"玉米约需 3 天。标签显示可以收获时，按 [{e}]。"
    : T($"El maíz tarda unos 3 días. Cuando el letrero diga «para cosechar», pulsa [{e}].", $"Corn takes about 3 days. When the label says it is ready, press [{e}].")), Objetos.Maiz, e, H(cosecho));
                    int van = 0;
                    foreach (var q in _renglones)
                        if (q.Hecho == 1)
                            van++;
                    _pie = van == _renglones.Count
                    ? T("¡Listo! Ya sabes lo básico. Las demás semillas salen al recoger plantas silvestres.", "Done! You know the basics. Other seeds come from picking wild plants.")
                    : (Chino
                    ? $"已完成 {van} / {_renglones.Count}，完成后会自动打勾。"
                    : T($"Llevas {van} de {_renglones.Count}. Se marcan solos a medida que los haces.", $"{van} of {_renglones.Count} done. They are ticked off as you go."));
                    break;
                }
            case 1:
                P(T("Trabajar la parcela", "Work the plot"), T("Siembra, riega, cura, abona, arranca maleza y cosecha. El letrero dice qué va a hacer.", "Plant, water, treat, fertilize, weed and harvest. The label tells you what it will do."), 0, e);
                P((Chino ? $"按住 [{e}]" : T($"Sostener [{e}]", $"Hold [{e}]")), T("Quita la parcela que miras.", "Removes the plot you are looking at."), 0, e);
                P(T("Cambiar", "Switch"), T("Mirando una parcela, pasa a la siguiente semilla o abono. En el control y la cosechadora cambia el ajuste.", "Looking at a plot, goes to the next seed or fertilizer. On the control and the harvester it changes the setting."), 0, s);
                P((Chino ? $"按住 [{s}]" : T($"Sostener [{s}]", $"Hold [{s}]")), T("Abre esta ventana.", "Opens this window."), 0, s);
                P(T("Accesos rápidos", "Quick access"), T("La comida, la azada y la regadera se cuelgan en la mochila y se ponen en las teclas 1 a 0, como la carne.", "Food, the hoe and the watering can go on the backpack and on keys 1 to 0, just like meat."), Arepa.Id);
                P(T("Bolsa en la mano", "Bag in hand"), T("Clic: sembrar lo que miras. Clic derecho: abrir esta ventana. En la mochila se le puede poner un número.", "Click: plant where you look. Right click: open this window. You can give it a number key in your backpack."), Objetos.Bolsa);
                P(T("Kelvin ayuda", "Kelvin helps"), T("Cerca del huerto, elige «cuida el huerto» en su cuaderno. Usa agua, silo y armario a menos de 16 m.", "Near the garden, choose “tend the garden” on his notepad. He uses water, silo and cabinet within 16 m."), 0, e);
                _pie = T("Las teclas del huerto se cambian en el panel de los mods (F4), en Huerto.", "You can change the garden keys in the mod panel (F4), under Farming.");
                break;
            case 2:
                P(T("Regadera", "Watering can"), (Chino
                    ? $"可浇 {Regadera.Riegos} 次。在河流和湖泊装水，或在水桶、水箱旁按 [{e}]。"
                    : T($"Da {Regadera.Riegos} riegos. Se llena en ríos y lagos, o con [{e}] en un bidón o depósito.", $"Holds {Regadera.Riegos} waterings. Fill it at rivers and lakes, or with [{e}] at a barrel or tank.")), Objetos.Regadera);
                P(T("Lluvia", "Rain"), T("Riega todo lo que esté al aire libre y llena bidones y depósitos.", "Waters everything outdoors and fills barrels and tanks."));
                P(T("Estaciones", "Seasons"), T("En verano la tierra se seca más rápido. En invierno casi nada crece afuera: usa el invernadero.", "Soil dries faster in summer. In winter almost nothing grows outside: use the greenhouse."));
                P(T("Sin agua", "No water"), T("La mata deja de crecer. Si pasa unos 3 días seca, se muere.", "The plant stops growing. After about 3 dry days it dies."));
                P(T("Demasiada agua", "Too much water"), T("La tierra encharcada trae hongo. Riega cuando el letrero marque poca agua.", "Soaked soil brings fungus. Water when the label shows little water left."));
                break;
            case 3:
                P(T("La tierra se cansa", "Soil gets tired"), T("Cada cosecha la gasta. Cambia de cultivo y siembra fríjol, que la recupera.", "Each harvest uses it up. Rotate crops, and plant beans to restore it."), Objetos.Frijol);
                P(T("Compost", "Compost"), T("Sirve para todo. Echa hojas y restos en la compostera y espera.", "Good for everything. Put leaves and scraps in the compost bin and wait."));
                P(T("Ceniza y harina de huesos", "Ash and bone meal"), T("La ceniza quita la acidez. Los huesos alimentan de una vez, pero solo en tierra gastada.", "Ash removes acidity. Bone meal feeds at once, but only use it on worn soil."));
                P(T("Medidor de suelo", "Soil meter"), T("Llévalo en la mochila y el letrero mostrará nutrientes y acidez.", "Carry it in your backpack and the label will show nutrients and acidity."), Objetos.Medidor, null, -1, (416, 1), (418, 1), (419, 1));
                P(T("Hongo: manchas blancas", "Fungus: white patches"), T("Se cura con remedio de cebolla y el rociador. Se pega a las parcelas vecinas.", "Cured with onion remedy and the sprayer. It spreads to nearby plots."), Objetos.Cebolla);
                P(T("Pulgón: hojas amarillas con puntos", "Aphids: yellow dotted leaves"), T("Se mata con remedio de ají y el rociador. También se pega.", "Killed with chili remedy and the sprayer. It spreads too."), Objetos.Aji);
                P(T("Rociador", "Sprayer"), T("Hace falta para echar los dos remedios. Se preparan en «Abonos y remedios».", "Needed to apply both remedies. Make them in “Soil & remedies”."), Objetos.Rociador, null, -1, (414, 1), (418, 1), (419, 1));
                break;
            case 4:
                P(T("Sopas en lata", "Canned soups"), Chino
                    ? $"看着煮好的锅，或把锅拿在手里，按 [{s}]：满满一锅可装 2 个罐头。罐头不会变质，锅里的任何食谱都可以。"
                    : T($"Mira una olla lista, o tenla en la mano, y pulsa [{s}]: una olla llena da 2 latas. No se dañan, y sirve con todas las recetas de olla.", $"Look at a finished pot, or hold it, and press [{s}]: a full pot makes 2 cans. They never spoil, and it works with every pot recipe."), Latas.Primera + 12);
                P(T("Arepa", "Arepa"), T("Fabrícala en la mochila. Cruda llena 30%; asada en un fuego, 40% y da 40% de energía.", "Craft it in your backpack. Raw it fills 30%; grilled on a fire, 40% plus 40% energy."), Arepa.Id, null, -1, (Objetos.Maiz, 2));
                P(T("Panela", "Panela"), T("Fabrícala en la mochila. Cruda da energía; hervida es aguapanela.", "Craft it in your backpack. Raw it gives energy; boiled it makes aguapanela."), Objetos.Panela, null, -1, (Objetos.Cana, 3));
                foreach (var (es, en, icono, de, da) in Recetas.ParaGuia()) P(T(es, en), da, icono, null, -1, de);
                _pie = T("Las sopas van en la olla, con agua limpia, sobre cualquier fuego.", "Soups go in the cooking pot, with clean water, over any fire.");
                break;
            case 5:
                foreach (var (nombre, clase, de) in Obras.ParaGuia()) P(nombre, Sirve(clase), 0, null, -1, de);
                P(Comun.Mover.Titulo, Comun.Mover.Texto);
                _pie = T("Todo está en el libro de planos, en las páginas «Huerto».", "Everything is in the blueprint book, on the “Garden” pages.");
                break;
            case 6:
                P(T("Bomba", "Pump"), T("A la orilla de un río o lago, a menos de 40 m del depósito. La manguera sale sola.", "At the edge of a river or lake, within 40 m of the tank. The hose lays itself."));
                if (Pozos.Hay)
                    P(T("Bomba en un pozo", "Pump on a well", "水泵与水井"), T("También sirve a menos de 4 m de un pozo de Water Wells. Deja siempre 2 tragos para beber.", "It also works within 4 m of a Water Wells well. It always leaves 2 drinks in it.", "放在 Water Wells 水井 4 米内也能用，始终留下 2 份饮用水。"));
                P(T("Depósito", "Tank"), T("A menos de 16 m de los aspersores. Guarda 120 riegos.", "Within 16 m of the sprinklers. Holds 120 waterings."));
                P(T("Aspersor", "Sprinkler"), T("Moja las parcelas que tenga a menos de 6 m.", "Waters every plot within 6 m."));
                P(T("Control de riego", "Irrigation control"), (Chino
                ? $"有了它，16 米内的洒水器只在需要时启动。[{s}] 更改时机。"
                : T($"Con él, los aspersores a menos de 16 m riegan solo cuando hace falta. [{s}] cambia cuándo.", $"With it, sprinklers within 16 m only run when needed. [{s}] changes when.")));
                P(T("Panel solar", "Solar panel"), T("Con el panel en la mano, mira al suelo y haz clic. [Q] y [R] lo giran. Una batería de carrito de golf a su lado da corriente de noche.", "With the panel in hand, look at the ground and click. [Q] and [R] rotate it. A golf cart battery next to it gives power at night."), 634);
                P(T("Cable", "Wire"), T("Con el cable en la mano, acércate: clic en la caja negra del panel y clic en la toma del aparato: la cajita gris con cobre. De ahí puede seguir a otro.", "With the wire in hand, stand close: click the panel's black box, then the device's socket: the small grey box with copper. From there you can go on to another."), 418);
                P(T("Encender y apagar", "Switch on and off"), T("Cada aparato tiene interruptor: acércate y sostén [E]. Si no anda, su letrero dice por qué.", "Every device has a switch: get close and hold [E]. If it isn't running, its label says why."));
                P(T("Cuánta corriente", "How much power"), T("A pleno sol un panel da 100; de noche, nada. Gastan: bomba 45, cosechadora 40, aspersor 25, control 10.", "In full sun a panel gives 100; at night, nothing. Use: pump 45, harvester 40, sprinkler 25, control 10."));
                break;
            default:
                P(T("Tu huerto en el celular", "Your farm on the phone", "手机上的农场"), T("Saca el GPS del juego y abre «Huerto». La rueda se mueve, el clic abre y el clic derecho vuelve; sostenido, lo abre en una ventana grande.", "Take out the game's GPS and open “Farm”. The wheel moves, click opens and right click goes back; hold it for a large window.", "拿出游戏的 GPS，打开“农场”。滚轮移动，左键打开，右键返回；按住右键可打开大窗口。"));
                P(T("El huerto es de todos", "The garden is shared"), T("Cualquiera puede sembrar, regar y cosechar. Se guarda en la partida de quien aloja.", "Anyone can plant, water and harvest. It is saved in the host's world."));
                P(T("La bolsa es de cada uno", "The bag is yours"), T("Cada jugador lleva sus semillas. Para compartirlas, usa el armario de semillas.", "Each player carries their own seeds. To share them, use the seed cabinet."), Objetos.Bolsa);
                P(T("La misma versión", "Same version"), T("Todos necesitan el mod en la misma versión. Si a alguien le falta, sale un aviso.", "Everyone needs the same version of the mod. You are told if someone is missing it."));
                P(T("Los ajustes", "Settings"), T("La rapidez, la sed, las plagas y lo demás los decide quien aloja.", "Growth speed, water, pests and the rest are decided by the host."));
                break;
        }
    }

    private static string Sirve(Clase? c) => c switch
    {
        null => T("Dos fuegos para cocinar varias cosas.", "Two fires to cook several things."),
        Clase.Compostera => T("Convierte hojas y restos en compost.", "Turns leaves and scraps into compost."),
        Clase.Bidon => T("24 riegos. Se llena con lluvia o regadera.", "24 waterings. Filled by rain or by hand."),
        Clase.Deposito => T("120 riegos. Alimenta los aspersores.", "120 waterings. Feeds the sprinklers."),
        Clase.Aspersor => T("Riega a 6 m. Necesita corriente.", "Waters within 6 m. Needs power."),
        Clase.Bomba => T("Sube agua del río al depósito.", "Moves river water to the tank."),
        Clase.Control => T("Riega solo cuando hace falta.", "Only waters when needed."),
        Clase.Invernadero => T("9 parcelas en primavera todo el año.", "9 plots, spring all year round."),
        Clase.Silo => (Chino
            ? $"保存 {Motor.CabeSilo} 件作物，不会变质。"
            : T($"Guarda {Motor.CabeSilo} frutos sin dañarse.", $"Keeps {Motor.CabeSilo} crops fresh.")),
        Clase.Secadero => T("Hace verdura seca para llevar.", "Makes dried food to carry."),
        Clase.Semillero => T("Semillas para todos los jugadores.", "Seeds for every player."),
        _ => T("Cosecha a 6 m y guarda en el silo.", "Harvests within 6 m into the silo.")
    };

    // ---------- dibujo ----------
    private static void Guia(Rect r, float y)
    {
        _w ??= new GUIStyle(_p) { wordWrap = true, alignment = TextAnchor.MiddleLeft };
        var temas = Titulos();
        const float A = 188;
        float ty = y;
        for (int i = 0; i < temas.Length; i++, ty += 40)
            if (Boton(new Rect(r.x + 20, ty, A, 34), temas[i], true, _tema == i))
            {
                _tema = i;
                ArmarGuia();
            }
        if (_renglones.Count == 0)
            ArmarGuia();
        float x = r.x + 20 + A + 14, w = r.xMax - 20 - x, hay = r.yMax - 14 - y - (_pie != "" ? 28 : 0), al = Mathf.Min(74, hay / _renglones.Count);
        bool chico = al < 62;
        foreach (var q in _renglones)
        {
            var c = new Rect(x, y, w, al - 6);
            Caja(c, q.Hecho == 1 ? Viva : Tarjeta);
            float tx = c.x + 14, lado = Mathf.Min(44, c.height - 8), medio = c.y + (c.height - lado) / 2, fin = c.xMax - 12;
            if (q.Hecho >= 0)
            {
                var b = new Rect(tx, c.y + c.height / 2 - 11, 22, 22);
                Caja(b, q.Hecho == 1 ? Verde : new Color(1, 1, 1, .14f));
                if (q.Hecho == 1)
                    Di(b, "✓", _c, new Color(.08f, .10f, .05f));
                tx += 34;
            }
            if (q.Icono != 0 && Cosa(q.Icono).Icono is { } t)
            {
                GUI.DrawTexture(new Rect(tx, medio, lado, lado), t, ScaleMode.ScaleToFit);
                tx += lado + 12;
            }
            else if (q.Tecla != null)
            {
                var b = new Rect(tx + (lado - 34) / 2, c.y + c.height / 2 - 17, 34, 34);
                Caja(b, new Color(.86f, .84f, .78f));
                Di(b, q.Tecla, _c, new Color(.04f, .05f, .14f));
                tx += lado + 12;
            }
            if (q.Pide is { Length: > 0 })
            {
                for (int i = q.Pide.Length - 1; i >= 0; i--)
                {
                    var (id, n) = q.Pide[i];
                    const float k = 78;
                    fin -= k;
                    bool ya = Tengo(id) >= n;
                    if (Cosa(id).Icono is { } d)
                        GUI.DrawTexture(new Rect(fin + k / 2 - 15, c.y + 2, 30, Mathf.Min(34, c.height - 18)), d, ScaleMode.ScaleToFit);
                    Di(new Rect(fin, c.yMax - 17, k, 15), n + " " + Material(id, n), _mc, ya ? Verde : Tenue);
                }
                fin -= 8;
            }
            if (chico)
            {
                Di(new Rect(tx, c.y, 168, c.height), q.Titulo, _c2, Color.white);
                Di(new Rect(tx + 174, c.y, fin - tx - 174, c.height), q.Texto, _w, Claro);
            }
            else
            {
                Di(new Rect(tx, c.y + 6, fin - tx, 22), q.Titulo, _n, Color.white);
                Di(new Rect(tx, c.y + 28, fin - tx, c.height - 32), q.Texto, _w, Claro);
            }
            y += al;
        }
        if (_pie != "") Di(new Rect(x + 4, r.yMax - 38, w, 24), _pie, _p, Oro);
    }

    private static GUIStyle _c2b;
    private static GUIStyle _c2 =>
    _c2b ??= new GUIStyle(_c) { alignment = TextAnchor.MiddleLeft, wordWrap = true, fontSize = 15 };
}
