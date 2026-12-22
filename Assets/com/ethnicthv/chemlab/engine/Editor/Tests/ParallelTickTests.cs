using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using com.ethnicthv.chemlab.engine.api;
using com.ethnicthv.chemlab.engine.formula;
using com.ethnicthv.chemlab.engine.mixture;
using com.ethnicthv.chemlab.engine.molecule;
using com.ethnicthv.chemlab.engine.reaction;
using NUnit.Framework;

namespace com.ethnicthv.chemlab.engine.tests
{
    public class ParallelTickTests
    {
        private class MixtureTicker : IParallelTicker
        {
            public Mixture Mixture;
            public float Volume = 1f;
            public bool Fails;
            public int PresentThread;

            public void Tick()
            {
                PrepareTick();
                SimulateTick();
                PresentTick();
            }

            public void PrepareTick()
            {
            }

            public void SimulateTick()
            {
                if (Fails) throw new InvalidOperationException("broken ticker");

                Mixture.Heat(100f);
                Mixture.DisturbEquilibrium();
                Mixture.Tick(out var shouldUpdate);
                if (!shouldUpdate) return;
                Mixture.ReleaseGas(ref Volume, out _);
            }

            public void PresentTick()
            {
                PresentThread = Thread.CurrentThread.ManagedThreadId;
            }

            public string Describe()
            {
                return Volume.ToString("R") + " " + Mixture.GetTemperature().ToString("R") + " " + string.Join(",",
                    Mixture.GetMixtureComposition().Select(e => e.Key.GetFullID() + "=" + e.Value.ToString("R")));
            }
        }

        private readonly List<MixtureTicker> _registered = new();

        [TearDown]
        public void RemoveTickers()
        {
            foreach (var ticker in _registered) ChemicalTickerHandler.RemoveTicker(ticker);
            _registered.Clear();
        }

        private static MixtureTicker CreateTicker(int index)
        {
            var acid = index % 2 == 0 ? Molecules.HydrochloricAcid : Molecules.AceticAcid;
            var mixture = Mixture.Mix(new Dictionary<Mixture, float>
            {
                { Mixture.Pure(acid), 0.1f + index * 0.02f },
                { Mixture.Pure(Molecules.Water), 0.5f }
            }).mixture;
            if (index % 3 == 0) mixture.AddMoles(Molecules.Copper, 0.5f, out _);
            return new MixtureTicker { Mixture = mixture };
        }

        private void Register(IEnumerable<MixtureTicker> tickers)
        {
            foreach (var ticker in tickers)
            {
                _registered.Add(ticker);
                ChemicalTickerHandler.AddTicker(ticker);
            }
        }

        [Test]
        public void TickAll_ManyMixtures_GivesTheSameResultAsOneByOne()
        {
            var parallel = Enumerable.Range(0, 24).Select(CreateTicker).ToList();
            var sequential = Enumerable.Range(0, 24).Select(CreateTicker).ToList();
            Register(parallel);

            for (var i = 0; i < 200; i++)
            {
                ChemicalTickerHandler.TickAll();
                foreach (var ticker in sequential) ticker.Tick();
            }

            CollectionAssert.AreEqual(sequential.Select(t => t.Describe()), parallel.Select(t => t.Describe()));
        }

        [Test]
        public void TickAll_ManyMixtures_PresentsOnTheMainThread()
        {
            var tickers = Enumerable.Range(0, 24).Select(CreateTicker).ToList();
            Register(tickers);

            ChemicalTickerHandler.TickAll();

            Assert.IsTrue(tickers.All(t => t.PresentThread == Thread.CurrentThread.ManagedThreadId));
        }

        [TestCase(1)]
        [TestCase(24)]
        public void TickAll_BrokenTicker_ThrowsOnTheMainThread(int count)
        {
            var tickers = Enumerable.Range(0, count).Select(CreateTicker).ToList();
            tickers[count / 2].Fails = true;
            Register(tickers);

            var exception = Assert.Throws<InvalidOperationException>(ChemicalTickerHandler.TickAll);

            Assert.AreEqual("broken ticker", exception.Message);
        }

        [Test]
        public void ReleaseGas_GivesTheSamePhasesAsSeparatePhases()
        {
            var released = CreateTicker(0).Mixture;
            var separated = CreateTicker(0).Mixture;
            var releasedVolume = 1f;
            var separatedVolume = 1f;

            for (var i = 0; i < 400; i++)
            {
                foreach (var mixture in new[] { released, separated })
                {
                    mixture.Heat(20000f);
                    mixture.DisturbEquilibrium();
                    mixture.Tick(out _);
                }

                var gas = released.ReleaseGas(ref releasedVolume, out var gasVolume);
                var phases = separated.SeparatePhases(separatedVolume, true);
                separated = phases.LiquidMixture;
                separatedVolume = phases.LiquidVolume;

                Assert.AreEqual(separatedVolume, releasedVolume, "volume at " + i);
                Assert.AreEqual(phases.GasVolume, gasVolume, "gas volume at " + i);
                Assert.AreEqual(separated.GetTemperature(), released.GetTemperature(), "temperature at " + i);
                CollectionAssert.AreEqual(separated.GetMixtureComposition(), released.GetMixtureComposition());
                Assert.AreEqual(separated.GetMoles(Molecules.Copper), released.GetMoles(Molecules.Copper));
                if (gas == null) CollectionAssert.IsEmpty(phases.GasMixture.GetMixtureComposition());
                else CollectionAssert.AreEqual(phases.GasMixture.GetMixtureComposition(), gas.GetMixtureComposition());
            }
        }

        [Test]
        public void ReleaseGas_ReactionCreatedAfterTheLastCheck_IsStillFound()
        {
            var reactant = Molecule.Builder.Create(true).Structure(Formula.Deserialize("linear:CCCCCCCl")).Build();
            var product = Molecule.Builder.Create(true).Structure(Formula.Deserialize("linear:CCCCCCCCl")).Build();
            var mixture = Mixture.Mix(new Dictionary<Mixture, float>
            {
                { Mixture.Pure(reactant), 0.5f },
                { Mixture.Pure(Molecules.Water), 0.5f }
            }).mixture;
            var volume = 1f;
            mixture.Tick(out _);
            mixture.ReleaseGas(ref volume, out _);
            mixture.ReleaseGas(ref volume, out _);

            ReactingReaction.CreateBuilder().ID("test.created_at_runtime")
                .AddReactant(reactant).AddProduct(product).Build();
            mixture.ReleaseGas(ref volume, out _);
            mixture.DisturbEquilibrium();
            mixture.Tick(out _);

            Assert.Greater(mixture.GetMoles(product), 0f);
        }

        [Test]
        public void GetLiquidColor_BoilingMixture_IsTheColorOfTheSeparatedLiquid()
        {
            var mixture = CreateTicker(0).Mixture;
            mixture.Heat(1000000f);
            mixture.Tick(out _);

            var liquid = mixture.SeparatePhases(1f).LiquidMixture;
            liquid.UpdateColor();
            var color = mixture.GetLiquidColor();

            Assert.AreEqual(liquid.GetColor().r, color.r, 0.0001f);
            Assert.AreEqual(liquid.GetColor().g, color.g, 0.0001f);
            Assert.AreEqual(liquid.GetColor().b, color.b, 0.0001f);
            Assert.AreEqual(liquid.GetColor().a, color.a, 0.0001f);
        }
    }
}
