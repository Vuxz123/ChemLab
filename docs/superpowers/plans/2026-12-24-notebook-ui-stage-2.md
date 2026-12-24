# Notebook UI, Stage 2 (HUD, Options and Dialogs) Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Everything the player sees while working in the laboratory (HUD, options, six dialogs) exists in the notebook interface, works in the preview scene and is covered by tests and pictures.

**Architecture:** Plain C# classes over a `VisualElement`, as in stage 1. Dialogs are `IScreen`s on the `ScreenStack`. What they do goes through the existing game interfaces or a delegate, so tests need no scene. Nothing is connected to the main scene before stage 5.

**Tech Stack:** Unity 6000.4.6f1, UI Toolkit, NUnit (EditMode).

**Spec:** `docs/superpowers/specs/2026-12-24-notebook-ui-design.md`, sections 5, 6 and 8 (step 2). **Style:** `docs/ui-style.md`.

**Execution:** native, a commit after each task, no push (as the owner chose for stage 1).

## Global Constraints

- Everything under "Global Constraints" and "Paths" of the stage 1 plan holds, including: worktree `C:\Users\DPC00176\Chemlab-ui` only, one Unity process at a time, no change to `MainScene 1.unity`, `client/core`, `client/game`, the old `client/ui` classes or `chemlab/engine`.
- Text typed by players or taken from substances and labels is never read as rich text. Only text that code writes may use tags.
- Invariant culture for writing numbers. Typed numbers accept both `1.5` and `1,5`.
- HUD elements do not take clicks (`picking-mode="Ignore"`), except the toolbar.
- New texts are English and live in `UiText` or in the UXML.

## Review Focus

1. A name or label such as `<b>x</b>` or `<size=200>`: shown as typed, in the tooltip, the lists and the dialogs. (Tasks 1, 4, 5)
2. `1,5`, `-1`, `NaN`, `1e99`, empty text as an amount: a comma works, all others give a message and keep the dialog open. (Task 4)
3. A tool that is destroyed, or a vessel that fills up, while its dialog is open: a message, no exception. (Task 4)
4. The list of reactions refreshes every 0.5 s while the player types: text, focus and scroll position stay. (Task 5)
5. The options menu near an edge or on another aspect ratio: completely inside the screen, and `Contains` agrees with the picture. (Task 3)

---

### Task 1: HUD in the middle: point, tooltip, hints, message

**Files:** Create `UITK/Screens/Hud.uxml`, `Hud.uss`, `CODE/HudView.cs`; tests `TESTS/HudViewTests.cs`

**Interfaces (produces):**
- `readonly struct KeyHint { string Key; string Action; }`, constructor `(string key, string action)`
- `HudView(VisualElement root)`: `Point(bool isActive)`, `Show(string target, IEnumerable<KeyHint> hints, string message, string labels = null)`, `Hide()`

- [ ] **Step 1: Failing tests**
  - `Tooltip_ShowsNameAndLabels`: `Show("Beaker", none, null, "Waste\nHCl")` gives `tooltip-name` = `Beaker`, `tooltip-labels` = `Waste\nHCl`
  - `Tooltip_IsHiddenWithoutTexts`: both null gives display None; only labels gives the tooltip without the name
  - `Labels_AreNotRichText`: `enableRichText` is false on name and labels
  - `Hints_AreShownInOrder`: two hints give two `.lab-key` elements; a second `Show` with one hint leaves one
  - `Message_IsHiddenWhenThereIsNone`
  - `Point_ChangesItsClass`: `Point(true)` adds `hud__point--on`, `Point(false)` removes it
  - `Hud_DoesNotTakeClicks`: every element under the root has `PickingMode.Ignore`
- [ ] **Step 2:** run `HudViewTests`, see it fail for the missing type.
- [ ] **Step 3:** implement. The point grows by a USS transition (`scale`, `--time`). Hints are elements that are reused, not a string with tags. New components `lab-key` (key cap in `--hud-key`) and `lab-hud-text` (text in `--hud-ink` with a dark outline), so add both to `components.uss`, the gallery and `docs/ui-style.md`.
- [ ] **Step 4:** run `HudViewTests|UiStyleTests|NotebookComponentTests`, all pass. Commit.

### Task 2: HUD at the edges: time, toolbar, marker of the thing that is searched for

**Files:** Create `CODE/TimeView.cs`, `ToolbarView.cs`, `MarkerView.cs`; extend `Hud.uxml/.uss`; tests in `HudViewTests.cs`

