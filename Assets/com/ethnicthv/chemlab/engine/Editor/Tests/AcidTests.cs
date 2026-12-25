using System;
using System.Linq;
using com.ethnicthv.chemlab.engine.mixture;
using com.ethnicthv.chemlab.engine.molecule;
using NUnit.Framework;

namespace com.ethnicthv.chemlab.engine.tests
{
    public class AcidTests
    {
        private static double InWater(Bottle bottle, Molecule molecule)
        {
            return bottle.Mixture.GetMoles(molecule) * Molecules.Water.GetPureConcentration() / bottle.Mixture.GetMoles(Molecules.Water);
        }

        [Test]
        public void AceticAcid_HasTheRightAcidity()
        {
            var bottle = new Bottle((Molecules.AceticAcid, 1)).Wait(1);
            Assert.AreEqual(2.38, -Math.Log10(InWater(bottle, Molecules.Proton)), 0.03);
        }

        [Test]
        public void Buffer_HasTheAcidityOfItsAcid()
        {
            var bottle = new Bottle((Molecules.AceticAcid, 0.5f), (Molecules.Acetate, 0.5f), (Molecules.SodiumIon, 0.5f)).Wait(1);
            Assert.AreEqual(4.76, -Math.Log10(InWater(bottle, Molecules.Proton)), 0.03);
        }

        [Test]
        public void Acetate_MakesTheWaterBasic()
        {
            var bottle = new Bottle((Molecules.Acetate, 1), (Molecules.SodiumIon, 1)).Wait(1);
            Assert.AreEqual(4.62, -Math.Log10(InWater(bottle, Molecules.Hydroxide)), 0.05);
        }

        [Test]
        public void SaltOfAStrongAcid_StaysNeutral()
        {
            var bottle = new Bottle((Molecules.SodiumChloride, 1), (Molecules.PotassiumNitrate, 1)).Wait(20);
            Assert.IsFalse(bottle.Mixture.ContainMolecule(Molecules.Hydroxide));
            Assert.IsFalse(bottle.Mixture.ContainMolecule(Molecules.Proton));
        }

        [Test]
        public void WeakAcid_IsNeutralizedAtOnce()
        {
            var bottle = new Bottle((Molecules.AceticAcid, 1), (Molecules.SodiumIon, 0.7f), (Molecules.Hydroxide, 0.7f)).Wait(1);
            Assert.AreEqual(0.7f, bottle.Moles(Molecules.Acetate), 0.002f);
            Assert.Less(bottle.Moles(Molecules.Hydroxide), 0.001f);
        }

        [Test]
        public void Ammonium_WithABase_GivesAmmonia()
        {
            var bottle = new Bottle((Molecules.Ammonium, 0.5f), (Molecules.Chloride, 0.5f), (Molecules.SodiumIon, 1), (Molecules.Hydroxide, 1)).Wait(5);
            Assert.AreEqual(0.5f, bottle.Moles(Molecules.Ammonia), 0.005f);
        }

        [TestCase("linear:Cu^2.HO^-1.HO^-1", 0.05f)]
        [TestCase("linear:Mg^2.HO^-1.HO^-1", 0.05f)]
        [TestCase("linear:Cu^2.O^-2", 0.05f)]
        public void WeakAcid_DissolvesASolidBase(string code, float moles)
        {
            var solid = Bottle.Read(code);
            var bottle = new Bottle((solid, moles), (Molecules.AceticAcid, 1)).Wait(20);
            Assert.Less(bottle.Moles(solid), 0.0005f);
            Assert.AreEqual(2 * moles, bottle.Moles(Molecules.Acetate), 0.01f);
            Assert.AreEqual(0, bottle.TotalCharge(), 0.001f);
        }

        [Test]
        public void WeakAcid_DoesNotDissolveIronHydroxide()
        {
            var bottle = new Bottle((Molecules.IronTrihydroxide, 0.05f), (Molecules.AceticAcid, 0.1f)).Wait(20);
            Assert.Greater(bottle.Moles(Molecules.IronTrihydroxide), 0.04f);
        }

        //Note: the published values of water, and of ammonium
        [TestCase(273.15f, 14.94f, 10.08f)]
        [TestCase(298.15f, 14, 9.25f)]
        [TestCase(323.15f, 13.26f, 8.54f)]
        public void Constants_ChangeWithTheTemperature(float temperature, float water, float ammonium)
        {
            Assert.AreEqual(water, -Math.Log10(Mixture.GetWaterProduct(temperature)), 0.05);
            var pair = reaction.AcidPair.All.First(acid => acid.Acid == Molecules.Ammonium);
            Assert.AreEqual(ammonium, -Math.Log10(pair.GetConstant(temperature)), 0.05);
        }

        [Test]
        public void HotWater_IsNeutralAtALowerPH()
        {
            var mixture = Mixture.Pure(Molecules.Water);
            mixture.SetTemperature(363.15f);
            Assert.IsTrue(mixture.TryGetPH(out var ph));
            Assert.AreEqual(6.2f, ph, 0.1f);
        }

        [Test]
        public void Acids_ComeToRest()
        {
            foreach (var acid in new[] { Molecules.HydrochloricAcid, Molecules.NitricAcid, Molecules.SulfuricAcid, Molecules.AceticAcid })
            {
                var bottle = new Bottle((acid, 2)).Wait(5);
                Assert.IsTrue(bottle.Mixture.IsAtEquilibrium(), acid.GetFullID());
                Assert.AreEqual(0, bottle.TotalCharge(), 0.001f);
            }
        }

        [Test]
        public void SulfuricAcid_HeatsTheWater()
        {
            var bottle = new Bottle((Molecules.SulfuricAcid, 1)) { KeepsHeat = true };
            Assert.AreEqual(298.15 + 18, bottle.Wait(5).Mixture.GetTemperature(), 3);
        }

        [Test]
        public void PureAcid_KeepsItsMolecules()
        {
            var bottle = new Bottle(0, new[] { (Molecules.SulfuricAcid, 18f) }).Wait(5);
            Assert.AreEqual(18, bottle.Moles(Molecules.SulfuricAcid));

            var withLittleWater = new Bottle(1, new[] { (Molecules.SulfuricAcid, 17f) }).Wait(5);
            Assert.Greater(withLittleWater.Moles(Molecules.SulfuricAcid), 15.5f);
        }

        [Test]
        public void HotAcid_LosesItsWaterAndIsWholeAgain()
        {
            var bottle = new Bottle(5, new[] { (Molecules.SulfuricAcid, 2f) }).Wait(5);
            //Note: at 390 kelvins it keeps its water, as acid of 68 parts boils only at 433
            bottle.Temperature = 595;
            bottle.Mixture.DisturbEquilibrium();
            bottle.Wait(20);
            Assert.Greater(bottle.Moles(Molecules.SulfuricAcid), 1.6f);
            Assert.Less(bottle.Moles(Molecules.Water), 0.5f);
        }

        [Test]
        public void Vinegar_DissolvesMarbleInAFewMinutes()
        {
            var bottle = new Bottle(50, new[] { (Molecules.AceticAcid, 1f), (Molecules.CalciumCarbonate, 0.05f) }).Wait(600);
            Assert.AreEqual(0.05f, bottle.All(Molecules.CarbonDioxide), 0.003f);
        }
    }
}
