using com.ethnicthv.chemlab.client.editor;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.Text;
using UnityEngine.UIElements;

namespace com.ethnicthv.chemlab.client.tests
{
    /// <summary>
    /// The generated fonts and settings of the notebook interface.
    /// </summary>
    public class NotebookThemeTests
    {
        private const string Vietnamese = "ăâđêôơưĐƠƯạảấầẩẫậắằẳẵặẹẻẽếềểễệỉĩịọỏốồổỗộớờởỡợụủũứừửữựỳỵỷỹ";

        [TestCase(NotebookThemeBuilder.HandFontPath)]
        [TestCase(NotebookThemeBuilder.BodyFontPath)]
        public void Fonts_HaveVietnameseLetters(string path)
        {
            AssertHas(path, Vietnamese);
        }

        [Test]
        public void BodyFont_HasChemistrySigns()
        {
            AssertHas(NotebookThemeBuilder.BodyFontPath, "°·→×⇌₂₄²⁻⁺");
        }

        [TestCase(NotebookThemeBuilder.HandFontPath)]
        [TestCase(NotebookThemeBuilder.BodyFontPath)]
        public void Fonts_FitOnOneTexture(string path)
        {
            //Note: an ellipsis on a second texture is drawn with the first one
            Assert.AreEqual(1, AssetDatabase.LoadAssetAtPath<FontAsset>(path).atlasTextures.Length);
        }

        [Test]
        public void PanelSettings_ScaleWithTheScreen()
        {
            var settings = AssetDatabase.LoadAssetAtPath<PanelSettings>(NotebookThemeBuilder.PanelSettingsPath);

            Assert.IsNotNull(settings);
            Assert.AreEqual(PanelScaleMode.ScaleWithScreenSize, settings.scaleMode);
            Assert.AreEqual(new Vector2Int(1920, 1080), settings.referenceResolution);
            Assert.AreEqual(0.5f, settings.match);
            Assert.AreEqual("LabTheme", settings.themeStyleSheet.name);
        }

        private static void AssertHas(string path, string letters)
        {
            var font = AssetDatabase.LoadAssetAtPath<FontAsset>(path);
            Assert.IsNotNull(font, path);
            foreach (var letter in letters) Assert.IsTrue(font.HasCharacter(letter, true, false), letter.ToString());
        }
    }
}
