# Prototype kit

**Date:** 2026-12-05
**Status:** Implemented

## 1. The problem

Small polished prototypes, built with uGUI entirely from code and tested by unwatched strangers, all
need the same frame around the game: a pixel-art UI kit, a tooltip that never clips, a quit menu that
also hands over the play log, a title screen, a drop-in banner, button feedback, a sound player, a
Windows build that ends in a zip, and a way to take marketing screenshots in batchmode. The first such
prototype wrote all of it inline, mixed with its own layout and item names. The next prototype, a 2D
crafting roguelite, should start from a package instead of a copy.

## 2. Intent, goals and non-goals

**Intent.** One package a new prototype adds in a line, so the first afternoon goes to the game rather
than to the frame. It ships code only: every sprite, font and clip is the consumer's, passed in.

Goals:

- Every piece works with no art at all (plain colours, Unity's built-in font), and looks right once a
  theme supplies 9-slice sprites, a font and a click sound.
- Each piece is usable on its own; none needs a scene, a prefab or a specific game object layout.
- The tooltip keeps its guarantee: the text always fits inside the sprite's writable area, its last
  line is never dropped, and the box stays on screen, at any UI scale.
- Behaviour that strangers' feedback shaped is kept: the quit menu asks first, sits over everything,
  copies the play log without quitting, and says when there is nothing to copy.

Non-goals:

- A game framework: no state machine, no scene flow, no service wiring. The consumer's controller
  creates the pieces and calls them.
- Any art, audio or font. The repository is public and MIT; bought packs forbid redistribution.
- Layout beyond what each piece owns. The consumer's screens stay in the consumer.

Anti-goals:

- A piece that only works with one game's screen layout.
- Hidden global behaviour: nothing runs on load unless the consumer calls it.

## 3. Approaches

1. **One package, `com.arman.prototype-kit`** — runtime, editor and two test assemblies. A
   prototype adds one line. The pieces change together (they share the theme and the sound player), so
   one version fits them.
2. **Several small packages** (UI kit, play log, build tools) — finer versioning, but every prototype
   would add all of them anyway, the release tooling would cascade bumps between them, and the theme
   would have to live in a shared base package.
3. **Extend `com.arman.ui-management`** — that package is a window stack built on prefabs and UniTask;
   the kit builds from code with no prefabs. Merging them would give one package two opposite styles.

**Chosen: 1.** The pieces are used together and change together, and the repo's rules ask for the
simplest design that fits.

## 4. Package

| Item           | Value                                                                   |
| -------------- | ----------------------------------------------------------------------- |
| Folder         | `Packages/PrototypeKit`                                                 |
| Id             | `com.arman.prototype-kit`                                               |
| Version        | `0.1.0`                                                                 |
| Unity          | `6000.0`                                                                |
| Dependencies   | `com.unity.ugui` `2.0.0`, `com.unity.inputsystem` `1.11.0`              |
| Runtime asmdef | `Arman.PrototypeKit` — references `UnityEngine.UI`, `Unity.InputSystem` |
| Editor asmdef  | `Arman.PrototypeKit.Editor`                                             |
| EditMode tests | `Arman.PrototypeKit.Tests.Editor`                                       |
| PlayMode tests | `Arman.PrototypeKit.Tests.PlayMode`                                     |
| Namespaces     | `Arman.PrototypeKit`, `Arman.PrototypeKit.Editor`                       |

Every asmdef folder carries `csc.rsp` with `-nullable:enable`, like the template.

## 5. Design

All UI sizes are canvas units on a 1920×1080 reference canvas, which is what `UiKit.CreateCanvas`
builds. Pieces take a parent `Transform` and create their own children.

### 5.1 `UiTheme` and `UiKit`

`UiTheme` is a `ScriptableObject` whose fields are all optional: `Font`, `PixelScale` (art pixels to
canvas units, default 4), `PanelSprite`, `ButtonSprite`, `TooltipSprite`, `PanelColor`, `ButtonColor`,
`TextColor`, `AccentColor`, `DangerTint`, `ShadowColor`, `ShadowDistance`, `TooltipTextColor`,
`OverlayColor`, `ClickSound`, `ClickVolume`. A missing sprite means a plain coloured box; a missing font
means Unity's built-in `LegacyRuntime.ttf`. A consumer makes one asset, or builds one in code with
`ScriptableObject.CreateInstance`.

`UiKit` is a static builder: `Theme` (set once at startup; a default theme when unset),
`CreateCanvas(name, sortingOrder)` (screen-space overlay, scale with screen size 1920×1080, expand),
`Rect`, `Stretch`, `Box`, `Label` (theme font and colour, a drop shadow, no raycast), `Skin(image,
sprite)` (9-sliced at `PixelScale`), `Panel`, and `Button` (theme sprite, a tint, uGUI colour
feedback, `ButtonFx`, and the theme's click sound through `SoundPlayer`). `Button` takes `fx: false` for
buttons another script scales.

### 5.2 `Tooltip`

`Tooltip.Create(layer, width)` builds one hidden tooltip on a stretched layer. `Show(richText, at)`
wraps the text at the fixed width, grows the box to the text's preferred height plus the sprite's
9-slice border at `PixelScale` plus a margin, places it `Offset` units above the canvas point, and
clamps it inside the layer's rect less `TopInset` at the top (room for a top bar). The text height is
rounded up and padded so uGUI never drops a last line that does not fit exactly. `Hide()` hides it.

### 5.3 `PlayLog`

A static, timestamped log for unwatched testers in `persistentDataPath/<FileName>`.
`Write(event)` appends `<seconds since start> <event>`, opening each process's first write with
`--- session <local date time> <product> <version>`. It writes nothing in the Editor unless
`WriteInEditor` is set, so play-mode runs never touch a tester's file. `PathOverride` points it
elsewhere (tests). `ReadAll()` returns everything logged, or `""`. IO errors log a warning and never
throw.

### 5.4 `AppHooks`

`AppHooks.Quit` (default: `Application.Quit`, and leaving play mode in the Editor) and
`AppHooks.CopyToClipboard` (default: `GUIUtility.systemCopyBuffer`) are static delegates that tests
replace. Every quit in the kit goes through them.

### 5.5 `QuitMenu`

`QuitMenu.Create(parent, onQuit, options)` builds a full-screen dimmer (blocks clicks) with a panel:
title, subtitle, **Keep playing**, **Quit game** (danger tint, calls `onQuit`), and **Copy play log**.
`QuitMenuOptions` carries the texts and an optional `Subtitle` function, read on every `Show()`.
`Show()` draws it over every sibling and resets the copy label; `Hide()`, `Toggle()` and `IsOpen`
complete it. Copy puts `PlayLog.ReadAll()` on the clipboard through `AppHooks` and says "Copied - thank
you!", or says "Nothing logged yet" when the log is empty. Copying never quits. Button names are stable
(`KeepPlayingButton`, `QuitGameButton`, `CopyLogButton`) so a game's tests can find them.

### 5.6 `TitleScreen`

`TitleScreen.Create(parent, options)` builds a full-screen backdrop (blocks clicks) with an optional
portrait, the title in the accent colour, a tagline, a start button and a quit button.
`TitleScreenOptions` carries the texts, the background colour, the start and quit actions, and
`PortraitFrames`. With two or more frames the portrait holds frame 0 for 0.8–2.2 s, then flickers
through the others for a few frames, and repeats. `Show()` and `Hide()` start and stop that.

### 5.7 `Banner`

`Banner.Create(parent, width)` builds a panel anchored to the top centre, hidden above the screen.
`Show(richText, landSound)` sizes the panel to the text, drops it in with a small overshoot, plays the
sound as it lands, holds, and lifts it away; a second `Show` restarts it. It never takes input.
`IsShowing` reports it.

### 5.8 `ButtonFx`

Grows 6% on hover, squashes to 94% on press, eases back on unscaled time (so it works while the game
is paused), and resets when disabled.

### 5.9 `SoundPlayer`

A component with eight one-shot sources and one looping music source. `SoundPlayer.Play(clip, pitch,
volume)` is static and safe with no player in the scene or a null clip; `Played` reports every call
(tests listen). `PlayMusic(clip, volume)`. `ToggleMute()` silences the `AudioListener` and remembers
the choice in `PlayerPrefs` under `MuteKey`; `Muted` and `MuteChanged` let a button label follow. It
adds an `AudioListener` when the scene has none.

### 5.10 `Hotkeys`

A component that maps keys to actions: `Bind(Key, Action)`, polled with the Input System's
`Keyboard.current` each frame. A prototype binds Esc to the quit menu, M to mute and F11 to the window
toggle; the kit binds nothing by itself.

### 5.11 `WindowMode`

`AtLaunch(nativeW, nativeH)` is borderless fullscreen at the monitor's size; `Toggle(current, nativeW,
nativeH)` switches to a 16:9 window of 80% of the monitor and back. `ApplyAtLaunch()` and
`ToggleNow()` apply them; nothing runs unless the consumer calls them (both no-ops in the Editor).

### 5.12 Juice

`Juice` holds coroutines a caller starts on any `MonoBehaviour`: `Punch` (scale up and ease back),
`Shake` (random offset that decays, restoring the position), `CountUp` (a label's number eases from one
value to another, with an optional per-change callback for a tick sound), and `Arc` (moves a rect along
a quadratic curve). `PopText` is a pooled floating label layer: `Pop(at, text, color)` rises, scales
in, fades and returns the label to the pool. `VignetteSprite.Create(color, strength)` generates a
vignette sprite in code.

### 5.13 `UiCapture`

`UiCapture.CapturePng(canvas, camera, path, width, height)` renders a screen-space canvas to a PNG in
batchmode, where no screen exists: it switches the canvas to screen-space camera (plane distance 5)
and its scaler to constant pixel size at `width / 1920`, renders the camera into a `width`×`height`
render texture, writes the PNG, and restores every setting it changed. `UiCapture.OutputDirectory`
reads the `CAPOUT` environment variable (null when unset). The README shows the throwaway PlayMode
fixture a game writes around it and the `-runTests -testPlatform PlayMode -testFilter` command line.

### 5.14 Editor: `WindowsBuild`

`WindowsBuild.Build(options)` builds a 64-bit Windows player and returns the report. `WindowsBuildOptions`
has `ProductName` and `CompanyName` (applied to `PlayerSettings`, which also places the play log; empty
keeps the project's, so a build never moves the log folder),
`ExeName`, `OutputDirectory` (default `Builds/<ExeName>`), `Scenes` (default: the enabled build
scenes), `ExtraFiles` (copied next to the exe — a credits file, a font licence), `ZipPath` (null for
no zip), `Development`, and `ShowSplash` (default off: the game opens on its own title). After a
successful build it copies the extra files and zips the output folder, replacing an old zip. A
failure logs an error and, in batchmode, exits with code 1. `WindowsBuild.BuildFromCommandLine` is an
`-executeMethod` entry that builds `Builds/<Exe>/<Exe>.exe` and `Builds/<Exe>-v<version>.zip` from
`PlayerSettings`, where `<Exe>` is the product name's letters and digits; `-development` makes a
development build, and a `CREDITS.txt` in the project root ships beside the exe.

### 5.15 Editor: `PixelArtImporter`

An `AssetPostprocessor` whose base class does nothing (Unity instantiates every postprocessor type, so it
cannot be abstract). A subclass names a `Folder` and, optionally, a 9-slice `Border(fileName)`
(left, bottom, right, top in art pixels); every PNG under that folder imports as a point-filtered,
uncompressed, mip-free single sprite with that border. `Version` lets a subclass force a re-import when
its borders change.

### 5.16 Editor: `SceneScaffold`

`SceneScaffold.Build(scenePath, background, rootComponents)` creates an empty scene with an orthographic
main camera, an `EventSystem` with the Input System UI module, and one root object carrying the given
components; it saves the scene and makes it the only build scene. A game's own scene builder calls it
and then wires its assets.

## 6. Left out

- **Item cards, the deal sheet, the case panel, the tally, the adventurer and customer walks, coin
  bursts and price flares.** They are the first prototype's screens and rules; the generic motions in
  them are `Juice` and `PopText`.
- **The dev-cheat menu and the input-handling project switch.** Both exist for the Development Console
  package, which a game adds on its own.
- **Per-cue sound enums and volumes.** A cue list is a game's content; `SoundPlayer` takes clips.
- **Music loading by name.** `PlayMusic` takes a clip.

## 7. Testing

TDD throughout. EditMode tests cover `PlayLog`, `WindowMode`, `VignetteSprite`, `UiKit` and `UiTheme`
defaults, `WindowsBuild`'s option resolution and packaging step (copy and zip on a temp folder; no
player build), `PixelArtImporter` on a generated PNG under a temporary `Assets/` folder, and
`SceneScaffold` on a temporary scene. PlayMode tests cover the tooltip fit across UI scales and both
screen-space modes, the quit menu, the title screen, the banner, `ButtonFx`, `SoundPlayer`, `Hotkeys`'
dispatch, the juice coroutines, `PopText` pooling, and `UiCapture` (a coloured box read back from the
PNG; ignored when there is no graphics device). Test art is `Texture2D` made in code, and text uses the
built-in font.

## 8. Calls made without the user

The user delegated these calls; each is open to correction.

1. One package, not several (§3).
2. Id `com.arman.prototype-kit`, folder `PrototypeKit`, version `0.1.0`.
3. Minimum Unity `6000.0`, the editor line the prototypes use.
4. Hard dependency on the Input System, for `Hotkeys`; every prototype uses it, and the sandbox project
   runs Input System only.
5. The theme is a `ScriptableObject` held in one static (`UiKit.Theme`) rather than passed to every call.
6. `TesterLog` is renamed `PlayLog`, its file name is the consumer's, and each session line carries the
   product name and version.
7. Quit and clipboard hooks move out of the game controller into `AppHooks`; in the Editor, quit leaves
   play mode.
8. Tooltip padding derives from the sprite's border instead of constants; the top inset and offset are
   fields.
9. The banner auto-sizes to its text instead of the first prototype's two fixed heights.
10. The window-mode switch is opt-in; the first prototype ran it on load.
11. Sprite import is a postprocessor a game subclasses with its folder and borders; the base is a
    concrete no-op because Unity rejects an abstract one.
12. The scene builder keeps only the generic scaffold (camera, event system, root components, build
    settings).
13. `PopText` pools with `UnityEngine.Pool.ObjectPool` instead of depending on `com.arman.object-pooling`,
    so the kit has no in-repo dependency to cascade on release.
14. `WindowsBuild` adds a zip step and a no-argument command-line entry, which the first prototype did
    by hand.
15. Capture is a runtime helper plus a README recipe, not a shipped test fixture, so it runs in any
    game's own PlayMode test assembly.
