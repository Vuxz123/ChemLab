using System;
using System.Collections.Generic;
using com.ethnicthv.chemlab.client.api.core.game;
using com.ethnicthv.chemlab.client.core.game;
using com.ethnicthv.chemlab.engine.molecule;
using TMPro;
using UnityEngine;

namespace com.ethnicthv.chemlab.client.game.room
{
    /// <summary>
    /// A labelled jar. Liquids are poured out of it, solids are taken out with a spoon.
    /// </summary>
    public class SubstanceJar : MonoBehaviour, IInteractable, ILiquidSource, ISolidSource, IHasMass
    {
        private const float Fill = 0.8f;

        // The cap is off while the jar is tilted, and a moment after a spoon was in it
        private const float LargestClosedTilt = 20;
        private const float OpenSeconds = 0.4f;

        // In grams
        private const float Mass = 400;

        [SerializeField] private Vessel vessel;
        [SerializeField] private Renderer content;
        [SerializeField] private Material powder;
        [SerializeField] private TextMeshPro label;
        [SerializeField] private Renderer cap;

        private Substance _substance;
        private SubstanceSupply _supply;
        private Vector3 _home;
        private bool _isExtra;
        private float _openUntil;

        /// <summary> Null while the player has to find out what is in it </summary>
        public string Formula => _substance.Secret != null && label.text != _substance.Secret ? null : _substance.Formula;

        /// <param name="substance">What is in the jar</param>
        /// <param name="isExtra">Whether the jar has no place of its own in the cabinets</param>
        public void Setup(Substance substance, bool isExtra)
        {
            _substance = substance;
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

        //Note: the jar is round, so its label can always be read
        private void LateUpdate()
        {
            cap.enabled = Time.time > _openUntil && Vector3.Angle(transform.up, Vector3.up) < LargestClosedTilt;
            //Note: in the hand it can be tilted
            if (!GetComponent<Collider>().enabled)
            {
                transform.localRotation = Quaternion.identity;
                return;
            }

            var view = transform.position - ClientManager.Instance.mainCamera.transform.position;
            view.y = 0;
            if (view != Vector3.zero) transform.rotation = Quaternion.LookRotation(view);
        }

        public IMixtureContainer GetLiquid()
        {
            return _substance.IsSolid ? null : _supply;
        }

        public Molecule FindSolid()
        {
            return _substance.IsSolid ? _substance.Molecule : null;
        }

        public float TakeSolid(float grams, out float water)
        {
            water = 0;
            _openUntil = Time.time + OpenSeconds;
            return grams;
        }

        public float GetMass()
        {
            return Mass;
        }

        public Transform GetMainTransform()
        {
            return transform.parent;
        }

        public List<(string name, Action onClick)> GetOptions()
        {
            var options = new List<(string name, Action onClick)>();
            if (_substance.Secret != null && label.text != _substance.Secret) options.Add(("Show the answer", ShowSecret));
            if (_isExtra) options.Add(("Remove", () => Destroy(transform.parent.gameObject)));
            else if (transform.parent.position != _home) options.Add(("Put back", () => transform.parent.position = _home));
            return options;
        }

        private void ShowSecret()
        {
            label.text = transform.parent.name = _substance.Secret;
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
