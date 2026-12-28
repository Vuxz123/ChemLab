using System;
using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.chemlab.client.api.core;
using com.ethnicthv.chemlab.client.core.game;
using com.ethnicthv.chemlab.engine.mixture;
using com.ethnicthv.chemlab.engine.molecule;
using UnityEngine;
using Random = System.Random;

namespace com.ethnicthv.chemlab.client.game.room
{
    /// <summary>
    /// The substances that the laboratory has.
    /// </summary>
    public static class SubstanceCatalog
    {
        // In kelvin
        private const float RoomTemperature = 298.15f;

        // Strong acids and bases are ions once they are dissolved.
        private static readonly Substance[] Solutions =
        {
            new("Hydrochloric Acid", Molecules.HydrochloricAcid, (Molecules.Proton, 2), (Molecules.Chloride, 2)),
            new("Dilute Sulfuric Acid", Molecules.SulfuricAcid, (Molecules.Proton, 1), (Molecules.Hydrogensulfate, 1)),
            new("Dilute Nitric Acid", Molecules.NitricAcid, (Molecules.Proton, 2), (Molecules.Nitrate, 2)),
            new("Sodium Hydroxide Solution", Molecules.SodiumHydroxide, (Molecules.SodiumIon, 2), (Molecules.Hydroxide, 2)),
            new("Ammonia Solution", Molecules.Ammonia, (Molecules.Ammonia, 2)),
            new("Limewater", Molecules.CalciumHydroxide, (Molecules.CalciumIon, 0.02f), (Molecules.Hydroxide, 0.04f)),
            CreateAcid("0.100 M Hydrochloric Acid", 0.1f),
            new("0.100 M Sodium Hydroxide", Molecules.SodiumHydroxide, (Molecules.SodiumIon, 0.1f), (Molecules.Hydroxide, 0.1f))
        };

        // In grams per liter
        private static readonly Substance[] Indicators =
        {
            Substance.CreateIndicator(Indicator.Phenolphthalein, 10),
            Substance.CreateIndicator(Indicator.MethylOrange, 1),
            Substance.CreateIndicator(Indicator.BromothymolBlue, 1),
            Substance.CreateIndicator(Indicator.Litmus, 10)
        };

        // To be found with a titration, in moles per liter
        private const float WeakestUnknownAcid = 0.06f;
        private const float StrongestUnknownAcid = 0.18f;

        /// <summary> One of them is in the jar of the unknown acid </summary>
        public static IReadOnlyList<Molecule> UnknownAcids { get; } = new[] { Molecules.HydrochloricAcid, Molecules.SulfuricAcid, Molecules.AceticAcid };

        /// <summary> One of them is in the jar of the unknown salt. All are white </summary>
        public static IReadOnlyList<Molecule> UnknownSalts => SaltNames.Keys.ToList();

        private static readonly Dictionary<Molecule, string> SaltNames = new()
        {
            [Molecules.SodiumChloride] = "Sodium Chloride", [Molecules.PotassiumChloride] = "Potassium Chloride",
            [Molecules.PotassiumBromide] = "Potassium Bromide", [Molecules.PotassiumIodide] = "Potassium Iodide",
            [Molecules.SodiumCarbonate] = "Sodium Carbonate", [Molecules.AmmoniumChloride] = "Ammonium Chloride"
        };

        private static readonly Random Chance = new();
        private static Substance _unknownAcid = CreateUnknownAcid(UnknownAcids[0]);
        private static Substance _unknownSalt = CreateUnknownSalt(UnknownSalts[0]);

        private static readonly Molecule[] CommonLiquids =
        {
            Molecules.Water, Molecules.SulfuricAcid, Molecules.NitricAcid, Molecules.AceticAcid, Molecules.Bromine,
            Molecules.Toluene, Molecules.Ethanol
        };

