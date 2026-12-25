using System;
using System.Collections.Generic;
using com.ethnicthv.chemlab.engine.molecule;
using com.ethnicthv.chemlab.engine.reaction;

namespace com.ethnicthv.chemlab.engine.mixture
{
    // Liquids that are mixed boil together at one temperature, and their steam holds something of all of them. Only what is a gas at
    // room temperature leaves at its own boiling point
    public partial class Mixture
    {
        // The water in a solution full of salt still has this part of its vapor pressure. The one of table salt, and taken for all
        private const double LeastPart = 0.75;

        // Two liquids that do not mix boil earlier than each of them, but never by more than this, in kelvins
        private const float MostEarlier = 30;

        // The part of the liquid that boils until the rest is looked at again, as it has another content then
        private const double BoilingStep = 0.05;

        // Then the rest boils at once
        private const int MostBoilingSteps = 200;
        private const int MostNewtonSteps = 30;
        private const double NewtonPrecision = 1E-5;

        // The last bit is only a rounding error
        private const double SmallestLiquid = 1E-6;

        // A liquid that is hotter than it can be boils at once, in kelvins
        private const float MostOverheating = 0.01F;

        [ThreadStatic] private static List<LiquidPart> _liquids;

        // Of hydrochloric acid, in moles for a kilogram of water. From here on it gives more hydrogen chloride than steam
        private const double FumingMolality = 7;

        // Hydrogen chloride that boiled out of the acid, in moles for a liter. It is not in the content, as the water there would take
        // it back before somebody calls ReleaseGas
        private float _escapedAcid;

        // The lowest one of all liquids alone, so nothing has to be calculated far below it
        private float _lowestBoilingPoint = float.MaxValue;

        private struct LiquidPart
        {
            public Molecule Molecule;
            public double Moles;

            // Compared to the vapor pressure that it has alone. For the ions of hydrochloric acid it is their molality
            public double Activity;
            public double Pressure;

            public bool IsAcid => Molecule == Molecules.HydrochloricAcid;

            /// <returns> In atmospheres </returns>
            public double GetPressure(double temperature)
            {
                return IsAcid ? AcidFumes.GetPressure(Activity, temperature) : Activity * Molecule.GetVaporPressure(temperature);
            }

            /// <summary> See <see cref="Molecule.GetVaporSlope"/> </summary>
            public double GetSlope()
            {
                return IsAcid ? AcidFumes.GetEnthalpy(Activity) / ReactionEnergy.GasConstant : Molecule.GetVaporSlope();
            }

            /// <returns> In J for a mole </returns>
            public double GetLatentHeat()
            {
                return IsAcid ? AcidFumes.GetEnthalpy(Activity) * 1000 : Molecule.GetLatentHeat();
            }
        }

        private enum Layer
        {
            Both,
            Upper
        }

        /// <returns> In kelvins when the liquid begins to boil, <see cref="float.MaxValue"/> if there is none </returns>
        public float GetBoilingPoint()
        {
            FindActivities(Layer.Both);
            return FindBubblePoint();
        }

        internal bool IsAllGas(Molecule molecule)
        {
            return _states.GetValueOrDefault(molecule) >= 1;
        }

        private bool CanBoilAt(float temperature)
        {
            return temperature > _lowestBoilingPoint - MostEarlier || GetFumingMolality() > FumingMolality;
        }

        /// <summary>
        /// Whether a molecule is a gas when it gets into this. With other liquids it stays one, even above its own boiling point.
        /// </summary>
        private bool BecomesGas(Molecule molecule)
        {
            if (GetBoilingPoint(molecule) >= _temperature) return false;
            if (!molecule.BoilsWithOthers) return true;
            foreach (var (other, moles) in _mixtureComposition)
            {
                if (moles > 0 && other.BoilsWithOthers && _states[other] < 1) return false;
            }

            return true;
        }

        /// <summary>
        /// Find how much each liquid wants to become a gas, into <see cref="_liquids"/>.
        /// </summary>
        private void FindActivities(Layer layer)
        {
            _liquids ??= new List<LiquidPart>();
            _liquids.Clear();
            var hasOil = TryFindOil(out var organic, out var total);
            if (!hasOil)
            {
                AddLayer(_ => 1);
                AddAcid();
                return;
            }

            var isOilAbove = IsOilAbove(organic, total);
            if (layer == Layer.Both || isOilAbove) AddLayer(molecule => GetOrganicPart(molecule, organic, total - organic));
            if (layer == Layer.Both || !isOilAbove) AddLayer(molecule => 1 - GetOrganicPart(molecule, organic, total - organic));
            if (layer == Layer.Both) JoinLayers();
            if (layer == Layer.Both || !isOilAbove) AddAcid();
        }

