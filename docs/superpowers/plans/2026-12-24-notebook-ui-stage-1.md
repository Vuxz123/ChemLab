# Notebook UI, Stage 1 (Foundation and All Compounds) Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** A UI Toolkit theme, its shared components, a style gallery, automatic style checks and one real screen (All compounds), ready for the owner to judge from screenshots.

**Architecture:** Design tokens live in one USS file; components and screens use only tokens. Screens are plain C# classes that receive their root `VisualElement`. New code lives beside the old uGUI code in `client/ui/notebook` until the scene swap.

**Tech Stack:** Unity 6000.4.6f1, UI Toolkit, TextCore FontAsset, Input System 1.19, NUnit (EditMode).

**Spec:** `docs/superpowers/specs/2026-12-24-notebook-ui-design.md`

**Later plans:** Stages 2 to 5 of spec section 8 get their own plans. They depend on the owner's verdict on this stage, and stages 2 and 5 also on the Gameplay session's commit.

## Global Constraints

- Work only in `C:\Users\DPC00176\Chemlab-ui`, branch `feature/notebook-ui`.
- Do not touch `Assets/Scenes/MainScene 1.unity`, `HandHud.cs`, `TimeHud.cs`, `NamingPanelController.cs`, anything in `client/core` or `client/game`, or `chemlab/engine`.
- Do not use the user's open Unity Editor. Run batch mode on this worktree only, one Unity process at a time.
- Colors: `--paper #F4EEDC`, `--paper-raised #FBF7EA`, `--paper-shade #E4DAC0`, `--ink #26324A`, `--ink-soft #525B70`, `--line #B9C3CF`, `--accent #1B636B`, `--danger #A8322D`, `--hud-ink #F5F7ED`, `--hud-key #FFD45E`.
- Font sizes: 18, 22, 28, 40 px. Spacing: 4, 8, 12, 16, 24, 32 px. Radius: 4, 8 px. Transitions: 120 to 200 ms.
- Text contrast at least 4.5:1. All UI text is English and lives in `UiText`. Numbers use `CultureInfo.InvariantCulture`.
- No Honeti sprites, no TextMeshPro and no `UnityEngine.UI` in the new code.
- Panel: reference 1920x1080, match 0.5.
- Commit messages: one line, `commit: {(type) - description ; ...}`, plus the attribution trailer.

**Paths used below**
- `UITK` = `Assets/com/ethnicthv/assets/ui-toolkit`
- `CODE` = `Assets/com/ethnicthv/chemlab/client/ui/notebook`, namespace `com.ethnicthv.chemlab.client.ui.notebook`
- `TOOLS` = `Assets/com/ethnicthv/chemlab/client/Editor/Tools`, namespace `com.ethnicthv.chemlab.client.editor`
- `TESTS` = `Assets/com/ethnicthv/chemlab/client/Editor/Tests`, namespace `com.ethnicthv.chemlab.client.tests`

**Running tests** (`NAME` is a test class; the first run also imports the project, so start it in the background)
```bash
"/c/Program Files/Unity/Hub/Editor/6000.4.6f1/Editor/Unity.exe" -batchmode -projectPath "C:/Users/DPC00176/Chemlab-ui" -runTests -testPlatform EditMode -assemblyNames Chemlab.Client.Tests -testFilter NAME -testResults "C:/Users/DPC00176/Chemlab-ui/Logs/NAME.xml" -logFile "C:/Users/DPC00176/Chemlab-ui/Logs/NAME.log"
```
Pass: exit code 0 and `failed="0"` in the XML. Without `-testFilter` it runs the whole assembly.

## Review Focus

1. A PC with a comma as decimal sign: numbers still read `98.08`. (Task 6)
2. A substance without a real boiling point (`>= 1e10`): shows `N/A`, not a huge number. (Task 6)
3. A search without results: shows a message, and the details keep the last chosen substance. (Task 6)
4. A substance created while the menu was closed: is in the list on the next opening, once. (Task 6)
5. A very long name, such as a complex salt: ends in an ellipsis and does not push the layout. (Task 7)

---

### Task 1: Tokens and style rules

**Files:**
- Create: `UITK/Theme/tokens.uss`, `TOOLS/UiStyleRules.cs`
- Test: `TESTS/UiStyleTests.cs`

