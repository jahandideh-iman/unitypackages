# Input System support in UI Management and Development Console

**Date:** 2026-12-22
**Status:** Implemented

## 1. The problem

`UIManager` reads the Back button, and `DevelopmentConsolePanel` reads its shortcuts, through the legacy `UnityEngine.Input` class. In a project whose Active Input Handling is **Input System Package (New)**, that class throws. `UIManager` throws on every frame. The console throws on every frame once a game declares a `[ShortCut]`.

New games use the Input System only, so both packages have to work there. Games on the legacy Input Manager must see no change.

## 2. Scope

In scope:

- Back and shortcuts work with the Input System only.
- Legacy projects keep today's behaviour and need no new package.
- Back pressed before `SetMainWindow` does nothing. Today it throws from an empty window stack.
- A destroyed `DevelopmentConsolePanel` stops listening to Unity's log. Today it stays subscribed, and one built from code, with no `OnErrorDetected`, then throws there and hides later messages from other listeners.

Out of scope:

- The public API. `[ShortCut]` keeps its `KeyCode` parameters.
- The console's example scene, whose `EventSystem` uses the legacy input module.
- Gamepad or rebindable Back.

## 3. Approaches

| Approach                                 | Result                                                                                           |
| ---------------------------------------- | ------------------------------------------------------------------------------------------------ |
| **Choose at compile time (chosen)**      | One package version serves both kinds of project; the Input System stays optional                |
| Depend on the Input System               | Simplest code, but forces the package on legacy games                                            |
| Let the game pass Back in (a new method) | No input code in the package, but every game has to write it, and existing games would lose Back |

## 4. Design

**Which input is used.** The Input System is used only when it is the project's sole input handling and its package is installed. Every other case uses the legacy class, "Both" included, because that is what those projects use today. Each runtime assembly references `Unity.InputSystem` and sets `ARMAN_INPUT_SYSTEM` through a version define. Unity ignores the reference when the package is absent.

**Back.** An internal `BackButton` wraps the choice. With the Input System it is an `InputAction` bound to `<Keyboard>/escape`, which is how Android's Back arrives. It does not poll `Keyboard.current`: on Android that can be `null` until the first key event, and the first Back after a cold start can be lost.

**Shortcuts.** An internal `ShortCutKeyboard` wraps the choice and maps each `KeyCode` to an Input System `Key`. Polling `Keyboard.current` is enough for a development tool. A `KeyCode` with no matching key, such as a mouse button, a joystick button or a shifted symbol like `Exclaim`, logs one error when the panel starts, and its shortcut is skipped.

**Known difference.** The Input System names keys by position on a US keyboard, so on an AZERTY layout `KeyCode.Q` is the key labelled A.

## 5. Evidence

Tried in a throwaway project on Unity 6000.5.10f1 before this was written:

- The unchanged packages throw as described in section 1.
- With the change and the Input System only, Back and a two-key shortcut each fire once per press. Nothing throws with no keyboard. A keyboard that appears together with the key press still delivers it.
- With legacy input and no Input System package, both packages compile and the existing UI Management tests pass.

No phone was involved. The cold-start case has to be checked on a device in the first game that uses the release.
