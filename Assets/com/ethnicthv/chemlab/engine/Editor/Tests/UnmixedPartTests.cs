using com.ethnicthv.chemlab.engine.mixture;
using com.ethnicthv.chemlab.engine.molecule;
using NUnit.Framework;

namespace com.ethnicthv.chemlab.engine.tests
{
    public class UnmixedPartTests
    {
        private const float Drop = 0.00005f;

        private static Mixture Solution(Molecule positive, Molecule negative, float moles)
        {
            return new Bottle((positive, moles), (negative, moles)).Wait(0.1f).Mixture;
        }

        private static Mixture Acid(float moles) => Solution(Molecules.Proton, Molecules.Chloride, moles);
        private static Mixture Base(float moles) => Solution(Molecules.SodiumIon, Molecules.Hydroxide, moles);

        private static Mixture Tick(Mixture mixture, ref float volume, out float gasVolume, bool isLowest)
        {
            mixture.Tick(out _);
            return mixture.ReleaseGas(ref volume, out gasVolume);
        }

        // In seconds, until the cloud has another pH than a base, or until it is gone
        private static (float Neutral, float Gone) Drip(Mixture liquid, float stirring)
        {
            var volume = 0.1f;
            var part = UnmixedPart.Create(liquid, ref volume, Base(0.1f), Drop);
            Assert.NotNull(part);
            var neutral = -1f;
            for (var i = 1;; i++)
            {
                part.Simulate(Tick, out _);
                Tick(liquid, ref volume, out _, false);
                part.Mixture.TryGetPH(out var ph);
                if (i == 1) Assert.Greater(ph, 10, "pink at first");
                if (neutral < 0 && ph < 7) neutral = i * 0.05f;
                liquid.Stirring = stirring;
                if (!part.Exchange(liquid, ref volume, 0.05f)) return (neutral, i * 0.05f);
                Assert.Less(i, 40000);
            }
        }

        [Test]
        public void DropOfABase_StaysPinkForAMoment()
        {
            var (neutral, gone) = Drip(Acid(0.01f), 1);
            TestContext.WriteLine(neutral + " s, gone after " + gone + " s");
            Assert.That(neutral, Is.InRange(0.1f, 2));
            Assert.That(gone, Is.InRange(1, 5));
        }

        [Test]
        public void Phenolphthalein_IsOnlyPinkWhereTheDropIs()
        {
            var (liquid, volume) = (Acid(0.01f), 0.1f);
            liquid.AddIndicator(Indicator.Phenolphthalein, 0.05f);
            var part = UnmixedPart.Create(liquid, ref volume, Base(0.1f), Drop);
            part.Simulate(Tick, out _);
            var (cloud, around) = (part.Mixture.GetLiquidColor(), liquid.GetLiquidColor());
            TestContext.WriteLine(cloud + " in " + around);
            Assert.Greater(cloud.r - cloud.g, around.r - around.g + 0.01f);
            Assert.IsFalse(part.MixWith(liquid, volume).Mixture.TryGetPH(out var ph) && ph > 7);
        }

        [Test]
        public void NearTheEnd_ThePinkLastsLonger()
        {
            Assert.Greater(Drip(Acid(0.0005f), 1).Neutral, Drip(Acid(0.01f), 1).Neutral * 1.4f);
        }

        [Test]
        public void StillLiquid_TakesMinutes()
        {
            var (neutral, gone) = Drip(Acid(0.01f), 0);
            Assert.That(neutral, Is.InRange(60, 600));
            Assert.That(gone, Is.InRange(600, 1800));
        }

