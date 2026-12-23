using System;
using System.Linq;
using com.ethnicthv.chemlab.engine.formula;
using com.ethnicthv.chemlab.engine.molecule;
using NUnit.Framework;

namespace com.ethnicthv.chemlab.engine.tests
{
    public class InorganicFormulaTests
    {
        private static string Count(Formula formula)
        {
            return string.Join(" ", formula.GetAtoms().GroupBy(atom => atom.GetElement().ToString())
                .OrderBy(group => group.Key, StringComparer.Ordinal).Select(group => group.Key + group.Count()));
        }

        // Metals only have the hydrogens that are written
        [TestCase("linear:Na", "Sodium1", 0)]
        [TestCase("linear:Na^1", "Sodium1", 1)]
        [TestCase("linear:Cu^2", "Copper1", 2)]
        [TestCase("linear:Fe", "Iron1", 0)]
        [TestCase("linear:Fe^3", "Iron1", 3)]
        [TestCase("linear:NaH", "Hydrogen1 Sodium1", 0)]
        [TestCase("linear:HAl^-1(H)(H)H", "Aluminum1 Hydrogen4", -1)]
        [TestCase("linear:ClFe(Cl)Cl", "Chlorine3 Iron1", 0)]
        [TestCase("linear:N^1Cu^-2(N^1)(N^1)N^1", "Copper1 Hydrogen12 Nitrogen4", 2)]
        [TestCase("linear:N#CFe^-4(C#N)(C#N)(C#N)(C#N)C#N", "Carbon6 Iron1 Nitrogen6", -4)]
        [TestCase("linear:O^1Fe^-3(O^1)(O^1)(O^1)(O^1)O^1", "Hydrogen12 Iron1 Oxygen6", 3)]
        // Ions
        [TestCase("linear:H^1", "Hydrogen1", 1)]
        [TestCase("linear:H^-1", "Hydrogen1", -1)]
        [TestCase("linear:Cl^-1", "Chlorine1", -1)]
        [TestCase("linear:O^1", "Hydrogen3 Oxygen1", 1)]
        [TestCase("linear:O^-1", "Hydrogen1 Oxygen1", -1)]
        [TestCase("linear:O^-2", "Oxygen1", -2)]
        [TestCase("linear:N^1", "Hydrogen4 Nitrogen1", 1)]
        [TestCase("linear:N^-1", "Hydrogen2 Nitrogen1", -1)]
        [TestCase("linear:B^-1", "Boron1 Hydrogen4", -1)]
        [TestCase("linear:FB^-1(F)(F)F", "Boron1 Fluorine4", -1)]
        [TestCase("linear:FP^-1(F)(F)(F)(F)F", "Fluorine6 Phosphorus1", -1)]
        [TestCase("linear:O^-1Mn=(=O)(=O)O", "Manganese1 Oxygen4", -1)]
        // Other molecules
        [TestCase("linear:O", "Hydrogen2 Oxygen1", 0)]
        [TestCase("linear:OO", "Hydrogen2 Oxygen2", 0)]
        [TestCase("linear:O=O", "Oxygen2", 0)]
        [TestCase("linear:C^-1#O^1", "Carbon1 Oxygen1", 0)]
        [TestCase("linear:B", "Boron1 Hydrogen3", 0)]
        [TestCase("linear:Si", "Hydrogen4 Silicon1", 0)]
        [TestCase("linear:S", "Hydrogen2 Sulfur1", 0)]
        [TestCase("linear:He", "Helium1", 0)]
        public void Code_HasTheRightAtoms_AndIsReadBackTheSame(string code, string atoms, int charge)
        {
            var formula = Formula.Deserialize(code);
            Assert.AreEqual(atoms, Count(formula));
            Assert.AreEqual(charge, formula.GetAtoms().Sum(atom => atom.FormalCharge));

            var written = ((Formula)formula.Clone()).Serialize();
            var readBack = Formula.Deserialize(written);
            Assert.AreEqual(atoms, Count(readBack), written);
            Assert.AreEqual(written, ((Formula)readBack.Clone()).Serialize());
        }

        [Test]
        public void EveryRegisteredMolecule_IsReadBackWithTheSameAtoms()
        {
            foreach (var molecule in new[]
                     {
                         Molecules.Water, Molecules.Proton, Molecules.Hydroxide, Molecules.Sodium, Molecules.SodiumIon,
                         Molecules.Chloride, Molecules.Copper, Molecules.Copper2Ion, Molecules.Hydrogen,
                         Molecules.Ammonium, Molecules.Ammonia, Molecules.Sulfate, Molecules.Hydrogensulfate,
                         Molecules.SulfuricAcid, Molecules.Nitrate, Molecules.Bromide, Molecules.IronTribromide
                     })
            {
                var formula = (Formula)molecule.GetFormula();
                Assert.AreEqual(Count(formula), Count(Formula.Deserialize(formula.Serialize())), molecule.GetFullID());
            }
        }
    }
}
