using System;
using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.chemlab.engine.api;
using com.ethnicthv.chemlab.engine.api.element;
using com.ethnicthv.chemlab.engine.formula;
using com.ethnicthv.chemlab.engine.molecule;

namespace com.ethnicthv.chemlab.engine.reaction
{
    public enum RedoxWay
    {
        Both,
        OnlyTakes,
        OnlyGives
    }

    /// <summary>
    /// Two substances that become each other when they take or give electrons, as Cu2+ and Cu. Only the substances have to
    /// be known: the rest of the half-reaction and its potential are calculated.
    /// </summary>
    public sealed class RedoxCouple
    {
        // In kJ for a mole of electrons and a volt
        public const double Faraday = 96.485;

        // Metals below it take the oxygen of water instead of the place of another metal
        private const double WaterMetalPotential = -2.5;

        public static readonly RedoxCouple Hydrogen = Balance(Molecules.Proton, Molecules.Hydrogen);

        /// <summary> Water that becomes hydrogen, without an acid </summary>
        public static readonly RedoxCouple Water = new(Molecules.Water, Molecules.Hydrogen, 2,
            new[] { (Molecules.Water, 2) }, new[] { (Molecules.Hydrogen, 1), (Molecules.Hydroxide, 2) });

        public static readonly IReadOnlyList<RedoxCouple> All = new[]
        {
            Hydrogen, Water, Balance(Molecules.Bromine, Molecules.Bromide), Balance(Molecules.Chlorine, Molecules.Chloride, 300),
            Balance(Molecules.HypochlorousAcid, Molecules.Chloride, 30), Balance(Molecules.Iodine, Molecules.Iodide),
            Balance(Molecules.Tetrathionate, Molecules.Thiosulfate),
            //Note: slow with most ions, the fast ones are in RedoxReactions
            Balance(Molecules.Permanganate, Molecules.ManganeseIon, 0.001), Balance(Molecules.Dichromate, Molecules.ChromiumIon, 0.001),
            Balance(Molecules.Nitrate, Molecules.NitricOxide, 0.01),
            //Note: nitrous acid takes and gives electrons. With itself it is in NitrogenOxideReactions
            Balance(Molecules.NitrousAcid, Molecules.NitricOxide, 0.01, way: RedoxWay.OnlyTakes),
            Balance(Molecules.Nitrate, Molecules.NitrousAcid, way: RedoxWay.OnlyGives),
            Balance(Molecules.Nitrate, Molecules.Nitrite, way: RedoxWay.OnlyGives),
            //Note: only the molecules that did not lose their proton give this gas, and there are many of them only in a
            //concentrated acid. The two gases are the same at about 6 moles for a liter
            Balance(Molecules.NitricAcid, Molecules.NitrogenDioxide, 0.024, 2),
            //Note: the same for this one, which is very slow when it is cold
            new RedoxCouple(Molecules.SulfuricAcid, Molecules.SulfurDioxide, 2, new[] { (Molecules.SulfuricAcid, 2) },
                new[] { (Molecules.SulfurDioxide, 1), (Molecules.Sulfate, 1), (Molecules.Water, 2) }, 1E-7, 1, 80),
            new RedoxCouple(Molecules.HydrogenPeroxide, Molecules.Water, 2,
                new[] { (Molecules.HydrogenPeroxide, 1), (Molecules.Proton, 2) }, new[] { (Molecules.Water, 2) }, 0.001, 1, 56,
                RedoxWay.OnlyTakes),
            new RedoxCouple(Molecules.Oxygen, Molecules.HydrogenPeroxide, 2,
                new[] { (Molecules.Oxygen, 1), (Molecules.Proton, 2) }, new[] { (Molecules.HydrogenPeroxide, 1) }, 0.001, 1, 50,
                RedoxWay.OnlyGives),
            Balance(Molecules.ManganeseDioxide, Molecules.ManganeseIon, 0.001, activationEnergy: 60),
            Balance(Molecules.Sulfate, Molecules.Hydrogensulfite, way: RedoxWay.OnlyGives),
            Balance(Molecules.Sulfate, Molecules.Sulfite, way: RedoxWay.OnlyGives),
            Balance(Molecules.Sulfur, Molecules.HydrogenSulfide, way: RedoxWay.OnlyGives),
            Balance(Molecules.SulfurDioxide, Molecules.Sulfur, way: RedoxWay.OnlyTakes)
        }.Concat(FindMetals()).Append(CreateInBase("Zn", Molecules.Zincate)).Append(CreateInBase("Al", Molecules.Aluminate)).ToList();

