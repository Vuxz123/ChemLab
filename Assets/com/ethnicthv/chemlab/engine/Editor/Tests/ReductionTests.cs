using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.chemlab.engine.equation;
using com.ethnicthv.chemlab.engine.molecule;
using com.ethnicthv.chemlab.engine.solid;
using NUnit.Framework;

namespace com.ethnicthv.chemlab.engine.tests
{
    public class ReductionTests
    {
        private const double Room = 298.15;
        private const double Flow = 0.0007;

        private readonly Dictionary<Molecule, float> _gases = new();

        [SetUp]
        public void SetUp() => _gases.Clear();

        private SolidSample Heat(double temperature, double seconds, params (Molecule Molecule, float Moles)[] solids)
        {
            var sample = new SolidSample();
            foreach (var (molecule, moles) in solids) sample.Add(molecule, moles);
            return Run(sample, temperature, seconds);
        }

        private SolidSample Run(SolidSample sample, double temperature, double seconds, double power = 1500)
        {
            for (var i = 0; i < seconds * 20; i++)
            {
                sample.Step(0.05, power, temperature, Room, 25, 0.9);
                foreach (var (gas, moles) in sample.Released) _gases[gas] = _gases.GetValueOrDefault(gas) + moles;
            }

            return sample;
        }

        private float Gas(Molecule molecule) => _gases.GetValueOrDefault(molecule);

        private static float Moles(SolidSample sample, Molecule molecule) => sample.Solids.GetValueOrDefault(molecule);

        [Test]
        public void CopperOxide_WithCharcoal_BecomesCopper()
        {
            var sample = Heat(1200, 90, (Molecules.CopperOxide, 0.05f), (Molecules.Charcoal, 0.2f));
            Assert.AreEqual(0.05f, Moles(sample, Molecules.Copper), 0.001f);
            Assert.AreEqual(0, Gas(Molecules.CarbonMonoxide));
            Assert.AreEqual(0.2f, Gas(Molecules.CarbonDioxide) + Moles(sample, Molecules.Charcoal), 0.001f);
            Assert.AreEqual(0, Moles(Heat(700, 60, (Molecules.CopperOxide, 0.05f), (Molecules.Charcoal, 0.2f)), Molecules.Copper));
        }

        // Where the energy gets negative, calculated from the table: 564 degrees for iron and 989 for zinc
        [TestCase("copper_II_oxide", 870, "carbon_dioxide")]
        [TestCase("iron_III_oxide", 870, "carbon_dioxide")]
        [TestCase("zinc_oxide", 1262, "carbon_monoxide")]
        [TestCase("chromium_III_oxide", 1490, "carbon_monoxide")]
        public void Charcoal_NeedsMoreHeatForStrongerOxides(string oxide, double temperature, string gas)
        {
            var reaction = HeatReactions.Find(Molecules.Charcoal, Molecule.GetMolecule(oxide));
            Assert.AreEqual(temperature, reaction.LowestTemperature, 8);
            Assert.AreEqual(Molecule.GetMolecule(gas), reaction.Products.Last().Molecule);
        }

        [Test]
        public void Charcoal_LeavesTheStrongestOxides()
        {
            Assert.IsNull(HeatReactions.Find(Molecules.Charcoal, Molecules.MagnesiumOxide));
            Assert.IsNull(HeatReactions.Find(Molecules.Charcoal, SaltCatalog.Get(Molecules.AluminumIon, Molecules.Oxide)));
            Assert.IsNull(HeatReactions.Find(Molecules.Charcoal, Molecules.ManganeseDioxide));
            Assert.IsNull(HeatReactions.Find(Molecules.Charcoal, Molecules.SodiumChloride));
            Assert.IsNull(HeatReactions.Find(Molecules.Charcoal, Molecules.Sulfur));
        }

        [Test]
        public void Charcoal_BurnsAway()
        {
            Assert.IsTrue(Heat(900, 300, (Molecules.Charcoal, 0.05f)).IsEmpty);
            Assert.AreEqual(0.05f, Gas(Molecules.CarbonDioxide), 0.0005f);
            Assert.AreEqual(0.05f, Moles(Heat(600, 60, (Molecules.Charcoal, 0.05f)), Molecules.Charcoal), 1E-6f);
        }

        [TestCase("hydrogen", "water")]
        [TestCase("carbon_monoxide", "carbon_dioxide")]
        public void Gas_OverCopperOxide_MakesCopper(string gas, string product)
        {
            var sample = new SolidSample();
            sample.Add(Molecules.CopperOxide, 0.02f);
            sample.LeadGas(Molecule.GetMolecule(gas), Flow);
            Run(sample, 450, 60);
            Assert.AreEqual(0.02f, Moles(sample, Molecules.CopperOxide), 1E-6f, "too cold");
            Run(sample, 650, 60);
            Assert.AreEqual(0.02f, Moles(sample, Molecules.Copper), 0.0005f);
            Assert.AreEqual(0.02f, Gas(Molecule.GetMolecule(product)), 0.0005f);
            Assert.AreEqual(120 * Flow, Gas(Molecule.GetMolecule(gas)) + Gas(Molecule.GetMolecule(product)), 0.0005f);
            //Note: the metal only stays clean until the air comes back
            sample.LeadGas(null, 0);
            Run(sample, 650, 60);
            Assert.Less(Moles(sample, Molecules.Copper), 0.005f);
        }

