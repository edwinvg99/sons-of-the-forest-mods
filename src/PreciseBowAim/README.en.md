# Precise Bow Aim

[Español](README.md) · **English** · [← All mods](../../README.en.md)

![Precise Bow Aim](../../docs/img/PreciseBowAim/1_cover.jpg)

See the whole path of your arrow before you let go, with a dot where it will hit. And the arrow really lands there.

## How precise is it

The curve is not a drawing on top of your aim. It uses the game's own flight simulation, starts where the arrow really leaves the bow, and knows the speed and drop of the arrow you have loaded. When you release, the shot follows the curve you were seeing. There is nothing to calibrate.

What I measured in game, from the dot to the real impact:

| Weapon | Distance | Error |
|---|---|---|
| Crafted bow | 18 to 180 m | 1 to 4 cm |
| Compound bow, three arrow types | 22 to 53 m | 1 to 6 cm |
| Slingshot | 21 to 24 m | 1 to 9 cm |
| Crafted bow, shooting while walking | 32 m | 10 cm |

## What it does

- **Shot curve** for the crafted bow, the compound bow and the slingshot.
- **Impact dot** that looks the same size near and far.
- **Zoom at full draw.** Optional.
- **Side view at full draw.** It moves the view a little up and to the right, so the bow stops covering your target. Optional.
- **Slingshot stones fly where they are drawn.** The game draws them almost half a meter away from where they really go.

Curve thickness, dot size and color, zoom, side view and which weapons show the curve are in the `F4` panel or in **Mods > Precise Bow Aim > Settings**.

## Good to know

- The curve cannot guess what moves: lead your target if it is running.
- The crossbow, the spear and firearms are not included.
- It only works while you aim. In my tests the visible curve cost about half a millisecond per frame, and nothing with the bow put away.
- Do not use it together with other bow trajectory mods: you would see two curves.

## Multiplayer

Only you need it. So far I have tested it in single player, so if something looks different in co-op, please tell me.

## Languages

English, Spanish and, since 1.4.0, Chinese (中文). It follows the language of your game.

## Mod panel (F4)

Since version 1.1.0, all my mods share one panel. Press `F4` to see them grouped by what they do, each on its own card with a photo. Click a card to use the mod, or its gear for its settings, keys and in-game guide. Settings are switches, sliders and buttons that apply right away and save themselves. You can search, give each mod its own key, and change the panel key, which opens and closes it. Keys that clash with the game show a red border. One switch at the top turns all my mods off or back on without leaving the game: what you built and carry stays saved. It only affects my mods, on your side.

## Credits

Mod by edwingg, made with the help of AI (Claude) and tested in game. The curve and the dot use the game's own effects.

## License

Copyright (c) 2026 edwingg. All rights reserved. Free to use and to show in videos. Please do not re-upload it, reuse or sell its code or artwork, or use it to train AI models. See `LICENSE.txt`.

This is an unofficial fan-made mod, not affiliated with Endnight Games.

My mods are free and will stay free. If you'd like to support me: [patreon.com/c/edwin_gg](https://www.patreon.com/c/edwin_gg)
