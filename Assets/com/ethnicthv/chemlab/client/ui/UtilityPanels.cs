using com.ethnicthv.chemlab.client.api.ui.utility;
using com.ethnicthv.chemlab.client.ui.notebook;

namespace com.ethnicthv.chemlab.client.ui
{
    /// <summary>
    /// The dialogs that tools and furniture open.
    /// </summary>
    public class UtilityPanels
    {
        public GuessDialog GuessPanelController { get; }
        public INamingPanelController NamingPanelController { get; }
        public SubstanceDialog SubstancePanelController { get; }
        public FindDialog FindPanelController { get; }
        public ReactionDialog ReactionPanelController { get; }

        public UtilityPanels(NotebookInterface notebook)
        {
            GuessPanelController = notebook.Guess;
            NamingPanelController = notebook.Label;
            SubstancePanelController = notebook.Substances;
            FindPanelController = notebook.Find;
            ReactionPanelController = notebook.Reactions;
        }
    }
}
