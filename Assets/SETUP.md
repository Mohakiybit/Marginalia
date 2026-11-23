# Marginalia – finishing setup (about 5 minutes)

## 1. Copy the files in
Open your Unity project folder and copy these folders from the zip into `Assets/` (merge/replace when asked):

| From the zip | To |
|---|---|
| `Scripts/*.cs` | `Assets/Scripts/` |
| `Editor/MarginaliaBuilder.cs` | `Assets/Editor/` (make the folder) |
| `Audio/` | `Assets/Audio/` |
| `Icons/` | `Assets/Icons/` |

Delete the old `CuratorAI.cs`, `PlayerHealth.cs`, etc. only if Unity says a class exists twice. Replacing files is enough.
Wait for Unity to finish compiling. **If the Console shows red errors, send me the first one.**

## 2. Check one setting
Edit > Project Settings > Player > Other Settings > **Active Input Handling = Both**.

## 3. Build the game
Menu **Marginalia > Build Everything**. It creates: the 6 item assets, the recipe book, the `MainMenu` scene,
the `Archive` scene (the whole level, player, Curator, lights, puzzles) and sets Build Settings.
Then press Play. Start from `MainMenu` to test the full flow.

If the Console prints a warning about files not found, those sounds/icons are empty; check the folder names above.

## 4. Teamwork rule
Only one person edits `Archive.unity` at a time. The builder rebuilds the scene from scratch, so once you start
decorating by hand, copy the scene (`Archive_Final.unity`) and stop re-running the builder on that copy.

## 5. Make a Windows build
Menu **Marginalia > Build Windows Player**. Output: `Builds/Marginalia/Marginalia.exe`.
(Add `Builds/` to `.gitignore`; zip the folder for the submission.)

## Controls
WASD move · Shift sprint (loud) · Ctrl crouch (quiet) · E use · Q inspect · 1–5 choose item · Left-click use item
(hold for the UV/Focused beam) · C combine items · F flashlight · Tab journal · Esc pause

## The path through the game
1. **Foyer**: read the note, take the Evidence Camera and film 1. Light the lamp (E) to set a checkpoint.
2. **Hall + Reading Room**: film 2 (Hall), film 3 + Music Box + two sheet music notes (Reading Room).
3. **Darkroom**: develop the 3 films → Camera works, the Stacks door unlocks.
4. **Stacks**: sheet music III, Mirror Shard, UV Lantern, a battery, the backwards note. Look in the wall mirror (E) to read it. Locker code is **417** → Mirror works, the Vault door unlocks.
5. **Reading Room piano**: melody **E G E C D** (sheets I, II, III) → Music Box works, the Basement door unlocks.
6. **Flooded Basement**: tuning chart, battery #2 (UV Lantern now powered), tone panel: **low = Green, mid = Red, high = Blue** → Tuning Fork works.
7. Combine Mirror + UV Lantern with **C** → Focused Beam (can banish the Curator).
8. **Vault**: take the key (a bell rings, the Curator is enraged for 25 s), run to the east door.

## Things I added that are NOT in the design doc (change or delete freely)
- Flashlight (F), because the Archive is very dark; it flickers when the Curator is near.
- UV Lantern is powered by 2 batteries (one in the Stacks, one in the Basement).
- Taking the Vault key sounds an alarm and enrages the Curator (+15 % speed, hears further; still slower than a sprint).
- Safe rooms are fixed: Foyer, Reading Room, Nook (lit lamps are still checkpoints). Dying without a lit lamp sends you to the nearest safe room (BFS).
- Puzzle UIs and menus are `OnGUI` placeholders.

## Known limits
- I could not compile or play-test in my environment. The code was reviewed by hand against your existing scripts.
  Expect to send me a few Console errors or tuning notes on the first run.
- No post-processing volume yet (dark ambient light + fog only). Add a URP Volume with Vignette/Film Grain if you want more atmosphere.

## UI (new)
The menus, pause screen, options, HUD and minimap follow the style guide (greyscale, left-aligned menus, tabbed options).
- **Options** (main menu and pause): Video (resolution, window mode, vsync, anti-aliasing, FPS limit), Audio (master volume), Controls (mouse sensitivity, key list), Gameplay (noise meter, minimap, safe room hint). Saved automatically.
- **Minimap** (top right): rooms, doors, your arrow, and a red dot for the Curator when he is within 14 m. Turn it off in Options > Gameplay, or set `Enemy Reveal Range` to 0 on the MinimapHUD component to never show him.
- **Font:** the style guide uses Objektiv Mk2, which is a paid font and is not included. To change the font, put any `.ttf` or `.otf` at `Assets/Resources/UIFont` (a free option is Lexend or Outfit from Google Fonts).
- **Menu picture:** put any `.png` or `.jpg` at `Assets/Resources/MenuBackground` and it appears behind the main menu.
- The reference screenshots are for layout only. Do not copy their logo or artwork into the game.
