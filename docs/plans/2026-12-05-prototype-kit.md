# Prototype kit — Implementation Plan

**Status:** Implemented

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Add `com.arman.prototype-kit`, a code-only package of the uGUI frame a small polished prototype needs: theme and UI builders, tooltip, quit menu with play-log copy, play log, title screen, banner, button feedback, sound player, hotkeys, window mode, juice, batchmode capture, and editor build, import and scene tools.

**Architecture:** One embedded package, `Packages/PrototypeKit`, with a runtime assembly (static builders plus small `MonoBehaviour`s that each create their own children under a parent the caller passes), an editor assembly, and EditMode and PlayMode test assemblies. A static `UiKit.Theme` (`UiTheme` `ScriptableObject`) supplies every sprite, font and sound; with none set, pieces draw as plain colours in the built-in font.

**Tech Stack:** Unity 6000.5 (`ProjectSettings/ProjectVersion.txt`), C# with `-nullable:enable`, uGUI (`com.unity.ugui`), Input System (`com.unity.inputsystem`), NUnit via `com.unity.test-framework`.

**Spec:** [`docs/specs/2026-12-05-prototype-kit-design.md`](../specs/2026-12-05-prototype-kit-design.md)

## Global Constraints

- **Worktree:** `.worktrees/prototype-kit`, branch `feat/prototype-kit`. Run git as `git -C <path>`. Commit locally only: this run does not push, open a pull request, tag or merge.
- **Code only.** No sprite, font, audio or other art file enters the package. Tests make textures with `new Texture2D` and use `LegacyRuntime.ttf`.
- **Never hand-create a `.meta`.** Unity generates them on the next test run; commit each file with its `.meta`.
- **Ids:** package `com.arman.prototype-kit` `0.1.0`, `unity` `6000.0`; dependencies `com.unity.ugui` `2.0.0`, `com.unity.inputsystem` `1.11.0`.
- **Asmdefs:** `Arman.PrototypeKit` (refs `UnityEngine.UI`, `Unity.InputSystem`), `Arman.PrototypeKit.Editor`, `Arman.PrototypeKit.Tests.Editor`, `Arman.PrototypeKit.Tests.PlayMode`; test asmdefs set `overrideReferences: true` with `nunit.framework.dll`. Each folder has `csc.rsp` with `-nullable:enable`.
- **Namespaces:** `Arman.PrototypeKit`, `Arman.PrototypeKit.Editor`; tests `Arman.PrototypeKit.Tests.Editor`, `Arman.PrototypeKit.Tests.PlayMode`.
- **Style:** Allman braces, PascalCase public members and serialized auto-properties (`[field: SerializeField] public Font? Font { get; set; }`), `_camelCase` private fields. CSharpier formats `*.cs`.
- **Changelog:** the package is new, so its `CHANGELOG.md` has a `## [0.1.0] - 2026-12-05` section and no `## [Unreleased]` heading.
- **Commits:** Conventional Commits, scope `prototype-kit`, ending with the session's attribution lines.

## Test commands

```bash
unity test --mode EditMode --filter "Arman.PrototypeKit" --output Library/editmode-results.xml
unity test --mode PlayMode --filter "Arman.PrototypeKit" --output Library/playmode-results.xml
```

Exit codes: `0` success, `8` tests ran and failed, `6` no results (compile errors: read the Editor log). Per-test results: `grep -o 'name="[^"]*" [^>]*result="[^"]*"' Library/*-results.xml`.

## Review Focus

1. **A tooltip text taller than the screen** keeps its top edge on screen rather than centring off both ends — Task 4 (`Tooltip_TallerThanTheLayer_PinsToTheTop`).
2. **The play log's folder missing or unwritable** never throws into gameplay — Task 2 (`Write_IntoAMissingFolder_DoesNotThrow`).
3. **A sibling created after the quit menu** (a banner, a late panel) never draws over it once shown — Task 5 (`Show_AfterANewSibling_IsStillOnTop`).
4. **`SoundPlayer.Play` with no player or a null clip** neither throws nor goes unreported — Task 3 (`Play_WithNoPlayerOrClip_IsSafe_AndReported`).
5. **A capture that writes into a folder that does not exist** creates it, and the canvas is restored either way — Task 8 (`CapturePng_CreatesTheFolder_AndRestoresTheCanvas`).

