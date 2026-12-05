# Lumenvale

A 3D light-puzzle adventure by **Rinimini Games**. Unity 6 · URP · iPhone first, Android later.

Walk your hero over stone paths, turn the mirrors, bounce the beam of light to the crystal, and the gate opens.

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

## How to play (in the Unity editor)

| Do this | Keyboard | Touch |
|---|---|---|
| Walk | WASD / arrows | joystick, bottom-left |
| Run | hold Shift | boot button |
| Turn a mirror (stand next to it, it glows) | E or Space | hand button |
| Bag | – | bag button |
| Restart | R | – |

3 stars = 5 mirror turns or fewer.

## The level is a picture made of letters

`Assets/Lumenvale/Scripts/Core/LevelLibrary.cs` (top = north):

```
.o.......o.      .  water        #  path         S  start
...R.|#.#-.      *  gem          o  lily pad     X  exit
..o...###..      ^ > v <  light source
.|#..\*.#.o      - \ | /  mirror (as seen from above)
..#####.*C.      C  crystal      G  gate
R.*.o...#..      R  ruin pillar  L  lantern
..#..*..G.o
.^S###..X..
o..L...oL..
```

Change a letter, press Play, and the level changes.

## Swapping in real art

In the Project window open `Assets/Lumenvale/Settings/LevelTheme`. It has one **prefab slot** per thing
(path tile, mirror, crystal, gate, lantern, hero, Pal…). Drag a prefab from an art pack into a slot and press Play.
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
