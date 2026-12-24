using System;
using com.ethnicthv.chemlab.engine.molecule;
using UnityEngine;

namespace com.ethnicthv.chemlab.engine.solid
{
    /// <summary>
    /// How a metal burns in the air.
    /// </summary>
    public sealed class Combustion
    {
        // Without a flame, only the surface becomes an oxide. The part of the metal for a second
        private const double TarnishPart = 0.06;

        /// <summary> Compared to a gas burner, 0 if there is no flame </summary>
        public readonly float Brightness;

        public readonly Color Color;
        public readonly bool HasSparks;

        // In grams for a second
        private readonly double _rate;

        public bool HasFlame => Brightness > 0;

        internal Combustion(double rate, float brightness, Color color, bool hasSparks = false)
        {
            _rate = rate;
            Brightness = brightness;
            Color = color;
            HasSparks = hasSparks;
        }

        public double GetSpeed(Molecule metal, double moles)
        {
            //Note: more of it burns longer, but faster too
            return HasFlame ? _rate * Math.Sqrt(Math.Max(1, moles * metal.GetMass())) / metal.GetMass() : TarnishPart * moles;
        }
    }
}