        private static readonly Molecule[] CommonSolids =
        {
            Molecules.Sodium, Molecules.Magnesium, Molecules.Zinc, Molecules.Iron, Molecules.Copper,
            Molecules.SodiumChloride, Molecules.SodiumHydroxide, Molecules.SodiumCarbonate, Molecules.CalciumCarbonate,
            Molecules.CalciumHydroxide, Molecules.CopperSulfate, Molecules.SilverNitrate, Molecules.BariumChloride,
            Molecules.IronTrichloride, Molecules.PotassiumNitrate, Molecules.CopperSulfatePentahydrate,
            Molecules.CopperCarbonate, Molecules.SodiumHydrogencarbonate, Molecules.LithiumChloride,
            Molecules.StrontiumChloride
        };

        /// <summary>
        /// How many substances have a jar in the cabinets. They come first in the list of all substances.
        /// </summary>
        public static int CommonCount => CommonLiquids.Length + Solutions.Length + 1 + Indicators.Length + CommonSolids.Length;

        private static Substance CreateAcid(string name, float moles)
        {
            return new Substance(name, Molecules.HydrochloricAcid, (Molecules.Proton, moles), (Molecules.Chloride, moles));
        }

        public static Substance CreateUnknownAcid(Molecule acid)
        {
            var moles = WeakestUnknownAcid + (float)Chance.NextDouble() * (StrongestUnknownAcid - WeakestUnknownAcid);
            var (name, dissolved) = acid == Molecules.SulfuricAcid
                ? ("Sulfuric Acid", new[] { (Molecules.Proton, moles), (Molecules.Hydrogensulfate, moles) })
                : acid == Molecules.AceticAcid
                    ? ("Acetic Acid", new[] { (Molecules.AceticAcid, moles) })
                    : ("Hydrochloric Acid", new[] { (Molecules.Proton, moles), (Molecules.Chloride, moles) });
            return new Substance("Unknown Acid", acid, dissolved)
                .WithSecret(FormattableString.Invariant($"{moles:0.000} M {name}"), UnknownAcids.ToArray());
        }

        public static Substance CreateUnknownSalt(Molecule salt)
        {
            return new Substance("Unknown Salt", salt).WithSecret(SaltNames[salt], UnknownSalts.ToArray());
        }

        /// <summary> Another acid, concentration and salt for each game </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        public static void RenewUnknown()
        {
            _unknownAcid = CreateUnknownAcid(UnknownAcids[Chance.Next(UnknownAcids.Count)]);
            _unknownSalt = CreateUnknownSalt(UnknownSalts[Chance.Next(UnknownSalts.Count)]);
        }

        /// <summary>
        /// All substances that can be kept in a jar at room temperature.
        /// </summary>
        public static List<Substance> GetAll(ITranslator translator, IEnumerable<Molecule> molecules)
        {
            Substance Create(Molecule molecule) => new(MoleculeNames.Get(translator, molecule), molecule);

            var common = CommonLiquids.Select(Create).Concat(Solutions).Append(_unknownAcid)
                .Concat(Indicators).Concat(CommonSolids.Select(Create)).ToList();
            //Note: the cabinets are full, so it is the first one in the storeroom
            common.Add(_unknownSalt);
            var names = common.Select(substance => substance.Name).ToHashSet();
            var others = molecules.Where(CanBeKept).Select(Create)
                .OrderBy(substance => substance.Name, StringComparer.OrdinalIgnoreCase)
                .Where(substance => names.Add(substance.Name));
            return common.Concat(others).ToList();
        }

        /// <summary>
        /// Find the substances with this text in their name, or with this formula in any order: "CH3COOH". The best names
        /// come first.
        /// </summary>
        public static List<Substance> Search(IEnumerable<Substance> substances, string text)
        {
            return NameSearch.Find(substances, text, substance => substance.Name, substance => substance.IsUnknown ? "" : substance.Formula);
        }

        private static bool CanBeKept(Molecule molecule)
        {
            return !molecule.IsIon() && !molecule.IsHypothetical()
                                     && (molecule.IsSolid() || molecule.GetBoilingPoint() > RoomTemperature);
        }
    }
}
