using System.Linq;
using com.ethnicthv.chemlab.engine.mixture;
using com.ethnicthv.chemlab.engine.molecule;
using NUnit.Framework;

namespace com.ethnicthv.chemlab.engine.tests
{
    public class SaltWaterTests
    {
        private const float Celsius = 273.15f;
        private const float Kilogram = 55.508f;

        private static Mixture Create(Molecule positive, Molecule negative, float molality)
        {
            const float part = 0.7f;
            var count = positive.GetCharge();
            return new Bottle(Kilogram * part, new[] { (positive, molality * part), (negative, molality * count * part) }).Mixture;
        }

        private static float GetMolality(float percent, Molecule salt) => percent / (100 - percent) * 1000 / salt.GetMass();

        // Figure 3 of the handbook of Dow for pure calcium chloride:
        // https://www.osi-univers.org/IMG/pdf/CalciumChloridHandbook-2.pdf. Its curve is read from the drawing
        [TestCase(10, 101.4f)]
        [TestCase(20, 104.7f)]
        [TestCase(30, 109.8f)]
        [TestCase(40, 117.9f)]
        [TestCase(50, 129.3f)]
        [TestCase(60, 142.5f)]
        [TestCase(69, 160.5f)]
        public void CalciumChloride_BoilsAsMeasured(float percent, float celsius)
        {
            var mixture = Create(Molecules.CalciumIon, Molecules.Chloride, GetMolality(percent, Molecules.CalciumChloride));
            Assert.AreEqual(celsius, mixture.GetBoilingPoint() - Celsius, 1f);
        }

        // The part of the vapor pressure of water at 25 degrees: https://srd.nist.gov/jpcrdreprint/1.555551.pdf
        [TestCase(1, 0.945f)]
        [TestCase(3, 0.750f)]
        [TestCase(6, 0.391f)]
        [TestCase(10, 0.180f)]
        public void CalciumChloride_HoldsTheVaporBack(float molality, float expected)
        {
            var salty = Create(Molecules.CalciumIon, Molecules.Chloride, molality).GetVapor()[Molecules.Water];
            var pure = Create(Molecules.CalciumIon, Molecules.Chloride, 0).GetVapor()[Molecules.Water];
            Assert.AreEqual(expected, salty / pure, 0.01f);
        }

        [Test]
        public void SaltWater_FullOfSalt_BoilsAsMeasured()
        {
            // 39.2 g for 100 ml at 100 degrees, 108.7 degrees: https://www.osti.gov/servlets/purl/898040
            var mixture = Create(Molecules.SodiumIon, Molecules.Chloride, 6.7f);
            Assert.AreEqual(108.7f, mixture.GetBoilingPoint() - Celsius, 0.8f);
        }

        [Test]
        public void TwoSalts_AreBetweenBoth()
        {
            float Find(float calcium, float sodium) => new Bottle(Kilogram * 0.7f, new[] { (Molecules.CalciumIon, calcium),
                (Molecules.SodiumIon, sodium), (Molecules.Chloride, 2 * calcium + sodium) }).Mixture.GetBoilingPoint();

            var mixed = Find(1.4f, 2.1f);
            Assert.Greater(mixed, Find(0, 4.2f));
            Assert.Less(mixed, Find(2.8f, 0));
        }

        [Test]
        public void UnknownSalt_BoilsAsBefore()
        {
            var mixture = Create(Molecules.PotassiumIon, Molecules.Bromide, 1);
            Assert.AreEqual(100.9f, mixture.GetBoilingPoint() - Celsius, 0.2f);
        }

        // It loses water until the crystals begin to grow, and not in one go at a hundred degrees
        [Test]
        public void CalciumChloride_KeepsItsWaterAt130Degrees()
        {
            var bottle = new Bottle((Molecules.CalciumIon, 3), (Molecules.Chloride, 6)) { Temperature = 403.15f }.Wait(60);
            var grams = 3 * Molecules.CalciumChloride.GetMass();
            var water = bottle.Moles(Molecules.Water) * Molecules.Water.GetMass();
            //Note: it boils in steps, so it can lose a twentieth of the water too much
            Assert.AreEqual(51.5f, 100 * grams / (grams + water), 1.5f);
        }

        [Test]
        public void CalciumChloride_IsDryAt177Degrees()
        {
            var bottle = new Bottle(10, new[] { (Molecules.CalciumIon, 0.5f), (Molecules.Chloride, 1) }) { Temperature = 450 }.Wait(600);
            Assert.AreEqual(0.5f, bottle.Moles(Molecules.CalciumChloride), 0.005f);
        }

        // Steam tables, in atmospheres
        [TestCase(0, 0.00603f)]
        [TestCase(10, 0.01212f)]
        [TestCase(25, 0.03128f)]
        [TestCase(50, 0.1219f)]
        [TestCase(80, 0.4677f)]
        [TestCase(100, 1)]
        public void Water_HasTheVaporPressureOfSteamTables(float celsius, float expected)
        {
            Assert.AreEqual(expected, Molecules.Water.GetVaporPressure(celsius + Celsius), expected * 0.03f);
            Assert.AreEqual(celsius, Molecules.Water.GetBoilingPoint(expected) - Celsius, 0.6f);
        }

        [Test]
        public void TableSalt_BoilsDry()
        {
            var bottle = new Bottle(5, new[] { (Molecules.SodiumIon, 0.5f), (Molecules.Chloride, 0.5f) }) { Temperature = 390 }.Wait(600);
            Assert.Less(bottle.Moles(Molecules.Water), 1E-3f, string.Join(", ", bottle.Mixture.GetMolecules().Select(molecule => molecule.GetFullID())));
        }
    }
}
