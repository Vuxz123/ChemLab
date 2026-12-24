using System;
using System.Collections.Generic;
using com.ethnicthv.chemlab.engine.molecule;

namespace com.ethnicthv.chemlab.engine.mixture
{
    public partial class Mixture
    {
        // The most that a reaction can do in a tick, as a part of the way to the equilibrium
        private const double MaxReactionPart = 0.5;

        // Compared to what there is of the reactants and products. Smaller changes would get lost, so a slow reaction waits until
        // it is this much
        private const double SmallestStep = 0.00001;

        // In seconds. A reaction that does nothing in some months does not happen
        private const double LongestWait = 1E7;

        // For each of the reactions of the check, in seconds
        private double[] _waiting;
        private List<WaterReaction> _waitingReactions;
        private bool _isReacting;

        // In moles for a liter. Less than that is only what nearly insoluble salts keep giving
        private const double SmallestReaction = 1E-9;

        /// <summary>
        /// Do the generated reactions of the metals, ions and acids.
        /// </summary>
        private void RunWaterReactions(float seconds)
        {
            _isReacting = false;
            if (_check.WaterReactions.Count == 0) return;

            //Note: metals dissolve in pure sulfuric acid too
            var solventVolume = GetWaterVolume() + GetMoles(Molecules.SulfuricAcid) / Molecules.SulfuricAcid.GetPureConcentration();
            if (solventVolume <= 0.0) return;

            if (_waitingReactions != _check.WaterReactions)
            {
                _waitingReactions = _check.WaterReactions;
                _waiting = new double[_waitingReactions.Count];
            }

            for (var i = 0; i < _waitingReactions.Count; i++)
            {
                var reaction = _waitingReactions[i];
                var equilibrium = reaction.Equilibrium;
                var moles = equilibrium.FindMoles(this, solventVolume);
                var possible = moles > 0 ? equilibrium.GetPossibleMoles(this) : equilibrium.GetPossibleMolesBack(this);
                if (Math.Abs(moles) <= Math.Max(SmallestReaction, SmallestChange * possible)) continue;

                //Note: what is left at the end reacts at once, or it would take forever
                if (reaction.KeepsTraces || Math.Abs(moles) > SmallestSolid)
                {
                    var speed = reaction.GetSpeed(this, moles < 0);
                    var smallest = Math.Min(GetSmallestStep(equilibrium), Math.Abs(moles) * MaxReactionPart);
                    if (speed * LongestWait < smallest) continue;

                    _waiting[i] += seconds;
                    if (speed * _waiting[i] < smallest)
                    {
                        _isReacting = true;
                        Journal?.Wait(equilibrium);
                        continue;
                    }

                    moles = Math.Sign(moles) * Math.Min(speed * _waiting[i], Math.Abs(moles) * MaxReactionPart);
                    _waiting[i] = 0;
                    _isReacting = true;
                }

                React(equilibrium, moles);
            }
        }

        private double GetSmallestStep(Equilibrium equilibrium)
        {
            return SmallestStep * Math.Max(FindMost(equilibrium.Reactants), FindMost(equilibrium.Products));

            double FindMost((Molecule Molecule, int Count)[] side)
            {
                var most = 0.0;
                foreach (var (molecule, count) in side)
                {
                    if (molecule != Molecules.Water) most = Math.Max(most, GetMoles(molecule) / count);
                }

                return most;
            }
        }
    }
}
