using _VuTH.Common;
using UnityEngine;
using UnityEngine.Serialization;

namespace com.ethnicthv.chemlab.client.core.game
{
    public class Environment : VSingleton<Environment, Environment>
    {
        [SerializeField] private float temperature = 298f;
        
        public float Temperature
        {
            get => temperature;
            set => temperature = value;
        }
    }
}