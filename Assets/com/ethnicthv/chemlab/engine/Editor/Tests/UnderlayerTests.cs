using System.Linq;
using com.ethnicthv.chemlab.engine.mixture;
using com.ethnicthv.chemlab.engine.molecule;
using com.ethnicthv.chemlab.engine.reaction;
using NUnit.Framework;
using UnityEngine;
using static com.ethnicthv.chemlab.engine.molecule.Molecules;

namespace com.ethnicthv.chemlab.engine.tests
{
    public class UnderlayerTests
    {
        // Of a test tube, in square meters
        private const double Area = 3E-4;

        // Of the glass, in watts for a kelvin
        private const float Cooling = 1;

        private Mixture _upper;
        private float _volume;
        private Underlayer _layer;

        [OneTimeSetUp]
        public void RegisterReactions()
        {
            Assert.IsNotNull(StaticReactions.SodiumDissolution);
        }

        private static Mixture Create(params (Molecule Molecule, float Moles)[] content)
        {
            var mixture = Mixture.CreateMixture();
            foreach (var (molecule, moles) in content) mixture.AddMoles(molecule, moles, out _);
            return mixture;
        }

        private void Pour(Mixture upper, Mixture added, float addedVolume = 0.003f)
        {
            (_upper, _volume) = (upper, 0.005f);
            _layer = Underlayer.Create(ref _upper, ref _volume, added, addedVolume, Area);
        }

        private void Wait(float seconds, float step = 0.05f)
        {
            for (var i = 0; i < seconds / step; i++)
            {
                var gas = _layer.Simulate(Simulate, out var gasVolume);
                if (gas != null) _upper.AddGas(gas, gasVolume, _volume);
                Simulate(_upper, ref _volume, out _, false);
                if (!_layer.Exchange(_upper, ref _volume, Area, step)) Assert.Fail("it is mixed");
            }

            Mixture Simulate(Mixture mixture, ref float volume, out float gasVolume, bool isLowest)
            {
                gasVolume = 0;
                var capacity = volume * mixture.GetVolumetricHeatCapacity();
                var part = 1 - Mathf.Exp(-Cooling * volume / (_volume + _layer.Volume) * step / capacity);
                mixture.Heat((298 - mixture.GetTemperature()) * part * capacity / volume);
                mixture.DisturbEquilibrium();
                mixture.Tick(out var hasReacted, step);
                return hasReacted ? mixture.ReleaseGas(ref volume, out gasVolume) : null;
            }
        }

        private float GetMoles(Molecule molecule)
        {
            var (mixture, volume) = _layer.MixWith(_upper, _volume);
            return mixture.GetMoles(molecule) * volume;
        }

        [Test]
        public void SulfuricAcid_LiesUnderWater()
        {
            Pour(Mixture.Pure(Water), Mixture.Pure(SulfuricAcid));
            Assert.AreEqual(0.003f, _layer.LowerVolume, 1E-6f);
            Assert.Greater(_layer.Lower.GetMoles(SulfuricAcid), 18);
            Assert.AreEqual(0, _upper.GetMoles(SulfuricAcid));
        }

        [Test]
        public void Water_FloatsOnSulfuricAcid()
        {
            Pour(Mixture.Pure(SulfuricAcid), Mixture.Pure(Water));
            Assert.AreEqual(0.003f, _volume, 1E-6f);
            Assert.Greater(_upper.GetMoles(Water), 55);
            Assert.AreEqual(0.005f, _layer.LowerVolume, 1E-6f);
        }

        [Test]
        public void LiquidsThatAreAboutAsHeavy_Mix()
        {
            Pour(Mixture.Pure(Water), Create((Water, 53), (SodiumIon, 1), (Chloride, 1)));
            Assert.IsNull(_layer);
        }

        [Test]
        public void ADrop_Mixes()
        {
            Pour(Mixture.Pure(Water), Mixture.Pure(SulfuricAcid), 0.00005f);
            Assert.IsNull(_layer);
        }

