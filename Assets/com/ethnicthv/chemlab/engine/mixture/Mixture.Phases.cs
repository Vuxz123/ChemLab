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
        private const float MinimumGasMoles = 0.000000001F;

        [ThreadStatic] private static List<(Molecule, float)> _phaseBuffer;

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

            ScaleIndicators(1 / volumeIncreaseFactor);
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
            Dictionary<Molecule, Pieces> pieces = new();
            var totalAmount = 0.0f;
            var totalEnergy = 0.0F;

            foreach (var (mixture, amount) in mixtures)
            {
                totalAmount += amount;

                foreach (var molecule in mixture.GetMolecules())
                {
                    var concentration = mixture.GetMoles(molecule);
                    var before = moleculesAndMoles.GetValueOrDefault(molecule, 0);
                    moleculesAndMoles[molecule] = before + concentration * amount;
                    if (molecule.IsSolid() && concentration * amount > 0)
                        pieces[molecule] = Join(before, pieces.GetValueOrDefault(molecule), concentration * amount, mixture.GetPieces(molecule));
                    //Note: a dissolved gas does not need to boil again
                    var gasPart = molecule.IsSolubleGas && Equilibrium.IsGas(molecule, mixture)
                        ? 1
                        : mixture._states.GetValueOrDefault(molecule, 0);
                    totalEnergy += molecule.GetLatentHeat() * concentration * gasPart * amount;
                    totalEnergy += molecule.GetMolarHeatCapacity() * concentration * mixture._temperature * amount;
                }

                if (mixture._escapedAcid > 0)
                {
                    var (acid, moles) = (Molecules.HydrochloricAcid, mixture._escapedAcid * amount);
                    moleculesAndMoles[acid] = moleculesAndMoles.GetValueOrDefault(acid, 0) + moles;
                    totalEnergy += (acid.GetLatentHeat() + acid.GetMolarHeatCapacity() * mixture._temperature) * moles;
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
                        resultMixture._solidMolecules,
                        resultMixture._states,
                        resultMixture._novelMolecules,
                        out _);
                    if (value > 0) resultMixture.SetPieces(molecule, pieces[molecule]);
                    continue;
                }

                MixtureUtil.AddMolecule(molecule, value / totalAmount, resultMixture._temperature,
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

            foreach (var (mixture, amount) in mixtures) resultMixture.AddIndicatorsOf(mixture, amount / totalAmount);

            resultMixture._temperature = 0.0F;
            resultMixture.UpdateNextBoilingPoints();
            resultMixture.Heat(totalEnergy / totalAmount);

            //Note: it often has the same content as the first one, if a little was poured in
            resultMixture._recentChecks = mixtures.First().Key._recentChecks;
            resultMixture.CheckMixture();
            resultMixture.SetGasStates();
            resultMixture.UpdateColor();
            resultMixture.UpdateNextBoilingPoints();
            return (resultMixture, totalAmount);
        }

        public Phases SeparatePhases(float initialVolume, bool doCheck = false)
        {
            var newLiquidVolume = 0.0F;
            var newGasVolume = 1.0F;

            var liquidMixture = new Mixture { _pressure = _pressure };
            var gasMixture = new Mixture { _pressure = _pressure };

            foreach (var (molecule, concentration) in _mixtureComposition)
            {
                var molesOfLiquidMolecule = concentration * (1.0F - _states[molecule]) * initialVolume;
                newLiquidVolume += molesOfLiquidMolecule / molecule.GetPureConcentration();
            }

            //Note: once all the liquid is gone, the solids left behind only take up their own volume
            if (newLiquidVolume <= 0.0F)
            {
                newLiquidVolume = _solidMolecules.Sum(entry =>
                    entry.Value * initialVolume / entry.Key.GetPureConcentration());
            }

            var emptyGas = true;

            foreach (var (molecule, concentration) in _mixtureComposition)
            {
                var proportionGaseous = _states[molecule];

                //Note: Liquid
                var liquidMoles = concentration * (1.0F - proportionGaseous) * initialVolume;
                if (liquidMoles != 0.0F)
                {
                    liquidMixture.AddMoles(molecule, liquidMoles / newLiquidVolume, out _);
                    liquidMixture._states[molecule] = 0.0F;
                }

                //Note: Gas
                var gasMoles = concentration * proportionGaseous * initialVolume;
                if (gasMoles < MinimumGasMoles) continue;
                emptyGas = false;
                gasMixture.AddMoles(molecule, gasMoles / newGasVolume, out _);
                gasMixture._states[molecule] = 1.0F;
            }

            if (_escapedAcid * initialVolume >= MinimumGasMoles)
            {
                emptyGas = false;
                gasMixture.AddMoles(Molecules.HydrochloricAcid, _escapedAcid * initialVolume / newGasVolume, out _);
                gasMixture._states[Molecules.HydrochloricAcid] = 1.0F;
            }

            foreach (var (molecule, moles) in _solidMolecules)
            {
                var solidMoles = moles * initialVolume;
                if (solidMoles == 0.0F) continue;
                liquidMixture.AddMoles(molecule, solidMoles / newLiquidVolume, out _);
            }

            liquidMixture.CopyPieces(this);

            foreach (var entry in _reactionResults)
            {
                var resultMoles = entry.Value * initialVolume;
                var newTotalVolume = newLiquidVolume * newGasVolume;
                liquidMixture._reactionResults[entry.Key] = resultMoles / newTotalVolume;
                gasMixture._reactionResults[entry.Key] = resultMoles / newTotalVolume;
            }

            if (newLiquidVolume > 0.0F) liquidMixture.AddIndicatorsOf(this, initialVolume / newLiquidVolume);
            liquidMixture._temperature = _temperature;
            gasMixture._temperature = _temperature;

            if (doCheck)
            {
                liquidMixture._recentChecks = _recentChecks;
                liquidMixture.CheckMixture();
                //Note: the gas is never ticked here, its reactions are checked if that ever happens
                gasMixture.UpdateNextBoilingPoints();
            }

            liquidMixture._equilibrium = _equilibrium;
            gasMixture._equilibrium = _equilibrium;

            if (emptyGas)
            {
                newGasVolume = 0.0F;
            }

            return new Phases(gasMixture, newGasVolume, liquidMixture, newLiquidVolume);
        }

        /// <summary>
        /// Take the gas out of this Mixture. Gives the same result as <see cref="SeparatePhases"/>, but this Mixture
        /// itself becomes the liquid, so nothing is allocated while there is no gas.
        /// </summary>
        /// <param name="volume">The volume of this Mixture, changed to the one of the liquid.</param>
        /// <param name="gasVolume">The volume of the gas, 0 if there is none.</param>
        /// <returns>The gas, or null if there is none.</returns>
        public Mixture ReleaseGas(ref float volume, out float gasVolume)
        {
            _phaseBuffer ??= new List<(Molecule, float)>();
            var initialVolume = volume;
            var liquidVolume = 0.0F;
            Mixture gas = null;

            _phaseBuffer.Clear();
            foreach (var (molecule, concentration) in _mixtureComposition)
            {
                var proportionGaseous = _states[molecule];

                var liquidMoles = concentration * (1.0F - proportionGaseous) * initialVolume;
                liquidVolume += liquidMoles / molecule.GetPureConcentration();
                if (liquidMoles != 0.0F) _phaseBuffer.Add((molecule, liquidMoles));

                var gasMoles = concentration * proportionGaseous * initialVolume;
                if (gasMoles < MinimumGasMoles) continue;
                gas ??= new Mixture { _pressure = _pressure };
                gas.AddMoles(molecule, gasMoles, out _);
                gas._states[molecule] = 1.0F;
            }

            if (_escapedAcid * initialVolume >= MinimumGasMoles)
            {
                gas ??= new Mixture { _pressure = _pressure };
                gas.AddMoles(Molecules.HydrochloricAcid, _escapedAcid * initialVolume, out _);
                gas._states[Molecules.HydrochloricAcid] = 1.0F;
                _escapedAcid = 0;
            }

            var liquidCount = _phaseBuffer.Count;
            var solidVolume = 0.0F;
            foreach (var (molecule, concentration) in _solidMolecules)
            {
                var solidMoles = concentration * initialVolume;
                solidVolume += solidMoles / molecule.GetPureConcentration();
                if (solidMoles != 0.0F) _phaseBuffer.Add((molecule, solidMoles));
            }

            //Note: once all the liquid is gone, the solids left behind only take up their own volume
            if (liquidVolume <= 0.0F) liquidVolume = solidVolume;

            _mixtureComposition.Clear();
            _solidMolecules.Clear();
            _states.Clear();
            _novelMolecules.Clear();
            _moleculesToRemove.Clear();
            for (var i = 0; i < _phaseBuffer.Count; i++)
            {
                var (molecule, moles) = _phaseBuffer[i];
                var content = i < liquidCount ? _mixtureComposition : _solidMolecules;
                content.Add(molecule, moles / liquidVolume);
                _states[molecule] = 0.0F;
                if (molecule.IsNovel()) _novelMolecules.Add(molecule);
            }

            ScaleReactionResults(initialVolume / liquidVolume, gas);
            if (liquidVolume > 0.0F) ScaleIndicators(initialVolume / liquidVolume);

            _molecules = null;
            _boiling = false;
            CheckMixture();

            volume = liquidVolume;
            gasVolume = 0.0F;
            if (gas == null) return null;

            gasVolume = 1.0F;
            gas._temperature = _temperature;
            gas._equilibrium = _equilibrium;
            gas.UpdateNextBoilingPoints();
            return gas;
        }

        /// <summary>
        /// Cool down a gas. What boils above this temperature becomes a liquid, the rest is lost. The water that is made takes as much
        /// of the gases as it can hold, as if they stay together long enough.
        /// </summary>
        /// <param name="gasVolume"> The liters of the gas </param>
        /// <param name="temperature"> In kelvins </param>
        /// <param name="volume"> The liters of the liquid, 0 if there is none </param>
        /// <returns> The liquid, or null if there is none </returns>
        public Mixture Condense(float gasVolume, float temperature, out float volume)
        {
            volume = 0;
            foreach (var (molecule, moles) in _mixtureComposition)
                if (CanCondense(molecule)) volume += moles * gasVolume / molecule.GetPureConcentration();
            if (volume <= 0) return null;

            var kilograms = CanCondense(Molecules.Water) ? GetMoles(Molecules.Water) * gasVolume * Molecules.Water.GetMass() / 1000 : 0;
            var acid = Math.Min(GetMoles(Molecules.HydrochloricAcid) * gasVolume, kilograms * (float)AcidFumes.LastMolality);
            volume += acid / Molecules.Proton.GetPureConcentration() + acid / Molecules.Chloride.GetPureConcentration();
            var gases = FindDissolvedGases(gasVolume, temperature, kilograms, acid);
            foreach (var (molecule, moles) in gases) volume += (float)moles / molecule.GetPureConcentration();
            var liquid = new Mixture { _temperature = temperature };
            foreach (var (molecule, moles) in _mixtureComposition)
                if (CanCondense(molecule)) liquid.AddMoles(molecule, moles * gasVolume / volume, out _);
            if (acid > 0)
            {
                liquid.AddMoles(Molecules.Proton, acid / volume, out _);
                liquid.AddMoles(Molecules.Chloride, acid / volume, out _);
            }

            foreach (var (molecule, moles) in gases)
            {
                liquid.AddMoles(molecule, (float)moles / volume, out _);
                liquid._states[molecule] = 0;
            }

            liquid.UpdateNextBoilingPoints();
            return liquid;

            bool CanCondense(Molecule molecule) => molecule.GetBoilingPoint() > temperature;
        }

        /// <param name="water"> The kilograms that condense </param>
        /// <param name="acid"> The moles of hydrogen chloride that are already in it </param>
        private List<(Molecule Molecule, double Moles)> FindDissolvedGases(float gasVolume, float temperature, double water, double acid)
        {
            var gases = new List<(Molecule, double)>();
            if (water <= 0) return gases;

            //Note: once the steam is gone, only the gases are left and share the pressure
            var all = -acid;
            foreach (var (molecule, moles) in _mixtureComposition)
                if (molecule.GetBoilingPoint() <= temperature) all += moles * gasVolume;
            if (all <= 0) return gases;

            foreach (var (molecule, moles) in _mixtureComposition)
            {
                if (!molecule.IsSolubleGas || molecule.GetBoilingPoint() > temperature || moles <= 0) continue;
                var there = (double)moles * gasVolume;
                gases.Add((molecule, Math.Min(there, molecule.GetGasSolubility(temperature) * water * Math.Min(1, there / all))));
            }

            return gases;
        }

        private void ScaleReactionResults(float factor, Mixture gas)
        {
            if (_reactionResults.Count == 0) return;

            foreach (var result in _reactionResults.Keys.ToList())
            {
                _reactionResults[result] *= factor;
                if (gas != null) gas._reactionResults[result] = _reactionResults[result];
            }
        }
    }
}