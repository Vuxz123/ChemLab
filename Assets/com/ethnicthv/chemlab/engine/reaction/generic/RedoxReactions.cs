using System;
using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.chemlab.engine.api.reaction;
using com.ethnicthv.chemlab.engine.mixture;
using com.ethnicthv.chemlab.engine.molecule;
using com.ethnicthv.chemlab.engine.reaction;

namespace com.ethnicthv.chemlab.engine.reaction.generic
{
    /// <summary>
    /// Finds how the electrons of a Mixture can go from one substance to another, as when iron takes the place of copper.
    /// </summary>
    public sealed class RedoxReactions : IWaterReactionSource
    {
        // Chosen, for the ones without a metal. The others are in MetalSpeed
        private const double SlowestRate = 0.02;

        // In moles for a liter and a second at 25 degrees, and how much it depends on what gives the electrons. The one of iron
        // and iodide is published: https://pubs.rsc.org/en/Content/ArticleLanding/1972/DT/DT9720002229. The others are estimated:
        // the fast ones are over as soon as they are mixed, dichromate with iodide takes some minutes, and with chloride only
        // concentrated acid gives chlorine, which dichromate does not do when it is cold
        private const double Mixed = 1E5;
        private static readonly Dictionary<(Molecule Taker, Molecule Giver), KnownRate> KnownRates = new()
        {
            { (Molecules.Iron3Ion, Molecules.Iodide), new KnownRate(16, 2) },
            { (Molecules.Chlorine, Molecules.Iodide), new KnownRate(Mixed) }, { (Molecules.HypochlorousAcid, Molecules.Iodide), new KnownRate(Mixed) },
            { (Molecules.Bromine, Molecules.Iodide), new KnownRate(Mixed) }, { (Molecules.Permanganate, Molecules.Iodide), new KnownRate(1E3) },
            { (Molecules.Dichromate, Molecules.Iodide), new KnownRate(0.3) }, { (Molecules.SulfuricAcid, Molecules.Iodide), new KnownRate(1E-3) },
            { (Molecules.Permanganate, Molecules.Iron2Ion), new KnownRate(1E4) }, { (Molecules.Dichromate, Molecules.Iron2Ion), new KnownRate(1E4) },
            { (Molecules.Iodine, Molecules.Thiosulfate), new KnownRate(Mixed) }, { (Molecules.Bromine, Molecules.Thiosulfate), new KnownRate(Mixed) },
            { (Molecules.Chlorine, Molecules.Thiosulfate), new KnownRate(Mixed) }, { (Molecules.Permanganate, Molecules.Thiosulfate), new KnownRate(1E3) },
            { (Molecules.Iron3Ion, Molecules.Thiosulfate), new KnownRate(0.5) },
            { (Molecules.Permanganate, Molecules.Chloride), new KnownRate(1E-4) }, { (Molecules.Dichromate, Molecules.Chloride), new KnownRate(1E-8) },

            // Hydrogen peroxide with iron(II) is published: https://bionumbers.hms.harvard.edu/bionumber.aspx?id=105678, and the one
            // with iodide is from an exam of the University of Sydney, without a temperature:
            // https://scilearn.sydney.edu.au/firstyear/exams/chem1102/2013answers/2013-N-7.pdf. The acid is not in them. It makes
            // iodide faster in reality, but that part was not found. The next ones are estimated
            { (Molecules.HydrogenPeroxide, Molecules.Iron2Ion), new KnownRate(76, protonOrder: 0) },
            { (Molecules.HydrogenPeroxide, Molecules.Iodide), new KnownRate(0.0102, protonOrder: 0) },
            { (Molecules.HydrogenPeroxide, Molecules.Chloride), new KnownRate(2E-6) },
            { (Molecules.HydrogenPeroxide, Molecules.Bromide), new KnownRate(2E-4) },
            { (Molecules.HydrogenPeroxide, Molecules.Hydrogensulfite), new KnownRate(1E3) },
            { (Molecules.HydrogenPeroxide, Molecules.Sulfite), new KnownRate(1) },
            { (Molecules.HypochlorousAcid, Molecules.HydrogenPeroxide), new KnownRate(Mixed) },
            { (Molecules.Chlorine, Molecules.HydrogenPeroxide), new KnownRate(1E2) },
            { (Molecules.Permanganate, Molecules.HydrogenPeroxide), new KnownRate(1E2) },
            { (Molecules.Dichromate, Molecules.HydrogenPeroxide), new KnownRate(1) },
            { (Molecules.ManganeseDioxide, Molecules.HydrogenPeroxide), new KnownRate(1) },
            { (Molecules.Iron3Ion, Molecules.HydrogenPeroxide), new KnownRate(2E-3) },

            // Estimated: only hot and concentrated hydrochloric acid gives chlorine with manganese dioxide
            { (Molecules.Chlorine, Molecules.ManganeseIon), new KnownRate(1E-6) },
            { (Molecules.ManganeseDioxide, Molecules.Iodide), new KnownRate(0.1) },
            { (Molecules.ManganeseDioxide, Molecules.Iron2Ion), new KnownRate(1) },
            { (Molecules.ManganeseDioxide, Molecules.Hydrogensulfite), new KnownRate(1) },
            { (Molecules.ManganeseDioxide, Molecules.Sulfite), new KnownRate(1) },

            // Estimated: sulfite takes the color of these as soon as they are mixed
            { (Molecules.Chlorine, Molecules.Hydrogensulfite), new KnownRate(Mixed) }, { (Molecules.Chlorine, Molecules.Sulfite), new KnownRate(Mixed) },
            { (Molecules.HypochlorousAcid, Molecules.Hydrogensulfite), new KnownRate(Mixed) },
            { (Molecules.HypochlorousAcid, Molecules.Sulfite), new KnownRate(Mixed) },
            { (Molecules.Bromine, Molecules.Hydrogensulfite), new KnownRate(Mixed) }, { (Molecules.Bromine, Molecules.Sulfite), new KnownRate(Mixed) },
            { (Molecules.Iodine, Molecules.Hydrogensulfite), new KnownRate(Mixed) }, { (Molecules.Iodine, Molecules.Sulfite), new KnownRate(Mixed) },
            { (Molecules.Permanganate, Molecules.Hydrogensulfite), new KnownRate(1E4) },
            { (Molecules.Dichromate, Molecules.Hydrogensulfite), new KnownRate(1E3) },

            // Estimated: hydrogen sulfide makes yellow sulfur with all of these within seconds, and slower with peroxide
            { (Molecules.Chlorine, Molecules.HydrogenSulfide), new KnownRate(1E3) }, { (Molecules.Bromine, Molecules.HydrogenSulfide), new KnownRate(1E3) },
            { (Molecules.Iodine, Molecules.HydrogenSulfide), new KnownRate(1E2) }, { (Molecules.HypochlorousAcid, Molecules.HydrogenSulfide), new KnownRate(1E3) },
            { (Molecules.Permanganate, Molecules.HydrogenSulfide), new KnownRate(1E3) }, { (Molecules.Dichromate, Molecules.HydrogenSulfide), new KnownRate(10) },
            { (Molecules.Iron3Ion, Molecules.HydrogenSulfide), new KnownRate(5) }, { (Molecules.SulfurDioxide, Molecules.HydrogenSulfide), new KnownRate(10) },
            { (Molecules.HydrogenPeroxide, Molecules.HydrogenSulfide), new KnownRate(0.1, protonOrder: 0) },

            // Estimated: slow in a thin acid, but with concentrated sulfuric acid it makes the brown ring within a minute
            { (Molecules.Nitrate, Molecules.Iron2Ion), new KnownRate(3E-4, protonOrder: 3) },

            // Published for nitrous acid with peroxide: https://hero.epa.gov/hero/index.cfm/reference/details/reference_id/1687268,
            // and for nitrite with hypochlorous acid at a pH of 7.2: https://pmc.ncbi.nlm.nih.gov/articles/PMC129398
            { (Molecules.HydrogenPeroxide, Molecules.NitrousAcid), new KnownRate(6.3E3, needsAcid: true) },
            { (Molecules.HypochlorousAcid, Molecules.Nitrite), new KnownRate(7.4E3) },

            // Estimated: iodide becomes brown at once in an acid, iron(II) within minutes, and permanganate loses its color while it is
            // dropped in. Nitrite does nothing with peroxide without an acid
            { (Molecules.NitrousAcid, Molecules.Iodide), new KnownRate(1E3) }, { (Molecules.NitrousAcid, Molecules.Iron2Ion), new KnownRate(0.01, protonOrder: 0) },
            { (Molecules.Permanganate, Molecules.NitrousAcid), new KnownRate(1E2) }, { (Molecules.Dichromate, Molecules.NitrousAcid), new KnownRate(1) },
            { (Molecules.Chlorine, Molecules.Nitrite), new KnownRate(1E4) }, { (Molecules.HydrogenPeroxide, Molecules.Nitrite), new KnownRate(1E-8) }
        };

