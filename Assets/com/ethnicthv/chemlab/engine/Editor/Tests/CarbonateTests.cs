using com.ethnicthv.chemlab.engine.molecule;
using NUnit.Framework;

namespace com.ethnicthv.chemlab.engine.tests
{
    public class CarbonateTests
    {
        [Test]
        public void CalciumCarbonate_InAcid_GivesCarbonDioxide()
        {
            var bottle = new Bottle((Molecules.CalciumCarbonate, 0.5f), (Molecules.Proton, 2), (Molecules.Chloride, 2)).Wait(200);

            Assert.AreEqual(0.5f, bottle.All(Molecules.CarbonDioxide), 0.005f);
            Assert.Greater(bottle.Gas(Molecules.CarbonDioxide), 0.45f);
            Assert.AreEqual(0.5f, bottle.Moles(Molecules.CalciumIon), 0.005f);
            Assert.AreEqual(1, bottle.Moles(Molecules.Proton), 0.01f);
            Assert.AreEqual(0, bottle.TotalCharge(), 0.005f);
        }

        [Test]
        public void TooLittleAcid_LeavesTheRest()
        {
            var bottle = new Bottle((Molecules.CalciumCarbonate, 0.5f), (Molecules.Proton, 0.4f), (Molecules.Chloride, 0.4f)).Wait(900);
            Assert.AreEqual(0.3f, bottle.Moles(Molecules.CalciumCarbonate), 0.005f);
            Assert.AreEqual(0.2f, bottle.All(Molecules.CarbonDioxide), 0.005f);
        }

        [Test]
        public void SodiumCarbonate_ReactsMuchFasterThanMarble()
        {
            float After(Molecule salt, float seconds) => new Bottle((salt, 0.3f), (Molecules.Proton, 1), (Molecules.Chloride, 1)).Wait(seconds)
                .All(Molecules.CarbonDioxide);

            Assert.AreEqual(0.3f, After(Molecules.SodiumCarbonate, 2), 0.01f);
            Assert.Greater(After(Molecules.CalciumCarbonate, 0.5f), 0.01f);
            Assert.Less(After(Molecules.CalciumCarbonate, 0.5f), 0.15f);
        }

        [Test]
        public void CarbonateWithoutAcid_Stays()
        {
            var bottle = new Bottle((Molecules.CalciumCarbonate, 0.5f), (Molecules.SodiumCarbonate, 0.2f)).Wait(60);
            Assert.AreEqual(0, bottle.Gas(Molecules.CarbonDioxide));
        }

        [Test]
        public void HalfOfTheAcid_MakesBakingSoda()
        {
            var bottle = new Bottle((Molecules.SodiumIon, 1), (Molecules.Carbonate, 0.5f), (Molecules.Proton, 0.5f), (Molecules.Chloride, 0.5f)).Wait(60);

            Assert.AreEqual(0.5f, bottle.Moles(Molecules.Hydrogencarbonate), 0.02f);
            Assert.Less(bottle.Gas(Molecules.CarbonDioxide), 0.01f);

            bottle.Add(Molecules.AceticAcid, 1);
            bottle.Wait(20);
            Assert.AreEqual(0.5f, bottle.All(Molecules.CarbonDioxide), 0.01f);
        }

        [Test]
        public void Hydrogencarbonate_IsNotAnOrganicAcid()
        {
            Assert.IsEmpty(Molecules.Hydrogencarbonate.GetGroups());
        }

        [Test]
        public void UnknownCarbonate_ReactsToo()
        {
            var salt = Bottle.Read("linear:Mg^2.O^-1C(=O)O^-1");
            var bottle = new Bottle((salt, 0.2f), (Molecules.Proton, 1), (Molecules.Chloride, 1)).Wait(200);
            Assert.AreEqual(0.2f, bottle.All(Molecules.CarbonDioxide), 0.003f);
        }

        [Test]
        public void AceticAcid_DissolvesCalciumCarbonate()
        {
            var bottle = new Bottle(45, new[] { (Molecules.AceticAcid, 3f), (Molecules.CalciumCarbonate, 0.1f) }).Wait(60);
            Assert.Greater(bottle.Gas(Molecules.CarbonDioxide), 0.001f);
        }
    }
}
