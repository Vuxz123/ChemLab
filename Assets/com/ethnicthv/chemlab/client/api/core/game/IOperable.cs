namespace com.ethnicthv.chemlab.client.api.core.game
{
    /// <summary>
    /// A part of the room that does something when it is touched, as a switch, a tap or a door.
    /// </summary>
    public interface IOperable
    {
        /// <returns> What happens now when it is touched, null if nothing </returns>
        string GetOperation();

        void Operate();
    }
}
