using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.chemlab.engine.api.element;
using com.ethnicthv.chemlab.engine.mixture;
using com.ethnicthv.chemlab.engine.molecule;
using com.ethnicthv.chemlab.engine.solid;
using NUnit.Framework;

namespace com.ethnicthv.chemlab.engine.tests
{
    public class HeatTests
    {
        private const double Room = 298.15;
        private const double Flame = 1300;

        private readonly Dictionary<Molecule, float> _gases = new();

        private SolidSample Heat(Molecule solid, float grams, double seconds, double temperature = Flame, double power = 1500)
        {
            var sample = new SolidSample();
            sample.Add(solid, grams / solid.GetMass());
            Run(sample, seconds, temperature, power);
            return sample;
        }

        private void Run(SolidSample sample, double seconds, double temperature = Flame, double power = 1500)
        {
            for (var i = 0; i < seconds * 20; i++)
            {
                sample.Step(0.05, power, temperature, Room, 25, 0.9);
                foreach (var (gas, moles) in sample.Released) _gases[gas] = _gases.GetValueOrDefault(gas) + moles;
            }
        }

        [SetUp]
        public void SetUp() => _gases.Clear();

        private static IEnumerable<Molecule> AllSolids => Molecule.GetAllMolecules().Where(molecule => molecule.IsSolid());

        [Test]
        public void EveryReaction_KeepsItsAtoms()
        {
            foreach (var solid in AllSolids)
            {
                if (HeatReactions.Find(solid) is not { } reaction) continue;
                var atoms = new Dictionary<Element, double>();
                Count(solid, -1);
                foreach (var (molecule, count) in reaction.Products) Count(molecule, count);
                //Note: only the oxygen of the air is not listed
                if (reaction.NeedsAir) atoms.Remove(Element.Oxygen);
                foreach (var (element, count) in atoms) Assert.AreEqual(0, count, 1E-9, $"{element} of {solid.GetFullID()}");

                void Count(Molecule molecule, double times)
                {
                    foreach (var atom in molecule.GetAtoms())
                        atoms[atom.GetElement()] = atoms.GetValueOrDefault(atom.GetElement()) + times;
                }
            }
        }

        // The temperature where the gas has the pressure of the air, from the literature in degrees
        [TestCase("calcium_carbonate", 840, 60)]
        [TestCase("calcium_hydroxide", 512, 60)]
        [TestCase("silver_nitrate", 440, 80)]
        [TestCase("sodium_hydrogencarbonate", 120, 60)]
        public void Salts_BreakUpWhereTheyShould(string id, double celsius, double tolerance)
        {
            var reaction = HeatReactions.Find(Molecule.GetMolecule(id));
            var temperature = Room;
            while (reaction.GetPressure(temperature) < 1) temperature++;
            Assert.AreEqual(celsius, temperature - 273.15, tolerance);
        }

        [Test]
        public void Limestone_BecomesQuicklime()
        {
            var sample = Heat(Molecules.CalciumCarbonate, 5, 90);
            Assert.AreEqual(5 * 56.08f / 100.09f, sample.Grams, 0.01f);
            Assert.AreEqual(Molecules.CalciumOxide, sample.FindMain());
            Assert.AreEqual(5 / 100.09f, _gases[Molecules.CarbonDioxide], 1E-4f);
        }

        [Test]
        public void Limestone_StaysOnAHotPlateAt500Degrees()
        {
            Assert.AreEqual(5, Heat(Molecules.CalciumCarbonate, 5, 60, 773).Grams, 0.01f);
        }

        [Test]
        public void BlueVitriol_LosesItsWater()
        {
            var sample = Heat(Molecules.CopperSulfatePentahydrate, 5, 60, 473);
            Assert.AreEqual(5 * 159.61f / 249.69f, sample.Grams, 0.01f);
            Assert.AreEqual(Molecules.CopperSulfate, sample.FindMain());
        }

        [Test]
        public void SilverNitrate_LeavesSilver()
        {
            var sample = Heat(Molecules.SilverNitrate, 5, 90);
            CollectionAssert.AreEquivalent(new[] { Molecules.Silver }, sample.Solids.Keys);
            Assert.Greater(_gases[Molecules.NitrogenDioxide], 0.02f);
        }

        [Test]
        public void Saltpeter_LosesOnlyOxygen()
        {
            var sample = Heat(Molecules.PotassiumNitrate, 2, 120);
            CollectionAssert.AreEquivalent(new[] { Molecules.Oxygen }, _gases.Keys);
            Assert.AreEqual(2 * 85.1f / 101.1f, sample.Grams, 0.02f);
        }

        [TestCase("sodium_chloride")]
        [TestCase("sodium_carbonate")]
        [TestCase("magnesium_oxide")]
        [TestCase("copper_II_oxide")]
        [TestCase("silver")]
        public void Others_OnlyGetHot(string id)
        {
            var solid = Molecule.GetMolecule(id);
            var sample = Heat(solid, 5, 60);
            CollectionAssert.AreEquivalent(new[] { solid }, sample.Solids.Keys);
            Assert.Greater(sample.Temperature, 1200);
        }

        [Test]
        public void NothingHappens_InTheCold()
        {
            foreach (var solid in AllSolids)
            {
                var sample = Heat(solid, 5, 2, Room, 0);
                Assert.AreEqual(5, sample.Grams, 1E-4f, solid.GetFullID());
            }
        }

