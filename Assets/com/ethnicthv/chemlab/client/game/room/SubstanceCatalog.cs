using System;
using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.chemlab.client.api.core;
using com.ethnicthv.chemlab.client.core.game;
using com.ethnicthv.chemlab.engine.molecule;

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
            new("Limewater", Molecules.CalciumHydroxide, (Molecules.CalciumIon, 0.02f), (Molecules.Hydroxide, 0.04f))
        };

        private static readonly Molecule[] CommonLiquids =
        {
            Molecules.Water, Molecules.SulfuricAcid, Molecules.NitricAcid, Molecules.AceticAcid, Molecules.Bromine,
            Molecules.Benzene
        };

        private static readonly Molecule[] CommonSolids =
        {
            Molecules.Sodium, Molecules.Magnesium, Molecules.Zinc, Molecules.Iron, Molecules.Copper, Molecules.Silver,
            Molecules.SodiumChloride, Molecules.SodiumHydroxide, Molecules.SodiumCarbonate, Molecules.CalciumCarbonate,
            Molecules.CalciumHydroxide, Molecules.CopperSulfate, Molecules.SilverNitrate, Molecules.BariumChloride,
            Molecules.IronTrichloride, Molecules.PotassiumNitrate
        };

        /// <summary>
        /// How many substances have a jar in the cabinets. They come first in the list of all substances.
        /// </summary>
        public static int CommonCount => CommonLiquids.Length + Solutions.Length + CommonSolids.Length;

        /// <summary>
        /// All substances that can be kept in a jar at room temperature.
        /// </summary>
        public static List<Substance> GetAll(ITranslator translator, IEnumerable<Molecule> molecules)
        {
            Substance Create(Molecule molecule) => new(MoleculeNames.Get(translator, molecule), molecule);

            var common = CommonLiquids.Select(Create).Concat(Solutions).Concat(CommonSolids.Select(Create)).ToList();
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
