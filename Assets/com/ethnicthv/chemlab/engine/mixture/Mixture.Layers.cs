using System;
using System.Collections.Generic;
using com.ethnicthv.chemlab.engine.molecule;

namespace com.ethnicthv.chemlab.engine.mixture
{
    // Oil and water
    public partial class Mixture
    {
        // An organic liquid that likes water more than this mixes with it
        private const float SmallestPartition = 0.6F;

        // Less of a layer cannot be seen
        private const double SmallestLayer = 0.002;
        private const int LayerSteps = 100;
        private const double LayerPrecision = 1E-6;

        /// <summary>
        /// Find the two layers of a liquid with water and an organic solvent. Every molecule is in both of them, as much as
        /// it likes each.
        /// </summary>
        /// <param name="volume"> The liters of this Mixture </param>
        /// <returns> null if everything is mixed </returns>
        public LiquidLayers FindLayers(float volume)
        {
            return TryFindOil(out var organic, out var total) ? Split(organic, total, volume) : null;
        }

        /// <param name="organic"> The volume of the organic layer in a liter of this </param>
        /// <param name="total"> The one of both layers </param>
        /// <returns> false if everything is mixed </returns>
        private bool TryFindOil(out double organic, out double total)
        {
            var water = 0.0;
            organic = total = 0;
            var hasSolvent = false;
            foreach (var (molecule, moles) in _mixtureComposition)
            {
                var part = moles / molecule.GetPureConcentration();
                var partition = Partition.Get(molecule);
                if (partition <= Partition.OnlyInWater) water += part;
                else organic += part;
                hasSolvent |= partition >= SmallestPartition;
            }

            if (!hasSolvent || water <= 0) return false;

            total = water + organic;
            for (var i = 0; i < LayerSteps; i++)
            {
                var next = 0.0;
                foreach (var (molecule, moles) in _mixtureComposition)
                    next += moles / molecule.GetPureConcentration() * GetOrganicPart(molecule, organic, total - organic);
                var change = Math.Abs(next - organic);
                organic = next;
                if (organic < SmallestLayer * total) return false;
                if (change < LayerPrecision * total) break;
            }

            return total - organic >= SmallestLayer * total && GetPartition(organic, total) >= SmallestPartition;
        }

        private static double GetOrganicPart(Molecule molecule, double organic, double water)
        {
            var partition = Partition.Get(molecule);
            if (partition <= Partition.OnlyInWater) return 0;
            var liking = Math.Pow(10, partition) * organic;
            return liking / (liking + water);
        }

        //Note: a lot of alcohol in the oil brings the water into it
        private double GetPartition(double organic, double total)
        {
            var sum = 0.0;
            foreach (var (molecule, moles) in _mixtureComposition)
            {
                var part = GetOrganicPart(molecule, organic, total - organic);
                if (part > 0) sum += moles / molecule.GetPureConcentration() * part * Partition.Get(molecule);
            }

            return sum / organic;
        }

        private bool IsOilAbove(double organic, double total)
        {
            double oil = 0, water = 0;
            foreach (var (molecule, moles) in _mixtureComposition)
            {
                var part = GetOrganicPart(molecule, organic, total - organic);
                oil += moles * part * molecule.GetMass();
                water += moles * (1 - part) * molecule.GetMass();
            }

            return oil / organic <= water / (total - organic);
        }

        private LiquidLayers Split(double organic, double total, float volume)
        {
            var (oil, water) = (new Mixture { _temperature = _temperature, _pressure = _pressure },
                new Mixture { _temperature = _temperature, _pressure = _pressure });
            var (oilVolume, waterVolume) = ((float)(volume * organic / total), (float)(volume * (1 - organic / total)));
            double oilMass = 0, waterMass = 0;
            foreach (var (molecule, moles) in _mixtureComposition)
            {
                var part = GetOrganicPart(molecule, organic, total - organic);
                oilMass += Add(oil, molecule, moles * part, oilVolume);
                waterMass += Add(water, molecule, moles * (1 - part), waterVolume);
            }

            var isOilAbove = oilMass / oilVolume <= waterMass / waterVolume;
            water.AddIndicatorsOf(this, volume / waterVolume);
            var lower = isOilAbove ? water : oil;
            var lowerVolume = isOilAbove ? waterVolume : oilVolume;
            foreach (var (solid, moles) in _solidMolecules) Add(lower, solid, moles, lowerVolume);
            lower.CopyPieces(this);
            //Note: for a liter, so there is as much of them in both layers together as before
            foreach (var (result, moles) in _reactionResults)
            {
                oil._reactionResults[result] = moles;
                water._reactionResults[result] = moles;
            }

            oil.UpdateNextBoilingPoints();
            water.UpdateNextBoilingPoints();
            return isOilAbove
                ? new LiquidLayers(oil, oilVolume, water, waterVolume)
                : new LiquidLayers(water, waterVolume, oil, oilVolume);

            double Add(Mixture layer, Molecule molecule, double moles, float layerVolume)
            {
                if (moles <= 0) return 0;
                var content = molecule.IsSolid() ? layer._solidMolecules : layer._mixtureComposition;
                content[molecule] = (float)(moles * volume / layerVolume);
                layer._states[molecule] = _states.GetValueOrDefault(molecule);
                if (molecule.IsNovel()) layer._novelMolecules.Add(molecule);
                return moles * volume * molecule.GetMass();
            }
        }
    }
}
