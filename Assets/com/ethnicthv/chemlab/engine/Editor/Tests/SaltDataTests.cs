using System;
using com.ethnicthv.chemlab.engine.molecule;
using NUnit.Framework;

namespace com.ethnicthv.chemlab.engine.tests
{
    public class SaltDataTests
    {
        private static double Grams(string code, float celsius)
        {
            var salt = Bottle.Read("linear:" + code);
            return salt.GetSolubility(273.15 + celsius) * salt.GetMass() / 10;
        }

        [TestCase("K^1.Br^-1", 20, 65.3)]
        [TestCase("K^1.Br^-1", 80, 94.9)]
        [TestCase("Ni^2.O^-1N^1(=O)O^-1.O^-1N^1(=O)O^-1", 60, 158)]
        [TestCase("Li^1.Li^1.O^-1C(=O)O^-1", 100, 0.72)]
        [TestCase("Pb^2.I^-1.I^-1", 20, 0.076)]
        [TestCase("Ca^2.O^-1S(=O)(=O)O^-1", 40, 0.265)]
        [TestCase("N^1.N^1.O^-1S(=O)(=O)O^-1", 40, 81.2)]
        public void MeasuredSalt_DissolvesAsPublished(string code, float celsius, double grams)
        {
            Assert.AreEqual(grams, Grams(code, celsius), grams * 0.02);
        }

        //Note: the published heats, which are not in the game for these
        [TestCase("Ag^1.Ag^1.O^-1C(=O)O^-1", 42)]
        [TestCase("Pb^2.I^-1.I^-1", 63)]
        [TestCase("K^1.I^-1", 20)]
        [TestCase("Li^1.Cl^-1", -37)]
        [TestCase("Ni^2.Cl^-1.Cl^-1", -83)]
        public void HeatOfDissolving_IsEstimated(string code, double enthalpy)
        {
            Assert.AreEqual(enthalpy, Bottle.Read("linear:" + code).DissolutionEnthalpy, 30);
        }

        [Test]
        public void SodiumNitrate_CoolsTheWater()
        {
            Assert.AreEqual(20.5, Bottle.Read("linear:Na^1.O^-1N^1(=O)O^-1").DissolutionEnthalpy, 1);
        }

        [Test]
        public void ThinSaltWithoutMeasurements_ChangesWithTheTemperature()
        {
            var salt = Bottle.Read("linear:Mn^2.O^-1C(=O)O^-1");
            Assert.AreNotEqual(0, salt.DissolutionEnthalpy);
            Assert.Greater(Math.Abs(salt.GetSolubility(350) / salt.GetSolubility() - 1), 0.01);
        }
    }
}
