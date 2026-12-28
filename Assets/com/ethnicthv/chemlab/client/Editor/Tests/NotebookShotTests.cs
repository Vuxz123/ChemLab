using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using com.ethnicthv.chemlab.client.core.game;
using com.ethnicthv.chemlab.client.core.renderer;
using com.ethnicthv.chemlab.client.editor;
using com.ethnicthv.chemlab.client.game.find;
using com.ethnicthv.chemlab.client.game.reaction;
using com.ethnicthv.chemlab.client.game.room;
using com.ethnicthv.chemlab.client.ui.notebook;
using com.ethnicthv.chemlab.engine.api.element;
using com.ethnicthv.chemlab.engine.molecule;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace com.ethnicthv.chemlab.client.tests
{
    /// <summary>
    /// Takes pictures of the notebook interface in Logs/shots, and finds texts that do not fit.
    /// Needs a graphics device, so do not run it with -nographics.
    /// </summary>
    [Category("Shots")]
    public class NotebookShotTests
    {
        private const string Folder = "Logs/shots";
        private const int FramesToSettle = 40;

        private const string LongName =
            "Potassium Tris(oxalato)chromate(III) Trihydrate with Tetraamminecopper(II) Sulfate Monohydrate";

        [UnityTest]
        public IEnumerator Screens_Fit()
        {
            EditorSceneManager.OpenScene(NotebookPreviewBuilder.ScenePath);
            yield return new EnterPlayMode();
            yield return null;

            var preview = Object.FindFirstObjectByType<NotebookPreview>();
            var document = preview.GetComponent<UIDocument>();
            var settings = Object.Instantiate(document.panelSettings);
            settings.clearColor = true;
            settings.colorClearValue = new Color(0.36f, 0.42f, 0.42f);
            document.panelSettings = settings;
            Directory.CreateDirectory(Folder);
            var problems = new List<string>();

            //Note: a name as long as this one shows whether the columns hold
            var longest = GetLongest(preview);
            preview.Translator.AddTranslation(longest.GetTranslationKey(false), LongName);
            foreach (var size in new[] { new Vector2Int(1920, 1080), new Vector2Int(1280, 720), new Vector2Int(2560, 1080) })
            {
                var texture = new RenderTexture(size.x, size.y, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                settings.targetTexture = texture;
                var widths = new Dictionary<string, float>();
                foreach (var (name, show) in GetShots(preview, longest, size))
                {
                    show();
                    var end = Time.realtimeSinceStartup + 0.4f;
                    for (var i = 0; i < FramesToSettle || Time.realtimeSinceStartup < end; i++) yield return null;
                    preview.MoleculeCamera.Render();
                    yield return null;
                    yield return null;

                    var shot = $"{name}-{size.x}x{size.y}";
                    if (Save(texture, shot) <= 16) problems.Add(shot + ": is empty");
                    if (name is ("compounds" or "compounds-long") && !IsSelectionVisible(preview.Compounds))
                        problems.Add(shot + ": the chosen compound is not visible in the list");
                    if (name.StartsWith("compounds")) CheckCompounds(preview, texture, shot, widths, problems);
                    if (name.StartsWith("compound") || name == "windows")
                        problems.AddRange(FindMissingColors(preview.MoleculeCamera.targetTexture).Select(element => $"{shot}: no {element} in its color"));
                    problems.AddRange(FindOutside(document.rootVisualElement).Select(text => $"{shot}: \"{text}\" does not fit"));
                }
            }

            //Note: the check itself finds a text without room
            preview.ShowMenu();
            var small = new Label("too long for its place") { style = { width = 30, whiteSpace = WhiteSpace.NoWrap } };
            preview.Compounds.Root.Add(small);
            for (var i = 0; i < FramesToSettle; i++) yield return null;
            if (!FindOutside(document.rootVisualElement).Contains(small.text)) problems.Add("a text that is cut was not found");

            yield return new ExitPlayMode();
            Assert.IsEmpty(string.Join("\n", problems));
        }

        private static Molecule GetLongest(NotebookPreview preview)
        {
            return Molecule.GetAllMolecules()
                .OrderByDescending(molecule => MoleculeNames.Get(preview.Translator, molecule).Length).First();
        }

        private static void CheckCompounds(NotebookPreview preview, RenderTexture picture, string shot,
            Dictionary<string, float> widths, List<string> problems)
        {
            foreach (var column in new[] { "page__list", "page__view", "page__details" })
            {
                var width = preview.Compounds.Root.Q(className: column).worldBound.width;
                if (widths.TryAdd(column, width) || Mathf.Abs(widths[column] - width) < 1) continue;
                problems.Add($"{shot}: {column} is {width} wide instead of {widths[column]}");
            }

            var title = preview.Compounds.Root.Q<Label>("name");
            if (title.resolvedStyle.textOverflow != TextOverflow.Ellipsis) problems.Add(shot + ": a long title has no ellipsis");
            if (CountColors(preview.MoleculeCamera.targetTexture) < 8) problems.Add(shot + ": there is no molecule");
        }

        private static IEnumerable<(string, Action)> GetShots(NotebookPreview preview, Molecule longest, Vector2Int size)
        {
            yield return ("gallery", preview.ShowGallery);
            yield return ("hud", () => ShowHud(preview, "Beaker", "Waste", null, 2));
            yield return ("hud-long", () =>
            {
                ShowHud(preview, LongName, "Waste of last week, do not drink\n<b>HCl</b> 0.1 M\nThird label", "There is no room for it here", 5);
                preview.ShowMarker(new Vector3(0.3f, 0.7f, 5), LongName);
            });
            yield return ("hud-marker", () =>
            {
                ShowHud(preview, null, null, null, 1);
                preview.ShowMarker(new Vector3(3, 0.5f, 5), LongName);
            });
            yield return ("title", preview.ShowTitle);
            yield return ("pause", () => ShowShell(preview, null));
            yield return ("settings", () => ShowShell(preview, preview.Shell.Settings));
            yield return ("controls", () => ShowShell(preview, preview.Shell.Controls));
            yield return ("confirm", () =>
            {
                ShowShell(preview, null);
                preview.Shell.Confirm.Ask(UiText.AgainTitle, UiText.NothingIsSaved, UiText.StartAgain, null);
            });
            yield return ("options", () =>
            {
                preview.ShowLaboratory();
                var names = new[] { "Pour 10 mL", "Pour 100 mL", "Pour another amount", "Write a label", "Look at what is in it", "Empty it" };
                preview.Options.SetupOptions(names.Select(option => (option, (Action)null)).ToList(),
                    //Note: the middle of the picture, which is not as large as the screen
                    new Vector2(size.x / 2f, Screen.height - size.y / 2f));
                preview.Options.OpenPanel();
            });
            yield return ("faint", () =>
            {
                preview.ShowLaboratory();
                preview.Faint.SetBlur(0.6f);
            });
            yield return ("wake-up", () =>
            {
                preview.ShowLaboratory();
                preview.Faint.WakeUp("You fainted", "There was too much chlorine in the air. Work with it in the fume hood, and leave the room when you start to cough.", null);
            });
            yield return ("guess", () => ShowGuess(preview, null));
            yield return ("guess-error", () => ShowGuess(preview, "H2O"));
            yield return ("name", () =>
            {
                preview.ShowLaboratory();
                preview.Label.SetupPanel(new PreviewVessel("<b>Acid</b>", 1, 0));
                preview.Label.OpenPanel();
            });
            yield return ("find", () =>
            {
                preview.ShowLaboratory();
                var place = preview.transform;
                var items = new[] { ("Beaker", null), ("Hot Plate", null), (LongName, "K3CrC6O12"), ("Sulfuric Acid", "H2SO4") }
                    .Select(item => new FoundItem(item.Item1, item.Item2, place, true));
                preview.Find.OpenPanel(() => FoundItem.KeepNearest(items, 40 * Vector3.one), _ => { });
            });
            yield return ("substances", () =>
            {
                preview.ShowLaboratory();
                preview.Substances.SetupPanel(() => SubstanceCatalog.GetAll(preview.Translator, Molecule.GetAllMolecules()), _ => false);
                preview.Substances.OpenPanel();
                preview.Substances.ChooseFirst();
            });
            yield return ("reactions-empty", () =>
            {
                preview.ShowLaboratory();
                preview.Reactions.OpenPanel(() => new List<ReactionSpot>(), _ => { });
            });
            yield return ("content", () => ShowContent(preview, "Beaker", Molecules.SodiumIon,
                Molecules.Chloride, Molecules.Ethanol, Molecules.Copper));
            yield return ("content-long", () => ShowContent(preview, LongName,
                Molecule.GetAllMolecules().Where(molecule => molecule != Molecules.Water).Take(30).Append(longest).Distinct().ToArray()));
            yield return ("content-unknown", () => ShowContent(preview, "Sample Tube", Molecules.Water, null, Molecules.Proton));
            yield return ("content-empty", () => ShowContent(preview, "Beaker"));
            yield return ("tablet", () => ShowTablet(preview, "home"));
            yield return ("tablet-moles", () => ShowTablet(preview, "moles"));
            yield return ("tablet-solution", () => ShowTablet(preview, "solution"));
            yield return ("tablet-dilution", () => ShowTablet(preview, "dilution"));
            yield return ("tablet-wrong", () =>
            {
                ShowTablet(preview, "moles");
                preview.Tablet.ShowPhoto(LongName);
            });
            yield return ("compound", () => ShowMolecule(preview, Molecules.SulfuricAcid));
            yield return ("compound-long", () => ShowMolecule(preview, longest));
            yield return ("element", () => ShowElements(preview, Element.Copper));
            yield return ("elements", () => ShowElements(preview, Element.Hydrogen, Element.Uranium));
            yield return ("windows", () =>
            {
                ShowContent(preview, "Beaker", Molecules.SodiumIon, Molecules.Copper);
                preview.Compound.SetDisplayedMolecule(Molecules.SulfuricAcid);
                preview.Compound.OpenPanel();
                preview.Elements.OpenNewPanel(Element.Sulfur);
            });
            yield return ("new-compound", () => ShowNewCompound(preview, "Ethanol", "linear:CCO", "789", false));
            yield return ("new-compound-wrong", () => ShowNewCompound(preview, "", "linear:CC(", "heavy", true));
            yield return ("reactions", () => preview.ShowPage(preview.AllReactions));
            yield return ("reactions-long", () =>
            {
                preview.ShowPage(preview.AllReactions);
                preview.AllReactions.Select(preview.AllReactions.Shown.OrderByDescending(reaction => ReactionText.WriteEquation(reaction).Length).First());
            });
            yield return ("new-reaction", () => ShowNewReaction(preview));
            yield return ("tools", () =>
            {
                preview.ShowPage(preview.Tools);
                preview.Tools.Create();
            });
            preview.Menu.Show(preview.Compounds);
            yield return ("compounds", () => ShowCompounds(preview, "", Molecules.SulfuricAcid));
            yield return ("compounds-empty", () => ShowCompounds(preview, "zzzz", Molecules.SulfuricAcid));
            yield return ("compounds-long", () => ShowCompounds(preview, "", longest));
        }

        private static void ShowHud(NotebookPreview preview, string target, string labels, string message, int hintCount)
        {
            preview.ShowLaboratory();
            var hints = new[] { new KeyHint("Left", "Take"), new KeyHint("F", "More"), new KeyHint("Hold right", "Pour into it"),
                new KeyHint("E", "Open the valve"), new KeyHint("Q", "Stop finding") };
            preview.Hud.Point(target != null);
            preview.Hud.Show(target, hints.Take(hintCount), message, labels);
        }

        private static void ShowContent(NotebookPreview preview, string title, params Molecule[] found)
        {
            preview.ShowLaboratory();
            preview.Content.SetupResult(title, found.Select((molecule, i) => (molecule, 2 / Mathf.Pow(3, i))).ToList());
            preview.Content.OpenPanel();
        }

        private static void ShowTablet(NotebookPreview preview, string page)
        {
            preview.ShowLaboratory();
            preview.Tablet.Show(page);
            preview.Tablet.OpenPanel();
            foreach (var (name, text) in new[] { ("substance", "0.1 M HCl"), ("grams", "5"), ("concentration", "0.1"), ("volume", "250"),
                         ("stock", "18"), ("wanted", "1"), ("wanted-volume", "500") })
                preview.Tablet.Root.Q<LabField>(name).Q<TextField>().value = text;
        }

        private static void ShowShell(NotebookPreview preview, Dialog dialog)
        {
            preview.ShowLaboratory();
            preview.Shell.Pause.OpenPanel();
            dialog?.OpenPanel();
        }

        private static void ShowMolecule(NotebookPreview preview, Molecule molecule)
        {
            preview.ShowLaboratory();
            preview.Compound.SetDisplayedMolecule(molecule);
            preview.Compound.OpenPanel();
        }

        private static void ShowElements(NotebookPreview preview, params Element[] elements)
        {
            preview.ShowLaboratory();
            foreach (var element in elements) preview.Elements.OpenNewPanel(element);
        }

        private static void ShowGuess(NotebookPreview preview, string wrong)
        {
            preview.ShowLaboratory();
            preview.Guess.OpenPanel(SubstanceCatalog.GetAll(preview.Translator, new Molecule[0]).Where(substance => substance.IsUnknown).ToList());
            if (wrong == null) return;
            preview.Guess.Root.Q<LabField>("answer").Value = wrong;
            preview.Guess.Answer();
        }

        private static void ShowNewCompound(NotebookPreview preview, string title, string formula, string density, bool isWrong)
        {
            preview.ShowPage(preview.NewCompound);
            var root = preview.NewCompound.Root;
            foreach (var (name, text) in new[] { ("name", title), ("id", title.ToLowerInvariant()), ("formula", formula), ("density", density) })
                root.Q<LabField>(name).Q<TextField>().value = text;
            if (isWrong) preview.NewCompound.Create();
        }

        private static void ShowNewReaction(NotebookPreview preview)
        {
            preview.ShowPage(preview.NewReaction);
            var root = preview.NewReaction.Root;
            foreach (var list in new[] { "reactants", "products" }) root.Q(list).Clear();
            foreach (var (list, text) in new[] { (nameof(ReactionForm.Reactants), "Copper"), (nameof(ReactionForm.Reactants), "Silver Ion"),
                         (nameof(ReactionForm.Products), "copper2x"), (nameof(ReactionForm.Products), "") })
                preview.NewReaction.AddPart(list).Q<TextField>().value = text;
            preview.NewReaction.Create();
        }

        private static void ShowCompounds(NotebookPreview preview, string search, Molecule molecule)
        {
            preview.ShowMenu();
            preview.Compounds.Root.Q<LabField>("search").Value = search;
            preview.Compounds.Search(search);
            preview.Compounds.Select(molecule);
        }

        /// <returns> The number of different colors, counted up to 1000 </returns>
        private static int Save(RenderTexture texture, string name)
        {
            var image = Read(texture);
            File.WriteAllBytes($"{Folder}/{name}.png", image.EncodeToPNG());
            return CountColors(image);
        }

        private static int CountColors(RenderTexture texture) => CountColors(Read(texture));

        private static Texture2D Read(RenderTexture texture)
        {
            var image = new Texture2D(texture.width, texture.height, TextureFormat.RGB24, false);
            RenderTexture.active = texture;
            image.ReadPixels(new Rect(0, 0, texture.width, texture.height), 0, 0);
            RenderTexture.active = null;
            return image;
        }

        // The atoms need the colors that the list beside them explains
        private static IEnumerable<string> FindMissingColors(RenderTexture texture)
        {
            var image = Read(texture);
            var pixels = image.GetPixels32();
            Object.Destroy(image);
            return RenderProgram.Instance.GetElementColors().Where(part => !pixels.Any(pixel => IsClose(pixel, part.Value)))
                .Select(part => part.Key.ToString()).ToList();
        }

        private static bool IsClose(Color32 pixel, Color32 color)
        {
            return Mathf.Abs(pixel.r - color.r) < 8 && Mathf.Abs(pixel.g - color.g) < 8 && Mathf.Abs(pixel.b - color.b) < 8;
        }

        private static int CountColors(Texture2D image)
        {
            var colors = new HashSet<Color32>();
            foreach (var color in image.GetPixels32())
                if (colors.Add(color) && colors.Count >= 1000) break;
            Object.Destroy(image);
            return colors.Count;
        }

        private static bool IsSelectionVisible(CompoundsScreen screen)
        {
            var list = screen.Root.Q<ListView>("list");
            var row = list.Q(className: "unity-collection-view__item--selected");
            return row != null && list.worldBound.Contains(row.worldBound.center);
        }

        // An ellipsis shows that a text goes on, and players can scroll in what they write
        private static IEnumerable<string> FindOutside(VisualElement root)
        {
            var pages = new[] { "lab-page", "lab-window", "lab-menu", "hud" }
                .SelectMany(part => root.Query(className: part).ToList()).Where(IsShown);
            foreach (var page in pages)
            foreach (var text in page.Query<TextElement>().ToList().Where(IsShown))
            {
                if (string.IsNullOrEmpty(text.text) || text.GetFirstAncestorOfType<TextField>() != null) continue;
                var scroll = text.GetFirstAncestorOfType<ScrollView>();
                var isScrolled = scroll != null && page.Contains(scroll);
                var (inner, outer) = (text.worldBound, isScrolled ? scroll.contentViewport.worldBound : page.worldBound);
                var isOutside = inner.xMin < outer.xMin - 1 || inner.xMax > outer.xMax + 1 ||
                                !isScrolled && (inner.yMin < outer.yMin - 1 || inner.yMax > outer.yMax + 1);
                if (isOutside || IsCut(text)) yield return text.text;
            }
        }

        private static bool IsCut(TextElement text)
        {
            //Note: Unity cannot measure tags outside of its own layout, so formulas are only checked for their place
            var room = text.contentRect.size;
            //Note: an ellipsis helps only a text that is too wide
            if (room.y < text.resolvedStyle.fontSize) return true;
            if (text.resolvedStyle.textOverflow == TextOverflow.Ellipsis || text.text.Contains('<')) return false;
            var isWrapped = text.resolvedStyle.whiteSpace is WhiteSpace.Normal or WhiteSpace.PreWrap;
            var size = text.MeasureTextSize(text.text, room.x + 2, isWrapped ? VisualElement.MeasureMode.AtMost : VisualElement.MeasureMode.Undefined,
                0, VisualElement.MeasureMode.Undefined);
            return size.x > room.x + 2 || size.y > room.y + 1;
        }

        private static bool IsShown(VisualElement element)
        {
            for (var current = element; current != null; current = current.parent)
                if (current.resolvedStyle.display == DisplayStyle.None) return false;
            return true;
        }
    }
}
