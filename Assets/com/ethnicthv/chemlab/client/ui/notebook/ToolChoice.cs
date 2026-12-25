using System;

namespace com.ethnicthv.chemlab.client.ui.notebook
{
    /// <summary>
    /// A kind of tool that the player can get.
    /// </summary>
    public class ToolChoice
    {
        public string Name { get; }

        /// <summary> In liters, null if nothing can be in it </summary>
        public float? Volume { get; }

        public bool HasLabel { get; }

        /// <summary> Puts a new one with this label into the laboratory. Tells where it is, null if there is no room </summary>
        public Func<string, string> Create { get; }

        public ToolChoice(string name, float? volume, bool hasLabel, Func<string, string> create)
        {
            Name = name;
            Volume = volume;
            HasLabel = hasLabel;
            Create = create;
        }
    }
}
