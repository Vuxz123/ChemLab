using System;
using com.ethnicthv.chemlab.engine.molecule;
using NUnit.Framework;

namespace com.ethnicthv.chemlab.engine.tests
{
    public class SolutionReactionTests
    {
        private static Molecule Read(string code) => Bottle.Read("linear:" + code);

        /// <summary> The brown gas goes through in many small bubbles </summary>
        private static Bottle Lead(Bottle bottle, float moles)
        {
            for (var i = 0; i < 200; i++)
            {
                bottle.Add(Molecules.NitrogenDioxide, moles / 200);
                bottle.Wait(0.05f);
            }

            return bottle.Wait(1);
        }

        [Test]
        public void NitrogenDioxide_MakesTwoAcidsWithWater()
        {
            var bottle = Lead(new Bottle(), 0.02f);
            var lost = bottle.Gas(Molecules.NitrogenDioxide);
            Assert.Less(lost, 0.012f);
            Assert.AreEqual((0.02f - lost) / 2, bottle.Moles(Molecules.Nitrate), 0.0003f);
            Assert.AreEqual((0.02f - lost) / 2, bottle.Moles(Molecules.NitrousAcid) + bottle.Moles(Molecules.Nitrite), 0.0003f);
            Assert.AreEqual(0, bottle.TotalCharge(), 0.0001f);
        }

        [Test]
        public void NitrogenDioxide_MakesNitrateAndNitriteWithABase()
        {
            var bottle = Lead(new Bottle((Molecules.SodiumIon, 0.5f), (Molecules.Hydroxide, 0.5f)), 0.1f);
            var taken = 0.1f - bottle.Gas(Molecules.NitrogenDioxide);
            Assert.Greater(taken, 0.045f);
            Assert.AreEqual(taken / 2, bottle.Moles(Molecules.Nitrate), 0.001f);
            Assert.AreEqual(taken / 2, bottle.Moles(Molecules.Nitrite), 0.001f);
            Assert.AreEqual(0.5f - taken, bottle.Moles(Molecules.Hydroxide), 0.002f);
        }

        [Test]
        public void ConcentratedNitricAcid_DoesNotTakeTheBrownGas()
        {
            var bottle = new Bottle(20, new[] { (Molecules.NitricAcid, 15f) }).Wait(1);
            Assert.Greater(Lead(bottle, 0.1f).Gas(Molecules.NitrogenDioxide), 0.095f);
        }

        [Test]
        public void NitrousAcid_BecomesNitricAcidAndNitricOxide()
        {
            var bottle = new Bottle((Molecules.SodiumIon, 0.3f), (Molecules.Nitrite, 0.3f), (Molecules.Proton, 0.5f), (Molecules.Chloride, 0.5f));
            bottle.Wait(7200, 0.5f);
            var made = bottle.Moles(Molecules.Nitrate) + bottle.Moles(Molecules.NitricAcid);
            Assert.Greater(made, 0.05f);
            Assert.AreEqual(2 * made, bottle.Gas(Molecules.NitricOxide), 0.002f);
            Assert.AreEqual(0.3f - 3 * made, bottle.Moles(Molecules.NitrousAcid) + bottle.Moles(Molecules.Nitrite), 0.002f);
        }

        // Calculated again from the published equation
        [TestCase(298.15f, 365 * 24)]
        [TestCase(328.15f, 24 * 7)]
        public void Bleach_BreaksDownAsPublished(float temperature, int hours)
        {
            var bottle = new Bottle((Molecules.SodiumIon, 1.5f), (Molecules.Hypochlorite, 0.7f), (Molecules.Chloride, 0.7f), (Molecules.Hydroxide, 0.1f))
                { Temperature = temperature };
            bottle.Wait(hours * 3600f, hours * 3600f / 2000);
            var rate = Math.Pow(10, 0.149 * 1.5) * 2.083E10 * temperature * Math.Exp(-101800 / (8.314 * temperature)) * Math.Exp(-56.5 / 8.314);
            var expected = 0.7 / (1 + 0.7 * rate * hours * 3600);
            Assert.AreEqual(expected, bottle.Moles(Molecules.Hypochlorite), 0.1 * (0.7 - expected));
            Assert.AreEqual(8.7, bottle.Moles(Molecules.Chlorate) / bottle.All(Molecules.Oxygen), 0.5);
            Assert.AreEqual(0, bottle.TotalCharge(), 0.002f);
        }

