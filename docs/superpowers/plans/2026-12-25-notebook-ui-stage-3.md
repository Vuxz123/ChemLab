# Notebook UI, Stage 3 (Information Windows) Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** The three windows with information (what is in a vessel, a molecule, an element) exist in the notebook interface, work in the preview scene and are covered by tests and pictures.

**Architecture:** A new base class `Window : IScreen` for windows without a shade, which the player drags by their header and brings to the front with a click. They keep the interfaces that gameplay calls today. Nothing is connected to the main scene before stage 5.

**Tech Stack:** Unity 6000.4.6f1, UI Toolkit, NUnit (EditMode).

**Spec:** `docs/superpowers/specs/2026-12-24-notebook-ui-design.md`, sections 5, 6 and 8 (step 3). **Style:** `docs/ui-style.md`.

**Execution:** native, a commit after each task, no push (as the owner chose for stage 1).

## Global Constraints

- Everything under "Global Constraints" of the stage 1 and stage 2 plans holds. Paths: UITK, CODE, TOOLS, TESTS as in stage 1.
- `chemlab/engine`, `client/core`, `client/game`, the old `client/ui` classes and `MainScene 1.unity` are not changed. The one exception outside of the notebook is `client/api/ui/element/ElementUtil.cs`, which belongs to the interface and counts electrons wrong.
- Mixtures hold moles per liter, players see moles: the concentration times the volume, once.

## Review Focus

1. A substance disappears or appears while the list is open: no exception, the other rows stay the same elements, with focus and scroll position. (Task 3)
2. The vessel is destroyed or emptied while its window is open: a text, no exception. (Task 3)
3. The molecule window opens over the Compounds page, which uses the same camera: after closing it, the page has its molecule back. (Task 2)
4. A window that is dragged out of the screen, or a screen that gets smaller: the window can always be reached. (Task 1)
5. Elements with subshells of ten and more electrons (Cu, Ag, U), and `R` without any: the diagram has as many electrons as the atomic number. (Task 1)

---

### Task 1: Windows, and the element window

**Files:** Create `CODE/Window.cs`, `ElectronShells.cs`, `ElementWindow.cs`, `ElementWindows.cs`; `UITK/Screens/Windows.uss`, `ElementWindow.uxml`; tests `TESTS/WindowTests.cs`; fix `client/api/ui/element/ElementUtil.cs`

**Interfaces (produces):**
- `abstract class Window : IScreen, IOpenablePanel, ICloseablePanel`, constructor `(VisualElement root, ScreenStack stack)`; the UXML has `window`, `header` and `close-button`; `static Vector2 KeepInside(Vector2 place, Vector2 size, Vector2 room)`; `MoveTo(Vector2)`; `Place`
- `ElectronShells : VisualElement` with `Show(IReadOnlyList<int> shells)`, electrons per shell from the inside, and `Shells`
- `ElementWindow(VisualElement root, ScreenStack stack)`: `Setup(Element element)`
- `ElementWindows(VisualElement layer, VisualTreeAsset asset, ScreenStack stack) : IElementPanelManager`: `OpenNewPanel(Element)`, `Open` (the open windows by element)

- [ ] **Step 1: Failing tests**
  - `Shells_HaveAsManyElectronsAsTheAtomicNumber` for every element; `Copper_HasFullShells`: 2, 8, 18, 1; `RGroup_HasNoShells`
  - `KeepInside_*`: a place left of, above, right of and below the room is moved to the edge; a window larger than the room starts at the upper left
  - `Element_ShowsItsProperties` under `vi-VN`: Copper, Cu, 29, `[Ar] 3d10 4s1`, `63.546`, valences joined with `, `; noble gases show `None`
  - `Elements_OpenOncePerElement`: opening Cu twice gives one window, in front; two elements give two; closing removes the window from the layer and from the stack
  - `Windows_LetClicksThroughBesideThem`: the root ignores picking
  - in `NotebookPlayTests`: dragging the header moves the window and stops at the edge; a pointer down on a covered window brings it to the front; a click on its button still works
