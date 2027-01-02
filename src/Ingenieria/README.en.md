# Engineering

[Español](README.md) · **English** · [← All mods](../../README.en.md)

![Engineering](../../docs/img/Ingenieria/1_cover.jpg)

Build a base that works while you explore. Mine ore, smelt it, and let belts and machines turn it into parts, all wired into the game's own electricity and solar panels.

## What it does

- **Power.** Generators that burn wood, wind turbines, battery banks and transformers. A fuse box cuts the least important things first when power runs short.
- **Factory.** Conveyor belts carry logs, stones and items between storages and machines: crusher, sawmill, electric furnace, assembler and mining drill.
- **Belts that snap together** (since 2.0.0). Place one near another and it lines up by itself, with no gaps on uneven ground. There are left and right curves, and a sorter that sends one item straight and the rest to the sides. Since 2.4.0 the sorter takes items from any side, so it can join lines too. Since 2.2.0 you can reverse a belt, or the whole line, without rebuilding it.
- **Move a whole line** (since 2.4.0). Click a belt or machine with the new blowtorch and everything joined to it is glued together, smelter and anvil included. Then hold C and move the entire line at once, with everything inside. You make the blowtorch on the crafting mat.
- **Repeat and share a line** (since 2.4.0). With my Build Schematics mod (1.3.0 or later), save a line as a plan, place it again with its settings, or send it to a friend as a file.
- **Ores and metals** (since 2.0.0). Coal, copper, iron, gold and diamond veins on slopes all over the island. Smelt the ore, forge tools and coins at the anvil, or coat your melee weapons with metal. Since 2.5.0 each metal improves what the tool is for: axes fell faster and block better, pickaxes mine more, blades cut faster and heavy weapons feel lighter. Only a pickaxe gets ore.
- **Steel and upgrades** (since 2.0.0). Make steel in the electric furnace and use it to run machines 50% faster for 10% more power. The drill takes a diamond tip, the battery bank copper terminals. Take the device apart and you get the material back.
- **Works with the game's own holders** (since 2.0.0). Belts take logs, stones, sticks, rocks and firewood from the holders you build in the game, and fill them too.
- **Storage racks** (since 2.0.0). Three sizes, for 150, 450 or 900 items, and you see what is inside. Each can accept just one item.
- **Levers, buttons and gates** (since 2.0.0). Pick a colour: the lever or button runs every lamp, machine or belt gate with the same colour on its network.
- **Orders and signals** (since 2.0.0). Give a machine a list to make in order. A machine or storage can turn others on or off when it is full, empty or done.
- **Info at a glance** (since 2.0.0). Look at a device to see its power, progress and contents without opening it.
- **Utility poles and lamps** (since 2.0.0). Tall poles carry wires overhead; short, thin ones fit under a roof. Both come with one line or several. Street lamps, tall or short, turn on by themselves at night in the tone you pick, warm by default.
- **Defense.** Floodlights, sensors, sirens, automatic doors that never open for enemies, and a Tesla coil that shocks whoever gets within 7 meters.
- **Rules, no programming.** The controller runs up to 10 rules like "IF an enemy is near, THEN sound sirens" or "IF battery < 25%, THEN turn on generators". Pick them from a list of ready-made ones. Since 2.4.0 a rule can ask for two things at once or follow a schedule, and the window shows live readings and which rule decides right now.
- **Real cables and switches** (since 1.2.0). Devices placed within about 3 meters join with a cable you can see. Since 2.0.0 it runs along the floor in straight lines, out of your way. Each one has its own switch with a green or red light.
- **Cameras** (since 2.2.0). A tripod, wall or mini camera, all with zoom and normal, night and infrared views. Infrared shows enemies through walls. Watch them on the computer or your phone.
- **A phone with apps** (since 2.2.0). The game's GPS opens a menu with Map, Cameras, Power and Mods, plus Farm if you use my Advanced Farming mod. Browse with the mouse wheel, or hold right click to open any app in a large window.
- **Recipes and recycling** (since 2.2.0). 114 recipes cover most electronics and materials. The electric furnace melts printed gear back into resin and coins, and the assembler turns coins into cloth, cable, tape, batteries, rope and more.
- **Find it fast** (since 2.2.0). Item lists have a search box, filters and icons in the real colours of each item.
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
| Lamps lit at once (since 2.0.0) | 4 (0 to 10) |
| Tidy wires (since 2.0.0) | On |
| Belts snap together (since 2.0.0) | On |
| Belts use the game's holders (since 2.0.0) | On |
| Show items on belts | On |
| Number of veins (since 2.0.0) | 1 (0.4 to 1.6) |
| Days for a vein to return (since 2.0.0) | 6 (0 = never) |
| Vein draw distance (since 2.0.0) | 110 m (40 to 200) |
| Label when looking at a vein (since 2.0.0) | On |
| Show the metal on weapons (since 2.0.0) | On |
| Metal covers camouflage (since 2.0.0) | Off (since 2.5.0) |
| Notices | On |
| Siren volume | 0.6 |
| Machine volume (since 1.5.0) | 0.7 |
| Generator fuel use (since 1.5.0) | 1 (0.25 to 3) |

