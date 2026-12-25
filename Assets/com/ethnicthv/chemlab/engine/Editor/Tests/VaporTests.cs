using System.Collections.Generic;
using com.ethnicthv.chemlab.engine.mixture;
using com.ethnicthv.chemlab.engine.molecule;
using NUnit.Framework;

namespace com.ethnicthv.chemlab.engine.tests
{
    public class VaporTests
    {
        private const float Celsius = 273.15f;

        private static Bottle Dry(float hours, float stirring, params (Molecule, float)[] content)
        {
            var bottle = new Bottle(0, content) { Stirring = stirring };
            for (var i = 0; i < hours; i++)
            {
                //Note: a glass with straight walls, 5 cm deep at first
                bottle.Mixture.LoseGas(3600, depth: 5 * bottle.Volume);
                bottle.Wait(1, 1);
            }

            return bottle;
        }

        // An open vessel loses some millimeters of water in a day, and each liquid as fast as its vapor pressure says
        [Test]
        public void Water_DriesSomeMillimetersInADay()
        {
            var part = 1 - Dry(24, 0, (Molecules.Water, 55)).Moles(Molecules.Water) / 55;
            TestContext.WriteLine(part * 50 + " mm");
            Assert.That(part * 50, Is.InRange(3, 7));
        }

        [Test]
        public void ShortTicks_DryAsMuchAsLongOnes()
        {
            float Lost(float step)
            {
                var bottle = new Bottle(55, new (Molecule, float)[0]);
                for (var i = 0; i < 600 / step; i++)
                {
                    bottle.Mixture.LoseGas(step);
                    bottle.Wait(step, step);
                }

                return 55 - bottle.Moles(Molecules.Water);
            }

            Assert.AreEqual(Lost(60), Lost(0.05f), Lost(60) * 0.05f);
        }

        [Test]
        public void DriedOutVessel_KeepsOnlyTheSalt()
        {
            var bottle = Dry(24 * 15, 1, (Molecules.Water, 55), (Molecules.SodiumChloride, 1));
            Assert.AreEqual(1, bottle.Moles(Molecules.SodiumChloride), 0.01f);
            Assert.AreEqual(0, bottle.Moles(Molecules.Water), 0.001f);
            Assert.AreEqual(1 / Molecules.SodiumChloride.GetPureConcentration(), bottle.Volume, 0.002f);

            var empty = Dry(24 * 5, 0, (Molecules.Ethanol, 17));
            Assert.AreEqual(0, empty.Volume);
            Assert.IsFalse(float.IsNaN(empty.Mixture.GetTemperature()));
        }

        [Test]
        public void Ethanol_DriesFasterThanWater()
        {
            var ethanol = 1 - Dry(24, 0, (Molecules.Ethanol, 17)).Moles(Molecules.Ethanol) / 17;
            Assert.Greater(ethanol, 1 - Dry(24, 0, (Molecules.Water, 55)).Moles(Molecules.Water) / 55 + 0.1f);
        }

        [Test]
        public void Salt_HoldsTheWaterBack()
        {
            float Lost(float salt)
            {
                var mixture = new Bottle(50, new[] { (Molecules.SodiumIon, salt), (Molecules.Chloride, salt) }).Mixture;
                var lost = 0f;
                mixture.LoseGas(60, (molecule, moles) => lost += molecule == Molecules.Water ? moles : 0);
                return lost;
            }

            //Note: the law of Raoult, with every ion as a particle
            Assert.AreEqual(50 / 60f, Lost(5) / Lost(1E-6f), 0.001f);
        }

        [Test]
        public void Vapor_TakesHeatWithIt()
        {
            var ethanol = new Bottle(0, new[] { (Molecules.Ethanol, 17f) }) { KeepsHeat = true };
            for (var i = 0; i < 6; i++)
            {
                ethanol.Mixture.LoseGas(600);
                ethanol.Wait(1, 1);
            }

            Assert.Less(ethanol.Mixture.GetTemperature(), 298.15f - 5);
        }

        [Test]
        public void ClosedVessel_KeepsMoreOfIt()
        {
            float Lost(float pressure)
            {
                var bottle = new Bottle(0, new[] { (Molecules.Ethanol, 17f) });
                bottle.Mixture.Pressure = pressure;
                bottle.Mixture.LoseGas(3600);
                return 17 - bottle.Mixture.GetMoles(Molecules.Ethanol);
            }

            Assert.Less(Lost(3), Lost(1) * 0.5f);
        }

