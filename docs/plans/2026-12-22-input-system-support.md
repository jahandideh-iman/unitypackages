# Input System Support Implementation Plan

**Status:** Implemented

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** UI Management and Development Console work in projects that use only the Input System, with no change for projects on legacy input.

**Architecture:** Each package gets one small internal class that hides which input API is used, chosen at compile time. `UIManager` and `DevelopmentConsolePanel` call that class instead of `UnityEngine.Input`.

**Tech Stack:** Unity 6000.5.10f1, C# with `-nullable:enable`, Input System 1.20.0 and its `InputTestFixture`, NUnit PlayMode tests.

**Spec:** [`docs/specs/2026-12-22-input-system-support-design.md`](../specs/2026-12-22-input-system-support-design.md)

## Global Constraints

- **Worktree:** `.worktrees/input-system-support`, branch `feat/input-system-support`, one pull request into `dev`. Run git as `git -C <path>`.
- **Quote paths:** `Packages/UI Management` has a space.
- **Never hand-create a `.meta`.** Unity writes it during the next test run; commit it with its file.
- **No new entry in either `package.json`.** The Input System stays optional.
- **No public API change.** `[ShortCut]` keeps `KeyCode`.
- **No version bump, `prepare` or tag.** Changelog entries go under `## [Unreleased]`.
- **The condition for the Input System branch** is exactly `ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER && ARMAN_INPUT_SYSTEM`. Everything else uses `UnityEngine.Input`.
- **Commits:** Conventional Commits, ending with the session's attribution lines.

**Asmdef entries**, the same for every assembly a task names:

```json
"references": ["Unity.InputSystem"],
"versionDefines": [
    { "name": "com.unity.inputsystem", "expression": "1.0.0", "define": "ARMAN_INPUT_SYSTEM" }
]
```

Add the reference to the existing list; do not replace it.

## Test commands

Run from the worktree. The first run also imports the project.

```bash
unity test --mode PlayMode --filter "Arman.UIManagement.Tests" --output Library/ui.xml
unity test --mode PlayMode --filter "Arman.DevelopmentConsole.Tests" --output Library/console.xml
```

Exit `0` is a pass, `8` is a failed test, and `6` means nothing ran, usually a compiler error. One project cannot run two at once.

## Review Focus

1. **Back before any main window is set**, for example while the game loads: nothing happens. Task 1, `Back_BeforeAMainWindowIsSet_DoesNothing`.
2. **No keyboard connected**, the normal state on a phone: no exceptions. Task 1 and Task 2, `WithNoKeyboard_NothingIsLogged`.
3. **A keyboard that appears with the key press**, as after a cold start on Android: Back still works. Task 1, `Back_OnAKeyboardThatAppearsWithTheKey_IsNotLost`.
4. **A shortcut on a key the Input System lacks**: one clear error, and the other shortcuts still work. Task 2, `AnUnsupportedKey_LogsOneErrorAndIsSkipped`.
5. **A legacy project without the Input System package**: still compiles and passes. Task 3; this repo's CI cannot see it, because the repo itself uses the Input System only.

---

### Task 1: Back button in UI Management

**Files:**

- Create: `Packages/UI Management/Runtime/Scripts/BackButton.cs`
- Modify: `Packages/UI Management/Runtime/Arman.UIManagement.asmdef`, `Runtime/Scripts/UIManager.cs`, `README.md`, `CHANGELOG.md`
- Test: create `Packages/UI Management/Tests/PlayMode/BackButtonTests.cs`; modify `UIManagerTests.cs` and `Arman.UIManagement.Tests.PlayMode.asmdef` there

**Interfaces:**

- Produces: `internal sealed class BackButton : IDisposable` with `bool ConsumePress()`, in `Arman.UIManagement`. It says whether Back was pressed since the last call, because the action's own `WasPressedThisFrame` stays true for several frames when input is processed less often than frames are rendered.

- [ ] **Step 1: Commit the spec, this plan and the `docs/INDEX.md` row**

`docs: spec and plan for Input System support`

- [ ] **Step 2: Prepare the test assembly**

Add the asmdef entries above to the test asmdef, and also reference `Unity.InputSystem.TestFramework`.

- [ ] **Step 3: Write the failing tests**

Wrap the whole of `BackButtonTests.cs` in `#if ARMAN_INPUT_SYSTEM`, so the legacy check in Task 3 can compile without the package. Build the manager as `UIManagerTests.SetUp` does.

Call `Setup` and `TearDown` of an `InputTestFixture` field around every test. The test runner fails a test when `Update` logs an exception.

