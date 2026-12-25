using System;
using System.Collections.Generic;
using com.ethnicthv.chemlab.engine.api.reaction;
using com.ethnicthv.chemlab.engine.molecule;

namespace com.ethnicthv.chemlab.engine.mixture
{
    // How well everything gets to where it reacts. What is dissolved in the same liquid is always mixed
    public partial class Mixture
    {
        // The water at a surface that does not move, in cm. The still one is calculated from how fast an acid gets to magnesium, see
        // MetalSpeed. Stirring makes it ten times thinner, as in the review of Agar: 0.05 and 0.005 cm at an electrode,
        // https://www.scribd.com/document/306591510/Agar-1947
        private const double StillLayer = 0.028;
        private const double StirredLayer = 0.0028;

        // Compared to still water. Estimated: about 17 cm for an hour
        private const double StirredSurfaceSpeed = 100;

        // In cm² for a liter: the bottom of a glass, and also what is between oil and water. See Depth
        private const double GlassArea = 1000 / Depth;

        // Of the drops of oil in water that is stirred strongly, in cm. Estimated, some tenths of a millimeter
        private const double DropSize = 0.02;

        // Of a molecule in water, in cm² for a second
        private const double Diffusion = 1E-5;

        // Estimated: what dissolves even less in water, as a fat, reacts right at the surface of its drops
        private const double MostPartition = 3;

        private const double CubicCentimeters = 1000;

        // Of water and strong acids, in moles for a liter
        private const double LeastSolvent = 1;

        // In seconds. Finding the layers is not cheap, and they change slowly
        private const float LayerInterval = 1;

        private float _stirring;

        // The part of the liquid that is oil, 0 if there is only one liquid
        private double _oilPart;
        private float _oilAge;
        private ContentCheck _oilCheck;

        // How much the reactions in the water want of each molecule in the oil, in moles for a liter and a second
        private Dictionary<Molecule, double> _oilDemand;

        // For each of the solids, in seconds. Slow ones wait until they change enough to be noticed
        private Dictionary<Equilibrium, double> _solidWaiting;

        /// <summary>
        /// From 0 for a still liquid to 1 for one that is stirred strongly. Whoever has the vessel sets it before a tick, and lets it
        /// fall. This never changes it, and a copy or what is mixed of it is still.
        /// </summary>
        public float Stirring
        {
            get => _stirring;
            set => _stirring = float.IsNaN(value) ? 0 : Math.Clamp(value, 0, 1);
        }

        /// <summary> Of the water that does not move at a surface, in cm </summary>
        internal double GetLayerWidth()
        {
            return Interpolate(StillLayer, StirredLayer);
        }

        /// <summary>
        /// How much easier something gets to a surface than without stirring, in 1/cm. 0 in a still liquid.
        /// </summary>
        internal double GetReachOfStirring()
        {
            return 1 / GetLayerWidth() - 1 / StillLayer;
        }

        //Note: each step makes the same factor, as the speeds are very different
        private double Interpolate(double still, double stirred)
        {
            return _stirring <= 0 ? still : still * Math.Pow(stirred / still, _stirring);
        }

        /// <summary>
        /// How fast a solid dissolves, compared to a powder that is stirred strongly. In a still liquid only the top of what lies on
        /// the bottom touches the water. Nothing is faster than that powder.
        /// </summary>
        private double GetDissolvingSpeed(Molecule solid)
        {
            var moles = GetMoles(solid);
            if (moles <= 0) return 1;

            var surface = GetSurface(solid);
            var touched = surface <= GlassArea ? surface : Interpolate(GlassArea, surface);
            var speed = touched * (1 / GetLayerWidth() + touched / surface * 2 / GetDiameter(solid));
            var stirred = moles * SolidForm.Powder.GetSurface(solid) * (1 / StirredLayer + 2 / SolidForm.Powder.Size);
            return Math.Min(1, speed / stirred);
        }

