using System;
using com.ethnicthv.chemlab.engine.molecule;

namespace com.ethnicthv.chemlab.client.game
{
    /// <summary>
    /// Some of one solid, on a dish or a spoon. It is wet if it was taken out of a liquid.
    /// </summary>
    public class SolidPortion : ISolidPile
    {
        // In grams, less than this is only the rounding
        private const float Smallest = 1E-4f;

        public Molecule Solid { get; private set; }
        public float Moles { get; private set; }

        /// <summary> In grams </summary>
        public float Water { get; private set; }

        public bool IsEmpty => Solid == null;

        /// <summary> In grams, without the water </summary>
        public float Grams => IsEmpty ? 0 : Moles * Solid.GetMass();

        public float Mass => Grams + Water;

        public bool CanAdd(Molecule solid)
        {
            return IsEmpty || Solid == solid;
        }

        public void Add(Molecule solid, float moles, float water = 0)
        {
            if (moles <= 0) return;
            if (!CanAdd(solid)) throw new InvalidOperationException("There is another solid");
            Solid = solid;
            Moles += moles;
            Water += water;
        }

        public void AddGrams(Molecule solid, float grams, float water = 0)
        {
            Add(solid, grams / solid.GetMass(), water);
        }

        /// <summary> Take a part away, with its share of the water </summary>
        public SolidPortion Take(float grams)
        {
            var taken = new SolidPortion();
            if (IsEmpty || grams <= 0) return taken;

            var part = grams > Grams - Smallest ? 1 : grams / Grams;
            taken.Add(Solid, part * Moles, part * Water);
            Moles -= taken.Moles;
            Water -= taken.Water;
            if (part >= 1) Clear();
            return taken;
        }

        public void Dry(float water)
        {
            Water = Math.Max(0, Water - water);
        }

        public void Clear()
        {
            Solid = null;
            Moles = 0;
            Water = 0;
        }
    }
}
