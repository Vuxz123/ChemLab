using System;
using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.chemlab.engine.api.element;
using com.ethnicthv.chemlab.engine.mixture;
using com.ethnicthv.chemlab.engine.molecule;
using com.ethnicthv.chemlab.engine.reaction;

namespace com.ethnicthv.chemlab.engine.equation
{
    /// <summary>
    /// Writes what happens in a vessel as the equations of a textbook. The simulation knows only ions, so the ones that do
    /// not take part are added again: Zn + 2H+ becomes Zn + 2HCl in hydrochloric acid. New reactions need nothing here.
    /// </summary>
    public static class EquationWriter
    {
        // Less than that cannot be seen, in moles for a second. In a liquid it is for a liter
        private const double SmallestSpeed = 1E-7;
        private const double SmallestDrySpeed = 1E-7;

        // Compared to the fastest reaction
        private const double SmallestPart = 0.08;

        // In moles for a liter. Less soluble salts are not in the water with both of their ions
        private const double MinSolubility = 0.01;

        // In kelvins, only then it is worth to say that it is hot
        private const double HotTemperature = 333;

        // In moles for a liter, more soluble gases stay in the water
        private const double MaxGasSolubility = 2;

        private const string Heat = "t°";
        private static readonly string Ammonia = TextbookFormula.Write(Molecules.Ammonia);
        private static readonly string AmmoniumHydroxide = TextbookFormula.Write(Molecules.Ammonium, 1, Molecules.Hydroxide, 1);

        /// <param name="mixture"> What is in the vessel now </param>
        /// <returns> The fastest one first </returns>
        public static List<ReactionEquation> Write(ReactionJournal journal, Mixture mixture)
        {
            return Write(journal, mixture, mixture.GetTemperature(), SmallestSpeed);
        }

        /// <summary>
        /// The reactions of dry solids, they are always hot.
        /// </summary>
        public static List<ReactionEquation> WriteDry(ReactionJournal journal, double temperature)
        {
            return Write(journal, null, Math.Max(temperature, HotTemperature), SmallestDrySpeed);
        }

        private static List<ReactionEquation> Write(ReactionJournal journal, Mixture mixture, double temperature, double smallestSpeed)
        {
            var steps = journal.GetSteps();
            if (!steps.Any(step => Math.Abs(step.Moles) >= smallestSpeed)) return new List<ReactionEquation>();

            //Note: iron(III) and aluminum hold the hydroxide that a base like carbonate makes, until it becomes a solid
            var isHeld = mixture != null && mixture.GetMixtureComposition().Any(entry => entry.Value > 0 && AcidFamily.IsHeldIon(entry.Key));

            //Note: with zinc in sulfuric acid, both of its ions give the same equation
            var overall = OverallReactions.Find(steps);
            if (isHeld)
            {
                //Note: without a strong base, the solid is not made of free hydroxide either
                var isWeak = overall.Any(step => step.Change.GetValueOrDefault(Molecules.Hydroxide) > 0 && step.Change.Count > 3);
                overall = overall.Where(step => step.Change.GetValueOrDefault(Molecules.Hydroxide) is var made && made <= 0 && !(isWeak && made < 0)).ToList();
            }

            var equations = overall.Select(step => Create(step, mixture, temperature))
                .Where(equation => equation != null).GroupBy(equation => equation.Plain)
                .Select(same => (Equation: same.OrderByDescending(equation => equation.Speed).First(), Speed: same.Sum(equation => equation.Speed)))
                .OrderByDescending(entry => entry.Speed).ToList();
            return equations.Where(entry => entry.Speed >= Math.Max(smallestSpeed, SmallestPart * equations[0].Speed))
                .Select(entry => entry.Equation).ToList();
        }

        /// <summary> One substance of an equation </summary>
        private class Term
        {
            public string Formula;
            public int Count;
            public int Charge;
            public Kind Kind;
            public string Arrow = "";

