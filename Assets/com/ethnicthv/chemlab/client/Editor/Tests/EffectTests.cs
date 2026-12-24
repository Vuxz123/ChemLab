using System.Linq;
using com.ethnicthv.chemlab.client.game;
using com.ethnicthv.chemlab.client.game.effect;
using com.ethnicthv.chemlab.engine.mixture;
using com.ethnicthv.chemlab.engine.molecule;
using NUnit.Framework;
using UnityEngine;

namespace com.ethnicthv.chemlab.client.tests
{
    public class EffectTests
    {
        private const float Step = 0.05f;

        private static Mixture CreateGas(params (Molecule Molecule, float Moles)[] content)
        {
            var gas = Mixture.CreateMixture();
            foreach (var (molecule, moles) in content) gas.AddMoles(molecule, moles, out _);
            return gas;
        }

        private static void Repeat(float seconds, System.Action step)
        {
            for (var time = 0f; time < seconds; time += Step) step();
        }

        [Test]
        public void Assets_AreAllThere()
        {
            foreach (var field in typeof(EffectAssets).GetFields().Where(field => !field.IsLiteral))
                Assert.IsTrue((Object)field.GetValue(EffectAssets.Instance), field.Name);
        }

        [Test]
        public void GasFlow_BecomesTheRealFlow()
        {
            var flow = new GasFlow(1);
            var gas = CreateGas((Molecules.Hydrogen, 0.01f));
            Repeat(4, () => flow.Add(gas, 1, Step));
            Assert.AreEqual(0.01f * GasFlow.LitersPerMole / Step, flow.LitersPerSecond, 0.01f);
            Assert.AreEqual(0, flow.SteamPerSecond);
            Assert.AreEqual(2, flow.MolarMass, 0.1f);
            Repeat(4, () => flow.Add(null, 0, Step));
            Assert.AreEqual(0, flow.LitersPerSecond, 0.01f);
        }

        [Test]
        public void GasFlow_KnowsSteam()
        {
            var flow = new GasFlow(1);
            var gas = CreateGas((Molecules.Water, 0.01f));
            Repeat(4, () => flow.Add(gas, 1, Step));
            Assert.AreEqual(flow.LitersPerSecond, flow.SteamPerSecond, 0.001f);
        }

        [Test]
        public void Haze_IsOnlyOfColoredGas()
        {
            var clear = new GasFlow(1);
            var brown = new GasFlow(1);
            var hydrogen = CreateGas((Molecules.Hydrogen, 0.01f));
            var dioxide = CreateGas((Molecules.Hydrogen, 0.01f), (Molecules.NitrogenDioxide, 0.005f));
            Repeat(3, () => clear.Add(hydrogen, 1, Step));
            Repeat(3, () => brown.Add(dioxide, 1, Step));
            Assert.AreEqual(0, clear.Haze);
            Assert.Greater(brown.Haze, 0.5f);
            Assert.Greater(brown.Color.r, brown.Color.b + 0.2f);
            Repeat(16, () => brown.Add(null, 0, Step));
            Assert.Less(brown.Haze, 0.05f);
        }

        [Test]
        public void Strength_GrowsWithTheFlow()
        {
            Assert.AreEqual(0, ReactionDisplay.GetStrength(0, 1));
            var weak = ReactionDisplay.GetStrength(0.02f, 1);
            Assert.That(weak, Is.InRange(0.05f, 0.3f));
            Assert.Greater(ReactionDisplay.GetStrength(0.5f, 1), 2 * weak);
            Assert.AreEqual(1, ReactionDisplay.GetStrength(50, 1));
            Assert.Greater(ReactionDisplay.GetStrength(0.02f, 0.1f), weak, "the same gas is more in a small tube");
        }

        [Test]
        public void Steam_ComesOnlyFromHotLiquids()
        {
            Assert.AreEqual(0, ReactionDisplay.GetSteam(25));
            Assert.Greater(ReactionDisplay.GetSteam(95), ReactionDisplay.GetSteam(65));
        }

        [Test]
        public void Solids_SinkSlowly()
        {
            var solids = new Sedimentation();
            Repeat(Sedimentation.Duration / 2, () => solids.Update(10, Step, false));
            Assert.AreEqual(0.5f, solids.Part, 0.02f);
            Repeat(Sedimentation.Duration, () => solids.Update(10, Step, false));
            Assert.AreEqual(1, solids.LyingPart);
        }

        [Test]
        public void Solids_FloatAgainWhenTheyAreStirred()
        {
            var solids = new Sedimentation();
            solids.Settle(10);
            Assert.AreEqual(1, solids.LyingPart);
            Repeat(2.1f, () => solids.Update(10, Step, true));
            Assert.AreEqual(0, solids.Part, 0.001f);

            solids.Settle(10);
            solids.Stir();
            Assert.AreEqual(0, solids.LyingPart);
        }

        [Test]
        public void Solids_ThatAppearLaterFloat()
        {
            var solids = new Sedimentation();
            solids.Settle(10);
            solids.Update(20, Step, false);
            Assert.AreEqual(0.5f, solids.Part, 0.02f);
        }

        [Test]
        public void GasMesh_StandsOnTheLiquid()
        {
            var heights = new[] { 0f, 1, 3 };
            var shape = new VesselShape(heights,
                heights.SelectMany(_ => Enumerable.Repeat(1f, VesselShape.Sides)).ToArray());
            var mesh = new Mesh();
            LiquidMesh.Build(mesh, shape, 1.5f, 3);
            Assert.AreEqual(1.5f, mesh.bounds.min.y, 0.001f);
            Assert.AreEqual(3, mesh.bounds.max.y, 0.001f);
            Object.DestroyImmediate(mesh);
        }

        [Test]
        public void Liquid_GetsClearWhenItsSaltsSink()
        {
            var mixture = CreateGas((Molecules.Water, 50), (Molecules.BariumSulfate, 0.2f), (Molecules.Copper, 0.5f));
            Assert.Greater(mixture.GetLiquidColor().a, mixture.GetLiquidColor(0.2f).a);
            Assert.Greater(mixture.GetLiquidColor(0.2f).a, mixture.GetLiquidColor(0).a);

            Assert.AreEqual(0.2f * Molecules.BariumSulfate.GetMass(), mixture.GetSolidMass(true, out var salt), 0.1f);
            Assert.AreEqual(Molecules.BariumSulfate, salt);
            Assert.AreEqual(0.5f * Molecules.Copper.GetMass(), mixture.GetSolidMass(false, out var metal), 0.1f);
            Assert.AreEqual(Molecules.Copper, metal);
        }
    }
}
