using System;
using System.Collections.Generic;
using com.ethnicthv.chemlab.client.api.core.game;
using com.ethnicthv.chemlab.client.core.game;
using TMPro;
using UnityEngine;

namespace com.ethnicthv.chemlab.client.game.room
{
    /// <summary>
    /// A labelled jar. Drop it on a tool to put some of its substance in there.
    /// </summary>
    public class SubstanceJar : MonoBehaviour, IInteractable
    {
        private const float Fill = 0.8f;

        [SerializeField] private Vessel vessel;
        [SerializeField] private Renderer content;
        [SerializeField] private Material powder;
        [SerializeField] private TextMeshPro label;

        private SubstanceSupply _supply;
        private Vector3 _home;
        private bool _isExtra;

        /// <param name="substance">What is in the jar</param>
        /// <param name="isExtra">Whether the jar has no place of its own in the cabinets</param>
        public void Setup(Substance substance, bool isExtra)
        {
            _supply = new SubstanceSupply(substance);
            _isExtra = isExtra;
            _home = transform.parent.position;
            transform.parent.name = substance.Name;
            label.text = substance.Name;

            if (substance.IsSolid) content.sharedMaterial = powder;
            vessel.ShowLiquid(Fill, substance.IsSolid
                ? SolidDisplayManager.Instance.GetSolidColor(substance.Molecule)
                : _supply.GetMixture().GetLiquidColor());
        }

        private void OnEnable()
        {
            InteractableManager.RegisterInteractable(gameObject, this);
        }

        private void OnDisable()
        {
            InteractableManager.UnregisterInteractable(gameObject);
        }

        //Note: the jar is round, so its label can always be read
        private void LateUpdate()
        {
            var view = transform.position - ClientManager.Instance.mainCamera.transform.position;
            view.y = 0;
            if (view != Vector3.zero) transform.rotation = Quaternion.LookRotation(view);
        }

        public Transform GetMainTransform()
        {
            return transform.parent;
        }

        public List<(string name, Action onClick)> GetOptions()
        {
            var options = new List<(string name, Action onClick)>();
            if (_isExtra) options.Add(("Remove", () => Destroy(transform.parent.gameObject)));
            else if (transform.parent.position != _home) options.Add(("Put back", () => transform.parent.position = _home));
            return options;
        }

        public List<(string name, Action onClick)> GetDropOptions(GameObject other)
        {
            return InstrumentManager.TryGetInstrument(other, out var tool) ? _supply.GetOptions(tool) : null;
        }

        public (GameObject panelObject, Action<GameObject> setupFunction) GetHoverPanel()
        {
            return (null, null);
        }

        public void OnInteract()
        {
        }

        public void OnHover()
        {
        }

        public void OnDrop(GameObject other)
        {
        }
    }
}
