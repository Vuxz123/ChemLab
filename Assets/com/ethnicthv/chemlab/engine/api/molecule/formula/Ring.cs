using System.Collections.Generic;
using com.ethnicthv.chemlab.engine.api.atom;

namespace com.ethnicthv.chemlab.engine.api.molecule.formula
{
    /// <summary>
    /// A ring of a formula. Each atom is bonded to the next one, and the last one to the first one.
    /// </summary>
    public record Ring(IReadOnlyList<Atom> Atoms, bool IsAromatic);
}