Each test is a `[UnityTest]`. Press with `_input.Press(keyboard.escapeKey)`, then `yield return null` three times. Where a keyboard is needed, add it with `InputSystem.AddDevice<Keyboard>()`. The windows count their `OnBackButtonPressed` calls in `BackCount`.

| Test                                                  | Assertion                                                                         |
| ----------------------------------------------------- | --------------------------------------------------------------------------------- |
| `Back_GoesToTheMainWindowOncePerPress`                | `main.BackCount` is 1 while the key stays down; after release and a new press, 2  |
| `Back_WithPopupsOpen_GoesOnlyToTheTopOne`             | top popup 1, popup below 0, main 0                                                |
| `Back_DuringATransition_IsIgnored`                    | popup 0 while its in transition runs                                              |
| `Back_BeforeAMainWindowIsSet_DoesNothing`             | no exceptions                                                                     |
| `Back_OnAKeyboardThatAppearsWithTheKey_IsNotLost`     | manager runs a frame first, then the keyboard is added and pressed; `BackCount` 1 |
| `Back_AfterTheManagerIsDisabledAndEnabled_StillWorks` | `BackCount` 1                                                                     |
| `WithNoKeyboard_NothingIsLogged`                      | `Keyboard.current` is null and there are no exceptions                            |

- [ ] **Step 4: Run the UI Management tests and see the new ones fail**

Expected: exit `8`. Every new test fails with an "Unhandled log message": `You are trying to read Input using the UnityEngine.Input class`.

- [ ] **Step 5: Write `BackButton` and use it**

- Add the asmdef entries to `Arman.UIManagement.asmdef`.
- Input System branch: `new InputAction("Back", InputActionType.Button, "<Keyboard>/escape")`, enabled in the constructor, disabled and disposed in `Dispose`. Do not use `Keyboard.current`; the spec says why, and the class needs a comment saying so.
- Legacy branch: `Input.GetKeyDown(KeyCode.Escape)`, and an empty `Dispose`.
- `UIManager` creates it in `OnEnable`, or in `Update` when a subclass hides `OnEnable` with its own, disposes it in `OnDisable`, and asks it in every `Update`, transitions included. `Update` also returns when `_windowsStack` is empty.

- [ ] **Step 6: Stop switching the manager off in `UIManagerTests`**

Delete `_manager.enabled = false;` from `SetUp`, with the comment above it. Its reason is gone.

- [ ] **Step 7: Run the UI Management tests**

Expected: exit `0`, 34 tests: the 27 existing and 7 new.

- [ ] **Step 8: Update the README and changelog**

Replace the README's "Escape is read through the legacy `Input` class" item with:

```markdown
- **Escape, which is also Android's Back button, works with either input setting.** With the Input System
  as the project's only input handling, it is read from there. Otherwise, "Both" included, it is read
  through the legacy `Input` class.
- **On Android, keep predictive back off** (`PlayerSettings.Android.predictiveBackSupport`). With it on,
  the system handles the back gesture and can close the game before `UIManager` sees it.
```

Changelog, under a new `## [Unreleased]`:

```markdown
### Added

- Support for projects that use only the Input System: `UIManager` reads the back/Escape key through it when it is the project's only input handling. The Input System package stays optional, and other projects keep using the legacy `Input` class.

### Fixed

- Pressing back before `UIManager.SetMainWindow` was called no longer throws.
```

- [ ] **Step 9: Format and commit**

Run `npm run format`, check that only this task's files changed, then commit: `feat(ui-management): read back through the Input System when it is the only input`

---

### Task 2: Shortcuts in Development Console

**Files:**

- Create: `Packages/DevelopmentConsole/Runtime/Scripts/ShortCutKeyboard.cs`, `Runtime/Scripts/AssemblyInfo.cs`
- Modify: `Runtime/Arman.DevelopmentConsole.asmdef`, `Runtime/Scripts/DevelopmentConsolePanel.cs`, `README.md`, `CHANGELOG.md`
- Test: create `Tests/PlayMode/` with `Arman.DevelopmentConsole.Tests.PlayMode.asmdef`, `csc.rsp` (`-nullable:enable`) and `ShortCutTests.cs`

**Interfaces:**

- Produces, in `Arman.DevelopmentConsole`: `internal static class ShortCutKeyboard` with `bool IsSupported(KeyCode)`, `bool WasPressedThisFrame(KeyCode)` and `bool IsPressed(KeyCode)`. In the Input System branch it also has `Key? ToKey(KeyCode)`.
- `AssemblyInfo.cs` holds only `[assembly: InternalsVisibleTo("Arman.DevelopmentConsole.Tests.PlayMode")]`.

