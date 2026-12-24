using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.chemlab.client.api.core.game;
using com.ethnicthv.chemlab.client.core.game;
using com.ethnicthv.chemlab.engine.solid;
using com.ethnicthv.chemlab.engine.molecule;
using UnityEngine;

namespace com.ethnicthv.chemlab.client.game.tool
{
    /// <summary>
    /// A wire that brings a little of a salt or a solution into a flame, to see the color of its metal.
    /// </summary>
    public class FlameWire : HandheldTool, IGauge
    {
        // Then the flame has burnt it clean, in seconds
        private const float Duration = 8;

        [SerializeField] private Renderer tip;

        private Dictionary<Molecule, float> _content = new();
        private string _name;
        private float _rest;
        private Color _tipColor = Color.clear;

        public bool IsClean => _rest <= 0;

        /// <summary> The color that it would give to a flame, null for none </summary>
        public Color? FlameColor => IsClean ? null : FlameColors.Find(_content);

        private void Update()
        {
            tip.enabled = !IsClean;
            if (!IsClean) tip.material.color = _tipColor;
        }

        public string GetReading() => IsClean ? "clean" : $"with {_name}";

        public override string GetUse(GameObject target, out HandPose pose)
        {
            pose = HandPose.Dip;
            if (target.GetComponentInParent<IFlame>() is { IsLit: true }) return "Hold in the flame";
            if (target.GetComponentInParent<Sink>() != null) return IsClean ? null : "Clean it";
            return FindSalt(target) != null || FindLiquid(target) != null ? "Dip" : null;
        }

        public override string Use(GameObject target, float seconds, float usedSeconds)
        {
            if (target.GetComponentInParent<IFlame>() is { IsLit: true } flame) return Burn(flame, seconds);
            if (usedSeconds > 0) return null;
            if (target.GetComponentInParent<Sink>() != null)
            {
                _rest = 0;
                return "It is clean";
            }

            Dip(target);
            return IsClean ? null : $"Some {_name} is on it";
        }

        private string Burn(IFlame flame, float seconds)
        {
            var color = FlameColor;
            if (color != null) flame.Tint(color.Value, Mathf.Clamp01(2 * _rest));
            if (IsClean) return "It is clean, the flame keeps its color";
            _rest -= seconds / Duration;
            return color == null ? $"{_name} does not color the flame" : null;
        }

        private void Dip(GameObject target)
        {
            var name = target.GetComponentInParent<IInteractable>().GetMainTransform().name;
            if (FindSalt(target) is { } salt)
            {
                _content = new Dictionary<Molecule, float> { { salt, 1 } };
                _name = MoleculeNames.Get(Translator.Instance, salt);
                _tipColor = SolidDisplayManager.Instance.GetSolidColor(salt);
            }
            else if (FindLiquid(target) is { } liquid)
            {
                var mixture = liquid.GetMixture();
                _content = mixture.GetMolecules().ToDictionary(molecule => molecule, molecule => mixture.GetMoles(molecule));
                _name = $"the liquid of the {name}";
                _tipColor = mixture.GetLiquidColor();
            }

            _tipColor.a = 1;
            _rest = 1;
        }

        //Note: a piece of a metal does not stick to it
        private static Molecule FindSalt(GameObject target)
        {
            return target.GetComponentInParent<ISolidSource>()?.FindSolid() is { IsSalt: true } salt &&
                   FindLiquid(target) == null ? salt : null;
        }

        private static IMixtureContainer FindLiquid(GameObject target)
        {
            return target.GetComponentInParent<ILiquidSource>()?.GetLiquid() is { } liquid && !liquid.IsEmpty() ? liquid : null;
        }
    }
}