        [Test]
        public void Oil_IsLeftToItsOwnLayers()
        {
            Pour(Mixture.Pure(Water), Mixture.Pure(Bromobenzene));
            Assert.IsNull(_layer);
        }

        [Test]
        public void MoreAcid_GoesToTheAcid()
        {
            Pour(Mixture.Pure(Water), Mixture.Pure(SulfuricAcid));
            Assert.IsTrue(_layer.TryAdd(ref _upper, ref _volume, Mixture.Pure(SulfuricAcid), 0.001f));
            Assert.IsTrue(_layer.TryAdd(ref _upper, ref _volume, Mixture.Pure(Water), 0.002f));
            Assert.AreEqual(0.004f, _layer.LowerVolume, 1E-6f);
            Assert.AreEqual(0.007f, _volume, 1E-6f);
        }

        // The width grows with the square root of the time
        [Test]
        public void Layers_SpreadSlowlyIntoEachOther()
        {
            Pour(Create((Water, 55), (SodiumIon, 0.1f), (Chloride, 0.1f)), Mixture.Pure(SulfuricAcid), 0.005f);
            Wait(60);
            var early = _layer.BoundaryVolume / Area / 1000;
            Assert.AreEqual(0.0023, early, 0.0004);
            Wait(3600, 1);
            var late = _layer.BoundaryVolume / Area / 1000;
            TestContext.WriteLine($"{early} m, after an hour {late} m, {_layer.Boundary.GetTemperature()} K");
            Assert.AreEqual(0.0095, late, 0.0015);
            Assert.AreEqual(0.0005f, GetMoles(SodiumIon), 1E-5f);
        }

        [Test]
        public void Boundary_GetsHotAndWarmsTheRest()
        {
            Pour(Mixture.Pure(Water), Mixture.Pure(SulfuricAcid));
            Wait(2);
            var hot = _layer.Boundary.GetTemperature();
            TestContext.WriteLine(hot);
            Assert.Greater(hot, 320);
            Wait(60);
            Assert.Less(_layer.Boundary.GetTemperature(), hot);
            Assert.Greater(_upper.GetTemperature(), 299);
        }

        [Test]
        public void Nitrate_MakesABrownRingBetweenTheLayers()
        {
            Pour(Create((Water, 54), (Iron2Ion, 0.4f), (Sulfate, 0.4f), (SodiumIon, 0.2f), (Nitrate, 0.2f)), Mixture.Pure(SulfuricAcid));
            foreach (var time in new[] { 5, 15, 40, 60, 180 })
            {
                Wait(time);
                TestContext.WriteLine($"+{time} s: ring {_layer.Boundary.GetMoles(IronNitrosylIon)} M {_layer.Boundary.GetLiquidColor()} " +
                                      $"{_layer.Boundary.GetTemperature()} K, above {_upper.GetMoles(IronNitrosylIon)} M {_upper.GetLiquidColor()}, " +
                                      $"{_volume} {_layer.BoundaryVolume} {_layer.LowerVolume}");
            }

            var color = _layer.Boundary.GetLiquidColor();
            Assert.Greater(_layer.Boundary.GetMoles(IronNitrosylIon), 0.003f);
            Assert.Greater(color.r, color.b + 0.1f);
            Assert.Greater(_layer.Boundary.GetMoles(IronNitrosylIon), 3 * _upper.GetMoles(IronNitrosylIon));
            Assert.AreEqual(0, _layer.Lower.GetMoles(IronNitrosylIon));
        }

        [Test]
        public void MetalIons_StayDissolvedInStrongSulfuricAcid()
        {
            var bottle = new Bottle(14, new[] { (Iron2Ion, 0.1f), (Sulfate, 0.1f), (SulfuricAcid, 7f) }).Wait(60);
            Assert.IsFalse(bottle.Mixture.HasSolids());
        }
    }
}
