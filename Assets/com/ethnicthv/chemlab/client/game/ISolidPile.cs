using com.ethnicthv.chemlab.client.game.room;
using com.ethnicthv.chemlab.engine.molecule;

namespace com.ethnicthv.chemlab.client.game
{
    /// <summary>
    /// Some solid that can be moved little by little.
    /// </summary>
    public interface ISolidPile
    {
        /// <summary> What would be taken, null if there is nothing </summary>
        Molecule Solid { get; }

        /// <summary> What in it the player still has to find out </summary>
        SecretContents Secrets { get; }

        SolidPortion Take(float grams);
    }
}
