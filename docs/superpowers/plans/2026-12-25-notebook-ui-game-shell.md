# Tooltips, Game Menus and the Swap: Design and Plan

Approved by the owner on 2026-12-25, in the order A, B, C. Works on `feature/notebook-ui`, a commit after each part, no push.
Style: `docs/ui-style.md`. Spec of the notebook: `docs/superpowers/specs/2026-12-24-notebook-ui-design.md`.

**Why:** the player cannot see the state of most tools without opening a window, and the game has no pause, settings, key
list, title screen or way to quit.

**Approaches:** (1) new parts in the notebook style, tooltips in the game code, then the swap: chosen. (2) Build the menus
in the old uGUI first: visible sooner, but thrown away by the swap. (3) Swap first: the tooltips would wait for it.

**Not part of it:** saving, a tutorial, grain forms of solids, leading gas over hot solids. Each needs its own design.

## Constraints

- `client/game` and `client/core` may be changed by adding members. `MainScene 1.unity` only in part C, after a message to
  the Gameplay session. `chemlab/engine` is not changed.
- A tooltip never names a substance in a vessel, pipet or spoon, and never tells the temperature of a liquid.
- Numbers use `CultureInfo.InvariantCulture`. New texts are English, as all others.

## Review Focus

1. A tool on a device (flask under a buret, beaker on a plate or scale): both states, each once.
2. A vessel that is destroyed while gas is led to it.
3. Esc with a dialog, a window, the options menu or nothing open; Esc while typing.
4. The laboratory clock at 3600x when the game is paused, and after it goes on.
5. Settings that cannot be read, or a screen size that the monitor does not have.

## Part A: tooltips

`ToolDescription.Describe(target)` gives a name and a state, `Get` writes them as two lines, `DescribeHeld` tells the state of
the tool in the hand. A state comes from `IGauge.GetReading()`, now also of vessels (`120 / 2500 mL`, and where the gas goes),
hot plate, pipet, spoon, centrifuge, scale and microscope. What a tool stands on is added as `Hot Plate: on, 200 °C`. Devices
of the room are named by their `Landmark`.

## Part B: menus

- `GameSettings` (`PlayerPrefs`): volume, mouse sensitivity, full screen, resolution, head motion. Applied at the start.
- `PauseMenu` (Resume, Settings, Controls, Title screen, Quit), `SettingsDialog`, `ControlsDialog`, `TitleScreen`, as notebook
  screens on `ScreenStack`. Pausing stops the time of the game and the chemistry.
- Esc closes the uppermost screen first, and opens the pause menu when nothing is open.

## Part C: swap

The remaining screens of stage 4, then the notebook replaces the Canvas of `MainScene 1.unity` as in stage 5 of the spec.
