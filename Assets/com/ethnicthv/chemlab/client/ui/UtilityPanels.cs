using com.ethnicthv.chemlab.client.api.ui.utility;
using com.ethnicthv.chemlab.client.ui.notebook;

namespace com.ethnicthv.chemlab.client.ui
{
    /// <summary>
    /// The dialogs that tools and furniture open.
    /// </summary>
    public class UtilityPanels
    {
        public IPouringPanelController PouringPanelController { get; }
        public INamingPanelController NamingPanelController { get; }
        public IAddMoleculePanelController AddMoleculePanelController { get; }
        public SubstanceDialog SubstancePanelController { get; }
        public FindDialog FindPanelController { get; }
        public ReactionDialog ReactionPanelController { get; }

        public UtilityPanels(NotebookInterface notebook)
        {
            PouringPanelController = notebook.Pour;
            NamingPanelController = notebook.Label;
            AddMoleculePanelController = notebook.AddToBottle;
            SubstancePanelController = notebook.Substances;
            FindPanelController = notebook.Find;
            ReactionPanelController = notebook.Reactions;
        }
    }
}
