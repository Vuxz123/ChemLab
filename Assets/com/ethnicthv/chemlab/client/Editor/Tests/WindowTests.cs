using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using com.ethnicthv.chemlab.client.api.core;
using com.ethnicthv.chemlab.client.api.core.game;
using com.ethnicthv.chemlab.client.api.ui.element;
using com.ethnicthv.chemlab.client.core.game;
using com.ethnicthv.chemlab.client.ui.notebook;
using com.ethnicthv.chemlab.engine.api;
using com.ethnicthv.chemlab.engine.api.element;
using com.ethnicthv.chemlab.engine.mixture;
using com.ethnicthv.chemlab.engine.molecule;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace com.ethnicthv.chemlab.client.tests
{
    /// <summary>
    /// The windows that tell what is in a vessel, and about molecules and elements.
    /// </summary>
    public class WindowTests
    {
        private class FakeTranslator : ITranslator
        {
            private readonly Dictionary<string, string> _map = new();
            public string Translate(string key) => _map.TryGetValue(key, out var value) ? value : key;
            public void AddTranslation(string key, string value) => _map[key] = value;
            public bool HasTranslation(string key) => _map.ContainsKey(key);
        }

        private ScreenStack _stack;
        private VisualElement _layer;
        private ElementWindows _elements;
        private ITranslator _translator;

        [SetUp]
        public void SetUp()
        {
            _stack = new ScreenStack();
            _translator = new FakeTranslator();
            MoleculeNames.AddTo(_translator);
            _layer = new VisualElement();
            _elements = new ElementWindows(_layer, Load("ElementWindow"), _stack);
        }

        [Test]
        public void Shells_HaveAsManyElectronsAsTheAtomicNumber()
        {
            var wrong = Enum.GetValues(typeof(Element)).Cast<Element>().Select(ElementProperty.GetElementProperty)
                .Where(element => CountShells(element).Sum() != element.AtomicNumber).Select(element => element.Symbol);
            Assert.IsEmpty(string.Join(", ", wrong));
        }

        [Test]
        public void Copper_HasFullShells()
        {
            CollectionAssert.AreEqual(new[] { 2, 8, 18, 1 }, CountShells(ElementProperty.GetElementProperty(Element.Copper)));
        }

        [Test]
        public void RGroup_HasNoShells()
        {
            Assert.IsEmpty(CountShells(ElementProperty.GetElementProperty(Element.RGroup)));
        }

        [TestCase(100, 50, 100, 50)]
        [TestCase(-30, -5, 0, 0)]
        [TestCase(900, 700, 600, 400)]
        public void KeepInside_MovesToTheEdge(float x, float y, float expectedX, float expectedY)
        {
            Assert.AreEqual(new Vector2(expectedX, expectedY),
                Window.KeepInside(new Vector2(x, y), new Vector2(400, 200), new Vector2(1000, 600)));
        }

        [Test]
        public void KeepInside_ShowsTheHeaderOfAWindowThatIsTooLarge()
        {
            Assert.AreEqual(Vector2.zero, Window.KeepInside(new Vector2(50, 50), new Vector2(400, 900), new Vector2(300, 600)));
        }

        [Test]
        public void Element_ShowsItsProperties()
        {
            var culture = CultureInfo.CurrentCulture;
            try
            {
                CultureInfo.CurrentCulture = new CultureInfo("vi-VN");
                _elements.OpenNewPanel(Element.Copper);
                var root = _elements.Open[Element.Copper].Root;
                Assert.AreEqual("Copper", root.Q<Label>("title").text);
                Assert.AreEqual("Cu", root.Q<PropertyRow>("symbol").Value);
                Assert.AreEqual("29", root.Q<PropertyRow>("number").Value);
                Assert.AreEqual("63.546", root.Q<PropertyRow>("mass").Value);
                Assert.AreEqual("[Ar] 3d10 4s1", root.Q<PropertyRow>("electrons").Value);
                StringAssert.IsMatch(@"^\d(, \d)*$", root.Q<PropertyRow>("valences").Value);
                CollectionAssert.AreEqual(new[] { 2, 8, 18, 1 }, root.Q<ElectronShells>().Shells);
            }
            finally
            {
                CultureInfo.CurrentCulture = culture;
            }
        }

        [Test]
        public void Element_WithoutValences_TellsIt([Values(Element.Helium, Element.RGroup)] Element element)
        {
            _elements.OpenNewPanel(element);
            Assert.AreEqual(UiText.NoValences, _elements.Open[element].Root.Q<PropertyRow>("valences").Value);
        }

        [Test]
        public void Elements_OpenOncePerElement()
        {
            _elements.OpenNewPanel(Element.Copper);
            var copper = _elements.Open[Element.Copper];
            _elements.OpenNewPanel(Element.Silver);
            Assert.AreEqual(2, _layer.childCount);
            Assert.AreEqual(_elements.Open[Element.Silver], _stack.Top);

            _elements.OpenNewPanel(Element.Copper);
            Assert.AreEqual(2, _layer.childCount);
            Assert.AreEqual(copper, _stack.Top);
            Assert.AreEqual(copper.Root, _layer[1], "the uppermost window is not drawn last");

            Assert.IsTrue(_stack.TryCloseTop());
            Assert.AreEqual(1, _layer.childCount);
            CollectionAssert.AreEqual(new[] { Element.Silver }, _elements.Open.Keys);
            Assert.IsTrue(_stack.IsViewOpen, "another window is still open");
            _stack.CloseAll();
            Assert.AreEqual(0, _layer.childCount);
        }

        [Test]
        public void Windows_LetClicksThroughBesideThem()
        {
            _elements.OpenNewPanel(Element.Copper);
            Assert.AreEqual(PickingMode.Ignore, _layer[0].pickingMode);
        }

        [Test]
        public void Compound_ListsItsElements()
        {
            var window = new CompoundWindow(Add("CompoundWindow"), _stack, _translator, _ => { });
            window.SetDisplayedMolecule(Molecules.SulfuricAcid);
            window.OpenPanel();
            Assert.AreEqual(window, _stack.Top);
            Assert.AreEqual("Sulfuric Acid", window.Root.Q<Label>("title").text);
            Assert.IsFalse(window.Root.Q<Label>("title").enableRichText);
            Assert.AreEqual("H<sub>2</sub>SO<sub>4</sub>", window.Root.Q<Label>("formula").text);
            CollectionAssert.AreEqual(new[] { "Hydrogen 2", "Oxygen 4", "Sulfur 1" }, ReadRows(window, "elements"));

            window.SetDisplayedMolecule(Molecules.Water);
            CollectionAssert.AreEqual(new[] { "Hydrogen 2", "Oxygen 1" }, ReadRows(window, "elements"));
        }

        [Test]
        public void Substances_WithoutANameHaveNoTags()
        {
            var window = new CompoundWindow(Add("CompoundWindow"), _stack, new FakeTranslator(), _ => { });
            window.SetDisplayedMolecule(Molecules.SulfuricAcid);
            var title = window.Root.Q<Label>("title").text;
            StringAssert.Contains("2", title);
            StringAssert.DoesNotContain("<", title);
        }

        [TestCase(1.5f, "1.5 mol")]
        [TestCase(1234.5f, "1230 mol")]
        [TestCase(0.25f, "250 mmol")]
        [TestCase(0.99999f, "1 mol")]
        [TestCase(0.0000032f, "3.2 µmol")]
        [TestCase(1e-12f, "traces")]
        [TestCase(0, "traces")]
        public void Moles_AreWritten(float moles, string expected)
        {
            Assert.AreEqual(expected, Amount.WriteMoles(moles));
        }

        [Test]
        public void Content_ShowsWhatIsInTheVessel()
        {
            var culture = CultureInfo.CurrentCulture;
            try
            {
                CultureInfo.CurrentCulture = new CultureInfo("vi-VN");
                var vessel = new PreviewVessel("<b>Waste</b>", 1, 0.5f);
                vessel.GetMixture().SetTemperature(298.65f);
                var window = OpenContent(vessel);
                Assert.AreEqual("<b>Waste</b>", window.Root.Q<Label>("title").text);
                Assert.AreEqual(("25.5", "°C"), ReadProperty(window, "temperature"));
                Assert.AreEqual("500 mL", ReadProperty(window, "volume").Item1);
                //Note: 55.5 moles in a liter, and the volume counts once
                var moles = Amount.WriteMoles(vessel.GetMixture().GetMoles(Molecules.Water) * 0.5f);
                StringAssert.StartsWith("27.", moles);
                CollectionAssert.AreEqual(new[] { "Water " + moles }, ReadRows(window, "contents"));
            }
            finally
            {
                CultureInfo.CurrentCulture = culture;
            }
        }

        [Test]
        public void Content_FollowsTheVessel()
        {
            var vessel = new PreviewVessel("Beaker", 1, 1);
            var mixture = vessel.GetMixture();
            mixture.AddMoles(Molecules.Ethanol, 1, out _);
            mixture.AddMoles(Molecules.Acetone, 2, out _);
            var window = OpenContent(vessel);
            CollectionAssert.AreEqual(new[] { "Water", "Acetone", "Ethanol" }, ReadRows(window, "contents").Select(row => row.Split(' ')[0]));
            var water = window.Root.Q("contents").Query(className: "lab-row").First();

            mixture = Mixture.Pure(Molecules.Water);
            mixture.AddMoles(Molecules.Copper, 5, out _);
            mixture.AddMoles(Molecules.Ethanol, 1, out _);
            vessel.SetMixture(mixture);
            Assert.DoesNotThrow(window.Refresh);
            var rows = ReadRows(window, "contents");
            CollectionAssert.AreEqual(new[] { "Water", "Ethanol", "Copper" }, rows.Select(row => row.Split(' ')[0]));
            Assert.AreEqual("Copper solid, 5 mol", rows[2]);
            Assert.AreEqual(water, window.Root.Q("contents").Query(className: "lab-row").First(), "the line would lose the focus");
        }

        [Test]
        public void Content_OfAnEmptyVessel_TellsIt()
        {
            var vessel = new PreviewVessel("Beaker", 1, 0.5f);
            var window = OpenContent(vessel);
            vessel.Clear();
            window.Refresh();
            Assert.AreEqual(UiText.EmptyVessel, window.Root.Q<Label>("message").text);
            Assert.AreEqual("0 mL", ReadProperty(window, "volume").Item1);
            Assert.IsEmpty(ReadRows(window, "contents"));

            vessel.SetMixtureAndVolume(Mixture.Pure(Molecules.Ethanol), 0.1f);
            window.Refresh();
            Assert.AreEqual("", window.Root.Q<Label>("message").text);
            Assert.AreEqual(1, ReadRows(window, "contents").Count);
        }

        [Test]
        public void Content_OfADestroyedVessel_TellsIt()
        {
            var vessel = new GameObject("Beaker").AddComponent<LabVessel>();
            vessel.SetMixtureAndVolume(Mixture.Pure(Molecules.Water), 0.5f);
            var window = OpenContent(vessel);
            Assert.AreEqual(1, ReadRows(window, "contents").Count);
            Object.DestroyImmediate(vessel.gameObject);
            Assert.DoesNotThrow(window.Refresh);
            Assert.AreEqual(UiText.IsGone, window.Root.Q<Label>("message").text);
            Assert.IsEmpty(ReadRows(window, "contents"));
        }

        private class LabVessel : MonoBehaviour, IMixtureContainer
        {
            private readonly PreviewVessel _inner = new("Beaker", 1, 0);
            public float GetMaxVolume() => _inner.GetMaxVolume();
            public float GetVolume() => _inner.GetVolume();
            public void SetVolume(float volume) => _inner.SetVolume(volume);
            public Mixture GetMixture() => _inner.GetMixture();
            public void SetMixture(Mixture mixture) => _inner.SetMixture(mixture);
            public void SetMixtureAndVolume(Mixture mixture, float volume) => _inner.SetMixtureAndVolume(mixture, volume);
            public (Mixture mixture, float volume) GetMixtureAndVolume() => _inner.GetMixtureAndVolume();
            public bool IsEmpty() => _inner.IsEmpty();
            public void Clear() => _inner.Clear();
        }

        private ContentWindow OpenContent(IMixtureContainer vessel)
        {
            var window = new ContentWindow(Add("ContentWindow"), _stack, _translator,
                container => (container as PreviewVessel)?.GetName() ?? "Beaker", _ => { });
            window.SetupMixtureToDisplay(vessel);
            window.OpenPanel();
            return window;
        }

        private VisualElement Add(string screen)
        {
            var root = Load(screen).Instantiate();
            _layer.Add(root);
            return root;
        }

        private static (string, string) ReadProperty(Window window, string name)
        {
            var row = window.Root.Q<PropertyRow>(name);
            return (row.Value, row.Unit);
        }

        private static List<string> ReadRows(Window window, string list)
        {
            return window.Root.Q(list).Query(className: "lab-row").ToList()
                .Select(row => row.Q<Label>("text").text + " " + row.Q<Label>("detail").text).ToList();
        }

        private static VisualTreeAsset Load(string screen)
        {
            return AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/com/ethnicthv/assets/ui-toolkit/Screens/" + screen + ".uxml");
        }

        private static int[] CountShells(ElementProperty element)
        {
            return ElementUtil.AnalyzeElectronConfiguration(element.ElectronConfiguration)
                .OrderBy(shell => shell.Key).Select(shell => shell.Value).ToArray();
        }
    }
}
