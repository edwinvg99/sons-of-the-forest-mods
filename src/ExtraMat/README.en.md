# Extra Mat

[Español](README.md) · **English** · [← All mods](../../README.en.md)

![Extra Mat](../../docs/img/ExtraMat/1_cover.jpg)

Extra Mat adds more room to the backpack for **items from other mods**. Each modded item gets its own spot, so items from different mods never end up on top of each other.

**This one is mainly for modders.** On its own it changes nothing: the extra mats only appear when you have a mod that uses them.

## If you are a player

- Install it **when another mod asks for it**. You don't have to set anything up.
- The mats roll out next to the backpack, and you only see as many as your mods need.
- Since 1.5.0, what you carry comes first, grouped by mod and without gaps.
- Move the cursor to the lower left and the camera follows, so you can reach every item.
- It does **not** add slots for the game's own items and does **not** let you carry more.

## If you make mods

New items usually have to share the little free space left in the backpack, and two mods can easily pick the same place. With Extra Mat you only say how big your item is:

```csharp
new ItemTools.ItemBuilder(prefab, item).AddInventoryItem();
ExtraMat.Mat.Reserve(item.Id, "YourModId", width: .30f, depth: .12f);
```

- It finds a free spot, centers your item and straightens it if you never set a rotation.
- Spots don't depend on load order.
- You can **require it or make it optional**. Both ways are explained in the guide.
- If your item is bigger than the spot you asked for, the log tells you.
- It works while the backpack is open and then stops, so it doesn't cost performance while you play.
- Each mat has 8 x 3 spots of 0.127 m. I tested it with up to four mats; the limit is six.

The zip includes the **guide in English and Spanish** and the source of a small **example mod** that you are free to copy. Both are in `Mods/ExtraMat`.

You can reference `ExtraMat.dll` from your mod for free. Please list it as a dependency and link to this page instead of including the file in your download.

## Multiplayer

The mats are only visual and nothing is sent over the network. Each player who wants to see them installs the mod. Whether everyone needs it depends on the mod that uses it. I haven't tested it between two real PCs yet.

## Languages

The F4 panel page is in English, Spanish and, since 1.4.0, Chinese (中文). The guide for modders is in English and Spanish.

## Mod panel (F4)

Since version 1.1.0, all my mods share one panel. Press `F4` to see them grouped by what they do, each on its own card with a photo. Click a card to use the mod, or its gear for its settings, keys and in-game guide. Settings are switches, sliders and buttons that apply right away and save themselves. You can search, give each mod its own key, and change the panel key, which opens and closes it. Keys that clash with the game show a red border. One switch at the top turns all my mods off or back on without leaving the game: what you built and carry stays saved. It only affects my mods, on your side.

## Credits

Mod by edwingg, made with the help of AI (Claude) and tested in game.

## License

Copyright (c) 2026 edwingg. All rights reserved. Free to use, to show in videos and to call from your own mods; the example mod is free to copy. Please do not re-upload it, reuse or sell its code, or use it to train AI models. See `LICENSE.txt`.

This is an unofficial fan-made mod, not affiliated with Endnight Games.

My mods are free and will stay free. If you'd like to support me: [patreon.com/c/edwin_gg](https://www.patreon.com/c/edwin_gg)
