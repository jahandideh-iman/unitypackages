# Prototype Kit

Code-only uGUI frame for small polished game prototypes. A game builds its whole UI from code, and
the kit supplies the parts every prototype repeats: a theme, builders for panels, labels and buttons,
a tooltip that sizes itself to its text, a title screen, a quit menu where unwatched testers copy
their play log, a drop-in banner, button feedback, a sound player, hotkeys, a window-mode switch,
juice coroutines, a batchmode screenshot helper, and editor tools for the tester build, pixel-art
import and the scene.

The kit ships no art, fonts or audio. Sprites, fonts and clips come in through `UiTheme` fields or
parameters; with none set it draws flat colours in Unity's built-in font.

## What it provides

Namespace `Arman.PrototypeKit`:

| Type                                | Purpose                                                                                                   |
| ----------------------------------- | --------------------------------------------------------------------------------------------------------- |
| `UiTheme`                           | `ScriptableObject` with the font, pixel scale, panel / button / tooltip sprites, colours and click sound. |
| `UiKit`                             | `Theme`, `CreateCanvas`, `Rect`, `Stretch`, `Box`, `Label`, `Skin`, `Panel`, `Button`.                    |
| `Tooltip`                           | `Create(layer)`, `Show(richText, at)`, `Hide()`; wraps, grows to fit and stays inside the layer.          |
| `QuitMenu`, `QuitMenuOptions`       | "Leave the game?" with Keep playing, Quit game and **Copy play log**; `Show`, `Hide`, `Toggle`, `IsOpen`. |
| `TitleScreen`, `TitleScreenOptions` | Title, tagline, Start and Quit, and an optional portrait whose frames flicker now and then.               |
| `Banner`                            | `Show(richText, landSound)`: drops in from the top, holds, lifts away; never takes input.                 |
| `ButtonFx`                          | Hover and press scaling on unscaled time; `UiKit.Button` adds it.                                         |
| `SoundPlayer`                       | `Play(clip, pitch, volume)` on pooled sources, `PlayMusic`, and a mute remembered in `PlayerPrefs`.       |
| `PlayLog`                           | `Write(evt)` to a timestamped tester log under `Application.persistentDataPath`; `ReadAll()`.             |
| `AppHooks`                          | `Quit` and `CopyToClipboard`, swappable for tests.                                                        |
| `Hotkeys`                           | `Bind(Key, Action)` through the Input System.                                                             |
| `WindowMode`                        | `ApplyAtLaunch()` (borderless fullscreen) and `ToggleNow()` (a 16:9 window and back).                     |
| `Juice`                             | `Punch`, `Shake`, `CountUp` and `Arc` coroutines.                                                         |
| `PopText`                           | Pooled floating "+5" labels that pop, rise and fade.                                                      |
| `VignetteSprite`                    | `Create(color, strength)`: a soft edge-darkening sprite made in code.                                     |
| `UiCapture`                         | `CapturePng(canvas, camera, path)`, also in batchmode; `OutputDirectory` reads `CAPOUT`.                  |

Namespace `Arman.PrototypeKit.Editor`:

| Type                                  | Purpose                                                                                              |
| ------------------------------------- | ---------------------------------------------------------------------------------------------------- |
| `WindowsBuild`, `WindowsBuildOptions` | Windows 64-bit tester build, extra files copied beside the exe, and a zip to send.                   |
| `PixelArtImporter`                    | Subclass with a folder; its textures import as point-filtered sprites with 9-slice borders.          |
| `SceneScaffold`                       | `Build(path, background, rootComponents)`: camera, event system and `Root`, as the only build scene. |

## Usage

A bootstrap component on the scene's `Root` builds everything:

```csharp
using Arman.PrototypeKit;
using UnityEngine;
using UnityEngine.InputSystem;

public class Game : MonoBehaviour
{
    [SerializeField] private UiTheme _theme;
    [SerializeField] private Sprite[] _portrait;
    [SerializeField] private AudioClip _bell;

    private void Awake()
    {
        UiKit.Theme = _theme;
        WindowMode.ApplyAtLaunch();
        PlayLog.Write("launched");
        gameObject.AddComponent<SoundPlayer>();

        var canvas = UiKit.CreateCanvas("UI");
        var board = UiKit.Rect(canvas.transform, "Board", Vector2.zero, UiKit.ReferenceResolution);
        var tooltip = Tooltip.Create(board);
        var pops = PopText.Create(board);
        var banner = Banner.Create(canvas.transform);

        var quit = QuitMenu.Create(
            canvas.transform,
            () => AppHooks.Quit(),
            new QuitMenuOptions { Subtitle = () => "This run won't be saved." }
        );
        var title = TitleScreen.Create(
            canvas.transform,
            new TitleScreenOptions
            {
                Title = "My Game",
                Tagline = "One line on what it is.",
                PortraitFrames = _portrait,
                OnStart = () =>
                {
                    PlayLog.Write("title_closed");
                    banner.Show("Floor 1", _bell);
                },
            }
        );
        title.Show();

        var keys = gameObject.AddComponent<Hotkeys>();
        keys.Bind(Key.Escape, quit.Toggle);
        keys.Bind(Key.F11, WindowMode.ToggleNow);
        keys.Bind(Key.M, () => SoundPlayer.Instance?.ToggleMute());
    }
}
```

