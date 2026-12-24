using System;
using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.chemlab.engine.formula;
using com.ethnicthv.chemlab.engine.molecule;
using com.ethnicthv.chemlab.engine.reaction;
using NUnit.Framework;

namespace com.ethnicthv.chemlab.engine.tests
{
    public class FormationEnergyTests
    {
        private const double Faraday = 96.485;

        private static Molecule Read(string code)
        {
            return Molecule.Builder.Create(true).Structure(Formula.Deserialize(code)).Build();
        }

        private static ReactionEnergy React(string reactants, string products)
        {
            var energy = ReactionEnergy.Find(ReadAll(reactants), ReadAll(products));
            Assert.IsTrue(energy.HasValue, reactants + " -> " + products);
            return energy.Value;
        }

        private static List<(Molecule, int)> ReadAll(string side)
        {
            return side.Split(' ').GroupBy(code => code).Select(same => (Read("linear:" + same.Key), same.Count())).ToList();
        }

        // The known potentials of the electrochemical series, against hydrogen
        [TestCase("Mg^2 HH", "Mg H^1 H^1", 2, -2.37)]
        [TestCase("Al^3 Al^3 HH HH HH", "Al Al H^1 H^1 H^1 H^1 H^1 H^1", 6, -1.68)]
        [TestCase("Zn^2 HH", "Zn H^1 H^1", 2, -0.76)]
        [TestCase("Fe^2 HH", "Fe H^1 H^1", 2, -0.43)]
        [TestCase("Ni^2 HH", "Ni H^1 H^1", 2, -0.25)]
        [TestCase("Pb^2 HH", "Pb H^1 H^1", 2, -0.13)]
        [TestCase("Cu^2 HH", "Cu H^1 H^1", 2, 0.34)]
        [TestCase("Fe^3 Fe^3 HH", "Fe^2 Fe^2 H^1 H^1", 2, 0.77)]
        [TestCase("Ag^1 Ag^1 HH", "Ag Ag H^1 H^1", 2, 0.80)]
        [TestCase("BrBr HH", "Br^-1 Br^-1 H^1 H^1", 2, 1.07)]
        [TestCase("O^-1N^1(=O)O^-1 O^-1N^1(=O)O^-1 H^1 H^1 HH HH HH", "N*=O N*=O HOH HOH HOH HOH", 6, 0.96)]
        [TestCase("O^-1N^1(=O)O^-1 O^-1N^1(=O)O^-1 H^1 H^1 HH", "O=N*=O O=N*=O HOH HOH", 2, 0.78)]
        [TestCase("O^-1S(=O)(=O)O^-1 H^1 H^1 HH", "O=S=O HOH HOH", 2, 0.16)]
        [TestCase("Na^1 Na^1 HH", "Na Na H^1 H^1", 2, -2.71)]
        [TestCase("K^1 K^1 HH", "K K H^1 H^1", 2, -2.93)]
        [TestCase("Ca^2 HH", "Ca H^1 H^1", 2, -2.87)]
        [TestCase("Ba^2 HH", "Ba H^1 H^1", 2, -2.91)]
        public void Gibbs_GivesTheKnownPotential(string reactants, string products, int electrons, double potential)
        {
            Assert.AreEqual(potential, -React(reactants, products).Gibbs / (electrons * Faraday), 0.03);
        }

        // In kJ for the reaction as it is written
        [TestCase("Zn Cu^2", "Zn^2 Cu", -218)]
        [TestCase("Cu Ag^1 Ag^1", "Cu^2 Ag Ag", -147)]
        [TestCase("Mg H^1 H^1", "Mg^2 HH", -467)]
        [TestCase("H^1 HO^-1", "HOH", -55.8)]
        public void Enthalpy_GivesTheKnownHeat(string reactants, string products, double heat)
        {
            Assert.AreEqual(heat, React(reactants, products).Enthalpy, 2);
        }

        [Test]
        public void EquilibriumConstant_OfWater_ChangesWithTheTemperature()
        {
            var ionization = React("HOH", "H^1 HO^-1");
            Assert.AreEqual(-14, Math.Log10(ionization.GetEquilibriumConstant(298.15)), 0.05);
            //Note: 13.26 is measured at 50 degrees
            Assert.AreEqual(-13.26, Math.Log10(ionization.GetEquilibriumConstant(323.15)), 0.1);
        }

