using System.Linq;
using com.ethnicthv.chemlab.engine.molecule;
using NUnit.Framework;

namespace com.ethnicthv.chemlab.engine.tests
{
    public class OxidizingAcidTests
    {
        private static Bottle InNitricAcid(Molecule metal, float moles, float acid, float water)
        {
            return new Bottle(water, new[] { (Molecules.NitricAcid, acid), (metal, moles) });
        }

        private static Bottle InSulfuricAcid(Molecule metal, float moles, float celsius, float water = 0)
        {
            return new Bottle(water, new[] { (Molecules.SulfuricAcid, 18f), (metal, moles) })
                { Temperature = 273.15f + celsius };
        }

        [Test]
        public void Copper_InDiluteNitricAcid_GivesNitricOxide()
        {
            var bottle = InNitricAcid(Molecules.Copper, 0.15f, 2, 50).Wait(600);

            Assert.IsFalse(bottle.Mixture.ContainMolecule(Molecules.Copper));
            Assert.AreEqual(0.15f, bottle.Moles(Molecules.Copper2Ion), 0.002f);
            //Note: 3 Cu + 8 HNO3 = 3 Cu(NO3)2 + 2 NO + 4 H2O
            Assert.AreEqual(0.1f, bottle.Gas(Molecules.NitricOxide), 0.01f);
            Assert.Less(bottle.Gas(Molecules.NitrogenDioxide), 0.02f);
            Assert.AreEqual(0, bottle.TotalCharge(), 0.005f);
        }

        [Test]
        public void Copper_InConcentratedNitricAcid_GivesNitrogenDioxide()
        {
            var bottle = InNitricAcid(Molecules.Copper, 0.15f, 15, 20).Wait(120);

            Assert.IsFalse(bottle.Mixture.ContainMolecule(Molecules.Copper));
            //Note: Cu + 4 HNO3 = Cu(NO3)2 + 2 NO2 + 2 H2O
            Assert.Greater(bottle.Gas(Molecules.NitrogenDioxide), 0.22f);
            Assert.Less(bottle.Gas(Molecules.NitricOxide), 0.03f);
        }

        [Test]
        public void CopperNitrate_StaysDissolvedInConcentratedAcid()
        {
            var bottle = InNitricAcid(Molecules.Copper, 0.3f, 15, 20).Wait(120);

            Assert.IsFalse(bottle.Mixture.GetMolecules().Any(molecule => molecule.IsSolid()));
            var color = bottle.Mixture.GetLiquidColor();
            Assert.Greater(color.b, color.r + 0.2f);
        }

        [Test]
        public void StrongerNitricAcid_GivesMoreNitrogenDioxide()
        {
            var shares = new[] { (2f, 50f), (5f, 43f), (9f, 34f), (15f, 20f) }.Select(acid =>
            {
                var bottle = InNitricAcid(Molecules.Copper, 0.05f, acid.Item1, acid.Item2).Wait(200);
                var dioxide = bottle.Gas(Molecules.NitrogenDioxide);
                return dioxide / (dioxide + bottle.Gas(Molecules.NitricOxide));
            }).ToArray();

            Assert.That(shares, Is.Ordered.Ascending);
            Assert.Less(shares[0], 0.1f);
            Assert.Greater(shares[3], 0.9f);
        }

        [Test]
        public void Silver_DissolvesInNitricAcid()
        {
            var bottle = InNitricAcid(Molecules.Silver, 0.1f, 8, 36).Wait(600);
            Assert.AreEqual(0.1f, bottle.Moles(Molecules.SilverIon), 0.002f);
        }

        [Test]
        public void Zinc_InNitricAcid_GivesNearlyNoHydrogen()
        {
            var bottle = InNitricAcid(Molecules.Zinc, 0.2f, 2, 50).Wait(300);

            Assert.AreEqual(0.2f, bottle.Moles(Molecules.ZincIon), 0.002f);
            Assert.Less(bottle.Gas(Molecules.Hydrogen), 0.01f);
        }

        [Test]
        public void Iron_InMuchNitricAcid_BecomesIron3()
        {
            var bottle = InNitricAcid(Molecules.Iron, 0.1f, 4, 45).Wait(900);
            Assert.AreEqual(0.1f, bottle.Moles(Molecules.Iron3Ion), 0.005f);
        }

        [Test]
        public void Copper_InNitrate_NeedsAnAcid()
        {
            var bottle = new Bottle((Molecules.Copper, 0.2f), (Molecules.PotassiumNitrate, 1)).Wait(60);
            Assert.AreEqual(0.2f, bottle.Moles(Molecules.Copper), 0.00001f);

            bottle.Mixture.AddMoles(Molecules.Proton, 1, out _);
            bottle.Mixture.AddMoles(Molecules.Chloride, 1, out _);
            bottle.WaitHours(2);
            Assert.Less(bottle.Moles(Molecules.Copper), 0.1f);
            Assert.Greater(bottle.Gas(Molecules.NitricOxide), 0.05f);
        }

        [TestCase(0)]
        [TestCase(2)]
        public void Copper_InHotConcentratedSulfuricAcid_GivesSulfurDioxide(float water)
        {
            var bottle = InSulfuricAcid(Molecules.Copper, 0.2f, 250, water).Wait(300);

            Assert.IsFalse(bottle.Mixture.ContainMolecule(Molecules.Copper));
            //Note: Cu + 2 H2SO4 = CuSO4 + SO2 + 2 H2O
            Assert.AreEqual(0.2f, bottle.Gas(Molecules.SulfurDioxide), 0.005f);
            Assert.AreEqual(0, bottle.Gas(Molecules.Hydrogen), 0.0001f);
            Assert.AreEqual(0, bottle.TotalCharge(), 0.005f);
        }

        [Test]
        public void Copper_InColdOrDiluteSulfuricAcid_Stays()
        {
            var cold = InSulfuricAcid(Molecules.Copper, 0.2f, 25).Wait(60);
            Assert.AreEqual(0.2f, cold.Moles(Molecules.Copper), 0.001f);

            var dilute = new Bottle(50, new[] { (Molecules.SulfuricAcid, 1.5f), (Molecules.Copper, 0.2f) })
                { Temperature = 363 }.Wait(60);
            Assert.AreEqual(0.2f, dilute.Moles(Molecules.Copper), 0.001f);
            Assert.AreEqual(0, dilute.Gas(Molecules.SulfurDioxide), 0.001f);
        }

        [Test]
        public void Zinc_InDiluteSulfuricAcid_GivesHydrogen()
        {
            var bottle = new Bottle(50, new[] { (Molecules.SulfuricAcid, 1.5f), (Molecules.Zinc, 0.2f) }).WaitHours(72);
            Assert.AreEqual(0.2f, bottle.Gas(Molecules.Hydrogen), 0.002f);
            Assert.AreEqual(0, bottle.Gas(Molecules.SulfurDioxide), 0.001f);
        }
    }
}