**Interfaces:**
- Produces:
  - `static class UiStyleRules`
  - `IReadOnlyList<string> CheckUss(string text)`, `CheckUxml(string text)`, `CheckCode(string text)`: one message per violation
  - `IReadOnlyDictionary<string, Color> ReadColors(string tokensUss)`, keys without `--`
  - `float Contrast(Color a, Color b)`: WCAG 2 ratio
- Token names for later tasks: the colors above, `--size-small/-body/-section/-title`, `--space-1` to `--space-6`, `--radius-1`, `--radius-2`, `--time`

- [ ] **Step 1: Start the first import** by running `FindTests` in the background. Expected: passes on the untouched branch.
- [ ] **Step 2: Write the failing tests**

```csharp
[TestCase(".a { color: #FFF; }")]
[TestCase(".a { background-color: rgb(1, 2, 3); }")]
[TestCase(".a { font-size: 20px; }")]
public void CheckUss_FindsRawValues(string uss) => Assert.AreEqual(1, UiStyleRules.CheckUss(uss).Count);

[Test] public void CheckUss_AllowsTokens() =>
    Assert.IsEmpty(UiStyleRules.CheckUss(".a { color: var(--ink); font-size: var(--size-body); /* #FFF */ }"));

[Test] public void CheckUxml_FindsInlineStyle() =>
    Assert.AreEqual(1, UiStyleRules.CheckUxml("<ui:Label style=\"color: red\" />").Count);

[TestCase("using TMPro;")]
[TestCase("using UnityEngine.UI;")]
[TestCase("var c = new Color(1, 0, 0);")]
public void CheckCode_FindsForbiddenCode(string code) => Assert.AreEqual(1, UiStyleRules.CheckCode(code).Count);

[Test] public void CheckCode_AllowsUiToolkit() => Assert.IsEmpty(UiStyleRules.CheckCode("using UnityEngine.UIElements;"));

// ink, ink-soft, accent and danger on paper, paper-raised and paper-shade; paper-raised on accent and danger
[Test] public void Tokens_AreReadable()  // each pair: Assert.GreaterOrEqual(Contrast, 4.5f)

// every .uss under UITK except tokens.uss, every .uxml under UITK, every .cs under CODE
[Test] public void Project_FollowsTheRules()  // Assert.IsEmpty(all violations, joined as "path: message")
```

- [ ] **Step 3: Run `UiStyleTests`.** Expected: compile error, `UiStyleRules` is missing.
- [ ] **Step 4: Write `tokens.uss`** (all on `:root`) **and `UiStyleRules`.** Remove comments before matching. A missing folder counts as no files.
- [ ] **Step 5: Run `UiStyleTests`.** Expected: PASS.
- [ ] **Step 6: Commit** `commit: {(feat) - add the design tokens of the notebook interface ; (test) - check styles for raw colors, sizes and contrast}`

### Task 2: Fonts and panel settings

**Files:**
- Create: `TOOLS/NotebookThemeBuilder.cs`, `UITK/Theme/LabTheme.tss`
- Create: `Assets/com/ethnicthv/assets/font/Inter-Regular.otf` (copied from `Assets/Samples/Core RP Library/Common/TextMesh Pro/Resources/Fonts & Materials/`), `Inter-OFL.txt`
- Generated by the builder: `UITK/Theme/PatrickHand.asset`, `Inter.asset`, `Symbols.asset`, `LabPanelSettings.asset`
- Test: `TESTS/NotebookThemeTests.cs`

**Interfaces:**
- Produces:
  - `[MenuItem("Tools/Chemlab/Build Notebook Theme")] static void NotebookThemeBuilder.Build()`: safe to run again, keeps GUIDs
  - `const string NotebookThemeBuilder.PanelSettingsPath`, `HandFontPath`, `BodyFontPath`
  - `LabTheme.tss` imports the Unity default runtime theme, then `tokens.uss`, then `components.uss` (created empty here)

- [ ] **Step 1: Write the failing tests**
  - `Fonts_HaveVietnameseLetters`: `HasCharacters` is true on both fonts for `"ăâđêôơưĐƠƯạảấầẩẫậắằẳẵặẹẻẽếềểễệỉĩịọỏốồổỗộớờởỡợụủũứừửữựỳỵỷỹ"`.
  - `BodyFont_HasChemistrySigns`: `"°·→×⇌"`, searching fallbacks.
  - `PanelSettings_ScaleWithTheScreen`: `ScaleWithScreenSize`, `(1920, 1080)`, match `0.5f`, theme is `LabTheme`.
