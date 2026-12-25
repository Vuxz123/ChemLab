using System;
using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.chemlab.client.api.core;
using com.ethnicthv.chemlab.client.core.game;
using com.ethnicthv.chemlab.client.ui.notebook;
using com.ethnicthv.chemlab.engine.molecule;
using com.ethnicthv.chemlab.engine.reaction;
using NUnit.Framework;
using UnityEditor;
using UnityEngine.UIElements;

namespace com.ethnicthv.chemlab.client.tests
{
    /// <summary>
    /// The pages of the notebook after the compounds: reactions, tools, and what the player makes.
    /// </summary>
    public class MenuPageTests
    {
        private class FakeTranslator : ITranslator
        {
            private readonly Dictionary<string, string> _map = new();
            public string Translate(string key) => _map.TryGetValue(key, out var value) ? value : key;
            public void AddTranslation(string key, string value) => _map[key] = value;
            public bool HasTranslation(string key) => _map.ContainsKey(key);
        }

        private class Page : IScreen
        {
            public VisualElement Root { get; } = new();
            public string Log = "";
            public void OnShown() => Log += "+";
            public void OnHidden() => Log += "-";
        }

        private FakeTranslator _translator;

        [OneTimeSetUp]
        public void RegisterReactions()
        {
            Assert.IsNotNull(StaticReactions.SodiumDissolution);
        }

        [SetUp]
        public void SetUp()
        {
            _translator = new FakeTranslator();
            MoleculeNames.AddTo(_translator);
        }

        private static VisualElement Load(string name)
        {
            return AssetDatabase.LoadAssetAtPath<VisualTreeAsset>($"Assets/com/ethnicthv/assets/ui-toolkit/Screens/{name}.uxml").Instantiate();
        }

