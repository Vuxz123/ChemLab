using System.Linq;
using com.ethnicthv.chemlab.engine.formula;
using com.ethnicthv.chemlab.engine.mixture;
using com.ethnicthv.chemlab.engine.molecule;
using NUnit.Framework;

namespace com.ethnicthv.chemlab.engine.tests
{
    public class SaltTests
    {
        private static Molecule Build(string code)
        {
            return Molecule.Builder.Create(true).Structure(Formula.Deserialize(code)).Build();
        }

        [TestCase("linear:Na^1.Cl^-1", 2, 2)]
        [TestCase("linear:Ca^2.Cl^-1.Cl^-1", 3, 3)]
        [TestCase("linear:Cu^2.O^-1S(=O)(=O)O^-1", 2, 6)]
        [TestCase("linear:Cu^2.O^-1S(=O)(=O)O^-1.O.O.O.O.O", 7, 21)]
        [TestCase("linear:N^1.O^-1N^1(=O)O^-1", 2, 9)]
        [TestCase("linear:Na^1.CC~(~O^-0.5)O^-0.5", 2, 8)]
        [TestCase("linear:Na^1.C1=CC=CC=C1C~(~O^-0.5)O^-0.5", 2, 15)]
        [TestCase("linear:CCOH", 1, 9)]
        public void Code_WithDots_HasSeparateParts(string code, int parts, int atoms)
        {
            var formula = Formula.Deserialize(code);

            Assert.AreEqual(parts, formula.GetParts().Count);
            Assert.AreEqual(atoms, formula.GetAtoms().Count);
            Assert.AreEqual(atoms, formula.GetParts().SelectMany(part => part).Distinct().Count());
            foreach (var part in formula.GetParts())
            {
                foreach (var atom in part)
                {
                    Assert.IsTrue(formula.GetAtomBonds(atom).All(bond => part.Contains(bond.GetDestinationAtom())));
                }
            }
        }

        [TestCase("linear:Na^1.Cl^-1", "linear:Cl^-1.Na^1")]
        [TestCase("linear:Ca^2.Cl^-1.Cl^-1", "linear:Cl^-1.Ca^2.Cl^-1")]
        [TestCase("linear:Cu^2.O^-1S(=O)(=O)O^-1", "linear:O=S(=O)(O^-1)O^-1.Cu^2")]
        [TestCase("linear:Na^1.C1=CC=CC=C1C~(~O^-0.5)O^-0.5", "linear:O^-0.5~C(~O^-0.5)C1=CC=CC=C1.Na^1")]
        public void Code_DoesNotDependOnTheOrderOfTheParts(string first, string second)
        {
            var code = Formula.Deserialize(first).Serialize();

            Assert.AreEqual(code, Formula.Deserialize(second).Serialize());
            Assert.AreEqual(code, Formula.Deserialize(code).Serialize());
        }

        [Test]
        public void Code_StartsWithThePositiveIons()
        {
            Assert.AreEqual("linear:Na^1.Cl^-1", Formula.Deserialize("linear:Cl^-1.Na^1").Serialize());
        }

        [TestCase("linear:Na^1..Cl^-1")]
        [TestCase("linear:.Na^1")]
        [TestCase("linear:C1C.C1C", TestName = "A ring number bonds only inside its part")]
        public void Code_WithABrokenPart_Throws(string code)
        {
            Assert.Catch(() => Formula.Deserialize(code));
        }

        [TestCase("linear:Na^1.Cl^-1", 58.44f, "NaCl")]
        [TestCase("linear:Ca^2.Cl^-1.Cl^-1", 110.98f, "CaCl2")]
        [TestCase("linear:Cu^2.O^-1S(=O)(=O)O^-1", 159.6f, "CuSO4")]
        [TestCase("linear:Cu^2.O^-1.O^-1", 97.56f, "Cu(OH)2")]
        [TestCase("linear:Ca^2.Ca^2.Ca^2.O^-1P(=O)(O^-1)O^-1.O^-1P(=O)(O^-1)O^-1", 310.17f, "Ca3(PO4)2")]
        [TestCase("linear:N^1.O^-1N^1(=O)O^-1", 80.04f, "NH4NO3")]
        [TestCase("linear:Cu^2.O^-1S(=O)(=O)O^-1.O.O.O.O.O", 249.68f, "CuSO4·5H2O")]
        public void Salt_HasItsMassAndUsualFormula(string code, float mass, string formula)
        {
            var salt = Build(code);

            Assert.IsTrue(salt.IsSalt);
            Assert.AreEqual(mass, salt.GetMass(), 0.1f);
            Assert.AreEqual(0, salt.GetCharge());
            Assert.AreEqual(formula, salt.GetSerlializedMolecularFormula(false));
        }

        [Test]
        public void Salt_IsASolidThatDoesNotBoil()
        {
            var salt = Build("linear:Na^1.Cl^-1");

            Assert.IsTrue(salt.IsSolid());
            Assert.Greater(salt.GetBoilingPoint(), 1E10f);
        }

        [Test]
        public void Salt_HasNoGroupsUntilItDissolves()
        {
            Assert.IsEmpty(Build("linear:Na^1.C1=CC=CC=C1C~(~O^-0.5)O^-0.5").GetGroups());
        }

        [TestCase("linear:Na^1.Na^1", TestName = "Not neutral")]
        [TestCase("linear:C.C", TestName = "No ions")]
        public void Parts_ThatAreNotASalt_CannotBeAMolecule(string code)
        {
            Assert.Catch(() => Build(code));
        }

        [TestCase("linear:Cu", 8960f, 2835f)]
        [TestCase("linear:Na", 971f, 1156f)]
        [TestCase("linear:Fe", 7874f, 3134f)]
        public void Metal_HasThePropertiesOfItsElement(string code, float density, float boilingPoint)
        {
            var metal = Build(code);

            Assert.IsTrue(metal.IsSolid());
            Assert.IsFalse(metal.IsSalt);
            Assert.AreEqual(density, metal.GetDensity(), 1f);
            Assert.AreEqual(boilingPoint, metal.GetBoilingPoint(), 1f);
            Assert.AreEqual(25f, metal.GetMolarHeatCapacity(), 1f);
        }

        [Test]
        public void Metal_KeepsTheValuesThatAreGiven()
        {
            var metal = Molecule.Builder.Create(true).Structure(Formula.Deserialize("linear:Ni")).Density(5000f)
                .BoilingPointInKelvins(900f).MolarHeatCapacity(30f).Build();

            Assert.AreEqual(5000f, metal.GetDensity());
            Assert.AreEqual(900f, metal.GetBoilingPoint());
            Assert.AreEqual(30f, metal.GetMolarHeatCapacity());
        }

        [Test]
        public void Mercury_IsALiquidMetal_AndItsIonIsNotAMetal()
        {
            Assert.IsFalse(Build("linear:Hg").IsSolid());
            Assert.AreEqual(13534f, Build("linear:Hg").GetDensity(), 1f);
            Assert.IsFalse(Build("linear:Hg^2").IsSolid());
        }

        [Test]
        public void SetMoles_NewSolid_IsNotAddedToTheLiquid()
        {
            var mixture = Mixture.CreateMixture();
            mixture.AddMoles(Molecules.Water, 50, out _);
            mixture.SetMoles(Molecules.Copper, 2);

            Assert.AreEqual(2, mixture.GetMoles(Molecules.Copper));
            Assert.IsFalse(mixture.GetMixtureComposition().ContainsKey(Molecules.Copper));
        }
    }
}
