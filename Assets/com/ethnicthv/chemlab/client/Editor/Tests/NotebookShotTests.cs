using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using com.ethnicthv.chemlab.client.core.game;
using com.ethnicthv.chemlab.client.editor;
using com.ethnicthv.chemlab.client.ui.notebook;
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
                foreach (var (name, show) in GetShots(preview, longest))
                {
                    show();
                    var end = Time.realtimeSinceStartup + 0.6f;
                    for (var i = 0; i < FramesToSettle || Time.realtimeSinceStartup < end; i++) yield return null;
                    preview.MoleculeCamera.Render();
                    yield return null;
                    yield return null;

                    var shot = $"{name}-{size.x}x{size.y}";
                    if (Save(texture, shot) <= 16) problems.Add(shot + ": is empty");
                    if (name is ("compounds" or "compounds-long") && !IsSelectionVisible(preview.Compounds))
                        problems.Add(shot + ": the chosen compound is not visible in the list");
                    if (name.StartsWith("compounds")) CheckCompounds(preview, texture, shot, widths, problems);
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
            foreach (var column in new[] { "compounds__list", "compounds__view", "compounds__details" })
            {
                var width = preview.Compounds.Root.Q(className: column).worldBound.width;
                if (widths.TryAdd(column, width) || Mathf.Abs(widths[column] - width) < 1) continue;
                problems.Add($"{shot}: {column} is {width} wide instead of {widths[column]}");
            }

            var title = preview.Compounds.Root.Q<Label>("name");
            if (title.resolvedStyle.textOverflow != TextOverflow.Ellipsis) problems.Add(shot + ": a long title has no ellipsis");
            if (CountColors(preview.MoleculeCamera.targetTexture) < 8) problems.Add(shot + ": there is no molecule");
        }

        private static IEnumerable<(string, Action)> GetShots(NotebookPreview preview, Molecule longest)
        {
            yield return ("gallery", preview.ShowGallery);
            yield return ("compounds", () => ShowCompounds(preview, "", Molecules.SulfuricAcid));
            yield return ("compounds-empty", () => ShowCompounds(preview, "zzzz", Molecules.SulfuricAcid));
            yield return ("compounds-long", () => ShowCompounds(preview, "", longest));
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
            foreach (var page in root.Query(className: "lab-page").ToList().Where(IsShown))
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
            if (text.resolvedStyle.textOverflow == TextOverflow.Ellipsis || text.text.Contains('<')) return false;
            var room = text.contentRect.size;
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
