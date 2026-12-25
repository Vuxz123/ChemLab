using System.Collections.Generic;
using com.ethnicthv.chemlab.engine.mixture;
using com.ethnicthv.chemlab.engine.molecule;
using NUnit.Framework;

namespace com.ethnicthv.chemlab.engine.tests
{
    // What a condenser makes of steam with a gas in it
    public class CondensedGasTests
    {
        private const float Room = 298.15f;

        // Heats a liter until a part of it is left, and collects what condenses
        private static (Mixture Drops, float Volume, float Gas) Distill(Molecule gas, float moles, float left)
        {
            var mixture = new Bottle((gas, moles)).Mixture;
            var volume = 1f;
            var parts = new Dictionary<Mixture, float>();
            var escaped = 0f;
            for (var i = 0; i < 20000 && volume > left; i++)
            {
                mixture.Heat(5000 / volume);
                mixture.Tick(out _);
                var steam = mixture.ReleaseGas(ref volume, out var gasVolume);
                if (steam == null) continue;
                escaped += steam.GetMoles(gas) * gasVolume;
                if (steam.Condense(gasVolume, Room, out var drops) is { } liquid) parts.Add(liquid, drops);
            }

            var (all, total) = Mixture.Mix(parts);
            return (all, total, escaped);
        }

        [Test]
        public void DistillingAmmonia_CollectsAmmoniaWater()
        {
            var (drops, volume, escaped) = Distill(Molecules.Ammonia, 5, 0.9f);
            var part = drops.GetMoles(Molecules.Ammonia) * volume / escaped;
            TestContext.WriteLine($"GAS {drops.GetMoles(Molecules.Ammonia)} mol/L in {volume} L, {part} of {escaped}");
            Assert.Greater(drops.GetMoles(Molecules.Ammonia), 5);
            Assert.That(part, Is.InRange(0.1f, 0.9f));
            drops.Tick(out _);
            Assert.IsTrue(drops.TryGetPH(out var ph));
            Assert.Greater(ph, 11);
        }

        [Test]
        public void DistillingSulfurousAcid_CollectsASourLiquid()
        {
            var (drops, _, _) = Distill(Molecules.SulfurDioxide, 1, 0.9f);
            Assert.Greater(drops.GetMoles(Molecules.SulfurDioxide), 0.1f);
            for (var i = 0; i < 20; i++) drops.Tick(out _);
            Assert.IsTrue(drops.TryGetPH(out var ph));
            Assert.Less(ph, 2.5f);
        }

        // It never makes more than there was, and never holds more than it can
        [TestCase(0.001f)]
        [TestCase(1)]
        [TestCase(50)]
        public void CondensedWater_TakesNoMoreThanItHolds(float moles)
        {
            var gas = Mixture.CreateMixture();
            gas.SetTemperature(380);
            gas.AddMoles(Molecules.Water, 1, out _);
            gas.AddMoles(Molecules.Ammonia, moles, out _);
            var drops = gas.Condense(1, Room, out var volume);
            var dissolved = drops.GetMoles(Molecules.Ammonia) * volume;
            Assert.LessOrEqual(dissolved, moles * 1.0001f);
            Assert.AreEqual(System.Math.Min(moles, Molecules.Ammonia.GetGasSolubility(Room) * 0.018015), dissolved, 0.001f);
            Assert.IsNull(drops.ReleaseGas(ref volume, out _));
        }

        // Water has 0.197 atmospheres at 60 degrees, a handbook value that was not looked up again
        [Test]
        public void BubblesInWarmWater_TakeSteamWithThem()
        {
            var bottle = new Bottle { Temperature = 333.15f };
            bottle.Wait(1);
            bottle.Mixture.AddMoles(Molecules.CarbonDioxide, 0.5f, out _);
            bottle.Mixture.Tick(out _);
            var volume = 1f;
            var gas = bottle.Mixture.ReleaseGas(ref volume, out _);
            Assert.AreEqual(0.197f / (1 - 0.197f), gas.GetMoles(Molecules.Water) / gas.GetMoles(Molecules.CarbonDioxide), 0.03f);
        }

        [Test]
        public void SteamWithoutGas_StaysPureWater()
        {
            var gas = Mixture.CreateMixture();
            gas.SetTemperature(380);
            gas.AddMoles(Molecules.Water, 1, out _);
            Assert.AreEqual(1, gas.Condense(1, Room, out _).GetMolecules().Count);
        }
    }
}
