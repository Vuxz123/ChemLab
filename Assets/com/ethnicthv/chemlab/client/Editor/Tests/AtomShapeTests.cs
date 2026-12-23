using System.Linq;
using com.ethnicthv.chemlab.client.core.renderer;
using com.ethnicthv.chemlab.engine.api.element;
using com.ethnicthv.chemlab.engine.formula;
using NUnit.Framework;
using UnityEngine;

namespace com.ethnicthv.chemlab.client.tests
{
    /// <summary>
    /// The angles around the metal, or else the atom with the most bonds, from the smallest to the largest.
    /// </summary>
    public class AtomShapeTests
    {
        private const string SquarePlanar = "90 90 90 90 180 180";
        private const string Tetrahedron = "109 109 109 109 109 109";
        private const string Bipyramid = "90 90 90 90 90 90 120 120 120 180";
        private const string Octahedron = "90 90 90 90 90 90 90 90 90 90 90 90 180 180 180";

        private static (Vector3 Direction, Element Element)[] GetNeighbors(string code)
        {
            var formula = Formula.Deserialize(code);
            var processor = new RenderProcessor();
            processor.AddFormula(formula, Vector3.zero);
            processor.Recalculate();
            var positions = processor.Atoms.SelectMany(entry => entry.Value)
                .ToDictionary(model => model.GetAtom(), model => model.Position);

            var all = positions.Values.ToList();
            for (var i = 0; i < all.Count; i++)
            for (var j = 0; j < i; j++)
                Assert.Greater(Vector3.Distance(all[i], all[j]), 1f, "Atoms overlap in " + code);

            var center = formula.GetAtoms()
                .OrderBy(atom => atom.GetProperty().Group == ElementGroup.Metals ? 0 : 1)
                .ThenByDescending(atom => formula.GetAtomBonds(atom).Count).First();
            return formula.GetAtomBonds(center).Select(bond => bond.GetDestinationAtom())
                .Select(atom => (positions[atom] - positions[center], atom.GetElement())).ToArray();
        }

