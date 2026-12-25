using System;
using System.Collections.Generic;
using com.ethnicthv.chemlab.engine.api.mixture;
using com.ethnicthv.chemlab.engine.api.molecule.group;
using com.ethnicthv.chemlab.engine.api.reaction;
using com.ethnicthv.chemlab.engine.molecule;
using com.ethnicthv.chemlab.engine.util;
using UnityEngine;
using Util = com.ethnicthv.chemlab.engine.mixture.MixtureUtil;
using com.ethnicthv.chemlab.engine.equation;

namespace com.ethnicthv.chemlab.engine.mixture
{
    public partial class Mixture : IMixture
    {
        public static readonly float ImpurityThreshold = 0.1F;

        // A liter with a gram or two of a fine solid is already hard to look through, as milky lime water
        private const float CloudyGrams = 1.5F;
        private const float MaxCloudiness = 0.95F;

        // Compared to the same moles of a liquid
        private const float IonColorStrength = 100.0F;

        //Note: float is used to represent the number of moles of the element in mol in the mixture
        private readonly Dictionary<Molecule, float> _mixtureComposition = new();
        private readonly Dictionary<Molecule, float> _states = new();

        private readonly Dictionary<Molecule, float> _solidMolecules = new();

        private readonly Dictionary<ReactionResult, float> _reactionResults = new();

        private readonly List<Molecule> _novelMolecules = new();

        private float _temperature;
        private bool _equilibrium;
        private bool _boiling;

        private (float, Molecule) _nextHigherBoilingPoint = (float.MaxValue, null);
        private (float, Molecule) _nextLowerBoilingPoint = (0, null);

        private readonly Dictionary<Molecule, int> _moleculesToRemove = new();

        /// <summary>
        /// Remembers what happens here, null if nobody wants to know. It belongs to the vessel, so a copy has none.
        /// </summary>
        public ReactionJournal Journal { get; set; }

        private bool _isMixtureChecked;
        private Color _color;

        private List<Molecule> _molecules; //Note: Cache the Molecules in the Mixture, remove each tick

        public static Mixture CreateMixture()
        {
            return new Mixture();
        }

        public static Mixture Pure(Molecule molecule, float state = 0.0F)
        {
            var mixture = new Mixture();
            if (molecule.GetCharge() == 0)
            {
                mixture.AddMoles(molecule, molecule.GetPureConcentration(),
                    out _);
                return mixture;
            }

            //Note: ions cannot be alone, so this is a solution of one of their salts
            var otherIon = FindOtherIon(molecule);
            var chargeMagnitude = Math.Abs(molecule.GetCharge());
            mixture.AddMoles(molecule, 1.0F, out _);
            mixture.AddMoles(otherIon, chargeMagnitude, out _);

            var ionVolume = 1.0F / molecule.GetPureConcentration() + chargeMagnitude / otherIon.GetPureConcentration();
            mixture.AddMoles(Molecules.Water,
                Math.Max(0.1F, 1.0F - ionVolume) * Molecules.Water.GetPureConcentration(), out _);

            mixture.CheckMixture();
            return mixture;
        }

        private static Molecule FindOtherIon(Molecule ion)
        {
            if (ion.GetCharge() < 0) return Molecules.SodiumIon;
            if (ion == Molecules.Proton) return Molecules.Chloride;

            var chloride = SaltCatalog.Get(ion, Molecules.Chloride);
            return chloride != null && chloride.GetSolubility() < 1 ? Molecules.Nitrate : Molecules.Chloride;
        }

        private Mixture()
        {
            _temperature = 298.15F;
        }

        /// <summary>
        /// Create an independent copy, so that two containers never share (and both mutate) the same Mixture.
        /// </summary>
        public Mixture Copy()
        {
            var copy = new Mixture
            {
                _temperature = _temperature,
                _pressure = _pressure,
                _equilibrium = _equilibrium,
                _boiling = _boiling,
                _nextHigherBoilingPoint = _nextHigherBoilingPoint,
                _nextLowerBoilingPoint = _nextLowerBoilingPoint,
                _lowestBoilingPoint = _lowestBoilingPoint,
                _escapedAcids = (float[])_escapedAcids?.Clone(),
                _wetGas = _wetGas,
                _isMixtureChecked = _isMixtureChecked,
                _color = _color
            };

            foreach (var (molecule, moles) in _mixtureComposition) copy._mixtureComposition[molecule] = moles;
            foreach (var (molecule, state) in _states) copy._states[molecule] = state;
            foreach (var (molecule, moles) in _solidMolecules) copy._solidMolecules[molecule] = moles;
            foreach (var (result, moles) in _reactionResults) copy._reactionResults[result] = moles;
            copy.AddIndicatorsOf(this, 1);
            copy.CopyPieces(this);
            copy._check = _check;
            copy._missingOxygen = _missingOxygen;
            copy._recentChecks = _recentChecks;
            copy._novelMolecules.AddRange(_novelMolecules);
            foreach (var (molecule, ticks) in _moleculesToRemove) copy._moleculesToRemove[molecule] = ticks;

            return copy;
        }

