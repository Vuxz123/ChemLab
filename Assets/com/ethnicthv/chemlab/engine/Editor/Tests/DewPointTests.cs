using com.ethnicthv.chemlab.engine.mixture;
using com.ethnicthv.chemlab.engine.molecule;
using NUnit.Framework;

namespace com.ethnicthv.chemlab.engine.tests
{
    public class DewPointTests
    {
        private const float Celsius = 273.15f;

        private static float GetDewPoint(float pressure, params (Molecule Molecule, float Moles)[] content)
        {
            var gas = Mixture.CreateMixture();
            gas.SetTemperature(450);
            foreach (var (molecule, moles) in content) gas.AddMoles(molecule, moles, out _);
            return gas.GetDewPoint(pressure) - Celsius;
        }

        [Test]
        public void PureSteam_CondensesAtItsBoilingPoint()
        {
            Assert.AreEqual(100, GetDewPoint(1, (Molecules.Water, 2)), 0.01f);
            Assert.AreEqual(78.4f, GetDewPoint(1, (Molecules.Ethanol, 2)), 0.01f);
            Assert.AreEqual(Molecules.Water.GetBoilingPoint(2) - Celsius, GetDewPoint(2, (Molecules.Water, 0.1f)), 0.01f);
        }

        [Test]
        public void SteamOfBrine_CondensesAt100()
        {
            var brine = new Bottle(40, new[] { (Molecules.SodiumIon, 3f), (Molecules.Chloride, 3f) }).Mixture;
            brine.Heat((brine.GetBoilingPoint() - brine.GetTemperature()) * brine.GetVolumetricHeatCapacity() + 40000);
            var volume = 1f;
            var steam = brine.ReleaseGas(ref volume, out _);
            Assert.Greater(steam.GetTemperature() - Celsius, 102);
            Assert.AreEqual(100, steam.GetDewPoint() - Celsius, 0.05f);
        }

        // Parts of the mole in the vapor: https://en.wikipedia.org/wiki/Methanol_(data_page), https://en.wikipedia.org/wiki/Acetone_(data_page)
        [TestCase("Methanol", 0.59f, 81.5f)]
        [TestCase("Methanol", 0.831f, 71.4f)]
        [TestCase("Acetone", 0.731f, 68.76f)]
        public void MixedSteam_CondensesAsMeasured(string name, float part, float celsius)
        {
            var molecule = (Molecule)typeof(Molecules).GetField(name).GetValue(null);
            Assert.AreEqual(celsius, GetDewPoint(1, (molecule, part), (Molecules.Water, 1 - part)), 2);
        }

        // What boils out of a liquid condenses at the same temperature, if there is no salt
        [TestCase(2)]
        [TestCase(6)]
        [TestCase(12)]
        [TestCase(15.2f)]
        public void SteamOfSpirit_CondensesWhereTheSpiritBoils(float ethanol)
        {
            var water = (1 - ethanol / Molecules.Ethanol.GetPureConcentration()) * Molecules.Water.GetPureConcentration();
            var spirit = new Bottle(water, new[] { (Molecules.Ethanol, ethanol) }).Mixture;
            spirit.Heat((spirit.GetBoilingPoint() - spirit.GetTemperature()) * spirit.GetVolumetricHeatCapacity() + 2000);
            var volume = 1f;
            var steam = spirit.ReleaseGas(ref volume, out _);
            Assert.AreEqual(steam.GetTemperature(), steam.GetDewPoint(), 0.5f);
        }

        [Test]
        public void OilAndWater_CondenseOneAfterTheOther()
        {
            // More water than in their azeotrope, so it is the first
            var dew = GetDewPoint(1, (Molecules.Benzene, 0.5f), (Molecules.Water, 0.5f));
            Assert.AreEqual(Molecules.Water.GetBoilingPoint(0.5f) - Celsius, dew, 1);
        }

        [Test]
        public void Air_LetsItCondenseLater()
        {
            var dew = GetDewPoint(1, (Molecules.Water, 0.5f), (Molecules.CarbonDioxide, 0.5f));
            Assert.AreEqual(Molecules.Water.GetBoilingPoint(0.5f) - Celsius, dew, 0.05f);
        }

        // As the azeotropes: https://en.wikipedia.org/wiki/Azeotrope_tables
        [TestCase("HydrochloricAcid", 0.1114f, 110)]
        [TestCase("HydrobromicAcid", 0.168f, 126)]
        [TestCase("NitricAcid", 0.378f, 120.5f)]
        public void SteamOfAnAcid_CondensesAsMeasured(string name, float part, float celsius)
        {
            var molecule = (Molecule)typeof(Molecules).GetField(name).GetValue(null);
            Assert.AreEqual(celsius, GetDewPoint(1, (molecule, part), (Molecules.Water, 1 - part)), 3);
            //Note: the first drop takes nearly all of the acid, so already a ten-thousandth of hydrogen bromide makes it condense earlier
            Assert.AreEqual(100, GetDewPoint(1, (molecule, 0.000001f), (Molecules.Water, 1)), 2);
        }

        [Test]
        public void OnlyGas_HasNone()
        {
            Assert.IsTrue(float.IsNaN(GetDewPoint(1, (Molecules.CarbonDioxide, 1))));
            Assert.IsTrue(float.IsNaN(GetDewPoint(1)));
        }
    }
}
