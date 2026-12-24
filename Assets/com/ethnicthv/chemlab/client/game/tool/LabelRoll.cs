using System;
using System.Collections.Generic;
using com.ethnicthv.chemlab.client.api.core.game;
using com.ethnicthv.chemlab.client.core.game;
using com.ethnicthv.chemlab.client.game.effect;
using com.ethnicthv.chemlab.client.game.label;
using com.ethnicthv.chemlab.client.ui;
using UnityEngine;

namespace com.ethnicthv.chemlab.client.game.tool
{
    /// <summary>
    /// Sticks labels with any text on everything, where the player looks.
    /// </summary>
    public class LabelRoll : HandheldTool
    {
        private static readonly Vector2 Size = new(1.7f, 0.75f);

        [SerializeField] private Sticker labelPrefab;

        public override string GetUse(GameObject target, out HandPose pose)
        {
            pose = HandPose.Over;
            return FindLabel(target) == null ? "Stick a label" : "Change the label";
        }

        public override string Use(GameObject target, float seconds, float usedSeconds)
        {
            if (usedSeconds > 0) return null;
            var label = FindLabel(target);
            if (label != null) Write(label);
            else if (TryFindPlace(target.GetComponent<Collider>(), PointerRaycast.GetRay(), out var owner, out var shape))
                Write(new NewLabel(text => Stick(owner, shape, text)));
            else return "There is no room for a label";
            return null;
        }

        public override List<(string name, Action onClick)> GetDropOptions(GameObject other)
        {
            var label = FindLabel(other);
            return label == null ? null : new List<(string name, Action onClick)> { ("Take the label off", () => label.SetName("")) };
        }

        public static bool TryFindPlace(Collider target, Ray ray, out Transform owner, out LabelShape shape)
        {
            var surface = LabelSurface.Of(target);
            (owner, shape) = (surface.Owner, null);
            if (!surface.TryHit(ray, PointerRaycast.Reach, out var point, out var normal)) return false;
            //Note: on a table, the letters are upright for the player
            var up = Mathf.Abs(normal.y) > 0.9f ? Vector3.ProjectOnPlane(ray.direction, Vector3.up) : Vector3.up;
            return surface.TryCover(point, normal, up, Size, out shape);
        }

        public Sticker Stick(Transform owner, LabelShape shape, string text)
        {
            //Note: the tool could be gone by now
            if (owner == null || string.IsNullOrWhiteSpace(text)) return null;
            var label = Instantiate(labelPrefab);
            label.Stick(owner, shape);
            label.Text = text;
            foreach (var part in label.GetComponentsInChildren<Transform>(true)) part.gameObject.layer = owner.gameObject.layer;
            LabSound.Play(EffectAssets.Instance.thud, shape.Pose.position, 0.3f);
            return label;
        }

        private static Sticker FindLabel(GameObject target)
        {
            return target != null && target.TryGetComponent<Collider>(out var collider)
                ? Sticker.FindAt(collider, PointerRaycast.GetRay())
                : null;
        }

        private static void Write(IHasName label)
        {
            var panel = UIManager.Instance.Utility.NamingPanelController;
            panel.SetupPanel(label);
            panel.OpenPanel();
        }

        /// <summary> It is stuck on when its text is known </summary>
        private class NewLabel : IHasName
        {
            private readonly Action<string> _stick;

            public NewLabel(Action<string> stick)
            {
                _stick = stick;
            }

            public string GetName() => "";
            public void SetName(string newName) => _stick(newName);
        }
    }
}
