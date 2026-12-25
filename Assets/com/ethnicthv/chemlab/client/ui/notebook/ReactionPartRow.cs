using System;
using System.Collections.Generic;
using UnityEngine.UIElements;

namespace com.ethnicthv.chemlab.client.ui.notebook
{
    /// <summary>
    /// A line of the new reaction form: a compound, how many there are of it, and how strongly it changes the speed.
    /// </summary>
    public class ReactionPartRow : VisualElement
    {
        private readonly LabField _compound = new() { name = "compound", Label = "Compound", Placeholder = "Name, formula or id" };
        private readonly LabField _ratio = new() { name = "ratio", Label = "Count", Value = "1" };
        private readonly LabField _order = new() { name = "order", Label = "Order", Value = "1" };

        /// <summary> Something else was written </summary>
        public event Action Changed;

        public event Action Removed;

        public ReactionPartRow(bool hasRatio, bool hasOrder)
        {
            AddToClassList("part");
            _compound.AddToClassList("part__compound");
            Add(_compound);
            foreach (var (field, isUsed) in new[] { (_ratio, hasRatio), (_order, hasOrder) })
            {
                field.AddToClassList("part__number");
                if (isUsed) Add(field);
            }

            foreach (var field in new[] { _compound, _ratio, _order }) field.Changed += _ => Changed?.Invoke();
            var remove = new Button(() => Removed?.Invoke()) { name = "remove-button", text = "Remove" };
            remove.AddToClassList("lab-button");
            remove.AddToClassList("part__remove");
            Add(remove);
        }

        public ReactionForm.Part Read() => new() { Compound = _compound.Value, Ratio = _ratio.Value, Order = _order.Value };

        /// <summary> By their names in the form </summary>
        public IEnumerable<(string Name, LabField Field)> GetFields()
        {
            yield return (nameof(ReactionForm.Part.Compound), _compound);
            yield return (nameof(ReactionForm.Part.Ratio), _ratio);
            yield return (nameof(ReactionForm.Part.Order), _order);
        }
    }
}
