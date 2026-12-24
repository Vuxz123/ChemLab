using com.ethnicthv.chemlab.client.editor;
using com.ethnicthv.chemlab.client.ui.notebook;
using NUnit.Framework;
using UnityEditor;
using UnityEngine.UIElements;

namespace com.ethnicthv.chemlab.client.tests
{
    /// <summary>
    /// The shared parts of the notebook interface.
    /// </summary>
    public class NotebookComponentTests
    {
        [Test]
        public void Error_ShowsUnderTheField()
        {
            var field = new LabField();
            Assert.IsFalse(field.ClassListContains(LabField.ErrorClass));

            field.Error = "Not a number";
            Assert.IsTrue(field.ClassListContains(LabField.ErrorClass));
            Assert.AreEqual("Not a number", field.Q<Label>("error").text);

            field.Error = null;
            Assert.IsFalse(field.ClassListContains(LabField.ErrorClass));
            Assert.AreEqual("", field.Q<Label>("error").text);
        }

        [Test]
        public void SetValue_FromCode_DoesNotRaiseChanged()
        {
            var field = new LabField();
            var count = 0;
            field.Changed += _ => count++;

            field.Value = "5";

            Assert.AreEqual("5", field.Value);
            Assert.AreEqual(0, count);
        }

        [Test]
        public void PropertyRow_WithoutUnit_HidesIt()
        {
            var row = new PropertyRow { Label = "Mass", Value = "18.02", Unit = "g/mol" };
            Assert.AreEqual("g/mol", row.Q<Label>("unit").text);
            Assert.IsTrue(row.Q<Label>("unit").style.display != DisplayStyle.None);

            row.Unit = "";
            Assert.IsTrue(row.Q<Label>("unit").style.display == DisplayStyle.None);
        }

        [Test]
        public void Gallery_ShowsEveryComponent([Values("lab-page", "lab-tab", "lab-tab--on", "lab-button",
            "lab-button--primary", "lab-button--danger", "lab-field", "lab-search", "lab-row", "lab-row--on", "lab-tag",
            "lab-toggle", "lab-dropdown", "lab-window", "lab-menu", "lab-toast", "lab-key", "lab-hud-text", "lab-title", "lab-section", "lab-small")]
            string className)
        {
            var gallery = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(UiStyleGallery.ScreenPath).CloneTree();
            Assert.IsNotNull(gallery.Q(className: className));
        }
    }
}
