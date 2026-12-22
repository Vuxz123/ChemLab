using _VuTH.Common.Log;
using com.ethnicthv.chemlab.client.api.core.game;
using com.ethnicthv.chemlab.client.api.ui.utility;
using TMPro;
using UnityEngine;

namespace com.ethnicthv.chemlab.client.ui.utility
{
    public class NamingPanelController : UtilityPanelController, INamingPanelController
    {
        [SerializeField] private TMP_InputField nameInputField;
        
        private IHasName _target;

        public void SetupPanel(IHasName target)
        {
            _target = target;
        }

        public override void OpenPanel()
        {
            base.OpenPanel();

            //Note: set the input field text to the current name
            nameInputField.text = _target.GetName();
        }

        public override void ClosePanel()
        {
            base.ClosePanel();

            //Note: reset the input field
            nameInputField.text = "";
            
            //Note: reset the target container
            _target = null;
        }

        public void Rename()
        {
            if (_target == null)
            {
                this.LogError("Target container is null");
                return;
            }
                
            if (string.IsNullOrEmpty(nameInputField.text))
            {
                this.LogError("Invalid name");
                return;
            }
                
            _target.SetName(nameInputField.text);
                
            ClosePanel();
        }
    }
}