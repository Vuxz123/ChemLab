using com.ethnicthv.chemlab.client.api.core.game;
using com.ethnicthv.chemlab.client.core.game;
using com.ethnicthv.chemlab.client.game.effect;
using com.ethnicthv.chemlab.client.game.reaction;
using com.ethnicthv.chemlab.client.game.room;
using com.ethnicthv.chemlab.engine;
using com.ethnicthv.chemlab.engine.api;
using com.ethnicthv.chemlab.engine.mixture;
using UnityEngine;
using UnityEngine.VFX;

namespace com.ethnicthv.chemlab.client.game.tool
{
    /// <summary>
    /// Holds a piece of a metal in a flame. A burning piece goes on by itself.
    /// </summary>
    public class Tongs : HandheldTool, IGauge, IChemicalTicker, IReactionSource
    {
        // In J/K and W/K, of the tips
        private const float HeatCapacity = 2;
        private const float Conductance = 0.08f;

        // In watts and kelvins
        private const float FlamePower = 350;
        private const float FlameTemperature = 1300;

        // In seconds, as they get hot very fast
        private const float LongestStep = 1;

        [Tooltip("In grams")]
        [SerializeField] private float pieceMass = 1;
        [SerializeField] private Renderer piece;
        [SerializeField] private VisualEffect flame;

        private HeatDisplay _display;
        private Vector3 _pieceSize;
        private bool _isInFlame;

        public HeatedSolids Content { get; } = new();
        public ReactionLog Reactions => Content.Reactions;

        private void Awake()
        {
            _pieceSize = piece.transform.localScale;
            _display = new HeatDisplay(transform, flame, new[] { piece });
        }

        private void OnEnable() => ChemicalTickerHandler.AddTicker(this);
        private void OnDisable() => ChemicalTickerHandler.RemoveTicker(this);
        private void OnDestroy() => _display?.Dispose();

        public void Tick()
        {
            var steps = TickClock.GetSteps(out var seconds, LongestStep);
            for (var i = 0; i < steps; i++)
                Content.Sample.Step(seconds, _isInFlame ? FlamePower : 0, _isInFlame ? FlameTemperature : 0,
                    Environment.Instance.Temperature, HeatCapacity, Conductance);
            _display.Follow(Content.Sample, TickClock.SecondsPerTick);
            Reactions.UpdateDry(TickClock.SecondsPerTick, Content.Sample.Temperature);
        }

        private void Update()
        {
            piece.enabled = !Content.IsEmpty;
            if (Content.Solid is { } solid)
            {
                piece.transform.localScale = _pieceSize * Mathf.Pow(Mathf.Clamp(Content.Sample.Grams / pieceMass, 0.1f, 1.5f), 1 / 3f);
                _display.SetColor(piece, SolidDisplayManager.Instance.GetSolidColor(solid));
            }

            _display.Update((float)Content.Sample.Temperature, _pieceSize.x);
        }

        public string GetReading() => Content.Describe();

        public override string GetUse(GameObject target, out HandPose pose)
        {
            pose = HandPose.Dip;
            if (Content.IsEmpty) return CanTake(target) ? "Take a piece" : null;
            return target.GetComponentInParent<IFlame>() is { IsLit: true }
                ? "Hold in the flame"
                : SolidTransfer.GetUse(Content, target);
        }

        public override string Use(GameObject target, float seconds, float usedSeconds)
        {
            if (usedSeconds <= 0 && Content.IsEmpty)
            {
                TakePiece(target.GetComponentInParent<ISolidSource>());
                return Content.Describe();
            }

            _isInFlame = target.GetComponentInParent<IFlame>() is { IsLit: true };
            if (_isInFlame) return Content.Describe();
            //Note: the button is still down after a piece was taken
            return target.GetComponentInParent<ISolidReceiver>() == null && target.GetComponentInParent<Sink>() == null
                ? null
                : SolidTransfer.Put(Content, target, seconds, usedSeconds);
        }

        public override void EndUse() => _isInFlame = false;

        //Note: a powder would fall through
        private static bool CanTake(GameObject target)
        {
            return target.GetComponentInParent<ISolidSource>()?.FindSolid() is { IsMetal: true };
        }

        private void TakePiece(ISolidSource source)
        {
            var solid = source?.FindSolid();
            if (solid is not { IsMetal: true }) return;
            //Note: the tips are cold again until the next piece, or it would burn in the jar
            Content.Sample.Cool();
            //Note: what stays between the tips is not a powder
            var form = source.GetForm() == SolidForm.Powder ? SolidForm.Ribbon : source.GetForm();
            //Note: before it is taken, as a vessel that gets empty forgets it
            var secrets = new SecretContents();
            secrets.Add(source.Secrets);
            Content.Add(solid, source.TakeSolid(pieceMass, out var water) / solid.GetMass(), water, form);
            Content.Secrets.Add(secrets);
            LabSound.Play(EffectAssets.Instance.click, transform.position, 0.4f);
        }

        public override float GetMass() => base.GetMass() + Content.Mass;
    }
}
