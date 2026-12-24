using System.Collections.Generic;
using com.ethnicthv.chemlab.engine.mixture;
using com.ethnicthv.chemlab.engine.molecule;
using NUnit.Framework;
using UnityEngine;

namespace com.ethnicthv.chemlab.engine.tests
{
    public class IndicatorTests
    {
        private static Mixture CreateSolution(params (Molecule Molecule, float Moles)[] dissolved)
        {
            var mixture = Mixture.CreateMixture();
            mixture.AddMoles(Molecules.Water, 55.3f, out _);
            foreach (var (molecule, moles) in dissolved) mixture.AddMoles(molecule, moles, out _);
            return mixture;
        }

        private static Mixture CreateAcid(float moles) =>
            CreateSolution((Molecules.Proton, moles), (Molecules.Chloride, moles));

        private static Mixture CreateBase(float moles) =>
            CreateSolution((Molecules.SodiumIon, moles), (Molecules.Hydroxide, moles));

        private static float GetPH(Mixture mixture)
        {
            Assert.IsTrue(mixture.TryGetPH(out var ph));
            return ph;
        }

        private static Mixture Mix(Mixture first, float firstVolume, Mixture second, float secondVolume)
        {
            var (mixture, _) = Mixture.Mix(new Dictionary<Mixture, float> { { first, firstVolume }, { second, secondVolume } });
            for (var i = 0; i < 5; i++) mixture.Tick(out _);
            return mixture;
        }

        [Test]
        public void PureWater_IsNeutral()
        {
            Assert.AreEqual(7, GetPH(CreateSolution()), 0.01f);
        }

        [TestCase(0.1f, 1)]
        [TestCase(0.001f, 3)]
        public void StrongAcid_HasItsPH(float moles, float ph)
        {
            Assert.AreEqual(ph, GetPH(CreateAcid(moles)), 0.05f);
        }

        [Test]
        public void StrongBase_HasItsPH()
        {
            Assert.AreEqual(13, GetPH(CreateBase(0.1f)), 0.05f);
        }

        [Test]
        public void WeakAcid_IsLessAcidic()
        {
            Assert.AreEqual(2.88f, GetPH(CreateSolution((Molecules.AceticAcid, 0.1f))), 0.1f);
        }

        [Test]
        public void WeakBase_IsLessBasic()
        {
            Assert.AreEqual(11.1f, GetPH(CreateSolution((Molecules.Ammonia, 0.1f))), 0.15f);
        }

        [Test]
        public void PH_StaysTheSameWhileTheMixtureIsSimulated()
        {
            var mixture = CreateSolution((Molecules.AceticAcid, 0.1f));
            var before = GetPH(mixture);
            for (var i = 0; i < 20; i++) mixture.Tick(out _);
            Assert.AreEqual(before, GetPH(mixture), 0.02f);
        }

        [Test]
        public void WithoutWater_ThereIsNoPH()
        {
            Assert.IsFalse(Mixture.Pure(Molecules.Benzene).TryGetPH(out _));
        }

        [Test]
        public void Titration_JumpsAtTheEndPoint()
        {
            var (acid, alkali) = (CreateAcid(0.1f), CreateBase(0.1f));
            Assert.Less(GetPH(Mix(acid, 25, alkali, 24.9f)), 4.5f);
            Assert.AreEqual(7, GetPH(Mix(acid, 25, alkali, 25)), 0.6f);
            Assert.Greater(GetPH(Mix(acid, 25, alkali, 25.1f)), 9.5f);
        }

        [Test]
        public void TitrationDropByDrop_EndsAfterAsMuchBaseAsAcid()
        {
            //Note: 10 mL of acid, in milliliters
            var (mixture, volume, added) = (CreateAcid(0.1f), 10f, 0f);
            var alkali = CreateBase(0.1f);
            while (GetPH(mixture) < 8.5f && added < 20)
            {
                mixture = Mix(mixture, volume, alkali, 0.05f);
                volume += 0.05f;
                added += 0.05f;
            }

            Assert.AreEqual(10, added, 0.11f);
        }

        [Test]
        public void Phenolphthalein_IsOnlyPinkInBase()
        {
            var (acid, alkali) = (CreateAcid(0.1f), CreateBase(0.1f));
            var clear = acid.GetLiquidColor();
            acid.AddIndicator(Indicator.Phenolphthalein, 0.03f);
            alkali.AddIndicator(Indicator.Phenolphthalein, 0.03f);
            Assert.Less(Vector4.Distance(clear, acid.GetLiquidColor()), 0.02f);
            var pink = alkali.GetLiquidColor();
            Assert.Greater(pink.r, pink.g + 0.4f);
            Assert.Greater(pink.b, pink.g + 0.2f);
        }

        [Test]
        public void Phenolphthalein_HasNoColorInItsJar()
        {
            var water = CreateSolution();
            var clear = water.GetLiquidColor();
            water.AddIndicator(Indicator.Phenolphthalein, 10);
            Assert.Less(Vector4.Distance(clear, water.GetLiquidColor()), 0.05f);
        }

        [Test]
        public void MethylOrange_IsRedInAcidAndYellowInBase()
        {
            var red = Indicator.MethylOrange.GetColor(1, out _);
            var yellow = Indicator.MethylOrange.GetColor(7, out _);
            Assert.Less(red.g, 0.2f);
            Assert.Greater(yellow.g, 0.7f);
        }

        [Test]
        public void BromothymolBlue_IsGreenInWater()
        {
            var green = Indicator.BromothymolBlue.GetColor(7, out _);
            Assert.Greater(green.g, green.r + 0.1f);
            Assert.Greater(green.g, green.b + 0.1f);
        }

        [Test]
        public void Indicators_AreDilutedWithTheLiquid()
        {
            var first = CreateSolution();
            first.AddIndicator(Indicator.Litmus, 0.3f);
            var mixture = Mix(first, 1, CreateSolution(), 2);
            Assert.AreEqual(0.1f, mixture.GetIndicator(Indicator.Litmus), 1E-4f);
            Assert.AreEqual(0.1f, mixture.Copy().GetIndicator(Indicator.Litmus), 1E-4f);
            Assert.AreEqual(0.1f, mixture.CopyWithoutSolids().GetIndicator(Indicator.Litmus), 1E-4f);
        }

        [Test]
        public void Copy_HasIndicatorsOfItsOwn()
        {
            var first = CreateSolution();
            first.AddIndicator(Indicator.Litmus, 0.3f);
            first.Copy().AddIndicator(Indicator.Litmus, 1);
            Assert.AreEqual(0.3f, first.GetIndicator(Indicator.Litmus));
        }

        [Test]
        public void Indicators_StayWhenGasLeaves()
        {
            var mixture = CreateSolution();
            mixture.AddIndicator(Indicator.Litmus, 0.3f);
            mixture.AddMoles(Molecules.Hydrogen, 0.5f, out _);
            var volume = 2f;
            mixture.ReleaseGas(ref volume, out var gasVolume);
            Assert.Greater(gasVolume, 0);
            Assert.AreEqual(0.6f, mixture.GetIndicator(Indicator.Litmus) * volume, 1E-3f);
        }
    }
}
