using System;
using System.Linq;
using com.ethnicthv.chemlab.engine.mixture;
using com.ethnicthv.chemlab.engine.molecule;
using NUnit.Framework;

namespace com.ethnicthv.chemlab.engine.tests
{
    public class ComplexTests
    {
        private static Bottle CopperSulfate(params (Molecule, float)[] others)
        {
            return new Bottle(others.Concat(new[] { (Molecules.Copper2Ion, 0.1f), (Molecules.Sulfate, 0.1f) }).ToArray());
        }

        private static Bottle SilverChloride(float ammonia)
        {
            return new Bottle((Molecules.SilverChloride, 0.05f), (Molecules.Ammonia, ammonia));
        }

        [Test]
        public void Copper_WithMuchAmmonia_IsDeepBlueWithoutASolid()
        {
            var bottle = CopperSulfate((Molecules.Ammonia, 2)).Wait(30);

            Assert.AreEqual(0.1f, bottle.Moles(Molecules.TetraamminecopperIon), 0.001f);
            Assert.Less(bottle.Moles(Molecules.CopperHydroxide), 0.001f);
            var (deep, pale) = (bottle.Mixture.GetLiquidColor(), CopperSulfate().Wait(1).Mixture.GetLiquidColor());
            Assert.Less(deep.g, pale.g - 0.3f);
            Assert.Greater(deep.b, deep.g + 0.25f);
            Assert.Greater(deep.b, deep.r + 0.25f);
        }

        [Test]
        public void Copper_WithLittleAmmonia_GivesTheHydroxide_AndMoreDissolvesIt()
        {
            var bottle = CopperSulfate((Molecules.Ammonia, 0.15f)).Wait(60);
            Assert.Greater(bottle.Moles(Molecules.CopperHydroxide), 0.05f);
            Assert.Less(bottle.Moles(Molecules.TetraamminecopperIon), 0.01f);

            bottle.Add(Molecules.Ammonia, 2);
            bottle.Wait(60);
            Assert.Less(bottle.Moles(Molecules.CopperHydroxide), 0.001f);
            Assert.AreEqual(0.1f, bottle.Moles(Molecules.TetraamminecopperIon), 0.002f);
        }

        [Test]
        public void SilverChloride_DissolvesInAmmonia_AsMuchAsItsConstantsTell()
        {
            Assert.Less(SilverChloride(2).Wait(120).Moles(Molecules.SilverChloride), 0.0001f);

            var bottle = SilverChloride(0.5f).Wait(120);
            var water = bottle.Mixture.GetMoles(Molecules.Water) / Molecules.Water.GetPureConcentration();
            var complex = bottle.Mixture.GetMoles(Molecules.DiamminesilverIon) / water;
            var chloride = bottle.Mixture.GetMoles(Molecules.Chloride) / water;
            var ammonia = bottle.Mixture.GetMoles(Molecules.Ammonia) / water;
            Assert.Greater(bottle.Moles(Molecules.SilverChloride), 0.01f);
            Assert.AreEqual(1.8E-10 * 1.7E7, complex * chloride / (ammonia * ammonia), 3E-4);
        }

        [Test]
        public void SilverBromide_HardlyDissolvesInAmmonia()
        {
            var bottle = new Bottle((Molecules.SilverBromide, 0.05f), (Molecules.Ammonia, 1)).Wait(120);
            Assert.AreEqual(0.003f, bottle.Moles(Molecules.DiamminesilverIon), 0.0005f);
        }

        [Test]
        public void SilverIodide_DoesNotDissolveInAmmonia()
        {
            var iodide = Bottle.Read("linear:Ag^1.I^-1");
            var bottle = new Bottle((iodide, 0.05f), (Molecules.Ammonia, 1)).Wait(60);
            Assert.Less(bottle.Moles(Molecules.DiamminesilverIon), 0.0005f);
        }

