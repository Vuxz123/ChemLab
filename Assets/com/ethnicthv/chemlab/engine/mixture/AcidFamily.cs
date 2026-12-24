using System;
using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.chemlab.engine.molecule;
using com.ethnicthv.chemlab.engine.reaction;

namespace com.ethnicthv.chemlab.engine.mixture
{
    /// <summary>
    /// The Molecules that differ only by their protons, as sulfate, hydrogensulfate and sulfuric acid. It never changes
    /// once created.
    /// </summary>
    internal sealed class AcidFamily
    {
        /// <summary> Each one has a proton more than the one before </summary>
        public readonly Molecule[] Members;

        /// <summary> The most members that a family can have </summary>
        public const int MaxMembers = 4;

        /// <summary> A metal ion that makes water sour, null for all other families </summary>
        public readonly Molecule Metal;

        /// <summary>
        /// The member that a hydroxide of a metal leaves, when it takes all the protons that it can get from the water: the metal ion
        /// itself, and hydrogencarbonate becomes carbon dioxide, but acetate stays
        /// </summary>
        public readonly int SourMember;

        private readonly List<AcidPair> _pairs;

        // To make each member from the first one and protons
        private readonly double[] _enthalpies;
        private readonly int[] _waters;

        private AcidFamily(List<AcidPair> pairs)
        {
            Members = pairs.Select(pair => pair.Base).Append(pairs[^1].Acid).ToArray();
            _pairs = pairs;
            Metal = pairs[^1].IsMetalIon ? pairs[^1].Acid : null;
            SourMember = Metal != null ? pairs.Count : pairs.Count(pair => pair.HasStrongBase);
            _enthalpies = new double[Members.Length];
            _waters = new int[Members.Length];
            for (var i = 1; i < Members.Length; i++)
            {
                _enthalpies[i] = _enthalpies[i - 1] - pairs[i - 1].Enthalpy;
                _waters[i] = _waters[i - 1] + pairs[i - 1].Water;
            }
        }

        /// <summary>
        /// The families that have a member in the Mixture.
        /// </summary>
        public static List<AcidFamily> FindAll(ICollection<Molecule> fluids)
        {
            var families = new List<AcidFamily>();
            var all = OrganicAcids.AddTo(AcidPair.All, fluids);
            foreach (var first in all)
            {
                if (all.Any(pair => pair.Acid == first.Base)) continue;

                var pairs = new List<AcidPair>();
                for (var next = first; next != null; next = all.FirstOrDefault(pair => pair.Base == next.Acid))
                {
                    pairs.Add(next);
                }

                var family = new AcidFamily(pairs);
                if (family.Members.Any(fluids.Contains)) families.Add(family);
            }

            return families;
        }

        /// <summary>
        /// The metal ions that lost a proton. There can be nearly nothing left of the ion itself, but it can still make a solid.
        /// </summary>
        public static IEnumerable<Molecule> FindHeldIons(ICollection<Molecule> fluids)
        {
            return AcidPair.All.Where(pair => pair.IsMetalIon && fluids.Contains(pair.Base)).Select(pair => pair.Acid);
        }

        /// <summary> Whether a metal ion with a hydroxide, that makes no solids of its own </summary>
        public static bool IsHeldIon(Molecule ion) => FindMetal(ion) != null;

        /// <returns> The metal ion that this one is without a proton, null for all others </returns>
        public static Molecule FindMetal(Molecule ion)
        {
            foreach (var pair in AcidPair.All)
            {
                if (pair.IsMetalIon && pair.Base == ion) return pair.Acid;
            }

            return null;
        }

        /// <summary>
        /// Write the constant of each member, the first one has none.
        /// </summary>
        /// <param name="temperature"> in kelvins </param>
        public void FindConstants(double temperature, Span<double> constants)
        {
            for (var i = 1; i < Members.Length; i++) constants[i] = _pairs[i - 1].GetConstant(temperature);
        }

        /// <summary> In kJ for a mole, compared to the first member with free protons </summary>
        public double GetEnthalpy(int member) => _enthalpies[member];

        /// <summary> How this member loses its proton, the first one has none </summary>
        public AcidPair GetPair(int member) => _pairs[member - 1];

        /// <summary> The molecules of water that a mole gives when it is made from the first member </summary>
        public int GetWater(int member) => _waters[member];

        /// <summary>
        /// The part of the family that is this member.
        /// </summary>
        /// <param name="constants"> See <see cref="FindConstants"/> </param>
        /// <param name="smallestPart"> It is 0 for the members with less than that, and the others share their part </param>
        public double GetPart(int member, double acidity, ReadOnlySpan<double> constants, double smallestPart)
        {
            var (weight, total, own) = (1.0, 1.0, 1.0);
            for (var i = 1; i < Members.Length; i++)
            {
                weight *= acidity / constants[i];
                total += weight;
                if (i == member) own = weight;
            }

            var smallest = smallestPart * total;
            if (own < smallest) return 0;

            weight = 1;
            var kept = weight < smallest ? 0 : weight;
            for (var i = 1; i < Members.Length; i++)
            {
                weight *= acidity / constants[i];
                if (weight >= smallest) kept += weight;
            }

            return own / kept;
        }

        /// <summary>
        /// How many protons a mole of the family holds.
        /// </summary>
        public double GetProtons(double acidity, ReadOnlySpan<double> constants)
        {
            var (weight, total, protons) = (1.0, 1.0, 0.0);
            for (var i = 1; i < Members.Length; i++)
            {
                weight *= acidity / constants[i];
                total += weight;
                protons += i * weight;
            }

            return protons / total;
        }
    }
}
