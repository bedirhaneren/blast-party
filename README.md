# Blast Party

A physics puzzle game about knocking things off a table with a toy cannon. Aim, fire, and clear
every object in as few shots as you can — the fewer you spend, the more stars you keep.



Built with Unity 6 and URP, shipped to the browser via WebGL.

**▶️ Play it: [blastparty.pages.dev](https://blastparty.pages.dev)**

<p align="center">
  <img src="docs/screenshots/power-up-bar.png" width="320" alt="Blast Party gameplay">
</p>

---

## Table of contents

- [What the game is](#what-the-game-is)
- [How to play](#how-to-play)
- [The screens](#the-screens)
- [Progression](#progression)
- [Objects on the table](#objects-on-the-table)
- [Power-ups](#power-ups)
- [How new things are introduced](#how-new-things-are-introduced)
- [Tech overview](#tech-overview)
- [Project layout](#project-layout)
- [Getting started](#getting-started)
- [Building for the web](#building-for-the-web)
- [Deploying to Cloudflare Pages](#deploying-to-cloudflare-pages)
- [Asset budget](#asset-budget)
- [Tests](#tests)
- [Save data](#save-data)
- [Known gaps](#known-gaps)

---

## What the game is

Every level puts a stack of objects on a table — crates, jam jars, ice cubes, a rubber duck — and
gives you a toy cannon and a limited number of shots. The goal is simple: **clear the table**.

An object counts as cleared when it breaks, or when it falls off the table. That second part is the
heart of the game. You are not really shooting objects; you are shooting *stacks*. A single ball
placed under the right crate brings down four things at once, and the level rewards you for finding
that shot instead of firing four times.

The physics are real, not scripted. Objects spawn asleep so the authored stack holds still, and wake
the moment something actually hits them — so a level looks exactly the way it was designed until you
disturb it, and then behaves however physics says it should.

**The loop:** aim → fire → watch the stack collapse → repeat until the table is empty → collect
stars and coins → next level.

---

## How to play

**Tap (or click) anywhere on the play area.** The cannon turns and fires at that point — there is no
drag, no power meter, no charge-up. One tap, one shot.

- A tap that lands on an object fires straight at it.
- A tap that hits nothing gets pulled back into the play area, so an accidental tap at the sky still
  produces a sensible shot instead of throwing the ball into the void.
- Taps on UI are ignored, so pressing a button never costs you a shot.
- When you are out of shots, tapping does nothing — unless a power-up says otherwise.

A dotted trajectory line previews the arc before you commit.

**Reading the HUD** — the counter at the top is the shots you have left. Power-ups sit down the left
edge with their remaining charges; ones you have not earned yet are greyed out and show the level
that unlocks them.

---

## The screens

| Main menu | Level select |
| :---: | :---: |
| <img src="docs/screenshots/main_menu.png" width="300" alt="Main menu"> | <img src="docs/screenshots/levels.png" width="300" alt="Level select"> |
| Coin balance, settings, and a Shop / Home / Soon navbar. | 25 levels with the stars earned on each. Locked levels stay greyed until the one before is cleared. |

**The level select is a roadmap.** Levels sit on stone pads along a winding road that climbs upward,
level 1 at the bottom, and the map opens on the furthest level you can play. The art is one segment
that stacks without a seam (`Assets/_Project/Art/UI/Roadmap/`), described by a `RoadmapThemeSO`
(`Assets/_Project/ScriptableObjects/Roadmap/`) that says where each level sits on it. A new map theme
(space, winter, ...) is a new segment image plus a new theme asset added to `roadmapThemes` on the
`LevelSelectController`; each theme covers its `segmentCount` segments and the last one repeats.
Each theme also carries its own round level medallions (open and locked), so the buttons change
with the map. The next level to play pulses gently. Removing every theme brings back the old grid.

---

## Progression

**25 hand-authored levels.** Each level is a ScriptableObject
(`Assets/_Project/ScriptableObjects/Levels/`) holding a shot limit, three star thresholds, and the
exact position and rotation of every object on the table.

**Stars are paid for with restraint.** Stars are awarded on *shots left over*, compared against the
level's three thresholds. Clearing the table is the requirement; clearing it efficiently is the
score.

**Coins follow stars** — 100 coins per star, each star paid once. Replaying a level pays only for the
stars you add to your best, so going from one star to three earns 200 coins, but the first level cannot
be farmed for an endless balance.

**The table changes as you go.** The background theme swaps every 10 levels — a palace garden, snowy
mountains, then a volcano island at night — and the scene lighting changes to match. From level 11 the
table itself shifts to make room for a taller camera framing.

<p align="center">
  <img src="docs/screenshots/win_screen.png" width="300" alt="Win screen">
</p>

The win screen pays out the level's coins and shows a progress bar toward the next thing you will
unlock, so there is always a visible reason to play one more level.

---

## Objects on the table

| Object | Behaviour |
| --- | --- |
| **Breakable** | Shatters on a direct hit. Crates, jars, ice. |
| **Fall-off** | Does not break — has to physically leave the table. Nudging it off the edge counts. |
| **Bomb crate** | A crate with a printed fuse number. **Every shot you fire burns one off, whether or not you hit it** — at zero the crate detonates and throws everything stacked around it. Buried in a pile it is worth far more than a direct hit, which is the whole point of it. |

Anything that ends up on the floor clears itself, whether you meant it or not — a jar knocked off the
side would otherwise sit there and keep the level open forever.

---

## Power-ups

Three power-ups unlock as you progress. Each is a ScriptableObject in
`Assets/_Project/ScriptableObjects/PowerUps/`, and each is consumable — you spend a charge to use it.

| Power-up | Unlocks after | What it does |
| --- | --- | --- |
| **Mega Ball** | Level 8 | An oversized ball that ploughs through a stack instead of bouncing off it. |
| **Unlimited Shots** | Level 16 | Fire freely for a limited window — the shot counter stops mattering while it is active. |
| **Missile Mayhem** | Level 22 | Instead of firing the cannon, you tap a target. Three rockets fan out from the cannon and converge on it, and the blast damages everything nearby. |

Extra charges cost 500 coins each, from the **Shop** tab on the main menu or by tapping an empty slot
during a level. A power-up goes on sale once you reach the level that unlocks it.

---

## How new things are introduced

Rather than a wall of text up front, the game introduces things when they first matter:

- **New object types get a popup the first time they appear** — the object, its name, and a line on
  what it does. Shown once, then never again.
- **Mega Ball gets a full interactive walkthrough at level 8.** Shooting is locked until the player
  has actually armed the power-up, because arming it is the thing being taught.
- **Missile Mayhem** reuses that same system with a different final step: you tap a target rather
  than firing the cannon.

<p align="center">
  <img src="docs/screenshots/new-object.png" width="300" alt="New object unlocked">
</p>

---

## Tech overview

| | |
| --- | --- |
| **Engine** | Unity `6000.3.20f1` |
| **Render pipeline** | Universal Render Pipeline 17.3 |
| **Input** | Unity Input System 1.19 (touch and mouse share one path) |
| **3D assets** | glTF (`.glb`) imported through `com.unity.cloud.gltfast` |
| **Target platforms** | WebGL (shipping), Android and iOS modules installed |
| **Orientation** | Portrait |
| **Scripts** | 65 C# files across four assemblies |

**Architecture notes**

- **Service locator** (`Game.Core.ServiceLocator`) holds the long-lived managers — save system,
  progression, economy, audio. `Bootstrap` registers them; the level select and gameplay scenes
  create any that are missing (`PlayerServices`), so they can also be run directly while testing.
- **Assembly definitions** split the code into `Game.Core`, `Game.Gameplay`, `Game.UI` and
  `Game.Editor`, which keeps compile times down and stops UI code leaking into gameplay.
- **Events over polling.** Targets register with a `TargetRegistry`; the registry raises a change
  event; `LevelManager` listens and decides whether the level is won. Nothing scans the scene each
  frame looking for a win.
- **Level transitions are coroutine-driven** and deliberately paced: the loading screen is shown, the
  old level is destroyed, a frame is allowed to pass so destruction actually completes, the new level
  spawns, physics is synced, and only then does the screen lift. This is why the previous level can
  never briefly coexist with the next one.

---

## Project layout

```
Assets/_Project/
├── Art/                 UI sprites, VFX textures, backgrounds
├── Fonts/               TextMesh Pro fonts
├── Materials/
├── Models/              .glb props — cannon, targets, table, projectiles
├── Prefabs/             Targets, projectiles, power-up VFX, UI widgets
├── Scenes/              Bootstrap, MainMenu, LevelSelect, Gameplay
├── ScriptableObjects/
│   ├── Levels/          Level_001 … Level_025
│   └── PowerUps/        Mega Ball, Unlimited Shots, Missile Mayhem
├── Scripts/
│   ├── Aim/             Tap-to-aim, trajectory prediction, cannon recoil
│   ├── Audio/
│   ├── Core/            ServiceLocator, EventBus, SceneLoader, SaveSystem
│   ├── Economy/         Coins
│   ├── Editor/          Level editor window, testing shortcuts
│   ├── Level/           LevelLoader, LevelManager, ShotCounter, star scoring
│   ├── Physics/         Projectile, level-wide physics watchdog
│   ├── PowerUps/        Power-up manager + Missile Mayhem sequence
│   ├── Progression/     Level unlock and completion state
│   ├── Targets/         Target types and the target registry
│   ├── Tutorial/
│   ├── UI/              Screens, HUD, popups, level flow
│   └── VFX/
├── Settings/            URP assets, build profiles
├── Shaders/
├── Tests/               Save, progression, economy and star scoring tests
└── Textures/
```

---

## Getting started

**You need [Git LFS](https://git-lfs.com).** Textures and images are stored in LFS — cloning without
it gives you 130-byte pointer files instead of images, and the project will look broken.

```bash
git lfs install
git clone https://github.com/bedirhaneren/BlastParty.git
cd BlastParty
git lfs pull
```

Then open the project with **Unity 6000.3.20f1** (install the WebGL module if you plan to build for
the browser).

> ### ⚠️ Open `Bootstrap.unity` first
>
> Always open `Assets/_Project/Scenes/Bootstrap.unity` before entering Play Mode. Bootstrap registers
> the core services; starting from `MainMenu`, `LevelSelect` or `Gameplay` on its own leaves the
> game manager unregistered and things fail in confusing ways.

The build scene order matters and is already set:

```
0  Bootstrap
1  MainMenu
2  LevelSelect
3  Gameplay
```

**Jumping to a later level.** `BlastParty → Testing` in the Unity menu bar unlocks every level, tops
up coins and power-up charges, and can restore or reset the save. It writes the same save file the
game does and is editor-only, so it never reaches a player build.

---

## Building for the web

**File → Build Profiles → Web**, then **Build**. Output goes to `WebBuild/`.

Relevant player settings, already configured:

- **Compression:** Brotli
- **Decompression fallback:** **on** — this matters, see below
- **Exception support:** explicitly thrown only
- **Managed stripping:** minimal
- **WebGL template:** `BlastParty` — see below
- **Name files as hashes:** on, so browsers never mix a cached file into a new build

### The page around the game

`Assets/WebGLTemplates/BlastParty/` holds the portrait page the game is played in, and Unity copies it
into every build. Edit it there, not in `WebBuild/`, which the next build overwrites.

- `index.html` frames the canvas at 9:19.5 on every device. It also turns on
  `autoSyncPersistentDataPath`, **without which progress is lost on every page refresh**.
- `_headers` holds the cache rules for Cloudflare Pages.

> **Do not open `index.html` from disk.** WebGL will not run over `file://`. Use Unity's
> *Build and Run*, or serve the folder over HTTP:
>
> ```bash
> cd WebBuild && python -m http.server 8000
> ```

### About decompression fallback

With fallback **on**, Unity names the build files `.unityweb` and decompresses Brotli in JavaScript.
That works on any host with no server configuration, which is why it is enabled.

The trade-off: **never send a `Content-Encoding: br` header for these files.** If you do, the browser
decompresses them once, Unity's loader tries to decompress them again, and the game fails to start.
The `_headers` file in this repo carries that warning for exactly this reason.

If you would rather have the browser decompress natively (faster), turn fallback *off* — the files
become `.br` — and *then* set the encoding headers.

---

## Deploying to Cloudflare Pages

```bash
npx wrangler pages deploy WebBuild --project-name blastparty --branch main
```

Build into an empty folder: with hashed names, files from earlier builds would otherwise pile up and be
uploaded too. `_headers` comes from the template and caches the build files for a year while keeping
`index.html` fresh, so a new deploy reaches returning players immediately.

---

## Asset budget

**Cloudflare Pages rejects any single file over 25 MiB.** For a Unity WebGL build that means
`Build/*.data.unityweb` is a hard ceiling you have to design against — it is currently around
22 MiB, so there is roughly 3 MiB of headroom.

Two rules keep it there, both learned the hard way:

**1. Texture dimensions must be multiples of 4.** BC/DXT block compression cannot handle anything
else, and Unity silently falls back to uncompressed RGBA32 — a `941×1672` background costs 6.3 MB,
the same image at `940×1672` costs 1.2 MB. Same pixels, one column narrower, five times smaller.
If a texture looks unexpectedly expensive, check its dimensions before you touch its resolution.

**2. Textures embedded in a `.glb` cannot be compressed by Unity.** glTFast imports them as
sub-assets, which never receive the TextureImporter settings, so they land in the build raw. Resize
them at the source instead — a 4096px texture inside a `.glb` costs ~89 MB of memory no matter what
the import settings say.

Model meshes are simplified to roughly 10k triangles each before import for the same reason.

If the build starts creeping toward the limit, the next lever is KTX2/BasisU via
`com.unity.cloud.ktx`, which would let the `.glb` textures be GPU-compressed instead of raw.

---

## Tests

**Window → General → Test Runner → PlayMode → Run All.** They save to a temporary folder, so your own
progress is never touched.

---

## Save data

Progress is written as JSON through `Game.Core.SaveSystem` into `Application.persistentDataPath` —
levels unlocked, levels completed, best stars per level, power-up charges, and the coin balance.

A save that cannot be read is copied to `<name>.corrupt.json` and the game starts fresh instead of
failing to launch.

On WebGL that path maps to browser **IndexedDB**, which means:

- Progress is per browser, per origin. Clearing site data resets the game.
- The write is asynchronous, so a player who closes the tab the instant a level ends can lose that
  last result.

---

## Known gaps

- **`RangeError: Maximum call stack size exceeded` on entering level 2 in the web build.** Under
  investigation — not yet reproduced in the editor, and no recursion has been found in the level-load
  path. Building with `Exception support: Full With Stacktrace` turns the anonymous
  `wasm-function[…]` frames into real C# names and is the fastest way in.
- The win screen's **Claim x2** rewarded-ad button is hidden: no ad network is wired up behind it. `Ads/` and `Pooling/` are empty placeholder folders.
- `PowerUpUnlockPopup` and the `Canvas/PowerUpUnlockPanel` object are unreferenced leftovers after
  the unlock banner was removed, and can be deleted.