        private void AddAcid()
        {
            var molality = GetFumingMolality();
            if (AcidFumes.GetPressure(molality, _temperature) <= 0) return;
            var moles = Math.Min(GetMoles(Molecules.Proton), GetMoles(Molecules.Chloride));
            _liquids.Add(new LiquidPart { Molecule = Molecules.HydrochloricAcid, Moles = moles, Activity = molality });
        }

        private void AddLayer(Func<Molecule, double> getPart)
        {
            double liquid = 0, solutes = 0, sizes = 0, water = 0, repulsion = 0;
            foreach (var (molecule, all) in _mixtureComposition)
            {
                var moles = all * (1.0 - _states[molecule]) * getPart(molecule);
                if (moles <= 0) continue;
                if (!molecule.BoilsWithOthers)
                {
                    solutes += moles;
                    continue;
                }

                liquid += moles;
                var attraction = Attraction.Get(molecule);
                sizes += moles * attraction.Size;
                repulsion += moles * attraction.Size * attraction.Repulsion;
                if (attraction.Repulsion == 0) water += moles * attraction.Size;
            }

            if (liquid <= 0) return;

            //Note: the ions of hydrochloric acid are measured, so they are not counted with the others
            var molality = GetFumingMolality();
            solutes = Math.Max(0, solutes - 2 * molality * GetWaterKilograms());
            water /= sizes;
            repulsion /= sizes;
            var particles = liquid + Math.Min(solutes, liquid * (1 / LeastPart - 1));
            foreach (var (molecule, all) in _mixtureComposition)
            {
                var part = getPart(molecule);
                var moles = all * (1.0 - _states[molecule]) * part;
                if (moles <= 0 || !molecule.BoilsWithOthers) continue;
                var attraction = Attraction.Get(molecule);
                var logarithm = attraction.Repulsion == 0
                    ? repulsion * (1 - water)
                    : attraction.Size * water * (attraction.Repulsion - repulsion);
                var activity = Math.Min(1, moles / particles * Math.Exp(logarithm));
                if (molecule == Molecules.Water) activity *= AcidFumes.GetWaterPart(molality);
                _liquids.Add(new LiquidPart { Molecule = molecule, Moles = moles, Activity = activity });
            }
        }

        //Note: a molecule in both layers would have the same activity there. The partition is only about right, so the layer with
        // most of it counts more
        private static void JoinLayers()
        {
            for (var i = 0; i < _liquids.Count; i++)
            {
                for (var j = _liquids.Count - 1; j > i; j--)
                {
                    if (_liquids[j].Molecule != _liquids[i].Molecule) continue;
                    var (one, other) = (_liquids[i], _liquids[j]);
                    var moles = one.Moles + other.Moles;
                    one.Activity = (one.Activity * one.Moles + other.Activity * other.Moles) / moles;
                    one.Moles = moles;
                    _liquids[i] = one;
                    _liquids.RemoveAt(j);
                }
            }
        }

        /// <summary>
        /// Where the vapor of all the <see cref="_liquids"/> together has the pressure of the gas above.
        /// </summary>
        private float FindBubblePoint()
        {
            //Note: each alone needs more than all together, and from there every step comes closer without going too far
            var start = float.MaxValue;
            foreach (var liquid in _liquids)
            {
                if (liquid.Activity <= 0 || liquid.IsAcid) continue;
                //Note: a trace alone never gets there, then it is not above 0
                var alone = liquid.Molecule.GetBoilingPoint((float)(_pressure / liquid.Activity));
                if (alone > 0) start = Math.Min(start, alone);
            }

            if (start == float.MaxValue || _liquids.Count == 1) return start;

            double temperature = start;
            for (var i = 0; i < MostNewtonSteps; i++)
            {
                double sum = 0, slope = 0;
                foreach (var liquid in _liquids)
                {
                    var pressure = liquid.GetPressure(temperature);
                    sum += pressure;
                    slope += pressure * liquid.GetSlope();
                }

                var next = 1 / (1 / temperature + Math.Log(sum / _pressure) * sum / slope);
                var change = Math.Abs(next - temperature);
                temperature = next;
                if (change < NewtonPrecision) break;
            }

            return (float)temperature;
        }

