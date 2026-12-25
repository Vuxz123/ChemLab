using System.Collections.Generic;
using com.ethnicthv.chemlab.engine.mixture;
using com.ethnicthv.chemlab.engine.molecule;
using NUnit.Framework;

namespace com.ethnicthv.chemlab.engine.tests
{
    // How liquids boil that are mixed with water
    public class BoilingTests
    {
        private const float Celsius = 273.15f;

        // One liter in a hundred parts of the mass
        private static Mixture Mix(Molecule molecule, float part)
        {
            var (grams, water) = (part, 100 - part);
            return Mixture.Mix(new Dictionary<Mixture, float>
            {
                { Mixture.Pure(molecule), grams / molecule.GetMass() / molecule.GetPureConcentration() },
                { Mixture.Pure(Molecules.Water), water / Molecules.Water.GetMass() / Molecules.Water.GetPureConcentration() }
            }).mixture;
        }

        private static float GetPart(Mixture mixture, Molecule molecule)
        {
            var mass = mixture.GetMoles(molecule) * molecule.GetMass();
            return 100 * mass / (mass + mixture.GetMoles(Molecules.Water) * Molecules.Water.GetMass());
        }

        // What comes over first
        private static Mixture Distill(Mixture mixture, ref float volume, float part)
        {
            var moles = 0f;
            foreach (var (_, there) in mixture.GetMixtureComposition()) moles += there;
            var capacity = mixture.GetVolumetricHeatCapacity();
            mixture.Heat((mixture.GetBoilingPoint() - mixture.GetTemperature()) * capacity + moles * part * 40000);
            return mixture.ReleaseGas(ref volume, out _);
        }

        // Boiling point and parts of the mass in the vapor: https://en.wikipedia.org/wiki/Ethanol_(data_page), and of the mole for the
        // others: https://en.wikipedia.org/wiki/Methanol_(data_page) and https://en.wikipedia.org/wiki/Acetone_(data_page)
        [TestCase(10, 90, 61, 11)]
        [TestCase(20, 86, 72, 8)]
        [TestCase(50, 81.2f, 80, 4)]
        [TestCase(80, 78.8f, 87, 3)]
        [TestCase(95.5f, 78.1f, 95.5f, 1)]
        public void Spirit_BoilsAsMeasured(float part, float celsius, float vapor, float error)
        {
            var (spirit, volume) = (Mix(Molecules.Ethanol, part), 1f);
            Assert.AreEqual(celsius, spirit.GetBoilingPoint() - Celsius, 2);
            Assert.AreEqual(vapor, GetPart(Distill(spirit, ref volume, 0.002f), Molecules.Ethanol), error);
        }

        [Test]
        public void DistillingAgainAndAgain_NeverGivesPureEthanol()
        {
            var spirit = Mix(Molecules.Ethanol, 12);
            var parts = new List<float>();
            for (var i = 0; i < 25; i++)
            {
                var volume = 1f;
                var steam = Distill(spirit, ref volume, 0.02f);
                spirit = steam.Condense(1, 298.15f, out _);
                parts.Add(GetPart(spirit, Molecules.Ethanol));
            }

            TestContext.WriteLine(string.Join(" ", parts));
            Assert.That(parts[0], Is.InRange(45, 70));
            Assert.Greater(parts[1], parts[0]);
            Assert.That(parts[^1], Is.InRange(94, 96.5f));
        }

        // In parts of the mass: https://en.wikipedia.org/wiki/Azeotrope_tables. The ones that do not mix with water are only
        // calculated, and ethyl acetate too low, as its layer really holds some water
        [TestCase("Propanol", 71.7f, 87.7f, 1)]
        [TestCase("Isopropanol", 87.7f, 80.4f, 1)]
        [TestCase("Benzene", 91.1f, 69.3f, 2)]
        [TestCase("Toluene", 79.8f, 84.1f, 2)]
        [TestCase("Chloroform", 97.2f, 56.1f, 2)]
        [TestCase("EthylAcetate", 91.9f, 70.4f, 4)]
        public void Azeotropes_AreAsMeasured(string name, float part, float celsius, float error)
        {
            var molecule = (Molecule)typeof(Molecules).GetField(name).GetValue(null);
            var (mixture, volume) = (Mix(molecule, 50), 1f);
            if (error <= 1) mixture = Mix(molecule, part);
            var boilingPoint = mixture.GetBoilingPoint() - Celsius;
            var vapor = GetPart(Distill(mixture, ref volume, 0.002f), molecule);
            TestContext.WriteLine(name + ": " + boilingPoint + " with " + vapor);
            Assert.AreEqual(celsius, boilingPoint, error);
            Assert.AreEqual(part, vapor, 5);
        }

