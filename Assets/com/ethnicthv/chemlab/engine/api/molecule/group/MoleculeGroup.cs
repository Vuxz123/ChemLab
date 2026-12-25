namespace com.ethnicthv.chemlab.engine.api.molecule.group
{
    /// <summary>
    /// The kinds of functional group. Every one of them is found by FunctionalGroupFinder.
    /// Details that only split a kind further, such as a tertiary amine, belong to the <see cref="IFunctionalGroup"/>.
    /// </summary>
    public enum MoleculeGroup
    {
        // Carbonyl carbon, most senior first: each one has a single group
        CarboxylicAcid,
        AcidAnhydride,
        Ester,
        AcylHalide,
        Amide,
        Aldehyde,
        Ketone,

        // Other hetero atoms
        Nitrile,
        Phenol,
        Alcohol,
        Amine,
        Ether,
        Halide,
        Diazonium,

        // Carbon to carbon
        Alkene,
        Alkyne,
        Aromatic
    }
}
