# Engineering

[Español](README.md) · **English** · [← All mods](../../README.en.md)

![Engineering](../../docs/img/Ingenieria/1_cover.jpg)

Build a base that works while you explore. Over 20 machines that plug into the game's own wires and solar panels, plus a controller that follows the rules you give it.

## What it does

- **Power.** Generators that burn wood, wind turbines, battery banks and transformers. A fuse box cuts the least important things first when power runs short.
- **Factory.** Conveyor belts carry logs, stones and items between storages and machines: crusher, sawmill, electric furnace, assembler and mining drill.
- **Defense.** Floodlights, sensors, sirens, automatic doors that never open for enemies, and a Tesla coil that shocks whoever gets within 7 meters.
- **Rules, no programming.** The controller runs up to 10 rules like "IF an enemy is near, THEN sound sirens" or "IF battery < 25%, THEN turn on generators". Pick them from a list.
- **Real cables and switches** (since 1.2.0). Devices placed within about 3 meters join with a cable you can see. Each one has its own switch with a green or red light.
- **A computer** that shows your whole network and what your cameras see.
- **Clear windows** (since 1.5.0). Each machine shows what it needs, what it is making and where it goes, in three steps with arrows and its own sound.
- **Move it any time** (since 1.6.0). Hold the game's dismantle key while looking at anything you placed, then choose a new spot. What is inside goes with it.

## How to use it

1. Open the **blueprint book** on the Engineering pages and build what you need.
2. Machines side by side get their cable on their own. Join the ones farther apart with the game's **wire**, just like solar panels and lamps.
3. Look at a machine and tap **E** to open it: fuel, items, recipes or rules. **Hold E** to turn it on or off.
4. Not sure what a material is for? Since 1.2.0, point at it in your backpack: a card tells you which machine uses it.

## Settings

In the `F4` panel or in **Mods > Engineering > Settings**:

| Setting | Default |
|---|---|
| Use key | E |
| Floodlights lit at once | 4 (0 to 10) |
| Show items on belts | On |
| Notices | On |
| Siren volume | 0.6 |
| Machine volume (since 1.5.0) | 0.7 |
| Generator fuel use (since 1.5.0) | 1 (0.25 to 3) |

In co-op the host's values decide how the game works; keys, sounds and on-screen options are yours.

## Multiplayer

- **Everyone needs the mod** in the same version. If the host doesn't have it, you get a notice.
- The machines, what is inside them and the rules are shared, and are saved in the host's world.
- It is not limited to a number of players.
- Dedicated servers are not supported yet.

I tested it in co-op with two real players. I have not tested it yet with three or more real players. If something looks off, tell me.

## Good to know

- Up to 220 devices per world.
- Only the closest floodlights cast real light, to protect your FPS. You choose how many.
- If you also have my Advanced Farming mod, the controller can run its pumps and sprinklers and read its water tanks. It is optional: Engineering works on its own.
- Make a copy of your save before adding or removing a mod this big. What you build with it needs the mod to exist.

## Languages

English, Spanish and, since 1.7.0, Chinese (中文). It follows the language of your game.

## Mod panel (F4)

Since version 1.1.0, all my mods share one panel. Press `F4` to see them grouped by what they do, each on its own card with a photo. Click a card to use the mod, or its gear for its settings, keys and in-game guide. Settings are switches, sliders and buttons that apply right away and save themselves. You can search, give each mod its own key, and change the panel key, which opens and closes it. Keys that clash with the game show a red border. One switch at the top turns all my mods off or back on without leaving the game: what you built and carry stays saved. It only affects my mods, on your side.

## Credits

- Mod by edwingg, made with the help of AI (Claude) and tested in game.
- 3D models from [Poly Haven](https://polyhaven.com), public domain (CC0), combined with my own parts. The siren sound is my own.
- Machine and window sounds from [OpenGameArt](https://opengameart.org), public domain (CC0), trimmed and mixed: 68 Workshop Sounds (HaelDB), 30 CC0 SFX Loops, 100 CC0 SFX and 100 CC0 SFX #2 (rubberduck), Chimey UI Sounds (MouseBYTE), Fire Crackling (AntumDeluge).

## License

Copyright (c) 2026 edwingg. All rights reserved, except the third-party models, which keep their own licenses. Free to use and to show in videos. Please do not re-upload it, reuse or sell its code or artwork, or use it to train AI models. See `LICENSE.txt`.

This is an unofficial fan-made mod, not affiliated with Endnight Games.