- [ ] **Step 1: Create the test assembly**

Model it on `Arman.PrototypeKit.Tests.PlayMode.asmdef`. It references `Arman.DevelopmentConsole`, `Unity.InputSystem`, `Unity.InputSystem.TestFramework`, `UnityEngine.UI` and `UnityEngine.TestRunner`. Add the version define, and `ARMAN_INPUT_SYSTEM` to `defineConstraints`, so the assembly disappears where the package is absent.

- [ ] **Step 2: Write the failing tests**

Use an `InputTestFixture` as in Task 1. Build the panel on an inactive GameObject, give it a `ToolsPanel` canvas, then activate it. The commands under test are:

```csharp
public class TestOptions : DevelopmentOptionsDefinition
{
    public static int Combo;
    public static int Renamed;
    public static int Unsupported;

    [ShortCut(KeyCode.LeftShift, KeyCode.G)]
    public static void RunCombo() => Combo++;

    [ShortCut(KeyCode.LeftControl, KeyCode.Alpha1)]
    public static void RunRenamed() => Renamed++;

    [ShortCut(KeyCode.Mouse0)]
    public static void RunUnsupported() => Unsupported++;
}
```

Reset the counters in `SetUp`. The panel logs the `Mouse0` error whenever it is built, so the helper that builds it expects that log:

```csharp
LogAssert.Expect(LogType.Error, new Regex("RunUnsupported.*Mouse0"));
```

| Test                                        | Assertion                                                                                 |
| ------------------------------------------- | ----------------------------------------------------------------------------------------- |
| `AShortcut_FiresOnceWhenItsLastKeyGoesDown` | Shift alone: `Combo` 0. Then G, three frames, both held: `Combo` 1                        |
| `AKeyNamedDifferently_StillFires`           | `leftCtrlKey` and `digit1Key`: `Renamed` 1                                                |
| `AnUnsupportedKey_LogsOneErrorAndIsSkipped` | the expected error, `Unsupported` 0, and the Shift+G shortcut still fires                 |
| `WithNoKeyboard_NothingIsLogged`            | no exceptions over three frames                                                           |
| `ToKey_MatchesEachKeyCode` (`[TestCase]`)   | the pairs in the table below                                                              |
| `ToKey_HasNoKeyFor` (`[TestCase]`)          | `null` for `None`, `Exclaim`, `Plus`, `Mouse0`, `JoystickButton0`                         |
| `ToKey_NeverReturnsNone`                    | over all `KeyCode` values, each result is `null` or a defined `Key` other than `Key.None` |

| `KeyCode`                                                    | `Key`                                                         |
| ------------------------------------------------------------ | ------------------------------------------------------------- |
| `A`, `F1`, `Space`, `Escape`, `LeftShift`, `UpArrow`         | the same name                                                 |
| `Alpha0`, `Alpha1`, `Alpha9`                                 | `Digit0`, `Digit1`, `Digit9`                                  |
| `Keypad0`, `Keypad9`, `KeypadEnter`, `KeypadPlus`            | `Numpad0`, `Numpad9`, `NumpadEnter`, `NumpadPlus`             |
| `Return`, `BackQuote`, `Numlock`, `Print`, `Menu`            | `Enter`, `Backquote`, `NumLock`, `PrintScreen`, `ContextMenu` |
| `LeftControl`, `RightControl`, `AltGr`                       | `LeftCtrl`, `RightCtrl`, `RightAlt`                           |
| `LeftCommand`, `LeftWindows`, `RightCommand`, `RightWindows` | `LeftMeta`, `LeftMeta`, `RightMeta`, `RightMeta`              |

- [ ] **Step 3: See the tests fail**

First add `AssemblyInfo.cs`, the runtime asmdef entries, and a `ShortCutKeyboard` whose `ToKey` returns `null`, so the tests compile. Leave the panel alone. Run the console tests.

Expected: exit `8`. The shortcut tests fail on the missing error log or on `You are trying to read Input using the UnityEngine.Input class`, and the mapping cases that expect a key fail.

- [ ] **Step 4: Write `ShortCutKeyboard`**

