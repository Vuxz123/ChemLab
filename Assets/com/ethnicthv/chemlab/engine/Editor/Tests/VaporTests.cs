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

            // 5.55 moles in a kilogram of water, table 16 of https://srd.nist.gov/jpcrdreprint/1.3253108.pdf
            Assert.AreEqual(0.781f, Lost(5) / Lost(1E-6f), 0.001f);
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

        // In atmospheres
        private static float GetPressure(Mixture mixture, Molecule molecule)
        {
            return mixture.GetVapor().GetValueOrDefault(molecule) * 0.0820574f * mixture.GetTemperature();
        }

        [Test]
        public void OilOnWater_GivesAsMuchVaporAsAlone()
        {
            var pure = GetPressure(Mixture.Pure(Molecules.Benzene), Molecules.Benzene);
            var layers = new Bottle(50, new[] { (Molecules.Benzene, 1.1f) }).Mixture;
            Assert.AreEqual(pure, GetPressure(layers, Molecules.Benzene), pure * 0.05f);
            Assert.AreEqual(0, GetPressure(layers, Molecules.Water), "the oil covers it");

            var chloroform = new Bottle(50, new[] { (Molecules.Chloroform, 1.1f) }).Mixture;
            Assert.Greater(GetPressure(chloroform, Molecules.Water), 0.02f, "the oil is below");
        }

        // It has the same pressure as the layer that it would just make
        [Test]
        public void WaterFullOfBenzene_SmellsAsBenzene()
        {
            var pure = GetPressure(Mixture.Pure(Molecules.Benzene), Molecules.Benzene);
            Assert.That(GetPressure(new Bottle((Molecules.Benzene, 0.0227f)).Mixture, Molecules.Benzene) / pure, Is.InRange(0.6f, 1));
        }

        [Test]
        public void Spirit_BurnsWhenItIsWarm()
        {
            // 40 parts of a hundred of the volume
            var spirit = new Bottle(33.3f, new[] { (Molecules.Ethanol, 6.85f) }).Mixture;
            double Burnable(float celsius)
            {
                spirit.SetTemperature(celsius + Celsius);
                return GasDanger.GetBurnable(spirit.GetVapor(), celsius + Celsius);
            }

            TestContext.WriteLine("at 25: " + Burnable(25));
            Assert.Less(Burnable(15), 1);
            Assert.Greater(Burnable(35), 1);
            Assert.Greater(GasDanger.GetBurnable(Mixture.Pure(Molecules.Benzene).GetVapor(), 298.15), 1);
        }

        // Published in torr: https://ordspub.epa.gov/ords/guideme_ext/guideme_ext/guideme/file/hydrochloric%20acid.pdf
        [TestCase(6, 20, 0.0903f)]
        [TestCase(12, 20, 11.75f)]
        [TestCase(12, 40, 44.1f)]
        [TestCase(15.88f, 20, 114.8f)]
        [TestCase(15.88f, 30, 201.4f)]
        public void HydrochloricAcid_FumesAsMeasured(float molality, float celsius, float torr)
        {
            var moles = molality * 50 * Molecules.Water.GetMass() / 1000;
            var acid = new Bottle(50, new[] { (Molecules.Proton, moles), (Molecules.Chloride, moles) }).Mixture;
            acid.SetTemperature(celsius + Celsius);
            Assert.AreEqual(torr, GetPressure(acid, Molecules.HydrochloricAcid) * 760, torr * 0.1f);
        }

        [Test]
        public void FumingAcid_GetsThinnerAndStaysNeutral()
        {
            var bottle = new Bottle(35, new[] { (Molecules.Proton, 12f), (Molecules.Chloride, 12f) });
            var taken = 0f;
            bottle.Mixture.LoseGas(600, (molecule, moles) => taken += molecule == Molecules.HydrochloricAcid ? moles : 0);
            Assert.Greater(taken, 0.01f);
            Assert.AreEqual(12 - taken, bottle.Mixture.GetMoles(Molecules.Chloride), 1E-4f);
            Assert.AreEqual(0, bottle.TotalCharge(), 1E-4f);
            Assert.Greater(GasDanger.GetHarm(bottle.Mixture.GetVapor(), 298.15, out var worst), 100);
            Assert.AreSame(Molecules.HydrochloricAcid, worst);
            Assert.IsFalse(new Bottle((Molecules.Proton, 0.5f), (Molecules.Chloride, 0.5f)).Mixture.GetVapor().ContainsKey(Molecules.HydrochloricAcid));
        }

        [Test]
        public void DissolvedGas_IsInTheVapor()
        {
            var ammonia = new Bottle((Molecules.Ammonia, 5)).Mixture;
            Assert.That(GetPressure(ammonia, Molecules.Ammonia), Is.InRange(0.03f, 0.2f));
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