- [ ] **Step 2: Run `NotebookThemeTests`.** Expected: FAIL, the assets are missing.
- [ ] **Step 3: Write the builder**, following `TOOLS/ChalkFont.cs` but with `UnityEngine.TextCore.Text.FontAsset`. Take the `⇌` fallback from a font in the project that has it. If none has it, add Noto Sans Math (OFL) with its license; if it cannot be downloaded, stop and report. Take the Inter license text from the font's official repository.
- [ ] **Step 4: Run the builder** with `-batchmode -quit -executeMethod com.ethnicthv.chemlab.client.editor.NotebookThemeBuilder.Build`, then `NotebookThemeTests`. Expected: PASS.
- [ ] **Step 5: Commit** `commit: {(feat) - add the fonts and panel settings of the notebook interface ; (test) - cover letters and scaling}`

### Task 3: Components and gallery

**Files:**
- Create: `UITK/Theme/components.uss`, `UITK/Images/*.png`, `UITK/Screens/Gallery.uxml`, `CODE/LabField.cs`, `CODE/PropertyRow.cs`, `TOOLS/UiStyleGallery.cs`
- Test: `TESTS/NotebookComponentTests.cs`

**Interfaces:**
- Produces USS classes: `lab-page`, `lab-tab` (`--on`), `lab-button` (`--primary`, `--danger`), `lab-field` (`--error`), `lab-search`, `lab-row` (`--on`), `lab-tag`, `lab-toggle`, `lab-dropdown`, `lab-window`, `lab-menu`, `lab-toast`, and `lab-title`, `lab-section`, `lab-small` for text
- `[UxmlElement] partial class LabField : VisualElement`: `string Label`, `string Unit`, `string Value`, `string Error { get; set; }` (null or empty hides it), `event Action<string> Changed`, `event Action Submitted`
- `[UxmlElement] partial class PropertyRow : VisualElement`: `string Label`, `string Value`, `string Unit`
- `[MenuItem("Tools/Chemlab/UI Style Gallery")] static void UiStyleGallery.Open()`

- [ ] **Step 1: Write the failing tests**
  - `Error_ShowsUnderTheField`: setting `"Not a number"` adds class `lab-field--error` and displays that text; setting `null` undoes both.
  - `SetValue_FromCode_DoesNotRaiseChanged`.
  - `PropertyRow_WithoutUnit_HidesIt`.
  - `Gallery_ShowsEveryComponent`: each class above occurs in the cloned `Gallery.uxml`.
- [ ] **Step 2: Run `NotebookComponentTests`.** Expected: compile error.
- [ ] **Step 3: Make the images.** `NotebookThemeBuilder.Build` generates a tiling paper grain (256x256, brightness varies at most 3%) and a 9-slice label for tabs, with fixed random seeds. White or grey, tinted through USS tokens.
- [ ] **Step 4: Write the components, styles and gallery.** Each interactive class styles hover, active, focus and disabled. Focus is a 2 px `--accent` outline, distinct from hover (`--paper-shade`). Long text in `lab-row`: one line, ellipsis.
- [ ] **Step 5: Run `NotebookComponentTests` and `UiStyleTests`.** Expected: PASS.
- [ ] **Step 6: Commit** `commit: {(feat) - add the components of the notebook interface and a gallery that shows them ; (art) - add paper and label textures ; (test) - cover fields and the gallery}`

### Task 4: Screen stack and texts

**Files:**
- Create: `CODE/IScreen.cs`, `CODE/ScreenStack.cs`, `CODE/UiText.cs`
- Test: `TESTS/ScreenStackTests.cs`

**Interfaces:**
- Produces:
  - `interface IScreen { VisualElement Root { get; } void OnShown(); void OnHidden(); }`
  - `class ScreenStack`: `bool IsViewOpen`, `IScreen Top`, `void Open(IScreen screen)`, `bool TryCloseTop()`, `void Close(IScreen screen)`, `void CloseAll()`
  - `static class UiText`: `const string` per text

