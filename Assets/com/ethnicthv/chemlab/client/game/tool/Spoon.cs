using System;
using System.Collections.Generic;
using com.ethnicthv.chemlab.client.api.core.game;
using com.ethnicthv.chemlab.client.core.game;
using UnityEngine;

namespace com.ethnicthv.chemlab.client.game.tool
{
    /// <summary>
    /// Takes solids out of jars, dishes and liquids, and puts them somewhere else.
    /// </summary>
    public class Spoon : MonoBehaviour, IInteractable, IHandTool, IHasMass, IGauge
    {
        [Tooltip("In grams")]
        [SerializeField] private float capacity = 5;
        [Tooltip("In grams")]
        [SerializeField] private float emptyMass = 30;
        [SerializeField] private Renderer heap;

        private bool _isTaking;
        private Vector3 _heapSize;

        public SolidPortion Portion { get; } = new();

        private void Awake()
        {
            _heapSize = heap.transform.localScale;
            UpdateHeap();
        }

        public string GetUse(GameObject target, out HandPose pose)
        {
            pose = HandPose.Dip;
            return CanTake(target) ? "Scoop" : SolidTransfer.GetUse(Portion, target);
        }

        public string Use(GameObject target, float seconds, float usedSeconds)
        {
            if (usedSeconds <= 0) _isTaking = CanTake(target);

            var message = _isTaking
                ? Take(target, SolidTransfer.GetGrams(seconds, usedSeconds))
                : SolidTransfer.Put(Portion, target, seconds, usedSeconds);
            UpdateHeap();
            return message;
        }

        public void EndUse()
        {
        }

        //Note: a jar always gives more, but from a dish only an empty spoon takes, a full one puts it there
        private bool CanTake(GameObject target)
        {
            var source = target.GetComponentInParent<ISolidSource>();
            var solid = source?.FindSolid();
            if (solid == null || !Portion.CanAdd(solid, source.GetForm(), out _) || Portion.Grams >= capacity) return false;
            return Portion.IsEmpty || target.GetComponentInParent<ISolidReceiver>() == null;
        }

        private string Take(GameObject target, float grams)
        {
            var source = target.GetComponentInParent<ISolidSource>();
            var solid = source.FindSolid();
            grams = Mathf.Min(grams, capacity - Portion.Grams);
            var form = source.GetForm();
            if (grams > 0 && solid != null && Portion.CanAdd(solid, form, out _))
            {
                //Note: before it is taken, as a vessel that gets empty forgets it
                Portion.Secrets.Add(source.Secrets);
                Portion.AddGrams(solid, source.TakeSolid(grams, out var water), water, form);
                if (Portion.IsEmpty) Portion.Clear();
                SolidTransfer.PlaySound(target.transform.position);
            }

            return Portion.Grams >= capacity ? "The spoon is full" : null;
        }

        private void UpdateHeap()
        {
            heap.enabled = !Portion.IsEmpty;
            if (Portion.IsEmpty) return;
            heap.material.color = SolidDisplayManager.Instance.GetSolidColor(Portion.Solid);
            heap.transform.localScale = _heapSize * Mathf.Pow(Mathf.Clamp01(Portion.Grams / capacity), 1 / 3f);
        }

        public string GetReading()
        {
            return Portion.IsEmpty ? "empty" : $"with {Portion.Form.Name.ToLower()}";
        }

        public float GetMass() => emptyMass + Portion.Mass;
        public Transform GetMainTransform() => transform.parent;
        public List<(string name, Action onClick)> GetOptions() => new();
        public List<(string name, Action onClick)> GetDropOptions(GameObject other) => null;
        public (GameObject panelObject, Action<GameObject> setupFunction) GetHoverPanel() => (null, null);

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
