# Spooky Treats — Unity match-3

A complete Halloween match-3 game laid out like the reference screen:
- a wooden HUD with thorny vines: the Level badge (bat and skull), the Target bar with its candy-corn and skull markers, the Score with its pumpkin, and the gear button (pause, sound and music);
- a blue full moon behind a haunted house, dead trees with glowing eyes, and a misty graveyard with jack-o'-lanterns;
- a grey stone board frame with vines, embers and cobwebs in all four corners;
- four booster orbs with count badges, and the big jack-o'-lantern move counter.

Everything is created from code. The art is painted procedurally at startup and the sounds are synthesised, so there are no prefabs or image files to wire up.

## Run it

1. Install **Unity 6 (6000.x)** or **Unity 2022.3 LTS** with Unity Hub. Add the **Android Build Support** module if you want to build for phones.
2. Create a new project with the **Universal 2D** (or **2D**) template.
3. Copy the `Assets/SpookyTreats` folder from here into the new project's `Assets` folder.
4. When the import finishes, the project sets itself up:
   - it creates `Assets/SpookyTreats/Scenes/SpookyTreats.unity`;
   - it adds that scene to Build Settings;
   - it sets portrait orientation.

   If anything is missed, use the menu **Spooky Treats → Set Up Project**.
5. Open the scene (**Spooky Treats → Open Game Scene**) and press **Play**. In the Game view, choose a portrait resolution such as 1080x1920.

The game starts by itself in **any** scene, including an empty one, so step 5 is only a convenience.

### Build

- **Android:** File → Build Profiles (or Build Settings) → Android → Switch Platform → Build.
- **Windows / Mac / Linux:** choose the Windows, Mac, Linux platform and build. The desktop window is resizable, and wide windows show extra scenery at the sides.

The layout adapts to phones, tall phones with notches (it respects the safe area), tablets and desktop windows.

## What's in the game

| Feature | Where |
|---|---|
| Swap adjacent treats by swiping or tapping; invalid swaps bounce back | `Views/BoardView.cs` |
| Matches of 3 or more, horizontal and vertical, with cascades and refills | `Core/MatchFinder.cs`, `Core/MoveResolver.cs` |
| Special treats (see below) | `Core/MoveResolver.cs` |
| Combo and chain bonuses: each cascade wave multiplies points, and combo banners appear ("Sweet!", "Spooky!", "Wicked!", ...) | `Core/ScoreRules.cs`, `Views/FxLayer.cs` |
| 50 levels with 10 board shapes, 5–6 treat colours, rising targets and "collect N treats" goals | `Core/LevelDatabase.cs` |
| Difficulty tiers: Easy 1–10, Medium 11–25, Hard 26–40, Nightmare 41–50 | `Core/LevelDatabase.cs` |
| Moves counter, 1–3 stars and a bonus for leftover moves | `Core/GameSession.cs` |
| Boosters (see below) | `Screens/GameScreen.cs` |
| Saves progress and settings: unlocked levels, stars, best scores, boosters, music / sound on-off and volume, vibration, graphics quality (older saves load fine) | `Core/ProgressData.cs` + PlayerPrefs |
| Screens and popups (see below) | `Screens/` |
| Effects: particles, beams, lightning, shock rings, screen shake, floating scores, confetti, glows | `Views/FxLayer.cs` |
| Live background: flapping bats, drifting fog, blinking eyes, fireflies, lantern embers, moon glow | `Views/BackgroundView.cs` |
| 15 synthesised sound effects and a looping spooky music track, with separate volumes | `Audio/` |
| Short vibration pulses on bombs, lines, orbs, wins and losses (Android / iOS, can be turned off) | `Audio/Haptics.cs` |
| Low graphics quality for weak phones: about half the particles, no ambient bats / fog / motes, no idle breathing | `GameApp.LowFx` |

**Special treats**
- Match 4 to make a line treat.
- Match in an L or T shape to make a bomb.
- Match 5 to make a spirit orb, which clears every treat of one colour.
- Swap two specials together for a cross blast or big blast.

**Boosters**
- Potion: +5 moves.
- Broom: clears a row.
- Pumpkin bomb: clears a 3x3 area.
- Ghost hand: removes one treat.

Win a level for the first time, or win with 3 stars, to earn another booster.

**Screens and popups**
- **Main Menu**: the PLAY gem (unchanged: it starts the current level), with a **Levels** button on its left and a **Settings** button on its right, plus quick sound / music toggles at the bottom.
- **Level Select**: a scrollable 5-column grid of all 50 levels in four sections (Easy, Medium, Hard, Nightmare).
  - Locked levels are grey with a padlock. Tapping one shakes it, plays a "nope" sound and shows which level to beat first.
  - The next level to beat glows and carries a bobbing pumpkin. Completed levels show their 1–3 stars.
  - The header shows a Back button, levels cleared (for example 6/50) and total stars.
  - Tapping an unlocked level starts exactly that level, with its own board, target, goals and moves.
- **Settings**: Music on/off + volume, Sound FX on/off + volume, Vibration on/off, Graphics LOW / HIGH, Close (and Reset progress from the main menu). Everything applies at once and is saved.
- **Game screen** popups: Pause (Resume, Restart, Levels, Settings, Home), Level Complete, Level Failed.
- Screens change with a fade; popups scale in and out.
- When you run out of moves, you can continue with a potion.

## Difficulty

