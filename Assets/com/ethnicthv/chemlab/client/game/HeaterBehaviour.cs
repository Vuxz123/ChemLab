using _VuTH.Common.Log;
using System;
using System.Collections.Generic;
using com.ethnicthv.chemlab.client.api.core.game;
using com.ethnicthv.chemlab.client.core.game;
using com.ethnicthv.chemlab.client.core.game.hand;
using com.ethnicthv.chemlab.client.game.device;
using com.ethnicthv.chemlab.client.game.util;
using TMPro;
using UnityEngine;

namespace com.ethnicthv.chemlab.client.game
{
    public class HeaterBehaviour : MonoBehaviour, IInstrument, IHeater, IInteractable, IPluggable, IControlPanel,
        IHasMass, IGauge
    {
        [SerializeField] private TextMeshPro heatModeText;
        [SerializeField] private Renderer onOffIndicator;
        [Tooltip("Which material of the renderer is the light")]
        [SerializeField] private int onOffMaterial;
        [SerializeField] private ToolSlot plate;
        [Tooltip("They turn with the temperature")]
        [SerializeField] private Transform[] knobs;
        [SerializeField] private Transform lever;

        // The numbers of the controls
        private const int Switch = 0;
        private const int Warmer = 1;
        private const int Cooler = 2;

        // In Celsius degrees
        private static readonly int[] Temperatures = { 50, 100, 150, 200, 300, 500, 1200 };
        private const int StrongestHeat = 500;

        // In watts
        private const float Power = 15000;
        private const float HighPower = 50000;

        private const float KnobStep = 40;
        private const float LeverTurn = 25;

        // In grams
        private const float Mass = 2500;

        private bool _isOn;
        private int _level = 2;
        private IHeatable _heatable;

        public List<IInteractablePlugin> Plugins { get; } = new();

        private IPluggable _pluggable => this;

        private void Awake()
        {
            _pluggable.TryAddAllPlugins(gameObject);
        }

        private void Start()
        {
            SetLevel(_level);
            SetOnOff(false);
        }

        private void OnEnable()
        {
            InstrumentManager.AddInstrument(gameObject, this);
            plate.Changed += UpdatePlate;
        }

        private void OnDisable()
        {
            InstrumentManager.RemoveInstrument(gameObject);
            plate.Changed -= UpdatePlate;
        }

        public void SetHeatable(IHeatable heatable)
        {
            _heatable = heatable;
            UpdateHeatable();
        }

        private void UpdatePlate()
        {
            if (_heatable != null) HeatingUtil.DetachHeater(_heatable, this);
            var heatable = plate.IsFree ? null : plate.Tool.GetComponentInChildren<IHeatable>();
            if (heatable != null) HeatingUtil.AttachHeater(heatable, this);
        }

        public string GetReading()
        {
            var temperature = $"{Temperatures[_level]} °C";
            return _isOn ? $"on, {temperature}" : $"off, set to {temperature}";
        }

        public string GetOperation(int control)
        {
            return control switch
            {
                Warmer => _level < Temperatures.Length - 1 ? "Warmer" : null,
                Cooler => _level > 0 ? "Cooler" : null,
                _ => _isOn ? "Turn off" : "Turn on"
            };
        }

        public void Operate(int control)
        {
            if (control == Switch) SetOnOff(!_isOn);
            else SetLevel(Mathf.Clamp(_level + (control == Warmer ? 1 : -1), 0, Temperatures.Length - 1));
        }

        public float GetMass()
        {
            return Mass;
        }

        public bool IsAttachedToHeatable(out IHeatable heatable)
        {
            heatable = _heatable;
            return heatable != null;
        }

        public void OnInteract()
        {
            _pluggable.Plugins.ForEach(plugin => plugin.OnInteract());
        }

        public List<(string name, Action onClick)> GetOptions()
        {
            var options = new List<(string name, Action onClick)>();

            _pluggable.Plugins.ForEach(plugin => plugin.OnGetOptions(ref options));

            return options;
        }

        public void OnHover()
        {
            _pluggable.Plugins.ForEach(plugin => plugin.OnHover());
        }

        public (GameObject panelObject, Action<GameObject> setupFunction) GetHoverPanel()
        {
            return (null, null);
        }

        public Transform GetMainTransform()
        {
            return transform.parent;
        }

        public void OnDrop(GameObject other)
        {
            if (other == null) return;
            this.Log("Dropped on " + other.name);

            _pluggable.Plugins.ForEach(plugin => plugin.OnDrop(other));
        }

        public List<(string name, Action onClick)> GetDropOptions(GameObject other)
        {
            if (other == null) return null;

            var options = new List<(string name, Action onClick)>();
            _pluggable.Plugins.ForEach(plugin => plugin.OnGetDropOptions(other, ref options));

            return options;
        }

        private void UpdateHeatable()
        {
            var temperature = Temperatures[_level];
            var power = temperature > StrongestHeat ? HighPower : Power;
            _heatable?.SetHeatPower(_isOn ? power : 0, temperature + 273.15f);
        }

        private void SetLevel(int level)
        {
            _level = level;
            heatModeText.text = $"{Temperatures[level]} °C";
            foreach (var knob in knobs) knob.localRotation = Quaternion.Euler(0, 0, -KnobStep * level);
            UpdateHeatable();
        }

        private void SetOnOff(bool isOn)
        {
            _isOn = isOn;
            lever.localRotation = Quaternion.Euler(isOn ? LeverTurn : -LeverTurn, 0, 0);
            onOffIndicator.materials[onOffMaterial].color = _isOn ? Color.green : Color.red;
            UpdateHeatable();
        }
    }
}