        [Test]
        public void Magnesium_BurnsOnAfterItIsLit()
        {
            var sample = Heat(Molecules.Magnesium, 1, 0);
            var seconds = 0.0;
            while (sample.Flame == null && seconds < 60) { Run(sample, 0.05); seconds += 0.05; }
            Assert.Less(seconds, 40);
            Run(sample, 10, Room, 0);
            Assert.AreEqual(40.3f / 24.3f, sample.Grams, 0.01f, "it takes oxygen from the air");
            Assert.IsNull(sample.Flame);
        }

        [Test]
        public void Copper_BecomesBlackWithoutAFlame()
        {
            var sample = Heat(Molecules.Copper, 1, 15);
            Assert.IsNull(sample.Flame);
            Assert.Greater(sample.Solids.GetValueOrDefault(Molecules.CopperOxide), 0);
        }

        [Test]
        public void DampSolid_DriesBeforeItGetsHotter()
        {
            var sample = new SolidSample();
            sample.Add(Molecules.SodiumChloride, 0.05f, 2);
            Run(sample, 4);
            Assert.AreEqual(373, sample.Temperature, 5);
            Assert.Less(sample.Water, 2);
            Run(sample, 60);
            Assert.AreEqual(0, sample.Water);
            Assert.AreEqual(0.05f, sample.Solids[Molecules.SodiumChloride], 1E-6f);
        }

        [Test]
        public void ColdSolid_CoolsAHotVessel()
        {
            var sample = new SolidSample();
            Run(sample, 60);
            var hot = sample.Temperature;
            sample.Add(Molecules.SodiumChloride, 0.25f);
            Assert.AreEqual((hot + Room) / 2, sample.Temperature, 5, "both have the same heat capacity");
        }

        [Test]
        public void Taking_LeavesTheRest()
        {
            var sample = new SolidSample();
            sample.Add(Molecules.Zinc, 0.1f, 1);
            var (moles, water) = sample.Take(Molecules.Zinc, 0.025f);
            Assert.AreEqual(0.025f, moles, 1E-6f);
            Assert.AreEqual(0.25f, water, 1E-5f);
            Assert.AreEqual(0.075f, sample.Take(Molecules.Zinc, 1).Moles, 1E-6f);
            Assert.IsTrue(sample.IsEmpty);
            Assert.AreEqual(0, sample.Water, 1E-6f);
        }

        private static Mixture Mix(Molecule solid, float moles, params (Molecule, float)[] dissolved)
        {
            var mixture = Mixture.Pure(Molecules.Water);
            foreach (var (molecule, amount) in dissolved) mixture.AddMoles(molecule, amount, out _);
            mixture.AddMoles(solid, moles, out _);
            return mixture;
        }

        private static void Tick(Mixture mixture, int seconds)
        {
            mixture.Stirring = 1;
            for (var i = 0; i < 20 * seconds; i++) mixture.Tick(out _);
        }

        [Test]
        public void Quicklime_IsSlakedByWaterAndGetsHot()
        {
            var mixture = Mix(Molecules.CalciumOxide, 1);
            Tick(mixture, 30);
            Assert.AreEqual(0, mixture.GetMoles(Molecules.CalciumOxide), 0.001f);
            Assert.AreEqual(1, mixture.GetMoles(Molecules.CalciumHydroxide), 0.05f);
            Assert.Greater(mixture.GetTemperature(), 308);
        }

        [Test]
        public void CopperOxide_DissolvesInAcidButNotInWater()
        {
            var water = Mix(Molecules.CopperOxide, 0.1f);
            Tick(water, 30);
            Assert.AreEqual(0.1f, water.GetMoles(Molecules.CopperOxide), 0.001f);

            var acid = Mix(Molecules.CopperOxide, 0.1f, (Molecules.Proton, 1), (Molecules.Chloride, 1));
            Tick(acid, 60);
            Assert.AreEqual(0.1f, acid.GetMoles(Molecules.Copper2Ion), 0.002f);
            Assert.AreEqual(0.8f, acid.GetMoles(Molecules.Proton), 0.01f);
        }

        [Test]
        public void SodiumPeroxide_GivesOxygenAndABase()
        {
            var mixture = Mix(Molecules.SodiumPeroxide, 0.1f);
            Tick(mixture, 60);
            Assert.AreEqual(0.2f, mixture.GetMoles(Molecules.Hydroxide), 0.02f);
            Assert.Greater(mixture.GetMoles(Molecules.Oxygen), 0.04f);
        }

        [Test]
        public void Flames_ShowTheMetalOfTheSalt()
        {
            var copper = FlameColors.Find(new Dictionary<Molecule, float> { { Molecules.CopperSulfate, 1 } }).Value;
            Assert.Greater(copper.g, copper.r + 0.5f);
            var lithium = FlameColors.Find(new Dictionary<Molecule, float> { { Molecules.LithiumChloride, 1 } }).Value;
            Assert.Greater(lithium.r, lithium.g + 0.5f);
            Assert.IsNull(FlameColors.Find(new Dictionary<Molecule, float> { { Molecules.MagnesiumOxide, 1 } }));
        }

        [Test]
        public void Sodium_HidesTheOtherFlames()
        {
            var both = FlameColors.Find(new Dictionary<Molecule, float>
                { { Molecules.PotassiumIon, 1 }, { Molecules.SodiumIon, 1 } }).Value;
            Assert.Greater(both.g, both.b + 0.4f);
        }
    }
}