        [Test]
        public void AcidInASilverComplex_GivesTheChlorideBack()
        {
            var bottle = SilverChloride(2).Wait(120);
            Assert.Less(bottle.Moles(Molecules.SilverChloride), 0.0001f);

            bottle.Add(Molecules.Proton, 2.2f);
            bottle.Add(Molecules.Nitrate, 2.2f);
            bottle.Wait(20);
            Assert.AreEqual(0.05f, bottle.Moles(Molecules.SilverChloride), 0.001f);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void Acid_BreaksTheCopperComplex(bool isStrong)
        {
            var bottle = CopperSulfate((Molecules.Ammonia, 0.6f)).Wait(30);
            if (isStrong)
            {
                bottle.Add(Molecules.Proton, 1);
                bottle.Add(Molecules.Chloride, 1);
            }
            else bottle.Add(Molecules.AceticAcid, 1);

            bottle.Wait(10);
            Assert.Less(bottle.Moles(Molecules.TetraamminecopperIon), 0.001f);
            //Note: a weak acid takes much longer to dissolve the solid that was there before
            var solid = isStrong ? 0 : bottle.Moles(Molecules.CopperHydroxide);
            Assert.AreEqual(0.1f, bottle.Moles(Molecules.Copper2Ion) + solid, 0.001f);
            Assert.Less(solid, 0.02f);
        }

        [Test]
        public void Complexes_KeepAtomsAndCharge_AndComeToRest()
        {
            var bottle = CopperSulfate((Molecules.Ammonia, 1), (Molecules.SilverIon, 0.05f), (Molecules.Nitrate, 0.05f)).Wait(120);
            Assert.AreEqual(1, bottle.All(Molecules.Ammonia) + bottle.Moles(Molecules.Ammonium) +
                               4 * bottle.Moles(Molecules.TetraamminecopperIon) + 2 * bottle.Moles(Molecules.DiamminesilverIon), 0.002f);
            Assert.AreEqual(0, bottle.TotalCharge(), 0.001f);

            var before = bottle.Moles(Molecules.TetraamminecopperIon);
            Assert.AreEqual(before, bottle.Wait(20).Moles(Molecules.TetraamminecopperIon), 0.0001f);
        }

        [Test]
        public void Complex_GivesTheHeatOfItsFormation()
        {
            var mixture = new Bottle((Molecules.SilverIon, 0.5f), (Molecules.Nitrate, 0.5f), (Molecules.Ammonia, 3)) { KeepsHeat = true };
            //Note: 28 kJ for about 4.6 kJ/K
            Assert.AreEqual(298.15 + 6, mixture.Wait(1).Mixture.GetTemperature(), 1);
        }

        [Test]
        public void Ammonia_MakesIronHydroxide()
        {
            var bottle = new Bottle((Molecules.Iron3Ion, 0.05f), (Molecules.Chloride, 0.15f), (Molecules.Ammonia, 0.5f)).Wait(20);
            Assert.AreEqual(0.05f, bottle.Moles(Molecules.IronTrihydroxide), 0.001f);
        }

        [Test]
        public void MagnesiumHydroxide_DissolvesInAmmonium()
        {
            var bottle = new Bottle((Molecules.MagnesiumHydroxide, 0.05f), (Molecules.Ammonium, 1), (Molecules.Chloride, 1)).Wait(60);
            Assert.Less(bottle.Moles(Molecules.MagnesiumHydroxide), 0.001f);
        }

        [Test]
        public void DryComplex_LeavesABlueSalt()
        {
            var salt = SaltCatalog.Get(Molecules.TetraamminecopperIon, Molecules.Sulfate);
            Assert.IsTrue(salt.IsSolid());
            Assert.AreEqual("Copper1 Hydrogen12 Nitrogen4 Oxygen4 Sulfur1", string.Join(" ",
                salt.GetMolecularFormula().OrderBy(entry => entry.Key.ToString()).Select(entry => entry.Key.ToString() + entry.Value)));
            Assert.AreNotEqual(0xFFFFFF, salt.GetColor() & 0xFFFFFF);
        }
    }
}
