using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using com.ethnicthv.chemlab.engine.api.element;
using com.ethnicthv.chemlab.engine.formula;
using com.ethnicthv.chemlab.engine.mixture;
using com.ethnicthv.chemlab.engine.molecule;
using NUnit.Framework;

namespace com.ethnicthv.chemlab.engine.tests
{
    public class RedoxTests
    {
        /// <summary>
        /// An open bottle that stays at 25 degrees.
        /// </summary>
        private class Bottle
        {
            public Mixture Mixture = Mixture.CreateMixture();
            public float Volume = 1;
            public float Hydrogen;
            public bool KeepsHeat;

            public Bottle(params (Molecule Molecule, float Moles)[] content)
            {
                Mixture.AddMoles(Molecules.Water, 55, out _);
                foreach (var (molecule, moles) in content) Mixture.AddMoles(molecule, moles, out _);
            }

            public Bottle Wait(float seconds)
            {
                for (var i = 0; i < seconds * 20; i++)
                {
                    if (!KeepsHeat) Mixture.SetTemperature(298.15f);
                    Mixture.Tick(out var shouldUpdate);
                    if (!shouldUpdate) continue;

                    var gas = Mixture.ReleaseGas(ref Volume, out var gasVolume);
                    if (gas != null) Hydrogen += gas.GetMoles(Molecules.Hydrogen) * gasVolume;
                }

                return this;
            }

            public float Moles(Molecule molecule) => Mixture.GetMoles(molecule) * Volume;
        }

        private static Molecule Read(string code)
        {
            return Molecule.Builder.Create(true).Structure(Formula.Deserialize(code)).Build();
        }

        private static readonly (Molecule, float)[] Acid = { (Molecules.Proton, 2), (Molecules.Chloride, 2) };

        private static Bottle InAcid(Molecule metal, float moles = 0.5f)
        {
            return new Bottle(Acid.Append((metal, moles)).ToArray());
        }

        private static IEnumerable<TestCaseData> MetalsThatDissolve()
        {
            yield return new TestCaseData(Molecules.Magnesium, Molecules.MagnesiumIon).SetName("Magnesium in acid");
            yield return new TestCaseData(Molecules.Zinc, Molecules.ZincIon).SetName("Zinc in acid");
            yield return new TestCaseData(Molecules.Iron, Molecules.Iron2Ion).SetName("Iron in acid");
        }

        [TestCaseSource(nameof(MetalsThatDissolve))]
        public void MetalBeforeHydrogen_DissolvesInAcid(Molecule metal, Molecule ion)
        {
            var bottle = InAcid(metal).Wait(300);

            Assert.IsFalse(bottle.Mixture.ContainMolecule(metal));
            Assert.AreEqual(0.5f, bottle.Moles(ion), 0.005f);
            Assert.AreEqual(0.5f, bottle.Hydrogen, 0.005f);
            Assert.AreEqual(1, bottle.Moles(Molecules.Proton), 0.01f);
        }

        [Test]
        public void HydrogenHalides_StayInTheWater()
        {
            foreach (var ion in new[] { Molecules.Chloride, Molecules.Bromide })
            {
                var bottle = new Bottle((Molecules.Proton, 2), (ion, 2)).Wait(300);
                Assert.AreEqual(2, bottle.Moles(Molecules.Proton), 0.02f, ion.GetFullID());
                Assert.AreEqual(2, bottle.Moles(ion), 0.02f, ion.GetFullID());
            }
        }

        [Test]
        public void AcidAndBase_NeutralizeAtOnce()
        {
            var bottle = new Bottle((Molecules.Proton, 1), (Molecules.Chloride, 1), (Molecules.SodiumIon, 0.8f),
                (Molecules.Hydroxide, 0.8f)).Wait(2);
            Assert.AreEqual(0.2f, bottle.Moles(Molecules.Proton), 0.001f);
            Assert.AreEqual(0, bottle.Moles(Molecules.Hydroxide), 0.001f);
        }

        [Test]
        public void MetalAfterHydrogen_StaysInAcid()
        {
            foreach (var metal in new[] { Molecules.Copper, Molecules.Silver })
            {
                var bottle = InAcid(metal).Wait(60);

                Assert.AreEqual(0.5f, bottle.Moles(metal), 0.00001f);
                Assert.AreEqual(0, bottle.Hydrogen);
                Assert.IsFalse(bottle.Mixture.ContainMolecule(Molecules.Copper2Ion));
                Assert.IsFalse(bottle.Mixture.ContainMolecule(Molecules.SilverIon));
            }
        }

        [Test]
        public void MoreActiveMetal_DissolvesFaster()
        {
            float After(Molecule metal) => InAcid(metal).Wait(2).Hydrogen;

            Assert.Greater(After(Molecules.Magnesium), 1.5f * After(Molecules.Zinc));
            Assert.Greater(After(Molecules.Zinc), 1.5f * After(Molecules.Iron));
            Assert.Greater(After(Molecules.Iron), 0.001f);
        }

