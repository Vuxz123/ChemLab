using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.chemlab.engine.api;
using com.ethnicthv.chemlab.engine.api.element;

namespace com.ethnicthv.chemlab.engine.molecule
{
    /// <summary>
    /// The usual rules to tell if a salt dissolves, for the ones without a known solubility.
    /// </summary>
    internal static class SolubilityRules
    {
        // In moles for a liter of water
        private const double Nitrate = 7;
        private const double VerySoluble = 5;
        private const double Soluble = 2;
        private const double SlightlySoluble = 0.02;
        private const double Insoluble = 1E-5;
        private const double VeryInsoluble = 1E-10;

        public static double Estimate(Molecule positive, Molecule negative)
        {
            var metal = positive.GetAtoms().Count == 1 ? positive.GetAtoms()[0].GetElement() : (Element?)null;
            if (metal is null or Element.Lithium or Element.Sodium or Element.Potassium or Element.Rubidium
                or Element.Cesium) return VerySoluble;

            var atoms = negative.GetMolecularFormula();
            //Note: a metal that holds hydroxide, as in sodium zincate
            if (atoms.Keys.Any(element => ElementProperty.GetElementProperty(element).Group == ElementGroup.Metals)) return Soluble;

            var isHalide = atoms.Count == 1 &&
                           atoms.Keys.First() is Element.Chlorine or Element.Bromine or Element.Iodine;
            if (isHalide) return metal is Element.Silver or Element.Lead or Element.Mercury ? Insoluble : VerySoluble;

            var isNitrate = atoms.Count == 2 && atoms.ContainsKey(Element.Nitrogen) &&
                            atoms.GetValueOrDefault(Element.Oxygen) == 3;
            if (isNitrate) return metal is Element.Barium or Element.Lead ? Soluble : Nitrate;

            var isHydroxide = atoms.Count == 2 && negative.GetAtoms().Count == 2 && atoms.ContainsKey(Element.Oxygen) &&
                              atoms.ContainsKey(Element.Hydrogen);
            if (isHydroxide)
            {
                if (metal is Element.Barium or Element.Strontium or Element.Calcium) return SlightlySoluble;
                return positive.GetCharge() > 2 ? VeryInsoluble : Insoluble;
            }

            var isSulfate = atoms.Count == 2 && atoms.ContainsKey(Element.Sulfur) &&
                            atoms.GetValueOrDefault(Element.Oxygen) == 4;
            if (isSulfate)
            {
                return metal switch
                {
                    Element.Barium or Element.Strontium or Element.Lead => Insoluble,
                    Element.Calcium or Element.Silver => SlightlySoluble,
                    _ => Soluble
                };
            }

            //Note: acetate and other large ions with one charge dissolve, carbonate and phosphate do not
            return negative.GetCharge() == -1 && atoms.Count > 1 ? Soluble : Insoluble;
        }
    }
}
