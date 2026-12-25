using com.ethnicthv.chemlab.client.api.ui.compound;
using com.ethnicthv.chemlab.client.api.ui.contents;
using com.ethnicthv.chemlab.client.api.ui.element;
using com.ethnicthv.chemlab.client.api.ui.options;
using com.ethnicthv.chemlab.client.ui;
using com.ethnicthv.chemlab.client.ui.notebook;

namespace com.ethnicthv.chemlab.client.api.ui
{
    public interface IUIManager
    {
        public UtilityPanels Utility { get; }
        public ICompoundPanelController CompoundPanelController { get; }
        public IElementPanelManager ElementPanelManager { get; }
        public IOptionsPanelController OptionsPanelController { get; }

        /// <summary> Tells everything about a mixture, so only a machine that measures it may open it </summary>
        public IContentPanelController ContentPanelController { get; }

        /// <summary> The screen of the tablet that the player holds </summary>
        public TabletWindow Tablet { get; }

        /// <summary> What lies on the view of the player </summary>
        public HudView Hud { get; }
        public MarkerView Marker { get; }
        public TimeView Time { get; }

        /// <summary> What the player sees when they faint and wake up </summary>
        public FaintView Faint { get; }

        /// <summary> Whether something is open that needs the pointer </summary>
        public bool IsViewOpen { get; }

        /// <summary>
        /// Close the uppermost view, or pause the game if none is open.
        /// </summary>
        public void GoBack();

        /// <summary>
        /// The keys belong to the laboratory again, and no longer to a button that was used last.
        /// </summary>
        public void ReleaseKeys();
    }
}
