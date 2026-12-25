using System;
using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.chemlab.engine.api.element;
using com.ethnicthv.chemlab.engine.molecule;

namespace com.ethnicthv.chemlab.engine.reaction
{
    /// <summary>
    /// An acid and what is left of it without a proton. They change into each other as fast as they meet water, so only
    /// the equilibrium matters.
    /// </summary>
    public sealed class AcidPair
    {
        private static readonly List<AcidPair> Pairs = new();

        public static IReadOnlyList<AcidPair> All => Pairs;

        public readonly Molecule Acid;
        public readonly Molecule Base;

        // At 25 degrees
        private readonly double _constant;

        /// <summary> In kJ for a mole of the acid that loses its proton </summary>
        public readonly double Enthalpy;

        /// <summary> The molecules of water that the acid takes to lose its proton, as carbon dioxide does </summary>
        public readonly int Water;

        /// <summary> A metal ion, whose water loses the proton. Its base is the ion with one hydroxide </summary>
        public readonly bool IsMetalIon;

        /// <summary> Whether the base takes protons even from water that is only a little sour, as hydrogencarbonate does </summary>
        public bool HasStrongBase => !IsMetalIon && _constant <= WeakestAcid;

        // A pKa of 6. Chosen: ammonia and carbonate make hydroxides of metals, but acetate does not
        private const double WeakestAcid = 1E-6;

        private AcidPair(Molecule acid, Molecule conjugateBase, double pKa, double? enthalpy)
        {
            Acid = acid;
            Base = conjugateBase;
            IsMetalIon = acid.GetAtoms().Count == 1 && acid.GetAtoms()[0].GetProperty().Group == ElementGroup.Metals;
            _constant = Math.Pow(10, -pKa);
            Water = conjugateBase.GetMolecularFormula().GetValueOrDefault(Element.Oxygen) -
                    acid.GetMolecularFormula().GetValueOrDefault(Element.Oxygen);
            Enthalpy = enthalpy ?? ReactionEnergy.Find(new[] { (acid, 1), (Molecules.Water, Water) },
                           new[] { (conjugateBase, 1), (Molecules.Proton, 1) })?.Enthalpy
                       //Note: the published energies are the ones of the gas, but here it is in the water
                       + conjugateBase.GasDissolutionEnthalpy - acid.GasDissolutionEnthalpy ??
                       throw new ArgumentException("The heat of " + acid.GetFullID() + " is not known");
        }

        /// <summary>
        /// The concentration of protons at which there is as much of the acid as of the base.
        /// </summary>
        /// <param name="temperature"> in kelvins </param>
        public double GetConstant(double temperature)
        {
            //Note: the heat of a strong acid is mostly the one of mixing it with water, and it is strong at any temperature
            return _constant >= 1 ? _constant : ReactionEnergy.ChangeConstant(_constant, Enthalpy, temperature);
        }

        /// <summary> One that is only used by those who ask for it, see <see cref="OrganicAcids"/> </summary>
        internal static AcidPair Create(Molecule acid, Molecule conjugateBase, double pKa, double enthalpy)
        {
            return new AcidPair(acid, conjugateBase, pKa, enthalpy);
        }

        internal static AcidPair Register(Molecule acid, Molecule conjugateBase, double pKa, double? enthalpy)
        {
            var pair = new AcidPair(acid, conjugateBase, pKa, enthalpy);
            Pairs.Add(pair);
            return pair;
        }
    }
}
