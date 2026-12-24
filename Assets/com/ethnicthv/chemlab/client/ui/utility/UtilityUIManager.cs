using com.ethnicthv.chemlab.client.api.ui.utility;
using UnityEngine;

namespace com.ethnicthv.chemlab.client.ui.utility
{
    public class UtilityUIManager : MonoBehaviour
    {
        public IPouringPanelController PouringPanelController => pouringPanelController;
        public INamingPanelController NamingPanelController => namingPanelController;
        public IAddMoleculePanelController AddMoleculePanelController => addMoleculePanelController;
        
        public SubstancePanelController SubstancePanelController => substancePanelController;
        public FindPanelController FindPanelController => findPanelController;
        public ReactionPanelController ReactionPanelController => reactionPanelController;
        
        [SerializeField] private PouringPanelController pouringPanelController;
        [SerializeField] private NamingPanelController namingPanelController;
        [SerializeField] private AddMoleculePanelController addMoleculePanelController;
        [SerializeField] private SubstancePanelController substancePanelController;
        [SerializeField] private FindPanelController findPanelController;
        [SerializeField] private ReactionPanelController reactionPanelController;
    }
}