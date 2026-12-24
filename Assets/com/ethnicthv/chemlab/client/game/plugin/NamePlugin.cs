using System;
using System.Collections.Generic;
using com.ethnicthv.chemlab.client.api.core.game;
using com.ethnicthv.chemlab.client.game.label;
using com.ethnicthv.chemlab.client.ui;
using UnityEngine;

namespace com.ethnicthv.chemlab.client.game.plugin
{
    public class NamePlugin : MonoBehaviour, IInteractablePlugin, IHasName
    {
        [SerializeField] private string interactableName;
        
        [Tooltip("The name is written on it, it can be missing on flat things")]
        [SerializeField] private Sticker label;

        public void OnGetOptions(ref List<(string name, Action onClick)> options)
        {
            options.Add(("Rename", Rename));
        }

        public string GetName()
        {
            return interactableName;
        }

        public void SetName(string newName)
        {
            interactableName = newName;
            if (label != null) label.Text = newName;
        }

        private void Rename()
        {
            UIManager.Instance.Utility.NamingPanelController.SetupPanel(this);
            UIManager.Instance.Utility.NamingPanelController.OpenPanel();
        }
    }
}