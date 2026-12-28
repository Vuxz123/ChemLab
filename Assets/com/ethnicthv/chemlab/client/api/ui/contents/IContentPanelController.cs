using System.Collections.Generic;
using com.ethnicthv.chemlab.engine.molecule;

namespace com.ethnicthv.chemlab.client.api.ui.contents
{
    public interface IContentPanelController : IOpenablePanel, ICloseablePanel
    {
        /// <param name="title"> What the sample is called </param>
        /// <param name="found"> With the concentrations in moles per liter. Without a molecule if the player has to find it out </param>
        public void SetupResult(string title, IReadOnlyList<(Molecule Molecule, float Concentration)> found);
    }
}