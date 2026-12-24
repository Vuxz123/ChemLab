using System;
using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.chemlab.engine.molecule;

namespace com.ethnicthv.chemlab.engine.equation
{
    /// <summary>
    /// Joins the steps of the simulation to the reactions that a textbook would write. What one step makes and another one
    /// uses up at once is left out, as the ions of marble in an acid.
    /// </summary>
    internal static class OverallReactions
    {
        // A Molecule that is used up nearly as fast as it is made is only there for a moment. Compared to what is made
        private const double KeptPart = 0.2;

        // Compared to the largest reaction. Smaller ones only make it longer
        private const double SmallestPart = 0.001;

        private const int MaxReactions = 40;
        private const int MaxJoins = 60;

        private class Reaction
        {
            public Dictionary<Molecule, int> Change;
            public HashSet<Molecule> Catalysts;
            public double Moles;
        }

        public static List<ReactionStep> Find(IEnumerable<ReactionStep> steps)
        {
            var reactions = Merge(steps.Select(step => new Reaction
            {
                Change = SplitStrongAcids(step.Change), Catalysts = new HashSet<Molecule>(step.Catalysts), Moles = step.Moles
            }));
            for (var i = 0; i < MaxJoins && FindIntermediate(reactions) is { } molecule; i++) reactions = Leave(reactions, molecule);
            return reactions.Select(reaction => new ReactionStep(reaction.Change, reaction.Catalysts, reaction.Moles)).ToList();
        }

        /// <summary>
        /// In water there are only the ions of these, and the ions find each other again when the equation is written.
        /// </summary>
        private static Dictionary<Molecule, int> SplitStrongAcids(IReadOnlyDictionary<Molecule, int> change)
        {
            var split = new Dictionary<Molecule, int>();
            foreach (var (molecule, count) in change)
            {
                var (ion, protons) = StrongAcids.Split(molecule);
                Add(split, ion, count);
                if (protons > 0) Add(split, Molecules.Proton, protons * count);
            }

            return split;
        }

        private static void Add(Dictionary<Molecule, int> change, Molecule molecule, int count)
        {
            count += change.GetValueOrDefault(molecule);
            if (count == 0) change.Remove(molecule);
            else change[molecule] = count;
        }

        /// <summary>
        /// Keep one of the reactions that are the same, all of them forward.
        /// </summary>
        private static List<Reaction> Merge(IEnumerable<Reaction> reactions)
        {
            var merged = new List<Reaction>();
            foreach (var reaction in reactions.Where(reaction => reaction.Change.Count > 0))
            {
                Reduce(reaction);
                if (merged.Find(other => IsSame(other, reaction, 1)) is { } same) Join(same, 1);
                else if (merged.Find(other => IsSame(other, reaction, -1)) is { } opposite) Join(opposite, -1);
                else merged.Add(reaction);

                void Join(Reaction other, int sign)
                {
                    other.Moles += sign * reaction.Moles;
                    other.Catalysts.UnionWith(reaction.Catalysts);
                }
            }

            foreach (var reaction in merged.Where(reaction => reaction.Moles < 0))
            {
                reaction.Moles = -reaction.Moles;
                reaction.Change = reaction.Change.ToDictionary(entry => entry.Key, entry => -entry.Value);
            }

            if (merged.Count == 0) return merged;
            var smallest = SmallestPart * merged.Max(reaction => reaction.Moles);
            return merged.Where(reaction => reaction.Moles > 0 && reaction.Moles >= smallest)
                .OrderByDescending(reaction => reaction.Moles).Take(MaxReactions).ToList();
        }

        private static void Reduce(Reaction reaction)
        {
            var divisor = reaction.Change.Values.Aggregate(0, Fractions.GetDivisor);
            if (divisor <= 1) return;
            reaction.Moles *= divisor;
            reaction.Change = reaction.Change.ToDictionary(entry => entry.Key, entry => entry.Value / divisor);
        }

        private static bool IsSame(Reaction first, Reaction second, int sign)
        {
            return first.Change.Count == second.Change.Count &&
                   first.Change.All(entry => second.Change.GetValueOrDefault(entry.Key) == sign * entry.Value);
        }

        private static Molecule FindIntermediate(List<Reaction> reactions)
        {
            Molecule best = null;
            var fewest = int.MaxValue;
            foreach (var molecule in reactions.SelectMany(reaction => reaction.Change.Keys).Distinct())
            {
                //Note: there is always more than enough water
                if (molecule == Molecules.Water) continue;
                var (made, used) = (Count(reactions, molecule, 1), Count(reactions, molecule, -1));
                if (made <= 0 || used <= 0 || Math.Abs(made - used) > KeptPart * Math.Max(made, used)) continue;

                var joins = reactions.Count(reaction => reaction.Change.GetValueOrDefault(molecule) > 0) *
                            reactions.Count(reaction => reaction.Change.GetValueOrDefault(molecule) < 0);
                if (joins >= fewest) continue;
                (best, fewest) = (molecule, joins);
            }

            return best;
        }

        private static double Count(List<Reaction> reactions, Molecule molecule, int sign)
        {
            return reactions.Sum(reaction => Math.Max(0, sign * reaction.Change.GetValueOrDefault(molecule)) * reaction.Moles);
        }

        /// <summary>
        /// Join each reaction that makes the Molecule with each one that uses it up, so that it is gone.
        /// </summary>
        private static List<Reaction> Leave(List<Reaction> reactions, Molecule molecule)
        {
            var (made, used) = (Count(reactions, molecule, 1), Count(reactions, molecule, -1));
            var joined = reactions.Where(reaction => !reaction.Change.ContainsKey(molecule)).ToList();
            foreach (var maker in reactions.Where(reaction => reaction.Change.GetValueOrDefault(molecule) > 0))
            foreach (var user in reactions.Where(reaction => reaction.Change.GetValueOrDefault(molecule) < 0))
            {
                var (makes, uses) = (maker.Change[molecule], -user.Change[molecule]);
                var moles = makes * maker.Moles / made * (uses * user.Moles / used) * (made + used) / 2;
                var multiple = makes / Fractions.GetDivisor(makes, uses) * uses;
                var change = new Dictionary<Molecule, int>();
                foreach (var (other, count) in maker.Change) Add(change, other, count * (multiple / makes));
                foreach (var (other, count) in user.Change) Add(change, other, count * (multiple / uses));
                joined.Add(new Reaction
                {
                    Change = change, Catalysts = new HashSet<Molecule>(maker.Catalysts.Union(user.Catalysts)), Moles = moles / multiple
                });
            }

            return Merge(joined);
        }
    }
}
