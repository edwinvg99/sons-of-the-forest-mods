# Extra Mat: guide for modders

*Versión en español más abajo.*

Extra Mat adds mats to the backpack for items from mods. Your mod asks for a spot, and the mat picks a free one, so items of different mods never overlap. Players only see as many mats as their mods need. The tests cover up to four mats; the limit is six.

## Use it

1. Add `ExtraMat.dll` as a reference in your project.
2. Add `"dependencies": [ "ExtraMat" ]` to your `manifest.json`.
3. Add your item to the backpack as usual, then ask for its spot:

```csharp
new ItemTools.ItemBuilder(prefab, item).AddInventoryItem();
ExtraMat.Mat.Reserve(item.Id, "YourModId", width: .30f, depth: .12f);
```

Width goes from left to right and depth from front to back, in meters, as the item lies in the backpack.

Do this when the `Game` scene loads, before the save is read, so saved amounts are kept. See `ejemplo/ExtraMatExample.cs` for a full mod.

## Make it optional

If you don't want to require Extra Mat, skip steps 1 and 2 and call it only when it is installed:

```csharp
System.AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(a => a.GetName().Name == "ExtraMat")
    ?.GetType("ExtraMat.Mat")?.GetMethod("Reserve")
    ?.Invoke(null, new object[] { item.Id, "YourModId", .30f, .12f });
```

Without Extra Mat, your item stays where your mod put it, so choose a place the game camera can reach with the mouse.

## Good to know

- **Size:** spots are 0.127 m squares and one mat has 8 x 3. If your item is bigger than the spot you asked for, the log says so.
- **Height and rotation:** they stay as you set them. If you never touch the rotation of an item made with `ItemBuilder`, the mat straightens it.
- **View:** the game camera cannot see that far down, so the mat moves it when the cursor goes to the lower left. Your mod does not need to do anything.
- **Ids:** items of the base game are rejected. If two mods use the same item id, only the first one gets a spot.
- **Order:** spots do not depend on load order. They can move when the player adds or removes a mod.
- **Multiplayer:** the mat is only visual and nothing is sent over the network.

| Method | What it does |
|---|---|
| `Reserve(itemId, modId, width, depth)` | Asks for a spot. Returns `false` if the request is not valid. |
| `Release(itemId)` | Gives the spot back. |
| `TryGetSpot(itemId, out position)` | Position of the spot, relative to the inventory. |

---

# Manta extra: guía para creadores

La manta extra agrega mantas a la mochila para objetos de mods. Tu mod pide una casilla y la manta le busca una libre, así los objetos de dos mods nunca se pisan. El jugador solo ve las mantas que hacen falta. Está probada con cuatro mantas; el límite es seis.

1. Agrega `ExtraMat.dll` como referencia de tu proyecto.
2. Pon `"dependencies": [ "ExtraMat" ]` en tu `manifest.json`.
3. Agrega tu objeto a la mochila como siempre y pide su casilla con `ExtraMat.Mat.Reserve`, con el ancho y el fondo en metros.

Hazlo al cargar la escena `Game`, antes de que se lea la partida. En `ejemplo/ExtraMatExample.cs` hay un mod completo, y arriba está el código para usarla sin volverla obligatoria.

- **Tamaño:** cada casilla mide 0,127 m y una manta tiene 8 x 3. Si tu objeto mide más de lo que pediste, el registro lo avisa.
- **Altura y giro:** se respetan los tuyos. Si no tocas el giro de un objeto hecho con `ItemBuilder`, la manta lo endereza.
- **Vista:** la cámara del juego no baja tanto, así que la manta la mueve cuando el cursor va abajo a la izquierda. Tu mod no tiene que hacer nada.
- **Orden:** el lugar no depende de qué mod cargó primero, pero puede cambiar al poner o quitar un mod.
- **Cooperativo:** la manta solo es visual y no envía nada por la red.