---

### Task 1: Scaffold, theme and builders

**Files:**

- Create: `Packages/PrototypeKit/package.json`, `LICENSE.md`, `README.md` (stub), `CHANGELOG.md`
- Create: `Packages/PrototypeKit/Runtime/Arman.PrototypeKit.asmdef`, `Runtime/csc.rsp`, `Runtime/UiTheme.cs`, `Runtime/UiKit.cs`, `Runtime/ButtonFx.cs` (empty component for now)
- Create: `Packages/PrototypeKit/Editor/Arman.PrototypeKit.Editor.asmdef`, `Editor/csc.rsp`
- Create: `Packages/PrototypeKit/Tests/Editor/Arman.PrototypeKit.Tests.Editor.asmdef`, `csc.rsp`, `UiKitTests.cs`
- Create: `Packages/PrototypeKit/Tests/PlayMode/Arman.PrototypeKit.Tests.PlayMode.asmdef`, `csc.rsp`, `TestArt.cs`
- Modify: `.agents/rules/packages.md` (catalogue row), `README.md` (packages table row), `docs/INDEX.md` (row)

**Interfaces:**

- Produces: `UiTheme : ScriptableObject` with `Font? Font`, `float PixelScale` (4), `Sprite? PanelSprite, ButtonSprite, TooltipSprite`, `Color PanelColor, ButtonColor, TextColor, AccentColor, DangerTint, ShadowColor, TooltipTextColor, OverlayColor`, `Vector2 ShadowDistance` (3, −3), `AudioClip? ClickSound`, `float ClickVolume`; `Font ResolvedFont` (theme font or built-in).
- Produces: `static class UiKit` — `UiTheme Theme { get; set; }` (lazy default when null), `Vector2 ReferenceResolution` (1920×1080), `Canvas CreateCanvas(string name, int sortingOrder = 0)`, `RectTransform Rect(Transform parent, string name, Vector2 pos, Vector2 size, Vector2? anchor = null)`, `void Stretch(RectTransform)`, `Image Box(Transform, string, Vector2, Vector2, Color, Vector2? anchor = null)`, `Text Label(Transform, string text, int fontSize, Vector2 pos, Vector2 size, TextAnchor align = MiddleCenter, Vector2? anchor = null)`, `Image Skin(Image, Sprite?)`, `Image Panel(Transform, string, Vector2, Vector2, Vector2? anchor = null)`, `Button Button(Transform, string, Vector2, Vector2, Color tint, UnityAction onClick, Vector2? anchor = null, bool fx = true)`.
- Produces (tests): `TestArt.SlicedSprite(int size, int border)` — a white `Texture2D` sprite with a uniform 9-slice border.

- [ ] **Step 1:** Write `UiKitTests` (EditMode): `DefaultTheme_UsesTheBuiltInFont_AndPixelScale4`; `Label_UsesTheThemeFont_Colour_AndAShadow_AndTakesNoRaycasts`; `Skin_WithASprite_SlicesItAtThePixelScale` (`type == Sliced`, `pixelsPerUnitMultiplier == 1/PixelScale`); `Skin_WithNoSprite_LeavesTheBoxPlain`; `Panel_WithNoSprite_UsesThePanelColor`; `Button_WithFx_HasButtonFx_AndInvokesOnClick`; `Button_WithoutFx_HasNoButtonFx`; `CreateCanvas_ScalesWithScreenSize_At1920x1080_Expand`. Destroy created objects in `TearDown`; reset `UiKit.Theme = null`.
- [ ] **Step 2:** Run EditMode; expect exit 6 (types missing).
- [ ] **Step 3:** Write the scaffold files and `UiTheme`, `UiKit`, a stub `ButtonFx`. `Button` uses uGUI `ColorBlock` normal/selected 0.88, highlighted 1, pressed 0.72, disabled (0.5, 0.5, 0.5, 0.7), fade 0.06; with `fx` it adds `ButtonFx` and plays `Theme.ClickSound` through `SoundPlayer.Play` (Task 3 — until then, leave the sound call out).
- [ ] **Step 4:** Run EditMode; expect PASS. Unity has generated the `.meta` files.
- [ ] **Step 5:** Add the catalogue, README and INDEX rows; commit with the spec and this plan.

