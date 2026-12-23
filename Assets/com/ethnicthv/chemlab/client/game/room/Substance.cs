using System;
using System.Collections.Generic;
using System.Linq;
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
        public string Formula { get; }

        /// <summary>
        /// The substance itself, or what is dissolved in water.
        /// </summary>
        public Molecule Molecule { get; }

        public bool IsSolid => _dissolved == null && Molecule.IsSolid();
        public bool IsSolution => _dissolved != null;

        // In moles per liter
        private readonly (Molecule Molecule, float Moles)[] _dissolved;

        public Substance(string name, Molecule molecule)
        {
            Name = name;
            Molecule = molecule;
            Formula = molecule.GetSerlializedMolecularFormula(false);
        }

        public Substance(string name, Molecule molecule, params (Molecule, float)[] dissolved) : this(name, molecule)
        {
            _dissolved = dissolved;
        }

        public Mixture CreateMixture()
        {
            if (IsSolid) throw new InvalidOperationException(Name + " is a solid");
            if (!IsSolution) return Mixture.Pure(Molecule);

            var part = 1 - _dissolved.Sum(entry => entry.Moles / entry.Molecule.GetPureConcentration());
            var mixture = Mixture.CreateMixture();
            mixture.AddMoles(Molecules.Water, part * Molecules.Water.GetPureConcentration(), out _);
            foreach (var (molecule, moles) in _dissolved) mixture.AddMoles(molecule, moles, out _);
            return mixture;
        }
    }
}
