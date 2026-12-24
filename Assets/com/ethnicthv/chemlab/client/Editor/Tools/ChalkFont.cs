using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace com.ethnicthv.chemlab.client.editor
{
    /// <summary>
    /// Makes the letters of the chalkboard, which look as if they were written by hand with a chalk.
    /// </summary>
    public static class ChalkFont
    {
        private const string Folder = "Assets/com/ethnicthv/assets/font/";
        private const string LetterSource = Folder + "PatrickHand-Regular.ttf";
        private const string GrainPath = "Assets/com/ethnicthv/assets/images/lab/Chalk.png";

        // The font of the letters has no arrows. The line belongs to them, as a long arrow is made of it
        private const string ArrowSource = "Assets/TextMesh Pro/Fonts/LiberationSans.ttf";
        private const string Arrows = "\u2014\u2192\u2191\u2193";

        public const string Signs = "\u00B0\u00B7" + Arrows;

        public static TMP_FontAsset Get()
        {
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(GetPath("Chalk"));
            if (font != null) return font;

            var letters = new string(Enumerable.Range(32, 95).Select(code => (char)code).ToArray()) + "\u00B0\u00B7";
            font = Create("Chalk", LetterSource, letters, 1024);
            font.fallbackFontAssetTable = new List<TMP_FontAsset> { Create("Chalk Arrows", ArrowSource, Arrows, 256) };
            EditorUtility.SetDirty(font);
            AssetDatabase.SaveAssets();
            return font;
        }

        private static string GetPath(string name) => Folder + name + " SDF.asset";

        private static TMP_FontAsset Create(string name, string sourcePath, string letters, int size)
        {
            var source = AssetDatabase.LoadAssetAtPath<Font>(sourcePath);
            var font = TMP_FontAsset.CreateFontAsset(source, 72, 7, GlyphRenderMode.SDFAA, size, size);
            if (!font.TryAddCharacters(letters, out var missing)) throw new FileLoadException("The font has no " + missing, sourcePath);

            font.name = name + " SDF";
            font.atlasPopulationMode = AtlasPopulationMode.Static;
            var material = font.material;
            material.name = font.name + " Material";
            material.shader = Shader.Find("Chemlab/LabChalk");
            material.SetTexture("_Grain", AssetDatabase.LoadAssetAtPath<Texture2D>(GrainPath));
            material.SetColor("_FaceColor", new Color(0.96f, 0.97f, 0.93f));
            AssetDatabase.CreateAsset(font, GetPath(name));
            foreach (var texture in font.atlasTextures)
            {
                texture.name = font.name + " Atlas";
                AssetDatabase.AddObjectToAsset(texture, font);
            }

            AssetDatabase.AddObjectToAsset(material, font);
            return font;
        }
    }
}
