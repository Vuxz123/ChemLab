using UnityEngine;

namespace com.ethnicthv.chemlab.client.game.find
{
    /// <summary>
    /// Something that stays at its place and that the player can search for, as a machine.
    /// </summary>
    public class Landmark : MonoBehaviour
    {
        [SerializeField] private string title;

        public string Title => title;
    }
}
