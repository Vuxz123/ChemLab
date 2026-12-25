using com.ethnicthv.chemlab.client.game.reaction;
using com.ethnicthv.chemlab.client.game.room;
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

        public SolidSample Sample { get; } = new();
        public ReactionLog Reactions { get; } = new();
        public SolidForms Forms { get; } = new();

        public SecretContents Secrets => Reactions.Secrets;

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
            //Note: what was here before could also have burned away
            if (IsEmpty) Secrets.Clear();
            Forms.Set(solid, form);
            Sample.Add(solid, moles, water);
        }

        public void Clear()
        {
            Sample.Clear();
            Secrets.Clear();
            Forms.Clear();
        }

        public SolidPortion Take(float grams)
        {
            var part = new SolidPortion();
            var solid = Solid;
            if (solid == null || grams <= 0) return part;
            var (moles, water) = Sample.Take(solid, grams / solid.GetMass());
            part.Add(solid, moles, water, Forms.Get(solid));
            part.Secrets.Add(Secrets);
            return part;
        }

        /// <returns> What can be seen, as "a solid, hot". What it is and how much has to be measured </returns>
        public string Describe()
        {
            var text = IsEmpty ? "empty" : "a solid";
            return Celsius < WarmTemperature ? text : text + ", hot";
        }
    }
}
