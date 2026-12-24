using System;
using System.Collections.Generic;
using com.ethnicthv.chemlab.engine.api.reaction;
using com.ethnicthv.chemlab.engine.mixture;
using com.ethnicthv.chemlab.engine.molecule;
using com.ethnicthv.chemlab.engine.reaction;
using NUnit.Framework;

namespace com.ethnicthv.chemlab.engine.tests
{
    /// <summary>
    /// Compares the speeds with the measured ones, see MetalSpeed and AcidGasReactions.
    /// </summary>
    public class ReactionSpeedTests
    {
        private static readonly Molecule Aluminum = Bottle.Read("linear:Al");

        private static IEnumerable<TestCaseData> Measurements()
        {
            yield return Create("Magnesium in acid", Molecules.Magnesium, Molecules.Proton, Molecules.Chloride, 2E-5, 1);
            yield return Create("Zinc in acid", Molecules.Zinc, Molecules.Proton, Molecules.Chloride, 6.5E-9, 600);
            yield return Create("Iron in acid", Molecules.Iron, Molecules.Proton, Molecules.Chloride, 8.7E-9, 600);
            yield return Create("Aluminum in acid", Aluminum, Molecules.Proton, Molecules.Chloride, 2.4E-9, 600);
            yield return Create("Aluminum in a base", Aluminum, Molecules.SodiumIon, Molecules.Hydroxide, 1.3E-7, 60);
            yield return Create("Marble in acid", Molecules.CalciumCarbonate, Molecules.Proton, Molecules.Chloride, 5.1E-5, 0.25f);

            TestCaseData Create(string name, Molecule solid, Molecule positive, Molecule negative, double rate, float seconds) =>
                new TestCaseData(solid, positive, negative, rate, seconds).SetName(name + " is as fast as measured");
        }

        [TestCaseSource(nameof(Measurements))]
        public void Solid_IsAsFastAsMeasured(Molecule solid, Molecule positive, Molecule negative, double rate, float seconds)
        {
            var bottle = new Bottle((solid, 0.01f), (positive, 1), (negative, 1));
            var surface = bottle.Mixture.GetSurface(solid);
            var dissolved = 0.01f - bottle.Wait(seconds).Moles(solid);
            Assert.AreEqual(rate, dissolved / seconds / surface, rate * 0.1);
        }

        [Test]
        public void Grains_AreGoneAfterTheTimeOfTheirRadius()
        {
            //Note: a tenth of a millimeter, so the acid has to go through 0.005 cm from each side
            var days = 0.005 / (6.5E-9 * Molecules.Zinc.GetMass() / 7.13) / 86400;
            Bottle After(double part) =>
                new Bottle((Molecules.Zinc, 0.001f), (Molecules.Proton, 1), (Molecules.Chloride, 1)).WaitHours((float)(days * 24 * part));

            Assert.AreEqual(0.001f / 8, After(0.5).Moles(Molecules.Zinc), 0.00002f);
            Assert.Less(After(1.1).Moles(Molecules.Zinc), 0.00001f);
        }

        [Test]
        public void LongerTicks_GiveTheSameResult()
        {
            float After(float step) => new Bottle((Aluminum, 0.1f), (Molecules.SodiumIon, 1), (Molecules.Hydroxide, 1)).Wait(900, step).Moles(Aluminum);
            Assert.AreEqual(After(0.05f), After(3), 0.001f);
            Assert.AreEqual(After(0.05f), After(60), 0.004f);
        }

        [Test]
        public void VerySlowReaction_DoesNotStop()
        {
            var bottle = new Bottle((Molecules.Zinc, 0.5f), (Molecules.Proton, 0.001f), (Molecules.Chloride, 0.001f)).Wait(1);
            Assert.IsFalse(bottle.Mixture.IsAtEquilibrium());
            Assert.Greater(bottle.WaitHours(1).Gas(Molecules.Hydrogen), 0.00001f);
        }

        [Test]
        public void Grains_StayTheSameInAnotherVolume()
        {
            var bottle = new Bottle((Molecules.Magnesium, 0.1f), (Molecules.Proton, 1), (Molecules.Chloride, 1)).Wait(5);
            double OfAMole(Mixture mixture) => mixture.GetSurface(Molecules.Magnesium) / mixture.GetMoles(Molecules.Magnesium);
            var surface = OfAMole(bottle.Mixture);
            var part = bottle.Moles(Molecules.Magnesium) / 0.1f;
            Assert.That(part, Is.GreaterThan(0.05f).And.LessThan(0.95f));
            Assert.AreEqual(Math.Pow(part, -1 / 3.0), surface / SolidForm.Powder.GetSurface(Molecules.Magnesium), 0.001);

            Assert.AreEqual(surface, OfAMole(bottle.Mixture.Copy()), surface * 0.0001);
            Assert.AreEqual(surface, OfAMole(bottle.Mixture.SeparatePhases(1).LiquidMixture), surface * 0.0001);

            var water = Mixture.Pure(Molecules.Water);
            var (mixed, _) = Mixture.Mix(new Dictionary<Mixture, float> { { bottle.Mixture, 1 }, { water, 3 } });
            Assert.AreEqual(surface, OfAMole(mixed), surface * 0.0001);
        }

        [Test]
        public void SolidOfAReaction_IsFinerThanAPowder()
        {
            var made = new Bottle((Molecules.CalciumIon, 0.01f), (Molecules.Carbonate, 0.01f)).Wait(5).Mixture;
            var powder = new Bottle((Molecules.CalciumCarbonate, 0.01f)).Mixture;
            Assert.AreEqual(100, made.GetSurface(Molecules.CalciumCarbonate) / powder.GetSurface(Molecules.CalciumCarbonate), 5);
        }

        [Test]
        public void RegisteredSource_IsUsed()
        {
            var source = new SilverSource();
            ReactionProgram.Instance.RegisterReaction(source);
            try
            {
                var bottle = new Bottle((Molecules.Silver, 0.1f), (Molecules.Benzene, 0.1f)).Wait(60);
                Assert.Less(bottle.Moles(Molecules.Silver), 0.09f);
                Assert.Greater(bottle.Moles(Molecules.Copper), 0.01f);
            }
            finally
            {
                source.IsOn = false;
            }
        }

        // It makes no sense, so nothing else can do it
        private class SilverSource : IWaterReactionSource
        {
            public bool IsOn = true;

            public IEnumerable<WaterReaction> FindReactions(WaterReactionContext context)
            {
                if (!IsOn || !context.Solids.Contains(Molecules.Silver) || !context.Fluids.Contains(Molecules.Benzene)) yield break;
                yield return new WaterReaction(new Equilibrium(new[] { (Molecules.Silver, 1) }, new[] { (Molecules.Copper, 1) }, _ => 1E10, 0), 0.01, 0);
            }
        }
    }
}
