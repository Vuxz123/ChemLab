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

        private static Substance _unknownAcid = CreateUnknownAcid();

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

        private static Substance CreateUnknownAcid()
        {
            var part = (float)new Random().NextDouble();
            var moles = WeakestUnknownAcid + part * (StrongestUnknownAcid - WeakestUnknownAcid);
            return CreateAcid("Unknown Acid", moles).WithSecret($"{moles:0.000} M Hydrochloric Acid");
        }

        /// <summary> Another concentration for each game </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void RenewUnknownAcid()
        {
            _unknownAcid = CreateUnknownAcid();
        }

        /// <summary>
        /// All substances that can be kept in a jar at room temperature.
        /// </summary>
        public static List<Substance> GetAll(ITranslator translator, IEnumerable<Molecule> molecules)
        {
            Substance Create(Molecule molecule) => new(MoleculeNames.Get(translator, molecule), molecule);

            var common = CommonLiquids.Select(Create).Concat(Solutions).Append(_unknownAcid)
                .Concat(Indicators).Concat(CommonSolids.Select(Create)).ToList();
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
            text = text.Trim();
            var formula = ChemicalFormula.Count(text);
            return substances.Where(substance => Contains(substance.Name, text) || Contains(substance.Formula, text) ||
                                                 formula != null && ChemicalFormula.HasSameAtoms(formula, ChemicalFormula.Count(substance.Formula)))
                .OrderBy(substance => GetRank(substance.Name, text))
                .ToList();
        }

        private static int GetRank(string name, string text)
        {
            if (name.Equals(text, StringComparison.OrdinalIgnoreCase)) return 0;
            return name.StartsWith(text, StringComparison.OrdinalIgnoreCase) ? 1 : 2;
        }

        private static bool CanBeKept(Molecule molecule)
        {
            return !molecule.IsIon() && !molecule.IsHypothetical()
                                     && (molecule.IsSolid() || molecule.GetBoilingPoint() > RoomTemperature);
        }

        private static bool Contains(string name, string text)
        {
            return name.IndexOf(text, StringComparison.OrdinalIgnoreCase) >= 0;
        }
    }
}
