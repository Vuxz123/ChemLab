using System.Collections.Generic;
using com.ethnicthv.chemlab.engine.api.atom;
using com.ethnicthv.chemlab.engine.api.molecule.group;

namespace com.ethnicthv.chemlab.engine.molecule.group.functional
{
    /// <summary>
    /// C=O. Used as it is by aldehydes and ketones.
    /// </summary>
    public record CarbonylFunctionalGroup(Atom Carbon, Atom CarbonylOxygen) : IFunctionalGroup;

    /// <summary>
    /// C(=O)-X, where X is the atom that leaves in a substitution.
    /// Used as it is by esters, anhydrides (X is an oxygen) and acyl halides (X is a halogen).
    /// </summary>
    public record AcylFunctionalGroup(Atom Carbon, Atom CarbonylOxygen, Atom LeavingAtom)
        : CarbonylFunctionalGroup(Carbon, CarbonylOxygen);

    /// <summary>
    /// C(=O)-O-H, the leaving atom is the oxygen of the hydroxyl.
    /// </summary>
    public record CarboxylFunctionalGroup(Atom Carbon, Atom CarbonylOxygen, Atom Oxygen, Atom Hydrogen)
        : AcylFunctionalGroup(Carbon, CarbonylOxygen, Oxygen);

    /// <summary>
    /// C(=O)-N, unsubstituted with 2 hydrogens.
    /// </summary>
    public record AmideFunctionalGroup(Atom Carbon, Atom CarbonylOxygen, Atom Nitrogen, int HydrogenCount)
        : AcylFunctionalGroup(Carbon, CarbonylOxygen, Nitrogen);

    /// <summary>
    /// C-O-H, also used by phenols, where the carbon belongs to an aromatic ring.
    /// The degree is the number of carbons bonded to the carbon: 1 is primary, 2 secondary, 3 tertiary.
    /// </summary>
    public record AlcoholFunctionalGroup(Atom Carbon, Atom Oxygen, Atom Hydrogen, int Degree) : IFunctionalGroup;

    /// <summary>
    /// C-X, the degree is counted as for an alcohol.
    /// </summary>
    public record HalideFunctionalGroup(Atom Carbon, Atom Halogen, int Degree) : IFunctionalGroup;

    /// <summary>
    /// A nitrogen with only carbons and hydrogens, primary with 2 hydrogens and tertiary with none.
    /// </summary>
    public record AmineFunctionalGroup(Atom Nitrogen, int HydrogenCount) : IFunctionalGroup;

    public record EtherFunctionalGroup(Atom Oxygen) : IFunctionalGroup;

    public record NitrileFunctionalGroup(Atom Carbon, Atom Nitrogen) : IFunctionalGroup;

    /// <summary>
    /// The N2+ of an aromatic ring, with the nitrogen next to the ring first.
    /// </summary>
    public record DiazoniumFunctionalGroup(Atom Carbon, Atom Nitrogen, Atom OuterNitrogen) : IFunctionalGroup;

    /// <summary>
    /// C=C or C#C.
    /// </summary>
    public record UnsaturatedFunctionalGroup(Atom First, Atom Second) : IFunctionalGroup;

    /// <summary>
    /// The atoms of an aromatic ring, in order. Its double bonds are not alkenes.
    /// </summary>
    public record AromaticFunctionalGroup(IReadOnlyList<Atom> Atoms) : IFunctionalGroup;
}