        [Test]
        public void MoreAcid_DissolvesFaster()
        {
            var strong = InAcid(Molecules.Zinc).Wait(1).Hydrogen;
            var weak = new Bottle((Molecules.Zinc, 0.5f), (Molecules.Proton, 0.2f), (Molecules.Chloride, 0.2f)).Wait(1).Hydrogen;
            Assert.Greater(strong, 5 * weak);
        }

        [Test]
        public void Iron_InCopperSulfate_BecomesCopper()
        {
            var bottle = new Bottle((Molecules.Iron, 0.5f), (Molecules.CopperSulfate, 0.3f));
            var blue = new Bottle((Molecules.CopperSulfate, 0.3f)).Wait(10).Mixture.GetLiquidColor();
            var faded = bottle.Wait(300).Mixture.GetLiquidColor();

            Assert.AreEqual(0.2f, bottle.Moles(Molecules.Iron), 0.005f);
            Assert.AreEqual(0.3f, bottle.Moles(Molecules.Copper), 0.005f);
            Assert.AreEqual(0.3f, bottle.Moles(Molecules.Iron2Ion), 0.005f);
            Assert.Less(bottle.Moles(Molecules.Copper2Ion), 0.001f);
            Assert.AreEqual(0.3f, bottle.Moles(Molecules.Sulfate), 0.005f);
            Assert.Less(faded.b - faded.r, (blue.b - blue.r) / 2);
        }

        [Test]
        public void Copper_InSilverNitrate_BecomesSilver()
        {
            var bottle = new Bottle((Molecules.Copper, 0.5f), (Molecules.SilverNitrate, 0.4f)).Wait(300);

            Assert.AreEqual(0.4f, bottle.Moles(Molecules.Silver), 0.005f);
            Assert.AreEqual(0.2f, bottle.Moles(Molecules.Copper2Ion), 0.005f);
            Assert.AreEqual(0.3f, bottle.Moles(Molecules.Copper), 0.005f);
        }

        [Test]
        public void LessActiveMetal_StaysInTheSaltOfAnother()
        {
            var bottle = new Bottle((Molecules.Copper, 0.5f), (Molecules.ZincSulfate, 0.3f)).Wait(60);
            Assert.AreEqual(0.5f, bottle.Moles(Molecules.Copper), 0.00001f);
            Assert.IsFalse(bottle.Mixture.ContainMolecule(Molecules.Zinc));
        }

        [Test]
        public void Copper_InIronTrichloride_Dissolves()
        {
            var bottle = new Bottle((Molecules.Copper, 0.1f), (Molecules.IronTrichloride, 0.5f)).Wait(300);

            Assert.IsFalse(bottle.Mixture.ContainMolecule(Molecules.Copper));
            Assert.AreEqual(0.1f, bottle.Moles(Molecules.Copper2Ion), 0.002f);
            Assert.AreEqual(0.2f, bottle.Moles(Molecules.Iron2Ion), 0.002f);
            Assert.AreEqual(0.3f, bottle.Moles(Molecules.Iron3Ion), 0.003f);
        }

        [Test]
        public void Iron_InIronTrichloride_GivesOnlyIron2()
        {
            var bottle = new Bottle((Molecules.Iron, 0.5f), (Molecules.IronTrichloride, 0.4f)).Wait(300);

            Assert.AreEqual(0.6f, bottle.Moles(Molecules.Iron2Ion), 0.005f);
            Assert.AreEqual(0.3f, bottle.Moles(Molecules.Iron), 0.005f);
            Assert.Less(bottle.Moles(Molecules.Iron3Ion), 0.001f);
        }

        //Note: their potentials are nearly the same, so both sides are left whatever was there first
        [TestCase(true)]
        [TestCase(false)]
        public void SilverAndIron3_StopAtTheEquilibrium(bool startsWithSilver)
        {
            var bottle = startsWithSilver
                ? new Bottle((Molecules.Silver, 0.2f), (Molecules.Iron3Ion, 0.1f), (Molecules.Nitrate, 0.3f))
                : new Bottle((Molecules.Silver, 0.1f), (Molecules.SilverIon, 0.1f), (Molecules.Iron2Ion, 0.1f), (Molecules.Nitrate, 0.3f));
            var mixture = bottle.Wait(600).Mixture;

            Assert.Greater(mixture.GetMoles(Molecules.SilverIon), 0.03f);
            Assert.Greater(mixture.GetMoles(Molecules.Iron3Ion), 0.01f);
            var water = mixture.GetMoles(Molecules.Water) / Molecules.Water.GetPureConcentration();
            var ratio = mixture.GetMoles(Molecules.Iron3Ion) * water /
                        (mixture.GetMoles(Molecules.SilverIon) * mixture.GetMoles(Molecules.Iron2Ion));
            Assert.AreEqual(3.2f, ratio, 0.4f);
        }