- [ ] **Step 2:** see them fail. **Step 3:** implement. Shells and electrons are drawn with `generateVisualContent` in the resolved text color. A second window opens a little beside the last one.
- [ ] **Step 4:** run `WindowTests|UiStyleTests|NotebookPlayTests`. Commit.

### Task 2: Molecule window

**Files:** Create `CODE/CompoundWindow.cs`; `UITK/Screens/CompoundWindow.uxml`; modify `CODE/MoleculeView.cs`; tests in `WindowTests.cs`, `NotebookPlayTests.cs`

**Interfaces (produces):**
- `CompoundWindow(VisualElement root, ScreenStack stack, ITranslator translator, Action<Element> openElement) : Window, ICompoundPanelController`; `View`
- `MoleculeView`: event `Framed`, after the molecule was drawn and its colors are known; `Show` of what it already shows changes nothing

- [ ] **Step 1: Failing tests**
  - `Compound_ListsItsElements`: sulfuric acid lists Hydrogen 2, Oxygen 4, Sulfur 1, with their names; its title is not rich text
  - `Compound_OpensAnElement`: choosing a row calls `openElement`
  - play: the element rows get the colors of `RenderProgram.GetElementColors()`; closing the window gives the camera back to the Compounds page; clicking the window again does not reset the zoom
- [ ] **Step 2:** see them fail. **Step 3:** implement. The color is a swatch beside the name, from the data of the renderer, so it is no signal on its own.
- [ ] **Step 4:** run `WindowTests|MoleculeViewTests|NotebookPlayTests|UiStyleTests`. Commit.

### Task 3: Contents of a vessel

**Files:** Create `CODE/ContentWindow.cs`; `UITK/Screens/ContentWindow.uxml`; add `Amount.WriteMoles(float)`; tests in `WindowTests.cs`, `NotebookPlayTests.cs`

**Interfaces (produces):**
- `ContentWindow(VisualElement root, ScreenStack stack, ITranslator translator, Func<IMixtureContainer, string> getName, Action<Molecule> openMolecule) : Window, IContentPanelController`; `Refresh()`
- `Amount.WriteMoles(float moles)`: three digits with `mol`, `mmol` or `µmol`; below 0.01 µmol `traces`

- [ ] **Step 1: Failing tests**
  - `Moles_AreWritten`: 1.5 → `1.5 mol`, 0.25 → `250 mmol`, 0.0000032 → `3.2 µmol`, 1e-12 → `traces`, 1234.5 → `1230 mol`
  - `Content_MultipliesTheVolumeOnce`: 0.5 L of pure water shows `GetMoles * 0.5`
  - `Content_ShowsTemperatureAndVolume` under `vi-VN`: `25 °C`, `500 mL`
  - `Content_FollowsTheVessel`: a substance that disappears loses its row, a new one gets one at the end, the others keep the same row element
  - `Content_OfAnEmptyVessel`, `Content_OfADestroyedVessel`: a text and no rows
  - `Content_MarksSolids`; `Content_OpensAMolecule`
  - play: the window refreshes itself while it is open and stops when it is closed
- [ ] **Step 2:** see them fail. **Step 3:** implement. It looks at the vessel every 250 ms by its own schedule instead of being a ticker, because a list of tickers must not change while it is ticked.
- [ ] **Step 4:** run `WindowTests|DialogTests|NotebookPlayTests|UiStyleTests`. Commit.

### Task 4: Preview, pictures and guide

**Files:** Modify `CODE/NotebookPreview.cs`, `TOOLS/NotebookPreviewBuilder.cs`, `TESTS/NotebookShotTests.cs`, `docs/ui-style.md`; rebuild `NotebookPreview.unity`

- [ ] **Step 1:** shots `content`, `content-long` (many substances, the longest name), `content-empty`, `compound`, `element` (Cu), `element-heavy` (U), `windows` (all three together); see them fail.
- [ ] **Step 2:** extend the preview, pass, look at every picture in three sizes and fix what is wrong.
- [ ] **Step 3:** guide: when to use a window or a dialog, `Window`, `ElectronShells`, `Amount.WriteMoles`.
- [ ] **Step 4:** the whole `Chemlab.Client.Tests`; the main scene is unchanged. Commit.

Then the final review of the stage, one fix pass, and the pictures for the owner.