        [Test]
        public void Everything_StaysThere()
        {
            var (liquid, volume) = (Acid(0.01f), 0.1f);
            var part = UnmixedPart.Create(liquid, ref volume, Base(0.1f), 0.001f);
            Assert.IsTrue(part.TryAdd(liquid, ref volume, Base(0.1f), 0.001f));
            Assert.AreEqual(0.102f, volume + part.Volume, 1E-6f);
            liquid.Stirring = 0.5f;
            for (var i = 0; i < 20; i++)
            {
                part.Simulate(Tick, out _);
                part.Exchange(liquid, ref volume, 0.05f);
            }

            var (all, total) = part.MixWith(liquid, volume);
            all.Tick(out _);
            Assert.AreEqual(0.102f, total, 1E-4f);
            Assert.AreEqual(0.1f * 0.01f, all.GetMoles(Molecules.Chloride) * total, 1E-5f);
            Assert.AreEqual(0.002f * 0.1f, all.GetMoles(Molecules.SodiumIon) * total, 1E-6f);
            Assert.AreEqual(0.1f * 0.01f - 0.002f * 0.1f, all.GetMoles(Molecules.Proton) * total, 2E-5f);
        }

        [Test]
        public void Precipitate_AppearsWhereTheDropIs()
        {
            var (liquid, volume) = (Solution(Molecules.SodiumIon, Molecules.Chloride, 0.1f), 0.1f);
            var part = UnmixedPart.Create(liquid, ref volume, Solution(Molecules.SilverIon, Molecules.Nitrate, 0.1f), 0.001f);
            for (var i = 0; i < 40; i++) part.Simulate(Tick, out _);
            Assert.Greater(part.Mixture.GetMoles(Molecules.SilverChloride), 0.02f);
            Assert.IsFalse(liquid.ContainMolecule(Molecules.SilverChloride));
        }

        [Test]
        public void LargePourOilAndNothing_AreNotLeftUnmixed()
        {
            var (liquid, volume) = (Acid(0.01f), 0.1f);
            Assert.IsNull(UnmixedPart.Create(liquid, ref volume, Base(0.1f), 0.05f));
            Assert.IsNull(UnmixedPart.Create(liquid, ref volume, Mixture.Pure(Molecules.Toluene), 0.01f));
            Assert.IsNull(UnmixedPart.Create(liquid, ref volume, Base(0.1f), 0));
            Assert.AreEqual(0.1f, volume);
        }

        // Both have to say the same about what boils
        [TestCase(0.00005f)]
        [TestCase(0.001f)]
        [TestCase(0.005f)]
        public void AcidIntoWater_DoesNotBoil(float acid)
        {
            var (water, volume) = (Mixture.Pure(Molecules.Water), 0.1f);
            Assert.AreEqual(0, Spatter.FindSteam(Mixture.Pure(Molecules.SulfuricAcid), acid, water, volume));
            var part = UnmixedPart.Create(water, ref volume, Mixture.Pure(Molecules.SulfuricAcid), acid);
            for (var i = 0; i < 40; i++)
            {
                Assert.IsNull(part.Simulate(Tick, out _));
                Assert.Less(part.Mixture.GetTemperature(), 273.15f + 90);
                if (!part.Exchange(water, ref volume, 0.05f)) break;
            }
        }

        [Test]
        public void WaterIntoAcid_Boils()
        {
            var (acid, volume) = (Mixture.Pure(Molecules.SulfuricAcid), 0.1f);
            var steam = Spatter.FindSteam(Mixture.Pure(Molecules.Water), 0.001f, acid, volume);
            var part = UnmixedPart.Create(acid, ref volume, Mixture.Pure(Molecules.Water), 0.001f);
            Assert.Greater(steam, 0);
            var gas = part.Simulate(Tick, out var gasVolume);
            Assert.AreEqual(steam, gas.GetMoles(Molecules.Water) * gasVolume, steam * 0.05f);
        }

        [Test]
        public void HeavyLiquid_Sinks()
        {
            var volume = 0.1f;
            Assert.IsTrue(UnmixedPart.Create(Acid(0.01f), ref volume, Mixture.Pure(Molecules.SulfuricAcid), 0.001f).IsHeavier);
            Assert.IsFalse(UnmixedPart.Create(Acid(0.01f), ref volume, Mixture.Pure(Molecules.Ethanol), 0.001f).IsHeavier);
        }
    }
}
