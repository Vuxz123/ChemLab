using System;

namespace com.ethnicthv.chemlab.engine.mixture
{
    public partial class Mixture
    {
        // The most that a reaction can do in a tick, as a part of the way to the equilibrium
        private const double MaxRedoxPart = 0.5;

        // In moles for a liter. Less than that is only what nearly insoluble salts keep giving
        private const double SmallestRedox = 1E-9;

        /// <summary>
        /// Move the electrons between the metals, their ions and the acids in the water.
        /// </summary>
        private void RunRedox()
        {
            if (_check.Redox.Count == 0) return;

            var waterVolume = GetWaterVolume();
            if (waterVolume <= 0.0) return;

            foreach (var reaction in _check.Redox)
            {
                var equilibrium = reaction.Equilibrium;
                var moles = equilibrium.FindMoles(this, waterVolume);
                var possible = moles > 0 ? equilibrium.GetPossibleMoles(this) : equilibrium.GetPossibleMolesBack(this);
                if (Math.Abs(moles) <= Math.Max(SmallestRedox, SmallestChange * possible)) continue;

                //Note: what is left at the end reacts at once, or it would take forever
                if (Math.Abs(moles) > SmallestSolid)
                {
                    var speed = reaction.GetSpeed(this, moles < 0) / TicksPerSecond;
                    moles = Math.Sign(moles) * Math.Min(speed, Math.Abs(moles) * MaxRedoxPart);
                }

                React(equilibrium, moles);
                Heat((float)(-reaction.Enthalpy * 1000.0 * moles));
            }
        }
    }
}
