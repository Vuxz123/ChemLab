using System.Linq;
using com.ethnicthv.chemlab.client.core.renderer;
using com.ethnicthv.chemlab.client.model;
using com.ethnicthv.chemlab.engine.api.atom;
using com.ethnicthv.chemlab.engine.formula;
using com.ethnicthv.chemlab.engine.molecule;
using NUnit.Framework;
using TMPro;
using UnityEngine;

namespace com.ethnicthv.chemlab.client.tests
{
    public class ChargeDisplayTests
    {
        private static RenderProcessor Layout(string code)
        {
            return Layout(Formula.Deserialize(code));
        }

        private static RenderProcessor Layout(Formula formula)
        {
            var processor = new RenderProcessor();
            processor.AddFormula(formula, Vector3.zero);
            processor.Recalculate();
            return processor;
        }

        [TestCase("linear:O^-1S(=O)(=O)O^-1", 4, 0, 0, TestName = "Sulfate")]
        [TestCase("linear:OS(=O)(=O)O^-1", 3, 2, 0, TestName = "Hydrogensulfate, the OH is different")]
        [TestCase("linear:O^-1N^1(=O)O^-1", 3, 0, 0, TestName = "Nitrate")]
        [TestCase("linear:O^-1C(=O)O^-1", 3, 0, 0, TestName = "Carbonate")]
        [TestCase("linear:O^-1P(=O)(O^-1)O^-1", 4, 0, 0, TestName = "Phosphate")]
        [TestCase("linear:O^-1Mn=(=O)(=O)O", 4, 0, 0, TestName = "Permanganate")]
        [TestCase("linear:O=O^1O^-1", 2, 0, 0, TestName = "Ozone")]
        [TestCase("linear:CC(=O)O^-1", 2, 4, 0, TestName = "Acetate")]
        [TestCase("linear:CC~(~O^-0.5)O^-0.5", 2, 4, 0, TestName = "Acetate written with shared bonds")]
        [TestCase("benzene:N^1(=O)O^-1", 8, 6, 0, TestName = "Nitrobenzene")]
        [TestCase("linear:OS(=O)(=O)O", 0, 4, 2, TestName = "Sulfuric acid, already equal")]
        [TestCase("linear:CC(=O)OH", 0, 6, 1, TestName = "Acetic acid, really different")]
        [TestCase("linear:O=C=O", 0, 0, 2, TestName = "Carbon dioxide")]
        [TestCase("linear:ClC(Cl)(Cl)Cl", 0, 4, 0, TestName = "Tetrachloromethane")]
        [TestCase("benzene:", 6, 6, 0, TestName = "Benzene")]
        public void EqualBonds_AreDrawnTheSame(string code, int shared, int single, int twofold)
        {
            var processor = Layout(code);

            Assert.AreEqual(shared, processor.SharedBonds.Count, "shared");
            Assert.AreEqual(single, processor.SingleBonds.Count, "single");
            Assert.AreEqual(twofold, processor.DoubleBonds.Count, "double");
        }

        [Test]
        public void RegisteredIons_AreDrawnWithEqualBonds()
        {
            Assert.AreEqual(4, Layout((Formula)Molecules.Sulfate.GetFormula()).SharedBonds.Count);
            Assert.AreEqual(3, Layout((Formula)Molecules.Hydrogensulfate.GetFormula()).SharedBonds.Count);
            Assert.AreEqual(3, Layout((Formula)Molecules.Nitrate.GetFormula()).SharedBonds.Count);
            Assert.AreEqual(2 + 6, Layout((Formula)Molecules.Benzoate.GetFormula()).SharedBonds.Count);
        }

        // Charges of bonded atoms are added up, on the atom in the middle
        [TestCase("linear:Na^1", "Sodium +")]
        [TestCase("linear:Cu^2", "Copper 2+")]
        [TestCase("linear:Cl^-1", "Chlorine –")]
        [TestCase("linear:O^-2", "Oxygen 2–")]
        [TestCase("linear:N^1", "Nitrogen +")]
        [TestCase("linear:HO^-1", "Oxygen –")]
        [TestCase("benzene:O^-1", "Oxygen –")]
        [TestCase("linear:O^-1S(=O)(=O)O^-1", "Sulfur 2–")]
        [TestCase("linear:O^-1N^1(=O)O^-1", "Nitrogen –")]
        [TestCase("linear:CC~(~O^-0.5)O^-0.5", "Carbon –")]
        [TestCase("linear:N^1CC(=O)O^-1", "Carbon –, Nitrogen +", TestName = "Glycine has two separate charges")]
        [TestCase("linear:N^1Cu^-2(N^1)(N^1)N^1", "Copper 2+")]
        [TestCase("linear:N#CFe^-4(C#N)(C#N)(C#N)(C#N)C#N", "Iron 4–")]
        [TestCase("linear:O^-1Cr(=O)(=O)OCr(=O)(=O)O^-1", "Chromium –, Chromium –", TestName = "Dichromate has a charge at each end")]
        [TestCase("benzene:N^1(=O)O^-1", "", TestName = "Nitrobenzene is neutral")]
        [TestCase("linear:C^-1#O^1", "", TestName = "Carbon monoxide is neutral")]
        [TestCase("linear:HOH", "")]
        public void Charges_AreShown(string code, string expected)
        {
            var labels = Layout(code).ChargeLabels
                .Select(label => label.Atom.GetAtom().GetElement() + " " + label.Text).OrderBy(text => text);
            Assert.AreEqual(expected, string.Join(", ", labels));
        }

