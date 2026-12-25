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
        // What is mixed with the water still has this part of its vapor pressure in a solution full of salt. The one of water with
        // table salt, and taken for all. For the water itself see SaltWater
        private const double LeastPart = 0.75;

        // Two liquids that do not mix boil earlier than each of them, but never by more than this, in kelvins
        private const float MostEarlier = 30;

        // The part of the liquid that boils until the rest is looked at again, as it has another content then
        private const double BoilingStep = 0.05;

        // Then the rest boils at once
        private const int MostBoilingSteps = 200;
        private const int MostNewtonSteps = 30;

        // In J for a liter, enough to boil anything
        private const double PlentyOfHeat = 1E9;
        private const double NewtonPrecision = 1E-5;

        // The last bit is only a rounding error
        private const double SmallestLiquid = 1E-6;

        // Salt would hold the last drop forever, however small it is. With less water than this for a mole of the crystals, it is dry
        private const double LastDrop = 1E-3;

        // A liquid that is hotter than it can be boils at once, in kelvins
        private const float MostOverheating = 0.01F;

        [ThreadStatic] private static List<LiquidPart> _liquids;
        [ThreadStatic] private static List<Molecule> _steam;

        // From this part of the mass on, hydrochloric acid gives more hydrogen chloride than steam and boils far below the water
        private const double FumingPart = 0.203;

        // Pure sulfuric acid boils before the one with a little water, as it loses sulfur trioxide. In kelvins
        private const float HotAcid = 500;

        // The lowest one of all liquids alone, so nothing has to be calculated far below it
        private float _lowestBoilingPoint = float.MaxValue;

        private struct LiquidPart
        {
            public Molecule Molecule;
            public double Moles;

            // Compared to the vapor pressure that it has alone, or as an acid with only its water
            public double Activity;
            public double Pressure;

            // Only for a strong acid, or else null
            public AcidFumes Acid;
            public double AcidPart;

            // Whether acids or lye hold it back, see FindHolders
            public bool IsHeld;

            /// <returns> In atmospheres </returns>
            public double GetPressure(double temperature)
            {
                var pressure = Activity * (Acid?.GetPressure(AcidPart, temperature) ?? Molecule.GetVaporPressure(temperature));
                return IsHeld ? pressure * GetHeldPart(temperature) : pressure;
            }

            /// <summary> See <see cref="Molecule.GetVaporSlope"/> </summary>
            public double GetSlope(double temperature)
            {
                if (Acid != null) return Acid.GetEnthalpy(AcidPart) / ReactionEnergy.GasConstant;
                return Molecule.GetVaporSlope(temperature) + (IsHeld ? GetHoldingEnthalpy() / ReactionEnergy.GasConstant : 0);
            }

            /// <returns> In J for a mole </returns>
            public double GetLatentHeat()
            {
                if (Acid != null) return Acid.GetEnthalpy(AcidPart) * 1000;
                return Molecule.GetLatentHeat() + (IsHeld ? GetHoldingEnthalpy() * 1000 : 0);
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
            return temperature > _lowestBoilingPoint - MostEarlier || temperature > HotAcid || GetAcidPart(AcidFumes.All[0]) > FumingPart;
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
                AddAcids();
                return;
            }

            var isOilAbove = IsOilAbove(organic, total);
            if (layer == Layer.Both || isOilAbove) AddLayer(molecule => GetOrganicPart(molecule, organic, total - organic), true);
            if (layer == Layer.Both || !isOilAbove) AddLayer(molecule => 1 - GetOrganicPart(molecule, organic, total - organic));
            if (layer == Layer.Both) JoinLayers();
            if (layer == Layer.Both || !isOilAbove) AddAcids();
        }

        private void AddLayer(Func<Molecule, double> getPart, bool isWetOil = false)
        {
            double liquid = 0, solutes = 0, neutral = 0, sizes = 0, water = 0, repulsion = 0;
            _ions ??= new List<(Molecule, double)>();
            _ions.Clear();
            foreach (var (molecule, all) in _mixtureComposition)
            {
                var moles = all * (1.0 - _states[molecule]) * getPart(molecule);
                if (moles <= 0 || AcidFumes.Find(molecule) is { IsLiquid: true }) continue;
                if (!molecule.BoilsWithOthers)
                {
                    solutes += moles;
                    if (molecule.GetCharge() == 0) neutral += moles;
                    else if (molecule != Molecules.Proton && molecule != Molecules.Hydroxide) _ions.Add((molecule, moles));
                    continue;
                }

                liquid += moles;
                if (isWetOil) neutral += moles * Attraction.GetWaterInOil(molecule);
                var attraction = Attraction.Get(molecule);
                sizes += moles * attraction.Size;
                repulsion += moles * attraction.Size * attraction.Repulsion;
                if (attraction.Repulsion == 0) water += moles * attraction.Size;
            }

            //Note: the strong acids are measured, so they are not counted with the others
            var acids = 0.0;
            FindHolders();
            solutes -= 2 * Math.Max(0, GetMoles(Molecules.Hydroxide));
            foreach (var acid in AcidFumes.All)
            {
                var ions = GetAcidIons(acid);
                solutes -= 2 * ions;
                //Note: acid that lost both protons is three ions
                if (acid.Ion == Molecules.Hydrogensulfate) solutes -= Math.Min(ions, GetMoles(Molecules.Sulfate));
                acids += ions + GetAcidMolecules(acid);
            }

            if (isWetOil) solutes += neutral;
            solutes = Math.Max(0, solutes);
            _layerMoles = acids + liquid + solutes;
            if (liquid <= 0) return;

            water /= sizes;
            repulsion /= sizes;
            var most = liquid * (1 / LeastPart - 1);
            var particles = liquid + Math.Min(solutes, most);
            var waterParticles = particles;
            //Note: the ions hold only the water back so much
            if (GetWaterGrams() > 0 && _ions.Count > 0 && solutes > neutral)
            {
                _salts = SaltWater.Find(_ions, (solutes - neutral) / liquid);
                waterParticles = liquid + Math.Min(neutral, most);
            }

            foreach (var (molecule, all) in _mixtureComposition)
            {
                var part = getPart(molecule);
                var moles = all * (1.0 - _states[molecule]) * part;
                if (moles <= 0 || !molecule.BoilsWithOthers || AcidFumes.Find(molecule) is { IsLiquid: true }) continue;
                var attraction = Attraction.Get(molecule);
                var isWater = molecule == Molecules.Water;
                var activity = Math.Min(1, moles / (isWater ? waterParticles : particles) * attraction.GetStrength(water, repulsion));
                var isHeld = isWater && (_holders.Count > 0 || _salts.Hold > 0);
                _liquids.Add(new LiquidPart { Molecule = molecule, Moles = moles, Activity = activity, IsHeld = isHeld });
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
                if (liquid.Activity <= 0) continue;
                if (liquid.Acid != null)
                {
                    start = Math.Min(start, GetBoilingPointAlone(liquid));
                    continue;
                }

                //Note: a trace alone never gets there, then it is not above 0
                var alone = liquid.Molecule.GetBoilingPoint((float)(_pressure / liquid.Activity));
                if (alone > 0) start = Math.Min(start, alone);
            }

            if (start == float.MaxValue || _liquids.Count == 1 && _liquids[0].Acid == null && !_liquids[0].IsHeld) return start;

            double temperature = start;
            for (var i = 0; i < MostNewtonSteps; i++)
            {
                double sum = 0, slope = 0;
                foreach (var liquid in _liquids)
                {
                    var pressure = liquid.GetPressure(temperature);
                    sum += pressure;
                    slope += pressure * liquid.GetSlope(temperature);
                }

                var next = 1 / (1 / temperature + Math.Log(sum / _pressure) * sum / slope);
                var change = Math.Abs(next - temperature);
                temperature = next;
                if (change < NewtonPrecision) break;
            }

            return (float)temperature;
        }

        private float GetBoilingPointAlone(LiquidPart acid)
        {
            var pressure = acid.GetPressure(ReactionEnergy.StandardTemperature);
            if (pressure <= 0) return float.MaxValue;
            var alone = 1 / (1 / ReactionEnergy.StandardTemperature - Math.Log(_pressure / pressure) / acid.GetSlope(ReactionEnergy.StandardTemperature));
            return alone > 0 ? (float)alone : float.MaxValue;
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
            var drop = _salts.Hold > 0 ? FindLastDrop() : 0;
            foreach (var liquid in _liquids)
            {
                var boiled = Math.Min(liquid.Moles, steam * liquid.Pressure / sum);
                energy -= boiled * liquid.GetLatentHeat();
                if (liquid.Acid != null)
                {
                    LetAcidEscape(liquid.Acid, boiled);
                    isLeft |= boiled < liquid.Moles;
                    continue;
                }

                var isGone = liquid.Moles - boiled < Math.Max(SmallestLiquid * liquid.Moles, liquid.IsHeld ? drop : 0);
                _states[liquid.Molecule] = isGone
                    ? 1
                    : (float)(_states[liquid.Molecule] + boiled / _mixtureComposition[liquid.Molecule]);
                isLeft |= !isGone;
            }

            _boiling = isLeft;
            _equilibrium = false;
            return energy > smallest ? energy : 0;
        }

        // In moles for a liter. The crystals are for a liter of the liquid too, so there are more and more while it boils away
        private double FindLastDrop()
        {
            var crystals = 0.0;
            foreach (var solid in _solidMolecules) crystals += solid.Value;
            //Note: acid and lye really keep their water, but not if there is only a trace of them, as the one that acetate makes
            var holders = (double)Math.Max(0, GetMoles(Molecules.Hydroxide));
            foreach (var acid in AcidFumes.All) holders += GetAcidIons(acid) + GetAcidMolecules(acid);
            return holders < LastDrop * crystals ? LastDrop * crystals : 0;
        }

        /// <summary>
        /// Boil until the rest can be as hot as this, no matter how much heat it takes. Acid and lye keep some of their water.
        /// </summary>
        private void BoilAway(float temperature)
        {
            var step = 0.0;
            for (var i = 0; i <= MostBoilingSteps; i++)
            {
                var boilingPoint = GetBoilingPoint();
                if (boilingPoint >= temperature) break;
                if (step == 0) step = GetBoilingStep();
                _temperature = boilingPoint;
                Boil(PlentyOfHeat, GetVolumetricHeatCapacity(), boilingPoint, i < MostBoilingSteps ? step : double.MaxValue);
            }

            _temperature = temperature;
            _boiling = false;
            UpdateNextBoilingPoints();
        }

        // Alone, a liquid has the same boiling point until the end
        private double GetBoilingStep()
        {
            var moles = 0.0;
            foreach (var liquid in _liquids) moles += liquid.Moles;
            return _liquids.Count == 1 && _liquids[0].Acid == null && !_liquids[0].IsHeld && _liquids[0].Activity > 1 - SmallestLiquid ? double.MaxValue : moles * BoilingStep;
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

        /// <summary>
        /// Let some of the steam go back into the liquid that it came from, of each kind the same part.
        /// </summary>
        /// <returns> The heat that it gives, for a liter </returns>
        private double ReturnSteam(double mostHeat, double mostMoles)
        {
            double all = 0, heat = 0;
            foreach (var (molecule, there) in _mixtureComposition)
            {
                if (there <= 0 || !molecule.BoilsWithOthers) continue;
                var gas = (double)there * _states[molecule];
                all += gas;
                heat += gas * molecule.GetLatentHeat();
            }

            for (var i = 0; i < (_escapedAcids?.Length ?? 0); i++)
            {
                all += _escapedAcids[i];
                heat += _escapedAcids[i] * AcidFumes.All[i].GetEnthalpy(GetAcidPart(AcidFumes.All[i])) * 1000;
            }

            if (all <= 0 || heat <= 0) return 0;

            var part = Math.Min(1, Math.Min(mostMoles / all, mostHeat / heat));
            if (part > 1 - SmallestLiquid) part = 1;
            _steam ??= new List<Molecule>();
            _steam.Clear();
            foreach (var (molecule, there) in _mixtureComposition)
            {
                if (there > 0 && molecule.BoilsWithOthers && _states[molecule] > 0) _steam.Add(molecule);
            }

            foreach (var molecule in _steam) _states[molecule] = (float)(_states[molecule] * (1 - part));
            ReturnAcids(part);
            _boiling = part < 1;
            _equilibrium = false;
            return heat * part;
        }

        /// <summary>
        /// Without a liquid, let it become the first one.
        /// </summary>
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
                if (steam == null && !(hasLiquid && HasEscapedAcids())) return;
                var missing = (GetCondensationPoint(steam, hasLiquid) - _temperature) * capacity;
                if (missing <= MostOverheating * capacity) return;
                var most = isAlone ? double.MaxValue : moles * BoilingStep;
                _temperature += (float)((hasLiquid ? ReturnSteam(missing, most) : CondenseSteam(steam, missing, most)) / capacity);
            }
        }
    }
}
