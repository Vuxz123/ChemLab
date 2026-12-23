using com.ethnicthv.chemlab.engine.molecule;
using com.ethnicthv.chemlab.engine.util;
using UnityEngine;

namespace com.ethnicthv.chemlab.client.core.game
{
    /// <summary>
    /// The colors of the solids that do not have their own picture.
    /// </summary>
    public static class SolidColors
    {
        private static readonly Color Metal = new(0.7f, 0.7f, 0.72f);

        public static Color Get(Molecule solid)
        {
            if (!solid.IsSalt) return Metal;

            var color = ColorUtil.GetColor(solid.GetColor());
            color.a = 1;
            return color;
        }
    }
}
