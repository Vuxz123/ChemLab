namespace com.ethnicthv.chemlab.client.api.core.game
{
    public interface ILiquidSource
    {
        /// <returns> What can be poured out, null if there is no liquid in it </returns>
        IMixtureContainer GetLiquid();
    }
}
