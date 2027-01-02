# Extra Mat

**Español** · [English](README.en.md) · [← Todos los mods](../../README.md)

![Extra Mat](../../docs/img/ExtraMat/1_cover.jpg)

Extra Mat le da más espacio a la mochila para los **objetos de otros mods**. Cada objeto nuevo recibe su propio lugar, así los de dos mods distintos nunca quedan uno encima del otro.

**Es sobre todo para quienes crean mods.** Por sí solo no cambia nada: las mantas extra solo aparecen cuando tienes un mod que las usa.

## Si eres jugador

- Instálalo **cuando otro mod te lo pida**. No tienes que configurar nada.
- Las mantas se extienden junto a la mochila y solo ves las que tus mods necesitan.
- Desde la 1.5.0, lo que llevas va primero, junto por mod y sin huecos.
- Lleva el cursor abajo a la izquierda y la cámara lo sigue, para que alcances todos los objetos.
- **No** agrega espacio para los objetos propios del juego ni te deja cargar más cosas.

## Si creas mods

Los objetos nuevos suelen repartirse el poco espacio libre que queda en la mochila, y es fácil que dos mods elijan el mismo sitio. Con Extra Mat solo dices cuánto mide tu objeto:

```csharp
new ItemTools.ItemBuilder(prefab, item).AddInventoryItem();
ExtraMat.Mat.Reserve(item.Id, "YourModId", width: .30f, depth: .12f);
```

- Le busca un lugar libre, lo centra y lo endereza si no le pusiste un giro.
- El lugar no depende de qué mod cargó primero.
- Puedes **exigirlo o dejarlo opcional**. La guía explica las dos formas.
- Si tu objeto mide más de lo que pediste, el registro te avisa.
- Trabaja al abrir la mochila y luego se detiene, así que no gasta rendimiento mientras juegas.
- Cada manta tiene 8 x 3 casillas de 0,127 m. Lo probé hasta con cuatro mantas; el límite es seis.

El zip trae la **guía en inglés y en español** y el código de un pequeño **mod de ejemplo** que puedes copiar libremente. Los dos están en `Mods/ExtraMat`.

Puedes usar `ExtraMat.dll` desde tu mod sin costo. Por favor ponlo como dependencia y enlaza esta página en vez de incluir el archivo en tu descarga.

## Multijugador

Las mantas solo son visuales y no se envía nada por la red. Cada jugador que quiera verlas instala el mod. Que todos lo necesiten o no depende del mod que lo use. Todavía no lo he probado entre dos PC reales.

## Idiomas

Su página en el panel de F4 está en inglés, español y, desde la 1.4.0, chino (中文). La guía para quien hace mods está en inglés y en español.

## Panel de los mods (F4)

Desde la versión 1.1.0, todos mis mods comparten un solo panel. Pulsa `F4` y salen agrupados según para qué sirven, cada uno en su tarjeta con foto. Haz clic en la tarjeta para usar el mod, o en su engranaje para ver sus ajustes, sus teclas y su guía. Los ajustes son interruptores, barras y botones que se aplican al momento y se guardan solos. Puedes buscar, ponerle a cada mod su propia tecla y cambiar la del panel, que lo abre y lo cierra. Las teclas que chocan con el juego salen con borde rojo. Un interruptor arriba apaga o prende todos mis mods sin salir de la partida: lo que construiste y lo que llevas sigue guardado. Solo afecta a mis mods y en tu lado.

## Créditos

Mod de edwingg, hecho con ayuda de IA (Claude) y probado en el juego.

## Licencia

Copyright (c) 2026 edwingg. Todos los derechos reservados. Puedes usarlo, mostrarlo en videos y llamarlo desde tus propios mods; el mod de ejemplo se puede copiar. Por favor no lo resubas, no reutilices ni vendas su código, ni lo uses para entrenar modelos de IA. Mira `LICENSE.txt`.

Es un mod no oficial hecho por un fan, sin relación con Endnight Games.

Mis mods son gratis y lo seguirán siendo. Si quieres apoyarme: [patreon.com/c/edwin_gg](https://www.patreon.com/c/edwin_gg)
