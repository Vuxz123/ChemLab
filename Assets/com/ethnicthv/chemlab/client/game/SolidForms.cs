using System.Collections.Generic;
using com.ethnicthv.chemlab.engine.mixture;
using com.ethnicthv.chemlab.engine.molecule;

namespace com.ethnicthv.chemlab.client.game
{
    /// <summary>
    /// Remembers in which form each solid was put somewhere.
    /// </summary>
    public class SolidForms
    {
        private readonly Dictionary<Molecule, SolidForm> _forms = new();

        /// <summary> What was not put in, such as the product of a reaction, is a powder </summary>
        public SolidForm Get(Molecule solid)
        {
            return solid != null && _forms.TryGetValue(solid, out var form) ? form : SolidForm.Powder;
        }

        public void Set(Molecule solid, SolidForm form) => _forms[solid] = form;
        public void Clear() => _forms.Clear();
    }
}
