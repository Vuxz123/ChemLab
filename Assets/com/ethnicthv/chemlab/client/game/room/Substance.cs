using System;
using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.chemlab.client.api.core;
using com.ethnicthv.chemlab.client.core.game;
using com.ethnicthv.chemlab.engine.equation;
using com.ethnicthv.chemlab.engine.mixture;
using com.ethnicthv.chemlab.engine.molecule;

namespace com.ethnicthv.chemlab.client.game.room
{
    /// <summary>
    /// What a jar of the laboratory holds: a pure substance, or a solution in water.
    /// </summary>
    public class Substance
    {
        public string Name { get; }
        public string Formula { get; private set; }

        /// <summary>
        /// The substance itself, or what is dissolved in water.
        /// </summary>
        public Molecule Molecule { get; }

        public bool IsSolid => _dissolved == null && Molecule.IsSolid();
        public bool IsSolution => _dissolved != null;

        /// <summary> What the player has to find out, null if the name says it all </summary>
        public string Secret { get; private set; }

        /// <summary> The player has to find it out, and did not until now </summary>
        public bool IsUnknown => Secret != null && !_isFoundOut;

        /// <summary> Everything that it could be, for a player who has not found it out </summary>
        public IReadOnlyList<Molecule> Candidates { get; private set; }

        private bool _isFoundOut;
        private Indicator _indicator;
        private float _indicatorGrams;

        // In moles per liter
        private readonly (Molecule Molecule, float Moles)[] _dissolved;

        // Household bleach: about 5% of sodium hypochlorite, with the salt that is made together with it, and a little lye that
        // keeps it from giving chlorine
        private static readonly (Molecule, float)[] Bleach =
        {
            (Molecules.SodiumIon, 1.42f), (Molecules.Hypochlorite, 0.7f), (Molecules.Chloride, 0.7f), (Molecules.Hydroxide, 0.02f)
        };

        // Iodine nearly does not dissolve in water, so it is sold with potassium iodide that holds it
        private static readonly (Molecule, float)[] IodineSolution =
        {
            (Molecules.Iodine, 0.05f), (Molecules.PotassiumIon, 0.15f), (Molecules.Iodide, 0.15f)
        };

        // About 10%, as the pure one is too dangerous to be sold
        private static readonly (Molecule, float)[] PeroxideSolution = { (Molecules.HydrogenPeroxide, 3f) };

        public Substance(string name, Molecule molecule)
        {
            Name = name;
            Molecule = molecule;
            if (molecule == Molecules.SodiumHypochlorite)
            {
                Name = $"Bleach ({name})";
                _dissolved = Bleach;
            }
            else if (molecule == Molecules.Iodine)
            {
                Name = $"{name} Solution";
                _dissolved = IodineSolution;
            }
            else if (molecule == Molecules.HydrogenPeroxide)
            {
                Name = $"{name} Solution";
                _dissolved = PeroxideSolution;
            }

            Formula = molecule.GetSerlializedMolecularFormula(false);
        }

        public Substance(string name, Molecule molecule, params (Molecule, float)[] dissolved) : this(name, molecule)
        {
            _dissolved = dissolved;
        }

        /// <param name="grams"> In a liter of water </param>
        public static Substance CreateIndicator(Indicator indicator, float grams)
        {
            return new Substance(indicator.Name, Molecules.Water, Array.Empty<(Molecule, float)>())
            {
                Formula = "", _indicator = indicator, _indicatorGrams = grams
            };
        }

        /// <param name="secret"> The answer </param>
        /// <param name="candidates"> What it could be in another game, as the player must not see a difference between them </param>
        public Substance WithSecret(string secret, params Molecule[] candidates)
        {
            Secret = secret;
            Candidates = candidates.Length > 0 ? candidates : new[] { Molecule };
            return this;
        }

        public void FindOut() => _isFoundOut = true;

        /// <param name="answer"> The name or the formula of the substance, as the player writes it </param>
        /// <returns> Whether it is right </returns>
        public bool TryFindOut(string answer, ITranslator translator)
        {
            answer = answer.Trim();
            var formula = TextbookFormula.Write(Molecule);
            var isRight = string.Equals(answer, formula, StringComparison.OrdinalIgnoreCase) ||
                          string.Equals(answer, MoleculeNames.Get(translator, Molecule), StringComparison.OrdinalIgnoreCase) ||
                          ChemicalFormula.Count(answer) is { } atoms && ChemicalFormula.HasSameAtoms(atoms, ChemicalFormula.Count(formula));
            if (isRight) FindOut();
            return isRight;
        }

        public Mixture CreateMixture()
        {
            if (IsSolid) throw new InvalidOperationException(Name + " is a solid");
            if (!IsSolution) return Mixture.Pure(Molecule);

            var part = 1 - _dissolved.Sum(entry => entry.Moles / entry.Molecule.GetPureConcentration());
            var mixture = Mixture.CreateMixture();
            mixture.AddMoles(Molecules.Water, part * Molecules.Water.GetPureConcentration(), out _);
            foreach (var (molecule, moles) in _dissolved) mixture.AddMoles(molecule, moles, out _);
            if (_indicator != null) mixture.AddIndicator(_indicator, _indicatorGrams);
            return mixture;
        }
    }
}
