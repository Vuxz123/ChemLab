using System.Linq;
using com.ethnicthv.chemlab.client.api.ui;
using com.ethnicthv.chemlab.client.api.ui.compound;
using com.ethnicthv.chemlab.client.api.ui.contents;
using com.ethnicthv.chemlab.client.api.ui.element;
using com.ethnicthv.chemlab.client.api.ui.options;
using com.ethnicthv.chemlab.client.ui.compound;
using com.ethnicthv.chemlab.client.ui.contents;
using com.ethnicthv.chemlab.client.ui.element;
using com.ethnicthv.chemlab.client.ui.options;
using com.ethnicthv.chemlab.client.ui.utility;
using UnityEngine;
using UnityEngine.UI;

namespace com.ethnicthv.chemlab.client.ui
{
    public class UIManager : MonoBehaviour, IUIManager
    {
        public static IUIManager Instance { get; private set; }
        
        public ICompoundPanelController CompoundPanelController => compoundPanelController;
        public IElementPanelManager ElementPanelManager => elementPanelManager;
        public IOptionsPanelController OptionsPanelController => optionsPanelController;
        public IContentPanelController ContentPanelController => contentPanelController;
        
        public UtilityUIManager Utility => utilityUIManager;
        
        [SerializeField] private UtilityUIManager utilityUIManager;
        [SerializeField] private CompoundPanelController compoundPanelController; 
        [SerializeField] private ElementPanelManager elementPanelManager;
        [SerializeField] private OptionsPanelController optionsPanelController;
        [SerializeField] private ContentPanelController contentPanelController;
        
        [Space(10)]
        [SerializeField] private Transform hoverPanelContainer;
        
        [Tooltip("Closes the menu when it is on")]
        [SerializeField] private Toggle laboratoryTab;

        private GameObject _currentHoverPanel;
        
        private void Awake()
        {
            Instance = this;
        }
        
        public bool TryCloseView()
        {
            //Note: from the uppermost layer to the lowest
            var utility = utilityUIManager.GetComponentInChildren<UtilityPanelController>();
            if (utility != null)
            {
                utility.ClosePanel();
                return true;
            }

            if (!laboratoryTab.isOn)
            {
                laboratoryTab.isOn = true;
                return true;
            }

            if (optionsPanelController.IsOpen)
            {
                optionsPanelController.ClosePanel();
                return true;
            }

            var panel = GetComponentsInChildren<PanelController>().LastOrDefault();
            if (panel == null) return false;
            panel.ClosePanel();
            return true;
        }

        public bool IsHoverPanelOpen()
        {
            return _currentHoverPanel != null;
        }
        
        public GameObject OpenHoverPanel(GameObject hoverPanelPrefab)
        {
            if (_currentHoverPanel != null)
            {
                CloseHoverPanel();
            }
            
            _currentHoverPanel = Instantiate(hoverPanelPrefab, hoverPanelContainer);
            return _currentHoverPanel;
        }
        
        public void CloseHoverPanel()
        {
            if (_currentHoverPanel == null) return;
            Destroy(_currentHoverPanel);
            _currentHoverPanel = null;
        }
    }
}