- **Level 1 is a tutorial.** It opens on a hand-made board with 34 legal swaps (10 of them make four in a row), gives 30 moves, asks for only 1,000 points and has no collection goal. The hint appears after 2.5 seconds instead of 5. Even always taking the first legal swap wins it with 26 moves to spare.
- **Levels 2–10 ramp up slowly.** The targets are 3,700, 3,900, 4,350, 4,100, 5,200, 5,250, 4,850, 4,900 and 7,150. Moves drop from 28 to 25. Shaped boards arrive at level 3 and the first collection goal at level 6.
- **Levels 11–50** keep their curve: medium from 11, all six treat types from 26, Nightmare from 41.
- **How targets are set.** `Tools/LevelSim` sets every target by simulation with two bots:
  - a greedy bot, which always plays the best swap: its win rate falls from 100% at level 1 to about 45% at level 50;
  - a casual bot, which plays random legal swaps, like a brand-new player: on levels 1–10 it must win 99% of the time at level 1, then gradually less.
- **Why raw targets aren't monotonic.** Board shapes score differently, so a later level can show a lower number and still be harder. The win rates are what climb steadily.

## Font

Text uses **Lilita One** (`Resources/Fonts/LilitaOne-Regular.ttf`, SIL Open Font License, see `OFL.txt` there), a rounded display face close to the reference lettering. If the file is removed, the game falls back to Unity's built-in font.

## Code layout

```
Assets/SpookyTreats/
  Scripts/Core/      Pure C# rules (no UnityEngine): board, matching, cascades, scoring, levels, save data
  Scripts/Game/App/  GameApp (bootstrap, canvas, navigation), ArtLibrary (all sprites), SaveSystem
  Scripts/Game/Art/  Procedural painters (treats, UI, icons, scenery)
  Scripts/Game/Audio Sound synthesiser + AudioManager
  Scripts/Game/Views Board, pieces, effects, animated background
  Scripts/Game/Screens  Main menu, level select, game screen, popups
  Scripts/Game/Util  UI factory helpers and tweens
  Editor/            One-time project setup + "Spooky Treats" menu
  Tests/Editor/      EditMode tests for the rules (Window → General → Test Runner)
```

The rules live in their own assembly, so the logic, UI, level and score code stay separate. The views only replay what the rules decided.

## Images, WebP and performance

The Unity build ships **no image files**: every sprite is painted in code at startup (`Scripts/Game/Art`), so there is nothing to convert. Unity also cannot import WebP files without a third-party plugin. Override sprites (below) should therefore be PNG; Unity compresses them for each platform when it builds (ASTC / ETC2 on Android).

The web build of the game serves its sprites as **WebP** (`public/game/*.webp`). Large paintings are lossy at quality 90 with full alpha; small icons and 9-sliced frames are lossless. That cut the images from 1.9 MB of PNG to about 0.5 MB.

For low and mid-range Android phones:
- the board, the effects layer and the animated background each have their own canvas, so moving pieces and particles do not rebuild the HUD;
- buttons, pieces, the HUD bar and the board fitter stop writing their transforms once they are still;
- particles come from a fixed pool;
- **Graphics: LOW** (chosen automatically on phones with 4 or fewer cores or 3 GB of memory or less) drops the ambient bats, fog and motes and about half the particles.

## Orientation

Phones stay in portrait, where the board is big enough to tap comfortably. Tablets (7 inch and up) may also turn to landscape: the 9:16 game column stays in the middle and the scenery fills the sides. The safe area (notches) is respected in both.

## Replacing the art

Put PNG sprites (WebP is not importable in Unity without a plugin) in `Assets/SpookyTreats/Resources/SpookyTreatsArt/` and name each one after the sprite it replaces, for example `Treat_0` for the pumpkin or `Scene` for the background. The game uses your sprite instead of the painted one. The full list of names is in the README inside that folder. You can use this to drop in AI-generated or hand-drawn art later.

## Useful menu items

- **Spooky Treats → Test Play Button**: enters Play mode and checks, through the real EventSystem, that nothing covers PLAY. It taps PLAY twice, then confirms exactly one game starts at the current level with a full board, target, score and moves. It also swipes a valid move and confirms it scores. Results appear in the Console as `[SelfTest]` lines.
- **Spooky Treats → Reset Saved Progress**: start from level 1 again.
- **Spooky Treats → Unlock All Levels (testing)**: jump to any level.

## Verification done outside Unity

Unity was not installed on the machine where this was written, so the project has **not been run inside Unity yet**. These checks were done instead (all in `Tools/`):

- **Rules tests** (`LevelSim`): 22 checks pass. They cover:
  - matches, invalid and non-adjacent swaps;
  - specials and special combos;
  - scoring and chains;
  - win/lose, stars and the potion continue;
  - save round-trip and corrupt saves;
  - every level starting valid;
  - level 1 being beginner-easy, and levels 2–5 asking for more.
- **All 50 levels played** (`LevelSim/verify.txt`):
  - the greedy bot won all 50. Its win rate is 99–100% on levels 1–10, 76–89% on Medium levels and about 40–55% on Nightmare levels;
  - the casual bot (random legal swaps) won level 1 in 100% of 200 games, level 2 in 95% and level 3 in 91%.
- **Unity tests**: all 17 EditMode NUnit tests pass when run against a minimal NUnit stand-in. They include `LevelOne_IsBeginnerEasy` and `Progress_SavesSettings_AndReadsOldSaves`.
- **Compile check** (`CompileCheck/check.sh`): every runtime script compiles with Roslyn at C# 9 against signature stubs of the Unity API. It passes for the old and the new Input System, and with `UNITY_ANDROID` defined (the haptics code).
- **Art previews** (`ArtPreview`): all sprites rendered to PNG sheets.
- **Screen check**: `ArtPreview/export.sh <dir> <webRoot>` exports the levels and every sprite for the web build of the game and converts the sprites to WebP. The web build uses the same layout numbers in 1080x1920 frame units. `ArtPreview/out/gameplay_screen.png` is a real-browser screenshot of that build, compared side by side with the reference.

If Unity shows a compile error or something looks off, send the Console message and it can be fixed quickly.
