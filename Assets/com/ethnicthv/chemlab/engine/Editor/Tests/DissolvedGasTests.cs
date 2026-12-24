using System;
using com.ethnicthv.chemlab.engine.mixture;
using com.ethnicthv.chemlab.engine.molecule;
using NUnit.Framework;

namespace com.ethnicthv.chemlab.engine.tests
{
    public class DissolvedGasTests
    {
        [Test]
        public void CarbonDioxide_StaysInTheWaterUntilItIsFull()
        {
            var bottle = new Bottle((Molecules.CarbonDioxide, 0.02f)).Wait(5);
            Assert.AreEqual(0, bottle.Gas(Molecules.CarbonDioxide));
            Assert.IsTrue(bottle.Mixture.IsAtEquilibrium());

            bottle.Add(Molecules.CarbonDioxide, 0.5f);
            bottle.Wait(5);
            Assert.AreEqual(0.034f, bottle.Moles(Molecules.CarbonDioxide), 0.002f);
        }

        [Test]
        public void CarbonDioxide_LeavesWhenTheWaterGetsHot()
        {
            var bottle = new Bottle((Molecules.CarbonDioxide, 0.03f)).Wait(5);
            bottle.Temperature = 353;
            bottle.Mixture.DisturbEquilibrium();
            bottle.Wait(5);
            Assert.Less(bottle.Moles(Molecules.CarbonDioxide), 0.01f);
        }

        [TestCase(0.034f, 3.9)]
        [TestCase(0.01f, 4.2)]
        public void CarbonDioxide_MakesTheWaterALittleAcidic(float moles, double acidity)
        {
            var bottle = new Bottle((Molecules.CarbonDioxide, moles)).Wait(5);
            Assert.AreEqual(acidity, -Math.Log10(bottle.Moles(Molecules.Proton)), 0.1);
        }

        [Test]
        public void Ammonia_DissolvesVeryWell()
        {
            var bottle = new Bottle((Molecules.Ammonia, 1)).Wait(5);
            Assert.AreEqual(0, bottle.Gas(Molecules.Ammonia));
            Assert.AreEqual(2.38, -Math.Log10(bottle.Moles(Molecules.Hydroxide)), 0.05);

            bottle.Temperature = 373.1f;
            bottle.Mixture.DisturbEquilibrium();
            bottle.Wait(5);
            Assert.Greater(bottle.Gas(Molecules.Ammonia), 0.9f);
        }

        private static float LoseGas(Molecule gas, float moles, float minutes, float temperature = 298.15f)
        {
            var mixture = Mixture.CreateMixture();
            mixture.AddMoles(Molecules.Water, 55, out _);
            mixture.AddMoles(gas, moles, out _);
            mixture.SetTemperature(temperature);
            for (var i = 0; i < minutes * 60; i++) mixture.LoseGas(1);
            return mixture.GetMoles(gas);
        }

        [Test]
        public void StillSodaWater_GoesFlatInSomeDays()
        {
            Assert.AreEqual(0.015f, LoseGas(Molecules.CarbonDioxide, 0.03f, 21 * 60), 0.001f);
            var flat = LoseGas(Molecules.CarbonDioxide, 0.03f, 10 * 24 * 60);
            Assert.Less(flat, 0.001f);
            Assert.Greater(flat, 0);
            Assert.AreEqual(flat, LoseGas(Molecules.CarbonDioxide, 0.03f, 20 * 24 * 60), 0.0001f);
        }

        [Test]
        public void Ammonia_LeavesInSomeHours()
        {
            Assert.Greater(LoseGas(Molecules.Ammonia, 1, 5), 0.95f);
            Assert.AreEqual(0.5f, LoseGas(Molecules.Ammonia, 1, 160), 0.1f);
        }

