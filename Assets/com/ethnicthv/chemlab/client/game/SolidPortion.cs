using System;
using com.ethnicthv.chemlab.client.game.room;
using com.ethnicthv.chemlab.engine.mixture;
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

        public SolidForm Form { get; private set; } = SolidForm.Powder;

        /// <summary> In grams </summary>
        public float Water { get; private set; }

        public SecretContents Secrets { get; } = new();

        public bool IsEmpty => Solid == null;

        /// <summary> In grams, without the water </summary>
        public float Grams => IsEmpty ? 0 : Moles * Solid.GetMass();

        public float Mass => Grams + Water;

        public bool CanAdd(Molecule solid)
        {
            return IsEmpty || Solid == solid;
        }

        /// <param name="problem"> Why not </param>
        public bool CanAdd(Molecule solid, SolidForm form, out string problem)
        {
            problem = !CanAdd(solid) ? "There is another solid" : !IsEmpty && Form != form ? $"There is {Form.Name.ToLower()} already" : null;
            return problem == null;
        }

        /// <param name="form"> Of the pieces, a powder if it is left out </param>
        public void Add(Molecule solid, float moles, float water = 0, SolidForm form = null)
        {
            if (moles <= 0) return;
            if (!CanAdd(solid)) throw new InvalidOperationException("There is another solid");
            if (IsEmpty) Form = form ?? SolidForm.Powder;
            Solid = solid;
            Moles += moles;
            Water += water;
        }

        public void AddGrams(Molecule solid, float grams, float water = 0, SolidForm form = null)
        {
            Add(solid, grams / solid.GetMass(), water, form);
        }

        /// <summary> Take a part away, with its share of the water </summary>
        public SolidPortion Take(float grams)
        {
            var taken = new SolidPortion();
            if (IsEmpty || grams <= 0) return taken;

            var part = grams > Grams - Smallest ? 1 : grams / Grams;
            taken.Add(Solid, part * Moles, part * Water, Form);
            taken.Secrets.Add(Secrets);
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
            Secrets.Clear();
            Moles = 0;
            Form = SolidForm.Powder;
            Water = 0;
        }
    }
}
