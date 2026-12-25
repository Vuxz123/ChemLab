using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using com.ethnicthv.chemlab.client.api.core;
using com.ethnicthv.chemlab.client.core.game;
using com.ethnicthv.chemlab.client.game;
using com.ethnicthv.chemlab.client.game.label;
using com.ethnicthv.chemlab.client.game.tool;
using com.ethnicthv.chemlab.client.ui.notebook;
using com.ethnicthv.chemlab.client.editor;
using com.ethnicthv.chemlab.engine.mixture;
using com.ethnicthv.chemlab.engine.molecule;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace com.ethnicthv.chemlab.client.tests
{
    public class TabletTests
    {
        private class FakeTranslator : ITranslator
        {
            private readonly Dictionary<string, string> _map = new();
            public string Translate(string key) => _map.TryGetValue(key, out var value) ? value : key;
            public void AddTranslation(string key, string value) => _map[key] = value;
            public bool HasTranslation(string key) => _map.ContainsKey(key);
        }

        private ITranslator _translator;
        private TabletWindow _window;
        private GameObject _tool;

        [SetUp]
        public void SetUp()
        {
            _translator = new FakeTranslator();
            MoleculeNames.AddTo(_translator);
            var root = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/com/ethnicthv/assets/ui-toolkit/Screens/TabletWindow.uxml").Instantiate();
            _window = new TabletWindow(root, new ScreenStack(), Find);
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_tool);

        private (Molecule Molecule, string Error) Find(string text) => LabelReader.Find(_translator, Molecule.GetAllMolecules(), text);

        private void Write(string field, string text)
        {
            var input = _window.Root.Q<LabField>(field);
            input.Value = text;
            //Note: without a panel no event is sent
            Notify(input, text);
        }

        private static void Notify(LabField field, string text)
        {
            var changed = typeof(LabField).GetField("Changed", BindingFlags.Instance | BindingFlags.NonPublic);
            ((Action<string>)changed!.GetValue(field))?.Invoke(text);
        }

        private string ReadField(string name) => _window.Root.Q<LabField>(name).Value;
        private string ReadRow(string name) => _window.Root.Q<PropertyRow>(name).Value;

        [TestCase("HCl")]
        [TestCase("0.1 M HCl")]
        [TestCase("HCl 0,1 mol/L")]
        [TestCase("HCl (aq)")]
        public void Label_WithAFormulaIsRead(string text)
        {
            var (molecule, error) = Find(text);
            Assert.IsNull(error);
            Assert.AreEqual(36.46f, molecule.GetMass(), 0.05f);
        }

        [TestCase("Dilute Sulfuric Acid")]
        [TestCase("sulfuric acid")]
        [TestCase("H2SO4")]
        [TestCase("Concentrated H2SO4 98%")]
        public void Label_OfSulfuricAcidIsRead(string text)
        {
            Assert.AreEqual(98.08f, Find(text).Molecule.GetMass(), 0.05f);
        }

        [TestCase("")]
        [TestCase("Waste")]
        [TestCase("1 M")]
        [TestCase("my flask 2")]
        [TestCase("Unknown Acid")]
        [TestCase("Phenolphthalein")]
        public void Label_WithoutASubstanceIsNotRecognized(string text)
        {
            var (molecule, error) = Find(text);
            Assert.IsNull(molecule);
            Assert.IsNotEmpty(error);
        }

        [Test]
        public void Moles_AreCalculatedBothWays()
        {
            _window.ShowPhoto("NaOH");
            Assert.AreEqual("moles", _window.Page);
            Write("grams", "4");
            Assert.AreEqual("0.1", ReadField("amount")[..3]);
            Write("amount", "0.5");
            Assert.AreEqual(20, float.Parse(ReadField("grams"), CultureInfo.InvariantCulture), 0.01f);
            //Note: what the player wrote stays, the other one follows the new substance
            _window.ShowPhoto("HCl");
            Assert.AreEqual("0.5", ReadField("amount"));
            Assert.AreEqual(18.23f, float.Parse(ReadField("grams"), CultureInfo.InvariantCulture), 0.02f);
        }

        [Test]
        public void Moles_WithoutASubstanceAreNotCalculated()
        {
            _window.ShowPhoto("Waste");
            Write("grams", "4");
            Assert.AreEqual("", ReadField("amount"));
            Assert.AreEqual(UiText.Unknown, ReadRow("molar-mass"));
            Assert.AreEqual(UiText.NotRecognized, _window.Root.Q<LabField>("substance").Error);
        }

        [Test]
        public void Solution_TellsWhatToWeigh()
        {
            _window.Show("solution");
            _window.ShowPhoto("NaOH");
            Assert.AreEqual("solution", _window.Page);
            Write("concentration", "0.1");
            Write("volume", "250");
            Assert.AreEqual("0.025", ReadRow("solution-moles"));
            Assert.AreEqual(1, float.Parse(ReadRow("solution-grams"), CultureInfo.InvariantCulture), 0.001f);
        }

        [TestCase("HCl", false)]
        [TestCase("NaOH", false)]
        [TestCase("Ethanol", true)]
        public void Solution_TellsMillilitersOnlyOfALiquid(string substance, bool isMeasured)
        {
            _window.Show("solution");
            _window.ShowPhoto(substance);
            Write("concentration", "0.1");
            Write("volume", "250");
            Assert.AreEqual(isMeasured, _window.Root.Q("solution-liquid").style.display == DisplayStyle.Flex);
        }

        [Test]
        public void Dilution_TellsWhatToTake()
        {
            Write("stock", "18");
            Write("wanted", "1");
            Write("wanted-volume", "500");
            Assert.AreEqual("27.78", ReadRow("dilution-stock"));
            Write("wanted", "20");
            Assert.AreEqual(UiText.NotStronger, _window.Root.Q<LabField>("wanted").Error);
            Assert.AreEqual(UiText.Unknown, ReadRow("dilution-stock"));
        }

        [TestCase(0.0500412, "0.05004")]
        [TestCase(1234.56, "1235")]
        [TestCase(20, "20")]
        [TestCase(0, "0")]
        public void Numbers_HaveFourDigits(double number, string expected)
        {
            Assert.AreEqual(expected, Amount.WriteNumber(number));
        }

        [Test]
        public void Photo_ReadsTheLabelAndNotTheContent()
        {
            _tool = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(LabToolBuilder.ToolFolder + "Beaker.prefab"));
            var bottle = _tool.GetComponentInChildren<BottleBehaviour>();
            bottle.SetMixtureAndVolume(Mixture.Pure(Molecules.Ethanol), 0.1f);
            var away = new Ray(100 * Vector3.up, Vector3.up);
            Assert.IsNull(Tablet.FindLabel(bottle.gameObject, away));
            _tool.GetComponentInChildren<Sticker>(true).Text = "NaCl";
            Assert.AreEqual("NaCl", Tablet.FindLabel(bottle.gameObject, away));
        }
    }
}