### Task 2: Play log, app hooks, window mode, hotkeys

**Files:**

- Create: `Runtime/PlayLog.cs`, `Runtime/AppHooks.cs`, `Runtime/WindowMode.cs`, `Runtime/Hotkeys.cs`
- Test: `Tests/Editor/PlayLogTests.cs`, `Tests/Editor/WindowModeTests.cs`, `Tests/Editor/HotkeysTests.cs`

**Interfaces:**

- Produces: `static class PlayLog` — `string FileName` (default `"play-log.txt"`), `string? PathOverride`, `bool WriteInEditor`, `string FilePath`, `void Write(string evt)`, `string ReadAll()`, `void ResetSession()` (next write opens a new session line; for tests).
- Produces: `static class AppHooks` — `Action Quit`, `Action<string> CopyToClipboard`.
- Produces: `static class WindowMode` — `readonly struct Choice { int Width, Height; FullScreenMode Mode }`, `Choice AtLaunch(int, int)`, `Choice Toggle(FullScreenMode, int, int)`, `void ApplyAtLaunch()`, `void ToggleNow()`.
- Produces: `class Hotkeys : MonoBehaviour` — `void Bind(Key key, Action action)`, `void Trigger(Key key)` (runs every action bound to the key; `Update` calls it for keys pressed this frame).

- [ ] **Step 1:** Write the tests. `PlayLog`: `Write_InTheEditor_WritesNothing_UnlessAllowed`; `Write_OpensASessionLine_WithProductAndVersion_ThenTimestampedEvents` (regex `^--- session \d{4}-\d\d-\d\d \d\d:\d\d:\d\d .+\n\d+\.\d first\n\d+\.\d second\n$`); `ReadAll_WithNoFile_IsEmpty`; `Write_IntoAMissingFolder_DoesNotThrow` (`LogAssert.Expect(LogType.Warning, new Regex("PlayLog"))`). `WindowMode`: the two Pawnshop cases (2560×1440 → 2048×1152 window; 1920×1200 keeps 16:9 within 80% height; windowed → fullscreen at native). `Hotkeys`: `Trigger_RunsEveryActionBoundToThatKey_AndNoOther`.
- [ ] **Step 2:** Run EditMode; expect exit 6.
- [ ] **Step 3:** Implement. `PlayLog` catches every IO exception and logs `Debug.LogWarning("PlayLog: " + message)`. `AppHooks.Quit` defaults to `Application.Quit`, plus `EditorApplication.isPlaying = false` under `#if UNITY_EDITOR`. `WindowMode` applies via `Screen.SetResolution` with `Screen.mainWindowDisplayInfo`, and is a no-op when `Application.isEditor`. `Hotkeys.Update` reads `Keyboard.current` (null-safe).
- [ ] **Step 4:** Run EditMode; expect PASS.
- [ ] **Step 5:** Commit.

### Task 3: Sound player and button feedback

**Files:**

- Create: `Runtime/SoundPlayer.cs`; complete `Runtime/ButtonFx.cs`; modify `Runtime/UiKit.cs` (click sound)
- Test: `Tests/PlayMode/SoundPlayerTests.cs`, `Tests/PlayMode/ButtonFxTests.cs`

**Interfaces:**