- [ ] **Step 1: Write the failing tests**
  - `TryCloseTop_WithoutAScreen_ReturnsFalse`
  - `TryCloseTop_ClosesTheLastOpenedFirst`: open A, B; after one close `Top == A` and B's root has `DisplayStyle.None`.
  - `Open_Twice_BringsItToTheTop`: open A, B, A; `Top == A`; two closes empty the stack.
  - `Close_InTheMiddle_KeepsTheOthers`
  - `CoveredScreen_IsShownAgain`: open A, B, close B; A received `OnShown` twice, so it can take the molecule view back.
- [ ] **Step 2: Run `ScreenStackTests`.** Expected: compile error.
- [ ] **Step 3: Implement.** `OnHidden` is called when a screen is closed, not when it is covered.
- [ ] **Step 4: Run `ScreenStackTests`.** Expected: PASS.
- [ ] **Step 5: Commit** `commit: {(feat) - keep the open screens of the notebook interface in a stack ; (test) - cover their order}`

### Task 5: Molecule view

**Files:**
- Create: `CODE/MoleculeView.cs`
- Test: `TESTS/MoleculeViewTests.cs`

**Interfaces:**
- Consumes: `RenderProgram.Instance` (`ClearRenderEntity`, `RegisterRenderEntity(IFormula, Vector3)`, `HasAnyRenderEntity`, `GetBound(int)`), `MoleculeCamera.Frame` and `Zoom`
- Produces: `[UxmlElement] partial class MoleculeView : VisualElement`: `void Setup(Transform cameraBox, Camera camera, RenderTexture texture)`, `void Show(IFormula formula)`, `void ClearMolecule()`, `static Vector2 GetTurn(Vector2 pointerDelta, float speed)`

- [ ] **Step 1: Write the failing test** `GetTurn_MatchesTheOldView`: like `CompoundViewDragger`, a drag of `(10, 0)` turns around the right axis by `-10 * speed * Deg2Rad`, and `(0, 10)` upwards on the screen turns around the up axis by `10 * speed * Deg2Rad`. Panel y points down, so `(0, -10)` in panel space is upwards.
- [ ] **Step 2: Run `MoleculeViewTests`.** Expected: compile error.
- [ ] **Step 3: Implement.** The texture is the background, scaled to fit. Capture the pointer while dragging; the wheel zooms and does not scroll the page. Frame the molecule 0.1 s after `Show` through `schedule.Execute`, and only if it is still the shown one.
- [ ] **Step 4: Run `MoleculeViewTests`.** Expected: PASS.
- [ ] **Step 5: Commit** `commit: {(feat) - show and turn molecules in the notebook interface ; (test) - cover the turning}`

### Task 6: All compounds screen

**Files:**
- Create: `CODE/CompoundDetails.cs`, `CODE/CompoundsScreen.cs`, `UITK/Screens/Compounds.uxml`
- Test: `TESTS/CompoundsScreenTests.cs`

**Interfaces:**
- Consumes: Tasks 3 to 5, `NameSearch.Find`, `MoleculeNames.Get(ITranslator, IMolecule)`, `Molecule.GetAllMolecules()`
- Produces:
  - `readonly struct CompoundDetails`: `static CompoundDetails Of(Molecule molecule)`; strings `Structure`, `Formula`, `Charge`, `Mass`, `Density`, `BoilingKelvin`, `BoilingCelsius`; `bool IsSolid`; `IReadOnlyList<string> Tags`
  - `class CompoundsScreen : IScreen`: `CompoundsScreen(VisualElement root, ITranslator translator, Func<IEnumerable<Molecule>> getMolecules, Action<Molecule> addToBottle)`, `void Search(string text)`, `IReadOnlyList<Molecule> Shown`, `Molecule Selected`, `void Select(Molecule molecule)`

- [ ] **Step 1: Write the failing tests** (with a fake translator as in `NewCompoundControllerTests`)
  - `Numbers_UseAPoint_InEveryCulture`: under `vi-VN`, `Mass` of water equals `Molecules.Water.GetMass().ToString("F2", CultureInfo.InvariantCulture)`; restore the culture in `finally`.
  - `BoilingPoint_ThatIsNotKnown_IsNotANumber`: a molecule with `GetBoilingPoint() >= 1e10f` gives `"N/A"` twice.
  - `Search_ShortensTheList`: every shown molecule matches `NameSearch.Find` for `"water"`, in the same order.
  - `Search_WithoutResults_KeepsTheDetails`: after `Select(water)` and `Search("zzzz")`, `Shown` is empty, the label `empty-message` is visible, `Selected == water`.
  - `OnShown_ListsNewMoleculesOnce`: the source grows by one between two `OnShown` calls; `Shown.Count` grows by exactly one.
  - `AddToBottle_WithoutASelection_IsDisabled`
