using System.Linq;
using com.ethnicthv.chemlab.engine.mixture;
using com.ethnicthv.chemlab.engine.molecule;
using NUnit.Framework;

namespace com.ethnicthv.chemlab.engine.tests
{
    public class SolubilityTemperatureTests
    {
        /// <summary> The dissolved grams for 100 ml of water, once nothing changes anymore </summary>
        private static float GetDissolvedGrams(Molecule salt, float celsius, float moles)
        {
            var bottle = new Bottle((salt, moles)) { Temperature = 273.15f + celsius }.Wait(60);
            Assert.Greater(bottle.Moles(salt), 0, "Everything is dissolved");
            var water = bottle.Moles(Molecules.Water) / Molecules.Water.GetPureConcentration();
            return (moles - bottle.Moles(salt)) * salt.GetMass() / water / 10;
        }

        [TestCase(0, 13.3f)]
        [TestCase(25, 38.3f)]
        [TestCase(40, 63.9f)]
        [TestCase(60, 110)]
        [TestCase(80, 169)]
        public void PotassiumNitrate_DissolvesMuchBetterWhenHot(float celsius, float grams)
        {
            Assert.AreEqual(grams, GetDissolvedGrams(Molecules.PotassiumNitrate, celsius, 25), grams * 0.05f);
        }

        [Test]
        public void SodiumChloride_NearlyDoesNotChange()
        {
            Assert.AreEqual(35.65f, GetDissolvedGrams(Molecules.SodiumChloride, 0, 9), 0.4f);
            Assert.AreEqual(38, GetDissolvedGrams(Molecules.SodiumChloride, 80, 9), 0.4f);
        }

        //Note: its crystal takes up water, so the heat of the dry salt would tell the opposite
        [Test]
        public void CopperSulfate_DissolvesBetterWhenHot()
        {
            Assert.AreEqual(14.8f, GetDissolvedGrams(Molecules.CopperSulfate, 0, 6), 0.5f);
            Assert.AreEqual(39.5f, GetDissolvedGrams(Molecules.CopperSulfate, 60, 6), 1);
        }

        [Test]
        public void SodiumCarbonate_DissolvesBestAt40Degrees()
        {
            var best = GetDissolvedGrams(Molecules.SodiumCarbonate, 40, 6);
            Assert.Greater(best, GetDissolvedGrams(Molecules.SodiumCarbonate, 20, 6) + 10);
            Assert.Greater(best, GetDissolvedGrams(Molecules.SodiumCarbonate, 90, 6) + 1);
        }

        //Note: only from the published energies
        [Test]
        public void LimeWater_DissolvesWorseWhenHot()
        {
            var lime = Bottle.Read("linear:Ca^2.O^-1.O^-1");
            Assert.AreEqual(0.55, lime.GetSolubility(353.15) / lime.GetSolubility(293.15), 0.15);
        }

        [Test]
        public void SilverChloride_DissolvesBetterWhenHot()
        {
            //Note: 1.9 mg for a liter at 25 degrees and 21 mg at 100. The heat changes a little too, so it is only about right
            Assert.AreEqual(11, Molecules.SilverChloride.GetSolubility(373.15) / Molecules.SilverChloride.GetSolubility(298.15), 4);
        }

        [Test]
        public void SolubleSaltWithoutMeasurements_DoesNotChange()
        {
            var salt = Bottle.Read("linear:Cs^1.OC(=O)O^-1");
            Assert.AreEqual(salt.GetSolubility(), salt.GetSolubility(350), 1E-9);
        }

        [Test]
        public void HotSolution_MakesCrystalsWhenItCools()
        {
            var bottle = new Bottle((Molecules.PotassiumNitrate, 8)) { Temperature = 343.15f }.Wait(60);
            Assert.IsFalse(bottle.Mixture.ContainMolecule(Molecules.PotassiumNitrate));

            bottle.Temperature = 283.15f;
            bottle.Mixture.DisturbEquilibrium();
            bottle.Wait(60);
            Assert.Greater(bottle.Moles(Molecules.PotassiumNitrate), 5);
            Assert.AreEqual(8, bottle.Moles(Molecules.PotassiumNitrate) + bottle.Moles(Molecules.Nitrate), 0.01f);

            bottle.Temperature = 343.15f;
            bottle.Mixture.DisturbEquilibrium();
            bottle.Wait(60);
            Assert.IsFalse(bottle.Mixture.ContainMolecule(Molecules.PotassiumNitrate));
        }

        private static float GetWarming(params (Molecule, float)[] content)
        {
            var bottle = new Bottle(content) { KeepsHeat = true };
            var before = bottle.Mixture.GetTemperature();
            return bottle.Wait(120).Mixture.GetTemperature() - before;
        }

        //Note: a mole in a liter of water, which takes about 4.2 kJ for each degree
        [TestCase("Na^1.O^-1", 44.5f)]
        [TestCase("Ca^2.Cl^-1.Cl^-1", 81.3f)]
        [TestCase("Na^1.Cl^-1", -3.9f)]
        [TestCase("K^1.O^-1N^1(=O)O^-1", -34.9f)]
        [TestCase("N^1.O^-1N^1(=O)O^-1", -25.7f)]
        [TestCase("Ag^1.O^-1N^1(=O)O^-1", -22.6f)]
        public void Dissolving_GivesOrTakesTheKnownHeat(string code, float heat)
        {
            Assert.AreEqual(heat / 4.2f, GetWarming((Bottle.Read("linear:" + code), 1)), 0.1f * System.Math.Abs(heat) / 4.2f + 0.2f);
        }

        [Test]
        public void Crystals_GiveTheirHeatBack()
        {
            Assert.AreEqual(65.5f * 0.5f / 4.2f, GetWarming((Molecules.SilverIon, 0.5f), (Molecules.Nitrate, 0.5f),
                (Molecules.SodiumIon, 0.5f), (Molecules.Chloride, 0.5f)), 0.8f);
        }

        [Test]
        public void AcidAndBase_GiveHeat()
        {
            Assert.AreEqual(55.8f / 4.2f, GetWarming((Molecules.Proton, 1), (Molecules.Chloride, 1), (Molecules.SodiumIon, 1),
                (Molecules.Hydroxide, 1)), 1);
            Assert.Greater(GetWarming((Molecules.CopperHydroxide, 0.3f), (Molecules.Proton, 1), (Molecules.Chloride, 1)), 2);
        }

        [Test]
        public void BoilingDry_DoesNotFreezeTheSalt()
        {
            //Note: sodium hydroxide keeps some water at 450 kelvins, see HeldWaterTests
            foreach (var salt in new[] { Molecules.CalciumChloride, Molecules.PotassiumNitrate })
            {
                var bottle = new Bottle(20, new[] { (salt, 1f) }) { KeepsHeat = true };
                var coldest = float.MaxValue;
                //Note: the heat is for a liter, so the last drops get very little of it. It is so much that the crystals grow too slowly,
                // so calcium chloride gets far too hot before it is dry
                for (var i = 0; i < 800 && bottle.Mixture.GetTemperature() < 600; i++)
                {
                    bottle.Mixture.Heat(100000);
                    bottle.Wait(0.05f);
                    if (i > 20) coldest = System.Math.Min(coldest, bottle.Mixture.GetTemperature());
                }

                bottle.Wait(20);
                Assert.Greater(coldest, 290, salt.GetFullID());
                Assert.AreEqual(1, bottle.Moles(salt), 0.01f, salt.GetFullID());
                Assert.IsFalse(bottle.Mixture.GetMolecules().Any(molecule => molecule.IsIon()), salt.GetFullID());
            }
        }
    }
}
