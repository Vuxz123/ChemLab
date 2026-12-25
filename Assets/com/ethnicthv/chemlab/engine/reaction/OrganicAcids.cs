using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.chemlab.engine.api;
using com.ethnicthv.chemlab.engine.api.atom;
using com.ethnicthv.chemlab.engine.api.element;
using com.ethnicthv.chemlab.engine.api.molecule.group;
using com.ethnicthv.chemlab.engine.formula;
using com.ethnicthv.chemlab.engine.molecule;
using com.ethnicthv.chemlab.engine.molecule.group.functional;

namespace com.ethnicthv.chemlab.engine.reaction
{
    /// <summary>
    /// The acids and bases that are not registered: every molecule with a carboxyl group, a phenol or an amine. How strong
    /// they are is estimated from the groups next to it, usually within half a unit of the pKa.
    /// </summary>
    public static class OrganicAcids
    {
        // So that a family has no more than the most members, see AcidFamily
        private const int MaxCharge = 3;

        private const double CarboxylEnthalpy = 0;
        private const double PhenolEnthalpy = 23;
        private const double AmineEnthalpy = 55;
        private const double AnilineEnthalpy = 31;

        // How much a charge that is already there makes it harder to lose or take a proton
        private const double ChargeStep = 1.2;
        private const double AmmoniumStep = 3;

        // Mixtures are simulated in parallel
        private static readonly object Lock = new();
        private static readonly Dictionary<Molecule, AcidPair[]> Found = new();
        private static int _version = -1;

        /// <summary>
        /// These pairs and the ones that the molecules need, with all of the forms that they can have.
        /// </summary>
        public static IReadOnlyList<AcidPair> AddTo(IReadOnlyList<AcidPair> registered, IEnumerable<Molecule> molecules)
        {
            List<AcidPair> all = null;
            var next = new Queue<Molecule>(molecules.Where(CanHavePairs));
            var seen = new HashSet<Molecule>(next);
            while (next.Count > 0)
            {
                foreach (var pair in Find(next.Dequeue()))
                {
                    all ??= registered.ToList();
                    if (all.Any(other => other.Acid == pair.Acid && other.Base == pair.Base)) continue;
                    all.Add(pair);
                    if (seen.Add(pair.Acid)) next.Enqueue(pair.Acid);
                    if (seen.Add(pair.Base)) next.Enqueue(pair.Base);
                }
            }

            return all ?? registered;
        }

        /// <returns> What is left of an acid without its proton, null if it is not one </returns>
        public static Molecule FindBase(Molecule acid)
        {
            return FindPair(acid)?.Base;
        }

        /// <returns> null if it is no acid </returns>
        internal static AcidPair FindPair(Molecule acid)
        {
            return AcidPair.All.Concat(CanHavePairs(acid) ? Find(acid) : new AcidPair[0]).FirstOrDefault(pair => pair.Acid == acid);
        }

        /// <returns> null if it takes no protons </returns>
        internal static AcidPair FindPairOfBase(Molecule conjugateBase)
        {
            return AcidPair.All.Concat(CanHavePairs(conjugateBase) ? Find(conjugateBase) : new AcidPair[0])
                .FirstOrDefault(pair => pair.Base == conjugateBase);
        }

        private static bool CanHavePairs(Molecule molecule)
        {
            //Note: what a metal holds breaks up in an acid instead
            return !molecule.IsSalt && !molecule.IsSolid() && molecule.GetMolecularFormula().ContainsKey(Element.Carbon) &&
                   molecule.GetAtoms().All(atom => atom.GetProperty().Group != ElementGroup.Metals);
        }

        private static AcidPair[] Find(Molecule molecule)
        {
            lock (Lock)
            {
                //Note: another acid can be registered later
                if (_version != ReactionProgram.Version)
                {
                    Found.Clear();
                    _version = ReactionProgram.Version;
                }

                if (!Found.TryGetValue(molecule, out var pairs))
                    Found.Add(molecule, pairs = CanHavePairs(molecule) ? Create(molecule).ToArray() : new AcidPair[0]);
                return pairs;
            }
        }