        [Test]
        public void Refresh_RemovesTheOldLabelsAndBonds()
        {
            var processor = Layout("linear:O^-1S(=O)(=O)O^-1");
            processor.Clear();
            processor.Refresh();
            processor.Recalculate();

            Assert.IsEmpty(processor.SharedBonds);
            Assert.IsEmpty(processor.ChargeLabels);
        }

        [Test]
        public void SharedBond_IsAFullLineAndADashedOneBetweenTheAtoms()
        {
            var processor = Layout("linear:O=O^1O^-1");
            var matrices = new MoleculeMatrices();
            matrices.BuildBonds(processor, 0.1f);
            var positions = processor.Atoms.SelectMany(entry => entry.Value).Select(model => model.Position).ToList();
            var length = ElementAtomRadius.GetBondLength(new Atom(engine.api.element.Element.Oxygen),
                new Atom(engine.api.element.Element.Oxygen));

            var lengths = matrices.SharedBonds.Select(matrix => matrix.lossyScale.y).ToList();
            Assert.AreEqual(2, lengths.Count(value => Mathf.Abs(value - length) < 0.001f), "full lines");
            Assert.GreaterOrEqual(lengths.Count(value => value < length / 4), 6, "dashes");

            foreach (var matrix in matrices.SharedBonds)
            {
                foreach (var end in new[] { Vector3.zero, Vector3.up })
                {
                    var point = matrix.MultiplyPoint(end);
                    Assert.LessOrEqual(positions.Min(position => Vector3.Distance(position, point)), length / 2 + 0.1f);
                }
            }
        }

        [TestCase("+")]
        [TestCase("–")]
        [TestCase("2+")]
        [TestCase("3–")]
        public void LabelMesh_IsCenteredWithOneQuadForEachCharacter(string text)
        {
            var mesh = ChargeLabelMesh.Create(text, TMP_Settings.defaultFontAsset);

            Assert.AreEqual(4 * text.Length, mesh.vertexCount);
            Assert.AreEqual(6 * text.Length, mesh.triangles.Length);
            Assert.AreEqual(0, mesh.bounds.center.x, 0.05f);
            Assert.AreEqual(0, mesh.bounds.center.y, 0.3f);
            Assert.That(mesh.bounds.size.x, Is.InRange(0.2f, 2f));
            Assert.IsTrue(mesh.uv.All(uv => uv.x is >= 0 and <= 1 && uv.y is >= 0 and <= 1));
            Object.DestroyImmediate(mesh);
        }

        private static Vector2 GetPlace(string code, Quaternion camera, out RenderProcessor processor)
        {
            processor = Layout(code);
            using var labels = new ChargeLabelRenderer();
            labels.Build(processor);
            var matrix = labels.GetMatrix(0, camera * new Vector3(0, 0, -1000), camera);
            Assert.AreEqual(0, Quaternion.Angle(camera, matrix.rotation), 0.1f);
            return Quaternion.Inverse(camera) * (Vector3)matrix.GetColumn(3);
        }

        [TestCase("linear:Na^1", 0, 0)]
        [TestCase("linear:Na^1", 40, 130)]
        [TestCase("linear:Cl^-1", -80, 250)]
        public void Label_IsUsuallyAtTheUpperRight(string code, float pitch, float yaw)
        {
            var place = GetPlace(code, Quaternion.Euler(pitch, yaw, 0), out _);
            Assert.Greater(place.x, 0.3f);
            Assert.Greater(place.y, 0.3f);
        }

        [Test]
        public void Label_DoesNotJumpWhileTheMoleculeTurns()
        {
            using var labels = new ChargeLabelRenderer();
            labels.Build(Layout("linear:O^-1P(=O)(O^-1)O^-1"));
            var changes = 0;
            Vector2? last = null;
            for (var yaw = 0f; yaw < 360; yaw += 2)
            {
                var camera = Quaternion.Euler(20, yaw, 0);
                var matrix = labels.GetMatrix(0, camera * new Vector3(0, 0, -1000), camera, 1 / 60f);
                Vector2 place = Quaternion.Inverse(camera) * (Vector3)matrix.GetColumn(3);
                if (last.HasValue && Vector2.Distance(place, last.Value) > 0.35f) changes++;
                last = place;
            }

            Assert.AreEqual(0, changes);
        }

        [TestCase("linear:N^1", 0, 0)]
        [TestCase("linear:N^1", 30, 60)]
        [TestCase("linear:O^-1S(=O)(=O)O^-1", 0, 0)]
        [TestCase("linear:O^-1S(=O)(=O)O^-1", 20, -50)]
        [TestCase("linear:O^-1P(=O)(O^-1)O^-1", 0, 0)]
        [TestCase("linear:O^-1N^1(=O)O^-1", 0, 0)]
        [TestCase("linear:N^1Cu^-2(N^1)(N^1)N^1", 0, 0)]
        [TestCase("linear:N#CFe^-4(C#N)(C#N)(C#N)(C#N)C#N", 0, 0)]
        [TestCase("benzene:O^-1", 0, 0)]
        public void Label_IsNotCoveredByOtherAtoms(string code, float pitch, float yaw)
        {
            var camera = Quaternion.Euler(pitch, yaw, 0);
            var place = GetPlace(code, camera, out var processor);
            foreach (var atom in processor.Atoms.SelectMany(entry => entry.Value))
            {
                var seen = (Vector2)(Quaternion.Inverse(camera) * atom.Position);
                Assert.Greater(Vector2.Distance(place, seen), atom.Radius + 0.35f, atom.GetAtom().ToString());
            }
        }
    }
}