        /// <summary>
        /// Boil at one temperature with the heat that is left once the liquid has it.
        /// </summary>
        /// <param name="energy"> For a liter </param>
        /// <param name="mostMoles"> After which the rest has to be looked at again </param>
        /// <returns> What is left of the energy </returns>
        private double Boil(double energy, double capacity, float boilingPoint, double mostMoles)
        {
            energy -= (boilingPoint - _temperature) * capacity;
            _temperature = boilingPoint;
            if (energy <= 0)
            {
                _temperature += (float)(energy / capacity);
                return 0;
            }

            //Note: less is only a rounding error
            var smallest = energy * NewtonPrecision * NewtonPrecision;
            double sum = 0, heat = 0;
            for (var i = 0; i < _liquids.Count; i++)
            {
                var liquid = _liquids[i];
                liquid.Pressure = liquid.GetPressure(boilingPoint);
                _liquids[i] = liquid;
                sum += liquid.Pressure;
                heat += liquid.Pressure * liquid.GetLatentHeat();
            }

            var steam = Math.Min(energy * sum / heat, mostMoles);
            var isLeft = false;
            foreach (var liquid in _liquids)
            {
                var boiled = Math.Min(liquid.Moles, steam * liquid.Pressure / sum);
                energy -= boiled * liquid.GetLatentHeat();
                if (liquid.IsAcid)
                {
                    _mixtureComposition[Molecules.Proton] -= (float)boiled;
                    _mixtureComposition[Molecules.Chloride] -= (float)boiled;
                    _escapedAcid += (float)boiled;
                    continue;
                }

                var isGone = liquid.Moles - boiled < SmallestLiquid * liquid.Moles;
                _states[liquid.Molecule] = isGone
                    ? 1
                    : (float)(_states[liquid.Molecule] + boiled / _mixtureComposition[liquid.Molecule]);
                isLeft |= !isGone;
            }

            _boiling = isLeft;
            _equilibrium = false;
            return energy > smallest ? energy : 0;
        }

        // Alone, a liquid has the same boiling point until the end
        private double GetBoilingStep()
        {
            var moles = 0.0;
            foreach (var liquid in _liquids) moles += liquid.Moles;
            return _liquids.Count == 1 && _liquids[0].Activity > 1 - SmallestLiquid ? double.MaxValue : moles * BoilingStep;
        }

        /// <summary>
        /// What is a gas but was a liquid at room temperature, and becomes one again first: what boils last.
        /// </summary>
        /// <param name="isAlone"> Whether there is nothing else that boils </param>
        private Molecule FindSteam(out bool hasLiquid, out bool isAlone, out double moles)
        {
            Molecule last = null;
            (hasLiquid, isAlone, moles) = (false, true, 0);
            foreach (var (molecule, there) in _mixtureComposition)
            {
                if (there <= 0 || !molecule.BoilsWithOthers) continue;
                var state = _states[molecule];
                hasLiquid |= state < 1;
                isAlone &= moles == 0;
                moles += there;
                if (state > 0 && (last == null || molecule.GetBoilingPoint() > last.GetBoilingPoint())) last = molecule;
            }

            return last;
        }

        /// <returns> The temperature at which it becomes a liquid, with a liquid there it is the one at which that boils </returns>
        private float GetCondensationPoint(Molecule steam, bool hasLiquid)
        {
            return hasLiquid ? GetBoilingPoint() : GetBoilingPoint(steam);
        }

        /// <returns> The heat that it gives, for a liter </returns>
        private double CondenseSteam(Molecule steam, double mostHeat, double mostMoles)
        {
            var there = _mixtureComposition[steam];
            var gas = (double)there * _states[steam];
            var moles = Math.Min(Math.Min(gas, mostMoles), mostHeat / steam.GetLatentHeat());
            _states[steam] = gas - moles < SmallestLiquid * there ? 0 : (float)((gas - moles) / there);
            _boiling = _states[steam] > 0;
            _equilibrium = false;
            return moles * steam.GetLatentHeat();
        }

        /// <summary>
        /// Boil until the liquid is not too hot any more, after the pressure or the content changed. That takes the heat out of it.
        /// </summary>
        /// <returns> Whether it was too hot </returns>
        private bool BoilOverheated()
        {
            if (!CanBoilAt(_temperature) || _temperature <= GetBoilingPoint() + MostOverheating) return false;
            HeatUp(0, GetVolumetricHeatCapacity());
            return true;
        }

        /// <summary>
        /// Boil or condense until the temperature fits to a new pressure. Needs and makes no heat.
        /// </summary>
        private void SettleBoiling()
        {
            if (BoilOverheated()) return;
            var capacity = GetVolumetricHeatCapacity();
            for (var i = 0; i < MostBoilingSteps; i++)
            {
                var steam = FindSteam(out var hasLiquid, out var isAlone, out var moles);
                if (steam == null) return;
                var missing = (GetCondensationPoint(steam, hasLiquid) - _temperature) * capacity;
                if (missing <= MostOverheating * capacity) return;
                _temperature += (float)(CondenseSteam(steam, missing, isAlone ? double.MaxValue : moles * BoilingStep) / capacity);
            }
        }
    }
}
