// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// Todo lo que se lee: nombres, instrucciones, la historia y la guía, en español y en inglés.
using System;
using Comun;
using System.Collections.Generic;
using Sons.Items.Core;
using UnityEngine;
using static Comun.Idioma;
namespace Expediciones;

internal static class Textos
{
    internal static string Tipo_(Tipo t) =>
        t switch { Tipo.Cargamento => T("Cargamento perdido", "Lost shipment"), Tipo.Caceria => T("Cacería", "Hunt"), Tipo.Campamento => T("Campamento hostil", "Hostile camp"), Tipo.Baliza => T("Señal de socorro", "Distress signal"), Tipo.Tesoro => T("Mapa del tesoro", "Treasure map"), Tipo.Cartografia => T("Cartografía", "Surveying"), Tipo.Encargo => T("Pedido de la base", "Base supplies"), Tipo.Caidos => T("Los caídos", "The fallen"), Tipo.Cueva => T("Voces bajo tierra", "Voices underground"), _ => T("La historia", "The story") };
    private static readonly (string, string)[] _cap = { ("", ""), ("Capítulo 1: La frecuencia", "Chapter 1: The frequency"), ("Capítulo 2: El equipo que no volvió", "Chapter 2: The team that never returned"), ("Capítulo 3: Lo que enterraron", "Chapter 3: What they buried"), ("Capítulo 4: Debajo de la isla", "Chapter 4: Beneath the island"), ("Capítulo 5: Última transmisión", "Chapter 5: Last transmission") };
    internal static string Titulo(Tipo t, int cap) =>
        cap > 0 && cap < _cap.Length ? T(_cap[cap].Item1, _cap[cap].Item2) : Tipo_(t);
    internal static string Titulo(Encargo e) =>
    Titulo(e.Tipo, e.Capitulo);

    internal static string Resumen(Encargo e) => e.Capitulo switch
    {
        1 => T("Un radio lleva días repitiendo el mismo mensaje en alguna parte de la isla. Encuéntralo, súbele la potencia y aguanta mientras transmite: el ruido va a traer compañía.", "A radio has been repeating the same message somewhere on the island for days. Find it, boost its power and hold on while it transmits: the noise will bring company."),
        2 => T("El mensaje era de un equipo de rescate que llegó antes que ustedes. Sus placas siguen donde cayeron, y lo que los atacó también.", "The message came from a rescue team that arrived before you. Their tags are still where they fell, and so is the thing that attacked them."),
        3 => T("En una de las mochilas había un cuaderno con pistas. El equipo enterró algo antes de morir y dejó escrito cómo encontrarlo.", "One of the backpacks held a notebook with clues. The team buried something before dying and wrote down how to find it."),
        4 => T("El cuaderno termina con la entrada de una cueva y una frase: «el aparato sigue encendido». Hay que bajar a apagarlo.", "The notebook ends with a cave entrance and one sentence: “the device is still on.” Someone has to go down and shut it off."),
        5 => T("Con las piezas de los cuatro capítulos se puede armar una señal que se escuche fuera de la isla. Limpien el sitio, enciéndanla y defiéndanla hasta el final.", "With the parts from all four chapters you can build a signal that reaches beyond the island. Clear the site, light it and defend it to the end."),
        _ => e.Tipo switch
        {
            Tipo.Cargamento => T("Un avión soltó una caja y nadie la recogió. Búscala en la zona marcada y trae lo que tenga adentro.", "A plane dropped a crate and nobody picked it up. Search the marked area and bring back what is inside."),
            Tipo.Caceria => T("Algo grande está rondando esa zona. Acaba con eso antes de que llegue a la base.", "Something big is roaming that area. Take it down before it reaches the base."),
            Tipo.Campamento => T("Levantaron un tótem para marcar territorio. Saca a los que lo cuidan y tumba el tótem.", "They raised a totem to mark their territory. Clear out the guards and tear the totem down."),
            Tipo.Baliza => T("Hay una baliza que todavía funciona. Enciéndela y defiéndela por oleadas: al final cae un suministro del cielo.", "There is a beacon that still works. Light it and defend it wave after wave: a supply crate drops from the sky at the end."),
            Tipo.Tesoro => T("Alguien escondió algo y dejó pistas. Cada pista lleva a la siguiente; la última dice dónde cavar.", "Someone hid something and left clues. Each clue leads to the next one, and the last one tells you where to dig."),
            Tipo.Cartografia => T("Hacen falta medidas del terreno. Pon una bandera en cada punto marcado y vuelve con los datos.", "We need measurements of the land. Plant a flag at each marked point and come back with the data."),
            Tipo.Encargo => T("En la base hace falta material. Tráelo al tablero; se puede entregar por partes y entre todos.", "The base needs materials. Bring them to the board; you can deliver in parts, and everyone can help."),
            Tipo.Caidos => T("Un grupo se perdió allá. Encuentra sus placas para que alguien sepa qué les pasó.", "A group got lost out there. Find their tags so someone knows what happened to them."),
            Tipo.Cueva => T("Un radio transmite desde el fondo de una cueva. Lleva luz, entra y recupera la grabación.", "A radio is transmitting from deep inside a cave. Bring a light, go in and recover the recording."),
            _ => ""
        }
    };

