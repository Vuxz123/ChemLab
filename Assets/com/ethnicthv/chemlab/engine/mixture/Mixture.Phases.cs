using System;
using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.chemlab.engine.api.mixture;
using com.ethnicthv.chemlab.engine.api.reaction;
using com.ethnicthv.chemlab.engine.molecule;

namespace com.ethnicthv.chemlab.engine.mixture
{
    public partial class Mixture
    {
        public void Scale(float volumeIncreaseFactor)
        {
            var keys = _mixtureComposition.Keys.ToList();
            foreach (var key in keys)
            {
                _mixtureComposition[key] /= volumeIncreaseFactor;
            }

            var reactionKeys = _reactionResults.Keys.ToList();
            foreach (var key in reactionKeys)
            {
                _reactionResults[key] /= volumeIncreaseFactor;
            }
        }

        public static (Mixture mixture, float amout) Mix(Dictionary<Mixture, float> mixtures)
        {
            switch (mixtures.Count)
            {
                case 0:
                    return (new Mixture(), 0);
                case 1:
                    var (onlyMixture, onlyAmount) = mixtures.First();
                    return (onlyMixture, onlyAmount);
            }

            var resultMixture = new Mixture();
            Dictionary<Molecule, float> moleculesAndMoles = new();
            Dictionary<ReactionResult, float> reactionResultsAndMoles = new();
            var totalAmount = 0.0f;
            var totalEnergy = 0.0F;

            foreach (var (mixture, amount) in mixtures)
            {
                totalAmount += amount;

                foreach (var molecule in mixture.GetMolecules())
                {
                    var concentration = mixture.GetMoles(molecule);
                    moleculesAndMoles[molecule] = moleculesAndMoles.GetValueOrDefault(molecule, 0)
                                                  + concentration * amount;
                    totalEnergy += molecule.GetLatentHeat() * concentration *
                                   mixture._states.GetValueOrDefault(molecule, 0) * amount;
                    totalEnergy += molecule.GetMolarHeatCapacity() * concentration * mixture._temperature * amount;
                }

                foreach (var entry in mixture._reactionResults)
                {
                    reactionResultsAndMoles[entry.Key] =
                        reactionResultsAndMoles.GetValueOrDefault(entry.Key, 0) + entry.Value * amount;
                }
            }

            foreach (var (molecule, value) in moleculesAndMoles)
            {
                if (molecule.IsSolid())
                {
                    MixtureUtil.AddMolecule(molecule, value / totalAmount, resultMixture._temperature,
                        resultMixture._newMolecules,
                        resultMixture._solidMolecules,
                        resultMixture._states,
                        resultMixture._novelMolecules,
                        out _);
                    continue;
                }

                MixtureUtil.AddMolecule(molecule, value / totalAmount, resultMixture._temperature,
                    resultMixture._newMolecules,
                    resultMixture._mixtureComposition,
                    resultMixture._states,
                    resultMixture._novelMolecules,
                    out _);

                resultMixture._states[molecule] = 0.0F;
            }

            foreach (var (reactionResult, value) in reactionResultsAndMoles)
            {
                if (reactionResult.GetReaction() != null)
                {
                    resultMixture.IncrementReactionResults(reactionResult.GetReaction(),
                        value / totalAmount);
                }
            }

            resultMixture._temperature = 0.0F;
            resultMixture.UpdateNextBoilingPoints();
            resultMixture.Heat(totalEnergy / totalAmount);

            resultMixture.CheckMixture();
            resultMixture.UpdateColor();
            resultMixture.UpdateNextBoilingPoints();
            return (resultMixture, totalAmount);
        }

        public Phases SeparatePhases(float initialVolume, bool doCheck = false)
        {
            Dictionary<Molecule, float> liquidMoles = new();
            Dictionary<Molecule, float> gasMoles = new();
            Dictionary<Molecule, float> solidMoles = new();

            var newLiquidVolume = 0.0F;
            var newGasVolume = 1.0F;

            var liquidMixture = new Mixture();
            var gasMixture = new Mixture();
            
            foreach (var (molecule, concentration) in _mixtureComposition)
            {
                var proportionGaseous = _states[molecule];

                //Note: Liquid
                var molesOfLiquidMolecule = concentration * (1.0F - proportionGaseous) * initialVolume;
                liquidMoles[molecule] = molesOfLiquidMolecule;
                newLiquidVolume += molesOfLiquidMolecule / molecule.GetPureConcentration();

                //Note: Gas
                gasMoles[molecule] = concentration * proportionGaseous * initialVolume;
            }

            foreach (var (molecule, moles) in _solidMolecules)
            {
                solidMoles[molecule] = moles * initialVolume;
            }

            //Note: once all the liquid is gone, the solids left behind only take up their own volume
            if (newLiquidVolume <= 0.0F)
            {
                newLiquidVolume = solidMoles.Sum(entry => entry.Value / entry.Key.GetPureConcentration());
            }

            foreach (var (molecule, resultMoles) in liquidMoles)
            {
                if (resultMoles == 0.0F) continue;
                liquidMixture.AddMoles(molecule, resultMoles / newLiquidVolume, out _);
                liquidMixture._states[molecule] = 0.0F;
            }

            var emptyGas = true;
            
            foreach (var (molecule, resultMoles) in gasMoles)
            {
                if (resultMoles < 0.000000001F) continue;
                emptyGas = false;
                gasMixture.AddMoles(molecule, resultMoles / newGasVolume, out _);
                gasMixture._states[molecule] = 1.0F;
            }

            foreach (var (molecule, resultMoles) in solidMoles)
            {
                if (resultMoles == 0.0F) continue;
                liquidMixture.AddMoles(molecule, resultMoles / newLiquidVolume, out _);
            }

            foreach (var entry in _reactionResults)
            {
                var resultMoles = entry.Value * initialVolume;
                var newTotalVolume = newLiquidVolume * newGasVolume;
                liquidMixture._reactionResults[entry.Key] = resultMoles / newTotalVolume;
                gasMixture._reactionResults[entry.Key] = resultMoles / newTotalVolume;
            }

            liquidMixture._temperature = _temperature;
            gasMixture._temperature = _temperature;

            if (doCheck)
            {
                liquidMixture.CheckMixture();
                gasMixture.CheckMixture();
            }

            liquidMixture._equilibrium = _equilibrium;
            gasMixture._equilibrium = _equilibrium;

            if (emptyGas)
            {
                newGasVolume = 0.0F;
            }

            return new Phases(gasMixture, newGasVolume, liquidMixture, newLiquidVolume);
        }

        [Obsolete]
        public float RecalculateVolume(float initialVolume)
        {
            if (_mixtureComposition.Count == 0)
            {
                return 0;
            }

            var initialVolumeInLiters = initialVolume / 1.0f;
            var newVolumeInLiters = 0.0f;
            Dictionary<Molecule, float> molesOfMolecules = new();

            foreach (var (molecule, value) in _mixtureComposition)
            {
                var molesOfMolecule = value * initialVolumeInLiters;
                molesOfMolecules[molecule] = molesOfMolecule;
                newVolumeInLiters += molesOfMolecule / molecule.GetPureConcentration();
            }

            foreach (var entry in molesOfMolecules)
            {
                _mixtureComposition[entry.Key] = entry.Value / newVolumeInLiters;
            }

            Dictionary<ReactionResult, float> resultsCopy = new(_reactionResults);
            foreach (var entry in resultsCopy)
            {
                _reactionResults[entry.Key] = entry.Value * initialVolumeInLiters / newVolumeInLiters;
            }

            return newVolumeInLiters * 1.0F;
        }
    }
}
