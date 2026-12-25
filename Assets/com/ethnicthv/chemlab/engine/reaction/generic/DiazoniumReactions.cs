using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.chemlab.engine.api;
using com.ethnicthv.chemlab.engine.api.atom;
using com.ethnicthv.chemlab.engine.api.element;
using com.ethnicthv.chemlab.engine.api.molecule.group;
using com.ethnicthv.chemlab.engine.api.reaction;
using com.ethnicthv.chemlab.engine.formula;
using com.ethnicthv.chemlab.engine.molecule;
using com.ethnicthv.chemlab.engine.molecule.group.functional;

namespace com.ethnicthv.chemlab.engine.reaction.generic
{
    /// <summary>
    /// Nitrous acid makes diazonium ions of the primary amines of benzene rings. Water slowly takes their nitrogen and leaves a
    /// phenol, so they only last in the cold. With the ion of a phenol, or with a tertiary amine of a ring, they make azo dyes.
    /// </summary>
    /// <remarks>
    /// Left out: amines without a ring, primary and secondary amines that take the diazonium ion with their nitrogen, and the ions
    /// that a strong base makes of it.
    /// </remarks>
    public sealed class DiazoniumReactions : OrganicReaction
    {
        // For a mole of the amine without a proton, nitrous acid and protons in a liter. Published for aniline in a review of Williams:
        // https://www.researchgate.net/publication/285931196_Nitrosation_Reactions_and_the_Chemistry_of_Nitric_Oxide
        private const double AmineRate = 4600;

        // The same with a mole of chloride or bromide, which makes nitrosyl chloride or bromide. It is their constant, 1.1E-3 and 5.1E-2,
        // from https://etheses.durham.ac.uk/id/eprint/7030/1/7030_4212.PDF, times their rate with amines as basic as aniline, from
        // https://pubs.rsc.org/en/content/articlelanding/1979/p2/p29790000018. Others are slower, but the same is taken for them
        private const double WithChloride = 1.1E-3 * 4.5E9;
        private const double WithBromide = 5.1E-2 * 4.5E9;

        // Published for benzenediazonium: https://pubs.rsc.org/en/content/articlehtml/2022/cc/d1cc06982a, and the energy is 28.168 kcal:
        // https://koreascience.kr/article/JAKO197513464501511.pdf. The same is taken for other rings
        private const double WaterRate = 3.19E-5;
        private const double WaterEnergy = 117.9;

        // Estimated: the dyes are there as soon as the solutions are mixed, only an amine takes some minutes
        private const double PhenolateRate = 1E3;
        private const double NaphtholateRate = 1E5;
        private const double TertiaryAmineRate = 1;

        // Estimated, in kJ for a mole
        private const double AmineEnergy = 60;
        private const double HalideEnergy = 30;
        private const double CouplingEnergy = 50;
        private const double AmineHeat = -100;
        private const double WaterHeat = -160;
        private const double CouplingHeat = -100;

        protected override IEnumerable<(Molecule Molecule, Molecule Reagent)> FindPairs(ReactionContext context)
        {
            if (context.ContainsMolecule(Molecules.NitrousAcid))
            {
                var helpers = new[] { Molecules.NitrousAcid, Molecules.Chloride, Molecules.Bromide }.Where(context.ContainsMolecule).ToList();
                foreach (var ring in GetMembers(context, MoleculeGroup.Aromatic))
                {
                    foreach (var helper in helpers) yield return (ring, helper);
                }
            }

            foreach (var diazonium in GetMembers(context, MoleculeGroup.Diazonium))
            {
                if (context.ContainsMolecule(Molecules.Water)) yield return (diazonium, Molecules.Water);
                foreach (var ring in GetMembers(context, MoleculeGroup.Aromatic)) yield return (diazonium, ring);
            }
        }

