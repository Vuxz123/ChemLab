using _VuTH.Common.Log;
using System;
using System.Collections.Generic;
using com.ethnicthv.chemlab.client.api.core.game;
using com.ethnicthv.chemlab.client.core.game;
using com.ethnicthv.chemlab.client.game.effect;
using com.ethnicthv.chemlab.client.game.reaction;
using com.ethnicthv.chemlab.client.ui;
using com.ethnicthv.chemlab.engine;
using com.ethnicthv.chemlab.engine.api;
using com.ethnicthv.chemlab.engine.mixture;
using com.ethnicthv.chemlab.engine.molecule;
using UnityEngine;
using Environment = com.ethnicthv.chemlab.client.core.game.Environment;

namespace com.ethnicthv.chemlab.client.game
{
    public class BottleBehaviour : MonoBehaviour, IInstrument, IInteractable, IMixtureContainer, IParallelTicker,
        IHeatable, ISolidContainer, IGasContainer, IPluggable, IHasMass, ILiquidSource, ISolidSource, ISolidReceiver, IGasReceiver,
        IReactionSource
    {
        // The thermal conductance (in watts per kelvin) of the area of this Vat.
        [SerializeField] private float heatConductivity = 1000f;
        [SerializeField] private float maxVolume = 1f;
        [Tooltip("In grams")]
        [SerializeField] private float emptyMass = 100f;
        [SerializeField] private Vessel vessel;
        [Tooltip("A tap lets out the lower layer first, and no solid is left behind in the vessel")]
        [SerializeField] private bool emptiesFromBelow;

        // Of the size, this stays with the solids on the bottom when the liquid is poured out
        private const float Residue = 0.005f;

        // In grams of water for each gram of solid
        private const float Wetness = 0.3f;

        private const float SedimentGramsPerLiter = 1500;
        private const float ThinnestSediment = 0.012f;
        private const float VisibleGrams = 0.02f;

        // In grams per liter
        private const float ManyFlakes = 20;

        // Bubbles as strong as this keep the solids floating
        private const float StirringBubbles = 0.4f;

        // In liters. More of it at once stirs up what is in the vessel
        private const float GentlePour = 0.001f;

        private const float SecondsPerTick = TickClock.SecondsPerTick;
        private const float ColorChange = 0.2f;

        private float _heatPower;
        private float _maxHeatTemperature = float.PositiveInfinity;
        private IHeater _heater;

        // Without what lies under it
        private Mixture _contents;
        private float _volume;

        // A heavy liquid that is not mixed with the contents, null if there is none
        private Underlayer _underlayer;
        private Mixture _everything;
        private Underlayer.Simulation _simulateLayer;
        private float _stepSeconds;
        private float _litersInStep;
        private bool _hasReacted;

        private float _environmentTemperature;
        private float _liquidFill;
        private float _sedimentFill;
        private Color _sedimentColor;
        private Color _liquidColor;
        private Color _shownColor;
        private Color _clearColor;
        private float _cloudyFill;
        private Color _boundaryColor;
        private Color _lowerColor;
        private float _boundaryFill;
        private float _lowerFill;
        private float _flakes;
        private Color _flakeColor;
        private float _celsius;

        private readonly BottleGas _gas = new();
        private GasFlow _flow;
        private GasFlow _ledFlow;
        private readonly Sedimentation _sediment = new();
        private readonly LayerSeparation _layers = new();
        private ReactionDisplay _display;
        private Mixture _ledGas;
        private float _ledVolume;
        private GasTube _tube;
        private GasTubeDisplay _gasTubeDisplay;
        private IGasReceiver _gasReceiver;

        public List<IInteractablePlugin> Plugins { get; } = new();

        private IPluggable _pluggable => this;
        private GasTube _gasTube => _tube ??= new GasTube(ReceiveGas);

        public ReactionLog Reactions { get; } = new();

        public GasTube GasTube => _gasTube;

        /// <summary> Where its gas is led to, null if nowhere </summary>
        public IGasReceiver GasReceiver => _gasTube.IsConnected ? _gasReceiver : null;

        public Vector3 GasMouth => vessel.Mouth;
        public Vector3 GasEnd => vessel.Depth;

        /// <summary> The two liquids in it, null if there is only one or if they are still mixed </summary>
        public LiquidLayers Layers => _underlayer == null && !IsEmpty() && _layers.IsSeparated ? _layers.Find(_contents, _volume) : null;

        /// <summary> The heavy liquid that was poured in gently and lies under the rest, null if there is none </summary>
        public Underlayer Underlayer => _underlayer;

        private void Awake()
        {
            _flow = new GasFlow(maxVolume);
            _ledFlow = new GasFlow(maxVolume);
            _display = new ReactionDisplay(vessel);
            _gasTubeDisplay = new GasTubeDisplay(transform);

            ((IPluggable) this).TryAddAllPlugins(gameObject);
        }

        private void OnEnable()
        {
            InstrumentManager.AddInstrument(gameObject, this);
            ChemicalTickerHandler.AddTicker(this);
            _gasTube.Open();
        }

        private void OnDisable()
        {
            InstrumentManager.RemoveInstrument(gameObject);
            ChemicalTickerHandler.RemoveTicker(this);
            _gasTube.Close();
            _gasTubeDisplay.Hide();
        }

        private void Start()
        {
            UpdateGas();
        }

        private void UpdateGas()
        {
            _gasTube.Deliver();
            //Note: also from an empty bottle, or it would burn forever
            if (_gas.HasGas) _gas.Escape();
            if (IsEmpty())
            {
                _display.Hide();
                return;
            }

            var flow = _ledFlow.LitersPerSecond > _flow.LitersPerSecond ? _ledFlow : _flow;
            _display.ShowGas(flow, _liquidFill, maxVolume, _celsius, _gasTube.IsConnected);
            _display.ShowFlakes(_liquidFill, _flakes, _flakeColor);
        }

        //Note: the bottles can be dragged while they are connected
        private void LateUpdate()
        {
            if (_gasTube.IsConnected) _gasTubeDisplay.Show(vessel.TubeMaterial, vessel.Mouth, _gasReceiver);
            else _gasTubeDisplay.Hide();
        }

        private void LeadGasTo(IGasReceiver other)
        {
            _gasReceiver = other;
            _gasTube.LeadTo(other.GasTube);
        }

        /// <summary>
        /// The gas bubbles through the liquid. What does not dissolve is released with the next tick.
        /// </summary>
        private void ReceiveGas(Mixture gas, float gasVolume)
        {
            //Note: steam becomes water, so there must be some room left
            if (IsEmpty() || GetVolume() >= maxVolume)
            {
                _gas.Add(gas, gasVolume);
                return;
            }

            (_ledGas, _ledVolume) = (gas, gasVolume);
            MixUnderlayer();
            _contents.AddGas(gas, gasVolume, _volume);
        }

        private void UpdateLiquid()
        {
            if (_underlayer == null) vessel.HideBoundary();
            if (_liquidFill <= 0)
            {
                vessel.HideLiquid();
                _shownColor = Color.clear;
            }
            else if (_underlayer != null)
            {
                vessel.ShowLiquids(_liquidFill, _clearColor, _boundaryFill, _boundaryColor, _lowerFill, _lowerColor);
                _shownColor = Color.clear;
            }
            else if (_layers.HasLayers)
            {
                vessel.ShowLiquid(_liquidFill, _layers.UpperColor, _liquidFill * _layers.LowerPart, _layers.LowerColor);
                _shownColor = Color.clear;
            }
            else
            {
                //Note: a new color spreads through the liquid
                _shownColor = _shownColor.a <= 0 ? _liquidColor : Color.Lerp(_shownColor, _liquidColor, ColorChange);
                vessel.ShowLiquid(_liquidFill, _clearColor, _cloudyFill, _shownColor);
            }

            if (_sedimentFill > 0) vessel.ShowSediment(_sedimentFill, _sedimentColor);
            else vessel.HideSediment();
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

            if (_sediment.LyingPart > 0 || Layers != null || _underlayer != null) options.Add(("Stir up", Stir));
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

            var options = new List<(string name, Action onClick)>();
            if (other.GetComponentInParent<IGasReceiver>() is { } receiver && _gasTube.CanLeadTo(receiver.GasTube))
                options.Add(("Lead gas into", () => LeadGasTo(receiver)));

            if (!InstrumentManager.TryGetInstrument(other, out var otherInstrument)) return options;

            if (otherInstrument is IMixtureContainer mixtureContainer)
            {
                options.Insert(0, ("Pour All", () => PourAll(this, mixtureContainer)));
                options.Insert(1, ("Pour", () => Pour(this, mixtureContainer)));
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
            return _underlayer == null ? _volume : _volume + _underlayer.Volume;
        }

        public void SetVolume(float volume)
        {
            _volume = volume;
        }

        /// <returns> With layers, what it would be if all of it was mixed. Changing that does not change the layers </returns>
        public Mixture GetMixture()
        {
            if (_underlayer == null) return _contents;
            return _everything ??= _underlayer.MixWith(_contents, _volume).Mixture;
        }

        /// <summary>
        /// Pour something in. A little of a much heavier or lighter liquid makes a layer, if the vessel is narrow.
        /// </summary>
        public void AddMixture(Mixture mixture, float volume)
        {
            if (IsEmpty())
            {
                SetMixtureAndVolume(mixture.Copy(), volume);
                return;
            }

            if (volume <= GentlePour && TryAddGently(mixture, volume)) return;
            MixUnderlayer();
            var (all, total) = Mixture.Mix(new Dictionary<Mixture, float> { { _contents, _volume }, { mixture, volume } });
            SetMixtureAndVolume(all, total);
        }

        private bool TryAddGently(Mixture mixture, float volume)
        {
            _everything = null;
            if (_underlayer != null) return _underlayer.TryAdd(ref _contents, ref _volume, mixture, volume);
            if (_layers.HasLayers) return false;
            var area = vessel.GetArea(Mathf.Min(volume, _volume) / maxVolume, maxVolume);
            _underlayer = Underlayer.Create(ref _contents, ref _volume, mixture, volume, area);
            return _underlayer != null;
        }

        private void MixUnderlayer()
        {
            if (_underlayer == null) return;
            (_contents, _volume) = _underlayer.MixWith(_contents, _volume);
            (_underlayer, _everything) = (null, null);
        }

        public void SetMixture(Mixture mixture)
        {
            (_contents, _underlayer, _everything) = (mixture, null, null);
            Stir();
        }

        private void Stir()
        {
            MixUnderlayer();
            _sediment.Stir();
            _layers.Stir();
        }

        /// <summary>
        /// The solids lie on the bottom now, until something is added.
        /// </summary>
        public void Settle()
        {
            _sediment.Settle(GetSolidGrams());
        }

        public Mixture GetPourableMixture()
        {
            if (_underlayer != null) return emptiesFromBelow ? _underlayer.Lower : _contents;
            if (Layers is { } layers) return emptiesFromBelow ? layers.Lower : layers.Upper;
            var part = _sediment.LyingPart;
            if (part <= 0 || emptiesFromBelow) return _contents;
            var liquid = part >= 1 ? _contents.CopyWithoutSolids() : _contents.Copy();
            if (part < 1) liquid.ScaleSolids(1 - part);
            return liquid;
        }

        public float GetPourableVolume()
        {
            if (_underlayer != null) return emptiesFromBelow ? _underlayer.LowerVolume : _volume;
            if (Layers is { } layers) return emptiesFromBelow ? layers.LowerVolume : layers.UpperVolume;
            if (emptiesFromBelow) return _volume;
            return Mathf.Max(0, _volume - _sediment.LyingPart * Residue * maxVolume);
        }

        public void TakeVolume(float amount)
        {
            if (_underlayer != null)
            {
                TakeFromLayers(amount);
                return;
            }

            var remaining = _volume - amount;
            if (remaining <= 0)
            {
                Clear();
                return;
            }

            if (Layers is { } layers)
            {
                TakeLayer(layers, amount);
                return;
            }

            //Note: there is as much solid on the bottom as before, but in less liquid
            var part = emptiesFromBelow ? 0 : _sediment.LyingPart;
            if (part > 0) _contents.ScaleSolids(1 - part + part * _volume / remaining);
            SetVolume(remaining);
        }

        //Note: when one of them is gone, the other one is mixed with the boundary
        private void TakeFromLayers(float amount)
        {
            _everything = null;
            if (emptiesFromBelow)
            {
                if (!_underlayer.TakeLower(amount)) MixUnderlayer();
                return;
            }

            _volume = Mathf.Max(0, _volume - amount);
            if (_volume <= 0) MixUnderlayer();
        }

        private void TakeLayer(LiquidLayers layers, float amount)
        {
            var (upper, lower) = emptiesFromBelow
                ? (layers.UpperVolume, layers.LowerVolume - amount)
                : (layers.UpperVolume - amount, layers.LowerVolume);
            //Note: what is left is at rest, so it stays separated
            var rest = upper <= 0 ? (layers.Lower, lower) : lower <= 0 ? (layers.Upper, upper) : Mixture.Mix(
                new Dictionary<Mixture, float> { { layers.Upper, upper }, { layers.Lower, lower } });
            (_contents, _volume) = rest;
        }

        public float GetMass()
        {
            return emptyMass + (IsEmpty() ? 0 : GetVolume() * GetMixture().GetMassPerLiter());
        }

        public IMixtureContainer GetLiquid()
        {
            return this;
        }

        public Molecule FindSolid()
        {
            return IsEmpty() ? null : GetMixture().FindMainSolid();
        }

        public float TakeSolid(float grams, out float water)
        {
            MixUnderlayer();
            var solid = FindSolid();
            var taken = solid == null
                ? 0
                : _contents.TakeSolid(solid, grams / solid.GetMass() / _volume) * _volume * solid.GetMass();
            water = Mathf.Min(Wetness * taken, 1000 * GetPourableVolume());
            if (water > 0) TakeVolume(water / 1000);
            return taken;
        }

        public bool CanReceive(Molecule solid, out string problem)
        {
            problem = IsEmpty() ? "There is no liquid in it" : null;
            return problem == null;
        }

        public void Receive(Molecule solid, float moles, float water)
        {
            AddSolidMolecule(solid, moles);
        }

        public void SetMixtureAndVolume(Mixture mixture, float volume)
        {
            SetVolume(volume);
            SetMixture(mixture);
        }

        public (Mixture mixture, float volume) GetMixtureAndVolume()
        {
            return (GetMixture(), GetVolume());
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
            UpdateGas();
            Reactions.Update(SecondsPerTick, IsEmpty() ? null : GetMixture());
        }

        public void SimulateTick()
        {
            var steps = TickClock.GetSteps(out var seconds);
            for (var i = 0; i < steps; i++) SimulateStep(seconds, SecondsPerTick / steps);

            if (_underlayer != null && IsStirred()) MixUnderlayer();
            _liquidFill = IsEmpty() ? 0 : GetVolume() / maxVolume;
            _ledFlow.Add(_ledGas, _ledVolume, SecondsPerTick);
            _ledGas = null;
            FindSediment();
            _layers.Update(_contents, _volume, TickClock.LabSecondsPerTick, IsStirred());
            if (_liquidFill <= 0) return;
            _liquidColor = _contents.GetLiquidColor();
            _clearColor = _contents.GetLiquidColor(0);
            _cloudyFill = _liquidFill * (_contents.GetSolidMass(true, out _) > 0 ? 1 - _sediment.Part : 1);
            _celsius = _contents.GetTemperature() - 273.15f;
            if (_underlayer != null) FindLayerColors();
        }

        private void FindLayerColors()
        {
            _lowerColor = _underlayer.Lower.GetLiquidColor();
            _boundaryColor = _underlayer.Boundary?.GetLiquidColor() ?? _lowerColor;
            _lowerFill = _underlayer.LowerVolume / maxVolume;
            _boundaryFill = _underlayer.Volume / maxVolume;
        }

        /// <param name="seconds"> Of the laboratory </param>
        /// <param name="shownSeconds"> Of the player, for the bubbles that are shown </param>
        private void SimulateStep(float seconds, float shownSeconds)
        {
            Mixture released = null;
            var releasedVolume = 0f;
            _everything = null;
            (_stepSeconds, _litersInStep) = (seconds, GetVolume());
            if (_contents != null && _underlayer != null)
            {
                var risen = _underlayer.Simulate(_simulateLayer ??= SimulateLiquid, out var risenVolume);
                if (risen != null) _contents.AddGas(risen, risenVolume, _volume);
            }

            if (_contents != null)
            {
                //Note: with a tube, the bottle is closed
                if (!_gasTube.IsConnected) _contents.LoseGas(seconds);
                var gas = SimulateLiquid(_contents, ref _volume, out var gasVolume, _underlayer == null);
                if (_hasReacted)
                {
                    if (_gasTube.IsConnected) _gasTube.Put(gas, gasVolume);
                    else _gas.Collect(gas, gasVolume);
                    (released, releasedVolume) = (gas, gasVolume);
                }
            }

            if (_underlayer != null)
            {
                var area = vessel.GetArea(_underlayer.LowerVolume / maxVolume, maxVolume);
                if (!_underlayer.Exchange(_contents, ref _volume, area, seconds)) MixUnderlayer();
            }

            _flow.Add(released, releasedVolume, shownSeconds);
        }

        /// <summary>
        /// One of the layers, or all of the liquid if there are none.
        /// </summary>
        /// <param name="isLowest"> The flame only heats this one </param>
        /// <returns> The gas that bubbles out of it, null if there is none </returns>
        private Mixture SimulateLiquid(Mixture liquid, ref float volume, out float gasVolume, bool isLowest)
        {
            gasVolume = 0;
            // Note: Calculate the heat that is transferred to the mixture
            //Note: never further than the temperature of the room
            var capacity = volume * liquid.GetVolumetricHeatCapacity();
            var conductivity = _litersInStep <= 0 ? heatConductivity : heatConductivity * volume / _litersInStep;
            var heat = capacity <= 0 ? 0 : (_environmentTemperature - liquid.GetTemperature()) * capacity *
                                           (1 - Mathf.Exp(-conductivity * _stepSeconds / capacity));
            if (isLowest) heat += liquid.LimitHeating(_heatPower * _stepSeconds, volume, _maxHeatTemperature);

            if (Mathf.Abs(heat / (volume * liquid.GetVolumetricHeatCapacity())) > 0.0000001f && volume != 0d)
            {
                // Only bother heating if the temperature change will be somewhat significant
                liquid.Heat(heat / volume);
                liquid.DisturbEquilibrium();
            }

            liquid.Journal = Reactions.Journal;
            liquid.Tick(out _hasReacted, _stepSeconds);
            // Note: remove Gas from the mixture
            return _hasReacted ? liquid.ReleaseGas(ref volume, out gasVolume) : null;
        }

        private float GetSolidGrams()
        {
            if (IsEmpty()) return 0;
            var mixture = GetMixture();
            return GetVolume() * (mixture.GetSolidMass(true, out _) + mixture.GetSolidMass(false, out _));
        }

        private bool IsStirred()
        {
            var strongest = Mathf.Max(_flow.LitersPerSecond, _ledFlow.LitersPerSecond);
            return ReactionDisplay.GetStrength(strongest, maxVolume) > StirringBubbles;
        }

        private void FindSediment()
        {
            _sediment.Update(GetSolidGrams(), TickClock.LabSecondsPerTick, IsStirred());
            _sedimentFill = 0;
            _flakes = 0;
            if (IsEmpty()) return;

            var (mixture, volume) = GetMixtureAndVolume();
            var saltGrams = volume * mixture.GetSolidMass(true, out var salt);
            //Note: pieces of metal are always on the bottom
            var metalGrams = volume * mixture.GetSolidMass(false, out var metal);
            var lyingGrams = saltGrams * _sediment.Part;
            if (salt != null)
            {
                _flakes = (saltGrams - lyingGrams) / volume / ManyFlakes;
                _flakeColor = SolidDisplayManager.Instance.GetSolidColor(salt);
            }

            if (lyingGrams + metalGrams < VisibleGrams) return;
            var layer = (lyingGrams + metalGrams) / SedimentGramsPerLiter / maxVolume;
            _sedimentFill = Mathf.Clamp(ThinnestSediment + layer, 0, 0.9f);
            _sedimentColor = SolidDisplayManager.Instance.GetSolidColor(metalGrams > lyingGrams ? metal : salt);
        }

        private void ViewContent()
        {
            UIManager.Instance.ContentPanelController.SetupMixtureToDisplay(this);
            UIManager.Instance.ContentPanelController.OpenPanel();
        }

        private static void PourAll(IMixtureContainer original, IMixtureContainer target)
        {
            if (!original.TryPourInto(target, original.GetPourableVolume()))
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
            AddSolidMolecule(solidMolecule, moles, SolidForm.Powder);
        }

        public void AddSolidMolecule(Molecule solidMolecule, float moles, SolidForm form)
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

            MixUnderlayer();
            _contents.AddSolid(solidMolecule, moles / _volume, form);
            _sediment.Stir();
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
            return GetMixture().ContainMolecule(solidMolecule);
        }

        public float GetSolidMoleculeAmount(Molecule solidMolecule)
        {
            return GetMixture().GetMoles(solidMolecule);
        }

        public bool TryGetSolidMoleculeAmount(Molecule solidMolecule, out float amount)
        {
            if (!ContainsSolidMolecule(solidMolecule))
            {
                amount = 0;
                return false;
            }

            amount = GetMixture().GetMoles(solidMolecule);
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