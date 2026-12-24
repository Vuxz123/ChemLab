using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using com.ethnicthv.chemlab.engine.electric;
using com.ethnicthv.chemlab.engine.mixture;
using com.ethnicthv.chemlab.engine.molecule;
using NUnit.Framework;

namespace com.ethnicthv.chemlab.engine.tests
{
    /// <summary>
    /// Measures how long a tick takes and writes it to the console. It never fails because of the time, as that depends on
    /// the computer. The command line runs it with all of the tests, the Test Runner window only when it is selected.
    /// </summary>
    [Explicit]
    [Category("Benchmark")]
    public class TickBenchmark
    {
        private const int Rounds = 15;
        private const int Ticks = 200;

        private static readonly Dictionary<string, Func<Mixture>> Mixtures = new()
        {
            ["water"] = () => Create(),
            ["acetic acid"] = () => Create((Molecules.AceticAcid, 1)),
            ["buffer"] = () => Create((Molecules.AceticAcid, 0.5f), (Molecules.SodiumIon, 0.3f), (Molecules.Hydroxide, 0.3f)),
            ["dissolving salt"] = () => Create((SaltCatalog.Get(Molecules.SodiumIon, Molecules.Chloride), 3)),
            ["precipitate"] = () => Create((Molecules.SilverIon, 0.1f), (Molecules.Nitrate, 0.1f),
                (Molecules.SodiumIon, 0.1f), (Molecules.Chloride, 0.1f)),
            ["many ions"] = () => Create((Molecules.SilverIon, 0.1f), (Molecules.Copper2Ion, 0.1f), (Molecules.Nitrate, 0.4f),
                (Molecules.SodiumIon, 0.3f), (Molecules.Chloride, 0.2f), (Molecules.Carbonate, 0.05f)),
            ["copper with ammonia"] = () => Create((Molecules.Copper2Ion, 0.1f), (Molecules.Sulfate, 0.1f), (Molecules.Ammonia, 0.5f)),
            ["zinc in acid"] = () => Create((Molecules.Zinc, 1), (Molecules.Proton, 1), (Molecules.Chloride, 1))
        };

        private static IEnumerable<string> Names => Mixtures.Keys;

        private static Mixture Create(params (Molecule Molecule, float Moles)[] content)
        {
            var mixture = Mixture.CreateMixture();
            mixture.AddMoles(Molecules.Water, 55, out _);
            foreach (var (molecule, moles) in content) mixture.AddMoles(molecule, moles, out _);
            return mixture;
        }

        [TestCaseSource(nameof(Names))]
        public void Tick(string name)
        {
            Run(Mixtures[name]);
            var times = new List<double>();
            for (var round = 0; round < Rounds; round++) times.Add(Run(Mixtures[name]));

            //Note: the fastest round is the one that other programs disturbed the least
            UnityEngine.Debug.Log($"BENCH {name}: {times.Min():F1} us for a tick, usually {times.OrderBy(t => t).ElementAt(Rounds / 2):F1}");
        }

        [Test]
        public void Cell()
        {
            var (first, second) = (Mixtures["zinc in acid"](), Mixtures["copper with ammonia"]());
            var cell = new ElectricCell(Electrode.Create(Molecules.Copper, 1), Electrode.Create(Molecules.Zinc, 1));
            var times = new List<double>();
            for (var round = 0; round <= Rounds; round++)
            {
                var watch = Stopwatch.StartNew();
                for (var i = 0; i < Ticks; i++) cell.Step(first, 1, second, 1, 0, 1, 0.05f);
                //Note: the first one compiles the code
                if (round > 0) times.Add(watch.Elapsed.TotalMilliseconds * 1000 / Ticks);
            }

            UnityEngine.Debug.Log($"BENCH electric cell: {times.Min():F1} us for a step, usually {times.OrderBy(t => t).ElementAt(Rounds / 2):F1}");
        }

        private static double Run(Func<Mixture> create)
        {
            var mixture = create();
            var volume = 1f;
            var watch = Stopwatch.StartNew();
            for (var i = 0; i < Ticks; i++)
            {
                //Note: as in a bottle that is not at rest
                mixture.DisturbEquilibrium();
                mixture.Tick(out var shouldUpdate);
                if (shouldUpdate) mixture.ReleaseGas(ref volume, out _);
            }

            return watch.Elapsed.TotalMilliseconds * 1000 / Ticks;
        }
    }
}
