using System;
using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.chemlab.engine.mixture;
using com.ethnicthv.chemlab.engine.molecule;

namespace com.ethnicthv.chemlab.client.game
{
    /// <summary>
    /// Makes an even stream of the gas that comes out of a tube in puffs, for solids that take one gas only.
    /// </summary>
    public class LedGas
    {
        // In seconds of the player
        private const double Smoothing = 0.5;

        // In moles for a second. Less than that does not keep the air away
        private const double SmallestFlow = 1E-7;

        private readonly Dictionary<Molecule, double> _moles = new();

        public void Add(Mixture gas, float volume)
        {
            foreach (var (molecule, concentration) in gas.GetMixtureComposition())
                if (concentration > 0) _moles[molecule] = _moles.GetValueOrDefault(molecule) + concentration * (double)volume;
        }

        /// <param name="seconds"> Of the player </param>
        /// <param name="labSeconds"> Of the laboratory, in the same time </param>
        /// <returns> The main gas and its flow in moles for a second of the laboratory, null if nothing comes </returns>
        public (Molecule Gas, double Flow) Next(double seconds, double labSeconds)
        {
            //Note: the steam goes along with every gas from a solution, it matters only when it is alone
            var gas = _moles.OrderBy(entry => entry.Key == Molecules.Water).ThenByDescending(entry => entry.Value)
                .Select(entry => entry.Key).FirstOrDefault();
            if (gas == null) return (null, 0);

            var part = 1 - Math.Exp(-seconds / Smoothing);
            var flow = _moles[gas] * part / labSeconds;
            foreach (var molecule in _moles.Keys.ToList()) _moles[molecule] *= 1 - part;
            if (flow >= SmallestFlow) return (gas, flow);
            _moles.Clear();
            return (null, 0);
        }

        public void Clear() => _moles.Clear();
    }
}