        public Color GetColor()
        {
            return _color;
        }

        public bool IsBoiling()
        {
            return _boiling;
        }

        public Mixture SetTemperature(float temperature)
        {
            //Note: a slow reaction can begin when it is hot
            if (temperature != _temperature) _equilibrium = false;
            _temperature = temperature;
            foreach (var molecule in _mixtureComposition.Keys)
            {
                _states[molecule] = !molecule.BoilsWithOthers && GetBoilingPoint(molecule) < temperature ? 1.0F : 0.0F;
            }

            UpdateNextBoilingPoints();
            if (!CanBoilAt(temperature) || temperature <= GetBoilingPoint()) return this;

            BoilAway(temperature);
            return this;
        }

        public float GetTemperature()
        {
            return _temperature;
        }

        public void SetState(Molecule molecule, float state)
        {
            if (!(state < 0.0F) && !(state > 1.0F))
            {
                if (GetMoles(molecule) > 0.0F)
                {
                    _states.Add(molecule, state);
                }
            }
            else
            {
                throw new Exception("Molecules can range from entirely liquid (state = 0) to entirely gas (state = 1)");
            }
        }

        public void Tick(out bool shouldUpdateFluidMixture)
        {
            Tick(out shouldUpdateFluidMixture, TickClock.SecondsPerTick);
        }

        /// <param name="seconds"> How much time goes by. With more than a few seconds, fast reactions are less precise </param>
        public void Tick(out bool shouldUpdateFluidMixture, float seconds)
        {
            shouldUpdateFluidMixture = false;
            _molecules = null;
            if (!_isMixtureChecked)
            {
                CheckMixture();
            }

            BoilOverheated();
            if (!_equilibrium)
            {
                RunReactions(seconds);
                shouldUpdateFluidMixture = true;
            }

            // Note: Remove _moleculesToRemove
            foreach (var molecule in _moleculesToRemove.Keys)
            {
                if (molecule.IsSolid())
                {
                    _solidMolecules.Remove(molecule);
                    _pieces?.Remove(molecule);
                    continue;
                }
                _mixtureComposition.Remove(molecule);
            }

            _moleculesToRemove.Clear();
        }

        public void RemoveMolecule(Molecule molecule)
        {
            Util.RemoveMolecule(molecule, _moleculesToRemove, out _);
            OnMoleculesChanged();
        }

        public void SetMoles(Molecule molecule, float moles)
        {
            if (moles <= 0.0F)
            {
                throw new Exception(
                    "Set Moles in Mixture must be greater than 0, if you want to remove a molecule, use RemoveMolecule()");
            }

            var composition2Mutate = molecule.IsSolid() ? _solidMolecules : _mixtureComposition;

            if (!composition2Mutate.ContainsKey(molecule))
            {
                var isGas = BecomesGas(molecule);
                Util.AddMolecule(molecule, moles, _temperature,
                    composition2Mutate, _states,
                    _novelMolecules,
                    out _);
                _states[molecule] = isGas ? 1 : 0;
                OnMoleculesChanged();
                return;
            }

            composition2Mutate[molecule] = moles;
        }

        public float GetMoles(Molecule molecule)
        {
            var t = GetContent();
            return molecule.IsSolid() ? _solidMolecules.TryGetValue(molecule, out var valueSolid) ? valueSolid : 0
                : t.TryGetValue(molecule, out var value) ? value : 0;
        }

        public float AddMoles(Molecule molecule, float moles, out bool isMutating)
        {
            return AddMoles(molecule, moles, SolidForm.Powder, out isMutating);
        }

        /// <param name="form"> Only needed for a solid </param>
        private float AddMoles(Molecule molecule, float moles, SolidForm form, out bool isMutating)
        {
            var isSolid = molecule.IsSolid();
            if (isSolid) ChangePieces(molecule, GetMoles(molecule), moles, form);
            isMutating = false;
            var isNew = !isSolid && !_mixtureComposition.ContainsKey(molecule);
            var isGas = BecomesGas(molecule);

            var t = Util.AddMoles(molecule, moles, _temperature,
                _moleculesToRemove,
                isSolid ? _solidMolecules : GetContent(), _states, _novelMolecules,
                ref isMutating);
            if (isMutating) OnMoleculesChanged();
            
            if (isGas)
            {
                _states[molecule] = 1.0F;
            }
            else if (isNew)
            {
                _states[molecule] = 0.0F;
            }

            return t;
        }

