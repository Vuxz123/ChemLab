using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.chemlab.engine.api.element;
using com.ethnicthv.chemlab.engine.api.molecule.group;

namespace com.ethnicthv.chemlab.engine.molecule
{
    /// <summary>
    /// How much more a molecule likes an organic solvent than water, as the logarithm that is measured with octanol.
    /// Unknown molecules are estimated from their groups.
    /// </summary>
    public static class Partition
    {
        /// <summary> Of everything that stays in the water: ions, acids and gases without carbon </summary>
        public const float OnlyInWater = -20;

        private const float AliphaticCarbon = 0.55f;
        private const float AromaticCarbon = 0.355f;
        private const float SulfurGroup = -3;
        private const int RingSize = 6;

        private static readonly Dictionary<Molecule, float> Measured = new()
        {
            { Molecules.Benzene, 2.13f }, { Molecules.Toluene, 2.73f }, { Molecules.Phenol, 1.46f },
            { Molecules.Aniline, 0.9f }, { Molecules.Naphthol, 2.7f }, { Molecules.BenzoicAcid, 1.87f }, { Molecules.Nitrobenzene, 1.85f },
            { Molecules.Chlorobenzene, 2.84f }, { Molecules.Iodobenzene, 3.25f }, { Molecules.Propylamine, 0.48f },
            { Molecules.Propanol, 0.25f }, { Molecules.Bromobenzene, 2.99f }, { Molecules.AceticAcid, -0.17f }, { Molecules.Ethanol, -0.31f },
            { Molecules.EthylAcetate, 0.73f },
            { Molecules.Iodine, 2.49f }, { Molecules.Methanol, -0.77f }, { Molecules.Isopropanol, 0.05f },
            { Molecules.TertButanol, 0.35f }, { Molecules.Glycerol, -1.76f }, { Molecules.Acetone, -0.24f },
            { Molecules.Propanal, 0.59f }, { Molecules.Acetamide, -1.26f }, { Molecules.SalicylicAcid, 2.26f },
            { Molecules.Aspirin, 1.19f }, { Molecules.Hexane, 3.9f }, { Molecules.Cyclohexene, 2.86f },
            //Note: from its solubility in water
            { Molecules.Bromine, 1.95f }
        };

        private static readonly Dictionary<MoleculeGroup, float> Groups = new()
        {
            { MoleculeGroup.CarboxylicAcid, -1.1f }, { MoleculeGroup.AcidAnhydride, -2 }, { MoleculeGroup.Ester, -1.5f },
            { MoleculeGroup.AcylHalide, -0.5f }, { MoleculeGroup.Amide, -2.4f }, { MoleculeGroup.Aldehyde, -1.45f },
            { MoleculeGroup.Ketone, -1.9f }, { MoleculeGroup.Nitrile, -1.4f }, { MoleculeGroup.Phenol, -0.67f },
            { MoleculeGroup.Alcohol, -1.4f }, { MoleculeGroup.Amine, -1.25f }, { MoleculeGroup.Ether, -1.3f },
            { MoleculeGroup.Halide, 0.5f }, { MoleculeGroup.Alkene, -0.3f }, { MoleculeGroup.Alkyne, -0.5f }
        };

        private static readonly ConcurrentDictionary<Molecule, float> Known = new();

        public static float Get(Molecule molecule)
        {
            return Known.GetOrAdd(molecule, key => Measured.TryGetValue(key, out var measured) ? measured : Estimate(key));
        }

        private static float Estimate(Molecule molecule)
        {
            if (molecule.IsIon() || molecule.IsSalt || molecule.IsSolid()) return OnlyInWater;
            var carbons = molecule.GetAtoms().Count(atom => atom.GetElement() == Element.Carbon);
            if (carbons == 0 || molecule == Molecules.CarbonDioxide) return OnlyInWater;

            var aromatic = molecule.IsAromatic()
                ? System.Math.Min(carbons, RingSize * System.Math.Max(1, molecule.GetAtomsInGroup(MoleculeGroup.Aromatic).Count / RingSize))
                : 0;
            var sum = aromatic * AromaticCarbon + (carbons - aromatic) * AliphaticCarbon;
            foreach (var (group, change) in Groups) sum += change * molecule.GetAtomsInGroup(group).Count;
            return sum + SulfurGroup * molecule.GetAtoms().Count(atom => atom.GetElement() == Element.Sulfur);
        }
    }
}
