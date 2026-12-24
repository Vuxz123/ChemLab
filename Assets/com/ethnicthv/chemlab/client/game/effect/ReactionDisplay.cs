using UnityEngine;

namespace com.ethnicthv.chemlab.client.game.effect
{
    /// <summary>
    /// Shows what happens in a vessel: bubbles, colored gas above the liquid, steam, falling flakes, and their sounds.
    /// Everything follows from the numbers of the simulation, so new reactions need nothing here.
    /// </summary>
    public class ReactionDisplay
    {
        private const int LiquidOrder = 2;
        private const int CloudOrder = 4;

        // In liters of gas per second for each liter of the vessel
        private const float StrongFlow = 2;
        private const float SmallestFlow = 0.002f;

        private const float MostBubbles = 140;
        private const float BubbleSpeed = 1.6f;

        // In Celsius degrees
        private const float WarmTemperature = 50;
        private const float BoilingTemperature = 100;

        private const float MostSteam = 26;
        private const float MostFumes = 30;
        private const float AirMass = 29;

        private const float MostFlakes = 70;
        private const float FlakeSpeed = 0.18f;

        private readonly Vessel _vessel;
        private readonly ParticleCloud _bubbles;
        private readonly ParticleCloud _flakes;
        private readonly ParticleCloud _steam;
        private readonly ParticleCloud _fumes;
        private LoopSound _fizz;
        private LoopSound _boil;

        public ReactionDisplay(Vessel vessel)
        {
            _vessel = vessel;
            var assets = EffectAssets.Instance;
            _bubbles = new ParticleCloud(vessel.transform, "Bubbles", assets.bubble, LiquidOrder, false, 1, 0.04f);
            _flakes = new ParticleCloud(vessel.transform, "Flakes", assets.cloud, LiquidOrder, false);
            _steam = new ParticleCloud(vessel.transform, "Steam", assets.cloud, CloudOrder, true, 3);
            _fumes = new ParticleCloud(vessel.transform, "Fumes", assets.cloud, CloudOrder, true, 2.5f);
        }

        /// <returns> How strong the bubbles are, from 0 to 1 </returns>
        public static float GetStrength(float flow, float vesselVolume)
        {
            var part = flow / vesselVolume;
            //Note: the eye sees a few bubbles well, and hardly more of them when there are many
            return part < SmallestFlow ? 0 : Mathf.Clamp01(Mathf.Pow(part / StrongFlow, 0.4f));
        }

        /// <returns> How much a hot liquid steams, from 0 to 1 </returns>
        public static float GetSteam(float celsius)
        {
            var part = Mathf.InverseLerp(WarmTemperature, BoilingTemperature, celsius);
            return 0.5f * part * part;
        }

        /// <param name="gas"> What leaves the liquid </param>
        /// <param name="fill"> How full the vessel is </param>
        /// <param name="volume"> The size of the vessel </param>
        /// <param name="celsius"> The temperature of the liquid </param>
        /// <param name="isClosed"> Whether a tube leads the gas away </param>
        public void ShowGas(GasFlow gas, float fill, float volume, float celsius, bool isClosed)
        {
            var strength = GetStrength(gas.LitersPerSecond, volume);
            var room = _vessel.GetBubbleRoom(fill);
            var steamPart = gas.LitersPerSecond > 0 ? gas.SteamPerSecond / gas.LitersPerSecond : 0;
            ShowBubbles(room, strength, steamPart, gas);

            var haze = gas.Haze;
            _vessel.ShowGas(fill, gas.Color, 0.55f * haze);
            var mouth = _vessel.MouthRadius;
            var opening = new Bounds(Vector3.up * _vessel.Shape.Top, new Vector3(mouth, 0, mouth));
            var size = Mathf.Clamp(2.2f * mouth, 0.4f, 1.8f);
            var steam = isClosed ? 0 : Mathf.Max(GetSteam(celsius), GetStrength(gas.SteamPerSecond, volume));
            _steam.Show(opening, new Vector3(0, 1.8f, 0), 0.25f, 1.8f, size, MostSteam * steam,
                new Color(1, 1, 1, 0.06f + 0.07f * steam));

            //Note: a heavy gas creeps over the rim and sinks, a light one rises
            var rise = Mathf.Clamp(0.5f * (AirMass - gas.MolarMass) / AirMass, -0.5f, 0.5f);
            var fumes = isClosed || haze < 0.05f ? 0 : haze * strength;
            var color = gas.Color;
            color.a = 0.13f * haze;
            _fumes.Show(opening, new Vector3(0, rise, 0), rise < 0 ? 0.6f : 0.3f, 2.2f, size, MostFumes * fumes, color);

            SetVolume(ref _fizz, EffectAssets.Instance.fizz, 0.55f * strength * (1 - steamPart));
            SetVolume(ref _boil, EffectAssets.Instance.boil, 0.8f * strength * steamPart);
        }

        private void ShowBubbles(Bounds room, float strength, float steamPart, GasFlow gas)
        {
            if (strength <= 0 || room.size.y <= 0.02f)
            {
                _bubbles.Hide();
                return;
            }

            //Note: they start close to the bottom and burst at the surface
            var low = new Bounds(room.min + new Vector3(room.extents.x, 0.05f * room.size.y, room.extents.z),
                new Vector3(room.size.x, 0.1f * room.size.y, room.size.z));
            var speed = BubbleSpeed * (0.6f + 0.6f * strength);
            var size = Mathf.Min(0.35f * room.size.x, Mathf.Lerp(0.07f, 0.15f, strength) * (1 + 1.2f * steamPart));
            var color = Color.Lerp(Color.white, gas.Color, 0.5f * (1 - steamPart));
            color.a = 0.85f;
            _bubbles.Show(low, Vector3.up * speed, 0.04f, 0.95f * room.size.y / speed, size,
                Mathf.Max(3, MostBubbles * strength * strength), color);
        }

        /// <param name="fill"> How full the vessel is </param>
        /// <param name="amount"> How many solids are falling, from 0 to 1 </param>
        /// <param name="color"> The color of the solid </param>
        public void ShowFlakes(float fill, float amount, Color color)
        {
            var room = _vessel.GetBubbleRoom(fill);
            if (amount <= 0.01f || room.size.y <= 0.05f)
            {
                _flakes.Hide();
                return;
            }

            var fall = 0.3f * room.size.y;
            room.SetMinMax(room.min + Vector3.up * fall, room.max);
            color.a = 0.9f;
            _flakes.Show(room, Vector3.down * FlakeSpeed, 0.03f, fall / FlakeSpeed,
                Mathf.Min(0.1f, 0.15f * room.size.x), MostFlakes * Mathf.Sqrt(Mathf.Clamp01(amount)), color);
        }

        public void Hide()
        {
            _bubbles.Hide();
            _flakes.Hide();
            _steam.Hide();
            _fumes.Hide();
            _vessel.HideGas();
            if (_fizz != null) _fizz.Volume = 0;
            if (_boil != null) _boil.Volume = 0;
        }

        private void SetVolume(ref LoopSound sound, AudioClip clip, float volume)
        {
            if (sound == null)
            {
                if (volume <= 0) return;
                sound = LoopSound.Create(_vessel.transform, clip);
            }

            sound.Volume = volume;
        }
    }
}
