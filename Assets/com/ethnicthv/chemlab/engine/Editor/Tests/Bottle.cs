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

        public Bottle Wait(float seconds)
        {
            for (var i = 0; i < seconds * 20; i++)
            {
                if (!KeepsHeat) Mixture.SetTemperature(Temperature);
                Mixture.Tick(out var shouldUpdate);
                if (!shouldUpdate) continue;

                var gas = Mixture.ReleaseGas(ref _volume, out var gasVolume);
                if (gas == null) continue;
                foreach (var molecule in gas.GetMolecules())
                    _gas[molecule] = Gas(molecule) + gas.GetMoles(molecule) * gasVolume;
            }

            return this;
        }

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