        public IReadOnlyDictionary<Molecule, float> GetMixtureComposition()
        {
            return _mixtureComposition;
        }

        public void ClearMixture()
        {
            _mixtureComposition.Clear();
            _solidMolecules.Clear();
            _pieces = null;
            _indicators = null;
            _isMixtureChecked = false;
        }

        public void UpdateColor()
        {
            //Note: solids only give their color when there is nothing else in the Mixture
            _color = MixColors(_mixtureComposition.Count > 0 ? _mixtureComposition : _solidMolecules, null);
        }

        /// <summary>
        /// The color without the gas, the same as the one of the liquid given by <see cref="SeparatePhases"/>. Salts that are
        /// not dissolved make it cloudy.
        /// </summary>
        /// <param name="floatingPart"> Which part of the salts floats in the liquid, the others lie on the bottom </param>
        public Color GetLiquidColor(float floatingPart = 1)
        {
            foreach (var (molecule, moles) in _mixtureComposition)
            {
                if (moles * (1.0F - _states[molecule]) <= 0.0F) continue;
                var liquid = AddDyes(MixColors(_mixtureComposition, _states));
                return AddSalts(liquid, floatingPart);
            }

            return MixColors(_solidMolecules, null);
        }

        private Color AddSalts(Color liquid, float floatingPart)
        {
            var grams = 0.0F;
            var salts = Color.clear;
            foreach (var (solid, moles) in _solidMolecules)
            {
                //Note: metals stay in one piece
                if (solid.IsMetal) continue;

                var solidGrams = moles * solid.GetMass();
                grams += solidGrams;
                salts += ColorUtil.GetColor(solid.GetColor()) * solidGrams;
            }

            if (grams <= 0.0F) return liquid;

            salts /= grams;
            salts.a = 1.0F;
            return Color.Lerp(liquid, salts, MaxCloudiness * (1.0F - Mathf.Exp(-floatingPart * grams / CloudyGrams)));
        }

        private static Color MixColors(Dictionary<Molecule, float> content, Dictionary<Molecule, float> states)
        {
            var totalColorContribution = 0.0F;
            var totalRed = 0.0F;
            var totalGreen = 0.0F;
            var totalBlue = 0.0F;
            var totalAlpha = 64 / 255f;
            float pigments = 0, pigmentAlpha = 0;

            foreach (var (molecule, moles) in content)
            {
                var liquidMoles = states == null ? moles : moles * (1.0F - states[molecule]);
                if (states != null && liquidMoles <= 0.0F) continue;

                var color = ColorUtil.GetColor(molecule.GetColor());
                var colorContribution = liquidMoles * color.a * molecule.ColorStrength;
                //Note: a little of a colored ion is enough to color a lot of water
                var isPigment = molecule.IsDye || molecule.IsColloid || molecule.GetGasColor() != Color.white;
                if ((molecule.IsIon() || isPigment) && (color.r < 1.0F || color.g < 1.0F || color.b < 1.0F))
                    colorContribution *= IonColorStrength;
                totalColorContribution += colorContribution;
                totalRed += color.r * colorContribution;
                totalGreen += color.g * colorContribution;
                totalBlue += color.b * colorContribution;
                if (!isPigment)
                {
                    totalAlpha = Mathf.Max(totalAlpha, color.a);
                    continue;
                }

                pigments += colorContribution;
                pigmentAlpha = Mathf.Max(pigmentAlpha, color.a);
            }

            //Note: a trace of bromine is still clear
            if (pigments > 0) totalAlpha = Mathf.Max(totalAlpha, pigmentAlpha * pigments / totalColorContribution);

            return new Color(totalRed / totalColorContribution,
                totalGreen / totalColorContribution,
                totalBlue / totalColorContribution,
                totalAlpha);
        }

        private Dictionary<Molecule, float> GetContent()
        {
            return _mixtureComposition;
        }

        public IReadOnlyList<Molecule> GetMolecules()
        {
            if (_molecules != null) return _molecules;
            //Note: Get all Molecules in the Mixture, includes solid Molecules
            var molecules = new List<Molecule>(_mixtureComposition.Keys);
            molecules.AddRange(_solidMolecules.Keys);
            return molecules;
        }

        public bool ContainMolecule(Molecule solidMolecule)
        {
            return _mixtureComposition.ContainsKey(solidMolecule) || _solidMolecules.ContainsKey(solidMolecule);
        }
    }
}
