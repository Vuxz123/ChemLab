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

            foreach (var size in new[] { new Vector2Int(1920, 1080), new Vector2Int(1280, 720), new Vector2Int(2560, 1080) })
            {
                var texture = new RenderTexture(size.x, size.y, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                settings.targetTexture = texture;
                foreach (var (name, show) in GetShots(preview))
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
                    problems.AddRange(FindOutside(document.rootVisualElement).Select(text => $"{shot}: \"{text}\" does not fit"));
                }
            }

            yield return new ExitPlayMode();
            Assert.IsEmpty(string.Join("\n", problems));
        }

        private static IEnumerable<(string, Action)> GetShots(NotebookPreview preview)
        {
            yield return ("gallery", preview.ShowGallery);
            yield return ("compounds", () => ShowCompounds(preview, "", Molecules.SulfuricAcid));
            yield return ("compounds-empty", () => ShowCompounds(preview, "zzzz", Molecules.SulfuricAcid));
            yield return ("compounds-long", () => ShowCompounds(preview, "", Molecule.GetAllMolecules()
                .OrderByDescending(molecule => MoleculeNames.Get(preview.Translator, molecule).Length).First()));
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
            var image = new Texture2D(texture.width, texture.height, TextureFormat.RGB24, false);
            RenderTexture.active = texture;
            image.ReadPixels(new Rect(0, 0, texture.width, texture.height), 0, 0);
            RenderTexture.active = null;
            File.WriteAllBytes($"{Folder}/{name}.png", image.EncodeToPNG());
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

        // What scrolls may reach outside, and an ellipsis shows that a text goes on
        private static IEnumerable<string> FindOutside(VisualElement root)
        {
            foreach (var page in root.Query(className: "lab-page").ToList().Where(IsShown))
            foreach (var label in page.Query<Label>().ToList().Where(IsShown))
            {
                if (string.IsNullOrEmpty(label.text) || label.resolvedStyle.textOverflow == TextOverflow.Ellipsis) continue;
                if (label.GetFirstAncestorOfType<ScrollView>() is { } scroll && page.Contains(scroll)) continue;
                var (inner, outer) = (label.worldBound, page.worldBound);
                if (inner.xMin < outer.xMin - 1 || inner.xMax > outer.xMax + 1 || inner.yMin < outer.yMin - 1 ||
                    inner.yMax > outer.yMax + 1) yield return label.text;
            }
        }

        private static bool IsShown(VisualElement element)
        {
            for (var current = element; current != null; current = current.parent)
                if (current.resolvedStyle.display == DisplayStyle.None) return false;
            return true;
        }
    }
}