        private static IEnumerable<AcidPair> Create(Molecule molecule)
        {
            if (!AcidPair.All.Any(pair => pair.Acid == molecule))
            {
                var pair = CreateFromAcid(molecule) ?? CreateFromAmine(RemoveProton(molecule, FindAmmonium(molecule)));
                if (pair != null && pair.Acid == molecule) yield return pair;
            }

            if (!AcidPair.All.Any(pair => pair.Base == molecule))
            {
                var pair = CreateFromAmine(molecule) ?? CreateFromAcid(AddProton(molecule, FindNegativeOxygen(molecule)));
                if (pair != null && pair.Base == molecule) yield return pair;
            }
        }

        private static AcidPair CreateFromAcid(Molecule acid)
        {
            if (acid == null || acid.GetCharge() <= -MaxCharge || acid.GetCharge() > 0) return null;

            if (acid.GetAtomsInGroup(MoleculeGroup.CarboxylicAcid).FirstOrDefault() is CarboxylFunctionalGroup carboxyl)
            {
                return AcidPair.Create(acid, RemoveProton(acid, (carboxyl.Oxygen, carboxyl.Hydrogen)),
                    GetCarboxylStrength(acid, carboxyl) - ChargeStep * acid.GetCharge(), CarboxylEnthalpy);
            }

            if (acid.GetAtomsInGroup(MoleculeGroup.Phenol).FirstOrDefault() is AlcoholFunctionalGroup phenol)
            {
                return AcidPair.Create(acid, RemoveProton(acid, (phenol.Oxygen, phenol.Hydrogen)),
                    10 - CountPull(acid, phenol.Carbon, 2.8, 1.2) - ChargeStep * acid.GetCharge(), PhenolEnthalpy);
            }

            return null;
        }

        //Note: an amino acid only loses the proton of its carboxyl group, as its two forms without a charge would be mixed up
        private static AcidPair CreateFromAmine(Molecule amine)
        {
            if (amine == null || amine.GetCharge() < 0 || amine.GetCharge() >= MaxCharge ||
                amine.GetAtomsInGroup(MoleculeGroup.CarboxylicAcid).Count + amine.GetAtomsInGroup(MoleculeGroup.Phenol).Count > 0 ||
                amine.GetAtomsInGroup(MoleculeGroup.Amine).FirstOrDefault() is not AmineFunctionalGroup group) return null;

            var ring = GetNeighbors(amine, group.Nitrogen).FirstOrDefault(atom => IsInAromaticRing(amine, atom));
            var strength = ring != null
                ? 4.6 - CountPull(amine, ring, 3, 1)
                : group.HydrogenCount switch { 2 => 10.6, 1 => 11, _ => 9.8 };
            return AcidPair.Create(AddProton(amine, group.Nitrogen), amine, strength - AmmoniumStep * amine.GetCharge(),
                ring != null ? AnilineEnthalpy : AmineEnthalpy);
        }

        /// <summary>
        /// Acetic acid has 4.76, formic acid 3.75, benzoic acid 4.2, and chlorine next to it makes it much stronger.
        /// </summary>
        private static double GetCarboxylStrength(Molecule acid, CarboxylFunctionalGroup carboxyl)
        {
            var carbon = GetNeighbors(acid, carboxyl.Carbon).FirstOrDefault(atom => atom.GetElement() == Element.Carbon);
            if (carbon == null) return 3.75;
            if (IsInAromaticRing(acid, carbon)) return 4.2 - CountPull(acid, carbon, 0.8, 0.3);

            var neighbors = GetNeighbors(acid, carbon).ToList();
            var halogens = neighbors.Count(IsHalogen);
            //Note: chloroacetic acid has 2.87, dichloroacetic acid 1.35 and trichloroacetic acid 0.66
            var strength = halogens switch { 0 => 4.8, 1 => 2.87, 2 => 1.35, _ => 0.66 };
            return halogens == 0 && neighbors.Any(atom => atom.GetElement() == Element.Oxygen) ? 3.85 : strength;
        }

