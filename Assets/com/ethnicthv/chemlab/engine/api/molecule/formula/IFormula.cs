using System;
using System.Collections.Generic;
using com.ethnicthv.chemlab.engine.api.atom;

namespace com.ethnicthv.chemlab.engine.api.molecule.formula
{
    public interface IFormula: ICloneable, IFormulaAtomDataChecker
    {
        public Dictionary<Atom, List<Bond>> CloneStructure();
        public IReadOnlyDictionary<Atom, IReadOnlyList<Bond>> GetStructure();
        public IReadOnlyList<Ring> GetRings();

        /// <summary> The atoms that are bonded together. A salt has one part for each ion, other molecules only one. </summary>
        public IReadOnlyList<IReadOnlyList<Atom>> GetParts();
        public Atom GetStartAtom();
        public IReadOnlyList<Atom> GetAtoms();
        public IReadOnlyList<Bond> GetBonds();
        public IReadOnlyList<Bond> GetAtomBonds(Atom atom);

        /// <returns> null if it has no sides, or if they are not known </returns>
        public DoubleBondSides? FindSides(Atom first, Atom second);
        public string Serialize();
    }
}