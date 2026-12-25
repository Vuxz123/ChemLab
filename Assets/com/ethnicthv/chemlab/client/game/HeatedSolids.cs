using System.Linq;
using com.ethnicthv.chemlab.client.core.game;
using com.ethnicthv.chemlab.client.game.reaction;
using com.ethnicthv.chemlab.engine.mixture;
using com.ethnicthv.chemlab.engine.molecule;
using com.ethnicthv.chemlab.engine.solid;

namespace com.ethnicthv.chemlab.client.game
{
    /// <summary>
    /// Solids that can be moved and heated. When there are more of them, the main one is taken first.
    /// </summary>
    public class HeatedSolids : ISolidPile
    {
        private const float KelvinsAtZero = 273.15f;

        // In Celsius degrees, it is not worth a word below it
        private const float WarmTemperature = 40;
        private const int MostNames = 2;

        public SolidSample Sample { get; } = new();
        public ReactionLog Reactions { get; } = new();
        public SolidForms Forms { get; } = new();

        public Molecule Solid => Sample.FindMain();
        public bool IsEmpty => Sample.IsEmpty;
        public float Mass => Sample.Grams + Sample.Water;

        public float Celsius => (float)Sample.Temperature - KelvinsAtZero;

        public HeatedSolids()
        {
            Sample.Journal = Reactions.Journal;
        }

        public void Add(Molecule solid, float moles, float water, SolidForm form)
        {
            if (moles <= 0) return;
            Forms.Set(solid, form);
            Sample.Add(solid, moles, water);
        }

        public void Clear()
        {
            Sample.Clear();
            Forms.Clear();
        }

        public SolidPortion Take(float grams)
        {
            var part = new SolidPortion();
            var solid = Solid;
            if (solid == null || grams <= 0) return part;
            var (moles, water) = Sample.Take(solid, grams / solid.GetMass());
            part.Add(solid, moles, water, Forms.Get(solid));
            return part;
        }

        /// <returns> As "2.1 g Calcium Carbonate + 1.6 g Calcium Oxide, 850 °C" </returns>
        public string Describe()
        {
            var solids = Sample.Solids.Select(entry => (entry.Key, Grams: entry.Value * entry.Key.GetMass()))
                .OrderByDescending(entry => entry.Grams).Where((entry, i) => i == 0 || i < MostNames && entry.Grams >= 0.01f)
                .Select(entry => $"{entry.Grams:0.00} g {MoleculeNames.Get(Translator.Instance, entry.Key)}");
            var text = IsEmpty ? "empty" : string.Join(" + ", solids);
            return Celsius < WarmTemperature ? text : $"{text}, {Celsius:0} °C";
        }
    }
}