        [Test]
        public void SulfurDioxide_MakesAnAcid()
        {
            var bottle = new Bottle((Molecules.SulfurDioxide, 1)).Wait(5);
            Assert.AreEqual(0, bottle.Gas(Molecules.SulfurDioxide));
            Assert.AreEqual(0.11f, bottle.Moles(Molecules.Hydrogensulfite), 0.01f);
        }

        [Test]
        public void Sulfite_WithAnAcid_GivesSulfurDioxide()
        {
            var bottle = new Bottle((Molecules.SodiumIon, 4), (Molecules.Sulfite, 2), (Molecules.Proton, 4), (Molecules.Chloride, 4)).Wait(5);
            Assert.AreEqual(2, bottle.Gas(Molecules.SulfurDioxide) + bottle.Moles(Molecules.SulfurDioxide) +
                               bottle.Moles(Molecules.Hydrogensulfite), 0.01f);
            Assert.Greater(bottle.Gas(Molecules.SulfurDioxide), 0.3f);
        }

        [Test]
        public void LimeWater_GetsCloudyAndClearsAgain()
        {
            var bottle = new Bottle((Molecules.CalciumIon, 0.005f), (Molecules.Hydroxide, 0.01f)).Wait(5);
            Assert.AreEqual(0, bottle.Moles(Molecules.CalciumCarbonate));

            bottle.Add(Molecules.CarbonDioxide, 0.005f);
            bottle.Wait(10);
            Assert.AreEqual(0.005f, bottle.Moles(Molecules.CalciumCarbonate), 0.0006f);

            for (var i = 0; i < 90; i++)
            {
                bottle.Add(Molecules.CarbonDioxide, 0.005f);
                bottle.Wait(20, 0.5f);
            }

            Assert.Less(bottle.Moles(Molecules.CalciumCarbonate), 0.0005f);
            Assert.Greater(bottle.Moles(Molecules.Hydrogencarbonate), 0.009f);

            //Note: the limescale of a kettle
            bottle.Temperature = 370;
            bottle.Mixture.DisturbEquilibrium();
            bottle.Wait(300);
            Assert.Greater(bottle.Moles(Molecules.CalciumCarbonate), 0.003f);
        }

        [Test]
        public void LimeWater_WithCarbonDioxide_IsHardToLookThrough()
        {
            var bottle = new Bottle((Molecules.CalciumIon, 0.015f), (Molecules.Hydroxide, 0.03f), (Molecules.CarbonDioxide, 0.015f));
            var clear = bottle.Mixture.GetLiquidColor().a;
            Assert.Greater(bottle.Wait(20).Mixture.GetLiquidColor().a, clear + 0.4f);
        }

        [Test]
        public void AddGas_TakesTheGasOfAnotherBottle()
        {
            var gas = Mixture.CreateMixture();
            gas.AddMoles(Molecules.CarbonDioxide, 0.01f, out _);
            gas.AddMoles(Molecules.Hydrogen, 0.02f, out _);
            var water = Mixture.Pure(Molecules.Water);
            var volume = 0.5f;

            water.AddGas(gas, 1, volume);
            water.Tick(out _);
            var rest = water.ReleaseGas(ref volume, out var gasVolume);

            Assert.AreEqual(0.02f, rest.GetMoles(Molecules.Hydrogen) * gasVolume, 0.0001f);
            Assert.AreEqual(0, rest.GetMoles(Molecules.CarbonDioxide));
            Assert.AreEqual(0.01f, water.GetMoles(Molecules.CarbonDioxide) * volume, 0.0002f);
        }

        [Test]
        public void AddGas_SteamHeatsTheWater()
        {
            var steam = Mixture.CreateMixture();
            steam.AddMoles(Molecules.Water, 1, out _);
            var water = Mixture.Pure(Molecules.Water);
            water.AddGas(steam, 1, 1);
            Assert.AreEqual(298.15f + Molecules.Water.GetLatentHeat() / water.GetVolumetricHeatCapacity(), water.GetTemperature(), 0.1f);
        }
    }
}
