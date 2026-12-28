using System;
using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.chemlab.client.api.core.game;
using com.ethnicthv.chemlab.client.core.game;
using com.ethnicthv.chemlab.client.game.label;
using com.ethnicthv.chemlab.engine.mixture;
using com.ethnicthv.chemlab.engine.molecule;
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
        [SerializeField] private Sticker label;
        [SerializeField] private Renderer cap;

        private Substance _substance;
        private SubstanceSupply _supply;
        private Pose _home;
        private bool _isExtra;
        private float _openUntil;

        /// <summary> Null while the player has to find out what is in it </summary>
        public string Formula => _substance.IsUnknown ? null : _substance.Formula;

        public SecretContents Secrets => _supply.Secrets;

        /// <param name="substance">What is in the jar</param>
        /// <param name="isExtra">Whether the jar has no place of its own in the cabinets</param>
        public void Setup(Substance substance, bool isExtra)
        {
            _substance = substance;
            _supply = new SubstanceSupply(substance);
            _isExtra = isExtra;
            _home = new Pose(transform.parent.position, transform.parent.rotation);
            transform.parent.name = substance.Name;
            label.Text = substance.Name;

            if (substance.IsSolid) content.sharedMaterial = powder;
            vessel.ShowLiquid(Fill, substance.IsSolid
                ? SolidDisplayManager.Instance.GetSolidColor(substance.Molecule)
                : _supply.GetMixture().GetLiquidColor());
        }

        private void LateUpdate()
        {
            cap.enabled = Time.time > _openUntil && Vector3.Angle(transform.up, Vector3.up) < LargestClosedTilt;
        }

        public IMixtureContainer GetLiquid()
        {
            return _substance.IsSolid ? null : _supply;
        }

        public Molecule FindSolid()
        {
            return _substance.IsSolid ? _substance.Molecule : null;
        }

        public SolidForm GetForm()
        {
            return _supply.Form;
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
            if (_substance.Secret != null && label.Text != _substance.Secret) options.Add(("Show the answer", ShowSecret));
            options.AddRange(GetForms());
            if (_isExtra) options.Add(("Remove", () => Destroy(transform.parent.gameObject)));
            else if (transform.parent.position != _home.position)
                options.Add(("Put back", () => transform.parent.SetPositionAndRotation(_home.position, _home.rotation)));
            return options;
        }

        private IEnumerable<(string name, Action onClick)> GetForms()
        {
            if (!_substance.IsSolid) return Enumerable.Empty<(string, Action)>();
            return SolidForm.FindFor(_substance.Molecule).Where(form => form != _supply.Form)
                .Select(form => ($"Take {form.Name.ToLower()}", (Action)(() => _supply.Form = form)));
        }

        private void ShowSecret()
        {
            _substance.FindOut();
            label.Text = transform.parent.name = _substance.Secret;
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
