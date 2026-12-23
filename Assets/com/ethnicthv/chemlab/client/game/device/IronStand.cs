using com.ethnicthv.chemlab.client.api.core.game;
using com.ethnicthv.chemlab.client.core.game.hand;
using UnityEngine;

namespace com.ethnicthv.chemlab.client.game.device
{
    /// <summary>
    /// Holds a flask on its ring over a burner. The flask is heated while the burner is lit.
    /// </summary>
    public class IronStand : MonoBehaviour
    {
        // In watts and kelvins
        private const float Power = 1500;
        private const float HighestTemperature = 1300;

        [SerializeField] private ToolSlot ring;
        [SerializeField] private ToolSlot plate;

        private IHeatable _heated;

        private void Update()
        {
            var isLit = !plate.IsFree && plate.Tool.GetComponentInChildren<IFlame>() is { IsLit: true };
            var heated = isLit && !ring.IsFree ? ring.Tool.GetComponentInChildren<IHeatable>() : null;
            if (heated == _heated) return;

            //Note: it may have been deleted
            if (_heated as Object != null) _heated.SetHeatPower(0);
            _heated = heated;
            _heated?.SetHeatPower(Power, HighestTemperature);
        }
    }
}