        /// <summary>
        /// How much of a solid dissolves in a tick.
        /// </summary>
        /// <param name="moles"> The whole way to the equilibrium, more than 0 </param>
        /// <param name="most"> The most that there is of what changes </param>
        /// <returns> 0 if that is too little to be noticed yet </returns>
        private double FindDissolved(Equilibrium salt, double moles, double most, float seconds)
        {
            var speed = 1.0;
            foreach (var (molecule, _) in salt.Reactants)
            {
                if (molecule.IsSolid()) speed = Math.Min(speed, GetDissolvingSpeed(molecule));
            }

            if (speed >= 1) return moles * GetSaltPart(seconds);

            _solidWaiting ??= new Dictionary<Equilibrium, double>();
            var waited = _solidWaiting.GetValueOrDefault(salt) + seconds;
            var dissolved = moles * GetSaltPart(waited * speed);
            var isTooLittle = dissolved < Math.Min(SmallestStep * most, moles * MaxReactionPart);
            if (isTooLittle)
            {
                _solidWaiting[salt] = waited;
                Journal?.Wait(salt);
            }
            else _solidWaiting.Remove(salt);

            _isReacting = true;
            return isTooLittle ? 0 : dissolved;
        }

        private static double GetSaltPart(double seconds)
        {
            return 1 - Math.Pow(SaltRest, seconds / TickClock.SecondsPerTick);
        }

        /// <summary>
        /// Make the reactions between oil and water slower. A molecule in the oil has to get into the water first, if it reacts with
        /// something that stays there. How fast it does that depends on how much of it the water holds, and on how small the drops are.
        /// All the reactions of a molecule share what gets there.
        /// </summary>
        /// <param name="speeds"> Of each reaction as if everything was mixed, in moles for a liter and a second </param>
        private void LimitByLayers(List<IReactingReaction> reactions, double[] speeds)
        {
            if (_oilPart <= 0) return;

            _oilDemand ??= new Dictionary<Molecule, double>();
            _oilDemand.Clear();
            for (var i = 0; i < reactions.Count; i++)
            {
                if (speeds[i] <= 0 || !NeedsWater(reactions[i])) continue;
                foreach (var molecule in reactions[i].GetReactants())
                {
                    if (GetOrganicPart(molecule, _oilPart, 1 - _oilPart) > 0.5)
                        _oilDemand[molecule] = _oilDemand.GetValueOrDefault(molecule) + speeds[i] * reactions[i].GetReactantMolarRatio(molecule);
                }
            }

            if (_oilDemand.Count == 0) return;
            for (var i = 0; i < reactions.Count; i++)
            {
                if (speeds[i] <= 0 || !NeedsWater(reactions[i])) continue;
                var part = 1.0;
                foreach (var molecule in reactions[i].GetReactants())
                {
                    if (!_oilDemand.TryGetValue(molecule, out var demand)) continue;
                    var flow = GetFlowOutOfOil(molecule, demand);
                    part = Math.Min(part, flow / (flow + demand));
                }

                speeds[i] *= part;
            }
        }

        /// <summary>
        /// A fast reaction already uses it up inside the still water at the drop, so more of it leaves the oil (the number of Hatta).
        /// </summary>
        /// <returns> In moles for a liter and a second </returns>
        private double GetFlowOutOfOil(Molecule molecule, double demand)
        {
            var drops = 6 * CubicCentimeters * Math.Min(_oilPart, 1 - _oilPart) / DropSize;
            var area = Interpolate(GlassArea, Math.Max(GlassArea, drops));
            var inOil = GetMoles(molecule) * GetOrganicPart(molecule, _oilPart, 1 - _oilPart) / _oilPart;
            var inWater = inOil / Math.Pow(10, Math.Min(Partition.Get(molecule), MostPartition));
            var width = GetLayerWidth();
            var faster = Math.Sqrt(1 + demand / GetMoles(molecule) * width * width / Diffusion);
            return Diffusion / width * faster * area * inWater / CubicCentimeters;
        }

        private static bool NeedsWater(IReactingReaction reaction)
        {
            foreach (var (molecule, _) in reaction.GetOrders())
            {
                if (Partition.Get(molecule) <= Partition.OnlyInWater) return true;
            }

            //Note: ions can only be made in the water
            foreach (var molecule in reaction.GetProducts())
            {
                if (molecule.GetCharge() != 0) return true;
            }

            return false;
        }

        private void UpdateOil(float seconds)
        {
            _oilAge += seconds;
            if (_oilCheck == _check && _oilAge < LayerInterval) return;
            (_oilCheck, _oilAge) = (_check, 0);
            //Note: without water or an acid as the solvent, everything is in the oil. Hydrogen bromide does not make a layer
            var solvent = GetMoles(Molecules.Water) + GetMoles(Molecules.SulfuricAcid) + GetMoles(Molecules.Oleum) + GetMoles(Molecules.NitricAcid);
            _oilPart = solvent > LeastSolvent && _check.Reactions.Count > 0 && TryFindOil(out var organic, out var total) ? organic / total : 0;
        }
    }
}
