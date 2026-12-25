using com.ethnicthv.chemlab.engine.mixture;
using com.ethnicthv.chemlab.engine.molecule;
using NUnit.Framework;

namespace com.ethnicthv.chemlab.engine.tests
{
    // Nitric and hydrobromic acid. The ones of hydrochloric acid are in BoilingTests and VaporTests
    public class AcidFumesTests
    {
        private const float Celsius = 273.15f;

        private static readonly (Molecule Acid, Molecule Ion) Nitric = (Molecules.NitricAcid, Molecules.Nitrate);
        private static readonly (Molecule Acid, Molecule Ion) Bromic = (Molecules.HydrobromicAcid, Molecules.Bromide);

        // In parts of the mass
        private static Mixture Create((Molecule Acid, Molecule Ion) acid, float part, float celsius = 25)
        {
            var moles = part / acid.Acid.GetMass() * 10;
            var water = (100 - part) / Molecules.Water.GetMass() * 10;
            var content = acid == Nitric ? new[] { (acid.Acid, moles) } : new[] { (Molecules.Proton, moles), (acid.Ion, moles) };
            return new Bottle(water, content) { Temperature = celsius + Celsius }.Wait(0.1f).Mixture;
        }

        private static float GetPart((Molecule Acid, Molecule Ion) acid, Mixture mixture)
        {
            var grams = (mixture.GetMoles(acid.Ion) + mixture.GetMoles(acid.Acid)) * acid.Acid.GetMass();
            return 100 * grams / (grams + mixture.GetMoles(Molecules.Water) * Molecules.Water.GetMass());
        }

        private static float GetTorr(Mixture mixture, Molecule molecule)
        {
            return mixture.GetVapor().TryGetValue(molecule, out var moles) ? moles * 0.0820574f * mixture.GetTemperature() * 760 : 0;
        }

        // Perry's Chemical Engineers' Handbook, table 2-16: https://terpconnect.umd.edu/~nsw/chbe301/chap02.pdf. Only the rows of 100
        // degrees are in the engine
        [TestCase(50, 25, 0.39f, 10.7f)]
        [TestCase(70, 25, 4.1f, 5.5f)]
        [TestCase(65, 120, 218, 490)]
        [TestCase(70, 60, 27.1f, 35.3f)]
        [TestCase(60, 80, 27.5f, 126)]
        [TestCase(90, 25, 27, 1)]
        public void NitricAcid_FumesAsMeasured(float part, float celsius, float acid, float water)
        {
            var mixture = Create(Nitric, part, celsius);
            //Note: some of the acid just became ions or molecules, which changed the temperature
            mixture.SetTemperature(celsius + Celsius);
            Assert.AreEqual(acid, GetTorr(mixture, Molecules.NitricAcid), acid * 0.2f);
            //Note: the vapor pressure of pure water itself is already up to a fifth too high when it is cold
            Assert.AreEqual(water, GetTorr(mixture, Molecules.Water), water * 0.35f + 0.3f);
        }

        // The same book, table 2-17
        [TestCase(50, 25, 0.37f, 6.1f)]
        [TestCase(56, 50, 40, 13.3f)]
        public void HydrobromicAcid_FumesAsMeasured(float part, float celsius, float acid, float water)
        {
            var mixture = Create(Bromic, part, celsius);
            mixture.SetTemperature(celsius + Celsius);
            Assert.AreEqual(acid, GetTorr(mixture, Molecules.HydrobromicAcid), acid * 0.2f);
            Assert.AreEqual(water, GetTorr(mixture, Molecules.Water), water * 0.25f);
        }

        // Azeotropes: https://en.wikipedia.org/wiki/Azeotrope_tables
        [TestCase(true, 30)]
        [TestCase(true, 68)]
        [TestCase(true, 90)]
        [TestCase(false, 20)]
        [TestCase(false, 47)]
        [TestCase(false, 58)]
        public void BoilingAcid_EndsAtItsAzeotrope(bool isNitric, float part)
        {
            var acid = isNitric ? Nitric : Bromic;
            var (mixture, volume) = (Create(acid, part), 1f);
            var all = (mixture.GetMoles(acid.Acid) + mixture.GetMoles(acid.Ion)) * volume;
            var gone = 0f;
            for (var i = 0; i < 6000 && volume > 0.01f; i++)
            {
                mixture.Heat(20000);
                mixture.Tick(out _);
                gone += mixture.ReleaseGas(ref volume, out _)?.GetMoles(acid.Acid) ?? 0;
            }

            var (last, celsius) = (GetPart(acid, mixture), mixture.GetTemperature() - Celsius);
            TestContext.WriteLine($"ACID {acid.Acid.GetFullID()} {part}: {last} at {celsius}");
            Assert.AreEqual(isNitric ? 68 : 47.5f, last, 2);
            Assert.AreEqual(isNitric ? 120.5f : 126, celsius, 3);
            Assert.AreEqual(all, gone + (mixture.GetMoles(acid.Acid) + mixture.GetMoles(acid.Ion)) * volume, all * 0.01f);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void SteamOfAnAcid_BecomesAcidAgain(bool isNitric)
        {
            var acid = isNitric ? Nitric : Bromic;
            var (mixture, volume) = (Create(acid, isNitric ? 68 : 47.5f), 1f);
            mixture.Heat((mixture.GetBoilingPoint() - mixture.GetTemperature()) * mixture.GetVolumetricHeatCapacity() + 60000);
            var drops = mixture.ReleaseGas(ref volume, out var gasVolume).Condense(gasVolume, 298.15f, out _);
            Assert.AreEqual(isNitric ? 68 : 47.5f, GetPart(acid, drops), 4);
        }

        // As it was made for centuries
        [Test]
        public void SulfuricAcidOnNitrate_GivesNitricAcid()
        {
            var mixture = new Bottle(1, new[] { (Molecules.SodiumIon, 5f), (Molecules.Nitrate, 5f), (Molecules.SulfuricAcid, 12f) }).Wait(5).Mixture;
            var (volume, acid, water) = (1f, 0f, 0f);
            for (var i = 0; i < 400 && mixture.GetTemperature() < 420; i++)
            {
                mixture.Heat(10000);
                mixture.Tick(out _);
                if (mixture.ReleaseGas(ref volume, out _) is not { } gas) continue;
                acid += gas.GetMoles(Molecules.NitricAcid);
                water += gas.GetMoles(Molecules.Water);
            }

            TestContext.WriteLine($"ACID made {acid} with {water} water, {mixture.GetTemperature() - Celsius}");
            Assert.Greater(acid, 1);
            Assert.Greater(acid, water);
        }
    }
}
