using System;
using System.Collections.Generic;

namespace com.ethnicthv.chemlab.engine.mixture
{
    /// <summary>
    /// What was just poured into another liquid and is not mixed with it yet, such as the pink cloud around a drop of a base in a
    /// titration. It reacts with what is in it, and draws in the liquid around it until there is no difference left.
    /// The volumes are in liters.
    /// </summary>
    /// <remarks>
    /// There is only one such part. What is poured in later joins it.
    /// </remarks>
    public class UnmixedPart
    {
        // How fast it grows, as a part of itself for a second. A drop in still water takes up to 20 minutes until the color is even:
        // https://www.flinnsci.com/api/library/Download/bd930f1592e547e2a9b506320309132e
        private const double StillGrowth = 0.0082;

        // Estimated: a drop is mixed after two seconds of strong stirring
        private const double StirredGrowth = 5;

        // From this part of all the liquid on, there is no difference to be seen
        private const double MostPart = 0.95;

        // More than this part of all the liquid stirs everything when it is poured in. Estimated
        private const float MostPoured = 0.2f;

        // In liters. Less is only a rounding error
        private const float SmallestVolume = 1E-7f;

        // Every growth makes a new Mixture, so it is only done if it changes something. A part of its volume
        private const double SmallestGrowth = 0.03;

        private double _seconds;

        /// <summary> The poured liquid with what it drew in </summary>
        public Mixture Mixture { get; private set; }

        public float Volume { get; private set; }

        /// <summary> Whether it sinks to the bottom, or else it stays near the surface </summary>
        public bool IsHeavier { get; private set; }

        private UnmixedPart()
        {
        }

        /// <summary>
        /// Pour a little into a liquid.
        /// </summary>
        /// <param name="volume"> Of the liquid. A part of it goes with the drop </param>
        /// <param name="added"> It does not change </param>
        /// <returns> null if it mixes at once or makes layers. Then nothing is changed </returns>
        public static UnmixedPart Create(Mixture liquid, ref float volume, Mixture added, float addedVolume)
        {
            if (addedVolume < SmallestVolume || addedVolume > MostPoured * volume) return null;
            if (addedVolume * (1 + Spatter.GetReach(added, liquid)) > MostPart * (volume + addedVolume)) return null;
            var part = new UnmixedPart { IsHeavier = added.GetMassPerLiter() > liquid.GetMassPerLiter() };
            var (all, total) = Mixture.Mix(new Dictionary<Mixture, float> { { liquid, volume }, { added, addedVolume } });
            //Note: oil and water have layers of their own
            if (all.FindLayers(total) != null) return null;
            part.Join(liquid, ref volume, added, addedVolume);
            return part;
        }

        /// <summary>
        /// Pour some more in, as the next drop of a burette.
        /// </summary>
        /// <returns> false if that stirs everything up. Then nothing is changed, and all of it has to be mixed </returns>
        public bool TryAdd(Mixture liquid, ref float volume, Mixture added, float addedVolume)
        {
            if (Volume + addedVolume * (1 + Spatter.GetReach(added, liquid)) > MostPart * (volume + Volume + addedVolume)) return false;
            if (addedVolume > MostPoured * (volume + Volume)) return false;
            IsHeavier = added.GetMassPerLiter() > liquid.GetMassPerLiter();
            Join(liquid, ref volume, added, addedVolume);
            return true;
        }

        private void Join(Mixture liquid, ref float volume, Mixture added, float addedVolume)
        {
            var drawn = Math.Min(volume, addedVolume * Spatter.GetReach(added, liquid));
            var parts = new Dictionary<Mixture, float>();
            if (Mixture != null) parts.Add(Mixture, Volume);
            parts.Add(liquid, drawn);
            parts.Add(added, addedVolume);
            Mix(parts, liquid.Pressure);
            volume -= drawn;
        }

        private void Mix(Dictionary<Mixture, float> parts, float pressure)
        {
            (Mixture, Volume) = Mixture.Mix(parts);
            Mixture.Pressure = pressure;
        }

        /// <summary>
        /// Let it draw in the liquid around it. How fast depends on <see cref="mixture.Mixture.Stirring"/> of that liquid.
        /// </summary>
        /// <returns> false if there is no difference left. Then everything has to be mixed, see <see cref="MixWith"/> </returns>
        public bool Exchange(Mixture liquid, ref float volume, float seconds)
        {
            var total = (double)volume + Volume;
            if (volume <= 0 || Volume <= 0) return false;

            //Note: counted as seconds of still water, so that the stirring can change in between
            _seconds += seconds * Math.Pow(StirredGrowth / StillGrowth, liquid.Stirring);
            //Note: it grows as fast as it is large, until there is little left around it
            var ratio = Volume / volume * Math.Exp(Math.Min(100, StillGrowth * _seconds));
            var part = ratio / (1 + ratio);
            if (part >= MostPart) return false;

            var growth = (float)(part * total - Volume);
            if (growth < SmallestGrowth * Volume) return true;
            _seconds = 0;
            Mix(new Dictionary<Mixture, float> { { Mixture, Volume }, { liquid, growth } }, liquid.Pressure);
            volume -= growth;
            return true;
        }

        /// <summary>
        /// Everything stirred together. This is not changed by it.
        /// </summary>
        public (Mixture Mixture, float Volume) MixWith(Mixture liquid, float volume)
        {
            if (volume <= 0) return (Mixture.Copy(), Volume);
            var (mixture, total) = Mixture.Mix(new Dictionary<Mixture, float> { { liquid, volume }, { Mixture, Volume } });
            mixture.Pressure = liquid.Pressure;
            return (mixture, total);
        }

        /// <summary>
        /// Simulate it. The liquid around it is not simulated by this.
        /// </summary>
        /// <param name="simulate"> See <see cref="Underlayer.Simulation"/> </param>
        /// <returns> The gas that bubbles out of it and has to rise through the liquid, null if there is none </returns>
        public Mixture Simulate(Underlayer.Simulation simulate, out float gasVolume)
        {
            var volume = Volume;
            var gas = simulate(Mixture, ref volume, out gasVolume, false);
            Volume = volume;
            return gas;
        }
    }
}
