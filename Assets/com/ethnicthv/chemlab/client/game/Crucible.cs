using System;
using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.chemlab.client.api.core.game;
using com.ethnicthv.chemlab.client.core.game;
using com.ethnicthv.chemlab.client.game.effect;
using com.ethnicthv.chemlab.client.game.reaction;
using com.ethnicthv.chemlab.client.game.room;
using com.ethnicthv.chemlab.client.game.tool;
using com.ethnicthv.chemlab.engine;
using com.ethnicthv.chemlab.engine.api;
using com.ethnicthv.chemlab.engine.mixture;
using com.ethnicthv.chemlab.engine.molecule;
using UnityEngine;
using UnityEngine.VFX;
using Environment = com.ethnicthv.chemlab.client.core.game.Environment;

namespace com.ethnicthv.chemlab.client.game
{
    /// <summary>
    /// Heats solids over a flame until they break up or burn.
    /// </summary>
    public class Crucible : MonoBehaviour, IInteractable, IHandTool, IHeatable, IHasMass, IGauge, ISolidSource,
        ISolidReceiver, IChemicalTicker, IReactionSource, IGasReceiver
    {
        // In J/K and W/K
        private const float HeatCapacity = 25;
        private const float Conductance = 0.9f;

        // In watts and kelvins
        private const float FlamePower = 1500;
        private const float FlameTemperature = 1300;

        // In seconds, as they get hot very fast
        private const float LongestStep = 1;

        // Of a tube, above the solids
        private const float GasMouthHeight = 0.6f;
        private const float GasEndHeight = 0.12f;

        [Tooltip("In grams")]
        [SerializeField] private float capacity = 30;
        [Tooltip("In grams")]
        [SerializeField] private float emptyMass = 40;
        [SerializeField] private Renderer body;
        [SerializeField] private Renderer heap;
        [SerializeField] private VisualEffect flame;

        private HeatDisplay _display;
        private Vector3 _heapSize;
        private Molecule _shownSolid;
        private float _power;
        private float _hottest;
        private IHeater _heater;
        private bool _isInFlame;
        private readonly LedGas _gas = new();
        private GasTube _tube;

        public HeatedSolids Content { get; } = new();
        public ReactionLog Reactions => Content.Reactions;
        public SecretContents Secrets => Content.IsEmpty ? null : Content.Secrets;

        public GasTube GasTube => _tube ??= new GasTube(_gas.Add);
        public Vector3 GasMouth => heap.transform.position + GasMouthHeight * Vector3.up;
        public Vector3 GasEnd => heap.transform.position + GasEndHeight * Vector3.up;

        private void Awake()
        {
            _heapSize = heap.transform.localScale;
            _display = new HeatDisplay(transform, flame, new[] { body, heap });
        }

        private void OnEnable()
        {
            ChemicalTickerHandler.AddTicker(this);
            GasTube.Open();
        }

        private void OnDisable()
        {
            ChemicalTickerHandler.RemoveTicker(this);
            GasTube.Close();
        }

        private void OnDestroy() => _display?.Dispose();

        public void Tick()
        {
            var (gas, flow) = _gas.Next(TickClock.SecondsPerTick, TickClock.LabSecondsPerTick);
            Content.Sample.LeadGas(gas, flow);
            var steps = TickClock.GetSteps(out var seconds, LongestStep);
            for (var i = 0; i < steps; i++)
                Content.Sample.Step(seconds, _power, _hottest, Environment.Instance.Temperature, HeatCapacity, Conductance);
            _display.Follow(Content.Sample, TickClock.SecondsPerTick);
            Reactions.UpdateDry(TickClock.SecondsPerTick, Content.Sample.Temperature);
        }

        private void Update()
        {
            heap.enabled = !Content.IsEmpty;
            var solid = Content.Solid;
            if (solid != null)
            {
                heap.transform.localScale = _heapSize * Mathf.Pow(Mathf.Clamp01(Content.Sample.Grams / capacity), 1 / 3f);
                _display.SetColor(heap, MixColors());
            }

            _display.Update((float)Content.Sample.Temperature, 2 * heap.transform.localScale.x);
        }

        //Note: so the change of a solid can be seen while it happens
        private Color MixColors()
        {
            var color = Color.clear;
            foreach (var (solid, moles) in Content.Sample.Solids)
                color += SolidDisplayManager.Instance.GetSolidColor(solid) * (moles * solid.GetMass());
            color /= Content.Sample.Grams;
            color.a = 1;
            return color;
        }

        public string GetReading() => Content.Describe();

        public string GetUse(GameObject target, out HandPose pose)
        {
            pose = HandPose.Tilt;
            if (target.GetComponentInParent<IFlame>() is not { IsLit: true }) return SolidTransfer.GetUse(Content, target);
            pose = HandPose.Over;
            return Content.IsEmpty ? null : "Heat over the flame";
        }

        public string Use(GameObject target, float seconds, float usedSeconds)
        {
            if (target.GetComponentInParent<IFlame>() is not { IsLit: true })
                return SolidTransfer.Put(Content, target, seconds, usedSeconds);

            _isInFlame = true;
            SetHeatPower(FlamePower, FlameTemperature);
            return Content.Describe();
        }

        public void EndUse()
        {
            if (_isInFlame) SetHeatPower(0);
            _isInFlame = false;
        }

        public Molecule FindSolid() => Content.Solid;

        public float TakeSolid(float grams, out float water)
        {
            var part = Content.Take(grams);
            water = part.Water;
            return part.Grams;
        }

        public bool CanReceive(Molecule solid, out string problem)
        {
            problem = Content.Sample.Grams >= capacity ? "It is full" : null;
            return problem == null;
        }

        public SolidForm GetForm() => Content.Forms.Get(Content.Solid);
        public void Receive(Molecule solid, float moles, float water, SolidForm form) => Content.Add(solid, moles, water, form);

        public void SetHeatPower(float heatPower, float maxTemperature = float.PositiveInfinity)
        {
            _power = heatPower;
            _hottest = heatPower > 0 ? maxTemperature : 0;
        }

        public bool IsHeating() => _power > 0;
        public void SetHeater(IHeater heater) => _heater = heater;

        public bool IsAttachedToHeater(out IHeater heater)
        {
            heater = _heater;
            return heater != null;
        }

        public float GetMass() => emptyMass + Content.Mass;
        public Transform GetMainTransform() => transform.parent;

        public List<(string name, Action onClick)> GetOptions()
        {
            var options = new List<(string name, Action onClick)>();
            if (!Content.IsEmpty) options.Add(("Empty it", Content.Clear));
            return options;
        }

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