    internal static string Enemigo(byte q) =>
        q switch { 11 => T("Dedos", "Fingers"), 12 => "Carl", 14 => "Danny", 15 => "Billy", 16 => T("Máscara dorada", "Gold Mask"), 18 => T("Bebé", "Baby"), 19 => T("Gemelos", "Twins"), 28 or 29 => T("Caníbales", "Cannibals"), 30 => T("Caníbal gigante", "Giant cannibal"), 40 => "John", 41 => T("Caníbales sin cara", "Faceless cannibals"), 43 => T("Caníbales pintados", "Painted cannibals"), 50 => T("Brazos", "Armsy"), 58 => T("Piernas", "Legsy"), 59 => T("Hueco", "Holey"), _ => T("Mutantes", "Mutants") };
    internal static string Objeto(int id) => Modelos.Nombre(id);
    private static readonly (string, string)[] _r = { ("al este", "east"), ("al noreste", "northeast"), ("al norte", "north"), ("al noroeste", "northwest"), ("al oeste", "west"), ("al suroeste", "southwest"), ("al sur", "south"), ("al sureste", "southeast") };

    internal static string Rumbo(float dx, float dz)
    {
        var r = _r[((int)Math.Round(Math.Atan2(dz, dx) / (Math.PI / 4)) + 8) % 8];
        return T(r.Item1, r.Item2);
    }