- Produces: `class SoundPlayer : MonoBehaviour` — `static SoundPlayer? Instance`, `static event Action<AudioClip?, float, float>? Played` (clip, pitch, volume), `static void Play(AudioClip? clip, float pitch = 1, float volume = 1)`, `string MuteKey` (default `"Arman.PrototypeKit.Muted"`, set before `Awake` runs via `AddComponent` on an inactive object, or call `LoadMute()` after changing it), `AudioSource Music`, `void PlayMusic(AudioClip clip, float volume = 0.35f)`, `bool Muted`, `event Action<bool>? MuteChanged`, `void ToggleMute()`, `void LoadMute()`.
- Produces: `ButtonFx` constants `Hover = 1.06f`, `Press = 0.94f`.

- [ ] **Step 1:** Write the tests. `Play_WithNoPlayerOrClip_IsSafe_AndReported`; `Play_UsesTheSourcesInTurn` (eight sources; nine plays reuse the first); `ToggleMute_SilencesTheListener_RemembersIt_AndRaisesMuteChanged` (uses a test `MuteKey`, deleted in teardown, and restores `AudioListener.volume`); `Awake_AddsAListener_OnlyWhenTheSceneHasNone`; `PlayMusic_Loops`; `UiKitButton_PlaysTheThemeClickSound` (generated `AudioClip.Create`). `ButtonFx`: `Hover_Grows_Press_Squashes_Exit_Returns` (send `ExecuteEvents` pointer events, wait 0.5 s with `Time.timeScale = 0` to prove unscaled time); `Disable_ResetsTheScale`.
- [ ] **Step 2:** Run PlayMode; expect failures.
- [ ] **Step 3:** Implement from Pawnshop's `Sound` and `ButtonFx`, minus cue enums, Resources loading and the M key.
- [ ] **Step 4:** Run PlayMode; expect PASS.
- [ ] **Step 5:** Commit.

### Task 4: Tooltip

**Files:**

- Create: `Runtime/Tooltip.cs`
- Test: `Tests/PlayMode/TooltipTests.cs`

**Interfaces:**

- Produces: `class Tooltip : MonoBehaviour` — `static Tooltip Create(RectTransform layer, float width = 420, int fontSize = 30)`, `float Offset` (75), `float TopInset` (0), `float Margin` (18), `Text Text`, `void Show(string richText, Vector2 at)`, `void Hide()`, `bool IsShowing`.

- [ ] **Step 1:** Write the tests, with a theme whose `TooltipSprite` is `TestArt.SlicedSprite(32, 7)`: `EveryText_FitsInsideTheWritableArea_AtEveryUiScale` (port of Pawnshop's test: overlay and camera modes × scales 0.3333–2; a set of texts from one word to six wrapped lines with a `<size=36>` heading; asserts preferred height fits, `characterCountVisible` equals an unconstrained generation's, text inside the sprite border × `PixelScale` × lossy scale, box inside ±960×540); `Show_NearAnEdge_StaysOnScreen`; `TopInset_KeepsTheTooltipBelowIt`; `Tooltip_TallerThanTheLayer_PinsToTheTop`; `Hide_HidesIt`; `WithNoSprite_StillFits`.
- [ ] **Step 2:** Run PlayMode; expect failures.
- [ ] **Step 3:** Implement. Padding = `2 × border × PixelScale + Margin` per axis (sprite border, or zero with no sprite); text height `Ceil(preferredHeight) + 2`; clamp x to the layer's half width, y to `halfHeight − TopInset − size.y/2` and then to at least `−halfHeight + size.y/2` only when it fits — when the box is taller than the space, pin its top to the top limit.
- [ ] **Step 4:** Run PlayMode; expect PASS.
- [ ] **Step 5:** Commit.

### Task 5: Quit menu

**Files:**

- Create: `Runtime/QuitMenu.cs` (`QuitMenu`, `QuitMenuOptions`)
- Test: `Tests/PlayMode/QuitMenuTests.cs`

**Interfaces:**

