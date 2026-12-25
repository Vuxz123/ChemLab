using System.Collections.Generic;
using System.Linq;

namespace com.ethnicthv.chemlab.client.game.room
{
    /// <summary>
    /// The substances in a vessel that came from a jar which does not tell what is in it. They are poured with the liquid.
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

        public void Add(SecretContents other) => _substances.UnionWith(other._substances);

        public void Clear() => _substances.Clear();
    }
}
