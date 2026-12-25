using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Runtime.Serialization;
using com.ethnicthv.chemlab.client.game.find;
using com.ethnicthv.chemlab.client.game.reaction;
using com.ethnicthv.chemlab.client.game.room;
using com.ethnicthv.chemlab.client.ui.notebook;
using com.ethnicthv.chemlab.engine.mixture;
using com.ethnicthv.chemlab.engine.molecule;
using com.ethnicthv.chemlab.engine.reaction;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace com.ethnicthv.chemlab.client.tests
{
    /// <summary>
    /// The dialogs with a list that gets shorter while the player types.
    /// </summary>
    public class SearchDialogTests
    {
        private class Words : SearchDialog<string>
        {
            public List<string> All = new() { "Water", "<b>Acid</b>", "Waste" };
            public string Chosen;

            public Words(VisualElement root, ScreenStack stack) : base(root, stack, "Words", "Choose a word") { }
            protected override List<string> GetAll() => All.ToList();
            protected override List<string> Find(List<string> all, string text) => all.Where(word => word.Contains(text)).ToList();
            protected override (string, string) Describe(string item) => (item, "a <i>word</i>");
            protected override void Choose(string item) => Chosen = item;
        }

        private readonly List<GameObject> _things = new();
        private ScreenStack _stack;
        private VisualElement _root;
        private Words _words;

        [SetUp]
        public void SetUp()
        {
            _stack = new ScreenStack();
            _words = new Words(Load(), _stack);
            _words.OpenPanel();
        }

        [TearDown]
        public void TearDown()
        {
            _things.ForEach(Object.DestroyImmediate);
            _things.Clear();
        }

        [Test]
        public void Typing_ShortensTheList()
        {
            Assert.AreEqual(3, _words.Shown.Count);
            Assert.AreEqual("Choose a word", Message);
            _words.Search("Wa");
            CollectionAssert.AreEqual(new[] { "Water", "Waste" }, _words.Shown);
            _words.Search("zzz");
            Assert.IsEmpty(_words.Shown);
            Assert.AreEqual(UiText.NothingFound, Message);
        }

        [Test]
        public void Enter_ChoosesTheFirst()
        {
            _words.Search("Was");
            _words.ChooseFirst();
            Assert.AreEqual("Waste", _words.Chosen);
        }

        [Test]
        public void Enter_WithoutAResult_DoesNothing()
        {
            _words.Search("zzz");
            _words.ChooseFirst();
            Assert.IsNull(_words.Chosen);
        }

        [Test]
        public void Refresh_KeepsTheSearch()
        {
            _root.Q<LabField>("search").Value = "Wa";
            _words.Search("Wa");
            _words.All.Add("Wax");
            _words.Refresh();
            CollectionAssert.AreEqual(new[] { "Water", "Waste", "Wax" }, _words.Shown);
            Assert.AreEqual("Wa", _root.Q<LabField>("search").Value);
        }

        [Test]
        public void Opening_StartsWithAnEmptySearch()
        {
            _root.Q<LabField>("search").Value = "Wa";
            _words.Search("Wa");
            _words.ClosePanel();
            _words.OpenPanel();
            Assert.AreEqual("", _root.Q<LabField>("search").Value);
            Assert.AreEqual(3, _words.Shown.Count);
        }

        [Test]
        public void Selection_IsForgottenWithANewSearch()
        {
            var list = _root.Q<ListView>("list");
            list.selectedIndex = 1;
            _words.Search("Wa");
            Assert.AreEqual(-1, list.selectedIndex);

            list.selectedIndex = 1;
            _words.ClosePanel();
            _words.OpenPanel();
            Assert.AreEqual(-1, list.selectedIndex);
        }

        [Test]
        public void Selection_FollowsItsItem()
        {
            var list = _root.Q<ListView>("list");
            list.selectedIndex = 0;
            _words.All.Insert(0, "Salt");
            _words.Refresh();
            Assert.AreEqual("Water", list.selectedItem);

            _words.All.Remove("Water");
            _words.Refresh();
            Assert.AreEqual(-1, list.selectedIndex);
        }

        [Test]
        public void Reactions_KeepTheSelectedVessel()
        {
            var (a, b) = (CreateItem("A", 1).Place, CreateItem("B", 2).Place);
            var spots = new List<ReactionSpot> { CreateSpot(a), CreateSpot(b) };
            var dialog = new ReactionDialog(Load(), _stack);
            dialog.OpenPanel(() => spots, _ => { });
            var list = _root.Q<ListView>("list");
            list.selectedIndex = 0;
            //Note: every look at the laboratory makes new ones
            spots = new List<ReactionSpot> { CreateSpot(b), CreateSpot(a) };
            dialog.Refresh();
            Assert.AreEqual(1, list.selectedIndex);
        }

        [Test]
        public void Reactions_AreFoundByTheirVesselOnly()
        {
            Assert.IsNotNull(StaticReactions.SodiumDissolution);
            var log = new ReactionLog();
            var mixture = Mixture.CreateMixture();
            foreach (var (molecule, moles) in new[] { (Molecules.Water, 55f), (Molecules.SodiumIon, 0.5f), (Molecules.Hydroxide, 0.5f), (Molecules.Proton, 0.5f), (Molecules.Chloride, 0.5f) })
                mixture.AddMoles(molecule, moles, out _);
            mixture.Journal = log.Journal;
            mixture.DisturbEquilibrium();
            for (var i = 0; i < 20; i++)
            {
                mixture.Tick(out _);
                log.Update(0.05f, mixture);
            }

            Assert.IsNotEmpty(log.Entries);
            var spot = CreateSpot(CreateItem("A", 1).Place);
            foreach (var (name, value) in new (string, object)[] { ("Reactions", log), ("Name", "Beaker") })
                typeof(ReactionSpot).GetField($"<{name}>k__BackingField", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(spot, value);
            var dialog = new ReactionDialog(Load(), _stack);
            dialog.OpenPanel(() => new List<ReactionSpot> { spot }, _ => { });
            dialog.Search("beak");
            Assert.AreEqual(1, dialog.Shown.Count);
            dialog.Search("HCl");
            Assert.IsEmpty(dialog.Shown);
        }

        // Real ones need a vessel in which something reacts
        private static ReactionSpot CreateSpot(Component owner)
        {
            var spot = (ReactionSpot)FormatterServices.GetUninitializedObject(typeof(ReactionSpot));
            typeof(ReactionSpot).GetField("<Owner>k__BackingField", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(spot, owner);
            return spot;
        }

        [Test]
        public void Names_AreNotRichText()
        {
            var list = _root.Q<ListView>("list");
            var row = list.makeItem();
            list.bindItem(row, 1);
            Assert.AreEqual("<b>Acid</b>", row.Q<Label>("text").text);
            Assert.IsFalse(row.Q<Label>("text").enableRichText);
        }

        [Test]
        public void Find_TellsWhereThingsAreAndTracksOne()
        {
            var culture = CultureInfo.CurrentCulture;
            try
            {
                CultureInfo.CurrentCulture = new CultureInfo("vi-VN");
                var items = FoundItem.KeepNearest(new[] { CreateItem("Beaker", 22.5f), CreateItem("Beaker", 60), CreateItem("Tube", 15) },
                    Vector3.zero);
                FoundItem tracked = null;
                var dialog = new FindDialog(Load(), _stack);
                dialog.OpenPanel(() => items, item => tracked = item);
                Assert.AreEqual(("Beaker", "1.5 m, 2 of them"), ReadRow(0));
                Assert.AreEqual(("Tube", "1.0 m"), ReadRow(1));

                dialog.Search("tube");
                dialog.ChooseFirst();
                Assert.AreEqual("Tube", tracked.Name);
                Assert.AreNotEqual(dialog, _stack.Top);
            }
            finally
            {
                CultureInfo.CurrentCulture = culture;
            }
        }

        [Test]
        public void Substances_ShowTheirFormula()
        {
            OpenSubstances(_ => true);
            Assert.AreEqual(("Sulfuric Acid", "H<sub>2</sub>SO<sub>4</sub>"), ReadRow(0));
            Assert.AreEqual(("Hydrogen Peroxide Solution", "in water"), ReadRow(1));
        }

        [Test]
        public void FullCounter_KeepsTheDialogOpen()
        {
            var dialog = OpenSubstances(_ => false);
            dialog.ChooseFirst();
            Assert.AreEqual(dialog, _stack.Top);
            Assert.AreEqual("The counter is full, remove a jar first", Message);
            Assert.IsTrue(_root.Q("message").ClassListContains("dialog__problem"));
            dialog.Search("");
            Assert.IsFalse(_root.Q("message").ClassListContains("dialog__problem"));
        }

        [Test]
        public void HandedOutSubstance_ClosesTheDialog()
        {
            Substance handedOut = null;
            var dialog = OpenSubstances(substance => (handedOut = substance) != null);
            dialog.ChooseFirst();
            Assert.AreEqual("Sulfuric Acid", handedOut.Name);
            Assert.AreNotEqual(dialog, _stack.Top);
        }

        [Test]
        public void Reactions_TellWhenNothingReacts()
        {
            var dialog = new ReactionDialog(Load(), _stack);
            dialog.OpenPanel(() => new List<ReactionSpot>(), _ => { });
            Assert.AreEqual(UiText.NothingReacts, Message);
            Assert.DoesNotThrow(dialog.ChooseFirst);
        }

        private string Message => _root.Q<Label>("message").text;

        private SubstanceDialog OpenSubstances(Func<Substance, bool> tryHandOut)
        {
            var dialog = new SubstanceDialog(Load(), _stack);
            dialog.SetupPanel(() => new List<Substance>
            {
                new("Sulfuric Acid", Molecules.SulfuricAcid), new("Hydrogen Peroxide", Molecules.HydrogenPeroxide)
            }, tryHandOut);
            dialog.OpenPanel();
            return dialog;
        }

        private (string, string) ReadRow(int index)
        {
            var list = _root.Q<ListView>("list");
            var row = list.makeItem();
            list.bindItem(row, index);
            return (row.Q<Label>("text").text, row.Q<Label>("detail").text);
        }

        private FoundItem CreateItem(string name, float distance)
        {
            var place = new GameObject(name) { transform = { position = distance * Vector3.forward } };
            _things.Add(place);
            return new FoundItem(name, null, place.transform, true);
        }

        private VisualElement Load()
        {
            return _root = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(
                "Assets/com/ethnicthv/assets/ui-toolkit/Screens/SearchDialog.uxml").CloneTree();
        }
    }
}