- Consumes: `UiKit`, `PlayLog`, `AppHooks`.
- Produces: `class QuitMenuOptions` — `string Title = "Leave the game?"`, `Func<string>? Subtitle`, `string KeepPlaying = "Keep playing"`, `string QuitLabel = "Quit game"`, `string CopyLog = "Copy play log"`, `string Copied = "Copied - thank you!"`, `string NothingLogged = "Nothing logged yet"`.
- Produces: `class QuitMenu : MonoBehaviour` — `static QuitMenu Create(Transform parent, Action onQuit, QuitMenuOptions? options = null)`, `bool IsOpen`, `void Show()`, `void Hide()`, `void Toggle()`; child names `QuitMenu`, `QuitBox`, `KeepPlayingButton`, `QuitGameButton`, `CopyLogButton`.

- [ ] **Step 1:** Write the tests (swap `AppHooks` and point `PlayLog.PathOverride` at a temp file): `Opens_AsksFirst_KeepPlayingCloses_QuitCallsOnQuit`; `Toggle_OpensAndCloses`; `Show_AfterANewSibling_IsStillOnTop`; `CopyPlayLog_PutsTheWholeLogOnTheClipboard_WithoutQuitting`; `CopyPlayLog_WithNoLog_SaysSo_AndResetsOnReopen`; `Subtitle_IsReadOnEveryShow`; `TheButtons_DoNotOverlap`; `TheDimmer_BlocksClicks` (stretched, `raycastTarget`).
- [ ] **Step 2:** Run PlayMode; expect failures.
- [ ] **Step 3:** Implement from Pawnshop's `QuitMenu` layout (box 800×470; title 60 pt at y 150; subtitle 34 pt at y 80; buttons 320×100 at x ∓180, y −25; copy 460×76 at y −150).
- [ ] **Step 4:** Run PlayMode; expect PASS.
- [ ] **Step 5:** Commit.

### Task 6: Title screen and banner

**Files:**

- Create: `Runtime/TitleScreen.cs` (`TitleScreen`, `TitleScreenOptions`), `Runtime/Banner.cs`
- Test: `Tests/PlayMode/TitleScreenTests.cs`, `Tests/PlayMode/BannerTests.cs`

**Interfaces:**

- Produces: `class TitleScreenOptions` — `string Title`, `string Tagline`, `string StartLabel = "Start"`, `string QuitLabel = "Quit"`, `Action? OnStart`, `Action? OnQuit`, `Sprite[]? PortraitFrames`, `Vector2 PortraitSize` (304×304), `Color Background` (0.07, 0.04, 0.03, 0.97).
- Produces: `class TitleScreen : MonoBehaviour` — `static TitleScreen Create(Transform parent, TitleScreenOptions options)`, `void Show()`, `void Hide()`, `bool IsShowing`, `Image? Portrait`; child names `TitleScreen`, `StartButton`, `QuitButton`, `TitleLabel`, `Portrait`.
- Produces: `class Banner : MonoBehaviour` — `static Banner Create(Transform parent, float width = 1000, int fontSize = 56)`, `float DropSeconds` (0.35), `float HoldSeconds` (1.7), `float ShownY` (−200, anchored to the top centre), `void Show(string richText, AudioClip? landSound = null)`, `bool IsShowing`.

- [ ] **Step 1:** Write the tests. Title: `Show_DrawsOverEverything_AndBlocksClicks`; `StartAndQuit_CallTheirActions`; `Title_UsesTheAccentColour`; `WithFrames_ThePortraitFlickers_AndHideStopsIt` (`Time.timeScale = 10`, see a frame other than 0 within 5 s unscaled, then `Hide` and the portrait stops changing); `WithNoFrames_HasNoPortrait`. Banner: `Show_DropsIn_Holds_AndLiftsAway` (`timeScale = 4`; on screen, then inactive); `Show_GrowsToFitTwoLines`; `NeverTakesInput` (no `Graphic` with `raycastTarget`); `ShowTwice_Restarts_AndEndsHidden`; `Landing_PlaysTheSound` (via `SoundPlayer.Played`).
- [ ] **Step 2:** Run PlayMode; expect failures.
- [ ] **Step 3:** Implement from Pawnshop's `TitleScreen` and `DayBanner` (title 120 pt at y −40; tagline 44 pt at y −130; buttons 340×100 at x ∓200, y −280; banner overshoot `k + 0.12 sin(kπ)`). The banner's height is `text preferredHeight + 10` with a 110 minimum, and it hides at `+height/2 + 10` above the top.
- [ ] **Step 4:** Run PlayMode; expect PASS.
- [ ] **Step 5:** Commit.

