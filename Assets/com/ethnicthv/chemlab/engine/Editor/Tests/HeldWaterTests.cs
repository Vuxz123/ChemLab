using com.ethnicthv.chemlab.engine.mixture;
using com.ethnicthv.chemlab.engine.molecule;
using NUnit.Framework;

namespace com.ethnicthv.chemlab.engine.tests
{
    // Concentrated sulfuric acid and lye hold their water so much that they boil far above it
    public class HeldWaterTests
    {
        private const float Celsius = 273.15f;

        // In parts of the mass
        private static Mixture CreateAcid(float part)
        {
            var (acid, water) = (part / Molecules.SulfuricAcid.GetMass() * 15, (100 - part) / Molecules.Water.GetMass() * 15);
            //Note: as ions, or the heat of mixing would boil some of the water away
            return new Bottle(water, new[] { (Molecules.Proton, acid), (Molecules.Hydrogensulfate, acid) }).Wait(0.1f).Mixture;
        }

        private static Mixture CreateLye(float part, Molecule ion = null)
        {
            var (lye, water) = (part / 40 * 12, (100 - part) / Molecules.Water.GetMass() * 12);
            return new Bottle(water, new[] { (ion ?? Molecules.SodiumIon, lye), (Molecules.Hydroxide, lye) }).Mixture;
        }

        private static float GetSulfur(Mixture mixture)
        {
            return mixture.GetMoles(Molecules.SulfuricAcid) + mixture.GetMoles(Molecules.Hydrogensulfate) + mixture.GetMoles(Molecules.Sulfate);
        }

        // Where the total pressure is 1.013 bar in Perry's Chemical Engineers' Handbook, table 2-15, read between its rows:
        // https://terpconnect.umd.edu/~nsw/chbe301/chap02.pdf
        [TestCase(20, 103.8f)]
        [TestCase(50, 124)]
        [TestCase(70, 166)]
        [TestCase(80, 203.5f)]
        [TestCase(90, 265)]
        [TestCase(96, 313.5f)]
        [TestCase(98, 334.5f)]
        public void SulfuricAcid_BoilsAsMeasured(float part, float celsius)
        {
            Assert.AreEqual(celsius, CreateAcid(part).GetBoilingPoint() - Celsius, 4);
        }

        // The same book, table 2-27
        [TestCase(20, 108)]
        [TestCase(33.3f, 120)]
        [TestCase(50, 143)]
        [TestCase(66.7f, 183)]
        public void Lye_BoilsAsMeasured(float part, float celsius)
        {
            Assert.AreEqual(celsius, CreateLye(part).GetBoilingPoint() - Celsius, 4);
        }

        // The azeotrope: https://en.wikipedia.org/wiki/Azeotrope_tables
        [TestCase(30)]
        [TestCase(98)]
        public void BoilingSulfuricAcid_EndsAt98(float part)
        {
            var (mixture, volume) = (CreateAcid(part), 1f);
            var (all, gone) = (GetSulfur(mixture), 0f);
            for (var i = 0; i < 6000 && volume > 0.05f; i++)
            {
                mixture.Heat(20000);
                mixture.Tick(out _);
                gone += mixture.ReleaseGas(ref volume, out _)?.GetMoles(Molecules.SulfuricAcid) ?? 0;
            }

            var grams = GetSulfur(mixture) * Molecules.SulfuricAcid.GetMass();
            var protons = mixture.GetMoles(Molecules.Proton) - mixture.GetMoles(Molecules.Sulfate);
            var part98 = 100 * grams / (grams + mixture.GetMoles(Molecules.Water) * Molecules.Water.GetMass());
            TestContext.WriteLine($"HELD {part}: {part98} at {mixture.GetTemperature() - Celsius}, volume {volume}, extra protons {protons}");
            Assert.AreEqual(98.3f, part98, 1);
            Assert.AreEqual(338, mixture.GetTemperature() - Celsius, 4);
            Assert.AreEqual(all, gone + GetSulfur(mixture) * volume, all * 0.01f);
        }

        // Nothing but water leaves, and a real lye keeps some of it even when it is very hot
        [Test]
        public void BoilingLye_KeepsItsBase()
        {
            var (mixture, volume) = (CreateLye(20), 1f);
            var all = mixture.GetMoles(Molecules.SodiumIon);
            for (var i = 0; i < 3000 && mixture.GetTemperature() < 170 + Celsius; i++)
            {
                mixture.Heat(10000);
                mixture.Tick(out _);
                mixture.ReleaseGas(ref volume, out _);
            }

            var solid = mixture.GetMoles(Molecules.SodiumHydroxide);
            Assert.AreEqual(all, (mixture.GetMoles(Molecules.SodiumIon) + solid) * volume, all * 0.01f);
            Assert.Greater(mixture.GetMoles(Molecules.Water), 1);
        }

        [Test]
        public void ConcentratedSulfuricAcid_DriesNearlyNot()
        {
            var pressure = CreateAcid(98).GetVapor().TryGetValue(Molecules.Water, out var moles) ? moles : 0;
            Assert.Less(pressure, 0.001f * CreateAcid(10).GetVapor()[Molecules.Water]);
        }
    }

    public class BubbleSteamTests
    {
        // A gas over hot water holds as much steam as the vapor pressure says, here 0.47 atm at 80 degrees
        [Test]
        public void HydrogenFromHotAcid_TakesSteamWithIt()
        {
            var bottle = new Bottle(50, new[] { (Molecules.Proton, 2f), (Molecules.Chloride, 2f), (Molecules.Zinc, 0.5f) });
            bottle.Mixture.SetTemperature(353);
            var (mixture, volume, hydrogen, water) = (bottle.Mixture, 1f, 0f, 0f);
            for (var i = 0; i < 2000; i++)
            {
                mixture.Tick(out _);
                if (mixture.ReleaseGas(ref volume, out _) is not { } gas) continue;
                hydrogen += gas.GetMoles(Molecules.Hydrogen);
                water += gas.GetMoles(Molecules.Water);
            }

            TestContext.WriteLine($"HELD hydrogen {hydrogen} water {water} at {mixture.GetTemperature() - 273.15f}");
            Assert.Greater(hydrogen, 0.01f);
            Assert.AreEqual(0.9f, water / hydrogen, 0.2f);
        }

        [Test]
        public void GasThatStays_DoesNotDryTheWater()
        {
            var mixture = new Bottle(50, new[] { (Molecules.Hydrogen, 0.5f) }).Mixture;
            mixture.SetTemperature(333);
            for (var i = 0; i < 200; i++) mixture.Tick(out _);
            var before = mixture.GetTemperature();
            for (var i = 0; i < 2000; i++) mixture.Tick(out _);
            Assert.AreEqual(before, mixture.GetTemperature(), 0.05f);
        }

        // The azeotrope: https://en.wikipedia.org/wiki/Azeotrope_tables
        [Test]
        public void EthylAcetateAndWater_BoilAsMeasured()
        {
            var mixture = new Bottle(25, new[] { (Molecules.EthylAcetate, 5f) }).Mixture;
            Assert.AreEqual(70.4f, mixture.GetBoilingPoint() - 273.15f, 1);
        }
    }
}
