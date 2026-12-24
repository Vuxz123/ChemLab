using com.ethnicthv.chemlab.client.api.core.game;

namespace com.ethnicthv.chemlab.client.ui.notebook
{
    /// <summary>
    /// A container that a compound can be put in, for either liquids or solids.
    /// </summary>
    public class BottleChoice
    {
        public string Name { get; }
        public IMixtureContainer Liquid { get; }
        public ISolidContainer Solid { get; }

        public BottleChoice(string name, IMixtureContainer liquid, ISolidContainer solid)
        {
            Name = name;
            Liquid = liquid;
            Solid = solid;
        }
    }
}