        // Measured flash points: https://www.engineeringtoolbox.com/flash-point-fuels-d_937.html
        [TestCase("benzene", -11.1f)]
        [TestCase("toluene", 4.4f)]
        [TestCase("ethanol", 17.2f)]
        [TestCase("methanol", 11.1f)]
        [TestCase("acetone", -17.8f)]
        [TestCase("aniline", 70)]
        [TestCase("isopropanol", 12.2f)]
        [TestCase("acetaldehyde", -37.8f)]
        [TestCase("hexane", -21.7f)]
        public void FlashPoint_IsNearTheMeasuredOne(string id, float expected)
        {
            Assert.AreEqual(expected, GasDanger.GetFlashPoint(Molecule.GetMolecule(id)) - Celsius, 6);
        }

        [Test]
        public void WaterAndChloroform_DoNotBurn()
        {
            Assert.AreEqual(float.MaxValue, GasDanger.GetFlashPoint(Molecules.Water));
            Assert.AreEqual(float.MaxValue, GasDanger.GetFlashPoint(Molecules.Chloroform));
            Assert.AreEqual(0, GasDanger.GetBurnable(Air((Molecules.Chloroform, 0.1f)), 298.15));
        }

        [Test]
        public void MixedGases_BurnTogether()
        {
            //Note: half of each limit
            var gas = Air((Molecules.Hydrogen, 0.021f), (Molecules.CarbonMonoxide, 0.061f));
            Assert.IsTrue(GasDanger.CanBurn(gas, 298.15));
            Assert.AreEqual(0.021 / 0.04 + 0.061 / 0.12, GasDanger.GetBurnable(gas, 298.15), 0.001);
            Assert.IsFalse(GasDanger.CanBurn(Air((Molecules.Hydrogen, 0.021f)), 298.15));
            Assert.IsFalse(GasDanger.CanBurn(Air((Molecules.Hydrogen, 0.9f)), 298.15), "too little air");
        }

        [Test]
        public void UnknownMolecule_IsEstimatedWithTheRuleOfJones()
        {
            //Note: 2.1 in a hundred for 1-propanol, a handbook value that was not looked up again
            Assert.AreEqual(1, GasDanger.GetBurnable(Air((Molecules.Propanol, 0.021f)), 298.15), 0.25);
        }

        // The rest is air. In parts of 1
        private static Dictionary<Molecule, float> Air(params (Molecule Molecule, float Part)[] gases)
        {
            var air = new Dictionary<Molecule, float>();
            foreach (var (molecule, part) in gases) air[molecule] = part / (0.0820574f * 298.15f);
            return air;
        }

        [Test]
        public void Chlorine_HarmsAtTheLimitOfNiosh()
        {
            //Note: 10 parts of a million at 25 degrees
            var moles = 10E-6f / (0.0820574f * 298.15f);
            var harm = GasDanger.GetHarm(new Dictionary<Molecule, float> { { Molecules.Chlorine, moles }, { Molecules.Nitrogen, 0.04f } },
                298.15, out var worst);
            Assert.AreEqual(1, harm, 0.01);
            Assert.AreSame(Molecules.Chlorine, worst);
            Assert.AreEqual(20, GasDanger.GetDailyHarm(new Dictionary<Molecule, float> { { Molecules.Chlorine, moles } }, 298.15, out _), 0.1);
        }

        [Test]
        public void Air_IsHarmless()
        {
            var air = new Dictionary<Molecule, float> { { Molecules.Nitrogen, 0.032f }, { Molecules.Oxygen, 0.0086f } };
            Assert.AreEqual(0, GasDanger.GetHarm(air, 298.15, out var worst));
            Assert.IsNull(worst);
        }

        [Test]
        public void Vapor_IsTakenOut()
        {
            var bottle = new Bottle(0, new[] { (Molecules.Ethanol, 17f) });
            var taken = 0f;
            bottle.Mixture.LoseGas(60, (molecule, moles) => taken += moles);
            Assert.Greater(taken, 0);
            Assert.AreEqual(17 - bottle.Mixture.GetMoles(Molecules.Ethanol), taken, 1E-5f);
        }
    }
}