        private readonly struct KnownRate
        {
            public readonly double Rate;
            public readonly double GiverOrder;
            public readonly double ProtonOrder;

            /// <summary> Protons make it faster, but it does not use them up </summary>
            public readonly bool NeedsAcid;

            public KnownRate(double rate, double giverOrder = 1, double protonOrder = 1, bool needsAcid = false)
            {
                NeedsAcid = needsAcid;
                Rate = rate;
                GiverOrder = giverOrder;
                ProtonOrder = protonOrder;
            }
        }

        // In moles for a liter. There are always some protons in water
        private const double LeastAcid = 1E-14;

        // There is nearly nothing left of the reactants, so it never goes back
        private const double CompleteConstant = 1E10;

        // How much slower a metal gives hydrogen, for a mole of something in a liter that takes it away
        private const double HydrogenInhibition = 50;

        // The layer of oxide that a concentrated acid makes on some metals. It is there with about this many moles of the
        // acid that kept its proton in a liter, and a hot acid dissolves it
        private const double PassiveConcentration = 5;
        private const double PassiveOrder = 6;
        private const double PassiveSlowing = 1E4;
        private const double PassiveEnergy = 200;

        // Larger ones make no difference, but are too large to calculate with
        private const double LargestConstant = 1E200;

        public IEnumerable<WaterReaction> FindReactions(WaterReactionContext context)
        {
            var (fluids, solids) = (context.Fluids, context.Solids);
            //Note: a Molecule that is not registered can be there as another object
            var novel = fluids.Concat(solids).Where(molecule => molecule.IsNovel())
                .GroupBy(molecule => molecule.GetFullID()).ToDictionary(same => same.Key, same => same.First());
            var couples = RedoxCouple.All.Where(couple => Has(couple.Oxidized) || Has(couple.Reduced)).ToList();

            return from taker in couples
                from giver in couples
                where taker.Potential > giver.Potential && CanReact(taker, giver)
                where CanGo(taker, giver) || CanGoBack(taker, giver)
                select Create(taker, giver, FindSame);

            Molecule FindSame(Molecule molecule)
            {
                return molecule.IsNovel() ? novel.GetValueOrDefault(molecule.GetFullID(), molecule) : molecule;
            }

            bool Has(Molecule molecule)
            {
                var same = FindSame(molecule);
                return fluids.Contains(same) || solids.Contains(same);
            }

            bool CanGo(RedoxCouple taker, RedoxCouple giver)
            {
                return Has(taker.Oxidized) && Has(giver.Reduced) && !giver.GivesGas;
            }

            bool CanGoBack(RedoxCouple taker, RedoxCouple giver)
            {
                if (!Has(taker.Reduced) || !Has(giver.Oxidized) || taker.GivesGas) return false;
                if (taker.Way == RedoxWay.OnlyTakes || giver.Way == RedoxWay.OnlyGives) return false;
                var (reactants, products) = taker.Join(giver);
                return GetConstant(ReactionEnergy.Find(reactants, products).Value, ReactionEnergy.StandardTemperature) < CompleteConstant;
            }
        }