        protected override IEnumerable<ReactingReaction> Create(Molecule molecule, Molecule reagent)
        {
            if (reagent == Molecules.NitrousAcid) return CreateDiazonium(molecule, null, AmineRate, AmineEnergy);
            if (reagent == Molecules.Chloride) return CreateDiazonium(molecule, reagent, WithChloride, HalideEnergy);
            if (reagent == Molecules.Bromide) return CreateDiazonium(molecule, reagent, WithBromide, HalideEnergy);
            var group = (DiazoniumFunctionalGroup)molecule.GetAtomsInGroup(MoleculeGroup.Diazonium).First();
            return reagent == Molecules.Water ? CreatePhenol(molecule, group) : CreateDye(molecule, group, reagent);
        }

        private static IEnumerable<ReactingReaction> CreateDiazonium(Molecule molecule, Molecule helper, double rate, double energy)
        {
            //Note: an acid leaves only a trace of the amine itself, so what it takes the proton of is counted instead. It is the same rate
            var pair = OrganicAcids.FindPair(molecule);
            var isIon = pair != null && pair.Base.GetAtomsInGroup(MoleculeGroup.Amine).Count > molecule.GetAtomsInGroup(MoleculeGroup.Amine).Count;
            if (!isIon && OrganicAcids.FindPairOfBase(molecule) != null) yield break;

            var amine = isIon ? pair.Base : molecule;
            foreach (var group in amine.GetAtomsInGroup(MoleculeGroup.Amine).Cast<AmineFunctionalGroup>())
            {
                var neighbors = GetNeighbors(amine, group.Nitrogen).ToList();
                if (group.HydrogenCount != 2 || !neighbors.Any(atom => IsInAromaticRing(amine, atom))) continue;

                var added = new Atom(Element.Nitrogen);
                var hydrogens = neighbors.Where(atom => atom.GetElement() == Element.Hydrogen).ToList();
                var product = Change(amine, Formula.CreateNewFormula(added), hydrogens.Select(hydrogen => (group.Nitrogen, hydrogen)),
                    new[] { (group.Nitrogen, added, Bond.BondType.Triple) }, hydrogens, (group.Nitrogen, 1));
                var products = new[] { product, Molecules.Water, Molecules.Water };
                yield return isIon
                    ? Build("diazotization", new[] { molecule, Molecules.NitrousAcid }, products, helper,
                        rate * pair.GetConstant(ReactionEnergy.StandardTemperature), energy + pair.Enthalpy, AmineHeat + pair.Enthalpy)
                    : Build("diazotization", new[] { molecule, Molecules.NitrousAcid, Molecules.Proton }, products, helper, rate, energy, AmineHeat);
            }
        }

        private static IEnumerable<ReactingReaction> CreatePhenol(Molecule diazonium, DiazoniumFunctionalGroup group)
        {
            var water = (Formula)Molecules.Water.GetFormula();
            var oxygen = water.GetAtoms().First(atom => atom.GetElement() == Element.Oxygen);
            var hydrogen = water.GetAtoms().First(atom => atom.GetElement() == Element.Hydrogen);
            var product = Change(diazonium, water, new[] { (group.Carbon, group.Nitrogen), (oxygen, hydrogen) },
                new[] { (group.Carbon, oxygen, Bond.BondType.Single) }, new[] { hydrogen }, (group.Nitrogen, 0));
            yield return Build("diazonium_hydrolysis", new[] { diazonium, Molecules.Water },
                new[] { product, Molecules.Proton, Molecules.Nitrogen }, null, WaterRate / PureWater, WaterEnergy, WaterHeat);
        }

