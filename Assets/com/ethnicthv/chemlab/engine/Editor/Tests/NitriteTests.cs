using System;
using com.ethnicthv.chemlab.engine.molecule;
using NUnit.Framework;
using static com.ethnicthv.chemlab.engine.molecule.Molecules;

namespace com.ethnicthv.chemlab.engine.tests
{
    public class NitriteTests
    {
        private static float AllNitrite(Bottle bottle) => bottle.Moles(Nitrite) + bottle.Moles(NitrousAcid);

        // Calculated from the published heat and entropy of activation, with the nitrous acid that is there at the start
        [Test]
        public void AmmoniumNitrite_IsStableWhenCold_AndBubblesWhenWarm()
        {
            Bottle Mix(float temperature) => new Bottle((SodiumNitrite, 1f), (AmmoniumChloride, 1f)) { Temperature = temperature };
            var cold = Mix(298.15f).Wait(600);
            Assert.Less(cold.Gas(Nitrogen), 0.002f);

            var warm = Mix(353.15f).Wait(600);
            var nitrogen = warm.Gas(Nitrogen);
            TestContext.WriteLine(cold.Gas(Nitrogen) + " and " + nitrogen);
            Assert.Greater(nitrogen, 0.02f);
            Assert.AreEqual(1 - nitrogen, AllNitrite(warm), 0.01f);
            Assert.AreEqual(1 - nitrogen, warm.Moles(Ammonium) + warm.Moles(Ammonia) + warm.Gas(Ammonia), 0.01f);
            Assert.AreEqual(0, warm.TotalCharge(), 0.002f);
        }

        // The half-life was found to be more than 9 hours at a pH of 3.9 with a tenth of the weight of ammonium nitrate
        [Test]
        public void AmmoniumNitrite_LastsForHoursInAThinAcid()
        {
            var bottle = new Bottle((AmmoniumNitrate, 1.3f), (SodiumNitrite, 0.01f), (Proton, 0.0018f), (Chloride, 0.0018f)).WaitHours(9);
            Assert.Greater(AllNitrite(bottle), 0.005f);
        }

        [Test]
        public void Iodide_BecomesIodineOnlyWithAnAcid()
        {
            var neutral = new Bottle((SodiumNitrite, 0.1f), (PotassiumIodide, 0.1f)).Wait(60);
            Assert.Less(neutral.All(Iodine) + neutral.Moles(Triiodide), 0.0005f);

            var sour = new Bottle((SodiumNitrite, 0.1f), (PotassiumIodide, 0.1f), (Proton, 0.5f), (Chloride, 0.5f)).Wait(60);
            Assert.AreEqual(0.1f, sour.Gas(NitricOxide) + sour.Moles(NitricOxide), 0.005f);
            Assert.Less(sour.Moles(Iodide), 0.005f);
            Assert.AreEqual(0, sour.TotalCharge(), 0.001f);
        }

        [Test]
        public void Permanganate_LosesItsColor()
        {
            var bottle = new Bottle((PotassiumPermanganate, 0.02f), (SodiumNitrite, 0.1f), (SulfuricAcid, 0.2f)).Wait(30);
            Assert.Less(bottle.Moles(Permanganate), 0.0002f);
            Assert.AreEqual(0.02f, bottle.Moles(ManganeseIon), 0.0005f);
            Assert.AreEqual(0.05f, bottle.Moles(Nitrate) + bottle.Moles(NitricAcid), 0.004f);
        }

        // Published: 6300 times the three concentrations
        [Test]
        public void Peroxide_IsAsFastAsMeasured()
        {
            var bottle = new Bottle((HydrogenPeroxide, 0.1f), (SodiumIon, 0.001f), (Nitrite, 0.001f), (Proton, 0.011f), (Chloride, 0.011f)).Wait(0.1f, 0.002f);
            var (before, acid) = (AllNitrite(bottle), bottle.Moles(NitrousAcid));
            var protons = bottle.Mixture.GetMoles(Proton);
            var peroxide = bottle.Mixture.GetMoles(HydrogenPeroxide);
            bottle.Wait(0.02f, 0.002f);
            Assert.AreEqual(6.3E3 * protons * peroxide * acid * 0.02, before - AllNitrite(bottle), acid * 0.02);
        }

        [Test]
        public void Peroxide_NeedsAnAcid()
        {
            var bottle = new Bottle((HydrogenPeroxide, 0.1f), (SodiumNitrite, 0.1f), (SodiumIon, 0.1f), (Hydroxide, 0.1f)).Wait(600, 0.5f);
            Assert.AreEqual(0.1f, AllNitrite(bottle), 0.002f);
        }

        [Test]
        public void Iron_BecomesIron3AndNitricOxide()
        {
            var bottle = new Bottle((Iron2Ion, 0.05f), (Sulfate, 0.05f), (SodiumNitrite, 0.2f), (SulfuricAcid, 0.3f)).Wait(3600, 0.5f);
            Assert.Less(bottle.Moles(Iron2Ion), 0.01f);
            Assert.AreEqual(0, bottle.TotalCharge(), 0.001f);
        }

        // Tert-butyl chloride in mixtures of ethanol and water, with the numbers of Grunwald and Winstein: 1.655 with half of each,
        // 0 with 80 percent of ethanol, and 3.493 in water. Only the size of it is right
        [TestCase(27.6f, 8.6f, 1.655)]
        [TestCase(11.1f, 13.7f, 0)]
        public void TertiaryHalide_IsSlowerInAlcohol(float water, float ethanol, double number)
        {
            var halide = Bottle.Read("linear:CC(C)(C)Cl");
            var expected = 3.02E-2 * Math.Pow(10, number - 3.493);
            var bottle = new Bottle(water, new[] { (Ethanol, ethanol), (halide, 0.01f) }).Wait(20);
            var before = bottle.All(halide);
            var seconds = (float)(0.2 / expected);
            bottle.Wait(seconds, seconds / 500);
            var speed = Math.Log(before / bottle.All(halide)) / seconds;
            TestContext.WriteLine(speed + " instead of " + expected);
            Assert.That(speed / expected, Is.InRange(0.35, 2.8));
        }

        [Test]
        public void TertiaryHalide_MakesSomeAlkeneInWater()
        {
            var (halide, alkene) = (Bottle.Read("linear:CC(C)(C)Cl"), Bottle.Read("linear:CC(=C)C"));
            var bottle = new Bottle((halide, 0.1f)).Wait(200).Wait(1500, 0.5f);
            Assert.AreEqual(0.005f, bottle.All(alkene), 0.0015f);
            Assert.AreEqual(0, bottle.TotalCharge(), 0.0005f);
        }

        [Test]
        public void TertiaryHalide_WithABaseInAlcohol_MakesMostlyAlkene()
        {
            var (halide, alkene) = (Bottle.Read("linear:CC(C)(C)Br"), Bottle.Read("linear:CC(=C)C"));
            var bottle = new Bottle(0.2f, new[] { (Ethanol, 15f), (SodiumIon, 2f), (Hydroxide, 2f), (halide, 0.1f) }).Wait(3600 * 12, 10);
            Assert.Greater(bottle.All(alkene) / (0.1f - bottle.All(halide)), 0.8f);
        }
    }
}