        internal static bool CanReact(RedoxCouple taker, RedoxCouple giver)
        {
            //Note: a gas leaves the water before it can give its electrons back
            if (taker.GivesGas && giver.GivesGas) return false;
            //Note: and hydrogen would be too slow without a catalyst. It is the same for a metal with plain water, unless
            //it is a very active one
            if (giver.Reduced == Molecules.Hydrogen) return false;
            if (taker.Way == RedoxWay.OnlyGives || giver.Way == RedoxWay.OnlyTakes) return false;
            //Note: these would be far too slow with an ion of a metal that becomes the metal, or with an acid
            if (giver.Way == RedoxWay.OnlyGives && (taker.Reduced.IsMetal || taker.Reduced == Molecules.Hydrogen)) return false;
            //Note: thiosulfate holds these ions instead, and gives them no electrons
            if (giver.Reduced == Molecules.Thiosulfate && taker.Reduced.IsMetal) return false;
            //Note: sulfur dioxide does this with hydrogen sulfide, but not with metals
            if (taker.Reduced == Molecules.Sulfur && giver.Reduced != Molecules.HydrogenSulfide) return false;
            //Note: this one is in PeroxideReactions
            if (taker.Oxidized == giver.Reduced) return false;
            //Note: nitrate that makes itself is nitrous acid with itself, see NitrogenOxideReactions
            if (taker.Oxidized == giver.Oxidized) return false;
            //Note: two solids nearly do not touch
            if (taker.Oxidized.IsSolid() && giver.Reduced.IsSolid()) return false;
            //Note: this one is the reaction of chlorine with water, see ChlorineReaction
            if (taker.Reduced == giver.Reduced) return false;
            //Note: the reaction of sodium is registered on its own
            if (giver.Reduced == Molecules.Sodium) return false;
            //Note: lye dissolves the oxide of these, so that the water can take their electrons
            if (giver.NeedsBase) return taker == RedoxCouple.Water;
            if (taker.NeedsBase) return false;
            return giver.IsWaterMetal == (taker == RedoxCouple.Water);
        }