        [TestCase("Methanol", 0.2f, 81.5f, 0.59f)]
        [TestCase("Methanol", 0.6f, 71.4f, 0.831f)]
        [TestCase("Acetone", 0.1f, 68.76f, 0.731f)]
        [TestCase("Acetone", 0.6f, 59.29f, 0.858f)]
        public void OtherLiquids_BoilAsMeasured(string name, float part, float celsius, float vapor)
        {
            var molecule = (Molecule)typeof(Molecules).GetField(name).GetValue(null);
            var grams = part * molecule.GetMass() / (part * molecule.GetMass() + (1 - part) * Molecules.Water.GetMass()) * 100;
            var (mixture, volume) = (Mix(molecule, grams), 1f);
            Assert.AreEqual(celsius, mixture.GetBoilingPoint() - Celsius, 1.5f);
            var steam = Distill(mixture, ref volume, 0.002f);
            Assert.AreEqual(vapor, steam.GetMoles(molecule) / (steam.GetMoles(molecule) + steam.GetMoles(Molecules.Water)), 0.03f);
        }

        [Test]
        public void AceticAcid_IsLeftBehindByTheWater()
        {
            var (vinegar, volume) = (Mix(Molecules.AceticAcid, 30), 1f);
            Assert.That(vinegar.GetBoilingPoint() - Celsius, Is.InRange(100, 105));
            Assert.Less(GetPart(Distill(vinegar, ref volume, 0.02f), Molecules.AceticAcid), 30);
        }

        // Handbook value that was not looked up again: a mole of particles in a kilogram of water makes 0.51 degrees
        [Test]
        public void SaltWater_BoilsLater()
        {
            var brine = new Bottle(50, new[] { (Molecules.SodiumIon, 1f), (Molecules.Chloride, 1f) }).Mixture;
            Assert.AreEqual(100 + 2 * 0.51f / (50 * 0.018f), brine.GetBoilingPoint() - Celsius, 0.15f);
        }

        [Test]
        public void BoilingAndCooling_TakesAndGivesTheSameHeat()
        {
            var spirit = Mix(Molecules.Ethanol, 40);
            spirit.Tick(out _);
            var before = spirit.GetTemperature();
            var energy = 100 * spirit.GetVolumetricHeatCapacity() + 10 * 40000;
            spirit.Heat(energy);
            Assert.Greater(spirit.SeparatePhases(1).GasMixture.GetMoles(Molecules.Ethanol), 3);
            spirit.Heat(-energy);
            Assert.AreEqual(before, spirit.GetTemperature(), 0.5f);
            Assert.AreEqual(1, spirit.SeparatePhases(1).LiquidVolume, 0.01f);
        }

        // Until there is nothing left, also of the traces
        [TestCase("Benzene")]
        [TestCase("Ethanol")]
        [TestCase("Chloroform")]
        [TestCase("Aniline")]
        [TestCase("Glycerol")]
        [TestCase("SulfuricAcid")]
        public void BoilingDry_StaysReasonable(string name)
        {
            var molecule = (Molecule)typeof(Molecules).GetField(name).GetValue(null);
            var (mixture, volume) = (Mix(molecule, 20), 1f);
            var (before, after) = (mixture.GetMoles(molecule), 0f);
            for (var i = 0; i < 3000; i++)
            {
                mixture.Heat(20000);
                mixture.Tick(out _);
                after += mixture.ReleaseGas(ref volume, out _)?.GetMoles(molecule) ?? 0;
                var temperature = mixture.GetTemperature() - Celsius;
                Assert.That(volume, Is.InRange(0, 1.2f));
                if (volume <= 0) break;
                //Note: concentrated now, more heat would only break it down
                if (molecule == Molecules.SulfuricAcid && temperature > 330) break;
                Assert.That(temperature, Is.InRange(20, 400), "step " + i);
            }

            TestContext.WriteLine(name + " left " + volume);
            //Note: this one becomes ions, so its moles say nothing
            if (molecule == Molecules.SulfuricAcid) return;
            Assert.AreEqual(before, after + mixture.GetMoles(molecule) * volume, before * 0.02f);
            Assert.Less(volume, 0.3f);
        }

        [Test]
        public void EthanolInHotWater_StaysALiquidUntilItBoils()
        {
            var spirit = Mix(Molecules.Ethanol, 5);
            spirit.SetTemperature(85 + Celsius);
            spirit.Tick(out _);
            var volume = 1f;
            Assert.IsNull(spirit.ReleaseGas(ref volume, out _));
            spirit.Heat(30 * spirit.GetVolumetricHeatCapacity());
            spirit.Tick(out _);
            Assert.NotNull(spirit.ReleaseGas(ref volume, out _));
            Assert.That(spirit.GetTemperature() - Celsius, Is.InRange(92, 100));
        }

        [Test]
        public void HotSpirit_BoilsWhenThePressureFalls()
        {
            var spirit = Mix(Molecules.Ethanol, 40);
            spirit.Pressure = 3;
            spirit.Heat((100 + Celsius - spirit.GetTemperature()) * spirit.GetVolumetricHeatCapacity());
            Assert.AreEqual(100, spirit.GetTemperature() - Celsius, 0.1f);
            spirit.Pressure = 1;
            Assert.That(spirit.GetTemperature() - Celsius, Is.InRange(80, 88));
            Assert.Greater(spirit.SeparatePhases(1).GasMixture.GetMoles(Molecules.Ethanol), 0.5f);
            spirit.Pressure = 3;
            Assert.AreEqual(100, spirit.GetTemperature() - Celsius, 0.5f);
        }
    }
}
