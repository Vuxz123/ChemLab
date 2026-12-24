using System;
using System.Collections.Generic;
using com.ethnicthv.chemlab.client.api.core.game;
using UnityEngine;

namespace com.ethnicthv.chemlab.client.game.tool
{
    /// <summary>
    /// A small tool that is taken into the hand to use it.
    /// </summary>
    public abstract class HandheldTool : MonoBehaviour, IInteractable, IHandTool, IHasMass
    {
        [Tooltip("In grams")]
        [SerializeField] private float mass = 45;

        public abstract string GetUse(GameObject target, out HandPose pose);
        public abstract string Use(GameObject target, float seconds, float usedSeconds);

        public virtual void EndUse()
        {
        }

        public virtual float GetMass() => mass;
        public Transform GetMainTransform() => transform.parent;
        public virtual List<(string name, Action onClick)> GetOptions() => new();
        public virtual List<(string name, Action onClick)> GetDropOptions(GameObject other) => null;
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
