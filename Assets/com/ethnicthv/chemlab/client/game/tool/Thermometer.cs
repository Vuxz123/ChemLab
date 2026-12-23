using System;
using System.Collections.Generic;
using com.ethnicthv.chemlab.client.api.core.game;
using TMPro;
using UnityEngine;
using Environment = com.ethnicthv.chemlab.client.core.game.Environment;

namespace com.ethnicthv.chemlab.client.game.tool
{
    /// <summary>
    /// Hold its tip into a liquid to read the temperature.
    /// </summary>
    public class Thermometer : MonoBehaviour, IInteractable, IHandTool, IHasMass
    {
        private const float Zero = 273.15f;

        [SerializeField] private TextMeshPro display;
        [Tooltip("How fast it follows, per second")]
        [SerializeField] private float speed = 3;
        [Tooltip("In grams")]
        [SerializeField] private float mass = 45;

        private float _temperature;
        private float _target;

        private void Start()
        {
            _temperature = _target = Environment.Instance.Temperature;
        }

        private void Update()
        {
            _temperature = Mathf.Lerp(_target, _temperature, Mathf.Exp(-speed * Time.deltaTime));
            display.text = Read();
        }

        public string GetUse(GameObject target, out HandPose pose)
        {
            pose = HandPose.Dip;
            return target.GetComponentInParent<IMixtureContainer>() is { } liquid && !liquid.IsEmpty() ? "Measure" : null;
        }

        public string Use(GameObject target, float seconds, float usedSeconds)
        {
            var liquid = target.GetComponentInParent<IMixtureContainer>();
            _target = liquid.IsEmpty() ? Environment.Instance.Temperature : liquid.GetMixture().GetTemperature();
            return Read();
        }

        public void EndUse()
        {
            _target = Environment.Instance.Temperature;
        }

        private string Read() => $"{_temperature - Zero:0.0} °C";

        public float GetMass() => mass;
        public Transform GetMainTransform() => transform.parent;
        public List<(string name, Action onClick)> GetOptions() => new();
        public List<(string name, Action onClick)> GetDropOptions(GameObject other) => null;
        public (GameObject panelObject, Action<GameObject> setupFunction) GetHoverPanel() => (null, null);

        public void OnInteract()
        {
        }

        public void OnHover()
        {
        }

        public void OnDrop(GameObject other)
        {
        }
    }
}