    /// <summary>Lo que toca hacer ahora, en una frase.</summary>
    internal static string Paso(Encargo e, Etapa a)
    {
        if (a == null)
            return "";
        string donde = e.Lugar < Expe.M.Lugares.Count ? Expe.Nombre(e.Lugar) : "";
        int f = Math.Max(0, a.Meta - a.Lleva);
        switch (a.Que)
        {
            case Que.Ir:
                return a.Texto == 1
                ? (Comun.Idioma.Chino
                ? $"前往入口：{donde}"
                : T($"Ve a la entrada: {donde}", $"Go to the entrance: {donde}"))
                : (Comun.Idioma.Chino
                ? $"前往 {donde}"
                : T($"Ve a {donde}".Replace(" a el ", " al ").Replace(" a cerca ", " cerca "), $"Go to {donde}"));
            case Que.Buscar:
                if (a.Pista > 0 && a.Puntos.Count > 1)
                {
                    var p = a.Puntos[0];
                    var q = a.Puntos[1];
                    int d = (int)Math.Round(p.Dist(q.X, q.Z) / 5) * 5;
                    string r = Rumbo(q.X - p.X, q.Z - p.Z);
                    return a.Pista == 1
                    ? (Comun.Idioma.Chino
                    ? $"线索 1：从标记点向{r}走 {d} 米"
                    : T($"Pista 1: desde el punto marcado, camina {d} metros {r}", $"Clue 1: from the marked point, walk {d} meters {r}"))
                    : (Comun.Idioma.Chino
                    ? $"线索 {a.Pista}：从上一处向{r}走 {d} 米"
                    : T($"Pista {a.Pista}: desde donde estaba la anterior, camina {d} metros {r}", $"Clue {a.Pista}: from the last one, walk {d} meters {r}"));
                }
                return a.Cosa == Cosa.Radio
                ? T("Busca el radio en la zona marcada", "Search the marked area for the radio")
                : T("Busca la caja en la zona marcada", "Search the marked area for the crate");
            case Que.Usar:
                return a.Texto switch { 1 => T("Tumba el tótem", "Tear the totem down"), 2 => T("Enciende la baliza", "Light the beacon"), 3 => T("Abre el suministro", "Open the supply crate"), 4 => T("Cava donde está la marca", "Dig at the mark"), 5 => T("Recupera la grabación del radio", "Recover the recording from the radio"), 6 => T("Sube la potencia del radio", "Boost the radio"), _ => T("Abre la caja", "Open the crate") };
            case Que.Matar:
                return a.Texto switch
                {
                    2 => (Comun.Idioma.Chino
                ? $"干掉目标（剩余 {f}）"
                : T($"Acaba con la presa (faltan {f})", $"Take down the target ({f} left)")),
                    3 => (Comun.Idioma.Chino
                ? $"清除图腾守卫（剩余 {f}）"
                : T($"Saca a los que cuidan el tótem (faltan {f})", $"Clear out the totem guards ({f} left)")),
                    _ => (Comun.Idioma.Chino
                ? $"清除守卫（剩余 {f}）"
                : T($"Acaba con los que cuidan el lugar (faltan {f})", $"Clear out the guards ({f} left)"))
                };
            case Que.Defender:
                return (Comun.Idioma.Chino
                ? $"防守信号：第 {Math.Min(a.Lleva + 1, a.Meta)} / {a.Meta} 波"
                : T($"Defiende la señal: oleada {Math.Min(a.Lleva + 1, a.Meta)} de {a.Meta}", $"Defend the signal: wave {Math.Min(a.Lleva + 1, a.Meta)} of {a.Meta}"));
            case Que.Juntar:
                return a.Texto == 1
                ? (Comun.Idioma.Chino
                ? $"插上旗帜（{Etapa.Cuantos(a.Hechos)} / {a.Puntos.Count}）"
                : T($"Pon las banderas ({Etapa.Cuantos(a.Hechos)} de {a.Puntos.Count})", $"Plant the flags ({Etapa.Cuantos(a.Hechos)} of {a.Puntos.Count})"))
                : (Comun.Idioma.Chino
                ? $"寻找身份牌（{Etapa.Cuantos(a.Hechos)} / {a.Puntos.Count}）"
                : T($"Encuentra las placas ({Etapa.Cuantos(a.Hechos)} de {a.Puntos.Count})", $"Find the tags ({Etapa.Cuantos(a.Hechos)} of {a.Puntos.Count})"));
            case Que.Entregar:
                return (Comun.Idioma.Chino
                ? $"带到任务板：{Objeto(a.Item)}（{a.Lleva} / {a.Meta}）"
                : T($"Lleva al tablero: {Objeto(a.Item)} ({a.Lleva} de {a.Meta})", $"Bring to the board: {Objeto(a.Item)} ({a.Lleva} of {a.Meta})"));
            default: return T("Vuelve al tablero", "Return to the board");
        }
    }

    internal static string Tecla(Etapa a) =>
        a.Que == Que.Juntar
        ? a.Texto == 1 ? T("Sostén para poner la bandera", "Hold to plant the flag") : T("Sostén para recoger la placa", "Hold to take the tag")
        : a.Texto switch { 1 => T("Sostén para tumbar el tótem", "Hold to tear it down"), 2 => T("Sostén para encender la baliza", "Hold to light the beacon"), 3 => T("Sostén para abrir el suministro", "Hold to open the supply crate"), 4 => T("Sostén para cavar", "Hold to dig"), 5 => T("Sostén para recuperar la grabación", "Hold to recover the recording"), 6 => T("Sostén para subirle la potencia", "Hold to boost it"), _ => T("Sostén para abrir la caja", "Hold to open the crate") };

