using System.Collections.Generic;
using com.ethnicthv.chemlab.client.api.core;
using com.ethnicthv.chemlab.client.api.core.game;
using com.ethnicthv.chemlab.client.core.game;
using com.ethnicthv.chemlab.client.game.room;
using com.ethnicthv.chemlab.client.ui.notebook;
using com.ethnicthv.chemlab.engine.molecule;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace com.ethnicthv.chemlab.client.tests
{
    /// <summary>
    /// The dialogs in which the player writes a number or a name.
    /// </summary>
    public class DialogTests
    {
        private const string Screens = "Assets/com/ethnicthv/assets/ui-toolkit/Screens/";

        private class Names : ITranslator
        {
            private readonly Dictionary<string, string> _names = new();
            public string Translate(string key) => _names[key];
            public void AddTranslation(string key, string value) => _names[key] = value;
            public bool HasTranslation(string key) => _names.ContainsKey(key);
        }

        private class Thing : IHasName
        {
            public string Name = "Old";
            public string GetName() => Name;
            public void SetName(string newName) => Name = newName;
        }

        private class DestroyedThing : MonoBehaviour, IHasName
        {
            public string GetName() => gameObject.name;
            public void SetName(string newName) => gameObject.name = newName;
        }

        private ScreenStack _stack;
        private VisualElement _root;

        [SetUp]
        public void SetUp()
        {
            _stack = new ScreenStack();
        }

        [TestCase("HCl")]
        [TestCase(" hcl ")]
        [TestCase("hydrochloric acid")]
        public void Guess_ThatIsRightClosesTheDialog(string answer)
        {
            var (acid, dialog) = OpenGuess();
            Write("answer", answer);
            dialog.Answer();
            Assert.IsFalse(acid.IsUnknown);
            Assert.IsFalse(_stack.IsViewOpen);
        }

        [TestCase("HNO3", UiText.WrongAnswer)]
        [TestCase("Cl", UiText.WrongAnswer)]
        [TestCase("Unknown Acid", UiText.WrongAnswer)]
        [TestCase("  ", UiText.IsMissing)]
        public void Guess_ThatIsWrongTellsNothingElse(string answer, string message)
        {
            var (acid, dialog) = OpenGuess();
            Write("answer", answer);
            dialog.Answer();
            Assert.IsTrue(acid.IsUnknown);
            Assert.IsTrue(_stack.IsViewOpen);
            Assert.AreEqual(message, _root.Q<LabField>("answer").Error);
        }

        private (Substance, GuessDialog) OpenGuess()
        {
            var acid = new Substance("Unknown Acid", Molecules.HydrochloricAcid, (Molecules.Proton, 1), (Molecules.Chloride, 1)).WithSecret("1 M");
            var names = new Names();
            MoleculeNames.AddTo(names);
            var dialog = new GuessDialog(Load("GuessDialog"), _stack, names);
            dialog.OpenPanel(new[] { acid });
            return (acid, dialog);
        }

        [Test]
        public void Name_StartsWithTheOldName()
        {
            OpenName(new Thing());
            Assert.AreEqual("Old", _root.Q<LabField>("name").Value);
        }

        [TestCase("  Acid ", "Acid")]
        [TestCase("   ", "")]
        [TestCase("<b>x</b>", "<b>x</b>")]
        public void Name_IsTrimmedAndCanBeEmpty(string text, string expected)
        {
            var thing = new Thing();
            var dialog = OpenName(thing);
            Write("name", text);
            dialog.Rename();
            Assert.AreEqual(expected, thing.Name);
            Assert.IsFalse(_stack.IsViewOpen);
        }

        [Test]
        public void Name_OfADestroyedThing_TellsIt()
        {
            var thing = new GameObject("Beaker").AddComponent<DestroyedThing>();
            var dialog = OpenName(thing);
            Object.DestroyImmediate(thing.gameObject);
            Assert.DoesNotThrow(dialog.Rename);
            Assert.AreEqual(UiText.IsGone, _root.Q<LabField>("name").Error);
        }

        [Test]
        public void Dialogs_CloseWithTheirButton([Values("GuessDialog", "NameDialog")] string screen)
        {
            Assert.IsNotNull(Load(screen).Q<Button>("cancel-button"));
            Assert.IsNotNull(_root.Q(className: "lab-shade"), "clicks would go through to the laboratory");
        }

        private NameDialog OpenName(IHasName thing)
        {
            var dialog = new NameDialog(Load("NameDialog"), _stack);
            dialog.SetupPanel(thing);
            dialog.OpenPanel();
            return dialog;
        }

        private VisualElement Load(string screen)
        {
            return _root = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(Screens + screen + ".uxml").CloneTree();
        }

        private void Write(string field, string text) => _root.Q<LabField>(field).Value = text;
    }
}
