using System;
using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.chemlab.engine.api;
using com.ethnicthv.chemlab.engine.api.molecule.group;
using com.ethnicthv.chemlab.engine.api.reaction;
using com.ethnicthv.chemlab.engine.formula;
using com.ethnicthv.chemlab.engine.mixture;
using com.ethnicthv.chemlab.engine.molecule;
using com.ethnicthv.chemlab.engine.reaction;
using com.ethnicthv.chemlab.engine.util;
using NUnit.Framework;

namespace com.ethnicthv.chemlab.engine.tests
{
    public class AromaticReactionTests
    {
        private const float RoomTemperature = 298.15f;

        private static Molecule Find(string code)
        {
            return Molecule.Builder.Create(true).Structure(Formula.Deserialize(code)).Build();
        }

        private static Molecule Registered(string id)
        {
            Assert.IsTrue(Molecule.IsMolecule(id), id + " is not registered");
            return Molecule.GetMolecule(id);
        }

        private static Mixture Mix(params (Molecule molecule, float moles)[] content)
        {
            var mixture = Mixture.CreateMixture();
            foreach (var (molecule, moles) in content) mixture.AddMoles(molecule, moles, out _);
            return mixture;
        }

        private static void Run(Mixture mixture, float seconds, float temperature = RoomTemperature)
        {
            for (var i = 0; i < seconds * 20; i++)
            {
                mixture.SetTemperature(temperature);
                mixture.DisturbEquilibrium();
                mixture.Stirring = 1;
                mixture.Tick(out _);
            }
        }

        private static Mixture NitratingMixture(Molecule molecule, float moles = 2)
        {
            return Mix((molecule, moles), (Registered("nitric_acid"), 6), (Molecules.SulfuricAcid, 9));
        }

        [Test]
        public void Nitration_Benzene_GivesNitrobenzeneAndWater()
        {
            var mixture = NitratingMixture(Registered("benzene"));

            Run(mixture, 300, 330);

            Assert.Greater(mixture.GetMoles(Registered("nitrobenzene")), 1.5f);
            Assert.Greater(mixture.GetMoles(Molecules.Water), 1.5f);
        }

        [Test]
        public void Nitration_WithoutSulfuricAcid_DoesNotHappen()
        {
            var mixture = Mix((Registered("benzene"), 2), (Registered("nitric_acid"), 6));

            Run(mixture, 60, 330);

            Assert.AreEqual(2, mixture.GetMoles(Registered("benzene")), 0.0001f);
        }

        [Test]
        public void Nitration_InALotOfWater_IsSlower()
        {
            //Note: so little that all of it is dissolved, as drops would have to wait for the acid
            var concentrated = NitratingMixture(Registered("benzene"), 0.02f);
            var diluted = NitratingMixture(Registered("benzene"), 0.02f);
            diluted.AddMoles(Molecules.Water, 40, out _);

            Run(concentrated, 20, 330);
            Run(diluted, 20, 330);

            Assert.Less(diluted.GetMoles(Registered("nitrobenzene")) * 4,
                concentrated.GetMoles(Registered("nitrobenzene")));
        }

        [Test]
        public void Sulfonation_Benzene_GivesBenzenesulfonicAcid()
        {
            var mixture = Mix((Registered("benzene"), 2), (Molecules.Oleum, 8));

            Run(mixture, 600);

            Assert.Greater(mixture.GetMoles(Registered("benzenesulfonic_acid")), 1.5f);
            Assert.Greater(mixture.GetMoles(Molecules.SulfuricAcid), 1.5f);
        }

        [TestCase("benzene", false, false)]
        [TestCase("benzene", true, true)]
        [TestCase("toluene", false, false)]
        [TestCase("phenol", false, true)]
        [TestCase("aniline", false, true)]
        public void Bromination_NeedsACatalystUnlessTheRingIsVeryReactive(string id, bool hasCatalyst, bool reacts)
        {
            var molecule = Registered(id);
            var mixture = Mix((molecule, 1), (Registered("bromine"), 5));
            if (hasCatalyst) mixture.AddMoles(Registered("iron_III_bromide"), 0.1f, out _);

            Run(mixture, 300);

            if (reacts) Assert.Less(mixture.GetMoles(molecule), 0.3f);
            else Assert.AreEqual(1, mixture.GetMoles(molecule), 0.0001f);
        }