    internal static string Extras(Extra x)
    {
        var l = new List<string>();
        if ((x & Extra.Reloj) != 0)
            l.Add(T("contra el reloj", "timed"));
        if ((x & Extra.Elite) != 0)
            l.Add(T("con refuerzos", "reinforced"));
        if ((x & Extra.Emboscada) != 0)
            l.Add(T("emboscada al volver", "ambush on the way back"));
        if ((x & Extra.Doble) != 0)
            l.Add(T("doble botín", "double loot"));
        return string.Join(" · ", l);
    }

    private static readonly (string Es, string En, string QueEs, string QueEn)[] _t = { ("Pulmones", "Lungs", "Correr cansa menos: 15 % por nivel", "Running costs less stamina: 15% per level"), ("Piernas", "Legs", "Caminan y corren 4 % más rápido por nivel", "Walk and run 4% faster per level"), ("Estómago", "Stomach", "El hambre y la sed bajan 12 % más lento por nivel", "Hunger and thirst drop 12% slower per level"), ("Cuero", "Thick skin", "Reciben 6 % menos de daño por nivel", "Take 6% less damage per level"), ("Botín", "Loot", "20 % más premios por nivel, y uno extra", "20% more rewards per level, plus an extra one"), ("Guía", "Guide", "La zona de búsqueda es 20 % más pequeña por nivel", "Search areas are 20% smaller per level") };
    internal static string Talento(int i) =>
        T(_t[i].Es, _t[i].En);
    internal static string TalentoHace(int i) =>
    T(_t[i].QueEs, _t[i].QueEn);
    private static readonly (string, string)[] _rg = { ("Recién llegado", "Newcomer"), ("Rastreador", "Tracker"), ("Explorador", "Scout"), ("Guía", "Guide"), ("Rescatista", "Rescuer"), ("Cazador", "Hunter"), ("Veterano", "Veteran"), ("Capitán", "Captain"), ("Leyenda", "Legend"), ("Dueños de la isla", "Masters of the island") };

    internal static string Rango(int r)
    {
        var x = _rg[Math.Clamp(r, 1, 10) - 1];
        return T(x.Item1, x.Item2);
    }

    internal static readonly (string TEs, string TEn, string Es, string En)[] Guia = {
        ("El tablero", "The board", "Se construye con el libro de planos (hoja Expediciones). Ahí se aceptan los encargos, se entrega material, se compra y se mejoran los talentos.", "Build it with the blueprint book (Expeditions page). That is where you accept contracts, deliver materials, buy things and improve talents."),
        ("Los encargos", "Contracts", "Hasta dos a la vez, y cualquiera del grupo puede hacer cada paso. Las estrellas dicen qué tan lejos y difícil es. Cada día salen otros.", "Up to two at a time, and anyone in the group can do each step. Stars tell you how far and how hard it is. New ones come out every day."),
        ("La fama y las fichas", "Fame and tokens", "La fama sube el rango del grupo: abre encargos más difíciles, la tienda y la historia. Las fichas se gastan en la tienda, los talentos y la extracción.", "Fame raises the group's rank, which unlocks harder contracts, the shop and the story. Tokens pay for the shop, talents and extraction."),
        ("Los premios", "Rewards", "Al terminar, cada jugador conectado recibe su parte completa. Lo que no quepa en la mochila cae al suelo.", "When you finish, every connected player gets a full share. Whatever does not fit in the inventory drops to the ground."),
        ("Extracción", "Extraction", "Desde cualquier parte puedes pedir que te devuelvan al tablero por 3 fichas. Al terminar la historia es gratis. No sirve con enemigos encima.", "From anywhere, an extraction takes you back to the board for 3 tokens. It is free after finishing the story. It does not work with enemies on top of you."),
        ("La señal de socorro", "Distress signals", "No se alejen más de 60 metros mientras la defienden: si queda sola 40 segundos, se pierde.", "Do not go farther than 60 meters while defending it: if left alone for 40 seconds, it is lost."),
    };
}
