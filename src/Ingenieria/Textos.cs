// Copyright (c) 2026 edwingg. Todos los derechos reservados / All rights reserved.
using System;
using static Comun.Idioma;
namespace Ingenieria;

internal static class Textos
{
    internal static string De(Marcha m) =>
        m switch { Marcha.Andando => T("Funcionando", "Running"), Marcha.SinCorriente => T("Sin corriente", "No power"), Marcha.Apagado => T("Apagado", "Off"), Marcha.SinMaterial => T("Esperando material", "Waiting for material"), Marcha.Lleno => T("Salida llena", "Output full"), Marcha.SinCombustible => T("Sin leña", "Out of fuel"), Marcha.SinReceta => T("Falta elegir qué hace", "Pick what to make"), _ => T("Listo", "Ready") };
    internal static string De(Dest d) =>
        d switch { Dest.Luces => T("luces", "lights"), Dest.Reflectores => T("reflectores", "floodlights"), Dest.Bombas => T("bombas", "pumps"), Dest.Aspersores => T("aspersores", "sprinklers"), Dest.Sirenas => T("sirenas", "sirens"), Dest.Puertas => T("puertas", "doors"), Dest.Cintas => T("cintas", "belts"), Dest.Maquinas => T("máquinas", "machines"), Dest.Generadores => T("generadores", "generators"), Dest.Bobinas => T("bobinas", "coils"), Dest.Otros => T("otros aparatos", "other devices"), _ => T("grupo ", "group ") + (char)('A' + (d - Dest.GrupoA)) };

    internal static string Accion(Dest d, bool si) =>
        d == Dest.Puertas ? si ? T("abrir", "open") : T("cerrar", "close")
        : d == Dest.Sirenas ? si ? T("sonar", "sound") : T("callar", "silence")
        : si ? T("prender", "turn on")
        : T("apagar", "turn off");

    internal static string De(Var v) =>
        v switch { Var.Bateria => T("batería", "battery"), Var.Noche => T("noche", "night"), Var.Hora => T("hora", "hour"), Var.Enemigo => T("enemigo cerca", "enemy near"), Var.Jugador => T("jugador cerca", "player near"), Var.Lluvia => T("lluvia", "rain"), Var.Viento => T("viento", "wind"), Var.Temperatura => T("temperatura", "temperature"), Var.Genera => T("corriente que entra", "power in"), Var.Gasta => T("corriente que se gasta", "power used"), Var.Deposito => T("depósito", "water tank"), _ => T("cantidad de", "amount of") };
    internal static string Unidad(Var v) =>
        v switch { Var.Bateria or Var.Viento or Var.Deposito => "%", Var.Hora => ":00", Var.Temperatura => "°C", Var.Genera or Var.Gasta => " W", _ => "" };
    internal static (int Paso, int Min, int Max) Pasos(Var v) =>
        v switch { Var.Hora => (1, 0, 23), Var.Temperatura => (1, -30, 45), Var.Genera or Var.Gasta => (10, 0, 5000), Var.Cosas => (5, 0, 600), _ => (5, 0, 100) };

    internal static string Hace(Tipo t) => t switch
    {
        Tipo.Generador => T("Da 400 W quemando palos, tablas, troncos o licor. Gasta menos si se le pide poco.", "Gives 400 W by burning sticks, planks, logs or booze. Uses less when little is asked of it."),
        Tipo.Eolico => T("Da hasta 150 W según el viento. Con vendaval o huracán rinde al máximo.", "Gives up to 150 W depending on the wind. Gales and hurricanes max it out."),
        Tipo.Bateria => T("Guarda lo que sobra y lo devuelve cuando falta, hasta 200 W a la vez.", "Stores what is left over and gives it back when needed, up to 200 W at once."),
        Tipo.Transformador => T("Los generadores y molinos de la red dan 25 % más. Basta con uno.", "Generators and turbines on the network give 25% more. One is enough."),
        Tipo.Fusibles => T("Si no alcanza la corriente, apaga primero lo menos importante en vez de dejar todo a oscuras, y lo devuelve después.", "When power runs short, it cuts the least important things first instead of blacking everything out, then restores them."),
        Tipo.Interruptor => T("Corta de una vez todo lo de un tipo o de un grupo en esta red.", "Cuts everything of one kind or group on this network at once."),
        Tipo.Controlador => T("Aplica reglas: SI pasa algo, ENTONCES prende o apaga. Si dos se contradicen, gana la de más abajo.", "Runs rules: IF something happens, THEN turn on or off. When two disagree, the lower one wins."),
        Tipo.Computadora => T("Muestra toda la red y lo que ven las cámaras.", "Shows the whole network and what the cameras see."),
        Tipo.Reflector => T("Alumbra lejos hacia el frente.", "Lights far ahead."),
        Tipo.Sensor => T("Avisa al controlador si hay enemigos a 22 metros o jugadores a 6.", "Tells the controller when enemies are within 22 metres or players within 6."),
        Tipo.Sirena => T("Suena cuando el controlador lo ordena.", "Sounds when the controller says so."),
        Tipo.Camara => T("Se ve desde la computadora de la misma red.", "Watched from a computer on the same network."),
        Tipo.Puerta => T("Se abre sola cuando se acerca un jugador; a los enemigos no. Sin corriente se abre a mano.", "Opens by itself when a player comes near, never for enemies. Without power it opens by hand."),
        Tipo.Cinta => T("Lleva cosas de lo que tenga atrás a lo que tenga adelante. Puede llevar solo una clase.", "Carries things from what is behind it to what is ahead. It can carry just one kind."),
        Tipo.Almacen => T("Guarda hasta 600 objetos. Las cintas sacan y meten.", "Holds up to 600 items. Belts take from it and fill it."),
        Tipo.Trituradora => T("Parte piedras y desarma aparatos viejos.", "Breaks stones and scraps old devices."),
        Tipo.Sierra => T("Saca tablas de los troncos y palos de las tablas.", "Turns logs into planks and planks into sticks."),
        Tipo.Horno => T("Funde minerales y monedas.", "Smelts ores and coins."),
        Tipo.Ensambladora => T("Arma lo que se le elija si tiene los materiales.", "Builds whatever you pick when it has the materials."),
        Tipo.Bobina => T("Descarga a los enemigos a 7 metros.", "Shocks enemies within 7 metres."),
        Tipo.Taladro => T("Saca piedra del suelo sin parar. Sobre una veta saca su mineral.", "Pulls stone out of the ground nonstop. On a vein it brings up its ore."),
        _ => ""
    };
}
