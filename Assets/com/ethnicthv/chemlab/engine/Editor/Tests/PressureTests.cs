using com.ethnicthv.chemlab.engine.mixture;
using com.ethnicthv.chemlab.engine.molecule;
using NUnit.Framework;

namespace com.ethnicthv.chemlab.engine.tests
{
    public class PressureTests
    {
        private const float Celsius = 273.15f;

        // Published boiling points of water, from the steam tables. In a vacuum it is up to two degrees off, as the latent heat is
        // taken as the same at every temperature
        [TestCase(0.1f, 46.1f)]
        [TestCase(0.5f, 81.7f)]
        [TestCase(1, 100)]
        [TestCase(2, 120.6f)]
        [TestCase(5, 152.4f)]
        public void Water_BoilsAsMeasured(float pressure, float expected)
        {
            Assert.AreEqual(expected, Molecules.Water.GetBoilingPoint(pressure) - Celsius, 2);
        }

        [Test]
        public void ClosedWater_BoilsLater()
        {
            var water = Mixture.Pure(Molecules.Water);
            water.Pressure = 2;
            var capacity = water.GetVolumetricHeatCapacity();
            water.Heat(capacity * 85);
            Assert.AreEqual(110 + Celsius, water.GetTemperature(), 0.1f);
            Assert.IsFalse(water.IsBoiling());
            water.Heat(capacity * 40);
            Assert.AreEqual(Molecules.Water.GetBoilingPoint(2), water.GetTemperature(), 0.01f);
            Assert.IsTrue(water.IsBoiling());
        }

        [Test]
        public void OpeningHotWater_BoilsAPartAndCoolsIt()
        {
            var water = Mixture.Pure(Molecules.Water);
            water.Pressure = 2;
            water.Heat(water.GetVolumetricHeatCapacity() * 92);
            var hot = water.GetTemperature();
            var moles = water.GetMoles(Molecules.Water);
            var heat = (hot - 100 - Celsius) * water.GetVolumetricHeatCapacity();
            water.Pressure = 1;
            Assert.AreEqual(100 + Celsius, water.GetTemperature(), 0.01f);
            var volume = 1f;
            var steam = water.ReleaseGas(ref volume, out var steamVolume);
            Assert.AreEqual(heat / Molecules.Water.GetLatentHeat(), steam.GetMoles(Molecules.Water) * steamVolume, 0.02f);
            Assert.AreEqual(moles, steam.GetMoles(Molecules.Water) * steamVolume + water.GetMoles(Molecules.Water) * volume, 0.01f);
        }

        [Test]
        public void MorePressure_CondensesTheSteamThatIsStillThere()
        {
            var water = Mixture.Pure(Molecules.Water);
            water.Tick(out _);
            water.Heat(water.GetVolumetricHeatCapacity() * 75 + 2 * Molecules.Water.GetLatentHeat());
            Assert.IsTrue(water.IsBoiling());
            water.Pressure = 3;
            Assert.AreEqual(1, water.SeparatePhases(1).LiquidVolume, 0.0001f);
            Assert.Greater(water.GetTemperature(), 110 + Celsius);
            water.Pressure = 1;
            Assert.AreEqual(100 + Celsius, water.GetTemperature(), 0.01f);
            Assert.AreEqual(2, water.SeparatePhases(1).GasMixture.GetMoles(Molecules.Water), 0.02f);
        }

        [Test]
        public void SodaWater_KeepsItsGasUntilItIsOpened()
        {
            var bottle = new Bottle();
            bottle.Mixture.Pressure = 3;
            bottle.Add(Molecules.CarbonDioxide, 0.09f);
            bottle.Wait(5);
            var most = (float)Molecules.CarbonDioxide.GetGasSolubility(298.15, 3);
            Assert.AreEqual(3, most / Molecules.CarbonDioxide.GetGasSolubility(298.15), 0.1);
            Assert.AreEqual(0.09f, bottle.All(Molecules.CarbonDioxide) + bottle.Moles(Molecules.Hydrogencarbonate), 0.0005f);
            Assert.AreEqual(0, bottle.Gas(Molecules.CarbonDioxide), 0.0001f);
            bottle.Mixture.Pressure = 1;
            bottle.Wait(5);
            Assert.AreEqual(0.09f - Molecules.CarbonDioxide.GetGasSolubility(298.15), bottle.Gas(Molecules.CarbonDioxide), 0.002f);
        }

        [Test]
        public void Marble_MakesLessGasAndMoreAcidWaterInAClosedBottle()
        {
            float Dissolved(float pressure)
            {
                var bottle = new Bottle((Molecules.CalciumCarbonate, 0.2f), (Molecules.CarbonDioxide, 0.5f));
                bottle.Mixture.Pressure = pressure;
                bottle.WaitHours(48);
                return bottle.Moles(Molecules.CalciumIon);
            }

            Assert.Greater(Dissolved(4), Dissolved(1) * 1.2f);
        }

        [Test]
        public void Pressure_StaysInItsRangeAndACopyKeepsIt()
        {
            var water = Mixture.Pure(Molecules.Water);
            Assert.AreEqual(1, water.Pressure);
            water.Pressure = 0;
            Assert.Greater(water.Pressure, 0);
            water.Pressure = 2;
            Assert.AreEqual(2, water.Copy().Pressure);
            water.Pressure = float.NaN;
            Assert.AreEqual(1, water.Pressure);
        }

        [Test]
        public void Salt_NeverBoils()
        {
            Assert.AreEqual(Molecules.SodiumChloride.GetBoilingPoint(), Molecules.SodiumChloride.GetBoilingPoint(0.01f));
            Assert.AreEqual(Molecules.SodiumIon.GetBoilingPoint(), Molecules.SodiumIon.GetBoilingPoint(10));
        }
    }
}
