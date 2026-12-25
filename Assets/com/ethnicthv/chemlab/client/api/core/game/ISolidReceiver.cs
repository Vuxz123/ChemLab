using com.ethnicthv.chemlab.client.game.room;
using com.ethnicthv.chemlab.engine.mixture;
using com.ethnicthv.chemlab.engine.molecule;

namespace com.ethnicthv.chemlab.client.api.core.game
{
    /// <summary>
    /// Something that a solid can be put into by hand.
    /// </summary>
    public interface ISolidReceiver
    {
        /// <summary> What in it the player still has to find out. Null if it does not remember it </summary>
        SecretContents Secrets => null;

        /// <param name="problem"> Why not </param>
        bool CanReceive(Molecule solid, out string problem);

        /// <param name="water"> In grams, the water that comes with it </param>
        /// <param name="form"> Of its pieces </param>
        void Receive(Molecule solid, float moles, float water, SolidForm form);
    }
}
