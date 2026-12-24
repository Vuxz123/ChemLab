using com.ethnicthv.chemlab.engine.molecule;
using NUnit.Framework;

namespace com.ethnicthv.chemlab.engine.tests
{
    public class PassiveMetalTests
    {
        private static Molecule Aluminum => Bottle.Read("linear:Al");

        private static Bottle In(Molecule metal, Molecule acid, float moles, float water, float celsius = 25)
        {
            //Note: they get hot when they mix, so the metal comes later
            var bottle = new Bottle(water, new[] { (acid, moles) }) { Temperature = 273.15f + celsius }.Wait(1);
            bottle.Add(metal, 0.1f);
            return bottle;
        }

        [Test]
        public void IronAndAluminum_StayInColdConcentratedAcids()
        {
            foreach (var metal in new[] { Molecules.Iron, Aluminum })
            {
                Assert.AreEqual(0.1f, In(metal, Molecules.NitricAcid, 15, 20).Wait(60).Moles(metal), 0.002f);
                Assert.AreEqual(0.1f, In(metal, Molecules.SulfuricAcid, 18, 1).Wait(60).Moles(metal), 0.002f);
            }
        }

        [Test]
        public void Iron_DissolvesInHotOrDiluteAcids()
        {
            Assert.Less(In(Molecules.Iron, Molecules.NitricAcid, 2, 50).Wait(200).Moles(Molecules.Iron), 0.01f);
            Assert.Less(In(Molecules.Iron, Molecules.NitricAcid, 15, 20, 80).Wait(200).Moles(Molecules.Iron), 0.01f);
            Assert.Greater(In(Molecules.Iron, Molecules.SulfuricAcid, 18, 1, 250).Wait(200).Gas(Molecules.SulfurDioxide), 0.09f);
        }

        [Test]
        public void Aluminum_NeedsLongerThanZinc()
        {
            float After(Molecule metal, float hours) => new Bottle((metal, 0.1f), (Molecules.Proton, 2), (Molecules.Chloride, 2))
                .WaitHours(hours).Moles(metal);

            Assert.Greater(After(Aluminum, 2), After(Molecules.Zinc, 2));
            Assert.Less(After(Aluminum, 48), 0.005f);
        }

        [Test]
        public void Zinc_InConcentratedSulfuricAcid_GivesNoHydrogen()
        {
            var hot = In(Molecules.Zinc, Molecules.SulfuricAcid, 18, 1, 200).Wait(200);
            Assert.AreEqual(0.1f, hot.Gas(Molecules.SulfurDioxide), 0.005f);
            Assert.Less(hot.Gas(Molecules.Hydrogen), 0.003f);
            Assert.Less(In(Molecules.Zinc, Molecules.SulfuricAcid, 18, 1).Wait(60).Gas(Molecules.Hydrogen), 0.01f);
        }

        [Test]
        public void Zinc_InPureSulfuricAcid_MakesNoHydroxide()
        {
            var bottle = In(Molecules.Zinc, Molecules.SulfuricAcid, 18, 0).Wait(300);
            Assert.AreEqual(0, bottle.Moles(Molecules.Hydroxide));
            Assert.AreEqual(0, bottle.Moles(Bottle.Read("linear:Zn^2.HO^-1.HO^-1")));
            Assert.AreEqual(0, bottle.TotalCharge(), 0.001f);
        }

        [Test]
        public void SilverChloride_WithZinc_BecomesSilver()
        {
            var bottle = new Bottle((Molecules.SilverChloride, 0.2f), (Molecules.Zinc, 0.2f)).WaitHours(6);

            Assert.AreEqual(0.2f, bottle.Moles(Molecules.Silver), 0.005f);
            Assert.AreEqual(0.1f, bottle.Moles(Molecules.ZincIon), 0.003f);
            Assert.AreEqual(0.2f, bottle.Moles(Molecules.Chloride), 0.005f);
        }

        [Test]
        public void SilverChloride_WithSilver_Stays()
        {
            var bottle = new Bottle((Molecules.SilverChloride, 0.2f), (Molecules.Silver, 0.2f)).Wait(20);
            Assert.AreEqual(0.2f, bottle.Moles(Molecules.SilverChloride), 0.001f);
        }

        [Test]
        public void Sodium_HeatsTheWater()
        {
            var bottle = new Bottle((Molecules.Sodium, 0.5f)) { KeepsHeat = true };
            //Note: 184 kJ for each mole
            Assert.AreEqual(298.15f + 92 / 4.2f, bottle.Wait(30).Mixture.GetTemperature(), 2);
        }
    }
}