- Input System branch: poll `Keyboard.current`, and answer `false` when it is `null`.
- `ToKey`: offset arithmetic for `Alpha1`–`Alpha9` and `Keypad0`–`Keypad9`. `Digit0` comes **after** `Digit9` in `Key`, so `Alpha0` needs its own case. A `switch` covers the other renamed keys, including the remaining keypad operators. The rest match by name with `Enum.TryParse` followed by `Enum.IsDefined`. `KeyCode.None` is `null`.
- Legacy branch: `Input.GetKeyDown`, `Input.GetKey`, and `IsSupported` always `true`.

- [ ] **Step 5: Use it in the panel**

- `ArePressed` calls `ShortCutKeyboard` in place of `Input`; its logic stays the same.
- `InitShortCuts` checks the keys after the existing `static` check. When one is unsupported, it logs an error and continues with the next method: `Shortcut of {method.Name} in {method.DeclaringType} is skipped: the Input System has no key for KeyCode.{key}.`

- [ ] **Step 6: Run the console tests**

Expected: exit `0`, every test in `ShortCutTests` passed.

- [ ] **Step 7: Stop listening to the log when the panel is destroyed**

The panel subscribes to `Application.logMessageReceived` and never unsubscribes. A destroyed panel goes on invoking `OnErrorDetected`; when that is null, as in a panel built from code, it throws inside the log event and hides later messages from every other listener, the test runner included. Give the test panel an `OnErrorDetected`, add `ADestroyedPanel_StopsListeningForErrors`, and unsubscribe in `OnDestroy`. Commit separately, with a `### Fixed` changelog bullet: `fix(development-console): stop listening to the log when the panel is destroyed`

- [ ] **Step 8: Update the README and changelog**

In the README's "Shortcuts are polled" item, replace "via the legacy `Input` class" with "through the Input System when it is the project's only input handling, and through the legacy `Input` class otherwise". Replace its last sentence with: "With the Input System, a `KeyCode` that has no keyboard key, such as a mouse button, logs an error and its shortcut is skipped, and letters follow their position on a US keyboard."

Changelog, under a new `## [Unreleased]`:

```markdown
### Added

- Support for projects that use only the Input System: `[ShortCut]` combinations are read through it when it is the project's only input handling. A `KeyCode` it has no key for logs an error, and that shortcut is skipped. The Input System package stays optional, and other projects keep using the legacy `Input` class.
```

- [ ] **Step 9: Format and commit**

`feat(development-console): read shortcuts through the Input System when it is the only input`

---

### Task 3: Legacy check and pull request

**Files:**

- Modify: `docs/INDEX.md`, and the `Status` lines of the spec and this plan

- [ ] **Step 1: Run the packages in a legacy project**

This repo never compiles the legacy branches, and existing games on legacy input depend on them. In a temporary folder outside every repository, create a throwaway project:

- copies of `Packages/UI Management` and `Packages/DevelopmentConsole` from the worktree
- this repo's `ProjectVersion.txt`, and its `ProjectSettings.asset` with `activeInputHandler: 0`
- a manifest with the UniTask registry entry, `com.unity.test-framework` 1.7.0 and `com.unity.ugui` 2.5.0, and **without** `com.unity.inputsystem`

Run `unity test --mode PlayMode`. Expected: exit `0`, 27 tests passed, and no `inputsystem` folder in `Library/PackageCache`. Delete the project afterwards.

- [ ] **Step 2: Run everything in the worktree**

The Unity commands share the project, so they run one after another. The others can run alongside.

```bash
unity test --mode EditMode --output Library/editmode-results.xml
unity test --mode PlayMode --output Library/playmode-results.xml
npm run format:check
npm run check:docs
node --test Tools/*.test.mjs
node Tools/upm-release.mjs validate
node Tools/changelog-check.mjs --base origin/dev --head HEAD
```

Expected: every command exits `0`.

- [ ] **Step 3: Set the status to `Implemented`** in the index row, the spec and this plan, then commit: `docs: mark Input System support implemented`

- [ ] **Step 4: Push the branch and open one pull request into `dev`**

Say in the description that the legacy check in Step 1 was run by hand, with its result. Report the URL and stop. The owner merges.

---

## After the merge: release

This is not part of the branch. Follow the [`releasing-packages`](../../.agents/skills/releasing-packages/SKILL.md) skill once the owner asks for it. Expected versions: `com.arman.ui-management` 0.5.0 and `com.arman.development-console` 0.5.0.

1. A `prepare` pull request into `dev`. The owner merges it, and nothing is published.
2. A release pull request from `dev` into `master`. **Merging it publishes both versions permanently**, and only the owner does that.

The first game to use the release checks Back on a phone, including the first press after a cold start.