### Task 7: Juice, pop text and vignette

**Files:**

- Create: `Runtime/Juice.cs`, `Runtime/PopText.cs`, `Runtime/VignetteSprite.cs`
- Test: `Tests/PlayMode/JuiceTests.cs`, `Tests/Editor/VignetteSpriteTests.cs`

**Interfaces:**

- Produces: `static class Juice` — `IEnumerator Punch(Transform target, float scale = 1.4f, float seconds = 0.25f)`, `IEnumerator Shake(RectTransform target, float pixels = 9, float seconds = 0.25f)`, `IEnumerator CountUp(Text label, string prefix, int from, int to, float seconds, Action<float>? onChange = null)` (progress 0–1, at most every 0.05 s), `IEnumerator Arc(RectTransform target, Vector2 from, Vector2 to, float lift, float seconds)`.
- Produces: `class PopText : MonoBehaviour` — `static PopText Create(RectTransform layer, int fontSize = 40)`, `float Seconds` (0.7), `float Rise` (70), `Text Pop(Vector2 at, string text, Color color)`, `int ActiveCount`.
- Produces: `static class VignetteSprite` — `Sprite Create(Color color, float strength = 0.62f)`.

- [ ] **Step 1:** Write the tests: `Punch_EndsAtScaleOne`; `Shake_MovesThenRestoresThePosition`; `CountUp_EndsOnTheTarget_AndReportsChanges`; `Arc_EndsAtTheTarget_AndRisesInTheMiddle`; `Pop_RisesFadesAndReturnsToThePool` (after `Seconds`, `ActiveCount == 0` and a second pop reuses the label: the layer's child count does not grow). EditMode: `Vignette_IsClearInTheCentre_AndDarkAtTheCorners`.
- [ ] **Step 2:** Run both suites; expect failures.
- [ ] **Step 3:** Implement from Pawnshop's `PriceFlare`, `PricePop`, `CountUp`, `SellReplayer.Coin` and `Vignette`; `PopText` uses `UnityEngine.Pool.ObjectPool<Text>`.
- [ ] **Step 4:** Run both suites; expect PASS.
- [ ] **Step 5:** Commit.

### Task 8: Batchmode capture

**Files:**

- Create: `Runtime/UiCapture.cs`
- Test: `Tests/PlayMode/UiCaptureTests.cs`

**Interfaces:**

- Produces: `static class UiCapture` — `const string OutputVariable = "CAPOUT"`, `string? OutputDirectory`, `void CapturePng(Canvas canvas, Camera camera, string path, int width = 1920, int height = 1080)`.

- [ ] **Step 1:** Write the tests (ignored when `SystemInfo.graphicsDeviceType == Null`): `CapturePng_WritesTheCanvasAtTheRequestedSize` (a red box filling the left half of a dark canvas: the PNG is 1920×1080, red at (480, 540), not red at (1440, 540)); `CapturePng_CreatesTheFolder_AndRestoresTheCanvas` (render mode, camera, plane distance, scaler mode and factor, camera target texture). EditMode-free: `OutputDirectory_ReadsCAPOUT`.
- [ ] **Step 2:** Run PlayMode; expect failures.
- [ ] **Step 3:** Implement: set `ScreenSpaceCamera`, `worldCamera`, `planeDistance = 5`, scaler `ConstantPixelSize` with `scaleFactor = width / 1920f`; `RenderTexture(width, height, 24)`; `camera.targetTexture`; `Canvas.ForceUpdateCanvases()`; `camera.Render()`; `ReadPixels`; `EncodeToPNG`; restore in `finally`.
- [ ] **Step 4:** Run PlayMode; expect PASS.
- [ ] **Step 5:** Commit.

### Task 9: Editor tools

**Files:**

- Create: `Editor/WindowsBuild.cs` (`WindowsBuild`, `WindowsBuildOptions`), `Editor/PixelArtImporter.cs`, `Editor/SceneScaffold.cs`
- Test: `Tests/Editor/WindowsBuildTests.cs`, `Tests/Editor/PixelArtImporterTests.cs`, `Tests/Editor/SceneScaffoldTests.cs`; the test asmdef references `Arman.PrototypeKit.Editor`

**Interfaces:**

- Produces: `class WindowsBuildOptions` — `string ProductName`, `string CompanyName`, `string ExeName`, `string? OutputDirectory`, `string[]? Scenes`, `string[] ExtraFiles`, `string? ZipPath`, `bool Development`, `bool ShowSplash`.
- Produces: `static class WindowsBuild` — `BuildReport? Build(WindowsBuildOptions)`, `BuildPlayerOptions ToPlayerOptions(WindowsBuildOptions)`, `void Package(string outputDirectory, IEnumerable<string> extraFiles, string? zipPath)`, `WindowsBuildOptions FromPlayerSettings()`, `void BuildFromCommandLine()`.
- Produces: `abstract class PixelArtImporter : AssetPostprocessor` — `protected abstract string Folder`, `protected virtual Vector4 Border(string fileName)`, `protected virtual uint Version`.
- Produces: `static class SceneScaffold` — `Scene Build(string scenePath, Color background, params Type[] rootComponents)`; root object named `Root`.

- [ ] **Step 1:** Write the tests: `ToPlayerOptions_TargetsWindows64_IntoBuildsExeName_WithTheEnabledScenes`; `Development_SetsTheDevelopmentFlag`; `Package_CopiesExtraFiles_AndZipsTheFolder_ReplacingAnOldZip` (temp folders; read the zip back with `ZipFile.OpenRead`); `FromPlayerSettings_NamesTheZipAfterProductAndVersion`; `PixelArt_UnderTheFolder_ImportsAsAPointFilteredSlicedSprite` (a test subclass for `Assets/PrototypeKitImporterTest/`, a generated 16×16 PNG named `Panel.png` with border (5, 5, 5, 5); delete the folder in teardown); `PixelArt_OutsideTheFolder_IsLeftAlone`; `SceneScaffold_CreatesCameraEventSystemAndRoot_AndSetsTheBuildScene` (temp scene under `Assets/PrototypeKitSceneTest/`; restore `EditorBuildSettings.scenes`).
- [ ] **Step 2:** Run EditMode; expect exit 6.
- [ ] **Step 3:** Implement from Pawnshop's `BuildScript`, `UiArtImporter` and `SceneBuilder`. `Build` sets `PlayerSettings.companyName`, `productName` and `SplashScreen.show`, and exits 1 in batchmode on failure. Zip with `System.IO.Compression.ZipFile.CreateFromDirectory`.
- [ ] **Step 4:** Run EditMode; expect PASS.
- [ ] **Step 5:** Commit.

### Task 10: Documentation and release checks

**Files:**

- Modify: `Packages/PrototypeKit/README.md` (what it provides, a startup example, the capture recipe and command line, the build command line, things to know), `CHANGELOG.md`, this plan's and the spec's status, `docs/INDEX.md`

- [ ] **Step 1:** Write the README in the repo's voice; the `0.1.0` changelog lists every type.
- [ ] **Step 2:** Run both Unity suites in full (all packages); expect exit 0.
- [ ] **Step 3:** Run `node Tools/upm-release.mjs validate`, `npm run format:check` (after `npm run format`), `npm run check:docs`, `node --test Tools/*.test.mjs`; expect all to pass.
- [ ] **Step 4:** Set the spec, plan and INDEX row to `Implemented`; commit.
