using System;
using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.chemlab.engine.api.reaction;
using com.ethnicthv.chemlab.engine.mixture;
using com.ethnicthv.chemlab.engine.molecule;
using com.ethnicthv.chemlab.engine.reaction;
using com.ethnicthv.chemlab.engine.solid;

namespace com.ethnicthv.chemlab.engine.equation
{
    /// <summary>
    /// Remembers the reactions of the last moments. A Mixture without a journal does not lose any time with it.
    /// </summary>
    public sealed class ReactionJournal
    {
        // With 20 ticks for each second, the sum of what is kept is about what happens in a second
        private const double KeptPart = 0.95;

        // In moles
        private const double Forgotten = 1E-10;

        private static readonly object WaterKey = new();
        private static readonly Molecule[] NoCatalysts = { };

        private readonly Dictionary<object, Entry> _entries = new();
        private readonly List<object> _oldKeys = new();

        private class Entry
        {
            public Dictionary<Molecule, int> Change;
            public Molecule[] Catalysts = NoCatalysts;
            public double Moles;
            public double LastStep;
            public bool IsWaiting;
        }

        public bool IsEmpty => _entries.Count == 0;

        /// <summary>
        /// Forget a part of it, once for each tick.
        /// </summary>
        public void Advance()
        {
            _oldKeys.Clear();
            foreach (var (key, entry) in _entries)
            {
                var moles = entry.Moles * KeptPart;
                if (!entry.IsWaiting || Math.Abs(moles) > Math.Abs(entry.LastStep)) entry.Moles = moles;
                entry.IsWaiting = false;
                if (Math.Abs(entry.Moles) < Forgotten) _oldKeys.Add(key);
            }

            foreach (var key in _oldKeys) _entries.Remove(key);
        }

        public void Clear() => _entries.Clear();

        public List<ReactionStep> GetSteps()
        {
            return _entries.Values.Select(entry => new ReactionStep(entry.Change, entry.Catalysts, entry.Moles)).ToList();
        }

        internal void Add(IReactingReaction reaction, double moles)
        {
            if (AddMoles(reaction, moles)) return;
            Add(reaction, moles, reaction.GetReactants().Select(molecule => (molecule, reaction.GetReactantMolarRatio(molecule))),
                reaction.GetProducts().Select(molecule => (molecule, reaction.GetProductMolarRatio(molecule))));
            _entries[reaction].Catalysts = reaction.GetOrders().Keys.Where(reaction.IsMoleculeCatalyst).ToArray();
        }

        internal void Add(Equilibrium equilibrium, double moles)
        {
            if (!AddMoles(equilibrium, moles)) Add(equilibrium, moles, equilibrium.Reactants, equilibrium.Products);
        }

        /// <param name="moles"> How much of the acid lost its proton </param>
        internal void Add(AcidPair pair, double moles)
        {
            //Note: an equation has the metal ion itself. The ion that lost a proton counts as the metal ion and a hydroxide
            if (pair.IsMetalIon)
            {
                AddWater(-moles);
                return;
            }

            if (AddMoles(pair, moles)) return;
            Add(pair, moles, new[] { (pair.Acid, 1), (Molecules.Water, pair.Water) }, new[] { (pair.Base, 1), (Molecules.Proton, 1) });
        }

        /// <param name="moles"> How much water the protons made with the hydroxide </param>
        internal void AddWater(double moles)
        {
            if (AddMoles(WaterKey, moles)) return;
            Add(WaterKey, moles, new[] { (Molecules.Proton, 1), (Molecules.Hydroxide, 1) }, new[] { (Molecules.Water, 1) });
        }

        internal void Add(MetalComplex complex, double moles)
        {
            if (AddMoles(complex, moles)) return;
            Add(complex, moles, new[] { (complex.Metal, 1), (Molecules.Ammonia, complex.Count) }, new[] { (complex.Complex, 1) });
        }

        internal void Add(AirReaction reaction, double moles)
        {
            if (!AddMoles(reaction, moles))
                Add(reaction, moles, reaction.Reactants.Append((Molecules.Oxygen, reaction.Oxygen)), reaction.Products);
        }

        internal void Add(HeatReaction reaction, double moles)
        {
            var (reactants, products) = reaction.Equation;
            moles /= reactants[0].Count;
            if (!AddMoles(reaction, moles)) Add(reaction, moles, reactants, products);
        }

        private bool AddMoles(object key, double moles)
        {
            if (moles == 0) return true;
            if (!_entries.TryGetValue(key, out var entry)) return false;
            entry.Moles += moles;
            entry.LastStep = moles;
            return true;
        }

        /// <summary>
        /// Do not forget the last step of a reaction that is so slow that it only does one now and then.
        /// </summary>
        /// <param name="reaction"> What was given to Add </param>
        internal void Wait(object reaction)
        {
            if (_entries.TryGetValue(reaction, out var entry)) entry.IsWaiting = true;
        }

        private void Add(object key, double moles, IEnumerable<(Molecule Molecule, int Count)> reactants,
            IEnumerable<(Molecule Molecule, int Count)> products)
        {
            var change = new Dictionary<Molecule, int>();
            foreach (var (molecule, count) in reactants) change[molecule] = change.GetValueOrDefault(molecule) - count;
            foreach (var (molecule, count) in products) change[molecule] = change.GetValueOrDefault(molecule) + count;
            _entries.Add(key, new Entry { Change = change, Moles = moles, LastStep = moles });
        }
    }
}
