using System.Collections.Generic;
using com.ethnicthv.chemlab.engine.molecule;

namespace com.ethnicthv.chemlab.engine.equation
{
    /// <summary>
    /// A reaction that happened, with how much of it.
    /// </summary>
    public sealed class ReactionStep
    {
        /// <summary> How many of each Molecule it makes, below 0 for the ones that it uses up </summary>
        public readonly IReadOnlyDictionary<Molecule, int> Change;

        public readonly IReadOnlyCollection<Molecule> Catalysts;

        /// <summary> In the last second, below 0 if it went back </summary>
        public readonly double Moles;

        public ReactionStep(IReadOnlyDictionary<Molecule, int> change, IReadOnlyCollection<Molecule> catalysts, double moles)
        {
            Change = change;
            Catalysts = catalysts;
            Moles = moles;
        }
    }
}
