using System;
using System.Collections.Generic;
using com.ethnicthv.chemlab.engine.molecule;

namespace com.ethnicthv.chemlab.engine.mixture
{
    public partial class Mixture
    {
        // Oxygen is not in the content, as it would be in every glass of water. Only what is missing until the water is full of it is
        // counted, in moles for a liter. Water that is poured has all of it again
        private double _missingOxygen;

        // For each of the reactions, the moles that are too few to change the content yet
        private double[] _airMoles;
        private List<AirReaction> _airReactions;

        /// <summary>
        /// Let the oxygen of the air react that the water took. As it only comes slowly through the surface, most reactions wait for it.
        /// </summary>
        private void MeetAir(double seconds, double waterVolume, double depth)
        {
            _missingOxygen *= Math.Exp(-GetSurfaceSpeed() / depth * seconds);
            if (!_isMixtureChecked || _check.AirReactions.Count == 0) return;
            if (_airReactions != _check.AirReactions)
            {
                _airReactions = _check.AirReactions;
                _airMoles = new double[_airReactions.Count];
            }

            for (var i = 0; i < _airReactions.Count; i++)
            {
                var reaction = _airReactions[i];
                var oxygen = AirReaction.GetMostOxygen(_temperature) - _missingOxygen;
                if (oxygen <= 0) return;

                var possible = double.MaxValue;
                foreach (var (molecule, count) in reaction.Reactants) possible = Math.Min(possible, GetMoles(molecule) / (double)count);

                var moles = Math.Min(reaction.GetSpeed(this, oxygen) * seconds, oxygen * waterVolume / reaction.Oxygen);
                moles = Math.Min(moles, possible - _airMoles[i]);
                if (moles <= 0) continue;
                _missingOxygen += moles * reaction.Oxygen / waterVolume;
                _airMoles[i] += moles;

                if (_airMoles[i] < SmallestStep * possible)
                {
                    Journal?.Wait(reaction);
                    continue;
                }

                moles = _airMoles[i];
                _airMoles[i] = 0;
                Journal?.Add(reaction, moles);
                foreach (var (molecule, count) in reaction.Reactants) AddMoles(molecule, (float)(-moles * count), SolidForm.Precipitate, out _);
                foreach (var (molecule, count) in reaction.Products) AddMoles(molecule, (float)(moles * count), SolidForm.Precipitate, out _);
                Heat((float)(-reaction.Enthalpy * 1000.0 * moles));
                _equilibrium = false;
                //Note: the list can be another one now
                if (!_isMixtureChecked) return;
            }
        }
    }
}
