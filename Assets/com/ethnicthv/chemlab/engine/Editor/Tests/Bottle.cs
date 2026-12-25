using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.chemlab.engine.formula;
using com.ethnicthv.chemlab.engine.mixture;
using com.ethnicthv.chemlab.engine.molecule;

namespace com.ethnicthv.chemlab.engine.tests
{
    /// <summary>
    /// An open bottle that keeps its temperature and counts the gas that leaves it.
    /// </summary>
    internal class Bottle
    {
        public readonly Mixture Mixture = Mixture.CreateMixture();
        public float Temperature = 298.15f;
        public bool KeepsHeat;

        /// <summary> Most tests are about where a reaction stops, so the solids should dissolve soon </summary>
        public float Stirring = 1;

        private readonly Dictionary<Molecule, float> _gas = new();
        private float _volume = 1;

        public float Volume => _volume;

        /// <summary> With nearly a liter of water </summary>
        public Bottle(params (Molecule Molecule, float Moles)[] content) : this(55, content)
        {
        }

        public Bottle(float water, (Molecule Molecule, float Moles)[] content)
        {
            if (water > 0) Mixture.AddMoles(Molecules.Water, water, out _);
            foreach (var (molecule, moles) in content) Mixture.AddMoles(molecule, moles, out _);
        }

        public void Add(Molecule molecule, float moles)
        {
            Mixture.AddMoles(molecule, moles / _volume, out _);
            Mixture.DisturbEquilibrium();
        }

        /// <param name="step"> The seconds of a tick. Reactions that take hours do not need the normal ones </param>
        public Bottle Wait(float seconds, float step = TickClock.SecondsPerTick)
        {
            for (var i = 0; i < seconds / step; i++)
            {
                if (!KeepsHeat) Mixture.SetTemperature(Temperature);
                Mixture.Stirring = Stirring;
                Mixture.Tick(out var shouldUpdate, step);
                if (!shouldUpdate) continue;

                var gas = Mixture.ReleaseGas(ref _volume, out var gasVolume);
                if (gas == null) continue;
                foreach (var molecule in gas.GetMolecules())
                    _gas[molecule] = Gas(molecule) + gas.GetMoles(molecule) * gasVolume;
            }

            return this;
        }

        public Bottle WaitHours(float hours) => Wait(hours * 3600, 30);

        public float Moles(Molecule molecule) => Mixture.GetMoles(molecule) * _volume;

        /// <summary> The moles that left the bottle </summary>
        public float Gas(Molecule molecule) => _gas.GetValueOrDefault(molecule);

        /// <summary> The moles in the bottle and the ones that left it </summary>
        public float All(Molecule molecule) => Moles(molecule) + Gas(molecule);

        public float TotalCharge() => Mixture.GetMolecules().Sum(molecule => molecule.GetCharge() * Moles(molecule));

        public static Molecule Read(string code)
        {
            return Molecule.Builder.Create(true).Structure(Formula.Deserialize(code)).Build();
        }
    }
}
