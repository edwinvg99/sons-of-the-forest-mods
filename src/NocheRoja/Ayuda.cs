// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
// La guía de Noche roja: la luna, las tumbas, los jefes y los encantos.
using System;
using System.Linq;
using Comun;
using static Comun.Idioma;
namespace NocheRoja;

internal static class Ayuda
{
    private static readonly Jefe[] _jefes = Enum.GetValues(typeof(Jefe)).Cast<Jefe>().Where(j => j != Jefe.Nadie).ToArray();

    internal static void Crear()
    {
        Accesos_();
        Manual.Crear("NocheRoja", () => T("Noche roja", "Blood Moon"), () => new[] { T("La luna roja", "The blood moon"), T("Tumbas", "Graves"), T("Jefes", "Bosses"), T("Encantar armas", "Enchanting weapons"), T("Gastar almas", "Spending souls") }, Arma);
    }

    private static void Accesos_()
    {
        Accesos.Crear("NocheRoja", "diario", () => T("Diario de la noche roja", "Blood Moon journal"), () => Ventana.Abrir(), Config.Tecla, UnityEngine.KeyCode.F7, UnityEngine.KeyCode.None);
        Ajustes.Acciones("NocheRoja", "luna", () => T("La luna roja", "The blood moon"), b =>
        {
            bool va = Juego.Activo && Juego.M.ConNoches || Juego.Activo && !Juego.Mando && Juego.M.Proxima >= 0, pelea = Juego.Noche != null, esta = Juego.Activo && Juego.EsEstaNoche;
            b.Boton(T("Que salga esta noche", "Bring it tonight"), () => Juego.Pedir(Pide.Llamar, 0, null), va && !pelea && !esta, esta && !pelea);
            b.Boton(T("Que empiece ya", "Start it now"), Juego.EmpezarYa, va && !pelea && Juego.Mando, pelea, T("¿Seguro? Pasa a ser de noche", "Sure? It becomes night"));
            b.Boton(T("Que amanezca ya", "Bring the dawn"), Juego.Amanecer, pelea && Juego.Mando, false, T("¿Seguro? Se pierde el cofre", "Sure? You lose the chest"));
        }, Estado);
        Accesos.Crear("NocheRoja", "usar", () => T("Usar tumbas, cofres y el altar", "Use graves, chests and the altar"), null, Config.TeclaUsar, UnityEngine.KeyCode.E, UnityEngine.KeyCode.E, aqui: true);
        Flechas_();
        ParaQue.Crear("NocheRoja", id => Juego.Activo && Mochila.Es(id) ? (0, Mochila.Renglones()) : (0, null));
    }

    private static void Flechas_() =>
        Accesos.Crear("NocheRoja", "flecha", () => T("Cambiar de flecha hechizada", "Switch enchanted arrow"), null, Config.TeclaFlecha, UnityEngine.KeyCode.CapsLock, UnityEngine.KeyCode.CapsLock, aqui: true);

    private static string Estado()
    {
        if (!Juego.Activo)
            return null;
        if (Juego.Noche != null)
            return T("La luna está roja ahora mismo.", "The moon is red right now.");
        if (Juego.M.Proxima < 0)
            return !Tropas.SeSuelen()
            ? T("Esta partida no tiene enemigos, y sin ellos no hay noches rojas.", "This world has no enemies, so there are no blood moons.")
            : T("Están apagadas: préndelas abajo, en «Noches rojas».", "They are off: turn them on below, under “Blood moons”.");
        if (Juego.EsEstaNoche)
            return T("Sale esta noche, a las 8:30.", "It rises tonight, at 8:30 PM.");
        int q = Juego.Faltan;
        string s = q == 1
        ? T("Sale mañana en la noche.", "It rises tomorrow night.")
        : (Comun.Idioma.Chino ? $"还有 {q} 个夜晚。" : T($"Faltan {q} noches.", $"{q} nights to go."));
        return Juego.Mando
        ? s
        : s + T(" Empezarla ya solo lo puede hacer quien aloja.", " Only the host can start it right away.");
    }

