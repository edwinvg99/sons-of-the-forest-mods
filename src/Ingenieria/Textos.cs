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
        v switch { Var.Hora => (1, 0, 23), Var.Temperatura => (1, -30, 45), Var.Genera or Var.Gasta => (10, 0, 5000), Var.Cosas => (5, 0, 2700), _ => (5, 0, 100) };

    /// <summary>Lo que se lee en el cuaderno, debajo del dibujo.</summary>
    internal static string Corto(Tipo t) => t switch
    {
        Tipo.Generador => (Comun.Idioma.Chino
            ? $"燃烧木材，产生 {Motor.Gen:F0} W 电力。"
            : T($"Da {Motor.Gen:F0} W de corriente quemando leña.", $"Makes {Motor.Gen:F0} W of power by burning wood.")),
        Tipo.Eolico => (Comun.Idioma.Chino
            ? $"利用风力免费发电，最高 {Motor.Eol:F0} W。"
            : T($"Corriente gratis con viento, hasta {Motor.Eol:F0} W.", $"Free power from the wind, up to {Motor.Eol:F0} W.")),
        Tipo.Bateria => T("|Guarda la corriente que sobra para después.", "|Stores spare power for when it runs short."),
        Tipo.Transformador => T("Tus generadores y molinos rinden 15 % más.", "Your generators and turbines give 15% more."),
        Tipo.Fusibles => T("Si falta corriente, apaga lo menos importante.", "When power is short, cuts what matters least."),
        Tipo.Interruptor => T("Prende o apaga un grupo de aparatos a la vez.", "Turns a group of devices on or off at once."),
        Tipo.Controlador => T("Prende y apaga cosas solo, según tus reglas.", "Turns things on and off, following your rules."),
        Tipo.Computadora => T("Muestra la red eléctrica y las cámaras.", "Shows the power network and the cameras."),
        Tipo.Reflector => T("Alumbra lejos hacia el frente.", "Lights up far ahead."),
        Tipo.Sensor => T("Avisa si se acerca un enemigo o un jugador.", "Warns when an enemy or a player comes near."),
        Tipo.Sirena => T("Alarma: suena cuando el controlador lo manda.", "Alarm: sounds when the controller says so."),
        Tipo.Camara => T("Vigila un sitio. Se ve en el PC y el celular.", "Watch a spot from the computer or phone.", "监视一处，可在电脑或手机上查看。"),
        Tipo.CamaraPared => T("Cuelga de la pared. Zoom, nocturna, infrarroja.", "Hangs on a wall. Zoom, night, infrared.", "装在墙上，带变焦、夜视和红外。"),
        Tipo.CamaraMini => T("Pequeña, para interiores. Gasta la mitad.", "Small, for indoors. Uses half the power.", "小巧，适合室内，耗电减半。"),
        Tipo.Puerta => T("Se abre sola a los jugadores, no a enemigos.", "Opens for players, never for enemies."),
        Tipo.Cinta => T("Lleva cosas de una máquina o almacén a otro.", "Carries items between machines and storage."),
        Tipo.Almacen => (Comun.Idioma.Chino
            ? $"可存放 {Motor.CabeAlmacen} 件物品，可配合传送带。"
            : T($"Guarda {Motor.CabeAlmacen} objetos y trabaja con las cintas.", $"Holds {Motor.CabeAlmacen} items and works with belts.")),
        Tipo.Trituradora => T("Desarma aparatos viejos para sacarles piezas.", "Breaks rocks and scraps old devices for parts."),
        Tipo.Sierra => T("|Corta troncos en tablas y tablas en palos.", "|Cuts logs into planks and planks into sticks."),
        Tipo.Horno => T("Funde minerales, monedas y lonas con corriente.", "Smelts ores, coins and tarps using power."),
        Tipo.Ensambladora => T("|Fabrica flechas, cuerda, cinta, placas y más.", "|Makes arrows, rope, tape, circuits and more."),
        Tipo.Bobina => T("Lanza rayos a los enemigos a menos de 7 m.", "Defends your base: zaps enemies within 7 m."),
        Tipo.Taladro => T("Saca piedra sin parar, o mineral si hay veta.", "Digs up stone nonstop, or ore on a vein."),
        Tipo.Poste => T("Lleva la corriente por el aire hasta 14 m.", "Carries power overhead, up to 14 m."),
        Tipo.PosteDoble => T("Tres pares de líneas, como en la calle. 20 m.", "Three pairs of lines, street style. 20 m."),
        Tipo.PosteBajo => T("Poste delgado que cabe bajo techo. Llega a 9 m.", "Thin pole that fits indoors. Reaches 9 m."),
        Tipo.PosteBajoDoble => T("Dos líneas y cabe bajo techo. Llega a 14 m.", "Two lines, fits indoors. Reaches 14 m."),
        Tipo.Farol => T("Luz de calle. Se prende sola de noche.", "Street light. Turns on by itself at night."),
        Tipo.FarolBajo => T("Luz suave que cabe en cualquier rincón.", "Soft light that fits in any corner."),
        Tipo.CurvaD => T("Dobla la línea de cintas hacia la derecha.", "Turns your belt line to the right."),
        Tipo.CurvaI => T("Dobla la línea de cintas hacia la izquierda.", "Turns your belt line to the left."),
        Tipo.Clasificador => T("Recibe por cualquier lado y reparte.", "Takes from any side and splits the load."),
        Tipo.Estante or Tipo.Repisa or Tipo.Bodega => (Comun.Idioma.Chino
            ? $"可存放 {Motor.Tope(t)} 件物品：原木、石头等。"
            : T($"Guarda {Motor.Tope(t)} cosas: troncos, rocas y más.", $"Holds {Motor.Tope(t)} items: logs, rocks and more.")),
        Tipo.Palanca => T("Súbela o bájala: abre o corta lo de su color.", "Up or down: opens or cuts its own colour.", "推上或拉下：开启或切断同色设备。"),
        Tipo.Boton => T("Púlsalo y da paso unos segundos a su color.", "Press it to run its colour for a few seconds.", "按下后，同色设备运行几秒钟。"),
        Tipo.Compuerta => T("Sube y baja sobre la cinta para dejar pasar.", "Slides up and down to let belt items through.", "在传送带上升降，控制物品通过。"),
        _ => ""
    };

    internal static string Hace(Tipo t) => t switch
    {
        Tipo.Generador => (Comun.Idioma.Chino
            ? $"燃烧木棍、木板、原木或酒，产生 {Motor.Gen:F0} W。满箱约为 6 根原木，满负荷可用 {Motor.Lleno / 60:F0} 分钟，低负荷时接近三倍。"
            : T($"Da {Motor.Gen:F0} W quemando palos, tablas, troncos o licor. Lleno son unos 6 troncos y a toda marcha dura {Motor.Lleno / 60:F0} minutos; con poca carga, casi el triple.", $"Gives {Motor.Gen:F0} W by burning sticks, planks, logs or booze. A full tank is about 6 logs and lasts {Motor.Lleno / 60:F0} minutes at full load, almost three times that with little load.")),
        Tipo.Eolico => (Comun.Idioma.Chino
            ? $"微风时约 {Motor.DelViento(.2f):F0} W，最高 {Motor.Eol:F0} W。大风和飓风时达到最大。"
            : T($"Con brisa da unos {Motor.DelViento(.2f):F0} W y sube con el viento hasta {Motor.Eol:F0}. Con vendaval o huracán rinde al máximo.", $"About {Motor.DelViento(.2f):F0} W in a breeze, rising with the wind up to {Motor.Eol:F0}. Gales and hurricanes max it out.")),
        Tipo.Bateria => (Comun.Idioma.Chino
            ? $"储存剩余电力并在需要时释放，最高 {Motor.BatDa:F0} W。充电时损失五分之一。"
            : T($"Guarda lo que sobra y lo devuelve cuando falta, hasta {Motor.BatDa:F0} W a la vez. Al cargar se pierde una quinta parte.", $"Stores what is left over and gives it back when needed, up to {Motor.BatDa:F0} W at once. A fifth is lost while charging.")),
        Tipo.Transformador => T("Los generadores y molinos de la red dan 15 % más. Basta con uno.", "Generators and turbines on the network give 15% more. One is enough."),
        Tipo.Fusibles => T("Si no alcanza la corriente, apaga primero lo menos importante en vez de dejar todo a oscuras, y lo devuelve después.", "When power runs short, it cuts the least important things first instead of blacking everything out, then restores them."),
        Tipo.Interruptor => T("Corta de una vez todo lo de un tipo o de un grupo en esta red.", "Cuts everything of one kind or group on this network at once."),
        Tipo.Controlador => T("Aplica reglas: SI pasa algo, ENTONCES prende o apaga. Si dos se contradicen, gana la de más abajo.", "Runs rules: IF something happens, THEN turn on or off. When two disagree, the lower one wins."),
        Tipo.Computadora => T("Muestra toda la red y lo que ven las cámaras.", "Shows the whole network and what the cameras see."),
        Tipo.Reflector => T("Alumbra lejos hacia el frente.", "Lights far ahead."),
        Tipo.Sensor => T("Avisa al controlador si hay enemigos a 22 metros o jugadores a 6.", "Tells the controller when enemies are within 22 metres or players within 6."),
        Tipo.Sirena => T("Suena cuando el controlador lo ordena.", "Sounds when the controller says so."),
        Tipo.Camara or Tipo.CamaraPared or Tipo.CamaraMini => T("Se ve en la computadora de la misma red y en el celular. Tiene zoom y tres vistas; la nocturna y la infrarroja gastan más.", "Watched from a computer on the same network and from the phone. It has zoom and three views; night and infrared use more power.", "可在同一电网的电脑和手机上查看。带变焦和三种视图；夜视和红外耗电更多。"),
        Tipo.Puerta => T("Se abre sola cuando se acerca un jugador; a los enemigos no. Sin corriente se abre a mano.", "Opens by itself when a player comes near, never for enemies. Without power it opens by hand."),
        Tipo.Cinta => T("Lleva cosas de lo que tenga atrás a lo que tenga adelante. También saca y mete en los soportes de troncos, piedras y palos del juego.", "Carries things from what is behind it to what is ahead. It also takes from and fills the game's own log, stone and stick holders."),
        Tipo.Almacen => (Comun.Idioma.Chino
            ? $"最多存放 {Motor.CabeAlmacen} 件物品。传送带可以取出和放入。"
            : T($"Guarda hasta {Motor.CabeAlmacen} objetos. Las cintas sacan y meten.", $"Holds up to {Motor.CabeAlmacen} items. Belts take from it and fill it.")),
        Tipo.Trituradora => T("Parte piedras y desarma aparatos viejos.", "Breaks stones and scraps old devices."),
        Tipo.Sierra => T("Saca tablas de los troncos y palos de las tablas.", "Turns logs into planks and planks into sticks."),
        Tipo.Horno => T("Funde minerales y monedas.", "Smelts ores and coins."),
        Tipo.Ensambladora => T("Arma lo que se le elija si tiene los materiales.", "Builds whatever you pick when it has the materials."),
        Tipo.Bobina => T("Descarga a los enemigos a 7 metros.", "Shocks enemies within 7 metres."),
        Tipo.Taladro => T("Saca piedra del suelo sin parar. Sobre una veta saca su mineral.", "Pulls stone out of the ground nonstop. On a vein it brings up its ore."),
        Tipo.Poste or Tipo.PosteDoble or Tipo.PosteBajo or Tipo.PosteBajoDoble => (Comun.Idioma.Chino
            ? $"自动连接 {Motor.Alcance(t):F0} 米内的其他电线杆和 {Motor.AlPoste:F0} 米内的设备。不耗电。"
            : T($"Se une solo a otros postes hasta {Motor.Alcance(t):F0} metros y a los aparatos hasta {Motor.AlPoste:F0}. Entre dos distintos vale el que menos llega. No gasta corriente.", $"Links by itself to other poles up to {Motor.Alcance(t):F0} metres away and to devices within {Motor.AlPoste:F0}. Between two different ones, the shorter reach counts. Uses no power.")),
        Tipo.Farol or Tipo.FarolBajo => T("Luz para el patio y los caminos, con el tono que elijas. De día no gasta. Solo alumbran de verdad las más cercanas, para cuidar los FPS.", "Light for yards and paths, in the tone you pick. It uses nothing by day. Only the closest ones cast real light, to protect your FPS."),
        Tipo.CurvaD or Tipo.CurvaI => T("Une dos cintas en esquina. Al ponerla cerca del final de otra, encaja sola.", "Joins two belts at a corner. Place it near the end of another belt and it snaps on."),
        Tipo.Clasificador => T("Recibe por cualquier lado al que llegue una cinta y saca por los demás: sirve para juntar líneas o separarlas. Si eliges una cosa, esa sigue derecho y lo demás sale por los otros lados.", "It takes items from any side a belt reaches and sends them out the others, so it can join lines or split them. Pick one item and that one goes straight while the rest leaves by the other sides."),
        Tipo.Estante or Tipo.Repisa or Tipo.Bodega => (Comun.Idioma.Chino
            ? $"最多存放 {Motor.Tope(t)} 件物品，可以看到里面的东西。传送带可以取出和放入，也可以设为只接受一种物品。"
            : T($"Guarda hasta {Motor.Tope(t)} objetos y se ve lo que hay. Las cintas sacan y meten, y puedes hacer que reciba una sola cosa.", $"Holds up to {Motor.Tope(t)} items and shows what is inside. Belts take from it and fill it, and you can make it accept just one item.")),
        Tipo.Palanca => T("Maneja con la mano todo lo de su color: compuertas, cintas, máquinas o luces. Abajo corta siempre. Arriba da paso, y un almacén lleno todavía puede parar la línea.", "Runs everything of its colour by hand: gates, belts, machines or lights. Down always cuts. Up lets through, and a full storage can still stop the line.", "手动控制所有同色设备：闸门、传送带、机器或灯。向下始终切断；向上放行，但装满的存储仍可停止生产线。"),
        Tipo.Boton => T("Al pulsarlo da paso unos segundos a todo lo de su color y después corta solo. Las lucecitas muestran cuánto falta.", "Press it to run everything of its colour for a few seconds, then it cuts by itself. The small lights show the time left.", "按下后所有同色设备运行几秒，然后自动切断。小灯显示剩余时间。"),
        Tipo.Compuerta => T("Un pedazo de cinta con una lámina que sube y baja. Cerrada, las cosas esperan de este lado. La maneja la palanca o el botón de su color, o tu mano si no hay ninguno. También puedes elegir qué cosa deja pasar.", "A piece of belt with a plate that slides up and down. When closed, items wait on this side. The lever or button of its colour runs it, or your hand if there is none. You can also pick which item it lets through.", "带升降闸板的一段传送带。关闭时物品在此侧等待。由同色拉杆或按钮控制，没有则可手动操作。还可以选择放行哪种物品。"),
        _ => ""
    };
}
