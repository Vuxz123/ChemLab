using System;
using System.Collections.Generic;
using com.ethnicthv.chemlab.engine.molecule;

namespace com.ethnicthv.chemlab.engine.mixture
{
    /// <summary>
    /// A heavy liquid that was poured in gently and lies under another one, such as concentrated sulfuric acid under
    /// water. They would mix, but nothing stirs them, so they only do it where they touch.
    /// The volumes are in liters, areas in square meters.
    /// </summary>
    public class Underlayer
    {
        // In grams per liter. With less, the stream mixes them
        private const float SmallestDifference = 250;

        // In meters. Less than this does not cover the bottom
        private const double ThinnestLayer = 0.0002;

        // What the stream mixes, in meters. Estimated: with more, the heat drives all nitric oxide out before there is a brown ring
        private const double FirstWidth = 0.0015;

        // Of an acid in water, in square meters per second. About the one of dilute sulfuric acid
        private const double Diffusion = 2E-9;

        // In watts for a meter and a kelvin, about the one of water
        private const double HeatConduction = 0.6;

        // Mixing is slow, so it is only done if it changes something. A part of the boundary
        private const float SmallestGrowth = 0.01f;

        private const double LitersPerCubicMeter = 1000;

        private double _width = FirstWidth;

        // Since it was poured
        private double _seconds;

        /// <summary> Where the two liquids are mixed, null until the first exchange </summary>
        public Mixture Boundary { get; private set; }

        public float BoundaryVolume { get; private set; }
        public Mixture Lower { get; private set; }
        public float LowerVolume { get; private set; }
        public float Volume => BoundaryVolume + LowerVolume;

        private Underlayer(Mixture lower, float volume)
        {
            (Lower, LowerVolume) = (lower, volume);
        }

        /// <summary>
        /// Pour a liquid gently to another one. The lighter one becomes the upper one.
        /// </summary>
        /// <param name="area"> Of the vessel </param>
        /// <returns> null if they mix. Then nothing is changed </returns>
        public static Underlayer Create(ref Mixture upper, ref float volume, Mixture added, float addedVolume, double area)
        {
            if (upper.HasSolids() || added.HasSolids()) return null;
            if (Math.Min(volume, addedVolume) < ThinnestLayer * area * LitersPerCubicMeter) return null;
            var difference = added.GetMassPerLiter() - upper.GetMassPerLiter();
            if (Math.Abs(difference) < SmallestDifference || !CanMix(upper, volume, added, addedVolume)) return null;

            added = added.Copy();
            if (difference > 0) return new Underlayer(added, addedVolume);
            var layer = new Underlayer(upper, volume);
            (upper, volume) = (added, addedVolume);
            return layer;
        }

        /// <summary>
        /// Pour some more in gently. It goes to the layer that is as heavy as itself.
        /// </summary>
        /// <returns> false if that stirs everything up. Then nothing is changed </returns>
        public bool TryAdd(ref Mixture upper, ref float volume, Mixture added, float addedVolume)
        {
            if (added.HasSolids() || !CanMix(upper, volume, added, addedVolume)) return false;
            var density = added.GetMassPerLiter();
            if (Math.Abs(density - upper.GetMassPerLiter()) <= Math.Abs(density - Lower.GetMassPerLiter()))
                (upper, volume) = Mix(upper, volume, added, addedVolume);
            else (Lower, LowerVolume) = Mix(Lower, LowerVolume, added, addedVolume);
            return true;
        }

        //Note: oil and water have layers of their own
        private static bool CanMix(Mixture one, float volume, Mixture other, float otherVolume)
        {
            var (mixture, total) = Mix(one, volume, other, otherVolume);
            return mixture.FindLayers(total) == null;
        }

        private static (Mixture, float) Mix(Mixture one, float volume, Mixture other, float otherVolume)
        {
            return Mixture.Mix(new Dictionary<Mixture, float> { { one, volume }, { other, otherVolume } });
        }

