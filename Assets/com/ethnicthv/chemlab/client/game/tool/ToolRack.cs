using System;
using System.Collections.Generic;
using com.ethnicthv.chemlab.client.api.core.game;
using UnityEngine;

namespace com.ethnicthv.chemlab.client.game.tool
{
    /// <summary>
    /// A stand that can be carried with everything in it.
    /// </summary>
    public class ToolRack : MonoBehaviour, IInteractable, IHasMass
    {
        [Tooltip("In grams")]
        [SerializeField] private float mass = 200;

        public float GetMass() => mass;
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
