using System;
using com.ethnicthv.chemlab.engine.mixture;
using com.ethnicthv.chemlab.engine.molecule;
using NUnit.Framework;

namespace com.ethnicthv.chemlab.engine.tests
{
    public class ChlorineTests
    {
        private static float Bleach(Bottle bottle) => bottle.Moles(Molecules.Hypochlorite) + bottle.Moles(Molecules.HypochlorousAcid);

        [Test]
        public void Chlorine_InWater_MakesTwoAcids()
        {
            var bottle = new Bottle((Molecules.Chlorine, 0.02f)).Wait(20);
            var (acid, chlorine) = (bottle.Moles(Molecules.HypochlorousAcid), bottle.Moles(Molecules.Chlorine));
            Assert.AreEqual(0.02f, acid + chlorine, 0.0002f);
            Assert.AreEqual(acid, bottle.Moles(Molecules.Chloride), 0.0001f);
            Assert.AreEqual(acid, bottle.Moles(Molecules.Proton), 0.0001f);
            //Note: published as about 4.5E-4 with few ions
            Assert.AreEqual(4.5E-4, Math.Pow(acid, 3) / chlorine, 0.6E-4);
        }

        [Test]
        public void Chlorine_InABase_BecomesBleach()
        {
            var bottle = new Bottle((Molecules.SodiumIon, 0.2f), (Molecules.Hydroxide, 0.2f), (Molecules.Chlorine, 0.05f)).Wait(30);
            Assert.AreEqual(0.05f, bottle.Moles(Molecules.Hypochlorite), 0.0005f);
            Assert.AreEqual(0.05f, bottle.Moles(Molecules.Chloride), 0.0005f);
            Assert.AreEqual(0.1f, bottle.Moles(Molecules.Hydroxide), 0.002f);
            Assert.AreEqual(0, bottle.All(Molecules.Chlorine), 0.0001f);
            Assert.AreEqual(0, bottle.TotalCharge(), 0.0001f);
        }

        [Test]
        public void Acid_MakesChlorineFromBleach()
        {
            var bottle = new Bottle((Molecules.SodiumIon, 0.4f), (Molecules.Hypochlorite, 0.2f), (Molecules.Chloride, 0.2f)).Wait(5);
            Assert.AreEqual(0.2f, Bleach(bottle), 0.001f);

            bottle.Add(Molecules.HydrochloricAcid, 1);
            bottle.Wait(60);
            Assert.Greater(bottle.All(Molecules.Chlorine), 0.19f);
            Assert.Greater(bottle.Gas(Molecules.Chlorine), 0.1f);
        }

        private static float DyeAfter(float seconds, params (Molecule, float)[] content)
        {
            var bottle = new Bottle(content).Wait(10);
            //Note: bleach never stops, as it slowly breaks down
            Assert.IsTrue(bottle.Mixture.IsAtEquilibrium() || Bleach(bottle) > 0.05f);
            bottle.Mixture.AddIndicator(Indicator.Litmus, 0.02f);
            return bottle.Wait(seconds).Mixture.GetIndicator(Indicator.Litmus) / 0.02f;
        }

        [Test]
        public void ChlorineWater_BleachesLitmusAtOnce()
        {
            Assert.AreEqual(0, DyeAfter(10, (Molecules.Chlorine, 0.02f)));
        }

        [Test]
        public void Bleach_TakesLongerAndIsFasterWithAnAcid()
        {
            var bleach = DyeAfter(10, (Molecules.SodiumIon, 0.2f), (Molecules.Hypochlorite, 0.1f), (Molecules.Chloride, 0.1f));
            Assert.AreEqual(System.Math.Exp(-1.2 * 0.1 * 10), bleach, 0.02f);
            Assert.Less(DyeAfter(10, (Molecules.SodiumIon, 0.2f), (Molecules.Hypochlorite, 0.1f), (Molecules.Chloride, 0.1f),
                (Molecules.AceticAcid, 0.1f)), 0.01f);
        }

        [Test]
        public void OtherAcidsAndBases_DoNotBleach()
        {
            Assert.AreEqual(1, DyeAfter(10, (Molecules.HydrochloricAcid, 0.1f)), 0.0001f);
            Assert.AreEqual(1, DyeAfter(10, (Molecules.SodiumIon, 0.1f), (Molecules.Hydroxide, 0.1f)), 0.0001f);
        }

        [Test]
        public void Bleach_TurnsIron2IntoIron3()
        {
            var bottle = new Bottle((Molecules.Iron2Ion, 0.1f), (Molecules.Chloride, 0.4f), (Molecules.Proton, 0.2f),
                (Molecules.HypochlorousAcid, 0.05f)).Wait(120);
            Assert.AreEqual(0.1f, bottle.Moles(Molecules.Iron3Ion), 0.005f);
        }
    }
}