        private static WaterReaction Create(RedoxCouple taker, RedoxCouple giver, Func<Molecule, Molecule> findSame)
        {
            var (reactants, products) = taker.Join(giver);
            //Note: all the couples have a known energy
            var energy = ReactionEnergy.Find(reactants, products).Value;
            var equilibrium = new Equilibrium(Replace(reactants), Replace(products),
                temperature => GetConstant(energy, temperature), energy.Enthalpy);

            if (giver.Reduced.IsMetal)
            {
                var speed = MetalSpeed.Find(taker, giver);
                //Note: ions are counted themselves, as they decide how fast it is
                var counted = taker == RedoxCouple.Hydrogen || taker == RedoxCouple.Water ? giver.Reduced : taker.Oxidized;
                var slowing = GetSlowing(taker, giver);
                var hasToGetThere = counted == taker.Oxidized && !taker.GivesGas;
                var metal = findSame(giver.Reduced);
                return new WaterReaction(equilibrium, speed.Rate / reactants.First(entry => entry.Molecule == counted).Count,
                    speed.ActivationEnergy, molecule => molecule == taker.Oxidized ? speed.Order : 1,
                    hasToGetThere ? mixture => (slowing?.Invoke(mixture) ?? 1) / mixture.GetReach(metal) : slowing, true);
            }

            //Note: these are slow in a thin acid, also when another reaction makes them or iron(II) little by little
            var keepsTraces = taker.Oxidized == Molecules.Nitrate || taker.Oxidized == Molecules.NitrousAcid ||
                              giver.Reduced == Molecules.NitrousAcid || giver.Reduced == Molecules.Nitrite;
            if (KnownRates.TryGetValue((taker.Oxidized, giver.Reduced), out var known))
                return new WaterReaction(equilibrium, known.Rate, Math.Max(taker.ActivationEnergy, giver.ActivationEnergy),
                    molecule => molecule == giver.Reduced ? known.GiverOrder : molecule == Molecules.Proton ? known.ProtonOrder : 1,
                    known.NeedsAcid ? mixture => 1 / Math.Max(mixture.GetMoles(Molecules.Proton), LeastAcid) : null,
                    keepsTraces: keepsTraces);

            return new WaterReaction(equilibrium,
                SlowestRate * Math.Pow(10, taker.Potential - giver.Potential) * taker.Speed * giver.Speed,
                Math.Max(taker.ActivationEnergy, giver.ActivationEnergy),
                molecule => molecule == taker.Oxidized ? taker.Order : molecule == giver.Oxidized ? giver.Order : 1,
                GetSlowing(taker, giver), keepsTraces: keepsTraces);

            (Molecule, int)[] Replace(List<(Molecule Molecule, int Count)> side)
            {
                return side.Select(entry => (findSame(entry.Molecule), entry.Count)).ToArray();
            }
        }

        private static Func<Mixture, double> GetSlowing(RedoxCouple taker, RedoxCouple giver)
        {
            var givesHydrogen = taker == RedoxCouple.Hydrogen;
            if (giver.IsPassiveMetal)
                return mixture => (givesHydrogen ? GetHydrogenSlowing(mixture) : 1) * GetPassiveSlowing(mixture);
            var waiting = MetalSpeed.GetSlowing(taker, giver);
            if (waiting != null) return mixture => GetHydrogenSlowing(mixture) * waiting(mixture);
            return givesHydrogen ? GetHydrogenSlowing : null;
        }

        //Note: a nitrate or sulfuric acid takes the hydrogen before it can leave the metal
        private static double GetHydrogenSlowing(Mixture mixture)
        {
            return 1 + HydrogenInhibition * (mixture.GetMoles(Molecules.Nitrate) + mixture.GetMoles(Molecules.NitricAcid) +
                                             mixture.GetMoles(Molecules.SulfuricAcid));
        }

        private static double GetPassiveSlowing(Mixture mixture)
        {
            var acid = mixture.GetMoles(Molecules.NitricAcid) + mixture.GetMoles(Molecules.SulfuricAcid);
            if (acid <= 0) return 1;
            return 1 + PassiveSlowing * Math.Pow(acid / PassiveConcentration, PassiveOrder) *
                Math.Exp(PassiveEnergy / ReactionEnergy.GasConstant *
                         (1 / mixture.GetTemperature() - 1 / ReactionEnergy.StandardTemperature));
        }

        public static double GetConstant(ReactionEnergy energy, double temperature)
        {
            return Math.Min(energy.GetEquilibriumConstant(temperature), LargestConstant);
        }
    }
}
