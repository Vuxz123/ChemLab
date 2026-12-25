using System.Collections.Generic;
using System.Linq;

namespace com.ethnicthv.chemlab.client.game.room
{
    /// <summary>
    /// The substances in a vessel that came from a jar which does not tell what is in it. They go
    /// with everything that leaves it: liquids, gases and solids.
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

        /// <param name="other"> Null if it comes from something that does not remember it </param>
        public void Add(SecretContents other)
        {
            if (other != null) _substances.UnionWith(other._substances);
        }

        public void Clear() => _substances.Clear();
    }
}