        /// <summary>
        /// Let the liquids spread into each other, and their heat too.
        /// </summary>
        /// <returns> false if there is nothing left of the layers. Then everything has to be mixed </returns>
        public bool Exchange(Mixture upper, ref float volume, double area, float seconds)
        {
            if (volume <= 0 || LowerVolume <= 0) return false;

            //Note: as wide as a straight line would be that is as steep as the real profile in the middle
            _width = Math.Sqrt(_width * _width + 4 * Math.PI * Diffusion * seconds);
            _seconds += seconds;
            var target = _width * area * LitersPerCubicMeter;
            if (target >= volume + Volume) return false;

            target = Math.Min(target, Math.Min(volume, LowerVolume));
            var growth = (float)(target - BoundaryVolume);
            if (growth > SmallestGrowth * BoundaryVolume) Grow(upper, ref volume, growth / 2);
            if (Boundary == null) return true;
            Conduct(upper, volume, Boundary, BoundaryVolume, area, seconds);
            Conduct(Boundary, BoundaryVolume, Lower, LowerVolume, area, seconds);
            return true;
        }

        private void Grow(Mixture upper, ref float volume, float part)
        {
            var parts = new Dictionary<Mixture, float> { { upper, part }, { Lower, part } };
            if (Boundary != null) parts.Add(Boundary, BoundaryVolume);
            (Boundary, BoundaryVolume) = Mixture.Mix(parts);
            volume -= part;
            LowerVolume -= part;
        }

        private void Conduct(Mixture one, float volume, Mixture other, float otherVolume, double area, float seconds)
        {
            var difference = other.GetTemperature() - one.GetTemperature();
            double capacity = volume * one.GetVolumetricHeatCapacity(), otherCapacity = otherVolume * other.GetVolumetricHeatCapacity();
            if (difference == 0 || capacity <= 0 || otherCapacity <= 0) return;
            //Note: at first the heat is only close to the boundary, so it does not have to go through half of each layer
            var density = (capacity / volume + otherCapacity / otherVolume) / 2 * LitersPerCubicMeter;
            var warmed = Math.Sqrt(Math.PI * HeatConduction * _seconds / density);
            var distance = Math.Min((volume + otherVolume) / (2 * area * LitersPerCubicMeter),
                BoundaryVolume / (2 * area * LitersPerCubicMeter) + warmed);
            var shared = capacity * otherCapacity / (capacity + otherCapacity);
            var heat = shared * difference * (1 - Math.Exp(-HeatConduction * area / distance * seconds / shared));
            Heat(one, heat / volume);
            Heat(other, -heat / otherVolume);
        }

        private static void Heat(Mixture mixture, double heat)
        {
            //Note: less changes nothing, but it would wake up a mixture that is at rest
            if (Math.Abs(heat) < 1E-5 * mixture.GetVolumetricHeatCapacity()) return;
            mixture.Heat((float)heat);
            mixture.DisturbEquilibrium();
        }

        /// <summary>
        /// Everything stirred together. This is not changed by it.
        /// </summary>
        public (Mixture Mixture, float Volume) MixWith(Mixture upper, float volume)
        {
            var parts = new Dictionary<Mixture, float> { { Lower, LowerVolume } };
            if (Boundary != null) parts.Add(Boundary, BoundaryVolume);
            if (volume > 0) parts.Add(upper, volume);
            var (mixture, total) = Mixture.Mix(parts);
            return (parts.Count == 1 ? mixture.Copy() : mixture, total);
        }

        /// <summary>
        /// Pour a part of the lower liquid out, through a tap.
        /// </summary>
        /// <returns> Whether there is something left of it </returns>
        public bool TakeLower(float amount)
        {
            LowerVolume -= amount;
            return LowerVolume > 0;
        }

        /// <summary>
        /// Simulate both. What bubbles out of them is given away from the lower one up, so it can rise through the next.
        /// </summary>
        /// <param name="simulate"> Changes a mixture and its volume, and returns the gas or null </param>
        /// <returns> The gas that leaves the boundary, null if there is none </returns>
        public Mixture Simulate(Simulation simulate, out float gasVolume)
        {
            var volume = LowerVolume;
            var gas = simulate(Lower, ref volume, out gasVolume, true);
            LowerVolume = volume;
            if (Boundary == null) return gas;

            volume = BoundaryVolume;
            if (gas != null) Boundary.AddGas(gas, gasVolume, volume);
            gas = simulate(Boundary, ref volume, out gasVolume, false);
            BoundaryVolume = volume;
            return gas;
        }

        /// <param name="isLowest"> Whether a flame heats it </param>
        public delegate Mixture Simulation(Mixture mixture, ref float volume, out float gasVolume, bool isLowest);
    }
}