        [Test]
        public void CopperInAcid_NearlyDoesNotReact()
        {
            Assert.Less(React("Cu H^1 H^1", "Cu^2 HH").GetEquilibriumConstant(298.15), 1E-10);
            Assert.Greater(React("Zn H^1 H^1", "Zn^2 HH").GetEquilibriumConstant(298.15), 1E20);
        }

        // Salts whose crystals have no water, so that the published energy is the one of the solid in the bottle
        [TestCase("Na^1.Cl^-1")]
        [TestCase("K^1.Cl^-1")]
        [TestCase("Ag^1.Cl^-1")]
        [TestCase("Ag^1.Br^-1")]
        [TestCase("Ba^2.O^-1S(=O)(=O)O^-1")]
        [TestCase("Ca^2.O^-1C(=O)O^-1")]
        [TestCase("Mg^2.O^-1.O^-1")]
        [TestCase("Fe^3.O^-1.O^-1.O^-1")]
        public void PublishedEnergy_AgreesWithTheMeasuredSolubility(string code)
        {
            var salt = Read("linear:" + code);
            var published = FormationEnergies.Find(salt.GetFormula().Serialize()).Gibbs.Value;
            var ions = salt.Ions.Sum(entry => entry.Count * entry.Ion.GetFormationEnergy().Value.Gibbs);
            var logarithm = (published - ions) / (8.314462E-3 * 298.15 * Math.Log(10));

            Assert.AreEqual(Math.Log10(salt.SolubilityProduct), logarithm, 0.6);
        }

        [Test]
        public void Salts_DissolveByTheirEnergyAsMuchAsMeasured()
        {
            foreach (var salt in new[]
                     {
                         Molecules.SodiumChloride, Molecules.SilverChloride, Molecules.CalciumCarbonate,
                         Molecules.CopperSulfate, Molecules.IronTrihydroxide, Molecules.BariumSulfate
                     })
            {
                var energy = ReactionEnergy.Find(new[] { (salt, 1) }, salt.Ions);
                Assert.IsTrue(energy.HasValue, salt.GetFullID());
                Assert.AreEqual(Math.Log10(salt.SolubilityProduct),
                    Math.Log10(energy.Value.GetEquilibriumConstant(298.15)), 0.001, salt.GetFullID());
            }
        }

        // Not registered, so only the published energies tell how much dissolves
        [TestCase("Ag^1.I^-1", -16.1)]
        [TestCase("Cu^2.S^-2", -36)]
        public void UnknownSalt_WithPublishedEnergy_UsesIt(string code, double logarithm)
        {
            Assert.AreEqual(logarithm, Math.Log10(Read("linear:" + code).SolubilityProduct), 0.6);
        }

        [Test]
        public void SilverIodide_IsLessSolubleThanTheRules()
        {
            Assert.Less(Read("linear:Ag^1.I^-1").GetSolubility(), 1E-7);
        }

        [Test]
        public void Elements_HaveNoEnergy()
        {
            foreach (var code in new[] { "HH", "BrBr", "Cu", "Ni", "Hg", "Na", "H^1" })
            {
                var energy = Read("linear:" + code).GetFormationEnergy();
                Assert.IsTrue(energy.HasValue, code);
                Assert.AreEqual(0, energy.Value.Enthalpy, code);
                Assert.AreEqual(0, energy.Value.Gibbs, code);
            }
        }

        [Test]
        public void UnknownEnergy_IsNotGuessed()
        {
            Assert.IsFalse(Molecules.Aniline.GetFormationEnergy().HasValue);
            Assert.IsFalse(ReactionEnergy.Find(new[] { (Molecules.Aniline, 1) }, new[] { (Molecules.Water, 1) }).HasValue);
        }

        [Test]
        public void RegisteredIonsOfSalts_AllHaveEnergies()
        {
            //Note: the first is never free, and the energies of the others were not found. No reaction asks for them
            var unknown = new[] { Molecules.Manganese4Ion, Molecules.Thiocyanate, Molecules.Tartrate };
            foreach (var salt in Molecule.GetAllMolecules().Where(molecule => molecule.IsSalt))
            {
                foreach (var (ion, _) in salt.Ions.Where(entry => !unknown.Contains(entry.Ion))) Assert.IsTrue(ion.GetFormationEnergy().HasValue, ion.GetFullID());
            }
        }
    }
}