**Interfaces (produces):**
- `TimeView(VisualElement root)`: `Show(string time, string speed, bool isFast)`
- `ToolbarView(VisualElement root, Func<bool> getMotion, Action<bool> setMotion)`: events `LaboratoryChosen`, `MenuChosen`; `SetMenuOpen(bool)`
- `MarkerView(VisualElement root)`: `Show(Vector3 viewportPoint, string title, float meters)`, `Hide()`. Uses `MarkerPlace.Find` with margin 130.

- [ ] **Step 1: Failing tests**
  - `Time_IsOrangeWhenFast`: class `hud__time--fast` follows `isFast`; key T and both texts are shown
  - `Toolbar_TurnsMotionOnAndOff`: starts with the value of `getMotion`, a change calls `setMotion`
  - `Toolbar_TellsWhatWasChosen`
  - `Marker_WritesMetersWithAPoint`: `1.25f` under culture `vi-VN` gives `1.3 m` or `1.2 m` with a point
  - `Marker_PointsToTheThing`: viewport `(0.5, 0.5, 5)` points down over the middle; `(2, 0.5, 5)` stands at the right edge and points right; `(0.5, 0.5, -1)` stands at a side edge
- [ ] **Step 2:** see them fail. **Step 3:** implement. The fast color is a new token `--hud-fast` (`#FF9E40`). The arrow is drawn with `generateVisualContent` in the resolved text color.
- [ ] **Step 4:** run `HudViewTests|UiStyleTests`. Commit.

### Task 3: Options menu

**Files:** Create `CODE/OptionsMenu.cs`; tests `TESTS/OptionsMenuTests.cs`

**Interfaces (produces):** `OptionsMenu : IScreen, IOptionsPanelController`, constructor `(VisualElement root, ScreenStack stack)`; keeps `SetupOptions(IReadOnlyList<(string, Action)>, Vector2 screenPoint)`, `OpenPanel()`, `ClosePanel()`, `IsOpen`, `Contains(Vector2 screenPoint)`. Screen points have their origin at the bottom left.

- [ ] **Step 1: Failing tests** (in a panel of a known size)
  - `Choosing_ClosesFirst`: the action sees `IsOpen == false`
  - `Contains_UsesScreenCoordinates`: true in the middle of the menu, false 10 px outside each side
  - `Menu_StaysInsideTheScreen`: opened at each corner
  - `Esc_ClosesIt`: `stack.TryCloseTop()` closes it
  - `Setup_ReplacesTheOldOptions`
  - `Enter_ChoosesTheFocusedOption`; the first option has the focus after opening
- [ ] **Step 2:** see them fail. **Step 3:** implement with `RuntimePanelUtils.ScreenToPanel` after flipping y; clamp on `GeometryChangedEvent`.
- [ ] **Step 4:** run `OptionsMenuTests|ScreenStackTests`. Commit.

### Task 4: Dialogs with a form: Pour, Name, Add to bottle

**Files:** Create `CODE/Dialog.cs`, `PourDialog.cs`, `NameDialog.cs`, `AddToBottleDialog.cs`, `Amount.cs`; `UITK/Screens/PourDialog.uxml`, `NameDialog.uxml`, `AddToBottleDialog.uxml`, `Dialogs.uss`; tests `TESTS/DialogTests.cs`

**Interfaces (produces):**
- `static class Amount { bool TryRead(string text, out float amount) }`: finite and greater than 0, point or comma
- `abstract class Dialog : IScreen, IOpenablePanel, ICloseablePanel`, constructor `(VisualElement root, ScreenStack stack)`; a shade behind the window takes clicks; focus goes to the first field on opening and stays inside with Tab; a close button
- `PourDialog : Dialog, IPouringPanelController`; `NameDialog : Dialog, INamingPanelController`
- `AddToBottleDialog : Dialog, IAddMoleculePanelController`, constructor adds `Func<Molecule, IReadOnlyList<BottleChoice>> findBottles`
- `BottleChoice(string name, IMixtureContainer liquid, ISolidContainer solid)`

