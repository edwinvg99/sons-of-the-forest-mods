# Technical challenges

[Español](retos-tecnicos.md) · **English** · [← Home](../README.en.md)

Five problems that had no ready-made solution, and how they were solved.

## 1. New animals without the Unity editor

The game is compiled with IL2CPP and offers no tools for adding models. Instead of using the Unity editor, the model is converted outside the game and the mod builds it in memory.

```mermaid
flowchart LR
  A[GLB model] --> B[Python: axes, scale and bones]
  B --> C[Mesh and animations .bin]
  B --> D[Compressed textures .tex]
  C --> E[The mod creates mesh, skeleton and material]
  D --> E
  E --> F[Animal inside the game]
```

- **Speed comes from the animation.** [`pasos.py`](../tools/horse/pasos.py) measures how fast the hoof travels while it is on the ground. The horse moves at that speed, so its feet do not slide.
- **The dog was built from two animals.** The body model had no animations. A new 42-bone skeleton receives the movements of a wolf, with the paws anchored to the ground to within 1 cm ([`traspasa.py`](../tools/dog/traspasa.py)).
- **Coats are painted in 3D.** Color depends on where each point sits on the body, not on the texture map, so patches are not cut at the seams ([`pelajes.py`](../tools/coats/pelajes.py)).

Code: [`Caballo.cs`](../src/RideableHorse/Caballo.cs), [`Perra.cs`](../src/DogCompanion/Perra.cs).

## 2. Making the arrow land on the dot

Drawing a parabola is easy. Matching the real shot is not, because the bow animation moves the arrow by up to half a degree just before it leaves.

- The curve runs the **game's own flight simulation**, from the arrow's real position and direction rather than the camera's.
- On release, the shot leaves in the direction the curve was showing.
- The view shifts sideways so the bow does not hide the target. Moving the camera used to bend the arrow by more than 40 degrees; it now moves right before drawing and goes back at the end of the frame.

| Weapon | Distance | Measured error |
|---|---|---|
| Crafted bow | 18 to 180 m | 1 to 4 cm |
| Compound bow, three arrow types | 22 to 53 m | 1 to 6 cm |
| Slingshot | 21 to 24 m | 1 to 9 cm |
| Crafted bow, while walking | 32 m | 10 cm |

Code: [`CurvaTiro.cs`](../src/PreciseBowAim/CurvaTiro.cs).

## 3. Multiplayer on little data

Each player runs their own horse on their own PC and sends only its state. The others draw it with their own copy of the model.

```mermaid
sequenceDiagram
  participant A as Player A
  participant H as Host
  participant B as Player B
  B->>H: Hello: I have the mod
  A->>H: State (about 50 bytes, 12 per second)
  H->>B: Forwards only to players who said hello
  B->>B: Smooths the movement, animates and plays sound
```

- A horse standing still sends one packet per second instead of twelve.
- Players without the mod receive nothing and can play as usual.
- New data goes at the end of the packet, so old and new versions understand each other.
- The game never tells guests an enemy's real health. In Enemy Health Bars, the host sends it.
- In Rescue Alert, the host identifies each player by their connection, not by what the packet says, so nobody can send alerts in someone else's name.

Code: [`RideableHorse/Red.cs`](../src/RideableHorse/Red.cs), [`EnemyHealthBars/Red.cs`](../src/EnemyHealthBars/Red.cs), [`RescueAlert/Red.cs`](../src/RescueAlert/Red.cs).

## 4. Keeping the frame rate

The rule was to measure first.

| Before | After |
|---|---|
| Searching the whole scene for items: 74 ms | Asking only for nearby ones on the right layer: 0.4 ms |
| Always computing the bones | Only when the animal is on screen |
| Checking the ground every frame | 4 times per second when standing still |
| Repainting an animated skin's texture | Sliding the light layer: a couple of numbers change per frame |

Skins that do not move cost nothing per frame: the game reports when it puts a weapon in the hand, and painting happens only then.

Code: [`Movimiento.cs`](../src/WeaponSkins/Movimiento.cs), [`Traer.cs`](../src/DogCompanion/Traer.cs).

## 5. Testing without a second person online

When built with `-p:Prueba=si`, the mods take commands from a text file while the game runs: move the player, spawn an enemy, switch weapons, take a screenshot or measure the cost per frame. None of this is in the public version.

For the network there is a **simulated player**: what goes out comes back in as if another person had sent it, with delay and lost packets. This exposed bugs that a perfect connection hides. Rescue Alert was rehearsed with seven at once, some with the mod and some without.

Code: [`RideableHorse/Tests.cs`](../src/RideableHorse/Tests.cs), [`DogCompanion/Tests.cs`](../src/DogCompanion/Tests.cs), [`RescueAlert/Tests.cs`](../src/RescueAlert/Tests.cs).

## A bug worth telling

Glowing skins showed while aiming but not with the weapon at the hip, and only sometimes.

The cause was the interaction with another mod, which draws weapons from a list of parts it builds only once. If you picked the skin with the weapon already in your hand, the light layer was created later and never made it into the list. This was confirmed in the same session where it appeared: putting the weapon away and drawing it again brought the light back.

The fix asks that mod to rebuild its list only when a light layer changes. Without that mod installed, it does nothing.

Code: class `VistaScopeWorks` in [`Skins.cs`](../src/WeaponSkins/Skins.cs).