        /// <summary>
        /// How much the groups on the ring pull the electrons, for each nitro group and each halogen.
        /// </summary>
        private static double CountPull(Molecule molecule, Atom ringAtom, double nitro, double halogen)
        {
            var ring = molecule.GetAtomsInGroup(MoleculeGroup.Aromatic).Cast<AromaticFunctionalGroup>()
                .First(group => group.Atoms.Contains(ringAtom)).Atoms;
            var groups = ring.SelectMany(atom => GetNeighbors(molecule, atom)).Where(atom => !ring.Contains(atom)).ToList();
            return halogen * groups.Count(IsHalogen) + nitro * groups.Count(atom => atom.GetElement() == Element.Nitrogen &&
                GetNeighbors(molecule, atom).Count(other => other.GetElement() == Element.Oxygen) == 2);
        }

        private static Atom FindNegativeOxygen(Molecule molecule)
        {
            return molecule.GetAtoms().FirstOrDefault(atom => atom.GetElement() == Element.Oxygen && atom.FormalCharge == -1 &&
                GetNeighbors(molecule, atom).Any(carbon => carbon.GetElement() == Element.Carbon &&
                    (IsInAromaticRing(molecule, carbon) || GetNeighbors(molecule, carbon).Count(other =>
                        other.GetElement() == Element.Oxygen) == 2)));
        }

        private static (Atom, Atom) FindAmmonium(Molecule molecule)
        {
            foreach (var nitrogen in molecule.GetAtoms().Where(atom => atom.GetElement() == Element.Nitrogen && atom.FormalCharge == 1))
            {
                var hydrogen = GetNeighbors(molecule, nitrogen).FirstOrDefault(atom => atom.GetElement() == Element.Hydrogen);
                if (hydrogen != null) return (nitrogen, hydrogen);
            }

            return (null, null);
        }

        private static Molecule RemoveProton(Molecule acid, (Atom Atom, Atom Hydrogen) site)
        {
            if (site.Atom == null) return null;
            return Change(acid, null, new[] { (site.Atom, site.Hydrogen) }, new (Atom, Atom, Bond.BondType)[0], site.Atom, -1);
        }

        private static Molecule AddProton(Molecule conjugateBase, Atom atom)
        {
            if (atom == null) return null;
            var proton = new Atom(Element.Hydrogen);
            return Change(conjugateBase, proton, new (Atom, Atom)[0], new[] { (atom, proton, Bond.BondType.Single) }, atom, 1);
        }

        private static Molecule Change(Molecule molecule, Atom added, (Atom, Atom)[] broken, (Atom, Atom, Bond.BondType)[] made,
            Atom charged, float change)
        {
            var formulas = new List<Formula> { (Formula)molecule.GetFormula() };
            if (added != null) formulas.Add(Formula.CreateNewFormula(added));
            var replaced = new Dictionary<Atom, Atom> { { charged, new Atom(charged.GetElement(), charged.FormalCharge + change) } };
            foreach (var (_, hydrogen) in broken) replaced.Add(hydrogen, new Atom(Element.Hydrogen, 1));
            var parts = Formula.Rearrange(formulas, broken, made, replaced);
            //Note: a proton that leaves is a part of its own
            var formula = parts.First(part => part.GetAtoms().Any(atom => atom.GetElement() == Element.Carbon));
            return Molecule.Builder.Create(true).Structure(formula).Build();
        }

        private static bool IsHalogen(Atom atom)
        {
            return atom.GetElement() is Element.Fluorine or Element.Chlorine or Element.Bromine or Element.Iodine;
        }

        private static bool IsInAromaticRing(Molecule molecule, Atom atom)
        {
            return molecule.GetAtomsInGroup(MoleculeGroup.Aromatic).Any(ring => ((AromaticFunctionalGroup)ring).Atoms.Contains(atom));
        }

        private static IEnumerable<Atom> GetNeighbors(Molecule molecule, Atom atom)
        {
            return ((Formula)molecule.GetFormula()).GetAtomBonds(atom).Select(bond => bond.GetDestinationAtom());
        }
    }
}
