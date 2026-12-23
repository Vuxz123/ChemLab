namespace com.ethnicthv.chemlab.engine.molecule
{
    /// <summary>
    /// The energy to make a mole of a substance from its elements at 25 degrees, in kJ. For ions, compared to the proton.
    /// </summary>
    public readonly struct FormationEnergy
    {
        public readonly double Enthalpy;
        public readonly double Gibbs;

        public FormationEnergy(double enthalpy, double gibbs)
        {
            Enthalpy = enthalpy;
            Gibbs = gibbs;
        }
    }
}