        /// <summary> The one that takes the electrons </summary>
        public readonly Molecule Oxidized;

        public readonly Molecule Reduced;
        public readonly int Electrons;

        /// <summary> In volts, compared to the one of hydrogen. The higher one of two couples takes the electrons </summary>
        public readonly double Potential;

        /// <summary> Chosen, compared to the other couples </summary>
        public readonly double Speed;

        /// <summary> How much the speed depends on the concentration of the oxidized one </summary>
        public readonly double Order;

        /// <summary> In kJ for a mole </summary>
        public readonly double ActivationEnergy;

        /// <summary> Some would need far more energy than there is to go the other way, or a catalyst </summary>
        public readonly RedoxWay Way;

        // Everything on each side of the half-reaction, except the electrons
        private readonly (Molecule Molecule, int Count)[] _oxidizedSide;
        private readonly (Molecule Molecule, int Count)[] _reducedSide;

        private RedoxCouple(Molecule oxidized, Molecule reduced, int electrons, (Molecule, int)[] oxidizedSide,
            (Molecule, int)[] reducedSide, double speed = 1, double order = 1, double activationEnergy = 40,
            RedoxWay way = RedoxWay.Both)
        {
            Oxidized = oxidized;
            Reduced = reduced;
            Electrons = electrons;
            _oxidizedSide = oxidizedSide;
            _reducedSide = reducedSide;
            Speed = speed;
            Order = order;
            ActivationEnergy = activationEnergy;
            Way = way;

            var energy = ReactionEnergy.Find(oxidizedSide, reducedSide) ??
                         throw new ArgumentException("The energy of " + oxidized.GetFullID() + " is not known");
            Potential = -energy.Gibbs / (electrons * Faraday);
        }

        /// <summary> Everything that takes the electrons, with the protons </summary>
        internal (Molecule Molecule, int Count)[] OxidizedSide => _oxidizedSide;

        internal (Molecule Molecule, int Count)[] ReducedSide => _reducedSide;

        /// <summary> The reduced one leaves the water, before it could give its electrons back </summary>
        public bool GivesGas => Way != RedoxWay.OnlyGives && Reduced.GetBoilingPoint() < ReactionEnergy.StandardTemperature;

        /// <summary> A metal that reacts with water before anything that is dissolved in it </summary>
        public bool IsWaterMetal => Reduced.IsMetal && Potential < WaterMetalPotential;

        /// <summary> A metal that becomes a complex with the hydroxide of a strong base, and takes it from the water </summary>
        public bool NeedsBase => Oxidized == Molecules.Zincate || Oxidized == Molecules.Aluminate;

        /// <summary> A metal that a cold concentrated acid covers with a layer of oxide </summary>
        public bool IsPassiveMetal => Reduced.IsMetal && Reduced.GetAtoms()[0].GetElement() is
            Element.Iron or Element.Aluminum or Element.Chromium or Element.Nickel or Element.Cobalt;

