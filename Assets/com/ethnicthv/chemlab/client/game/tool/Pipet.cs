using System;
using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.chemlab.client.api.core.game;
using com.ethnicthv.chemlab.client.core.game.hand;
using com.ethnicthv.chemlab.client.game.effect;
using UnityEngine;

namespace com.ethnicthv.chemlab.client.game.tool
{
    /// <summary>
    /// Draws up an exact volume of a liquid and lets it out somewhere else, all at once or drop by drop.
    /// </summary>
    public class Pipet : HandheldTool, IGauge
    {
        public const float Drop = 0.00005f;

        // Mixing is slow, so it is not done every frame. In seconds.
        private const float Step = 0.05f;
        private const float FillSeconds = 1.2f;
        private const float DropInterval = 0.3f;

        [Tooltip("In liters")]
        [SerializeField] private float capacity = 0.01f;
        [SerializeField] private bool isDropwise;
        [Tooltip("The volumes that it can be set to, in milliliters")]
        [SerializeField] private float[] volumes = Array.Empty<float>();
        [SerializeField] private Vessel vessel;

        private LiquidPortion _content;
        private DropDisplay _drop;
        private bool _isDrawing;
        private float _wait;
        private float _shownVolume = -1;

        public LiquidPortion Content => _content ??= new LiquidPortion(capacity);

        /// <summary> What it is set to is written on it, but not how much is left in it </summary>
        public string GetReading()
        {
            var state = Content.IsEmpty() ? "empty" : "filled";
            return volumes.Length == 0 ? state : FormattableString.Invariant($"{state}, set to {1000 * Content.GetMaxVolume():0.#} mL");
        }

        public override string GetUse(GameObject target, out HandPose pose)
        {
            pose = HandPose.Dip;
            if (target.GetComponentInParent<Sink>() != null) return Content.IsEmpty() ? null : "Empty it";
            if (CanDraw(target)) return "Draw up";
            if (Content.IsEmpty() || FindReceiver(target) == null) return null;
            return isDropwise ? "Add drops" : "Let it out";
        }

        public override string Use(GameObject target, float seconds, float usedSeconds)
        {
            if (usedSeconds <= 0)
            {
                _isDrawing = CanDraw(target);
                _wait = Step;
                //Note: a click is one drop
                if (isDropwise) _wait = DropInterval;
            }

            if (target.GetComponentInParent<Sink>() != null)
            {
                Content.Clear();
                return "It is empty";
            }

            _wait += seconds;
            if (_isDrawing) Draw(target);
            else return LetOut(FindReceiver(target), target);
            return Pouring.IsFull(Content) ? "It is full" : null;
        }

        private void Draw(GameObject target)
        {
            if (_wait < Step) return;
            var source = target.GetComponentInParent<ILiquidSource>()?.GetLiquid();
            if (source != null) Pouring.Pour(source, Content, Content.GetMaxVolume() * Step / FillSeconds);
            _wait = 0;
        }

        private string LetOut(IMixtureContainer receiver, GameObject target)
        {
            if (Content.IsEmpty()) return "It is empty";
            if (receiver == null) return null;
            if (Pouring.IsFull(receiver)) return "There is no room";
            if (_wait < (isDropwise ? DropInterval : Step)) return null;

            var color = Content.GetMixture().GetLiquidColor();
            Pouring.Pour(Content, receiver, isDropwise ? Drop : capacity * Step / FillSeconds);
            _wait = 0;
            if (isDropwise) ShowDrop(target, color);
            return null;
        }

        private void ShowDrop(GameObject target, Color color)
        {
            _drop ??= new DropDisplay(transform, vessel.TubeMaterial);
            var other = target.GetComponentInParent<Vessel>();
            var end = other == null ? ToolPlace.GetTop(target) : other.Depth;
            var start = vessel.transform.TransformPoint(Vector3.up * vessel.Shape.Bottom);
            _drop.Fall(start, new Vector3(start.x, end.y, start.z), color);
        }

        private void Update()
        {
            _drop?.Update();
            if (Mathf.Approximately(_shownVolume, Content.GetVolume())) return;
            _shownVolume = Content.GetVolume();
            if (Content.IsEmpty()) vessel.HideLiquid();
            else vessel.ShowLiquid(_shownVolume / capacity, Content.GetMixture().GetLiquidColor());
        }

        //Note: a jar can only give, but from a container only an empty pipet draws, the others let it out there
        private bool CanDraw(GameObject target)
        {
            var source = target.GetComponentInParent<ILiquidSource>()?.GetLiquid();
            if (source == null || source.IsEmpty() || Pouring.IsFull(Content)) return false;
            return Content.IsEmpty() || FindReceiver(target) == null;
        }

        private static IMixtureContainer FindReceiver(GameObject target)
        {
            return target.GetComponentInParent<IMixtureContainer>();
        }

        public override List<(string name, Action onClick)> GetOptions()
        {
            //Note: what is in it already has to fit
            var options = volumes.Where(volume => volume / 1000 >= Content.GetVolume())
                .Select(volume => ($"Set to {volume:0.#} mL", (Action)(() => Content.MaxVolume = volume / 1000))).ToList();
            return options;
        }

        public override float GetMass()
        {
            return base.GetMass() + (Content.IsEmpty() ? 0 : Content.GetVolume() * Content.GetMixture().GetMassPerLiter());
        }
    }
}
