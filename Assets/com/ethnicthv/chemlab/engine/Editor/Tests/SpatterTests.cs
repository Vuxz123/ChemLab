using com.ethnicthv.chemlab.engine.mixture;
using com.ethnicthv.chemlab.engine.molecule;
using NUnit.Framework;

namespace com.ethnicthv.chemlab.engine.tests
{
    public class SpatterTests
    {
        private static readonly Mixture Water = Mixture.Pure(Molecules.Water);
        private static readonly Mixture Acid = Mixture.Pure(Molecules.SulfuricAcid);

        [Test]
        public void WaterIntoAcid_Spatters()
        {
            Assert.Greater(Spatter.FindSteam(Water, 0.005f, Acid, 0.1f), 0.001f);
        }

        [Test]
        public void AcidIntoALotOfWater_StaysCalm()
        {
            Assert.AreEqual(0, Spatter.FindSteam(Acid, 0.005f, Water, 0.1f));
        }

        [Test]
        public void AcidIntoTooLittleWater_Spatters()
        {
            Assert.Greater(Spatter.FindSteam(Acid, 0.05f, Water, 0.05f), 0.01f);
        }

        [Test]
        public void WaterIntoHotGlycerol_Spatters()
        {
            var glycerol = Mixture.Pure(Molecules.Glycerol);
            Assert.AreEqual(0, Spatter.FindSteam(Water, 0.001f, glycerol, 0.1f));
            glycerol.SetTemperature(273.15f + 250);
            Assert.Greater(Spatter.FindSteam(Water, 0.001f, glycerol, 0.1f), 0.001f);
        }

        [Test]
        public void OrdinaryLiquids_StayCalmAndDoNotChange()
        {
            var acid = Mixture.Pure(Molecules.Proton);
            var before = acid.GetMoles(Molecules.Proton);
            Assert.AreEqual(0, Spatter.FindSteam(Water, 0.01f, acid, 0.1f));
            Assert.AreEqual(0, Spatter.FindSteam(acid, 0.01f, Mixture.Pure(Molecules.Hydroxide), 0.1f));
            Assert.AreEqual(0, Spatter.FindSteam(null, 0, Water, 1));
            Assert.AreEqual(before, acid.GetMoles(Molecules.Proton));
            Assert.AreEqual(298.15f, acid.GetTemperature());
        }
    }
}