In co-op the host's values decide how the game works; keys, sounds and on-screen options are yours.

## Multiplayer

- **Everyone needs the mod** in the same version. If the host doesn't have it, you get a notice.
- The machines, what is inside them and the rules are shared, and are saved in the host's world.
- Everyone sees the same veins, but what one player mines is not used up for the others.
- It is not limited to a number of players.
- Dedicated servers are not supported yet.

I tested earlier versions in co-op with two real players. The new parts of 2.0.0 were tested with two copies of the game on one PC, not yet with real players. The new parts of 2.2.0, 2.4.0 and 2.5.0 have only been tested solo, and nothing has been tested with three or more. If something looks off, tell me.

## Good to know

- Up to 300 devices per world.
- Since 2.0.0, batteries, solar panels, crossbow bolts, bulbs and other parts made in the assembler need metal from the veins.
- Only the closest floodlights and lamps cast real light, to protect your FPS. You choose how many.
- If you also have my Advanced Farming mod, the controller can run its pumps and sprinklers and read its water tanks. It is optional: Engineering works without it.
- Make a copy of your save before adding or removing a mod this big. What you build with it needs the mod to exist.

## Languages

English, Spanish and, since 1.7.0, Chinese (中文). It follows the language of your game.

## 中文

开采煤、铜、铁、金和钻石，熔炼后用传送带和机器自动加工，并接入游戏自带的电力系统。2.0.0 新增矿石与金属、钢材升级、自动拼接的传送带、三种货架、电线杆、路灯、彩色拉杆与按钮，以及生产订单。2.2.0 新增可变焦的摄像头（普通、夜视、红外）、带应用的手机、可反向的传送带、114 个配方、回收换硬币，以及物品搜索和彩色图标。2.4.0 新增喷枪：把整条生产线粘合后一次移动；配合我的建筑图纸模组可保存、重复放置并分享生产线；还有全新的控制器窗口，支持双条件和时间段规则。需要我的免费模组 Extra Mat。联机时所有人都要安装相同版本。

## Mod panel (F4)

Since version 1.1.0, all my mods share one panel. Press `F4` to see them grouped by what they do, each on its own card with a photo. Click a card to use the mod, or its gear for its settings, keys and in-game guide. Settings are switches, sliders and buttons that apply right away and save themselves. You can search, give each mod its own key, and change the panel key, which opens and closes it. Keys that clash with the game show a red border. One switch at the top turns all my mods off or back on without leaving the game: what you built and carry stays saved. It only affects my mods, on your side. Since version 2.1.0, another switch hides the on-screen text (notices, labels, keys and markers) for a more realistic game, for one mod or for all of them.

## Credits

- Mod by edwingg, made with the help of AI (Claude) and tested in game.
- 3D models and textures from [Poly Haven](https://polyhaven.com), public domain (CC0), combined with my own parts. The blowtorch is Propane Torch. Ores and metals use moon_rock_01, moon_rock_03, moon_rock_05, scandinavian_masonry_heater, wooden_stool_02, cross_pein_hammer and wooden_bucket_02; the nuggets, ingots, gems and anvil are my own. The siren and blowtorch sounds are my own.
- Machine and window sounds from [OpenGameArt](https://opengameart.org), public domain (CC0), trimmed and mixed: 68 Workshop Sounds (HaelDB), 30 CC0 SFX Loops, 100 CC0 SFX and 100 CC0 SFX #2 (rubberduck), Chimey UI Sounds (MouseBYTE), Fire Crackling (AntumDeluge).

## License

Copyright (c) 2026 edwingg. All rights reserved, except the third-party models, which keep their own licenses. Free to use and to show in videos. Please do not re-upload it, reuse or sell its code or artwork, or use it to train AI models. See `LICENSE.txt`.

This is an unofficial fan-made mod, not affiliated with Endnight Games.

My mods are free and will stay free. If you'd like to support me: [patreon.com/c/edwin_gg](https://www.patreon.com/c/edwin_gg)
