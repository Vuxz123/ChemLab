using System.Linq;
using System.Reflection;
using System.Runtime.Serialization;
using com.ethnicthv.chemlab.client.editor;
using com.ethnicthv.chemlab.client.api.core.game;
using com.ethnicthv.chemlab.client.game;
using com.ethnicthv.chemlab.client.game.reaction;
using com.ethnicthv.chemlab.client.game.room;
using com.ethnicthv.chemlab.client.game.tool;
using com.ethnicthv.chemlab.engine.mixture;
using com.ethnicthv.chemlab.engine.molecule;
using com.ethnicthv.chemlab.engine.reaction;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace com.ethnicthv.chemlab.client.tests
{
    public class ChalkboardTests
    {
        private const float Tick = 0.05f;
        private const string Neutralization = "NaOH + HCl → NaCl + H2O";

        private ReactionLog _log;
        private Mixture _mixture;
        private GameObject _object;

        [OneTimeSetUp]
        public void RegisterReactions()
        {
            Assert.IsNotNull(StaticReactions.SodiumDissolution);
        }

        [SetUp]
        public void SetUp()
        {
            _log = new ReactionLog();
            _mixture = Mixture.CreateMixture();
            _mixture.AddMoles(Molecules.Water, 55, out _);
            _mixture.Journal = _log.Journal;
        }

        [TearDown]
        public void TearDown()
        {
            if (_object != null) Object.DestroyImmediate(_object);
        }

        private void Add(params (Molecule Molecule, float Moles)[] content)
        {
            foreach (var (molecule, moles) in content) _mixture.AddMoles(molecule, moles, out _);
            _mixture.DisturbEquilibrium();
        }

        private void AddAcidAndBase()
        {
            Add((Molecules.SodiumIon, 0.5f), (Molecules.Hydroxide, 0.5f), (Molecules.Proton, 0.5f), (Molecules.Chloride, 0.5f));
        }

        private void Wait(float seconds)
        {
            for (var i = 0; i < seconds / Tick; i++)
            {
                _mixture.SetTemperature(298);
                _mixture.Tick(out _);
                _log.Update(Tick, _mixture);
            }
        }

        [Test]
        public void Log_RemembersAFastReactionForAMinute()
        {
            AddAcidAndBase();
            Wait(1);
            Assert.AreEqual(Neutralization, _log.Entries.Single().Equation.Plain);
            Assert.IsTrue(_log.Entries[0].IsRunning);

            Wait(30);
            Assert.IsFalse(_log.Entries.Single().IsRunning);
            Wait(60);
            Assert.IsEmpty(_log.Entries);
        }

        [Test]
        public void ListOfReactions_TellsWhereButNotWhatReacts()
        {
            var spot = (ReactionSpot)FormatterServices.GetUninitializedObject(typeof(ReactionSpot));
            typeof(ReactionSpot).GetField("<Reactions>k__BackingField", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(spot, _log);
            AddAcidAndBase();
            Wait(1);
            Assert.AreEqual("reacting now, 0.0 m", spot.Describe());
            Wait(30);
            StringAssert.IsMatch(@"^\d+ s ago, 0\.0 m$", spot.Describe());
        }

        [Test]
        public void Log_OfWater_IsEmpty()
        {
            Wait(2);
            Assert.IsEmpty(_log.Entries);
        }

        [Test]
        public void Page_KeepsAReactionThatIsOver()
        {
            var page = new BoardPage();
            AddAcidAndBase();
            Wait(1);
            page.Update(_log.Entries);
            Assert.IsTrue(page.IsRunning);

            Wait(30);
            Add((Molecules.Zinc, 0.3f), (Molecules.Proton, 1), (Molecules.Chloride, 1));
            Wait(5);
            page.Update(_log.Entries);
            Assert.AreEqual(Neutralization, page.Rows[0].Equation.Plain);
            Assert.IsFalse(page.Rows[0].IsRunning);
            Assert.AreEqual("Zn + 2HCl → ZnCl2 + H2↑", page.Rows[1].Equation.Plain);
            Assert.IsTrue(page.Rows[1].IsRunning);

            page.Update(new ReactionLog.Entry[0]);
            Assert.IsFalse(page.IsRunning);
            Assert.IsFalse(page.IsEmpty);
        }

        [Test]
        public void HeatedSolids_LogTheirReaction()
        {
            var solids = new HeatedSolids();
            solids.Sample.Add(Molecules.CalciumCarbonate, 0.05f);
            for (var i = 0; i < 600; i++)
            {
                solids.Sample.Step(Tick, 1500, 1300, 298, 25, 0.9);
                solids.Reactions.UpdateDry(Tick, solids.Sample.Temperature);
            }

            var equation = solids.Reactions.Entries.Single().Equation;
            Assert.AreEqual("CaCO3 → CaO + CO2↑", equation.Plain);
            Assert.AreEqual("t°", equation.Condition);
        }

        [Test]
        public void Board_WritesAndIsWiped()
        {
            _object = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(LabRoomBuilder.RoomPath));
            var board = _object.GetComponentInChildren<Chalkboard>();
            Assert.IsNull(board.GetOperation());

            AddAcidAndBase();
            Wait(1);
            board.Follow("Beaker", _object.transform, _log);
            var texts = board.GetComponentsInChildren<TextMeshPro>().Select(text => text.text).ToList();
            Assert.AreEqual("Beaker: reacting now", texts[0]);
            Assert.That(texts[1], Does.StartWith("NaOH + HCl").And.Contains("NaCl + H<sub>2</sub>O"));
            Assert.That(texts[2], Does.StartWith("H<sup>+</sup> + OH<sup>-</sup>"));

            Assert.IsNotNull(board.GetOperation());
            board.Operate();
            Assert.That(board.GetComponentsInChildren<TextMeshPro>().Select(text => text.text), Is.All.Empty);
            Assert.IsNull(board.GetOperation());
        }

        private static Substance CreateUnknown()
        {
            return new Substance("Unknown Acid", Molecules.HydrochloricAcid, (Molecules.Proton, 0.5f), (Molecules.Chloride, 0.5f)).WithSecret("0.5 M");
        }

        [Test]
        public void Board_WritesOnlyWhatIsKnown()
        {
            _object = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(LabRoomBuilder.RoomPath));
            var board = _object.GetComponentInChildren<Chalkboard>();
            var acid = CreateUnknown();
            _log.Secrets.Add(new SecretContents(acid));
            AddAcidAndBase();
            Wait(1);
            board.Follow("Beaker", _object.transform, _log);
            string Read(int line) => board.GetComponentsInChildren<TextMeshPro>()[line].text;
            Assert.That(Read(1), Does.StartWith("NaOH + ? ").And.EndsWith("? + H<sub>2</sub>O"));
            Assert.That(Read(2), Does.StartWith("H<sup>+</sup> + OH<sup>-</sup>"));
            CollectionAssert.AreEqual(new[] { acid }, board.Page.FindUnknown());
            var chalk = AssetDatabase.LoadAssetAtPath<GameObject>(LabToolBuilder.ToolFolder + "Chalk.prefab").GetComponentInChildren<Chalk>();
            Assert.AreEqual("Write what the ? is", chalk.GetUse(board.gameObject, out _));

            acid.FindOut();
            board.Follow("Beaker", _object.transform, _log);
            Assert.That(Read(1), Does.StartWith("NaOH + HCl").And.Contains("NaCl"));
            Assert.IsEmpty(board.Page.FindUnknown());
            Assert.AreEqual("Write a reaction", chalk.GetUse(board.gameObject, out _));
        }

        [Test]
        public void Board_DoesNotTellMoreWhenTheVesselIsEmptied()
        {
            _log.Secrets.Add(new SecretContents(CreateUnknown()));
            AddAcidAndBase();
            Wait(1);
            _log.Secrets.Clear();
            var page = new BoardPage();
            page.Update(_log.Entries);
            Assert.AreEqual("NaOH + ?", page.Rows[0].Reactants);
        }

        [TestCase("Zn + 2HCl", "Zn + ?")]
        [TestCase("ZnCl<sub>2</sub> + H<sub>2</sub>↑", "? + H<sub>2</sub>↑")]
        [TestCase("AgCl↓ + HNO<sub>3</sub>", "?↓ + HNO<sub>3</sub>")]
        [TestCase("FeCl<sub>3</sub> + 3H<sub>2</sub>O", "? + 3H<sub>2</sub>O")]
        [TestCase("Fe(OH)<sub>3</sub> + 3HCl", "Fe(OH)<sub>3</sub> + ?")]
        [TestCase("Ag<sup>+</sup> + Cl<sup>-</sup>", "Ag<sup>+</sup> + ?")]
        [TestCase("C<sub>6</sub>H<sub>6</sub> + CaO", "C<sub>6</sub>H<sub>6</sub> + CaO")]
        public void Mask_HidesWhatTellsTheSecret(string side, string expected)
        {
            Assert.AreEqual(expected, EquationMask.Hide(side, new[] { CreateUnknown() }));
            Assert.AreEqual(side, EquationMask.Hide(side, new Substance[0]));
        }

        [Test]
        public void UnknownSubstance_IsRememberedWhereItIsPoured()
        {
            var acid = CreateUnknown();
            IMixtureContainer jar = new SubstanceSupply(acid), pipet = new LiquidPortion(0.01f);
            var beaker = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(LabToolBuilder.ToolFolder + "Beaker.prefab"));
            _object = beaker;
            IMixtureContainer bottle = beaker.GetComponentInChildren<BottleBehaviour>();
            Assert.IsTrue(jar.TryPourInto(pipet, 0.01f));
            Assert.IsTrue(pipet.TryPourInto(bottle, 0.01f));
            CollectionAssert.AreEqual(new[] { acid }, bottle.Secrets.FindUnknown());
            Assert.IsEmpty(pipet.Secrets.FindUnknown(), "nothing is left in it");
            bottle.TakeVolume(0.004f);
            Assert.IsNotEmpty(bottle.Secrets.FindUnknown());
            bottle.TakeVolume(1);
            Assert.IsEmpty(bottle.Secrets.FindUnknown());

            IMixtureContainer water = new SubstanceSupply(new Substance("Water", Molecules.Water));
            water.TryPourInto(bottle, 0.01f);
            Assert.IsEmpty(bottle.Secrets.FindUnknown());
        }

        [Test]
        public void Chalk_IsOnlyUsedOnTheBoard()
        {
            _object = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(LabRoomBuilder.RoomPath));
            var chalk = AssetDatabase.LoadAssetAtPath<GameObject>(LabToolBuilder.ToolFolder + "Chalk.prefab").GetComponentInChildren<Chalk>();
            var board = _object.GetComponentInChildren<Chalkboard>();
            Assert.IsNotNull(chalk.GetUse(board.GetComponentInChildren<BoxCollider>().gameObject, out _));
            Assert.IsNull(chalk.GetUse(_object.transform.Find("Structure/Floor").gameObject, out _));
        }

        [Test]
        public void Font_HasAllSigns()
        {
            var font = ChalkFont.Get();
            foreach (var letter in "ABZaz09()[]+-?" + ChalkFont.Signs) Assert.IsTrue(font.HasCharacter(letter, true), letter.ToString());
        }
    }
}
