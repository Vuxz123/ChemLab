using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.chemlab.engine.api.reaction;
using com.ethnicthv.chemlab.engine.mixture;
using com.ethnicthv.chemlab.engine.molecule;

namespace com.ethnicthv.chemlab.engine.reaction.generic
{
    /// <summary>
    /// Without an acid, permanganate becomes brown manganese dioxide instead of the ion without a color. Green manganate only
    /// lasts in a strong base.
    /// </summary>
    public sealed class ManganeseReactions : IWaterReactionSource
    {
        private static readonly RedoxCouple Taker = RedoxCouple.Balance(Molecules.Permanganate, Molecules.ManganeseDioxide);

        // In moles for a liter. With more acid, the other way is faster, see RedoxReactions. Estimated
        private const double MostAcid = 1E-4;
        private const double Energy = 45;

        // For a mole of both in a liter and a second. All of them are estimated: some seconds, and slower with iodide
        private static readonly (Molecule Giver, WaterReaction Reaction)[] All = new (Molecule Giver, double Rate)[]
        {
            (Molecules.Hydrogensulfite, 100), (Molecules.Sulfite, 100), (Molecules.Iron2Ion, 100), (Molecules.Iodide, 1),
            (Molecules.HydrogenPeroxide, 50), (Molecules.ManganeseIon, 5), (Molecules.Thiosulfate, 0.5)
        }.Select(entry => (entry.Giver, Create(entry.Giver, entry.Rate))).ToArray();

        // Estimated
        private static readonly WaterReaction Manganate = new(EnergyEquilibrium.Create(
            new[] { (Molecules.Manganate, 3), (Molecules.Water, 2) },
            new[] { (Molecules.Permanganate, 2), (Molecules.ManganeseDioxide, 1), (Molecules.Hydroxide, 4) }), 0.05, Energy,
            molecule => molecule == Molecules.Hydroxide ? 0 : 1);

        public IEnumerable<WaterReaction> FindReactions(WaterReactionContext context)
        {
            if (context.Fluids.Contains(Molecules.Manganate)) yield return Manganate;
            if (!context.Fluids.Contains(Molecules.Permanganate)) yield break;
            foreach (var (giver, reaction) in All)
            {
                if (context.Fluids.Contains(giver)) yield return reaction;
            }
        }

        private static WaterReaction Create(Molecule molecule, double rate)
        {
            var giver = RedoxCouple.All.First(couple => couple.Reduced == molecule && couple.Oxidized != Molecules.Permanganate);
            var (reactants, products) = Taker.Join(giver);
            //Note: the protons come from the water, which leaves hydroxide
            var protons = reactants.FirstOrDefault(entry => entry.Molecule == Molecules.Proton).Count;
            if (protons > 0)
            {
                reactants.RemoveAll(entry => entry.Molecule == Molecules.Proton);
                products.Add((Molecules.Hydroxide, protons));
                var water = products.Find(entry => entry.Molecule == Molecules.Water).Count - protons;
                products.RemoveAll(entry => entry.Molecule == Molecules.Water);
                if (water > 0) products.Add((Molecules.Water, water));
                if (water < 0) reactants.Add((Molecules.Water, -water));
            }

            return new WaterReaction(EnergyEquilibrium.Create(reactants.ToArray(), products.ToArray()), rate, Energy, _ => 1, GetSlowing);
        }

        private static double GetSlowing(Mixture mixture)
        {
            var acid = mixture.GetMoles(Molecules.Proton) / MostAcid;
            return 1 + acid * acid;
        }
    }
}
