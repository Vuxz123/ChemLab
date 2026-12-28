using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.chemlab.engine.equation;

namespace com.ethnicthv.chemlab.client.game.room
{
    /// <summary>
    /// The substances of the jars that something in a vessel came from. Some jars do not tell what is in them. It goes with
    /// everything that leaves the vessel: liquids, gases and solids.
    /// </summary>
    public class SecretContents
    {
        private readonly HashSet<Substance> _substances = new();

        public SecretContents(params Substance[] substances)
        {
            _substances.UnionWith(substances);
        }

        /// <summary> The ones that the player has not found out until now </summary>
        public IReadOnlyList<Substance> FindUnknown() => _substances.Where(substance => substance.IsUnknown).ToList();

        /// <returns> Whether a substance with this formula was put in, and the player knows it </returns>
        public bool IsKnown(string formula)
        {
            return _substances.Any(substance => !substance.IsUnknown && TextbookFormula.Write(substance.Molecule) == formula);
        }

        /// <param name="other"> Null if it comes from something that does not remember it </param>
        public void Add(SecretContents other)
        {
            if (other != null) _substances.UnionWith(other._substances);
        }

        public void Clear() => _substances.Clear();
    }
}
