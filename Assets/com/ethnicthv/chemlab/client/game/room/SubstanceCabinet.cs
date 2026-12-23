using System;
using System.Collections.Generic;
using com.ethnicthv.chemlab.client.api.core.game;
using com.ethnicthv.chemlab.client.core.game;
using com.ethnicthv.chemlab.client.ui;
using UnityEngine;

namespace com.ethnicthv.chemlab.client.game.room
{
    /// <summary>
    /// Click the cabinet to search for a substance that has no jar in it.
    /// </summary>
    public class SubstanceCabinet : MonoBehaviour, IInteractable
    {
        [SerializeField] private SubstanceStore store;

        private void OnEnable()
        {
            InteractableManager.RegisterInteractable(gameObject, this);
        }

        private void OnDisable()
        {
            InteractableManager.UnregisterInteractable(gameObject);
        }

        public void OnInteract()
        {
            var panel = UIManager.Instance.Utility.SubstancePanelController;
            panel.SetupPanel(store);
            panel.OpenPanel();
        }

        public List<(string name, Action onClick)> GetOptions()
        {
            return new List<(string name, Action onClick)> { ("Search substances", OnInteract) };
        }

        public Transform GetMainTransform()
        {
            return transform;
        }

        public (GameObject panelObject, Action<GameObject> setupFunction) GetHoverPanel()
        {
            return (null, null);
        }

        public List<(string name, Action onClick)> GetDropOptions(GameObject other)
        {
            return null;
        }

        public void OnHover()
        {
        }

        public void OnDrop(GameObject other)
        {
        }
    }
}