            public string Plain => (Count > 1 ? Count.ToString() : "") + Formula + GetCharge() + Arrow;

            public string Rich => (Count > 1 ? Count.ToString() : "") + TextbookFormula.Format(Formula) +
                                  (Charge == 0 ? "" : "<sup>" + GetCharge() + "</sup>") + Arrow;

            private string GetCharge()
            {
                if (Charge == 0) return "";
                return (Math.Abs(Charge) > 1 ? Math.Abs(Charge).ToString() : "") + (Charge > 0 ? "+" : "-");
            }
        }

        private enum Kind
        {
            Metal,
            Solid,
            Colloid,
            Salt,
            OrganicSalt,
            Organic,
            Base,
            Acid,
            Other,
            Gas,
            Water
        }

        //Note: the substance that is added to the others comes first, and what leaves comes last
        private static readonly Kind[] ReactantOrder =
            { Kind.Metal, Kind.Gas, Kind.Organic, Kind.Solid, Kind.Colloid, Kind.OrganicSalt, Kind.Salt, Kind.Base, Kind.Other, Kind.Acid, Kind.Water };

        //Note: H+ + OH-, but Ag+ + Cl-
        private static readonly Kind[] IonOrder =
            { Kind.Metal, Kind.Gas, Kind.Organic, Kind.Solid, Kind.Colloid, Kind.Acid, Kind.OrganicSalt, Kind.Salt, Kind.Base, Kind.Other, Kind.Water };

        private static readonly Kind[] ProductOrder =
            { Kind.Solid, Kind.Colloid, Kind.OrganicSalt, Kind.Organic, Kind.Salt, Kind.Base, Kind.Acid, Kind.Metal, Kind.Other, Kind.Gas, Kind.Water };

        private static ReactionEquation Create(ReactionStep step, Mixture mixture, double temperature)
        {
            var reactants = step.Change.Where(entry => entry.Value < 0).ToDictionary(entry => entry.Key, entry => -entry.Value);
            var products = step.Change.Where(entry => entry.Value > 0).ToDictionary(entry => entry.Key, entry => entry.Value);
            var ionic = (Reactants: CreateTerms(reactants, temperature), Products: CreateTerms(products, temperature));
            if (step.Change.Keys.Any(molecule => molecule.IsIon()))
            {
                var whole = JoinIons(reactants, products, mixture, temperature);
                if (whole is not { } sides) return null;
                Cancel(sides.Reactants, sides.Products);
                //Note: a salt that only dissolves is the same on both sides
                if (sides.Reactants.Count == 0 || sides.Products.Count == 0) return null;
                //Note: there is no such substance, it is only ammonia in water
                if (sides.Products.Any(term => term.Formula == AmmoniumHydroxide)) return null;
                AddArrows(sides.Reactants, sides.Products, step.Change, temperature);
                AddArrows(ionic.Reactants, ionic.Products, step.Change, temperature);
                //Note: nobody writes the ions of the acid when it only changes an organic molecule
                var isOrganic = ionic.Reactants.Any(term => term.Kind == Kind.Organic) && products.Keys.All(molecule => !molecule.IsIon());
                return Create(sides, isOrganic ? null : ionic);
            }

            AddArrows(ionic.Reactants, ionic.Products, step.Change, temperature);
            return Create(ionic, null);

            ReactionEquation Create((List<Term>, List<Term>) sides, (List<Term>, List<Term>)? ions)
            {
                var (left, right) = (Sort(sides.Item1, ReactantOrder), Sort(sides.Item2, ProductOrder));
                var isHot = temperature >= HotTemperature;
                var conditions = step.Catalysts.Select(TextbookFormula.Write).Distinct().ToList();
                var plain = Join(left, term => term.Plain) + " → " + Join(right, term => term.Plain);
                (string, string)? ionicText = ions is not { } both ? null
                    : (Join(Sort(both.Item1, IonOrder), term => term.Rich), Join(Sort(both.Item2, ProductOrder), term => term.Rich));
                return new ReactionEquation(plain, Join(left, term => term.Rich), Join(right, term => term.Rich),
                    string.Join(", ", conditions.Select(TextbookFormula.Format).Concat(isHot ? new[] { Heat } : new string[0])),
                    ionicText, step.Moles);
            }
        }