        [Test]
        public void Bromine_DissolvesZinc()
        {
            var bottle = new Bottle((Molecules.Zinc, 0.3f), (Molecules.Bromine, 0.1f)).Wait(200);
            Assert.AreEqual(0.1f, bottle.Moles(Molecules.ZincIon), 0.002f);
            Assert.AreEqual(0.2f, bottle.Moles(Molecules.Bromide), 0.002f);
        }

        [Test]
        public void Reaction_HeatsTheWater()
        {
            var bottle = new Bottle((Molecules.Zinc, 0.2f), (Molecules.CopperSulfate, 0.2f)) { KeepsHeat = true };
            var before = bottle.Mixture.GetTemperature();
            bottle.Wait(200);

            //Note: 0.2 moles with 218 kJ for each, and about 4.2 kJ for each degree
            Assert.AreEqual(218 * 0.2f / 4.2f, bottle.Mixture.GetTemperature() - before, 1f);
        }

        [Test]
        public void UnknownMetals_FollowTheSameSeries()
        {
            var nickel = InAcid(Read("linear:Ni"), 0.2f).Wait(400);
            Assert.AreEqual(0.2f, nickel.Hydrogen, 0.005f);

            var aluminum = InAcid(Read("linear:Al"), 0.2f).Wait(200);
            Assert.AreEqual(0.3f, aluminum.Hydrogen, 0.005f);
        }

        [Test]
        public void Calcium_ReactsWithWater()
        {
            var bottle = new Bottle((Read("linear:Ca"), 0.1f), (Molecules.CopperSulfate, 0.1f)).Wait(200);

            Assert.AreEqual(0.1f, bottle.Hydrogen, 0.002f);
            Assert.IsFalse(bottle.Mixture.ContainMolecule(Molecules.Copper));
            Assert.AreEqual(0.1f, bottle.Moles(Molecules.CopperHydroxide), 0.005f);
        }

        [Test]
        public void WithoutWater_NothingHappens()
        {
            var mixture = Mixture.CreateMixture();
            mixture.AddMoles(Molecules.Benzene, 10, out _);
            mixture.AddMoles(Molecules.Bromine, 1, out _);
            mixture.AddMoles(Molecules.Silver, 1, out _);
            for (var i = 0; i < 200; i++) mixture.Tick(out _);
            Assert.AreEqual(1, mixture.GetMoles(Molecules.Silver));
        }

        [Test]
        public void ManyMetals_KeepTheirAtomsAndCharges()
        {
            var bottle = new Bottle((Molecules.Zinc, 0.2f), (Molecules.Iron, 0.3f), (Molecules.Copper, 0.2f), (Molecules.SilverNitrate, 0.3f),
                (Molecules.IronTrichloride, 0.2f), (Molecules.Proton, 0.4f), (Molecules.Chloride, 0.4f));
            var before = CountMetals(bottle);
            bottle.Wait(600);

            foreach (var (element, moles) in CountMetals(bottle)) Assert.AreEqual(before[element], moles, 0.003, element.ToString());
            Assert.AreEqual(0, bottle.Mixture.GetMolecules().Sum(molecule => molecule.GetCharge() * bottle.Moles(molecule)), 0.005f);

            //Note: nitric acid breaks up and comes back in every tick, so it is never marked as being at equilibrium
            var rest = bottle.Mixture.GetMolecules().ToDictionary(molecule => molecule, bottle.Moles);
            bottle.Wait(60);
            foreach (var (molecule, moles) in rest) Assert.AreEqual(moles, bottle.Moles(molecule), 0.0001f, molecule.GetFullID());
        }

        [Test]
        public void FinishedReaction_IsAtEquilibrium()
        {
            var bottle = new Bottle((Molecules.Iron, 0.5f), (Molecules.IronTrichloride, 0.4f)).Wait(300);
            Assert.IsTrue(bottle.Mixture.IsAtEquilibrium());
        }

        private static Dictionary<Element, double> CountMetals(Bottle bottle)
        {
            return new[] { Element.Zinc, Element.Iron, Element.Copper, Element.Silver }.ToDictionary(element => element,
                element => bottle.Mixture.GetMolecules().Sum(molecule =>
                    molecule.GetMolecularFormula().GetValueOrDefault(element) * (double)bottle.Moles(molecule)));
        }

        [Test]
        public void ParallelBottles_GiveTheSameResult()
        {
            string Run() => string.Join(",", new Bottle((Molecules.Zinc, 0.2f), (Read("linear:Ni"), 0.3f), (Molecules.CopperSulfate, 0.3f),
                (Molecules.Proton, 0.4f), (Molecules.Chloride, 0.4f)).Wait(5) is var bottle
                ? bottle.Mixture.GetMolecules().Select(molecule => molecule.GetFullID() + "=" + bottle.Moles(molecule).ToString("R"))
                : null);

            var expected = Run();
            var results = new string[16];
            Parallel.For(0, results.Length, i => results[i] = Run());
            foreach (var result in results) Assert.AreEqual(expected, result);
        }
    }
}
