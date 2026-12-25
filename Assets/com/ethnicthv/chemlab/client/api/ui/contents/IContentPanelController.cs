using System.Collections.Generic;
using com.ethnicthv.chemlab.engine.molecule;

namespace com.ethnicthv.chemlab.client.api.ui.contents
{
    public interface IContentPanelController : IOpenablePanel, ICloseablePanel
    {
        /// <param name="title"> What the sample is called </param>
        /// <param name="found"> With the concentrations in moles per liter </param>
        public void SetupResult(string title, IReadOnlyList<(Molecule Molecule, float Concentration)> found);
    }
}