        [Test]
        public void Bromination_PhenolWithEnoughBromine_GivesTribromophenol()
        {
            var mixture = Mix((Registered("phenol"), 1), (Registered("bromine"), 4), (Molecules.Water, 20));

            Run(mixture, 120);

            Assert.Greater(Amounts(mixture)[Find("benzene:OH,Br,,Br,,Br").GetFullID()], 0.9f);
        }

        // Where the second group goes depends on the first one
        [TestCase("benzene:C", "benzene:C,N^1(=O)O^-1 benzene:C,,,N^1(=O)O^-1", TestName = "Toluene, ortho and para")]
        [TestCase("benzene:OH", "benzene:OH,N^1(=O)O^-1 benzene:OH,,,N^1(=O)O^-1", TestName = "Phenol, ortho and para")]
        [TestCase("benzene:Cl", "benzene:Cl,N^1(=O)O^-1 benzene:Cl,,,N^1(=O)O^-1", TestName = "Chlorobenzene, ortho and para")]
        [TestCase("benzene:N^1(=O)O^-1", "benzene:N^1(=O)O^-1,,N^1(=O)O^-1", TestName = "Nitrobenzene, meta")]
        [TestCase("benzene:C(=O)OH", "benzene:C(=O)OH,,N^1(=O)O^-1", TestName = "Benzoic acid, meta")]
        [TestCase("benzene:C#N", "benzene:C#N,,N^1(=O)O^-1", TestName = "Benzonitrile, meta")]
        [TestCase("benzene:C,,,N^1(=O)O^-1", "benzene:C,N^1(=O)O^-1,,N^1(=O)O^-1", TestName = "4-nitrotoluene, both agree")]
        [TestCase("linear:N1=CC=CC=C1", "", TestName = "Pyridine, none")]
        [TestCase("linear:C1CCCCC1", "", TestName = "Cyclohexane, none")]
        [TestCase("benzene:C,C,C,C,C,C", "", TestName = "Hexamethylbenzene, no room")]
        public void Nitration_FollowsTheGroupsOfTheRing(string code, string expected)
        {
            var ring = Find(code);
            var groups = ring.GetGroups().ToDictionary(group => group, _ => new List<Molecule> { ring });
            var content = new[] { ring, Molecules.NitricAcid, Molecules.SulfuricAcid }.ToDictionary(molecule => molecule, _ => 1f);
            var reactions = new CustomList<IReactingReaction>();

            if (groups.ContainsKey(MoleculeGroup.Aromatic))
                AromaticReactions.Nitration.CheckForReaction(new ReactionContext(groups, content), reactions);

            CollectionAssert.AreEquivalent(
                expected.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(product => Find(product).GetFullID()),
                reactions.GetList().SelectMany(reaction => reaction.GetProducts()).Where(product => product != Molecules.Water)
                    .Select(product => product.GetFullID()));
        }

        [Test]
        public void Nitration_ReactiveRings_AreFaster()
        {
            float Reacted(string id)
            {
                //Note: dissolved, as the drops make all of them wait
                var mixture = NitratingMixture(Registered(id), 0.02f);
                Run(mixture, 2);
                return 0.02f - mixture.GetMoles(Registered(id));
            }

            Assert.Greater(Reacted("toluene"), Reacted("benzene") * 5);
            Assert.Greater(Reacted("benzene"), Reacted("nitrobenzene") * 5);
        }

        [Test]
        public void Reactions_KeepEveryAtom()
        {
            var mixture = NitratingMixture(Registered("toluene"));
            mixture.AddMoles(Registered("bromine"), 3, out _);
            mixture.AddMoles(Registered("iron_III_bromide"), 0.1f, out _);
            var before = CountAtoms(mixture);

            Run(mixture, 100, 330);

            var after = CountAtoms(mixture);
            foreach (var (element, amount) in before) Assert.AreEqual(amount, after[element], amount * 0.002f, element);
        }

