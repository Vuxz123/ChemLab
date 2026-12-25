using com.ethnicthv.chemlab.engine.mixture;
using com.ethnicthv.chemlab.engine.molecule;
using NUnit.Framework;

namespace com.ethnicthv.chemlab.engine.tests
{
    public class StirringTests
    {
        private static Bottle WithSolid(Molecule solid, float moles, SolidForm form, float stirring, params (Molecule, float)[] content)
        {
            var bottle = new Bottle(content) { Stirring = stirring };
            bottle.Mixture.AddSolid(solid, moles, form);
            return bottle;
        }

        // In seconds, until half of it is dissolved
        private static float DissolveHalf(SolidForm form, float stirring)
        {
            var bottle = WithSolid(Molecules.SodiumChloride, 0.5f, form, stirring);
            var seconds = 0f;
            var step = 0.05f;
            while (bottle.Moles(Molecules.SodiumChloride) > 0.25f && seconds < 1E6)
            {
                bottle.Wait(step, step);
                seconds += step;
                if (seconds > 200 * step) step *= 2;
            }

            TestContext.WriteLine(form.Name + " with " + stirring + ": " + seconds + " s");
            return seconds;
        }

        [Test]
        public void Salt_DissolvesSoonerWhenItIsStirredOrFine()
        {
            var (powder, granules) = (DissolveHalf(SolidForm.Powder, 1), DissolveHalf(SolidForm.Granules, 1));
            var (stillPowder, stillGranules) = (DissolveHalf(SolidForm.Powder, 0), DissolveHalf(SolidForm.Granules, 0));
            Assert.That(powder, Is.InRange(0.1f, 2));
            Assert.Greater(granules, powder * 10);
            Assert.Greater(DissolveHalf(SolidForm.Powder, 0.5f), powder * 3);
            Assert.That(stillPowder, Is.InRange(60, 3600));
            Assert.Greater(stillGranules, granules * 3);
        }

        [Test]
        public void Precipitate_AppearsAtOnceInAStillLiquid()
        {
            float After(float stirring) => new Bottle((Molecules.SilverIon, 0.1f), (Molecules.Nitrate, 0.1f),
                (Molecules.SodiumIon, 0.1f), (Molecules.Chloride, 0.1f)) { Stirring = stirring }.Wait(1).Moles(Molecules.SilverChloride);
            Assert.AreEqual(After(1), After(0), 1E-5f);
            Assert.Greater(After(0), 0.08f);
        }

        [Test]
        public void MixedSolution_IsNotFaster()
        {
            float After(float stirring) => new Bottle((Molecules.EthylAcetate, 0.1f), (Molecules.SodiumIon, 0.1f), (Molecules.Hydroxide, 0.1f))
                { Stirring = stirring }.Wait(60).Moles(Molecules.EthylAcetate);
            Assert.AreEqual(After(0), After(1), 1E-6f);
        }

        // Moles that dissolve in a strong or thin acid
        private static float DissolveInAcid(Molecule metal, float acid, float stirring, float seconds)
        {
            var bottle = WithSolid(metal, 0.01f, SolidForm.Ribbon, stirring, (Molecules.Proton, acid), (Molecules.Chloride, acid));
            return 0.01f - bottle.Wait(seconds).Moles(metal);
        }

        [Test]
        public void Zinc_WaitsForItselfAndNotForTheAcid()
        {
            var still = DissolveInAcid(Molecules.Zinc, 0.1f, 0, 600);
            Assert.Greater(still, 0);
            Assert.AreEqual(still, DissolveInAcid(Molecules.Zinc, 0.1f, 1, 600), still * 0.001f);
        }

        [Test]
        public void Magnesium_IsFasterInAThinAcidThatIsStirred()
        {
            var strong = DissolveInAcid(Molecules.Magnesium, 1, 0, 2);
            Assert.AreEqual(strong, DissolveInAcid(Molecules.Magnesium, 1, 1, 2), strong * 0.01f);
            Assert.Greater(DissolveInAcid(Molecules.Magnesium, 0.02f, 1, 10), DissolveInAcid(Molecules.Magnesium, 0.02f, 0, 10) * 5);
        }

        [Test]
        public void Copper_GrowsFasterOnAStirredSheetOfZinc()
        {
            float After(float stirring) => WithSolid(Molecules.Zinc, 0.05f, SolidForm.Granules, stirring,
                (Molecules.Copper2Ion, 0.1f), (Molecules.Sulfate, 0.1f)).Wait(30).Moles(Molecules.Copper);
            //Note: ten times thinner water, but the ions already come from all sides of a granule
            Assert.AreEqual((1 / 0.0028f + 10) / (1 / 0.028f + 10), After(1) / After(0), 1);
        }

        [Test]
        public void Gas_LeavesStirredWaterSooner()
        {
            float After(float stirring)
            {
                var bottle = new Bottle((Molecules.CarbonDioxide, 0.03f)).Wait(1);
                bottle.Mixture.Stirring = stirring;
                var before = bottle.Mixture.GetMoles(Molecules.CarbonDioxide);
                bottle.Mixture.LoseGas(60);
                return before - bottle.Mixture.GetMoles(Molecules.CarbonDioxide);
            }

            //Note: a hundred times for the first moment, but less of it is left then
            Assert.That(After(1) / After(0), Is.InRange(60, 100));
        }

        [Test]
        public void Oil_ReactsSoonerInDrops()
        {
            var ester = Bottle.Read("linear:CCCCCC(=O)OCC");
            float After(float stirring) => 0.5f - new Bottle((ester, 0.5f), (Molecules.SodiumIon, 1), (Molecules.Hydroxide, 1))
                { Stirring = stirring }.Wait(120).Moles(ester);
            var (still, stirred) = (After(0), After(1));
            TestContext.WriteLine(still + " " + stirred);
            Assert.Greater(still, 0);
            Assert.Greater(stirred, still * 5);
        }

        [Test]
        public void Stirring_StaysInItsRangeAndIsNotCopied()
        {
            var mixture = Mixture.Pure(Molecules.Water);
            Assert.AreEqual(0, mixture.Stirring);
            mixture.Stirring = 7;
            Assert.AreEqual(1, mixture.Stirring);
            Assert.AreEqual(0, mixture.Copy().Stirring);
            mixture.Stirring = float.NaN;
            Assert.AreEqual(0, mixture.Stirring);
        }
    }
}