- [ ] **Step 1: Failing tests** with small fake containers
  - `Amount_Reads`: `"1.5"` and `"1,5"` give 1.5; `""`, `"abc"`, `"-1"`, `"0"`, `"NaN"`, `"1e99"`, `"1,000.5"` are refused
  - `Pour_MovesTheAmountAndCloses`, `Pour_WithEnter`
  - `Pour_TellsWhatIsWrong`: not a number; more than `GetPourableVolume()`; more than the room in the target. Each sets `Error`, pours nothing and stays open
  - `Pour_IntoADestroyedVessel_TellsIt`
  - `Name_StartsWithTheOldName`, `Name_IsTrimmed`, `Name_CanBeEmpty`
  - `AddToBottle_LiquidFitsTheBottle`: above `GetMaxVolume()` is refused; the right amount calls `SetMixture` and `SetVolume`
  - `AddToBottle_SolidGoesInAsMoles`
  - `AddToBottle_WithoutAnEmptyBottle_TellsIt`
  - `AddToBottle_RemovesABottleThatWasFilled`
  - `Reopening_ForgetsTheOldTextAndError`
- [ ] **Step 2:** see them fail. **Step 3:** implement. Volumes are typed in mL, as everywhere else in the game, while containers count in liters: divide by 1000 (the old panels took liters without saying so). Solids are typed in mol.
- [ ] **Step 4:** run `DialogTests|UiStyleTests`. Commit.

### Task 5: Dialogs with a search: Find, Substances, Reactions

**Files:** Create `CODE/SearchDialog.cs`, `FindDialog.cs`, `SubstanceDialog.cs`, `ReactionDialog.cs`, `LabRow.cs`; `UITK/Screens/SearchDialog.uxml`; tests `TESTS/SearchDialogTests.cs`. Move the row code of `CompoundsScreen` to `LabRow`.

**Interfaces (produces):**
- `static class LabRow { VisualElement Make(); void Bind(VisualElement row, string text, string detail, bool isDetailRich = false); }`
- `abstract class SearchDialog<T> : Dialog`: `Shown`, `Search(string)`, `Refresh()`, `Say(string)`; abstract `GetAll`, `Find`, `Describe`, `Choose`
- `FindDialog(root, stack)`: `OpenPanel(Func<List<FoundItem>> getItems, Action<FoundItem> track)`
- `SubstanceDialog(root, stack)`: `SetupPanel(Func<List<Substance>> getSubstances, Func<Substance, bool> tryHandOut)`
- `ReactionDialog(root, stack)`: `OpenPanel(Func<List<ReactionSpot>> getSpots, Action<ReactionSpot> follow)`; refreshes itself every 500 ms while open

Stage 5 passes `LabFinder`, `SubstanceStore` and `Chalkboard` methods to these.

- [ ] **Step 1: Failing tests** with a dialog of strings, then the three real ones as far as their data can be made without a scene
  - `Typing_ShortensTheList`, `Enter_ChoosesTheFirst`, `Enter_WithoutAResult_DoesNothing`
  - `Clicking_ChoosesTheRow`
  - `Refresh_KeepsTextAndFocus`
  - `Names_AreNotRichText`
  - `Opening_StartsWithAnEmptySearch`
  - `FullCounter_KeepsTheDialogOpen`: message `The counter is full, remove a jar first`
  - `Reactions_StopRefreshingWhenClosed`
- [ ] **Step 2:** see them fail. **Step 3:** implement with `ListView`.
- [ ] **Step 4:** run `SearchDialogTests|CompoundsScreenTests|UiStyleTests`. Commit.

### Task 6: Preview, pictures and guide

**Files:** Modify `CODE/NotebookPreview.cs`, `TOOLS/NotebookPreviewBuilder.cs`, `TESTS/NotebookShotTests.cs`, `docs/ui-style.md`; rebuild `NotebookPreview.unity`

- [ ] **Step 1:** add shots `hud`, `hud-long` (longest name, three labels, five hints), `options`, `pour`, `pour-error`, `name`, `add-to-bottle`, `find`, `reactions-empty`, with a bright and a dark half behind the HUD. Extend `FindOutside` from `.lab-page` to the HUD and `.lab-window`. Run `NotebookShotTests`, see it fail for the missing shots.
- [ ] **Step 2:** build the preview with fake data and pass the test.
- [ ] **Step 3:** look at every picture in three sizes. Fix what is cut, overlaps, is hard to read or covers the middle of the view. Repeat until nothing is left.
- [ ] **Step 4:** update the guide: HUD, dialogs, options, search dialogs, `Amount.TryRead`.
- [ ] **Step 5:** run the whole `Chemlab.Client.Tests` assembly; `git diff --stat 6a14889 -- "Assets/Scenes/MainScene 1.unity"` prints nothing. Commit.

Then the final review of the stage, one fix pass, and the pictures for the owner.
