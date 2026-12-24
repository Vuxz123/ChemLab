using com.ethnicthv.chemlab.engine.mixture;
using com.ethnicthv.chemlab.engine.molecule;
using NUnit.Framework;

namespace com.ethnicthv.chemlab.engine.tests
{
    public class MixtureHeatingTests
    {
        private const float WaterBoilingPoint = 373.15f;

        [Test]
        public void Water_BoilsAt100Degrees()
        {
            Assert.AreEqual(WaterBoilingPoint, Molecules.Water.GetBoilingPoint(), 0.001f);
        }

        private Mixture _water;
        private float _energyToBoilingPoint;
        private float _energyToFullyBoil;

        [SetUp]
        public void CreateWater()
        {
            _water = Mixture.Pure(Molecules.Water);
            _water.Tick(out _);
            _energyToBoilingPoint = (WaterBoilingPoint - _water.GetTemperature()) * _water.GetVolumetricHeatCapacity();
            _energyToFullyBoil = _water.GetMoles(Molecules.Water) * Molecules.Water.GetLatentHeat();
        }

        [Test]
        public void Heat_BelowBoilingPoint_RaisesTheTemperatureByEnergyOverCapacity()
        {
            _water.Heat(10f * _water.GetVolumetricHeatCapacity());

            Assert.AreEqual(308.15f, _water.GetTemperature(), 0.01f);
            Assert.IsFalse(_water.IsBoiling());
        }

        [Test]
        public void Heat_NegativeEnergy_LowersTheTemperature()
        {
            _water.Heat(-10f * _water.GetVolumetricHeatCapacity());

            Assert.AreEqual(288.15f, _water.GetTemperature(), 0.01f);
        }

        [Test]
        public void Heat_AtBoilingPoint_BoilsAPartAndKeepsTheTemperature()
        {
            _water.Heat(_energyToBoilingPoint + _energyToFullyBoil * 0.25f);

            var phases = _water.SeparatePhases(1f);
            Assert.AreEqual(WaterBoilingPoint, _water.GetTemperature(), 0.01f);
            Assert.IsTrue(_water.IsBoiling());
            Assert.AreEqual(0.75f, phases.LiquidVolume, 0.001f);
            Assert.AreEqual(_water.GetMoles(Molecules.Water) * 0.25f, phases.GasMixture.GetMoles(Molecules.Water), 0.05f);
        }

        [Test]
        public void Heat_MoreThanNeededToBoil_KeepsHeatingTheGas()
        {
            _water.Heat(_energyToBoilingPoint + _energyToFullyBoil + 20f * _water.GetVolumetricHeatCapacity());

            Assert.AreEqual(WaterBoilingPoint + 20f, _water.GetTemperature(), 0.1f);
            Assert.IsFalse(_water.IsBoiling());
            Assert.AreEqual(0f, _water.SeparatePhases(1f).LiquidVolume);
        }

        [Test]
        public void Heat_CoolingTheGas_CondensesItBack()
        {
            var energy = _energyToBoilingPoint + _energyToFullyBoil + 20f * _water.GetVolumetricHeatCapacity();
            _water.Heat(energy);

            _water.Heat(-energy);

            Assert.AreEqual(298.15f, _water.GetTemperature(), 0.1f);
            Assert.AreEqual(1f, _water.SeparatePhases(1f).LiquidVolume, 0.001f);
        }

        [Test]
        public void Heat_CoolingWhileBoiling_CondensesBeforeTheTemperatureDrops()
        {
            _water.Heat(_energyToBoilingPoint + _energyToFullyBoil * 0.5f);
            _water.Tick(out _);

            _water.Heat(-_energyToFullyBoil * 0.25f);

            Assert.AreEqual(WaterBoilingPoint, _water.GetTemperature(), 0.01f);
            Assert.AreEqual(0.75f, _water.SeparatePhases(1f).LiquidVolume, 0.001f);
        }

        [Test]
        public void Heat_AgainAfterCondensing_BoilsAgain()
        {
            _water.Heat(_energyToBoilingPoint + _energyToFullyBoil);
            _water.Heat(-_energyToFullyBoil - _energyToBoilingPoint);

            _water.Heat(_energyToBoilingPoint + _energyToFullyBoil * 0.25f);

            Assert.AreEqual(WaterBoilingPoint, _water.GetTemperature(), 0.01f);
            Assert.AreEqual(0.75f, _water.SeparatePhases(1f).LiquidVolume, 0.001f);
        }
    }
}