        private static void Click(Button button)
        {
            typeof(Clickable).GetMethod("Invoke", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                .Invoke(button.clickable, new object[] { null });
        }

        private static void Write(VisualElement parent, string field, string text)
        {
            var element = parent.Q<LabField>(field);
            element.Value = text;
            //Note: without a panel no event says that the text has changed
            var changed = (Action<string>)typeof(LabField).GetField("Changed", System.Reflection.BindingFlags.Instance |
                System.Reflection.BindingFlags.NonPublic).GetValue(element);
            changed?.Invoke(text);
        }

        private static bool IsVisible(VisualElement element) => element.style.display != DisplayStyle.None;

        [Test]
        public void Finder_KnowsIdsNamesAndFormulas()
        {
            var all = Molecule.GetAllMolecules();
            (Molecule, string) Find(string text) => CompoundFinder.Find(_translator, all, text);

            Assert.AreEqual((Molecules.Water, (string)null), Find("water"));
            Assert.AreEqual((Molecules.SulfuricAcid, (string)null), Find(" sulfuric ACID "));
            Assert.AreEqual((Molecules.SulfuricAcid, (string)null), Find("H2SO4"));
            Assert.AreEqual((Molecules.SodiumIon, (string)null), Find("Na+"));
            Assert.AreEqual(((Molecule)null, UiText.NoSuchCompound), Find("sulf"));
        }

        [Test]
        public void Finder_DoesNotGuessBetweenTwoCompounds()
        {
            var twins = new List<Molecule>();
            foreach (var id in new[] { "twin_a_", "twin_b_" })
            {
                var form = new CompoundForm { Id = id + Guid.NewGuid().ToString("N"), Name = id, Formula = "CCCCCCO" };
                Assert.IsTrue(form.TryCreate(out var twin, out _));
                twins.Add(twin);
            }

            var all = Molecule.GetAllMolecules();
            Assert.AreEqual(((Molecule)null, UiText.SeveralCompounds), CompoundFinder.Find(new FakeTranslator(), all, TextOf(twins[0])));

            string TextOf(Molecule molecule) => engine.equation.TextbookFormula.Write(molecule) + molecule.GetSerializedCharge(false);
        }

        [Test]
        public void Reactions_AreFoundByTheirCompounds()
        {
            var screen = new ReactionsScreen(Load("Reactions"), _translator, ReactingReaction.GetAllReactions);
            screen.OnShown();
            Assert.AreEqual(ReactingReaction.GetAllReactions().Count(), screen.Shown.Count);

            var reaction = screen.Shown.First(other => other.GetReactants().Count > 0);
            screen.Search(CompoundDetails.WriteName(_translator, reaction.GetReactants()[0]));
            CollectionAssert.Contains(screen.Shown, reaction);
            Assert.Less(screen.Shown.Count, ReactingReaction.GetAllReactions().Count());
        }

        [Test]
        public void EveryReaction_CanBeShown()
        {
            var screen = new ReactionsScreen(Load("Reactions"), _translator, ReactingReaction.GetAllReactions);
            screen.OnShown();
            foreach (var reaction in screen.Shown.ToList())
            {
                screen.Select(reaction);
                Assert.AreEqual(reaction.GetReactants().Count, screen.Root.Q("reactants").childCount, reaction.GetId());
                Assert.AreEqual(reaction.GetProducts().Count, screen.Root.Q("products").childCount, reaction.GetId());
                Assert.AreEqual(ReactionText.GetCatalysts(reaction).Count > 0, IsVisible(screen.Root.Q("catalyst-part")), reaction.GetId());
            }
        }

        [Test]
        public void Equation_IsWrittenWithSmallNumbers()
        {
            Assert.AreEqual("2 H<sub>2</sub>O + ? → Na<sup>+</sup>",
                ReactionText.WriteEquation(new[] { (Molecules.Water, 2), (null, 1) }, new[] { (Molecules.SodiumIon, 1) }));
            Assert.AreEqual("? ⇌ ?", ReactionText.WriteEquation(Array.Empty<(Molecule, int)>(), Array.Empty<(Molecule, int)>(), true));
        }

        [Test]
        public void Tools_AreMadeWithTheirLabel()
        {
            string created = null;
            var hasRoom = true;
            var screen = new ToolsScreen(Load("Tools"), () => new[]
            {
                new ToolChoice("Beaker", 0.25f, true, label =>
                {
                    created = label;
                    return hasRoom ? UiText.OnACounter : null;
                }),
                new ToolChoice("Tongs", null, false, _ => UiText.OnTheBench)
            });
            Assert.IsFalse(screen.Root.Q<Button>("create-button").enabledSelf);
            screen.OnShown();
            Assert.AreEqual("250 mL", screen.Root.Q<PropertyRow>("volume").Value);

            screen.Root.Q<LabField>("label").Value = " waste ";
            screen.Create();
            Assert.AreEqual("waste", created);
            Assert.AreEqual("Beaker is " + UiText.OnACounter, screen.Root.Q<Label>("message").text);
            Assert.AreEqual("", screen.Root.Q<LabField>("label").Value);

            hasRoom = false;
            screen.Root.Q<LabField>("label").Value = "waste";
            screen.Create();
            Assert.AreEqual(UiText.NoRoom, screen.Root.Q<Label>("message").text);
            Assert.AreEqual("waste", screen.Root.Q<LabField>("label").Value, "the player can try it again");

            screen.Select(screen.Shown[1]);
            Assert.IsFalse(IsVisible(screen.Root.Q("label")));
            Assert.IsFalse(IsVisible(screen.Root.Q("volume")));
            Assert.AreEqual("", screen.Root.Q<Label>("message").text);
        }

        [Test]
        public void NewCompound_ShowsWhatIsWrongAtItsField()
        {
            var screen = new NewCompoundScreen(Load("NewCompound"), _translator);
            Write(screen.Root, "id", "page_compound");
            Write(screen.Root, "name", "<b>Mine</b>");
            Write(screen.Root, "formula", "CC(");
            Write(screen.Root, "density", "heavy");

            screen.Create();

            Assert.AreEqual(UiText.NotAStructure, screen.Root.Q<LabField>("formula").Error);
            Assert.AreEqual(UiText.NotAnAmount, screen.Root.Q<LabField>("density").Error);
            Assert.AreEqual("", screen.Root.Q<LabField>("name").Error);
            Assert.AreEqual(UiText.LookAtTheFields, screen.Root.Q<Label>("message").text);
            Assert.IsFalse(Molecule.IsMolecule("page_compound"));
            Assert.AreEqual("CC(", screen.Root.Q<LabField>("formula").Value, "nothing is lost");
        }

        [Test]
        public void NewCompound_IsNamedAndTheFormIsEmptyAgain()
        {
            var id = "page_" + Guid.NewGuid().ToString("N");
            var screen = new NewCompoundScreen(Load("NewCompound"), _translator);
            Write(screen.Root, "id", id);
            Write(screen.Root, "name", " My compound ");
            Write(screen.Root, "formula", "CCO");
            Assert.AreEqual("46.07", screen.Root.Q<PropertyRow>("mass").Value);
            Assert.AreEqual("0", screen.Root.Q<PropertyRow>("charge").Value);

            screen.Create();

            Assert.AreEqual("My compound", CompoundDetails.WriteName(_translator, Molecule.GetMolecule(id)));
            Assert.AreEqual(UiText.IsAdded("My compound"), screen.Root.Q<Label>("message").text);
            Assert.IsTrue(screen.Root.Query<LabField>().ToList().All(field => field.Value == "" && field.Error == ""));
            Assert.AreEqual("", screen.Root.Q<PropertyRow>("mass").Value);
        }

        [Test]
        public void NewReaction_WritesItsEquationAndTellsWhatIsWrong()
        {
            var screen = new NewReactionScreen(Load("NewReaction"), _translator, Molecule.GetAllMolecules);
            var equation = screen.Root.Q<Label>("equation");
            Assert.AreEqual("? → ?", equation.text);
            var reactant = screen.Root.Q("reactants").Q<ReactionPartRow>();
            Write(reactant, "compound", "Water");
            Write(reactant, "ratio", "2");
            Assert.AreEqual("2 H<sub>2</sub>O → ?", equation.text);

            screen.Create();

            Assert.AreEqual("", reactant.Q<LabField>("compound").Error);
            Assert.AreEqual(UiText.IsMissing, screen.Root.Q("products").Q<LabField>("compound").Error);
            Assert.AreEqual(UiText.IsMissing, screen.Root.Q<LabField>("id").Error);

            Click(reactant.Q<Button>("remove-button"));
            Assert.AreEqual(0, screen.Root.Q("reactants").childCount);
            screen.Create();
            Assert.AreEqual(UiText.NoReactants, screen.Root.Q<Label>("message").text);
        }

        [Test]
        public void Menu_ShowsOnePageAndRemembersIt()
        {
            var (first, second, stack) = (new Page(), new Page(), new ScreenStack());
            var menu = new NotebookMenu(Load("Menu"));
            var closings = 0;
            menu.Closed += () => closings++;
            menu.AddPage("compounds-tab", first);
            menu.AddPage("reactions-tab", second);
            Assert.AreEqual("", first.Log + second.Log, "nothing is open yet");

            stack.Open(menu);
            Click(menu.Root.Q<Button>("reactions-tab"));
            Assert.AreEqual(("+-", "+"), (first.Log, second.Log));
            Assert.AreEqual((false, true), (IsVisible(first.Root), IsVisible(second.Root)));
            CollectionAssert.AreEqual(new[] { "reactions-tab" }, menu.Root.Query<Button>(className: "lab-tab--on").ToList().Select(tab => tab.name));

            stack.TryCloseTop();
            stack.Open(menu);
            Assert.AreEqual(1, closings);
            Assert.AreEqual(("+-", "+-+"), (first.Log, second.Log));
        }
    }
}
