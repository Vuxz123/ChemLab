using com.ethnicthv.chemlab.engine.mixture;
using com.ethnicthv.chemlab.engine.molecule;

namespace com.ethnicthv.chemlab.client.api.core.game
{
    /// <summary>
    /// Something that a spoon can take a solid out of.
    /// </summary>
    public interface ISolidSource
    {
        /// <returns> What the spoon would get, null if there is no solid </returns>
        Molecule FindSolid();

        /// <summary> The form of the pieces of that solid </summary>
        SolidForm GetForm() => SolidForm.Powder;

        /// <param name="grams"> How much to take </param>
        /// <param name="water"> In grams, the water that comes with it </param>
        /// <returns> How many grams were there to take </returns>
        float TakeSolid(float grams, out float water);
    }
}