Juice runs as coroutines on any component:

```csharp
StartCoroutine(Juice.Punch(card));
StartCoroutine(Juice.CountUp(goldLabel, "Gold ", 40, 112, 0.6f, k => SoundPlayer.Play(tick, 1 + 0.4f * k)));
pops.Pop(cardPosition + new Vector2(0, 40), "+12", Color.yellow);
```

An editor script in the game imports its art and builds the scene:

```csharp
using Arman.PrototypeKit.Editor;
using UnityEditor;
using UnityEngine;

public class UiArt : PixelArtImporter
{
    protected override string? Folder => "Assets/Game/Art/UI";

    protected override Vector4 Border(string fileName) =>
        fileName == "Panel.png" ? new Vector4(5, 5, 5, 5) : Vector4.zero;
}

public static class GameMenu
{
    [MenuItem("Game/Rebuild Scene")]
    private static void Rebuild() =>
        SceneScaffold.Build("Assets/Game/Scenes/Game.unity", new Color(0.13f, 0.1f, 0.08f), typeof(Game));
}
```

### Screenshots in batchmode

A Screen Space - Overlay canvas never reaches a camera in batchmode, so `UiCapture` switches the
canvas to Screen Space - Camera (plane distance 5), lays it out at a constant pixel size, renders the
camera into a 1920×1080 render texture, writes the PNG and puts everything back. Put a fixture in the
game's PlayMode test assembly:

```csharp
public class Shots
{
    [UnityTest]
    public IEnumerator Title()
    {
        // ... load the scene, open the title, wait a frame
        yield return null;
        var folder = UiCapture.OutputDirectory ?? "Captures";
        UiCapture.CapturePng(Object.FindFirstObjectByType<Canvas>(), Camera.main, folder + "/title.png");
    }
}
```

Run it with `CAPOUT` set and without `-nographics`:

```sh
CAPOUT="C:/shots" Unity.exe -batchmode -projectPath . -runTests -testPlatform PlayMode \
  -testFilter Shots -testResults Library/shots.xml
```

### Tester build

**Tools > Prototype Kit > Build Windows** builds `Builds/<Product>/<Product>.exe` from the player
settings, copies `CREDITS.txt` from the project root when there is one, and zips the folder to
`Builds/<Product>-v<version>.zip`. `<Product>` is the product name's letters and digits. From the
command line:

```sh
Unity.exe -batchmode -quit -projectPath . \
  -executeMethod Arman.PrototypeKit.Editor.WindowsBuild.BuildFromCommandLine -logFile build.log
```

Add `-development` for a development build. A failed build exits with code 1. For other settings,
call `WindowsBuild.Build(new WindowsBuildOptions { ... })` from the game's own editor code. Names left
empty keep the project's, so the testers' play-log folder never moves.

## Things to know

- **`UiKit.Theme` is one static.** Set it before building any UI; setting it to `null` goes back to a
  default theme. Builders read it when they run, so changing it later doesn't restyle built UI.
- **The play log is off in the Editor.** `PlayLog.Write` does nothing there unless
  `PlayLog.WriteInEditor` is set, so play-testing in the Editor and tests never touch a tester's
  file. It never throws: a failed write becomes a warning.
- **Scaled and unscaled time.** `Banner`, the title portrait's flicker, `Juice` and `PopText` run on
  scaled time and freeze while `Time.timeScale` is 0; `ButtonFx` runs on unscaled time.
- **Sizes are in canvas units at 1920×1080.** `Tooltip.Show` and `PopText.Pop` take points in their
  layer's space; give them a layer sized to `UiKit.ReferenceResolution`.
- **The quit menu sits above everything.** It has its own canvas at sorting order
  `QuitMenu.SortingOrder` (30000), so a banner shown later or another canvas never draws over it or
  takes a click through its dimmer.
- **Nothing owns Esc.** Bind keys yourself with `Hotkeys`, as in the example.
- **Stop a running `Shake` before starting another,** or the second one takes the jolted position as
  home. `StopCoroutine` skips its restore, so reset the position yourself after stopping it.
- **`WindowMode` does nothing in the Editor.**
- **`PixelArtImporter`'s base class does nothing.** Unity creates every postprocessor type, so it
  can't be abstract; a subclass must override `Folder`. Bump `Version` when the settings change.
- **`UiCapture` needs a graphics device.** Under `-nographics` nothing renders.
- **The clipboard is empty in batchmode,** so test the copy button by swapping
  `AppHooks.CopyToClipboard`.
