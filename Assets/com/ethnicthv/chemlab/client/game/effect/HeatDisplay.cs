using System;
using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.chemlab.engine.molecule;
using com.ethnicthv.chemlab.engine.solid;
using UnityEngine;
using UnityEngine.VFX;
using Object = UnityEngine.Object;

namespace com.ethnicthv.chemlab.client.game.effect
{
    /// <summary>
    /// Shows a hot solid: it glows, burns with the color of its metal, smokes, throws sparks and gives colored gas.
    /// Everything follows from the numbers of the simulation, so new solids need nothing here.
    /// </summary>
    public class HeatDisplay
    {
        private const int CloudOrder = 4;

        // In kelvins
        private const float DarkRed = 750;
        private const float BrightRed = 1300;
        private const float MostGlow = 0.8f;

        // In liters of gas for each mole, and in liters per second
        private const float MolarVolume = 24.5f;
        private const float StrongFlow = 0.3f;
        private const float SmallestFlow = 0.002f;

        // How much the flow follows the last step
        private const float FlowChange = 0.15f;

        private const float MostSmoke = 30;
        private const float MostSparks = 90;

        private static readonly Color GlowColor = new(1, 0.32f, 0.06f);

        private readonly Transform _owner;
        private readonly VisualEffect _flame;
        private readonly (Material Material, Color Color)[] _glowing;
        private readonly FlameDisplay _light;
        private readonly ParticleCloud _smoke;
        private readonly ParticleCloud _sparks;
        private readonly ParticleCloud _glare;
        private readonly Vector3 _place;
        private readonly float _flameSize;

        private float _steam;
        private float _fumes;
        private Color _fumeColor;
        private Combustion _shown;
        private float _burning;

        /// <param name="owner"> What the solid lies in </param>
        /// <param name="flame"> The flame, at its place </param>
        /// <param name="glowing"> What glows with the solid </param>
        public HeatDisplay(Transform owner, VisualEffect flame, IEnumerable<Renderer> glowing)
        {
            _owner = owner;
            _flame = flame;
            _flameSize = flame.transform.localScale.x;
            _place = owner.InverseTransformPoint(flame.transform.position);
            _glowing = glowing.SelectMany(renderer => renderer.materials).Select(material => (material, material.color)).ToArray();
            _light = new FlameDisplay(owner, flame.transform);
            var cloud = EffectAssets.Instance.cloud;
            _smoke = new ParticleCloud(owner, "Smoke", cloud, CloudOrder, true, 3);
            _sparks = new ParticleCloud(owner, "Sparks", cloud, CloudOrder + 1, true);
            _glare = new ParticleCloud(owner, "Glare", cloud, CloudOrder + 1, false);
            flame.gameObject.SetActive(false);
        }

        /// <returns> How much something glows at this temperature, from 0 to 1 </returns>
        public static float GetGlow(float kelvins)
        {
            return Mathf.InverseLerp(DarkRed, BrightRed, kelvins);
        }

        /// <summary> Call it after each step of the sample </summary>
        public void Follow(SolidSample sample, float seconds)
        {
            float steam = 0, fumes = 0;
            foreach (var (gas, moles) in sample.Released)
            {
                var flow = moles * MolarVolume / seconds;
                if (gas == Molecules.Water) steam += flow;
                var color = gas.GetGasColor();
                if (color == Color.white) continue;
                fumes += flow;
                _fumeColor = color;
            }

            _steam = Mathf.Lerp(_steam, steam, FlowChange);
            _fumes = Mathf.Lerp(_fumes, fumes, FlowChange);
            if (sample.Flame != null)
            {
                if (_burning <= 0) LabSound.Play(EffectAssets.Instance.ignite, _owner.position);
                _shown = sample.Flame;
                _burning = 1;
            }
            else _burning = 0;
        }

        /// <summary> Call it every frame </summary>
        /// <param name="kelvins"> The temperature of the solid </param>
        /// <param name="size"> The width of the solid </param>
        public void Update(float kelvins, float size)
        {
            var glow = MostGlow * GetGlow(kelvins);
            foreach (var (material, color) in _glowing) material.color = Color.Lerp(color, GlowColor, glow);

            var room = new Bounds(_place, new Vector3(size, 0, size));
            ShowFlame(room, size);
            ShowGas(room, size);
        }

        /// <summary> What the solid looks like when it is cold </summary>
        public void SetColor(Renderer heap, Color color)
        {
            var material = heap.material;
            var index = Array.FindIndex(_glowing, entry => entry.Material == material);
            if (index >= 0) _glowing[index].Color = color;
        }

        private void ShowFlame(Bounds room, float size)
        {
            var isBurning = _burning > 0;
            if (_flame.gameObject.activeSelf != isBurning)
            {
                _flame.gameObject.SetActive(isBurning);
                if (isBurning) _flame.Play();
            }

            if (!isBurning)
            {
                _light.Hide();
                _sparks.Hide();
                _glare.Hide();
                return;
            }

            //Note: the tool can be tilted, but a flame goes up
            _flame.transform.rotation = Quaternion.identity;
            _flame.transform.localScale = Vector3.one * (_flameSize * Mathf.Clamp(0.6f + 0.2f * _shown.Brightness, 0.6f, 1.4f));
            FlameDisplay.SetColor(_flame, _shown.Color);
            _light.Show(_shown.Color, _shown.Brightness);

            var glare = Color.Lerp(_shown.Color, Color.white, 0.5f);
            glare.a = Mathf.Clamp01(0.18f * _shown.Brightness);
            _glare.Show(room, Vector3.zero, 0.1f, 0.3f, 0.5f + 0.5f * _shown.Brightness, 24, glare);

            if (_shown.HasSparks) _sparks.Show(room, new Vector3(0, 1.2f, 0), 2.2f, 0.5f, 0.09f, MostSparks, new Color(1, 0.75f, 0.3f, 1));
            else _sparks.Hide();
        }

        private void ShowGas(Bounds room, float size)
        {
            var width = Mathf.Clamp(1.4f * size, 0.4f, 1.6f);
            var up = new Vector3(0, 1.6f, 0);
            //Note: the smoke of a burning metal is its white oxide
            if (_burning > 0 && !_shown.HasSparks) _smoke.Show(room, up, 0.35f, 2.2f, width, MostSmoke * 0.6f, new Color(1, 1, 1, 0.12f));
            else if (_fumes > SmallestFlow)
            {
                var color = _fumeColor;
                color.a = 0.28f;
                _smoke.Show(room, 0.5f * up, 0.3f, 2.4f, width, MostSmoke * GetStrength(_fumes), color);
            }
            else if (_steam > SmallestFlow) _smoke.Show(room, up, 0.25f, 1.8f, width, MostSmoke * GetStrength(_steam), new Color(1, 1, 1, 0.1f));
            else _smoke.Hide();
        }

        private static float GetStrength(float flow) => Mathf.Clamp01(Mathf.Sqrt(flow / StrongFlow));

        public void Dispose()
        {
            foreach (var (material, _) in _glowing) Object.Destroy(material);
        }
    }
}
