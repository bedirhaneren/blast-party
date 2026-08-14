# Blast Party

A physics puzzle game about knocking things off a table with a toy cannon. Aim, fire, and clear
every object in as few shots as you can — the fewer you spend, the more stars you keep.

Built with Unity 6 and URP, shipped to the browser via WebGL.

**▶️ Play it: [blastparty.pages.dev](https://blastparty.pages.dev)**

<!-- SCREENSHOT: hero shot — gameplay mid-level, cannon aimed, trajectory line visible, objects stacked on the table -->
![Blast Party gameplay](docs/screenshots/hero.png)

---

## Table of contents

- [What the game is](#what-the-game-is)
- [How to play](#how-to-play)
- [Screenshots](#screenshots)
- [Progression](#progression)
- [Objects on the table](#objects-on-the-table)
- [Power-ups](#power-ups)
- [Teaching the player](#teaching-the-player)
- [Tech overview](#tech-overview)
- [Project layout](#project-layout)
- [Getting started](#getting-started)
- [Building for the web](#building-for-the-web)
- [Deploying to Cloudflare Pages](#deploying-to-cloudflare-pages)
- [Asset budget](#asset-budget)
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

<!-- SCREENSHOT: close-up of the cannon with the trajectory line drawn toward a stack -->
![Aiming and the trajectory preview](docs/screenshots/aiming.png)

---

## Screenshots

> **Note for whoever adds these:** drop the image files into `docs/screenshots/` using exactly the
> filenames below and they will appear here automatically. Portrait shots look best at around
> 720×1560; the table is framed for a phone screen. PNG or JPG both work.

| File | What it should show |
| --- | --- |
| `hero.png` | The money shot. Mid-level gameplay, cannon aimed, trajectory line visible, a good stack on the table. Used at the top of this README. |
| `aiming.png` | Close-up of the cannon and the dotted trajectory arc pointing at a stack. |
| `main-menu.png` | The main menu with the logo and play button. |
| `level-select.png` | The level select grid, showing a mix of locked, unlocked and completed levels with their stars. |
| `win-screen.png` | The win screen with stars awarded, coins earned, and the next-feature progress bar. |
| `power-up-bar.png` | The gameplay HUD with the power-up slots, ideally with at least one unlocked and one still locked. |
| `missile-mayhem.png` | Missile Mayhem mid-sequence — crosshair on a target, or the three rockets in flight. |
| `bomb-crate.png` | A bomb crate buried in a stack, fuse number visible. |
| `new-object-popup.png` | The "new object unlocked" popup that introduces a new object type. |

<!-- SCREENSHOT: main menu -->
| Main menu | Level select |
| --- | --- |
| ![Main menu](docs/screenshots/main-menu.png) | ![Level select](docs/screenshots/level-select.png) |

| Win screen | Power-up bar |
| --- | --- |
| ![Win screen](docs/screenshots/win-screen.png) | ![Power-up bar](docs/screenshots/power-up-bar.png) |

---

## Progression

**25 hand-authored levels.** Each level is a ScriptableObject (`Assets/_Project/ScriptableObjects/Levels/`)
holding a shot limit, three star thresholds, and the exact position and rotation of every object on
the table.

**Stars are paid for with restraint.** Stars are awarded on *shots left over*, compared against the
level's three thresholds. Clearing the table is the requirement; clearing it efficiently is the
score.

**Coins follow stars** — 100 coins per star, awarded once. Replaying a level you have already beaten
pays nothing, so the first level cannot be farmed for an endless balance.

Levels unlock in order: finish one, the next opens.

**The table changes as you go.** The background theme swaps every 10 levels, and from level 11 the
table itself shifts back to make room for a taller camera framing.

---

## Objects on the table

| Object | Behaviour |
| --- | --- |
| **Breakable** | Shatters on a direct hit. Crates, jars, ice. |
| **Fall-off** | Does not break — has to physically leave the table. Nudging it off the edge counts. |
| **Bomb crate** | A crate with a printed fuse. **Every shot you fire burns one off, whether or not you hit it** — at zero it detonates and throws everything stacked around it. Buried in a pile it is worth far more than a direct hit, which is the whole point of it. |

Anything that ends up on the floor clears itself, whether you meant it or not — a jar knocked off the
side would otherwise sit there and keep the level open forever.

<!-- SCREENSHOT: bomb crate in a stack -->
![Bomb crate](docs/screenshots/bomb-crate.png)

---

## Power-ups

Three power-ups unlock as you progress. Each is a ScriptableObject in
`Assets/_Project/ScriptableObjects/PowerUps/`.

| Power-up | Unlocks after | What it does |
| --- | --- | --- |
| **Mega Ball** | Level 8 | An oversized ball that ploughs through a stack instead of bouncing off it. |
| **Unlimited Shots** | Level 16 | Fire freely for a limited window — the shot counter stops mattering while it is active. |
| **Missile Mayhem** | Level 22 | Instead of firing the cannon, you tap a target. Three rockets fan out from the cannon and converge on it, and the blast damages everything nearby. |

<!-- SCREENSHOT: missile mayhem -->
![Missile Mayhem](docs/screenshots/missile-mayhem.png)

---

## Teaching the player

Rather than a wall of tutorial text up front, the game introduces things when they first matter:

- **Mega Ball gets a full interactive tutorial at level 8.** Shooting is locked until the player has
  actually armed the power-up, because arming it is the thing being taught.
- **Missile Mayhem** reuses the same tutorial system with a different final step: you tap a target
  rather than firing the cannon.
- **New object types get a popup the first time they appear** — icon, name, and a one-line
  description of what the thing does. Shown once per object, then never again.
- **The win screen teases what is coming next**, with a progress bar toward the next unlock, so there
  is always a visible reason to play one more level.

<!-- SCREENSHOT: new object unlocked popup -->
![New object unlocked](docs/screenshots/new-object-popup.png)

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
| **Scripts** | 65 C# files across 17 assemblies/folders |

**Architecture notes**

- **Service locator** (`Game.Core.ServiceLocator`) holds the long-lived managers — save system,
  progression, economy, audio. `Bootstrap` registers them; the gameplay scene creates any that are
  missing so the scene can also be run directly while testing.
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

---

## Building for the web

**File → Build Profiles → Web**, then **Build**. Output goes to `WebBuild/`.

Relevant player settings, already configured:

- **Compression:** Brotli
- **Decompression fallback:** **on** — this matters, see below
- **Exception support:** explicitly thrown only
- **Managed stripping:** minimal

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

`WebBuild/_headers` sets long cache lifetimes for the build files and keeps `index.html` uncached, so
a new deploy goes live immediately. **It has to be present inside the deployed folder** — keep a copy
somewhere safe, because a clean rebuild into an empty directory will not recreate it.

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

## Save data

Progress is written as JSON through `Game.Core.SaveSystem` into `Application.persistentDataPath` —
levels unlocked, levels completed, best stars per level, and the coin balance.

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
- `Ads/` and `Pooling/` are empty placeholder folders. The win screen has art for a rewarded-ad
  "double your coins" button, but no ad network is wired up.
- `PowerUpUnlockPopup` and the `Canvas/PowerUpUnlockPanel` object are unreferenced leftovers after
  the unlock banner was removed, and can be deleted.
