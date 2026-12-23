using com.ethnicthv.chemlab.engine.molecule;

namespace com.ethnicthv.chemlab.client.api.core.game
{
    /// <summary>
    /// Something that a solid can be put into by hand.
    /// </summary>
    public interface ISolidReceiver
    {
        /// <param name="problem"> Why not </param>
        bool CanReceive(Molecule solid, out string problem);

        /// <param name="water"> In grams, the water that comes with it </param>
        void Receive(Molecule solid, float moles, float water);
    }
}