        //Note: ammonia takes the acid of a salt as a base does
        private static List<Term> Sort(List<Term> terms, Kind[] order)
        {
            return terms.OrderBy(term => Array.IndexOf(order, term.Kind == Kind.Gas && term.Formula == Ammonia && order != ProductOrder ? Kind.Base : term.Kind)).ThenByDescending(term => Math.Sign(term.Charge)).ThenBy(term => term.Formula, StringComparer.Ordinal).ToList();
        }

        private static string Join(IEnumerable<Term> terms, Func<Term, string> write)
        {
            return string.Join(" + ", terms.Select(write));
        }

        private static List<Term> CreateTerms(Dictionary<Molecule, int> side, double temperature)
        {
            return side.Select(entry => new Term
            {
                Formula = TextbookFormula.Write(entry.Key), Count = entry.Value, Charge = entry.Key.GetCharge(),
                Kind = FindKind(entry.Key, temperature)
            }).ToList();
        }

        private static Kind GetSaltKind(Molecule ion)
        {
            return TextbookFormula.IsOrganic(ion) ? Kind.OrganicSalt : Kind.Salt;
        }

        private static Kind FindKind(Molecule molecule, double temperature)
        {
            if (molecule == Molecules.Water) return Kind.Water;
            if (molecule == Molecules.Proton) return Kind.Acid;
            if (molecule == Molecules.Hydroxide) return Kind.Base;
            if (molecule.IsIon()) return GetSaltKind(molecule);
            if (molecule.IsColloid) return Kind.Colloid;
            if (molecule.IsSolid()) return molecule.IsMetal ? Kind.Metal : Kind.Solid;
            if (molecule == Molecules.AceticAcid || molecule == Molecules.BenzoicAcid || molecule == Molecules.HypochlorousAcid ||
                molecule == Molecules.NitrousAcid) return Kind.Acid;
            if (molecule.GetMolecularFormula().ContainsKey(Element.Carbon) && molecule != Molecules.CarbonDioxide &&
                molecule != Molecules.CarbonMonoxide) return Kind.Organic;
            return molecule.GetBoilingPoint() < temperature ? Kind.Gas : Kind.Other;
        }

        /// <summary>
        /// Give each ion the partner that it had in the bottle, or in the water if it does not take part.
        /// </summary>
        /// <returns> null if there is no such partner </returns>
        private static (List<Term> Reactants, List<Term> Products)? JoinIons(Dictionary<Molecule, int> reactants,
            Dictionary<Molecule, int> products, Mixture mixture, double temperature)
        {
            if (mixture == null) return null;

            // In charges, below 0 for negative ions
            var given = GetCharges(reactants);
            var left = new List<(Molecule Positive, Molecule Negative, int Charge)>();
            foreach (var ion in given.Keys.Where(StrongAcids.IsFromStrongAcid).ToList())
            {
                var charge = Math.Min(given.GetValueOrDefault(Molecules.Proton), -given[ion]);
                if (charge <= 0) continue;
                left.Add((Molecules.Proton, ion, charge));
                given[Molecules.Proton] -= charge;
                given[ion] += charge;
            }

            var made = GetCharges(products);
            foreach (var (ion, charge) in given.Where(entry => entry.Value != 0))
            {
                var partner = FindPartner(ion, mixture);
                if (partner == null) return null;
                left.Add(charge > 0 ? (ion, partner, charge) : (partner, ion, -charge));
                made[partner] = made.GetValueOrDefault(partner) - charge;
            }

            var right = Pair(made);
            if (right == null) return null;

            var factor = left.Concat(right).Aggregate(1, (all, pair) =>
            {
                var whole = GetWhole(pair.Positive, pair.Negative);
                return Fractions.GetMultiple(all, whole / Fractions.GetDivisor(whole, pair.Charge));
            });
            return (Combine(reactants, left), Combine(products, right));

            List<Term> Combine(Dictionary<Molecule, int> side, List<(Molecule Positive, Molecule Negative, int Charge)> pairs)
            {
                var terms = CreateTerms(side.Where(entry => !entry.Key.IsIon())
                    .ToDictionary(entry => entry.Key, entry => entry.Value * factor), temperature);
                foreach (var (positive, negative, charge) in pairs)
                {
                    var whole = GetWhole(positive, negative);
                    terms.Add(new Term
                    {
                        Formula = TextbookFormula.Write(positive, whole / positive.GetCharge(), negative, -whole / negative.GetCharge()),
                        Count = charge * factor / whole,
                        Kind = positive == Molecules.Proton ? Kind.Acid : IsInsoluble(positive, negative) ? Kind.Solid :
                            negative == Molecules.Hydroxide ? Kind.Base : GetSaltKind(negative)
                    });
                }

                return terms.GroupBy(term => term.Formula).Select(same =>
                {
                    same.First().Count = same.Sum(term => term.Count);
                    return same.First();
                }).ToList();
            }
        }

