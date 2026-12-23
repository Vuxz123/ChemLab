using System.Linq;
using com.ethnicthv.chemlab.engine.api.element;
using com.ethnicthv.chemlab.engine.formula;
using NUnit.Framework;

namespace com.ethnicthv.chemlab.engine.tests
{
    public class DoubleBondSideTests
    {
        private static string Write(string code) => Formula.Deserialize("linear:" + code).Serialize();

        [TestCase("CC=zCC")]
        [TestCase("CC=eCC")]
        [TestCase("ClC=zCCl")]
        [TestCase("CC=zC(Cl)C")]
        [TestCase("CC=zNOH")]
        [TestCase("CCC=zCC=eCC")]
        [TestCase("OC(=O)C=zCC(=O)OH")]
        [TestCase("C1=CC=C(C=C1)C=eCC2=CC=CC=C2")]
        public void Side_IsKeptWhenItIsWritten(string code)
        {
            var written = Write(code);
            Assert.AreEqual(code.Count(c => c is 'z'), written.Split(':')[1].Count(c => c is 'z'), written);
            Assert.AreEqual(code.Count(c => c is 'e'), written.Split(':')[1].Count(c => c is 'e'), written);
            Assert.AreEqual(written, Formula.Deserialize(written).Serialize());
        }

        [Test]
        public void Sides_AreDifferentMolecules()
        {
            Assert.AreEqual(3, new[] { "CC=zCC", "CC=eCC", "CC=CC" }.Select(Write).Distinct().Count());
        }

        [TestCase("CC=zCC", "C(=zCC)C")]
        [TestCase("CC=zCC=eCC", "CC=eCC=zCC")]
        [TestCase("CC=zC(Cl)C", "C(=zCC)(Cl)C")]
        [TestCase("ClC=eCC", "CC=eCCl")]
        public void Side_DoesNotDependOnTheWriting(string first, string second)
        {
            Assert.AreEqual(Write(first), Write(second));
        }

        //Note: turned around, these are the same
        [TestCase("C=zC", "C=C")]
        [TestCase("CC=zC(C)C", "CC=C(C)C")]
        [TestCase("C1CCCC=eC1", "C1CCCC=C1")]
        public void Side_IsLeftOutWhenThereIsOnlyOne(string code, string expected)
        {
            Assert.AreEqual(Write(expected), Write(code));
        }

        [Test]
        public void ReplacedHydrogen_DoesNotTurnTheMolecule()
        {
            var butene = Formula.Deserialize("linear:CC=zCC");
            var carbon = butene.GetAtoms().First(atom => atom.GetElement() == Element.Carbon &&
                butene.GetAtomBonds(atom).Count == 3);
            var hydrogen = butene.GetAtomBonds(carbon).Select(bond => bond.GetDestinationAtom())
                .First(atom => atom.GetElement() == Element.Hydrogen);

            //Note: bromine comes before the methyl on the other side of it, so it is written the other way now
            Assert.AreEqual(Write("CC=eC(Br)C"),
                butene.ReplaceHydrogen(hydrogen, Formula.Deserialize("linear:HBr")).Serialize());
        }

        [Test]
        public void Clone_KeepsTheSide()
        {
            var clone = (Formula)Formula.Deserialize("linear:CC=zCC").Clone();
            Assert.AreEqual(Write("CC=zCC"), clone.Serialize());
        }
    }
}