    private static void Arma(int i, Hojas p)
    {
        string k = p.E(Config.Tecla.Value);
        switch (i)
        {
            case 0:
                p.P(T("Diario", "Journal"), T("La próxima luna, las tumbas y tus armas encantadas.", "The next moon, the graves and your enchanted weapons."), 0, k);
                p.P(T("Qué pasa", "What happens"), T("Cada tantos días sale una luna roja y atacan por oleadas donde estén reunidos. En la última sale un jefe.", "Every few days a blood moon rises and waves attack wherever you are gathered. A boss comes in the last one."));
                p.P(T("Si ganan", "If you win"), T("Sale un cofre al lado de ustedes, con una parte para cada jugador. Cada noche ganada hace la siguiente más dura y su cofre mejor.", "A chest appears next to you, with a share for each player. Every night you win makes the next one harder and its chest better."));
                p.P(T("Los últimos de cada oleada", "The last ones in a wave"), T("Cuando quedan pocos, una calavera roja muestra dónde está cada uno, y vienen más rápido. El que no logra llegar se va solo.", "When few are left, a red skull shows where each one is, and they come faster. One that cannot reach you leaves on its own."));
                p.P(T("La luna gigante", "The giant moon"), T("Sale roja y enorme sobre los árboles mientras dura la noche roja. Se apaga en los ajustes, con «Luna gigante».", "It rises red and huge over the trees while the blood moon lasts. Turn it off in the settings, with \"Giant moon\"."));
                p.P(T("Si amanece antes", "If the sun rises first"), T("Los enemigos se queman, pero no hay cofre.", "The enemies burn, but there is no chest."));
                p.P(T("Adelantarla", "Calling it early"), T("En el diario, hoja «La luna», se puede llamar para esta noche.", "In the journal, on the moon page, you can call it for tonight."), 0, k);
                p.P(T("Necesita enemigos", "It needs enemies"), T("En partidas sin enemigos no hay lunas ni tumbas.", "In games without enemies there are no moons or graves."));
                break;
            case 1:
                for (int c = 1; c <= 3; c++)
                    p.P(Textos.Tumba(c), new string('☠', c) + "  " + Textos.Botin(c) + ".");
                p.P(T("Saquearla", "Raiding it"), T("Sostén la tecla junto a la tumba. Salen enemigos y, si los vencen, el cofre.", "Hold the key next to the grave. Enemies come out and, if you beat them, so does the chest."), 0, p.E(Config.TeclaUsar.Value));
                p.P(T("Si te alejas", "If you leave"), T("La pelea se cancela y la tumba vuelve a dormir.", "The fight is cancelled and the grave goes back to sleep."));
                p.P(T("Encontrarlas", "Finding them"), T("El diario dice hacia dónde está cada una y la puede marcar.", "The journal tells you where each one is and can mark it."), 0, k);
                break;
            case 2:
                p.P(T("Círculos en el suelo", "Circles on the ground"), T("El aro rojo a rayas avisa: sal antes de que se llene. Si te quemas o te envenenas, se ponen rojos los bordes de la pantalla.", "The striped red ring is a warning: get out before it fills. When you are burned or poisoned, the edges of the screen turn red."));
                foreach (var j in _jefes)
                    p.P(Textos.De(j), Textos.Poder(j) + (Comun.Idioma.Chino
                    ? $" 掉落：{Textos.Reliquia(j)}，用于{Textos.De(Motor.De(j))}附魔。"
                    : T($" Deja: {Textos.Reliquia(j)}, para el encanto de {Textos.De(Motor.De(j)).ToLower()}.", $" Drops: {Textos.Reliquia(j)}, for the {Textos.De(Motor.De(j)).ToLower()} enchantment.")));
                break;
            case 3:
                p.P(T("Altar de sangre", "Blood altar"), T("Aquí se encantan las armas. Está en el libro de planos, pestañas azules y moradas del final.", "This is where weapons are enchanted. In the blueprint book, blue and purple tabs at the end."), 0, null, -1, ManualPlanos.Cuesta(Obra.Id));
                p.P(Comun.Mover.Titulo, Comun.Mover.Texto);
                p.P(T("Qué cuesta", "What it costs"), string.Join("   ", Enumerable.Range(1, 3).Select(n =>
                {
                    var c = Motor.Cuesta(n);
                    return (Comun.Idioma.Chino
    ? $"{n} 级：{c.Almas} 灵魂和 {c.Reliquias} 个圣物。"
    : T($"Nivel {n}: {c.Almas} almas y {c.Reliquias} {(c.Reliquias == 1 ? "reliquia" : "reliquias")}.", $"Level {n}: {c.Almas} souls and {c.Reliquias} {(c.Reliquias == 1 ? "relic" : "relics")}."));
                })) + " " + T("Las almas salen de los enemigos de estas peleas y las reliquias, de los jefes.", "Souls come from the enemies in these fights, and relics from the bosses."));
                foreach (var j in _jefes)
                {
                    var x = Motor.De(j);
                    p.P(Textos.De(x), string.Join("   ", Enumerable.Range(1, 3).Select(n => $"{n}: {Textos.Hace(x, n)}.")) + (Comun.Idioma.Chino
                    ? $" 使用{Textos.Reliquia(j)}圣物。"
                    : T($" Usa la reliquia {Textos.Reliquia(j)}.", $" Uses the {Textos.Reliquia(j)} relic.")));
                }
                break;
            default:
                p.P(T("Reforzar un arma", "Reinforcing a weapon"), string.Join("   ", Enumerable.Range(1, Motor.Refuerzos).Select(n => (Comun.Idioma.Chino
                    ? $"{n} 级：花费 {Motor.CuestaRefuerzo(n)} 灵魂，伤害 +{(Motor.Refuerzo(n) - 1) * 100:0}%。"
                    : T($"Nivel {n}: +{(Motor.Refuerzo(n) - 1) * 100:0} % de daño por {Motor.CuestaRefuerzo(n)} almas.", $"Level {n}: +{(Motor.Refuerzo(n) - 1) * 100:0}% damage for {Motor.CuestaRefuerzo(n)} souls.")))) + " " + T("Solo gasta almas y se suma al encanto. Se hace en la hoja «Armas», junto al altar.", "It only uses souls and stacks with the enchantment. Do it on the Weapons page, next to the altar."), 0, k);
                p.P(T("Flechas hechizadas", "Enchanted arrows"), T("En la hoja «Flechas» del altar se preparan de a diez y solo gastan almas. Con el arco o la ballesta en la mano, esta tecla cambia de poder. Se gasta el poder, no la flecha: la recoges y la vuelves a usar.", "On the altar's Arrows page you prepare them ten at a time, for souls only. With a bow or the crossbow in hand, this key switches power. The power is spent, not the arrow: pick it up and use it again."), 0, p.E(Config.TeclaFlecha.Value));
                p.P(T("Cambiar almas por reliquias", "Trading souls for relics"), (Comun.Idioma.Chino
                    ? $"在商店页，{Motor.PrecioReliquia} 灵魂可购买你选择的圣物。"
                    : T($"En la hoja «Tienda», {Motor.PrecioReliquia} almas dan la reliquia que elijas.", $"On the Shop page, {Motor.PrecioReliquia} souls buy the relic you choose.")), 0, k);
                p.P(T("Comprar cosas", "Buying supplies"), T("Hay munición, medicinas, explosivos y materiales. Solo se vende lo que te cabe en la mochila.", "Ammo, medicine, explosives and materials. It only sells what fits in your backpack."));
                foreach (var a in Motor.Tienda)
                    if (Juego.Existe(a.Id))
                        p.P($"{Modelos.Nombre(a.Id)} ×{a.N}", (Comun.Idioma.Chino ? $"{a.Precio} 灵魂。" : T($"{a.Precio} almas.", $"{a.Precio} souls.")), a.Id);
                break;
        }
    }
}
