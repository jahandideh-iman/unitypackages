# Changelog

All notable changes to this package will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this package adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [0.1.0] - 2026-12-05

First release of _Prototype Kit_.

### Added

- `UiTheme` and `UiKit`: a theme asset and static builders for canvases, boxes, labels, 9-sliced panels and buttons.
- `PlayLog`: a tester's play log with a session line per launch, and `AppHooks` for quitting and the clipboard.
- `WindowMode`: borderless fullscreen at launch and a 16:9 window toggle.
- `Hotkeys`: keys bound to actions through the Input System.
- `SoundPlayer`: pooled one-shot clips, a music loop, and a remembered mute.
- `ButtonFx`: hover and press scaling on unscaled time; `UiKit.Button` adds it and plays the theme's click sound.
- `Tooltip`: a hover tooltip that sizes itself to its rich text, clears the sprite's 9-slice border and stays inside its layer.
- `QuitMenu` and `QuitMenuOptions`: "Leave the game?" over a click-blocking dimmer, on its own canvas above every other, with a **Copy play log** button for unwatched testers.
- `TitleScreen` and `TitleScreenOptions`: a launch screen with an optional flickering portrait, the title, a tagline, and Start and Quit.
- `Banner`: a panel that drops in from the top, holds and lifts away, sized to its text; never takes input.
- `Juice`: `Punch`, `Shake`, `CountUp` and `Arc` coroutines that end in their exact rest state.
- `PopText`: pooled floating labels that pop, rise and fade.
- `VignetteSprite`: a soft edge-darkening sprite generated in code.
- `UiCapture`: renders a canvas to a PNG, also in batchmode, and reads the output folder from `CAPOUT`.
- `WindowsBuild` and `WindowsBuildOptions` (editor): a Windows 64-bit tester build with extra files and a zip, from a menu item or the command line.
- `PixelArtImporter` (editor): subclass it to import a folder as point-filtered sprites with 9-slice borders.
- `SceneScaffold` (editor): builds a game's one scene from code (camera, event system, root) and makes it the build scene.
