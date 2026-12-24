using com.ethnicthv.chemlab.engine.mixture;
using com.ethnicthv.chemlab.engine.molecule;

namespace com.ethnicthv.chemlab.engine.reaction.generic
{
    /// <summary>
    /// An equilibrium of substances that all have a known energy.
    /// </summary>
    internal static class EnergyEquilibrium
    {
        public static Equilibrium Create((Molecule, int)[] reactants, (Molecule, int)[] products)
        {
            var energy = ReactionEnergy.Find(reactants, products) ??
                         throw new System.ArgumentException("The energy of a substance is not known");
            return new Equilibrium(reactants, products, temperature => RedoxReactions.GetConstant(energy, temperature), energy.Enthalpy);
        }
    }
}
