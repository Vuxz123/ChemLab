using System;
using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.chemlab.engine.mixture;
using com.ethnicthv.chemlab.engine.molecule;
using com.ethnicthv.chemlab.engine.reaction;

namespace com.ethnicthv.chemlab.engine.electric
{
    /// <summary>
    /// What takes electrons from an electrode or gives them to it. It never changes once created.
    /// </summary>
    internal sealed class ElectrodeReaction
    {
        // Of aluminum and more active metals: water always takes the electrons before their ions
        private const double LowestDepositPotential = -1.3;

        // In volts, see Electrode
        private const double OxygenOvervoltage = 0.5;
        private const double HalogenOvervoltage = 0.12;

        // In moles for a liter, as there is never nothing of an ion next to its metal
        private const double SmallestConcentration = 1E-7;

        // Right at an electrode that splits water. Chosen: the acid or the base goes away only slowly
        private const double SourPH = 3;
        private const double BasicPH = 11;

        //Note: there are only a few protons in most liquids, but water never runs out
        private static readonly ElectrodeReaction HydrogenFromAcid = new(2,
            new[] { (Molecules.Proton, 2) }, new[] { (Molecules.Hydrogen, 1) });

        private static readonly ElectrodeReaction HydrogenFromWater = new(2,
            new[] { (Molecules.Water, 2) }, new[] { (Molecules.Hydrogen, 1), (Molecules.Hydroxide, 2) });

        private static readonly ElectrodeReaction OxygenFromWater = new(4,
            new[] { (Molecules.Oxygen, 1), (Molecules.Proton, 4) }, new[] { (Molecules.Water, 2) });

        private static readonly ElectrodeReaction OxygenFromBase = new(4,
            new[] { (Molecules.Oxygen, 1), (Molecules.Water, 2) }, new[] { (Molecules.Hydroxide, 4) });

        /// <summary> The ones of water are the first </summary>
        public static readonly IReadOnlyList<ElectrodeReaction> All =
            new[] { HydrogenFromWater, OxygenFromWater, HydrogenFromAcid, OxygenFromBase }
            .Concat(RedoxCouple.All.Where(IsAtElectrode)
                .Select(couple => new ElectrodeReaction(couple.Electrons, couple.OxidizedSide, couple.ReducedSide)))
            .ToArray();

        public readonly int Electrons;

        /// <summary> With the electrons on this side </summary>
        public readonly (Molecule Molecule, int Count)[] Oxidized;

        public readonly (Molecule Molecule, int Count)[] Reduced;

        /// <summary> In kJ for a mole that takes electrons, with gases that stay in the water if they dissolve </summary>
        public readonly double Enthalpy;

        /// <summary> The metal of the electrode, null if there is none </summary>
        public readonly Molecule Metal;

        private readonly ReactionEnergy _energy;
        private readonly bool _isDeposited;

        private ElectrodeReaction(int electrons, (Molecule, int)[] oxidized, (Molecule, int)[] reduced)
        {
            Electrons = electrons;
            Oxidized = oxidized;
            Reduced = reduced;
            //Note: all of these have a known energy
            _energy = ReactionEnergy.Find(oxidized, reduced).Value;
            Enthalpy = _energy.Enthalpy + GetDissolutionEnthalpy(Reduced) - GetDissolutionEnthalpy(Oxidized);
            Metal = Reduced.Select(part => part.Molecule).FirstOrDefault(molecule => molecule.IsSolid());
            _isDeposited = -_energy.Gibbs / (electrons * RedoxCouple.Faraday) > LowestDepositPotential;
        }

        private static double GetDissolutionEnthalpy((Molecule Molecule, int Count)[] side)
        {
            return side.Sum(part => part.Count * part.Molecule.GasDissolutionEnthalpy);
        }

        private static bool IsAtElectrode(RedoxCouple couple)
        {
            if (couple.IsWaterMetal) return false;
            return couple.Reduced.IsSolid() || (couple.Oxidized.GetCharge() > 0 && couple.Reduced.GetCharge() > 0) ||
                   couple.Oxidized == Molecules.Chlorine || couple.Oxidized == Molecules.Bromine ||
                   couple.Oxidized == Molecules.Iodine;
        }

        /// <summary> Whether it makes bubbles of hydrogen or oxygen </summary>
        public bool IsOfWater => IsHydrogen || IsOxygen;

        private bool IsHydrogen => this == HydrogenFromAcid || this == HydrogenFromWater;
        private bool IsOxygen => this == OxygenFromBase || this == OxygenFromWater;

        /// <summary>
        /// The potential at which it goes neither way, in volts.
        /// </summary>
        public double GetPotential(Mixture mixture, double ph)
        {
            //Note: the water that gives a gas becomes a base or an acid right at the electrode, whatever the rest of it is
            if (this == HydrogenFromWater) ph = Math.Max(ph, BasicPH);
            if (this == OxygenFromWater) ph = Math.Min(ph, SourPH);

            var temperature = mixture.GetTemperature();
            var entropy = (_energy.Enthalpy - _energy.Gibbs) / ReactionEnergy.StandardTemperature;
            var gibbs = _energy.Enthalpy - entropy * temperature +
                        ReactionEnergy.GasConstant * temperature * (GetLogarithm(Reduced) - GetLogarithm(Oxidized));
            return -gibbs / (Electrons * RedoxCouple.Faraday);

            double GetLogarithm((Molecule Molecule, int Count)[] side)
            {
                var sum = 0.0;
                foreach (var (molecule, count) in side)
                {
                    if (molecule == Molecules.Proton) sum -= count * ph * Math.Log(10);
                    else if (molecule == Molecules.Hydroxide)
                        sum += count * (Math.Log(Mixture.GetWaterProduct(temperature)) + ph * Math.Log(10));
                    //Note: the gases are bubbles
                    else if (molecule.IsIon())
                        sum += count * Math.Log(Math.Max(SmallestConcentration, mixture.GetConcentration(molecule)));
                }

                return sum;
            }
        }

        /// <summary> How many volts more it needs before it starts </summary>
        public double GetOvervoltage(Electrode electrode)
        {
            if (IsHydrogen) return electrode.HydrogenOvervoltage;
            if (IsOxygen) return OxygenOvervoltage;
            return Metal == null ? HalogenOvervoltage : 0;
        }

        /// <summary>
        /// The most moles that can take electrons, or give them, with what the liquid and the electrode have. Water never
        /// runs out, and the gases are gone already.
        /// </summary>
        /// <param name="concentration"> Of what there is the least in the liquid, for a mole of the reaction </param>
        public double GetPossibleMoles(Mixture mixture, float volume, Electrode electrode, bool takesElectrons,
            out double concentration)
        {
            concentration = double.MaxValue;
            if (takesElectrons && Metal != null && !_isDeposited) return 0;

            var possible = double.MaxValue;
            foreach (var (molecule, count) in takesElectrons ? Oxidized : Reduced)
            {
                if (molecule == Molecules.Water) continue;
                if (molecule == Molecules.Hydrogen || molecule == Molecules.Oxygen) return 0;
                if (molecule.IsSolid())
                {
                    possible = Math.Min(possible, electrode.GetMoles(molecule) / count);
                    continue;
                }

                possible = Math.Min(possible, (double)mixture.GetMoles(mixture.FindSame(molecule)) * volume / count);
                concentration = Math.Min(concentration, mixture.GetConcentration(molecule) / count);
            }

            return possible;
        }
    }
}
