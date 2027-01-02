# Ground Mist

[Español](README.md) · **English** · [← All mods](../../README.en.md)

![Ground Mist](../../docs/img/GroundMist/1_cover.jpg)

A low mist that hugs the ground, drifts with the wind and opens up when something moves through it. Walk, run, jump or swing an axe and it swirls around you. A rabbit leaves a trail. A gull skims over it and draws ripples.

## What it does

- **It reacts to everything that moves.** Players, animals, enemies and Kelvin part the mist as they pass. Jumps push it outwards and weapon swings cut through it.
- **It moves with the wind**, in shreds and gusts, and it is never still.
- **It takes the light around it.** Pale by day, cold at dusk, barely glowing at night. A campfire or a lamp lights it up, and shadows fall on it.
- **It stays low.** About ankle height with low grass and up to the knees with Ultra grass, because the height follows your grass quality.
- **It keeps its own hours.** It is there from dusk to late morning. The afternoon sun burns it away and it comes back at sunset.
- **It comes with trouble.** Rain, winter, a blood moon or a group of enemies attacking you bring it back at any hour.
- **It stays outside.** No mist under roofs or in caves.
- **It turns red** during a [Blood Moon](https://sotf-mods.com/mods/edwingg/blood-moon) if you have that mod. It is optional.

## Performance

I measured it on my PC in Ultra, on the golf course, switching the mist on and off in turns:

| Quality | Without mist | With mist |
|---|---|---|
| 1, low | 99.4 FPS | 98.5 FPS |
| 2, medium | 99.1 FPS | 98.0 FPS |
| 3, advanced | 99.4 FPS | 96.0 FPS |

Low and medium cost about 1 FPS, and advanced about 3. Your numbers will depend on your PC.

It is light because it is not volumetric fog: it is a flat simulation of the mist around you, worked out on a separate processor thread and drawn as one soft surface over the ground.

## Settings

In the `F4` panel or in **Mods > Ground Mist > Settings**:

| Setting | Default |
|---|---|
| Ground mist | On |
| Thickness | 1 (0.2 to 2.5) |
| Height | 1 (0.4 to 3) |
| Also on sunny afternoons | Off |
| Moves as you pass | On |
| Quality | 2 (1 low, 2 medium, 3 advanced) |
| Reach | 90 meters (40 to 150) |

## Multiplayer

It is only visual, so **nobody else needs it**. Each player sees their own mist with their own settings, and it reacts to the other players too.

I tested it with two copies of the game on the same PC, not yet with three or more real players. Guests don't receive what each enemy is doing, so for them the attack mist appears when three or more enemies are close; I have not tested that part with a guest yet.

## Good to know

- Tall grass pokes through the mist, so it shows best in clearings, on the golf course, on paths and on beaches.
- If it covers too much, lower the height first and the thickness after that.
- It saves nothing in your game. You can add or remove it at any time.

## Languages

English, Spanish and, since 1.4.0, Chinese (中文). It follows the language of your game.

## Mod panel (F4)

Since version 1.1.0, all my mods share one panel. Press `F4` to see them grouped by what they do, each on its own card with a photo. Click a card to use the mod, or its gear for its settings, keys and in-game guide. Settings are switches, sliders and buttons that apply right away and save themselves. You can search, give each mod its own key, and change the panel key, which opens and closes it. Keys that clash with the game show a red border. One switch at the top turns all my mods off or back on without leaving the game: what you built and carry stays saved. It only affects my mods, on your side.

## Credits

- Mod by edwingg, made with the help of AI (Claude) and tested in game.
- It uses no models, textures or sounds by other people.

## License

Copyright (c) 2026 edwingg. All rights reserved. Free to use and to show in videos. Please do not re-upload it, reuse or sell its code, or use it to train AI models. See `LICENSE.txt`.

This is an unofficial fan-made mod, not affiliated with Endnight Games.

My mods are free and will stay free. If you'd like to support me: [patreon.com/c/edwin_gg](https://www.patreon.com/c/edwin_gg)