        [Test]
        public void HotBleach_BecomesChlorate()
        {
            var bottle = new Bottle((Molecules.SodiumIon, 2.1f), (Molecules.Hypochlorite, 1), (Molecules.Chloride, 1), (Molecules.Hydroxide, 0.1f))
                { Temperature = 368 }.Wait(24 * 3600, 20);
            Assert.Greater(bottle.Moles(Molecules.Chlorate), 0.15f);
        }

        // Published: 6.5E-4 for ethanol
        [Test]
        public void Permanganate_WithoutAnAcid_SlowlyMakesManganeseDioxideOfAnAlcohol()
        {
            var bottle = new Bottle((Molecules.PotassiumPermanganate, 0.01f), (Molecules.Ethanol, 0.5f)).Wait(600, 0.5f);
            Assert.AreEqual(0.01 * Math.Exp(-6.5E-4 * 2 / 3 * 0.5 * 600), bottle.Moles(Molecules.Permanganate), 0.0005);
            bottle.Wait(20000, 1);
            Assert.Greater(bottle.Moles(Molecules.ManganeseDioxide), 0.009f);
            Assert.AreEqual(0, bottle.TotalCharge(), 0.0005f);
        }

        [Test]
        public void Permanganate_WithoutAnAcid_TakesAnAldehydeFaster()
        {
            var bottle = new Bottle((Molecules.PotassiumPermanganate, 0.01f), (Read("CCCCCC=O"), 0.05f)).Wait(1800, 0.5f);
            Assert.Greater(bottle.Moles(Molecules.ManganeseDioxide), 0.009f);
            Assert.AreEqual(0, bottle.TotalCharge(), 0.0005f);
            var stays = new Bottle((Molecules.PotassiumPermanganate, 0.01f), (Molecules.TertButanol, 0.5f)).Wait(1800, 0.5f);
            Assert.AreEqual(0.01f, stays.Moles(Molecules.Permanganate), 0.0001f);
        }

        // In alcohol, as there is little water that would take the halogen. Published for isopropyl bromide: 80.3 percent of propene
        [TestCase("CCCBr", "CC=C", 0.01f, 0.1f)]
        [TestCase("CC(Br)C", "CC=C", 0.6f, 0.95f)]
        [TestCase("CC(Br)(C)CC", "CC(=CC)C", 0.8f, 1.001f)]
        public void Halide_WithABase_MakesAnAlkene(string halide, string alkene, float least, float most)
        {
            var bottle = new Bottle(0.2f, new[] { (Molecules.Ethanol, 15f), (Molecules.SodiumIon, 2f), (Molecules.Hydroxide, 2f), (Read(halide), 0.1f) })
                { Temperature = 300 }.Wait(3600 * 24, 20);
            var part = bottle.All(Read(alkene)) / (0.1f - bottle.All(Read(halide)));
            TestContext.WriteLine(halide + " " + part + " left " + bottle.All(Read(halide)));
            Assert.That(part, Is.InRange(least, most));
        }

        [Test]
        public void HotBase_MakesMoreAlkene()
        {
            var (halide, alcohol) = (Read("CCC(Br)CCC"), Read("CCC(O)CCC"));
            float GetPart(float temperature)
            {
                var bottle = new Bottle(0.2f, new[] { (Molecules.Ethanol, 15f), (Molecules.SodiumIon, 2f), (Molecules.Hydroxide, 2f), (halide, 0.1f) })
                    { Temperature = temperature }.Wait(3600 * 2, 5);
                return 1 - bottle.All(alcohol) / (0.1f - bottle.All(halide));
            }

            Assert.Greater(GetPart(345), GetPart(300) + 0.01f);
        }
    }
}
