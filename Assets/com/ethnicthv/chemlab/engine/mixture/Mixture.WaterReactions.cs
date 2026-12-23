using System;
using com.ethnicthv.chemlab.engine.molecule;

namespace com.ethnicthv.chemlab.engine.mixture
{
    public partial class Mixture
    {
        // The most that a reaction can do in a tick, as a part of the way to the equilibrium
        private const double MaxReactionPart = 0.5;

        // In moles for a liter. Less than that is only what nearly insoluble salts keep giving
        private const double SmallestReaction = 1E-9;

        /// <summary>
        /// Do the generated reactions of the metals, ions and acids.
        /// </summary>
        private void RunWaterReactions()
        {
            if (_check.WaterReactions.Count == 0) return;

            //Note: metals dissolve in pure sulfuric acid too
            var solventVolume = GetWaterVolume() + GetMoles(Molecules.SulfuricAcid) / Molecules.SulfuricAcid.GetPureConcentration();
            if (solventVolume <= 0.0) return;

            foreach (var reaction in _check.WaterReactions)
            {
                var equilibrium = reaction.Equilibrium;
                var moles = equilibrium.FindMoles(this, solventVolume);
                var possible = moles > 0 ? equilibrium.GetPossibleMoles(this) : equilibrium.GetPossibleMolesBack(this);
                if (Math.Abs(moles) <= Math.Max(SmallestReaction, SmallestChange * possible)) continue;

                //Note: what is left at the end reacts at once, or it would take forever
                if (Math.Abs(moles) > SmallestSolid)
                {
                    var speed = reaction.GetSpeed(this, moles < 0) / TicksPerSecond;
                    moles = Math.Sign(moles) * Math.Min(speed, Math.Abs(moles) * MaxReactionPart);
                }

                React(equilibrium, moles);
                Heat((float)(-reaction.Enthalpy * 1000.0 * moles));
            }
        }
    }
}