        /// <summary>
        /// Add water, protons and electrons until both sides have the same atoms and charge.
        /// </summary>
        internal static RedoxCouple Balance(Molecule oxidized, Molecule reduced, double speed = 1, double order = 1,
            double activationEnergy = 40, RedoxWay way = RedoxWay.Both)
        {
            var (atoms, reducedAtoms) = (oxidized.GetMolecularFormula(), reduced.GetMolecularFormula());
            var main = atoms.Keys.Where(element => element is not (Element.Oxygen or Element.Hydrogen))
                .DefaultIfEmpty(Element.Hydrogen).First();
            var divisor = GetCommonDivisor(atoms[main], reducedAtoms[main]);
            var (count, reducedCount) = (reducedAtoms[main] / divisor, atoms[main] / divisor);

            var water = count * atoms.GetValueOrDefault(Element.Oxygen) -
                        reducedCount * reducedAtoms.GetValueOrDefault(Element.Oxygen);
            var protons = reducedCount * reducedAtoms.GetValueOrDefault(Element.Hydrogen) + 2 * water -
                          count * atoms.GetValueOrDefault(Element.Hydrogen);
            var electrons = count * oxidized.GetCharge() + protons - reducedCount * reduced.GetCharge();

            return new RedoxCouple(oxidized, reduced, electrons,
                new[] { (oxidized, count), (Molecules.Proton, protons) }.Where(entry => entry.Item2 > 0).ToArray(),
                new[] { (reduced, reducedCount), (Molecules.Water, water) }.Where(entry => entry.Item2 > 0).ToArray(), speed, order,
                activationEnergy, way);
        }

        private static RedoxCouple CreateInBase(string symbol, Molecule complex)
        {
            var metal = Read(Formula.Deserialize("linear:" + symbol));
            var hydroxides = complex.GetMolecularFormula()[Element.Oxygen];
            return new RedoxCouple(complex, metal, hydroxides + complex.GetCharge(), new[] { (complex, 1) },
                new[] { (metal, 1), (Molecules.Hydroxide, hydroxides) });
        }

        /// <summary>
        /// Every metal with its ions of a known energy, one step at a time: Fe and Fe2+, then Fe2+ and Fe3+.
        /// </summary>
        private static IEnumerable<RedoxCouple> FindMetals()
        {
            foreach (Element element in Enum.GetValues(typeof(Element)))
            {
                if (element == Element.RGroup) continue;
                var property = ElementProperty.GetElementProperty(element);
                if (property.Group != ElementGroup.Metals) continue;

                Molecule previous = null;
                for (var charge = 1; charge <= 3; charge++)
                {
                    var formula = Formula.Deserialize("linear:" + property.Symbol + "^" + charge);
                    if (!FormationEnergies.Find(formula.Serialize()).Gibbs.HasValue) continue;
                    //Note: in water, this ion becomes copper and the other ion at once, so it is left out
                    if (element == Element.Copper && charge == 1) continue;

                    previous ??= Read(Formula.Deserialize("linear:" + property.Symbol));
                    var ion = Read(formula);
                    yield return Balance(ion, previous);
                    previous = ion;
                }
            }
        }

        private static Molecule Read(Formula formula)
        {
            return Molecule.Builder.Create(true).Structure(formula).Build();
        }

        /// <summary>
        /// The whole reaction of this couple, which takes the electrons, with another one that gives them.
        /// </summary>
        public (List<(Molecule Molecule, int Count)> Reactants, List<(Molecule Molecule, int Count)> Products) Join(
            RedoxCouple giver)
        {
            var divisor = GetCommonDivisor(Electrons, giver.Electrons);
            var (times, giverTimes) = (giver.Electrons / divisor, Electrons / divisor);

            //Note: what is on both sides does not take part, so it is only on the side that has more
            var balance = new Dictionary<Molecule, int>();
            Add(giver._reducedSide, -giverTimes);
            Add(_oxidizedSide, -times);
            Add(giver._oxidizedSide, giverTimes);
            Add(_reducedSide, times);

            var common = balance.Values.Where(count => count != 0).Aggregate(0, (all, count) => GetCommonDivisor(Math.Abs(count), all));
            return (balance.Where(entry => entry.Value < 0).Select(entry => (entry.Key, -entry.Value / common)).ToList(),
                balance.Where(entry => entry.Value > 0).Select(entry => (entry.Key, entry.Value / common)).ToList());

            void Add((Molecule Molecule, int Count)[] side, int sign)
            {
                foreach (var (molecule, count) in side)
                {
                    balance[molecule] = balance.GetValueOrDefault(molecule) + sign * count;
                }
            }
        }

        private static int GetCommonDivisor(int first, int second)
        {
            return second == 0 ? first : GetCommonDivisor(second, first % second);
        }
    }
}
