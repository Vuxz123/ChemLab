using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using com.ethnicthv.chemlab.client.api.core;
using com.ethnicthv.chemlab.client.core.game;
using com.ethnicthv.chemlab.client.game.room;
using com.ethnicthv.chemlab.client.ui.notebook;
using com.ethnicthv.chemlab.engine.molecule;
using NUnit.Framework;
using UnityEditor;
using UnityEngine.UIElements;

namespace com.ethnicthv.chemlab.client.tests
{
    /// <summary>
    /// The list of all compounds in the notebook interface.
    /// </summary>
    public class CompoundsScreenTests
    {
        private class FakeTranslator : ITranslator
        {
            private readonly Dictionary<string, string> _map = new();
            public string Translate(string key) => _map.TryGetValue(key, out var value) ? value : key;
            public void AddTranslation(string key, string value) => _map[key] = value;
            public bool HasTranslation(string key) => _map.ContainsKey(key);
        }

        private readonly List<Molecule> _molecules = new();
        private FakeTranslator _translator;
        private CompoundsScreen _screen;
        private Molecule _added;

        [SetUp]
        public void SetUp()
        {
            _translator = new FakeTranslator();
            MoleculeNames.AddTo(_translator);
            _molecules.Clear();
            _molecules.AddRange(new[] { Molecules.Water, Molecules.SulfuricAcid, Molecules.SodiumIon, Molecules.Copper });
            var root = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(
                "Assets/com/ethnicthv/assets/ui-toolkit/Screens/Compounds.uxml").CloneTree();
            _screen = new CompoundsScreen(root, _translator, () => _molecules, molecule => _added = molecule);
        }

        [Test]
        public void Numbers_UseAPoint_InEveryCulture()
        {
            var culture = CultureInfo.CurrentCulture;
            try
            {
                CultureInfo.CurrentCulture = new CultureInfo("vi-VN");
                Assert.AreEqual("18.02", CompoundDetails.Of(Molecules.Water).Mass);
                var celsius = Molecules.Water.GetBoilingPoint() - 273.15f;
                Assert.AreEqual(celsius.ToString("F2", CultureInfo.InvariantCulture), CompoundDetails.Of(Molecules.Water).BoilingCelsius);
            }
            finally
            {
                CultureInfo.CurrentCulture = culture;
            }
        }

        [Test]
        public void BoilingPoint_ThatIsNotKnown_IsNotANumber()
        {
            Assert.GreaterOrEqual(Molecules.SodiumIon.GetBoilingPoint(), CompoundDetails.UnknownBoilingPoint);

            var details = CompoundDetails.Of(Molecules.SodiumIon);

            Assert.AreEqual(UiText.NotAvailable, details.BoilingKelvin);
            Assert.AreEqual(UiText.NotAvailable, details.BoilingCelsius);
        }

        [Test]
        public void Formula_IsWrittenAsInTextbooks()
        {
            Assert.AreEqual("H<sub>2</sub>SO<sub>4</sub>", CompoundDetails.Of(Molecules.SulfuricAcid).Formula);
            Assert.AreEqual("Na<sup>+</sup>", CompoundDetails.Of(Molecules.SodiumIon).Formula);
        }

        [Test]
        public void Names_AreNotRichText()
        {
            Assert.IsFalse(_screen.Root.Q<Label>("name").enableRichText);
            var row = _screen.Root.Q<ListView>("list").makeItem();
            Assert.IsFalse(row.Q<Label>("text").enableRichText);
            Assert.IsTrue(row.Q<Label>("detail").enableRichText, "formulas need small numbers");
        }

        [Test]
        public void Tags_AreWrittenInWords()
        {
            CollectionAssert.AreEqual(new[] { "Acutely toxic" }, CompoundDetails.Of(Molecules.SulfuricAcid).Tags);
        }

        [Test]
        public void BoilingPoint_ThatIsNotKnown_IsWrittenOnce()
        {
            _screen.Select(Molecules.SodiumIon);
            Assert.IsFalse(IsVisible("boiling-kelvin"));

            _screen.Select(Molecules.Water);
            Assert.IsTrue(IsVisible("boiling-kelvin"));
        }

        [Test]
        public void Search_ShortensTheList()
        {
            _screen.OnShown();
            _screen.Search("sulf");
            CollectionAssert.AreEqual(new[] { Molecules.SulfuricAcid }, _screen.Shown);

            _screen.Search("");
            CollectionAssert.AreEquivalent(_molecules, _screen.Shown);
        }

        [Test]
        public void Search_FindsAFormula()
        {
            _screen.OnShown();
            _screen.Search("H2SO4");
            CollectionAssert.AreEqual(new[] { Molecules.SulfuricAcid }, _screen.Shown);
        }

        [Test]
        public void Search_WithoutResults_KeepsTheDetails()
        {
            _screen.OnShown();
            _screen.Select(Molecules.Water);
            Assert.IsFalse(IsVisible("empty-message"));

            _screen.Search("zzzz");

            Assert.IsEmpty(_screen.Shown);
            Assert.IsTrue(IsVisible("empty-message"));
            Assert.AreSame(Molecules.Water, _screen.Selected);
            Assert.AreEqual("Water", _screen.Root.Q<Label>("name").text);
        }

        [Test]
        public void OnShown_ListsNewMoleculesOnce()
        {
            _screen.OnShown();
            _molecules.Add(Molecules.Chloride);
            _screen.OnShown();

            Assert.AreEqual(5, _screen.Shown.Count);
            Assert.AreEqual(1, _screen.Shown.Count(molecule => molecule == Molecules.Chloride));
        }

        [Test]
        public void AddToBottle_WithoutASelection_IsDisabled()
        {
            Assert.IsFalse(_screen.Root.Q<Button>("add-button").enabledSelf);

            _screen.Select(Molecules.Water);
            Assert.IsTrue(_screen.Root.Q<Button>("add-button").enabledSelf);
        }

        private bool IsVisible(string name) => _screen.Root.Q(name).style.display != DisplayStyle.None;
    }
}
