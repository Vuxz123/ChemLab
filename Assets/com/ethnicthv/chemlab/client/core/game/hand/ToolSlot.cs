using System;
using com.ethnicthv.chemlab.client.api.core.game;
using UnityEngine;

namespace com.ethnicthv.chemlab.client.core.game.hand
{
    /// <summary>
    /// A place for one tool on a machine or a stand. The tool moves with it.
    /// </summary>
    public class ToolSlot : MonoBehaviour
    {
        public enum ToolKind
        {
            Any,
            Container,
            Dish,
            Burner,
            /// <summary> Flasks and crucibles </summary>
            Heatable
        }

        [SerializeField] private ToolKind kind;
        [Tooltip("The widest tool that fits")]
        [SerializeField] private float width = 100;
        [Tooltip("The highest tool that fits")]
        [SerializeField] private float height = 100;

        public event Action Changed = delegate { };

        public Transform Tool { get; private set; }
        public bool IsFree => Tool == null;

        public void Setup(ToolKind newKind, float newWidth, float newHeight = 100)
        {
            height = newHeight;
            kind = newKind;
            width = newWidth;
        }

        public bool Fits(Transform tool)
        {
            //Note: a stand cannot stand on itself
            if (!IsFree || transform.IsChildOf(tool) || !IsKind(tool)) return false;
            var size = ToolBox.GetBounds(tool).size;
            return size.x <= width && size.z <= width && size.y <= height;
        }

        public void Put(Transform tool)
        {
            Tool = tool;
            tool.SetParent(transform);
            tool.SetPositionAndRotation(transform.position, transform.rotation);
            Changed();
        }

        public Transform Release()
        {
            var tool = Tool;
            Tool = null;
            if (tool != null) tool.SetParent(null);
            Changed();
            return tool;
        }

        /// <summary> Find the slot that this tool is in </summary>
        public static ToolSlot FindOf(Transform tool)
        {
            return tool.parent != null && tool.parent.TryGetComponent<ToolSlot>(out var slot) && slot.Tool == tool ? slot : null;
        }

        private bool IsKind(Transform tool)
        {
            return kind switch
            {
                ToolKind.Container => tool.GetComponentInChildren<IMixtureContainer>() != null,
                ToolKind.Dish => tool.GetComponentInChildren<IMixtureContainer>() == null &&
                                 tool.GetComponentInChildren<ISolidContainer>() != null,
                ToolKind.Heatable => tool.GetComponentInChildren<IHeatable>() != null,
                ToolKind.Burner => tool.GetComponentInChildren<IFlame>() != null,
                _ => true
            };
        }
    }
}
