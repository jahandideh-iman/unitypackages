# Changelog

All notable changes to this package will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this package adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [0.5.0] - 2026-12-22

### Added

- Support for projects that use only the Input System: `UIManager` reads the back/Escape key through it when it is the project's only input handling. The Input System package stays optional, and other projects keep using the legacy `Input` class.

### Fixed

- Pressing back before `UIManager.SetMainWindow` was called no longer throws.

## [0.4.0] - 2026-11-01

### Removed

- The camelCase names of public and protected fields, renamed to PascalCase: `Window.uiManager` → `Window.UIManager`. **Breaking** — update references to the new names.

### Changed

- Renamed serialized fields to PascalCase: `Panel.backgroundImage` → `Panel.BackgroundImage`, `PopupWindow.closeOnBackButtonPressed` → `PopupWindow.CloseOnBackButtonPressed`, `UIManager.popupBackgroundPanel` → `UIManager.PopupBackgroundPanel`, `UIManager.sortingOffsetBetweenPopups` → `UIManager.SortingOffsetBetweenPopups`. Each carries `[FormerlySerializedAs]` with its old name, so values already saved in scenes, prefabs and assets keep loading.
- Renamed private fields that Unity does not serialize to `_camelCase`. No public API or serialized data changes.

## [0.3.0] - 2026-10-04

### Added

- `Transition`, an abstract component whose `Play(CancellationToken)` returns a `UniTask`, for animating a popup in or out.
- `PopupWindow.InTransition` and `PopupWindow.OutTransition`, optional transitions that `UIManager` plays when the popup opens and before it destroys the popup on close.
- `UIManager.IsTransitioning`, and a transparent input blocker above all popups that swallows pointer input and the back button while a transition plays.

### Changed

- `UIManager.Close` to allow closing windows that are not focused
- `Window` is abstract. **Breaking** — replace a bare `Window` component with `MainWindow` or a subclass of your own.
- `UIManager.OpenPopUp` and `UIManager.Close` take a `PopupWindow` instead of any `Window`. **Breaking** — pass a `PopupWindow`; the main window is set only through `SetMainWindow`.
- `UIManager.Close` throws `InvalidOperationException` for a popup that is not on the stack or is already closing. **Breaking** — close each popup once, and only one opened through `OpenPopUp`.
- The package depends on `com.cysharp.unitask` 2.5.11.

## [0.2.0] - 2026-09-02

### Added

- A `csc.rsp` response file carrying `-nullable:enable` next to every assembly definition, so nullable reference type annotations are enforced when the package is compiled.

## [0.1.0] - 2026-08-30

First release of _UI Management_.

### Added

- `UIElement`, the base UI component with an `InternalOnDestroy` hook.
- `Window` and its `MainWindow`, `PopupWindow` and `Panel` variants, including sorting order and layer control and `OnBackButtonPressed`.
- `UIManager`, a `Canvas`-level `MonoBehaviour` providing `Init`, `SetMainWindow`, `MainWindow`, `OpenPopUp<T>`, `Close`, `SetMainCamera` and `BackgroundPanel`, and closing the focused window on the back/Escape key.