        [TestCase("linear:FXeF", "180", TestName = "XeF2, linear")]
        [TestCase("linear:II^-1I", "180", TestName = "Triiodide, linear")]
        [TestCase("linear:ClSnCl", "120", TestName = "SnCl2, bent")]
        [TestCase("linear:O=N*=O", "134", TestName = "NO2, bent by a single electron")]
        [TestCase("linear:O=S=O", "120", TestName = "SO2, bent")]
        [TestCase("linear:O=C=O", "180", TestName = "CO2, linear")]
        [TestCase("linear:FB(F)F", "120 120 120", TestName = "BF3, flat")]
        [TestCase("linear:O^1", "109 109 109", TestName = "Hydronium, pyramid")]
        [TestCase("linear:O^-1S(=O)O^-1", "109 109 109", TestName = "Sulfite, pyramid")]
        [TestCase("linear:FCl(F)F", "90 90 180", TestName = "ClF3, T")]
        [TestCase("linear:FB^-1(F)(F)F", Tetrahedron, TestName = "Tetrafluoroborate")]
        [TestCase("linear:FS(F)(F)F", "90 90 90 90 120 180", TestName = "SF4, seesaw")]
        [TestCase("linear:FXe(F)(F)F", SquarePlanar, TestName = "XeF4, square")]
        [TestCase("linear:ClP(Cl)(Cl)(Cl)Cl", Bipyramid, TestName = "PCl5, bipyramid")]
        [TestCase("linear:P(Cl)(Cl)(Cl)(Cl)Cl", Bipyramid, TestName = "PCl5 from its center")]
        [TestCase("linear:FBr(F)(F)(F)F", "90 90 90 90 90 90 90 90 180 180", TestName = "BrF5, square pyramid")]
        [TestCase("linear:FS(F)(F)(F)(F)F", Octahedron, TestName = "SF6, octahedron")]
        [TestCase("linear:ClSb^-3(Cl)(Cl)(Cl)(Cl)Cl", Octahedron, TestName = "SbCl6 3-, octahedron")]
        [TestCase("linear:FI(F)(F)(F)(F)(F)F", "72 72 72 72 72 90 90 90 90 90 90 90 90 90 90 144 144 144 144 144 180",
            TestName = "IF7, pentagonal bipyramid")]
        // Metals: the free electrons do not take a place
        [TestCase("linear:ClHgCl", "180", TestName = "HgCl2, linear")]
        [TestCase("linear:N^1Ag^-1N^1", "180", TestName = "Diamminesilver, linear")]
        [TestCase("linear:ClFe(Cl)Cl", "120 120 120", TestName = "FeCl3, flat")]
        [TestCase("linear:N^1Zn^-2(N^1)(N^1)N^1", Tetrahedron, TestName = "Tetraamminezinc")]
        [TestCase("linear:ClCu^-2(Cl)(Cl)Cl", Tetrahedron, TestName = "CuCl4 2-")]
        [TestCase("linear:ClNi^-2(Cl)(Cl)Cl", Tetrahedron, TestName = "NiCl4 2-")]
        [TestCase("linear:O^-1Mn=(=O)(=O)O", Tetrahedron, TestName = "Permanganate")]
        [TestCase("linear:N^1Cu^-2(N^1)(N^1)N^1", SquarePlanar, TestName = "Tetraamminecopper, square")]
        [TestCase("linear:N#CNi^-2(C#N)(C#N)C#N", SquarePlanar, TestName = "Tetracyanonickelate, square")]
        [TestCase("linear:ClPt^-2(Cl)(N^1)N^1", SquarePlanar, TestName = "Diamminedichloroplatinum, square")]
        [TestCase("linear:ClAu^-1(Cl)(Cl)Cl", SquarePlanar, TestName = "AuCl4 -, square")]
        [TestCase("linear:O=C=Fe=(=C=O)(=C=O)(=C=O)C=O", Bipyramid, TestName = "Iron pentacarbonyl")]
        [TestCase("linear:N#CFe^-4(C#N)(C#N)(C#N)(C#N)C#N", Octahedron, TestName = "Hexacyanoferrate")]
        [TestCase("linear:O^1Fe^-3(O^1)(O^1)(O^1)(O^1)O^1", Octahedron, TestName = "Hexaaquairon")]
        public void CentralAtom_HasTheRightShape(string code, string expected)
        {
            var directions = GetNeighbors(code).Select(neighbor => neighbor.Direction).ToList();
            var angles = directions.SelectMany((first, i) => directions.Skip(i + 1)
                .Select(second => Mathf.RoundToInt(Vector3.Angle(first, second)))).OrderBy(angle => angle);
            Assert.AreEqual(expected, string.Join(" ", angles));
        }

        // Less electronegative atoms and double bonds need more room, which is around the middle
        [TestCase("linear:FP(F)(F)(Cl)Cl", Element.Chlorine, 120)]
        [TestCase("linear:ClP(Cl)(F)(F)F", Element.Chlorine, 120)]
        [TestCase("linear:O=Xe(=O)(F)F", Element.Oxygen, 120)]
        [TestCase("linear:FXe=(=O)(F)O", Element.Oxygen, 120)]
        public void Bipyramid_PutsLargeGroupsAroundTheMiddle(string code, Element element, int expected)
        {
            var pair = GetNeighbors(code).Where(neighbor => neighbor.Element == element).ToList();
            Assert.AreEqual(2, pair.Count);
            Assert.AreEqual(expected, Vector3.Angle(pair[0].Direction, pair[1].Direction), 0.5f);
        }

        [Test]
        public void ManyBonds_AreSpreadWithoutOverlap()
        {
            Assert.AreEqual(8, GetNeighbors("linear:FXe^-2(F)(F)(F)(F)(F)(F)F").Length);
            Assert.AreEqual(9, GetNeighbors("linear:HRe^-2(H)(H)(H)(H)(H)(H)(H)H").Length);
        }
    }
}
