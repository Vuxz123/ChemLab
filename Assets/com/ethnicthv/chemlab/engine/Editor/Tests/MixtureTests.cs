using System.Collections.Generic;
using com.ethnicthv.chemlab.engine.mixture;
using com.ethnicthv.chemlab.engine.molecule;
using com.ethnicthv.chemlab.engine.reaction;
using NUnit.Framework;

namespace com.ethnicthv.chemlab.engine.tests
{
    public class MixtureTests
    {
        private const float RoomTemperature = 298.15f;
        private const float TicksPerSecond = 20f;

        private static Mixture MixtureOf(Molecule molecule, float concentration)
        {
            var mixture = Mixture.CreateMixture();
            mixture.AddMoles(molecule, concentration, out _);
            return mixture;
        }

        [Test]
        public void Mix_SingleMixture_KeepsItsContent()
        {
            var (result, volume) = Mixture.Mix(new Dictionary<Mixture, float>
            {
                { MixtureOf(Molecules.Hydrogen, 2f), 3f }
            });

            Assert.AreEqual(2f, result.GetMoles(Molecules.Hydrogen), 1e-5f);
            Assert.AreEqual(3f, volume, 1e-5f);
        }

        [Test]
        public void Tick_ReactionWithTwoDissolvedReactants_RunsOnce()
        {
            //Note: not registered, so that no other test has this reaction
            var (first, second, product) = (Bottle.Read("linear:CCCC"), Bottle.Read("linear:CCCCC"), Bottle.Read("linear:CCCCCC"));
            var reaction = ReactingReaction.CreateBuilder().ID("test_two_reactants").AddReactant(first, 1, 1)
                .AddReactant(second, 1, 1).AddProduct(product).ActivationEnergy(2.477721F).PreexponentialFactor(500F).Build();
            var (mixture, _) = Mixture.Mix(new Dictionary<Mixture, float>
            {
                { MixtureOf(first, 0.04f), 1f },
                { MixtureOf(second, 0.04f), 1f }
            });
            var consumedPerTick = reaction.GetRateConstant(RoomTemperature) * 0.02f * 0.02f / TicksPerSecond;

            mixture.Tick(out _);

            Assert.AreEqual(0.02f - consumedPerTick, mixture.GetMoles(first), consumedPerTick * 0.05f);
        }

        [Test]
        public void Tick_AcidAndBase_NeutralizeAtOnce()
        {
            var (mixture, _) = Mixture.Mix(new Dictionary<Mixture, float>
            {
                { MixtureOf(Molecules.Proton, 0.04f), 1f },
                { MixtureOf(Molecules.Hydroxide, 0.02f), 1f }
            });

            mixture.Tick(out _);

            Assert.AreEqual(0.01f, mixture.GetMoles(Molecules.Proton), 0.00001f);
            Assert.AreEqual(0.01f, mixture.GetMoles(Molecules.Water), 0.00001f);
            Assert.IsFalse(mixture.ContainMolecule(Molecules.Hydroxide));
        }

        [Test]
        public void Tick_ReactantAddedAtEquilibrium_StartsReacting()
        {
            var mixture = Mixture.Pure(Molecules.Water);
            mixture.Tick(out _);
            Assert.IsTrue(mixture.IsAtEquilibrium());

            mixture.AddMoles(Molecules.Sodium, 1f, out _);
            mixture.Tick(out _);

            Assert.Greater(mixture.GetMoles(Molecules.SodiumIon), 0f);
        }

        [Test]
        public void Mix_WithSolidAtSameTemperature_KeepsTemperature()
        {
            var waterWithCopper = Mixture.Pure(Molecules.Water);
            waterWithCopper.AddMoles(Molecules.Copper, 5f, out _);

            var (result, _) = Mixture.Mix(new Dictionary<Mixture, float>
            {
                { waterWithCopper, 1f },
                { Mixture.Pure(Molecules.Water), 1f }
            });

            Assert.AreEqual(RoomTemperature, result.GetTemperature(), 0.01f);
        }

        private static Mixture DrySolid(float moles)
        {
            var mixture = Mixture.Pure(Molecules.Water);
            mixture.AddMoles(Molecules.Copper, moles, out _);
            mixture.SetTemperature(400f);
            return mixture;
        }

        [Test]
        public void SeparatePhases_AllLiquidBoiledOff_KeepsTheSolid()
        {
            var phases = DrySolid(2f).SeparatePhases(1f);

            Assert.Greater(phases.LiquidVolume, 0f);
            Assert.AreEqual(2f, phases.LiquidMixture.GetMoles(Molecules.Copper) * phases.LiquidVolume, 1e-4f);
        }

        [Test]
        public void SeparatePhases_WithLiquid_DoesNotCountTheSolidVolume()
        {
            var mixture = Mixture.Pure(Molecules.Water);
            mixture.AddMoles(Molecules.Copper, 2f, out _);

            Assert.AreEqual(1f, mixture.SeparatePhases(1f).LiquidVolume, 1e-4f);
        }

        [Test]
        public void UpdateColor_OnlySolid_IsAValidColor()
        {
            var solid = DrySolid(2f).SeparatePhases(1f).LiquidMixture;

            solid.UpdateColor();

            Assert.IsFalse(float.IsNaN(solid.GetColor().r));
        }

        [TestCase(1f)]
        [TestCase(0.05f)]
        public void LimitHeating_DrySolid_StopsAtTheMaximumTemperature(float moles)
        {
            const float maxTemperature = 773.15f;
            var phases = DrySolid(moles).SeparatePhases(1f, true);
            var solid = phases.LiquidMixture;

            for (var i = 0; i < 100; i++)
            {
                var heat = solid.LimitHeating(750f, phases.LiquidVolume, maxTemperature);
                solid.Heat(heat / phases.LiquidVolume);
            }

            Assert.AreEqual(maxTemperature, solid.GetTemperature(), 0.1f);
        }

        [Test]
        public void LimitHeating_AboveTheMaximumTemperature_GivesNoHeat()
        {
            Assert.AreEqual(0f, DrySolid(1f).LimitHeating(750f, 1f, 350f));
        }

        [Test]
        public void LimitHeating_FarBelowTheMaximumTemperature_GivesAllTheHeat()
        {
            Assert.AreEqual(750f, Mixture.Pure(Molecules.Water).LimitHeating(750f, 1f, 773.15f));
        }
    }
}
