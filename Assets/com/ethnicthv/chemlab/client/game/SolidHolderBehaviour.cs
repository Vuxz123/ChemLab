using _VuTH.Common.Log;
using System;
using System.Collections.Generic;
using com.ethnicthv.chemlab.client.api.core;
using com.ethnicthv.chemlab.client.api.core.game;
using com.ethnicthv.chemlab.client.core.game;
using com.ethnicthv.chemlab.client.game.room;
using com.ethnicthv.chemlab.engine.mixture;
using com.ethnicthv.chemlab.engine.molecule;
using UnityEngine;
using com.ethnicthv.chemlab.client.game.tool;

namespace com.ethnicthv.chemlab.client.game
{
    public class SolidHolderBehaviour : MonoBehaviour, IInstrument, ISolidContainer, IInteractable, IPluggable, IHandTool,
        IHasMass, ISolidSource, ISolidReceiver
    {
        [SerializeField] private Renderer solidRenderer;
        [Tooltip("In grams")]
        [SerializeField] private float capacity = 50;
        [Tooltip("In grams")]
        [SerializeField] private float emptyMass = 60;

        private readonly SolidPortion _portion = new();
        private Vector3 _heapSize;

        public SecretContents Secrets => _portion.Secrets;

        public List<IInteractablePlugin> Plugins { get; } = new();

        private IPluggable _pluggable => this;

        private void Awake()
        {
            _pluggable.TryAddAllPlugins(gameObject);
            _heapSize = solidRenderer.transform.localScale;
        }

        private void OnEnable()
        {
            InstrumentManager.AddInstrument(gameObject, this);
            
            UpdateSolid();
        }
        
        private void OnDisable()
        {
            InstrumentManager.RemoveInstrument(gameObject);
        }

        public void OnInteract()
        {
        }

        public List<(string name, Action onClick)> GetOptions()
        {
            var options = new List<(string, Action)>();
            
            _pluggable.ForEachPlugin(p => p.OnGetOptions(ref options));
            
            return options;
        }

        public void OnHover()
        {
        }

        public (GameObject panelObject, Action<GameObject> setupFunction) GetHoverPanel()
        {
            return (null, null);
        }

        public Transform GetMainTransform()
        {
            return transform.parent;
        }

        public void OnDrop(GameObject other)
        {
        }

        public List<(string name, Action onClick)> GetDropOptions(GameObject other)
        {
            if (other == null) return null;

            if (!InstrumentManager.TryGetInstrument(other, out var otherInstrument)) return null;
            
            switch (otherInstrument)
            {
                case IMixtureContainer and ISolidContainer mixtureWithSolid:
                    return new List<(string, Action)>
                    {
                        ("Add to mixture", () => AddToMixture(mixtureWithSolid))
                    };
                case ISolidContainer solidContainer:
                    return new List<(string, Action)>
                    {
                        ("Transfer solid", () => TransferSolid(solidContainer))
                    };
            }

            return null;
        }

        public void AddSolidMolecule(Molecule solidMolecule, float moles)
        {
            AddSolidMolecule(solidMolecule, moles, SolidForm.Powder);
        }

        public void AddSolidMolecule(Molecule solidMolecule, float moles, SolidForm form)
        {
            Receive(solidMolecule, moles, 0, form);
        }

        public bool CanReceive(Molecule solid, out string problem)
        {
            problem = !_portion.CanAdd(solid) ? "There is another solid" : _portion.Grams >= capacity ? "It is full" : null;
            return problem == null;
        }

        public void Receive(Molecule solid, float moles, float water, SolidForm form)
        {
            if (!_portion.CanAdd(solid))
            {
                this.LogWarning("SolidHolder already contains a different solid molecule");
                return;
            }

            _portion.Add(solid, moles, water, form);
            UpdateSolid();
        }

        public Molecule FindSolid()
        {
            return _portion.Solid;
        }

        public SolidForm GetForm()
        {
            return _portion.Form;
        }

        public float TakeSolid(float grams, out float water)
        {
            var part = _portion.Take(grams);
            UpdateSolid();
            water = part.Water;
            return part.Grams;
        }

        /// <param name="water"> In grams, how much water leaves the solid </param>
        public void Dry(float water)
        {
            _portion.Dry(water);
        }

        public float GetMass()
        {
            return emptyMass + _portion.Mass;
        }

        public string GetUse(GameObject target, out HandPose pose)
        {
            pose = HandPose.Tilt;
            return SolidTransfer.GetUse(_portion, target);
        }

        public string Use(GameObject target, float seconds, float usedSeconds)
        {
            var message = SolidTransfer.Put(_portion, target, seconds, usedSeconds);
            UpdateSolid();
            return message;
        }

        public void EndUse()
        {
        }

        public void RemoveSolidMolecule(Molecule solidMolecule)
        {
            if (_portion.Solid == solidMolecule) ClearSolid();
        }

        public bool IsSolidEmpty()
        {
            return _portion.IsEmpty;
        }

        public void ClearSolid()
        {
            _portion.Clear();
            UpdateSolid();
        }

        public bool ContainsSolidMolecule(Molecule solidMolecule)
        {
            return !_portion.IsEmpty && _portion.Solid == solidMolecule;
        }

        public float GetSolidMoleculeAmount(Molecule solidMolecule)
        {
            return ContainsSolidMolecule(solidMolecule) ? _portion.Moles : 0;
        }

        public bool TryGetSolidMoleculeAmount(Molecule solidMolecule, out float amount)
        {
            amount = GetSolidMoleculeAmount(solidMolecule);
            return amount > 0;
        }

        private void UpdateSolid()
        {
            solidRenderer.enabled = !_portion.IsEmpty;
            if (_portion.IsEmpty) return;

            solidRenderer.material.color = SolidDisplayManager.Instance.GetSolidColor(_portion.Solid);
            solidRenderer.transform.localScale = _heapSize * Mathf.Pow(Mathf.Clamp01(_portion.Grams / capacity), 1 / 3f);
        }

        private void TransferSolid(ISolidContainer other)
        {
            if (IsSolidEmpty()) return;
            //Note: the target must be empty or already hold the same solid
            if (!other.IsSolidEmpty() && !other.ContainsSolidMolecule(_portion.Solid)) return;
            GiveSolid(other);
        }

        private void AddToMixture(ISolidContainer other)
        {
            if (IsSolidEmpty()) return;
            //Note: keep the solid if it cannot get in, as through a stopper
            if (other is ISolidReceiver receiver && !receiver.CanReceive(_portion.Solid, out _)) return;
            GiveSolid(other);
        }

        private void GiveSolid(ISolidContainer other)
        {
            other.AddSolidMolecule(_portion.Solid, _portion.Moles, _portion.Form);
            (other as ISolidReceiver)?.Secrets?.Add(Secrets);
            ClearSolid();
        }
    }
}
