using UnityEngine;

namespace com.ethnicthv.chemlab.client.api.core.game
{
    public interface IHeatable
    {
        public void SetHeater(IHeater heater);
        public void SetHeatPower(float heatPower, float maxTemperature = float.PositiveInfinity);
        public bool IsHeating();
        public bool IsAttachedToHeater(out IHeater heater);
    }
}