// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
using System;
using static Comun.Idioma;
namespace ClimaExtremo;

internal static class Textos
{
    internal static string Nombre(Fenomeno f) =>
        f switch { Fenomeno.Tormenta => T("Tormenta eléctrica", "Thunderstorm"), Fenomeno.Huracan => T("Huracán", "Hurricane"), Fenomeno.Inundacion => T("Inundación", "Flood"), Fenomeno.Sequia => T("Sequía", "Drought"), Fenomeno.Ventisca => T("Nevada extrema", "Blizzard"), Fenomeno.Niebla => T("Niebla densa", "Dense fog"), Fenomeno.Vendaval => T("Vientos fuertes", "Gale"), _ => T("Calma", "Calm") };
    internal static string Fuerza(int f) =>
        f switch { 1 => T("fuerza leve", "mild"), 2 => T("fuerza alta", "strong"), _ => T("fuerza extrema", "extreme") };

    internal static string Hace(Fenomeno f) => f switch
    {
        Fenomeno.Tormenta => T("Caen rayos de verdad: tumban árboles, queman hierba y hieren a quien esté a menos de seis metros.", "Real lightning: it fells trees, burns brush and hurts anyone within six metres."),
        Fenomeno.Huracan => T("El viento tumba árboles, daña la base, arrastra lo que está suelto y te empuja. Sube el mar. A la mitad pasa el ojo: una calma corta antes de lo peor.", "The wind fells trees, damages your base, drags loose things and pushes you around. The sea rises. Halfway through comes the eye: a short calm before the worst."),
        Fenomeno.Inundacion => T("Llueve sin parar. El mar sube varios metros y los lagos se desbordan. Lo que esté en la orilla queda bajo el agua hasta que baje.", "It rains non-stop. The sea rises several metres and lakes overflow. Whatever is on the shore stays under water until it recedes."),
        Fenomeno.Sequia => T("No cae una gota. Da más sed, los cultivos se secan más rápido y la hierba se prende sola.", "Not a drop of rain. You get thirstier, crops dry out faster and brush catches fire on its own."),
        Fenomeno.Ventisca => T("La nieve baja hasta la costa. Hace muchísimo frío, se camina despacio y no se ve casi nada.", "Snow reaches the coast. It is bitterly cold, walking is slow and you can barely see."),
        Fenomeno.Niebla => T("Se ve a pocos metros. Es fácil perderse y muy fácil toparse con alguien.", "You can only see a few metres. Easy to get lost, and very easy to run into someone."),
        Fenomeno.Vendaval => T("Ráfagas que empujan, tumban algún árbol y apagan fogatas al aire libre.", "Gusts that push you, bring down a tree or two and put out open fires."),
        _ => ""
    };

    internal static string Consejo(Fenomeno f) => f switch
    {
        Fenomeno.Tormenta => T("Métete bajo techo. Un pararrayos cuida 45 metros a la redonda.", "Get under a roof. A lightning rod covers 45 metres around it."),
        Fenomeno.Huracan => T("Entra a la casa o a una cueva, o agáchate para resistir. Aléjate de los árboles. No salgas en el ojo: vuelve.", "Get inside or into a cave, or crouch to resist. Stay away from trees. Do not go out during the eye: it comes back."),
        Fenomeno.Inundacion => T("Sube lo que tengas en la orilla y quédate en lo alto.", "Move your things off the shore and stay on high ground."),
        Fenomeno.Sequia => T("Guarda agua y riega más. No dejes hierba alta junto a la casa.", "Store water and irrigate more. Do not leave tall brush next to the house."),
        Fenomeno.Ventisca => T("Fuego, techo y ropa abrigada. No te alejes de la base.", "Fire, a roof and warm clothes. Do not stray from the base."),
        Fenomeno.Niebla => T("Muévete con el GPS y lleva luz.", "Use the GPS and carry a light."),
        Fenomeno.Vendaval => T("Camina lejos de los árboles y prende el fuego bajo techo.", "Walk away from trees and light your fire under a roof."),
        _ => ""
    };

    /// <summary>Lo que se nota sin estación, poco antes.</summary>
    internal static string Senal(Fenomeno f) =>
        f switch { Fenomeno.Tormenta => T("El aire se siente cargado.", "The air feels charged."), Fenomeno.Huracan => T("Los pájaros se callaron.", "The birds have gone quiet."), Fenomeno.Inundacion => T("El mar está sonando distinto.", "The sea sounds different."), Fenomeno.Sequia => T("Hace días que el suelo cruje.", "The ground has been cracking for days."), Fenomeno.Ventisca => T("El frío está bajando de la montaña.", "The cold is coming down the mountain."), Fenomeno.Niebla => T("Todo está húmedo y muy quieto.", "Everything is damp and very still."), Fenomeno.Vendaval => T("Las copas de los árboles empezaron a moverse.", "The treetops have started to move."), _ => "" };
    internal static string Avisa(Fenomeno f, Fase v) =>
        v switch { Fase.Empieza => T("Está empezando", "It is starting"), Fase.Fuerte => T("En su punto más fuerte", "At its strongest"), Fase.Ojo => T("Es el ojo: esto no ha terminado", "This is the eye: it is not over"), Fase.Termina => T("Ya está pasando", "It is passing"), Fase.Paso => T("Ya pasó", "It is over"), _ => "" };

    internal static string Falta(double h) =>
        h < 1 ? T("en menos de una hora", "in under an hour")
        : h < 24 ? (Comun.Idioma.Chino
        ? $"{Math.Round(h)} 小时后"
        : T($"en {Math.Round(h)} {(Math.Round(h) == 1 ? "hora" : "horas")}", $"in {Math.Round(h)} {(Math.Round(h) == 1 ? "hour" : "hours")}"))
        : h < 36 ? T("en un día", "in a day")
        : (Comun.Idioma.Chino
        ? $"{Math.Round(h / 24)} 天后"
        : T($"en {Math.Round(h / 24)} días", $"in {Math.Round(h / 24)} days"));

    internal static string Dura(double h) =>
        h < 24
        ? (Comun.Idioma.Chino
        ? $"约 {Math.Round(h)} 小时"
        : T($"unas {Math.Round(h)} horas", $"about {Math.Round(h)} hours"))
        : (Comun.Idioma.Chino
        ? $"约 {Math.Round(h / 24)} 天"
        : T($"unos {Math.Round(h / 24)} días", $"about {Math.Round(h / 24)} days"));
}
