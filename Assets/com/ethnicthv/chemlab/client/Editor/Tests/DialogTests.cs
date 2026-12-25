using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.chemlab.client.api.core.game;
using com.ethnicthv.chemlab.client.ui.notebook;
using com.ethnicthv.chemlab.engine.mixture;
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

        private class Vessel : IMixtureContainer
        {
            private Mixture _mixture;
            private float _volume;
            private readonly float _maxVolume;

            public Vessel(float maxVolume, float volume = 0)
            {
                _maxVolume = maxVolume;
                if (volume > 0) SetMixtureAndVolume(Mixture.Pure(Molecules.Water), volume);
            }

            public float GetMaxVolume() => _maxVolume;
            public float GetVolume() => _volume;
            public void SetVolume(float volume) => _volume = volume;
            public Mixture GetMixture() => _mixture;
            public void SetMixture(Mixture mixture) => _mixture = mixture;
            public void SetMixtureAndVolume(Mixture mixture, float volume) => (_mixture, _volume) = (mixture, volume);
            public (Mixture mixture, float volume) GetMixtureAndVolume() => (_mixture, _volume);
            public bool IsEmpty() => _mixture == null;
            public void Clear() => (_mixture, _volume) = (null, 0);
        }

        private class Dish : ISolidContainer
        {
            public readonly Dictionary<Molecule, float> Solids = new();
            public void AddSolidMolecule(Molecule solid, float moles) => Solids[solid] = moles;
            public void RemoveSolidMolecule(Molecule solid) => Solids.Remove(solid);
            public bool IsSolidEmpty() => Solids.Count == 0;
            public void ClearSolid() => Solids.Clear();
            public bool ContainsSolidMolecule(Molecule solid) => Solids.ContainsKey(solid);
            public float GetSolidMoleculeAmount(Molecule solid) => Solids[solid];
            public bool TryGetSolidMoleculeAmount(Molecule solid, out float amount) => Solids.TryGetValue(solid, out amount);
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

        [TestCase("1.5", 1.5f)]
        [TestCase("1,5", 1.5f)]
        [TestCase(" 20 ", 20)]
        public void Amount_Reads(string text, float expected)
        {
            Assert.IsTrue(Amount.TryRead(text, out var amount));
            Assert.AreEqual(expected, amount, 1e-6f);
        }

        [Test]
        public void Amount_Refuses([Values(null, "", "abc", "-1", "0", "NaN", "Infinity", "1e99", "1,000.5",
            "99999999999999999999999999999999999999999999999")] string text)
        {
            Assert.IsFalse(Amount.TryRead(text, out _));
        }

        [Test]
        public void Pour_MovesTheAmountAndCloses()
        {
            var (source, target) = (new Vessel(1, 0.5f), new Vessel(1, 0.1f));
            var dialog = OpenPour(source, target);
            Assert.IsTrue(_stack.IsViewOpen);
            Write("amount", "200");
            dialog.Pour();
            Assert.AreEqual(0.3f, source.GetVolume(), 1e-5f);
            Assert.AreEqual(0.3f, target.GetVolume(), 1e-5f);
            Assert.IsFalse(_stack.IsViewOpen);
        }

        [Test]
        public void Pour_DoesNotTellWhatIsInTheVessels()
        {
            OpenPour(new Vessel(1, 0.5f), new Vessel(0.25f, 0.1f));
            foreach (var label in _root.Query<Label>().ToList()) StringAssert.DoesNotMatch(@"\d", label.text);
        }

        [Test]
        public void Pour_CanMoveAllThatItOffers()
        {
            var (source, target) = (new Vessel(1, 0.0333333f), new Vessel(1));
            var dialog = OpenPour(source, target);
            Write("amount", "33.33");
            dialog.Pour();
            Assert.IsFalse(_stack.IsViewOpen);
            Assert.Greater(target.GetVolume(), 0.0333f);
        }

        [Test]
        public void Pour_FillsATargetToTheTop()
        {
            //Note: with floats, 0.016 + (0.05 - 0.016) is more than 0.05
            var target = new Vessel(0.05f, 0.016f);
            var dialog = OpenPour(new Vessel(1, 0.5f), target);
            Write("amount", "34");
            dialog.Pour();
            Assert.AreEqual("", _root.Q<LabField>("amount").Error);
            Assert.AreEqual(0.05f, target.GetVolume(), 1e-6f);
        }

        [TestCase("abc", "number")]
        [TestCase("", "number")]
        [TestCase("-5", "number")]
        [TestCase("600", "not enough room")]
        [TestCase("400", "not enough room")]
        public void Pour_TellsWhatIsWrong(string amount, string message)
        {
            var (source, target) = (new Vessel(1, 0.5f), new Vessel(0.4f, 0.1f));
            var dialog = OpenPour(source, target);
            Write("amount", amount);
            dialog.Pour();
            StringAssert.Contains(message, _root.Q<LabField>("amount").Error);
            StringAssert.DoesNotContain("mL", _root.Q<LabField>("amount").Error);
            Assert.AreEqual(0.5f, source.GetVolume());
            Assert.AreEqual(0.1f, target.GetVolume());
            Assert.IsTrue(_stack.IsViewOpen);
        }

        [Test]
        public void Pour_TellsTheSmallerLimit()
        {
            var dialog = OpenPour(new Vessel(1, 0.1f), new Vessel(1, 0.5f));
            Write("amount", "600");
            dialog.Pour();
            Assert.AreEqual("There is not that much", _root.Q<LabField>("amount").Error);
        }

        [Test]
        public void Reopening_ForgetsTheOldTextAndError()
        {
            var dialog = OpenPour(new Vessel(1, 0.5f), new Vessel(1));
            Write("amount", "abc");
            dialog.Pour();
            dialog.ClosePanel();
            dialog.SetupPanel(new Vessel(1, 0.5f), new Vessel(1));
            dialog.OpenPanel();
            Assert.AreEqual("", _root.Q<LabField>("amount").Value);
            Assert.AreEqual("", _root.Q<LabField>("amount").Error);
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
        public void AddToBottle_FillsTheBottle()
        {
            var bottle = new Vessel(0.25f);
            var dialog = OpenAdd(Molecules.Water, new BottleChoice("Beaker", bottle, null));
            Assert.AreEqual("mL", _root.Q<LabField>("amount").Unit);
            Write("amount", "100");
            dialog.AddTo(0);
            Assert.AreEqual(0.1f, bottle.GetVolume(), 1e-6f);
            Assert.AreEqual(1, bottle.GetMixture().GetMolecules().Count());
        }

        [Test]
        public void AddToBottle_DoesNotOverfill()
        {
            var bottle = new Vessel(0.25f);
            var dialog = OpenAdd(Molecules.Water, new BottleChoice("Beaker", bottle, null));
            Write("amount", "300");
            dialog.AddTo(0);
            Assert.IsTrue(bottle.IsEmpty());
            StringAssert.Contains("room for 250 mL", _root.Q<LabField>("amount").Error);
        }

        [Test]
        public void AddToBottle_SolidGoesInAsMoles()
        {
            var dish = new Dish();
            var dialog = OpenAdd(Molecules.Copper, new BottleChoice("Dish", null, dish));
            Assert.AreEqual("mol", _root.Q<LabField>("amount").Unit);
            Write("amount", "0,5");
            dialog.AddTo(0);
            Assert.AreEqual(0.5f, dish.Solids[Molecules.Copper]);
        }

        [Test]
        public void AddToBottle_OffersOnlyEmptyOnes()
        {
            var bottles = new[] { new BottleChoice("Full", new Vessel(1, 0.5f), null), new BottleChoice("<i>A</i>", new Vessel(1), null),
                new BottleChoice("B", new Vessel(1), null) };
            var dialog = OpenAdd(Molecules.Water, bottles);
            CollectionAssert.AreEqual(new[] { "<i>A</i>", "B" }, dialog.Shown.Select(bottle => bottle.Name));

            Write("amount", "10");
            dialog.AddTo(0);
            CollectionAssert.AreEqual(new[] { "B" }, dialog.Shown.Select(bottle => bottle.Name));
            Assert.IsTrue(_stack.IsViewOpen, "more bottles can be filled");
        }

        [Test]
        public void AddToBottle_WithoutAnEmptyBottle_TellsIt()
        {
            var dialog = OpenAdd(Molecules.Water);
            Assert.AreEqual(UiText.NoEmptyBottle, _root.Q<Label>("advice").text);
            Write("amount", "10");
            Assert.DoesNotThrow(dialog.GoToBottles);
        }

        [Test]
        public void Dialogs_CloseWithTheirButton([Values("PourDialog", "NameDialog", "AddToBottleDialog")] string screen)
        {
            Assert.IsNotNull(Load(screen).Q<Button>("cancel-button"));
            Assert.IsNotNull(_root.Q(className: "lab-shade"), "clicks would go through to the laboratory");
        }

        private PourDialog OpenPour(IMixtureContainer source, IMixtureContainer target)
        {
            var dialog = new PourDialog(Load("PourDialog"), _stack);
            dialog.SetupPanel(source, target);
            dialog.OpenPanel();
            return dialog;
        }

        private NameDialog OpenName(IHasName thing)
        {
            var dialog = new NameDialog(Load("NameDialog"), _stack);
            dialog.SetupPanel(thing);
            dialog.OpenPanel();
            return dialog;
        }

        private AddToBottleDialog OpenAdd(Molecule molecule, params BottleChoice[] bottles)
        {
            var dialog = new AddToBottleDialog(Load("AddToBottleDialog"), _stack, _ => bottles, _ => "Water");
            dialog.SetupPanel(molecule);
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
