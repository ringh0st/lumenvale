# Lumenvale

A 3D light-puzzle adventure by **Rinimini Games**. Unity 6 · URP · iPhone first, Android later.

Walk your hero through an enchanted swamp, turn mirrors and push crates so the beam of light reaches **every crystal**.

| Start of the level | Solved |
|---|---|
| ![start](docs/preview-start.png) | ![solved](docs/preview-solved.png) |

*These two pictures are preview sketches drawn outside Unity. In Unity it will look similar, not identical.*

## How to open it (Mac)

1. Get the project onto your Mac (GitHub Desktop → **Clone** `ringh0st/lumenvale`, pick this branch).
2. Open **Unity Hub** → **Add** → **Add project from disk** → choose the `lumenvale` folder.
3. If Hub says the editor version is missing, pick any **Unity 6** version you have installed (with iOS Build Support).
4. Wait for the first import (a few minutes). If Unity asks *"enable the new input backends?"* click **Yes** (it restarts once).
5. A box says **"Lumenvale is ready"** → click OK → press **Play ▶** at the top.

Nothing happened? Use the top menu: **Lumenvale → Set Up Project**.
Colours look old after an update? **Lumenvale → Rebuild Placeholder Materials**.

## How to play (in the Unity editor)

| Do this | Keyboard / mouse | Touch |
|---|---|---|
| Walk | WASD / arrows | joystick, bottom-left |
| Run | hold Shift | boot button |
| Turn a mirror (stand next to it, it glows) | E, Space, or click the mirror | hand button, or tap the mirror |
| Push the crate | walk into it | walk into it |
| Look around / zoom | drag / mouse wheel | drag / pinch |
| Restart | R | Restart button |

**Goal:** light all 3 crystals at once. The first crystal opens the ancient gate. 3 stars = 4 mirror turns or fewer.

**Light rules:** straight lines · mirrors turn it · prisms split it three ways · crystals light up and let it pass · crates, trees, pillars, lanterns and a shut gate block it.

## The level is a picture made of letters

`Assets/Lumenvale/Scripts/Core/LevelLibrary.cs` (top = north):

```
.T..r....#.T.      .  water      #  road        S  start
..o..\*.CB.C.      *  gem        B  crate (push it)
T..m..####L.r      o lily pad    r  reeds       m  mushrooms
.r.o...#..m..      ^ > v <  light source
.T...C.GL.T..      - \ | /  mirror (as seen from above)
..o.r..*...o.      P  prism      C  crystal     G  gate
.>...\.#..r..      R  pillar     T  tree        L  lantern
m.S#*###..T..
.o..L..r.o...
```

Change a letter, press Play, and the level changes. The `#` letters only say where the road goes: the game joins them into one smooth, curving road on a mossy bank (no square tiles).

## Swapping in real art

In the Project window open `Assets/Lumenvale/Settings/LevelTheme`. It has one **prefab slot** per thing
(path tile, mirror, crystal, prism, crate, gate, tree, lantern, hero, Pal…). Drag a prefab from an art pack into a slot and press Play.
Empty slot = placeholder shape. A prefab should be about one tile wide (2 units), stand on y = 0, face +Z.

## Where things are

| Folder | What |
|---|---|
| `Scripts/Core` | Puzzle rules and levels (no Unity needed) |
| `Scripts/World` | Builds the 3D level; mirrors, crystal, gate, beam, fireflies |
| `Scripts/Actors` | Hero, Pal, camera |
| `Scripts/Game` | Game flow, input, mood (light, mist, glow) |
| `Scripts/UI` | Joystick, buttons, task list, counters |
| `Shaders` | Water and glow |
| `Editor` | The automatic project setup |