        private static int GetWhole(Molecule positive, Molecule negative)
        {
            return Fractions.GetMultiple(positive.GetCharge(), negative.GetCharge());
        }

        private static Dictionary<Molecule, int> GetCharges(Dictionary<Molecule, int> side)
        {
            return side.Where(entry => entry.Key.IsIon()).ToDictionary(entry => entry.Key, entry => entry.Value * entry.Key.GetCharge());
        }

        /// <summary>
        /// Find the ion that is there the most and that can be in the same water.
        /// </summary>
        private static Molecule FindPartner(Molecule ion, Mixture mixture)
        {
            var moles = new Dictionary<Molecule, double>();
            foreach (var (molecule, amount) in mixture.GetMixtureComposition())
            {
                var (part, protons) = StrongAcids.Split(molecule);
                //Note: an equation has the metal ion itself, see ReactionJournal
                part = AcidFamily.FindMetal(part) ?? part;
                if (part.IsIon()) moles[part] = moles.GetValueOrDefault(part) + amount * Math.Abs(part.GetCharge());
                if (protons > 0) moles[Molecules.Proton] = moles.GetValueOrDefault(Molecules.Proton) + protons * amount;
            }

            return moles.Where(entry => entry.Value > 0 && entry.Key.GetCharge() * ion.GetCharge() < 0 && CanBeTogether(entry.Key))
                .OrderBy(entry => entry.Key == Molecules.Hydroxide && !IsOfStrongBase(ion))
                .ThenBy(entry => IsUnusual(ion, entry.Key) || IsUnusual(entry.Key, ion)).ThenByDescending(entry => entry.Value)
                .Select(entry => entry.Key).FirstOrDefault();

            bool CanBeTogether(Molecule other)
            {
                var (positive, negative) = ion.GetCharge() > 0 ? (ion, other) : (other, ion);
                if (positive == Molecules.Proton) return StrongAcids.IsFromStrongAcid(negative);
                if (positive == Molecules.Ammonium && negative == Molecules.Hydroxide) return false;
                return !IsInsoluble(positive, negative);
            }
        }

        //Note: these ions are only used as their salts of sodium and potassium
        private static bool IsUnusual(Molecule positive, Molecule negative)
        {
            //Note: they make a dye together, or are simply not kept as a salt
            if (TextbookFormula.IsOrganic(positive) && TextbookFormula.IsOrganic(negative)) return true;
            //Note: these react with each other, so nobody keeps them as one salt
            if (TextbookFormula.IsOrganic(positive) && (negative == Molecules.Iodide || negative == Molecules.Nitrite)) return true;
            //Note: these ions make a gas and a hydroxide together
            if (negative == Molecules.Hydrogencarbonate && positive.GetCharge() == 3) return true;
            return (negative == Molecules.Permanganate || negative == Molecules.Dichromate || negative == Molecules.Chromate ||
                    negative == Molecules.Thiosulfate) && positive != Molecules.SodiumIon && positive != Molecules.PotassiumIon;
        }