        private static IEnumerable<ReactingReaction> CreateDye(Molecule diazonium, DiazoniumFunctionalGroup group, Molecule partner)
        {
            //Note: a dye would take another one far slower
            if (partner == diazonium || partner.IsDye || partner.GetAtomsInGroup(MoleculeGroup.Diazonium).Count > 0) yield break;
            if (diazonium.GetAtoms().Count + partner.GetAtoms().Count >= 99 || FindSite(partner) is not { } site) yield break;

            var (carbon, hydrogen, donor, isFused) = site;
            var isPhenol = donor.GetElement() == Element.Oxygen;
            var broken = new[] { (carbon, hydrogen), (group.Nitrogen, group.OuterNitrogen) };
            var made = new List<(Atom, Atom, Bond.BondType)>
            {
                (group.Nitrogen, group.OuterNitrogen, Bond.BondType.Double), (group.OuterNitrogen, carbon, Bond.BondType.Single)
            };
            if (isPhenol) made.Add((donor, hydrogen, Bond.BondType.Single));

            var charges = new List<(Atom, float)> { (group.Nitrogen, 0) };
            if (isPhenol) charges.Add((donor, 0));
            var product = Change(diazonium, (Formula)partner.GetFormula(), broken, made,
                isPhenol ? new Atom[0] : new[] { hydrogen }, charges.ToArray());

            yield return Build("azo_coupling", new[] { diazonium, partner }, isPhenol ? new[] { product } : new[] { product, Molecules.Proton },
                null, !isPhenol ? TertiaryAmineRate : isFused ? NaphtholateRate : PhenolateRate, CouplingEnergy, CouplingHeat);
        }

        /// <summary>
        /// The carbon that takes the diazonium ion: opposite of the O- or NR2, or else next to it. In naphthalene, this is the one at
        /// the other ring.
        /// </summary>
        private static (Atom Carbon, Atom Hydrogen, Atom Donor, bool IsFused)? FindSite(Molecule partner)
        {
            var rings = partner.GetAtomsInGroup(MoleculeGroup.Aromatic).Cast<AromaticFunctionalGroup>().Select(ring => ring.Atoms).ToList();
            var amines = partner.GetAtomsInGroup(MoleculeGroup.Amine).Cast<AmineFunctionalGroup>()
                .Where(amine => amine.HydrogenCount == 0).Select(amine => amine.Nitrogen).ToList();
            foreach (var ring in rings.Where(ring => ring.Count == 6 && ring.All(atom => atom.GetElement() == Element.Carbon)))
            {
                for (var i = 0; i < 6; i++)
                {
                    var donor = GetNeighbors(partner, ring[i]).FirstOrDefault(atom => !ring.Contains(atom) &&
                        (atom.GetElement() == Element.Oxygen && atom.FormalCharge < 0 || amines.Contains(atom)));
                    if (donor == null) continue;

                    var isFused = ring.Any(IsShared);
                    var carbon = new[] { ring[(i + 3) % 6] }
                        .Concat(new[] { (i + 1) % 6, (i + 5) % 6 }.OrderByDescending(next => IsShared(ring[(2 * next - i + 6) % 6]))
                            .Select(next => ring[next]))
                        .FirstOrDefault(atom => FindHydrogen(atom) != null);
                    if (carbon != null) return (carbon, FindHydrogen(carbon), donor, isFused);
                }
            }

            return null;

            bool IsShared(Atom atom) => rings.Count(ring => ring.Contains(atom)) > 1;
            Atom FindHydrogen(Atom atom) => GetNeighbors(partner, atom).FirstOrDefault(other => other.IsNeutralHydrogen());
        }

        /// <param name="lost"> The hydrogens that leave </param>
        /// <param name="charged"> Atoms with the charge that they get </param>
        /// <returns> The part with the carbon </returns>
        private static Molecule Change(Molecule molecule, Formula other, IEnumerable<(Atom, Atom)> broken,
            IEnumerable<(Atom, Atom, Bond.BondType)> made, IEnumerable<Atom> lost, params (Atom Atom, float Charge)[] charged)
        {
            var replaced = charged.ToDictionary(entry => entry.Atom, entry => new Atom(entry.Atom.GetElement(), entry.Charge));
            foreach (var hydrogen in lost) replaced.Add(hydrogen, new Atom(Element.Hydrogen, 1));
            var parts = Formula.Rearrange(new[] { (Formula)molecule.GetFormula(), other }, broken, made, replaced);
            return Molecule.Builder.Create(true)
                .Structure(parts.First(part => part.GetAtoms().Any(atom => atom.GetElement() == Element.Carbon))).Build();
        }

        private static bool IsInAromaticRing(Molecule molecule, Atom atom)
        {
            return molecule.GetAtomsInGroup(MoleculeGroup.Aromatic).Any(ring => ((AromaticFunctionalGroup)ring).Atoms.Contains(atom));
        }
    }
}