        // It is close to an equilibrium, so a part of the gas always leaves unused
        [Test]
        public void HydrogenOverRust_IsOnlyUsedInPart()
        {
            var reaction = HeatReactions.FindWithGas(Molecules.IronTrioxide, Molecules.Hydrogen);
            Assert.That(reaction.GetUsedPart(700), Is.InRange(0.4, 0.6));
            Assert.Greater(reaction.GetUsedPart(1100), reaction.GetUsedPart(700));
            Assert.Less(HeatReactions.FindWithGas(Molecules.ZincOxide, Molecules.Hydrogen).GetUsedPart(800), 0.001);

            var sample = new SolidSample();
            sample.Add(Molecules.IronTrioxide, 0.005f);
            sample.LeadGas(Molecules.Hydrogen, Flow);
            Run(sample, 900, 60);
            Assert.AreEqual(0.01f, Moles(sample, Molecules.Iron), 0.0005f);
            Assert.Greater(Gas(Molecules.Hydrogen), 0.015f);
        }

        [Test]
        public void AmmoniumNitrate_GivesNitrousOxide()
        {
            Assert.AreEqual(0.05f, Moles(Heat(470, 120, (Molecules.AmmoniumNitrate, 0.05f)), Molecules.AmmoniumNitrate), 1E-6f);
            Assert.IsTrue(Heat(540, 300, (Molecules.AmmoniumNitrate, 0.05f)).IsEmpty);
            Assert.AreEqual(0.05f, Gas(Molecules.NitrousOxide), 0.0005f);
            Assert.AreEqual(0.1f, Gas(Molecules.Water), 0.001f);
        }

        // Published: it goes on by itself from about 225 degrees on
        [TestCase(455, false)]
        [TestCase(500, true)]
        public void AmmoniumDichromate_GoesOnByItself(double temperature, bool goesOn)
        {
            var sample = Heat(temperature, 15, (Molecules.AmmoniumDichromate, 0.1f));
            Run(sample, temperature, 60, 0);
            if (goesOn)
            {
                Assert.AreEqual(0.1f, Moles(sample, Molecules.ChromiumTrioxide), 0.001f);
                Assert.AreEqual(0.1f, Gas(Molecules.Nitrogen), 0.001f);
                Assert.AreEqual(0.4f, Gas(Molecules.Water), 0.004f);
            }
            else Assert.Greater(Moles(sample, Molecules.AmmoniumDichromate), 0.09f);
        }

        private static readonly object[] Equations =
        {
            new object[] { "C + 2CuO → 2Cu + CO2↑", 1200, null, new[] { (Molecules.Charcoal, 0.1f), (Molecules.CopperOxide, 0.05f) } },
            new object[] { "C + ZnO → Zn + CO↑", 1500, null, new[] { (Molecules.Charcoal, 0.3f), (Molecules.ZincOxide, 0.05f) } },
            new object[] { "H2 + CuO → Cu + H2O", 700, Molecules.Hydrogen, new[] { (Molecules.CopperOxide, 0.05f) } },
            new object[] { "3CO + Fe2O3 → 2Fe + 3CO2", 900, Molecules.CarbonMonoxide, new[] { (Molecules.IronTrioxide, 0.05f) } },
            new object[] { "NH4NO3 → N2O↑ + 2H2O", 530, null, new[] { (Molecules.AmmoniumNitrate, 0.05f) } },
            new object[] { "(NH4)2Cr2O7 → Cr2O3 + N2↑ + 4H2O", 520, null, new[] { (Molecules.AmmoniumDichromate, 0.05f) } }
        };

        [TestCaseSource(nameof(Equations))]
        public void Equation_IsTheOneOfTextbooks(string expected, double temperature, Molecule gas, (Molecule, float)[] solids)
        {
            var sample = new SolidSample { Journal = new ReactionJournal() };
            foreach (var (molecule, moles) in solids) sample.Add(molecule, moles);
            if (gas != null) sample.LeadGas(gas, Flow);
            var found = new HashSet<string>();
            for (var i = 0; i < 1200; i++)
            {
                sample.Journal.Advance();
                sample.Step(0.05, 1500, temperature, Room, 25, 0.9);
                foreach (var equation in EquationWriter.WriteDry(sample.Journal, sample.Temperature)) found.Add(equation.Plain);
            }

            Assert.Contains(expected, found.ToList(), string.Join(" | ", found));
        }
    }
}
