using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.chemlab.engine.equation;
using com.ethnicthv.chemlab.engine.mixture;
using com.ethnicthv.chemlab.engine.molecule;
using com.ethnicthv.chemlab.engine.solid;
using NUnit.Framework;

namespace com.ethnicthv.chemlab.engine.tests
{
    public class SulfurAndAirTests
    {
        private static readonly Molecule Iron2Hydroxide = SaltCatalog.Get(Molecules.Iron2Ion, Molecules.Hydroxide);

        /// <summary> With air above the water </summary>
        private static Bottle Open(Bottle bottle, float seconds, float step)
        {
            bottle.Stirring = 0;
            for (var i = 0; i < seconds / step; i++)
            {
                //Note: somebody fills up the water that dries
                var water = 0f;
                bottle.Mixture.LoseGas(step, (molecule, moles) => water += molecule == Molecules.Water ? moles : 0);
                bottle.Add(Molecules.Water, water * bottle.Volume);
                bottle.Wait(step, step);
            }

            return bottle;
        }

        [Test]
        public void Thiosulfate_BecomesCloudyInAnAcid()
        {
            var bottle = new Bottle((Molecules.SodiumThiosulfate, 0.1f), (Molecules.Proton, 0.4f), (Molecules.Chloride, 0.4f));
            bottle.Wait(30);
            Assert.That(bottle.Moles(Molecules.Sulfur), Is.InRange(0.001f, 0.008f));
            bottle.Wait(7200, 0.5f);
            Assert.Greater(bottle.Moles(Molecules.Sulfur), 0.08f);
            Assert.AreEqual(0, new Bottle((Molecules.SodiumThiosulfate, 0.1f)).Wait(600, 0.1f).Moles(Molecules.Sulfur), 0.0001f);
        }

        [TestCase("iodine", 0.02f, 0.02f)]
        [TestCase("sulfur_dioxide", 0.01f, 0.03f)]
        [TestCase("iron_III_ion", 0.04f, 0.02f)]
        public void HydrogenSulfide_BecomesSulfur(string taker, float moles, float sulfur)
        {
            var bottle = new Bottle((Molecule.GetMolecule(taker), moles), (Molecules.HydrogenSulfide, 0.05f), (Molecules.Proton, 0.1f),
                (Molecules.Chloride, taker == "iron_III_ion" ? 0.1f + 3 * moles : 0.1f)).Wait(300);
            Assert.AreEqual(sulfur, bottle.Moles(Molecules.Sulfur), sulfur * 0.1f);
        }

        [Test]
        public void HotSulfite_DissolvesSulfur()
        {
            var bottle = new Bottle((Molecules.Sulfur, 0.1f), (Molecules.SodiumIon, 1), (Molecules.Sulfite, 0.5f)) { Temperature = 368 }.Wait(7200, 1);
            Assert.Greater(bottle.Moles(Molecules.Thiosulfate), 0.05f);
        }

        // The water holds enough oxygen for about a millimole of iron, the rest waits for the air
        [Test]
        public void IronHydroxide_BecomesBrownInTheAir()
        {
            Bottle Create() => new Bottle((Molecules.Iron2Ion, 0.02f), (Molecules.Sulfate, 0.02f), (Molecules.SodiumIon, 0.05f), (Molecules.Hydroxide, 0.05f));
            Assert.AreEqual(0, Create().Wait(60).Moles(Molecules.IronTrihydroxide), 1E-6f, "closed");

            var open = Open(Create(), 60, 0.05f);
            Assert.AreEqual(0.00109f, open.Moles(Molecules.IronTrihydroxide), 0.0002f);
            Assert.AreEqual(0.02f, open.Moles(Molecules.IronTrihydroxide) + open.Moles(Iron2Hydroxide), 0.0005f);
            Assert.AreEqual(0, open.TotalCharge(), 0.001f);
            //Note: 0.168 cm for an hour through the surface, with a depth of 5 cm
            var before = open.Moles(Molecules.IronTrihydroxide);
            Open(open, 100 * 3600, 20);
            Assert.AreEqual(100 * 0.168 / 5 * 0.000273 * 4, open.Moles(Molecules.IronTrihydroxide) - before, 0.0006);
        }

        // In moles for a liter: half of the iron needs about 5 minutes at a pH of 7.8, calculated from the published constant
        [Test]
        public void DissolvedIron_LastsInAnAcid()
        {
            var acid = Open(new Bottle((Molecules.Iron2Ion, 0.0001f), (Molecules.Chloride, 0.0102f), (Molecules.Proton, 0.01f)), 36000, 10);
            Assert.AreEqual(0.0001f, acid.Moles(Molecules.Iron2Ion), 1E-6f);
        }

        [Test]
        public void Iron_RustsSlowlyInWater()
        {
            var bottle = Open(new Bottle((Molecules.Iron, 0.5f), (Molecules.SodiumIon, 0.5f), (Molecules.Chloride, 0.5f)), 10 * 24 * 3600, 60);
            Assert.That(bottle.Moles(Molecules.IronTrihydroxide), Is.InRange(0.0005f, 0.02f));
            Assert.AreEqual(0.5f, bottle.Moles(Molecules.IronTrihydroxide) + bottle.Moles(Molecules.Iron), 0.001f);
        }

        [Test]
        public void Rust_IsWrittenWithOxygen()
        {
            var bottle = new Bottle((Iron2Hydroxide, 0.02f));
            var journal = bottle.Mixture.Journal = new ReactionJournal();
            Open(bottle, 5, 0.05f);
            var names = EquationWriter.Write(journal, bottle.Mixture).Select(equation => equation.Plain).ToList();
            Assert.Contains("O2 + 4Fe(OH)2 + 2H2O → 4Fe(OH)3", names, string.Join(" | ", names));
        }

        private static SolidSample Heat(double temperature, double seconds, params (Molecule Molecule, float Moles)[] solids)
        {
            var sample = new SolidSample();
            foreach (var (molecule, moles) in solids) sample.Add(molecule, moles);
            for (var i = 0; i < seconds * 20; i++) sample.Step(0.05, 1500, temperature, 298.15, 25, 0.9);
            return sample;
        }

        // The heat of the reaction lets a part of the sulfur burn, so it takes more than one for each iron
        [Test]
        public void IronAndSulfur_MakeASulfide()
        {
            var sample = Heat(495, 60, (Molecules.Iron, 0.05f), (Molecules.Sulfur, 0.1f));
            Assert.Greater(sample.Solids[Molecules.IronSulfide], 0.045f);
            Assert.AreEqual(0.05f, sample.Solids[Molecules.IronSulfide] + sample.Solids.GetValueOrDefault(Molecules.Iron) +
                                   2 * sample.Solids.GetValueOrDefault(Molecules.IronTrioxide) +
                                   3 * sample.Solids.GetValueOrDefault(Molecules.Magnetite), 0.001f);
        }

        [Test]
        public void HotSulfur_BurnsAway()
        {
            Assert.IsTrue(Heat(700, 120, (Molecules.Sulfur, 0.05f)).IsEmpty);
            Assert.AreEqual(-296.8, HeatReactions.Find(Molecules.Sulfur).Enthalpy, 0.1);
        }
    }
}