        private static bool IsInsoluble(Molecule positive, Molecule negative)
        {
            return SaltCatalog.Get(positive, negative) is not { } salt || salt.GetSolubility() < MinSolubility;
        }

        private static bool IsOfStrongBase(Molecule ion)
        {
            return ion.GetCharge() > 0 && ion != Molecules.Ammonium && ion.GetAtoms().Count == 1 &&
                   !IsInsoluble(ion, Molecules.Hydroxide);
        }

        /// <summary>
        /// Make salts and acids of all the ions of the products.
        /// </summary>
        private static List<(Molecule Positive, Molecule Negative, int Charge)> Pair(Dictionary<Molecule, int> charges)
        {
            var pairs = new List<(Molecule, Molecule, int)>();
            //Note: the acid can only be made of some of the ions, so it has to choose first
            foreach (var positive in charges.Keys.Where(ion => charges[ion] > 0).OrderByDescending(ion => ion == Molecules.Proton)
                         .ThenByDescending(ion => ion.GetCharge()).ToList())
            {
                while (charges[positive] > 0)
                {
                    var needed = charges[positive];
                    var negative = charges.Where(entry => entry.Value < 0)
                        .OrderByDescending(entry => positive == Molecules.Proton && StrongAcids.IsFromStrongAcid(entry.Key))
                        .ThenByDescending(entry => -entry.Value == needed).ThenBy(entry => entry.Value)
                        .Select(entry => entry.Key).FirstOrDefault();
                    if (negative == null) return null;
                    var charge = Math.Min(needed, -charges[negative]);
                    pairs.Add((positive, negative, charge));
                    charges[positive] -= charge;
                    charges[negative] += charge;
                }
            }

            return charges.Values.All(charge => charge == 0) ? pairs : null;
        }

        /// <summary>
        /// Take away what is on both sides, and divide the rest as far as possible.
        /// </summary>
        private static void Cancel(List<Term> reactants, List<Term> products)
        {
            foreach (var term in reactants)
            {
                var same = products.Find(other => other.Formula == term.Formula);
                if (same == null) continue;
                var count = Math.Min(term.Count, same.Count);
                term.Count -= count;
                same.Count -= count;
            }

            reactants.RemoveAll(term => term.Count == 0);
            products.RemoveAll(term => term.Count == 0);
            var all = reactants.Concat(products).ToList();
            var divisor = all.Aggregate(0, (current, term) => Fractions.GetDivisor(current, term.Count));
            foreach (var term in all) term.Count /= divisor;
        }

        /// <summary>
        /// Show what leaves as a gas and what falls to the bottom. As usual, only if the reactants have nothing of that kind.
        /// </summary>
        private static void AddArrows(List<Term> reactants, List<Term> products, IReadOnlyDictionary<Molecule, int> change,
            double temperature)
        {
            var hasGas = reactants.Any(term => term.Kind == Kind.Gas);
            var hasSolid = reactants.Any(term => term.Kind is Kind.Solid or Kind.Metal);
            foreach (var term in products)
            {
                if (term.Kind is Kind.Solid or Kind.Metal && !hasSolid) term.Arrow = "↓";
                if (term.Kind != Kind.Gas || hasGas) continue;
                var gas = change.Keys.First(molecule => TextbookFormula.Write(molecule) == term.Formula);
                if (IsLeaving(gas, temperature)) term.Arrow = "↑";
            }
        }

        private static bool IsLeaving(Molecule gas, double temperature)
        {
            return temperature >= HotTemperature || !gas.IsSolubleGas || gas.GetGasSolubility(ReactionEnergy.StandardTemperature) < MaxGasSolubility;
        }
    }
}
