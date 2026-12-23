using _VuTH.Common.Log;
using System;
using System.Collections.Generic;
using com.ethnicthv.chemlab.client.api.core.game;
using com.ethnicthv.chemlab.client.core.game;
using com.ethnicthv.chemlab.client.game.util;
using com.ethnicthv.chemlab.client.ui;
using com.ethnicthv.chemlab.engine;
using com.ethnicthv.chemlab.engine.api;
using com.ethnicthv.chemlab.engine.mixture;
using com.ethnicthv.chemlab.engine.molecule;
using UnityEngine;
using UnityEngine.VFX;
using Environment = com.ethnicthv.chemlab.client.core.game.Environment;

namespace com.ethnicthv.chemlab.client.game
{
    public class BottleBehaviour : MonoBehaviour, IInstrument, IInteractable, IMixtureContainer, IParallelTicker,
        IHeatable, ISolidContainer, IGasContainer, IPluggable
    {
        // The thermal conductance (in watts per kelvin) of the area of this Vat.
        [SerializeField] private float heatConductivity = 1000f;
        [SerializeField] private float maxVolume = 1f;
        [SerializeField] private GameObject fillerPrefab;
        [SerializeField] private Transform fillersParent;
        [SerializeField] private VisualEffect bubbles;

        private float _heatPower;
        private float _maxHeatTemperature = float.PositiveInfinity;
        private IHeater _heater;

        private Mixture _contents;
        private float _volume;

        private float _environmentTemperature;
        private float _liquidFill;
        private Color _liquidColor;

        private readonly BottleGas _gas = new();
        private LiquidDisplay _liquidDisplay;
        private BubbleDisplay _bubbleDisplay;
        private GasTube _tube;
        private GasTubeDisplay _gasTubeDisplay;
        private BottleBehaviour _gasReceiver;

        public List<IInteractablePlugin> Plugins { get; } = new();

        private IPluggable _pluggable => this;
        private GasTube _gasTube => _tube ??= new GasTube(ReceiveGas);

        private void Awake()
        {
            _liquidDisplay = new LiquidDisplay(fillerPrefab, fillersParent);
            _bubbleDisplay = new BubbleDisplay(bubbles);
            _gasTubeDisplay = new GasTubeDisplay(transform);

            ((IPluggable) this).TryAddAllPlugins(gameObject);
        }

        private void OnEnable()
        {
            InstrumentManager.AddInstrument(gameObject, this);
            InteractableManager.RegisterInteractable(gameObject, this);
            ChemicalTickerHandler.AddTicker(this);
            _gasTube.Open();
        }

        private void OnDisable()
        {
            InstrumentManager.RemoveInstrument(gameObject);
            InteractableManager.UnregisterInteractable(gameObject);
            ChemicalTickerHandler.RemoveTicker(this);
            _gasTube.Close();
            _gasTubeDisplay.Hide();
        }

        private void Start()
        {
            UpdateBubble();
        }

        private void UpdateBubble()
        {
            var ledGas = _gasTube.Deliver();
            if (ledGas != null && !IsEmpty())
            {
                ledGas.UpdateColor();
                _bubbleDisplay.Show(ledGas.GetColor());
                return;
            }

            if (!_gas.HasGas || IsEmpty())
            {
                _bubbleDisplay.Hide();
                return;
            }

            _bubbleDisplay.Show(_gas.Mixture.GetColor());
            _gas.Escape();
        }

        //Note: the bottles can be dragged while they are connected
        private void LateUpdate()
        {
            if (_gasTube.IsConnected) _gasTubeDisplay.Show(FindPicture(this), FindPicture(_gasReceiver));
            else _gasTubeDisplay.Hide();
        }

        private static SpriteRenderer FindPicture(BottleBehaviour bottle)
        {
            return bottle.GetMainTransform().GetComponentInChildren<SpriteRenderer>();
        }

        private void LeadGasTo(BottleBehaviour other)
        {
            _gasReceiver = other;
            _gasTube.LeadTo(other._gasTube);
        }

        /// <summary>
        /// The gas bubbles through the liquid. What does not dissolve is released with the next tick.
        /// </summary>
        private void ReceiveGas(Mixture gas, float gasVolume)
        {
            //Note: steam becomes water, so there must be some room left
            if (IsEmpty() || _volume >= maxVolume)
            {
                _gas.Add(gas, gasVolume);
                return;
            }

            _contents.AddGas(gas, gasVolume, _volume);
        }

        private void UpdateLiquid()
        {
            if (_liquidFill <= 0) _liquidDisplay.Hide();
            else _liquidDisplay.Show(_liquidFill, _liquidColor);
        }

        public void SetHeatPower(float heatPower, float maxTemperature = float.PositiveInfinity)
        {
            _heatPower = heatPower;
            _maxHeatTemperature = maxTemperature;
        }

        public bool IsHeating()
        {
            return _heatPower > 0;
        }

        public bool IsAttachedToHeater(out IHeater heater)
        {
            heater = _heater;
            return heater != null;
        }

        public void SetHeater(IHeater heater)
        {
            _heater = heater;
        }

        public void OnInteract()
        {
            this.Log("Interacted with bottle");
        }

        public List<(string name, Action onClick)> GetOptions()
        {
            var options = new List<(string name, Action onClick)>
            {
                ("View content", ViewContent),
            };

            if (IsAttachedToHeater(out var heater))
            {
                options.Add(("Detach from heater", () => HeatingUtil.DetachHeater(this, heater)));
            }
            
            if (_gasTube.IsConnected) options.Add(("Remove gas tube", _gasTube.Detach));

            _pluggable.ForEachPlugin(plugin =>
            {
                plugin.OnGetOptions(ref options);
            });

            return options;
        }

        public void OnHover()
        {
            _pluggable.ForEachPlugin(plugin =>
            {
                plugin.OnHover();
            });
        }

        public (GameObject panelObject, Action<GameObject> setupFunction) GetHoverPanel()
        {
            (GameObject panelObject, Action<GameObject> setupFunction) result = (null, null);
            _pluggable.ForEachPlugin(plugin =>
            {
                plugin.OnGetHoverPanel(ref result);
            });
            return result;
        }

        public Transform GetMainTransform()
        {
            return transform.parent;
        }

        public void OnDrop(GameObject other)
        {
            if (other == null) return;
            this.Log("Dropped on " + other.name);
            
            _pluggable.ForEachPlugin(plugin =>
            {
                plugin.OnDrop(other);
            });
        }

        public List<(string name, Action onClick)> GetDropOptions(GameObject other)
        {
            if (other == null) return null;

            if (!InstrumentManager.TryGetInstrument(other, out var otherInstrument)) return null;

            var options = new List<(string name, Action onClick)>();

            switch (otherInstrument)
            {
                case IHeater heater:
                    this.Log("Dropped on heater");
                    options.Add(("Attach to heater", () => HeatingUtil.AttachHeater(this, heater)));
                    break;
                case IMixtureContainer mixtureContainer:
                    options.Add(("Pour All", () => PourAll(this, mixtureContainer)));
                    options.Add(("Pour", () => Pour(this, mixtureContainer)));
                    if (mixtureContainer is BottleBehaviour bottle && _gasTube.CanLeadTo(bottle._gasTube))
                        options.Add(("Lead gas into", () => LeadGasTo(bottle)));
                    break;
            }
            
            _pluggable.ForEachPlugin(plugin =>
            {
                plugin.OnGetDropOptions(other, ref options);
            });
            
            return options;
        }

        public float GetMaxVolume()
        {
            return maxVolume;
        }

        public float GetVolume()
        {
            return _volume;
        }

        public void SetVolume(float volume)
        {
            _volume = volume;
        }

        public Mixture GetMixture()
        {
            return _contents;
        }

        public void SetMixture(Mixture mixture)
        {
            _contents = mixture;
        }

        public void SetMixtureAndVolume(Mixture mixture, float volume)
        {
            SetVolume(volume);
            SetMixture(mixture);
        }

        public (Mixture mixture, float volume) GetMixtureAndVolume()
        {
            return (_contents, _volume);
        }

        public bool IsEmpty()
        {
            return _contents == null || _volume <= 0;
        }

        public void Clear()
        {
            SetMixtureAndVolume(null, 0);
        }

        public void Tick()
        {
            PrepareTick();
            SimulateTick();
            PresentTick();
        }

        public void PrepareTick()
        {
            _environmentTemperature = Environment.Instance.Temperature;
        }

        public void PresentTick()
        {
            UpdateLiquid();
            UpdateBubble();
        }

        public void SimulateTick()
        {
            if (_contents != null)
            {
                // Note: Calculate the heat that is transferred to the mixture
                var heat = (_environmentTemperature - _contents.GetTemperature()) *
                        heatConductivity; // Fourier's Law (sort of), the divide by 20 is for 20 ticks per second
                heat /= 20; // divide by 20 is for 20 ticks per second
                heat += _contents.LimitHeating(_heatPower / 20, _volume, _maxHeatTemperature);

                if (Mathf.Abs(heat / (_volume * _contents.GetVolumetricHeatCapacity())) > 0.0000001f && _volume != 0d)
                {
                    // Only bother heating if the temperature change will be somewhat significant
                    _contents.Heat(heat / _volume);
                    _contents.DisturbEquilibrium();
                }

                _contents.Tick(out var shouldUpdateFluidMixture);

                if (shouldUpdateFluidMixture)
                {
                    // Note: remove Gas from the mixture
                    var gas = _contents.ReleaseGas(ref _volume, out var gasVolume);
                    if (_gasTube.IsConnected) _gasTube.Put(gas, gasVolume);
                    else _gas.Collect(gas, gasVolume);
                }
            }

            _liquidFill = IsEmpty() ? 0 : _volume / maxVolume;
            if (_liquidFill > 0) _liquidColor = _contents.GetLiquidColor();
        }

        private void ViewContent()
        {
            UIManager.Instance.ContentPanelController.SetupMixtureToDisplay(this);
            UIManager.Instance.ContentPanelController.OpenPanel();
        }

        private static void PourAll(IMixtureContainer original, IMixtureContainer target)
        {
            if (!original.TryPourInto(target, original.GetVolume()))
            {
                LogUtils.LogWarning("Cannot pour all: the original is empty or the target has not enough room");
            }
        }

        private static void Pour(IMixtureContainer original, IMixtureContainer target)
        {
            UIManager.Instance.Utility.PouringPanelController.SetupPanel(original, target);
            UIManager.Instance.Utility.PouringPanelController.OpenPanel();
        }

        public void AddSolidMolecule(Molecule solidMolecule, float moles)
        {
            if (!solidMolecule.IsSolid())
            {
                this.LogError("Trying to add non-solid molecule to solid container");
                return;
            }

            if (moles <= 0)
            {
                this.LogError("This is mixture, cannot take out solid molecules");
                return;
            }

            if (IsEmpty())
            {
                this.LogWarning("Cannot add solid to an empty bottle");
                return;
            }

            this.Log("Adding solid molecule");
            _contents.AddMoles(solidMolecule, moles / _volume, out _);
        }

        public void RemoveSolidMolecule(Molecule solidMolecule)
        {
            this.LogError("This is mixture, cannot take out solid molecules");
        }

        public bool IsSolidEmpty()
        {
            return false;
        }

        public void ClearSolid()
        {
            this.LogError("This is mixture, cannot take out solid molecules");
        }

        public bool ContainsSolidMolecule(Molecule solidMolecule)
        {
            return _contents.ContainMolecule(solidMolecule);
        }

        public float GetSolidMoleculeAmount(Molecule solidMolecule)
        {
            return _contents.GetMoles(solidMolecule);
        }

        public bool TryGetSolidMoleculeAmount(Molecule solidMolecule, out float amount)
        {
            if (!ContainsSolidMolecule(solidMolecule))
            {
                amount = 0;
                return false;
            }

            amount = _contents.GetMoles(solidMolecule);
            return true;
        }

        public Mixture GetGasMixture()
        {
            return _gas.Mixture;
        }

        public void SetGasMixture(Mixture mixture)
        {
            _gas.Mixture = mixture;
        }

        public void AddGasMixture(Mixture mixture, float volume)
        {
            _gas.Add(mixture, volume);
        }

        public bool TryGetGasMixture(out Mixture mixture)
        {
            mixture = _gas.HasGas ? _gas.Mixture : null;
            return mixture != null;
        }

        public bool HasGasMixture()
        {
            return _gas.HasGas;
        }

        public float GetGasVolume()
        {
            return _gas.Volume;
        }
    }
}