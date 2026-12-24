using com.ethnicthv.chemlab.engine.mixture;
using com.ethnicthv.chemlab.engine.molecule;
using com.ethnicthv.chemlab.engine.util;
using UnityEngine;

namespace com.ethnicthv.chemlab.client.game.effect
{
    /// <summary>
    /// How much gas a liquid gives, and how it looks. Reactions work in steps, so this is smoothed.
    /// </summary>
    public class GasFlow
    {
        // At room temperature and one atmosphere
        public const float LitersPerMole = 24;

        // In seconds
        private const float Smoothing = 0.4f;
        private const float HazeDuration = 3;

        private const float SmallestSaturation = 0.1f;

        // In liters of colored gas for each liter of the vessel
        private const float DenseHaze = 0.15f;

        // There is no room for more, for each liter of the vessel
        private const float MostHaze = 0.5f;

        private readonly float _vesselVolume;
        private float _coloredLiters;

        public float LitersPerSecond { get; private set; }

        /// <summary> The part of the flow that is steam </summary>
        public float SteamPerSecond { get; private set; }

        /// <summary> In grams per mole, of all that is not steam </summary>
        public float MolarMass { get; private set; } = 29;

        /// <summary> The color of the colored gases </summary>
        public Color Color { get; private set; } = Color.white;

        /// <param name="vesselVolume"> In liters </param>
        public GasFlow(float vesselVolume)
        {
            _vesselVolume = vesselVolume;
        }

        /// <param name="gas"> What was released in this step, null if nothing </param>
        /// <param name="gasVolume"> Its volume, that its concentrations are for </param>
        /// <param name="seconds"> How long the step takes </param>
        public void Add(Mixture gas, float gasVolume, float seconds)
        {
            float moles = 0, steam = 0, colored = 0, mass = 0;
            var color = Color.clear;
            if (gas != null)
            {
                foreach (var (molecule, concentration) in gas.GetMixtureComposition())
                {
                    var amount = concentration * gasVolume;
                    moles += amount;
                    if (molecule == Molecules.Water)
                    {
                        steam += amount;
                        continue;
                    }

                    mass += amount * molecule.GetMass();
                    var own = ColorUtil.GetColor(molecule.GetColor());
                    if (own.maxColorComponent - Mathf.Min(own.r, own.g, own.b) < SmallestSaturation) continue;
                    colored += amount;
                    color += own * amount;
                }
            }

            var part = 1 - Mathf.Exp(-seconds / Smoothing);
            LitersPerSecond = Mathf.Lerp(LitersPerSecond, moles * LitersPerMole / seconds, part);
            SteamPerSecond = Mathf.Lerp(SteamPerSecond, steam * LitersPerMole / seconds, part);
            if (moles > steam) MolarMass = mass / (moles - steam);
            if (colored > 0) Color = color / colored;
            _coloredLiters = Mathf.Min(_coloredLiters + colored * LitersPerMole, MostHaze * _vesselVolume) *
                             Mathf.Exp(-seconds / HazeDuration);
        }

        /// <summary> How dense the colored gas above the liquid is, from 0 to 1 </summary>
        public float Haze => 1 - Mathf.Exp(-_coloredLiters / (DenseHaze * _vesselVolume));
    }
}