- [ ] **Step 2: Run `CompoundsScreenTests`.** Expected: compile error.
- [ ] **Step 3: Implement.** A virtualized `ListView` on the left with the search field above it; on the right the name (`lab-title`), `MoleculeView`, `PropertyRow`s, tags and the primary button. Sorted by `GetFullID()`, ordinal, as today. Rich text stays on for the formula (`<sub>`, `<sup>`).
- [ ] **Step 4: Run `CompoundsScreenTests` and `UiStyleTests`.** Expected: PASS.
- [ ] **Step 5: Commit** `commit: {(feat) - add the list of all compounds to the notebook interface with a search ; (test) - cover its search and numbers}`

### Task 7: Test scene and screenshots

**Files:**
- Create: `CODE/NotebookPreview.cs`, `UITK/Screens/Menu.uxml`, `TOOLS/NotebookPreviewBuilder.cs`, `Assets/Scenes/NotebookPreview.unity` (generated, not in the build settings)
- Test: `TESTS/NotebookShotTests.cs`, `[Category("Shots")]`

**Interfaces:**
- Consumes: everything above
- Produces: `Menu.uxml`, the notebook page with five label tabs; only All compounds is enabled in this stage. PNGs in `Logs/shots/<screen>-<width>x<height>.png`

- [ ] **Step 1: Build the scene.** The builder makes a scene with an `EventSystem`, `UIDocument`, `NotebookPreview` and the molecule camera and `RenderProgram` objects copied from the main scene, which is opened read-only and closed without saving.
- [ ] **Step 2: Write the shot test.** A `[UnityTest]` that enters Play mode, renders the panel to a `RenderTexture` at 1920x1080, 1280x720 and 2560x1080, for `gallery`, `compounds` (sulfuric acid selected), `compounds-empty` (search `zzzz`) and `compounds-long` (longest name selected). Assertions: each file exists and has more than 16 different colors; no visible `Label` reaches outside its page (`worldBound`), except those with an ellipsis.
- [ ] **Step 3: Run `NotebookShotTests`** without `-nographics`. Expected: PASS and 12 PNGs.
- [ ] **Step 4: Look at all 12 images** and fix clipped, overlapping, crowded or hard-to-read parts and an empty molecule view. Repeat steps 3 and 4 until none is left.
- [ ] **Step 5: Run the whole `Chemlab.Client.Tests` assembly.** Expected: PASS. Compare any failure with the same test on `6a14889` before calling it old.
- [ ] **Step 6: Check** `git diff --stat 6a14889 -- "Assets/Scenes/MainScene 1.unity"`. Expected: empty.
- [ ] **Step 7: Commit** `commit: {(feat) - add a scene that previews the notebook interface ; (test) - take pictures of its screens in three sizes}`

### Task 8: Style guide for other agents

**Files:**
- Create: `docs/ui-style.md`, `CLAUDE.md`
- Test: `TESTS/UiStyleTests.cs` (add one)

- [ ] **Step 1: Write the failing test** `Guide_NamesEveryTokenAndComponent`: every custom property in `tokens.uss` and every `lab-` block class in `components.uss` occurs in `docs/ui-style.md`.
- [ ] **Step 2: Run `UiStyleTests`.** Expected: FAIL, the file is missing.
- [ ] **Step 3: Write `docs/ui-style.md`** in Vietnamese, at most 150 lines: look in three sentences with one screenshot (`docs/images/ui-compounds.png`), token table, which component for what, steps to add a screen, what is forbidden, how to run the checks and take pictures, and that the old uGUI menu must not be extended.
- [ ] **Step 4: Write `CLAUDE.md`**, at most 15 lines: read `docs/ui-style.md` before any UI work, and the test command.
- [ ] **Step 5: Run `UiStyleTests`.** Expected: PASS.
- [ ] **Step 6: Commit** `commit: {(docs) - add the style guide of the interface for later work ; (test) - keep the guide complete}`

### Stop: owner review

- [ ] Show the owner the `gallery` and `compounds` pictures and ask for a verdict. Do not start stage 2 before it.
