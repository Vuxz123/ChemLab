using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.TextCore.Text;
using UnityEngine.UIElements;

namespace com.ethnicthv.chemlab.client.editor
{
    /// <summary>
    /// Makes the fonts and the settings of the notebook interface. What exists already stays as it is.
    /// </summary>
    public static class NotebookThemeBuilder
    {
        private const string Theme = "Assets/com/ethnicthv/assets/ui-toolkit/Theme/";
        private const string Sources = "Assets/com/ethnicthv/assets/font/";

        public const string HandFontPath = Theme + "PatrickHand.asset";
        public const string BodyFontPath = Theme + "Inter.asset";
        public const string SymbolFontPath = Theme + "Symbols.asset";
        public const string PanelSettingsPath = Theme + "LabPanelSettings.asset";

        // Arrows of reactions, and the small numbers of formulas and units
        private const string Symbols = "→←↑↓⇌−×·°≈≤≥Δ";
        private const string SmallNumbers = "⁰⁴⁵⁶⁷⁸⁹⁺⁻₀₁₂₃₄₅₆₇₈₉₊₋";

        [MenuItem("Tools/Chemlab/Build Notebook Theme")]
        public static void Build()
        {
            NotebookImages.Build();
            var symbols = GetFont(SymbolFontPath, "NotoSansMath-Regular.ttf", Symbols, null);
            GetFont(HandFontPath, "PatrickHand-Regular.ttf", GetLetters(), symbols);
            GetFont(BodyFontPath, "Inter-Regular.otf", GetLetters() + SmallNumbers, symbols);
            BuildPanelSettings();
            AssetDatabase.SaveAssets();
        }

        /// <summary>
        /// The letters of English, of its neighbors and of Vietnamese, as players type names in their language.
        /// </summary>
        private static string GetLetters()
        {
            var codes = Enumerable.Range(0x20, 0x5F)
                .Concat(Enumerable.Range(0xA0, 0xE0))
                .Concat(Enumerable.Range(0x1EA0, 0x5A))
                .Select(code => (char)code);
            return new string(codes.ToArray()) + "ĨĩŨũƠơƯư–—‘’“”•…";
        }

        private static FontAsset GetFont(string path, string source, string letters, FontAsset fallback)
        {
            var font = AssetDatabase.LoadAssetAtPath<FontAsset>(path);
            if (font != null) return font;

            var file = AssetDatabase.LoadAssetAtPath<Font>(Sources + source);
            if (file == null) throw new FileNotFoundException("The font is missing", Sources + source);
            font = FontAsset.CreateFontAsset(file, 56, 6, GlyphRenderMode.SDFAA, 2048, 1024,
                AtlasPopulationMode.Dynamic, false);
            font.name = Path.GetFileNameWithoutExtension(path);
            if (!font.TryAddCharacters(letters, out var missing)) Debug.LogWarning($"{font.name} has no \"{missing}\"");
            font.atlasPopulationMode = AtlasPopulationMode.Static;
            if (fallback != null) font.fallbackFontAssetTable = new List<FontAsset> { fallback };

            AssetDatabase.CreateAsset(font, path);
            font.material.name = font.name + " Material";
            AssetDatabase.AddObjectToAsset(font.material, font);
            foreach (var texture in font.atlasTextures.Where(texture => texture != null))
            {
                texture.name = font.name + " Atlas";
                AssetDatabase.AddObjectToAsset(texture, font);
            }

            EditorUtility.SetDirty(font);
            return font;
        }

        private static void BuildPanelSettings()
        {
            var settings = AssetDatabase.LoadAssetAtPath<PanelSettings>(PanelSettingsPath);
            if (settings == null)
            {
                settings = ScriptableObject.CreateInstance<PanelSettings>();
                AssetDatabase.CreateAsset(settings, PanelSettingsPath);
            }

            settings.themeStyleSheet = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(Theme + "LabTheme.tss");
            settings.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            settings.referenceResolution = new Vector2Int(1920, 1080);
            settings.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
            settings.match = 0.5f;
            EditorUtility.SetDirty(settings);
        }
    }
}
