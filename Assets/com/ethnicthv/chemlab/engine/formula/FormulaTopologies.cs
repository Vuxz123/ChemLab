using System.Collections.Generic;
using com.ethnicthv.chemlab.engine.api.error.formula;

namespace com.ethnicthv.chemlab.engine.formula
{
    /// <summary>
    /// Short names for common rings, as "benzene:C,OH". The groups are added to the atoms in the order of the code.
    /// </summary>
    public static class FormulaTopologies
    {
        public const string Benzene = "benzene";

        private static readonly Dictionary<string, string> Codes = new()
        {
            { Benzene, "C1=CC=CC=C1" }
        };

        public static string GetCode(string topology)
        {
            return Codes.TryGetValue(topology, out var code) ? code : throw new TopologyNotFoundException(topology);
        }
    }
}