        [Test]
        public void Checks_CanStillBeReused()
        {
            Assert.IsFalse(ReactionProgram.Instance.NeedsNewChecks);
        }

        [Test]
        public void TickAll_AromaticMixtures_GivesTheSameResultAsOneByOne()
        {
            Mixture Create(int i) => NitratingMixture(Find(new[] { "benzene:CC", "benzene:OC", "benzene:F" }[i % 3]));
            var parallel = Enumerable.Range(0, 12).Select(i => new Ticker { Mixture = Create(i) }).ToList();
            var sequential = Enumerable.Range(0, 12).Select(Create).ToList();
            foreach (var ticker in parallel) ChemicalTickerHandler.AddTicker(ticker);
            try
            {
                for (var i = 0; i < 100; i++)
                {
                    ChemicalTickerHandler.TickAll();
                    foreach (var mixture in sequential) mixture.Tick(out _);
                }
            }
            finally
            {
                foreach (var ticker in parallel) ChemicalTickerHandler.RemoveTicker(ticker);
            }

            for (var i = 0; i < 12; i++)
            {
                CollectionAssert.AreEquivalent(Amounts(sequential[i]), Amounts(parallel[i].Mixture));
            }
        }

        [Test]
        public void AddMoles_NewMoleculeThatRanOutBefore_AddsItAgain()
        {
            var mixture = Mix((Molecules.Water, 1), (Find("benzene:CCC"), 1));
            mixture.AddMoles(Find("benzene:CCC"), -1, out _);
            mixture.Tick(out _);

            mixture.AddMoles(Find("benzene:CCC"), 0.5f, out _);

            Assert.AreEqual(0.5f, Amounts(mixture)[Find("benzene:CCC").GetFullID()]);
        }

        [TestCase("phenol", "phenolate")]
        [TestCase("benzoic_acid", "benzoate")]
        [TestCase("anilinium", "aniline")]
        [TestCase("nitric_acid", "nitrate")]
        [TestCase("hydrobromic_acid", "bromide")]
        public void Acids_AreRegisteredWithTheirBase(string acid, string conjugateBase)
        {
            Assert.AreEqual(Registered(acid).GetCharge() - 1, Registered(conjugateBase).GetCharge());
            Assert.IsTrue(ReactingReaction.Get(acid + ".dissociation").ContainsProduct(Registered(conjugateBase)));
        }

        [TestCase("benzene", 78.11f)]
        [TestCase("toluene", 92.14f)]
        [TestCase("phenol", 94.11f)]
        [TestCase("aniline", 93.13f)]
        [TestCase("benzoic_acid", 122.12f)]
        [TestCase("nitrobenzene", 123.11f)]
        [TestCase("bromobenzene", 157.01f)]
        [TestCase("benzenesulfonic_acid", 158.18f)]
        [TestCase("nitric_acid", 63.01f)]
        [TestCase("bromine", 159.81f)]
        [TestCase("hydrobromic_acid", 80.91f)]
        [TestCase("iron_III_bromide", 295.56f)]
        public void Molecules_HaveTheRightMass(string id, float mass)
        {
            Assert.AreEqual(mass, Registered(id).GetMass(), 0.1f);
            Assert.AreEqual(0, Registered(id).GetCharge());
        }

        private static Dictionary<string, float> Amounts(Mixture mixture)
        {
            return mixture.GetMixtureComposition().ToDictionary(entry => entry.Key.GetFullID(), entry => entry.Value);
        }

        private static Dictionary<string, float> CountAtoms(Mixture mixture)
        {
            return mixture.GetMixtureComposition()
                .SelectMany(entry => entry.Key.GetAtoms().Select(atom => (element: atom.GetElement().ToString(), entry.Value)))
                .GroupBy(entry => entry.element).ToDictionary(group => group.Key, group => group.Sum(entry => entry.Value));
        }

        private class Ticker : IParallelTicker
        {
            public Mixture Mixture;

            public void PrepareTick()
            {
            }

            public void SimulateTick()
            {
                Mixture.Tick(out _);
            }

            public void PresentTick()
            {
            }

            public void Tick()
            {
                Mixture.Tick(out _);
            }
        }
    }
}
