using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.chemlab.client.api.core.game;
using com.ethnicthv.chemlab.client.core.game.hand;
using com.ethnicthv.chemlab.client.editor;
using com.ethnicthv.chemlab.client.game.label;
using com.ethnicthv.chemlab.client.game.tool;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace com.ethnicthv.chemlab.client.tests
{
    public class LabelTests
    {
        private static readonly Vector2 Size = new(1.6f, 0.7f);

        private readonly List<GameObject> _things = new();

        [TearDown]
        public void TearDown()
        {
            _things.ForEach(Object.DestroyImmediate);
            _things.Clear();
        }

        private static IEnumerable<string> Named =>
            LabToolBuilder.Containers.Select(container => container.Name).Append(LabToolBuilder.CentrifugeTube).Append("Evaporating Dish");

        [TestCaseSource(nameof(Named))]
        public void Name_IsOnTheGlass(string name)
        {
            var tool = Load(LabToolBuilder.ToolFolder + name + ".prefab");
            var label = tool.GetComponentInChildren<Sticker>();
            Assert.IsNotNull(label, "no label");
            Assert.AreEqual("", label.Text);
            var box = tool.GetComponentInChildren<BoxCollider>();
            var inside = new Bounds(box.center, box.size + 0.1f * Vector3.one);
            foreach (var point in label.Shape.CreatePaper().vertices)
                Assert.IsTrue(inside.Contains(box.transform.InverseTransformPoint(label.transform.TransformPoint(point))));
            Assert.Greater(Vector3.Dot(label.transform.forward, Vector3.forward), 0.5f, "not at the front");
        }

        [TestCaseSource(nameof(Named))]
        public void Glass_CanBeReadInABuild(string name)
        {
            var parts = Load(LabToolBuilder.ToolFolder + name + ".prefab").GetComponentsInChildren<MeshFilter>()
                .Where(part => part.sharedMesh != null).ToList();
            Assert.IsNotEmpty(parts);
            foreach (var part in parts) Assert.IsTrue(part.sharedMesh.isReadable, part.name);
        }

        [Test]
        public void Label_IsBentAroundRoundThings()
        {
            Assert.IsTrue(TryStick(PrimitiveType.Cylinder, Vector3.back, out var shape));
            var middle = shape.Bend(Vector3.zero);
            var edge = shape.Bend(new Vector3(0.4f * shape.Size.x, 0));
            Assert.Greater(edge.z, middle.z + 0.05f);
            Assert.Less(shape.Bend(new Vector3(0, 0, -0.1f)).z, middle.z, "the text is in front of the paper");
        }

        [Test]
        public void Label_IsFlatOnFlatThings()
        {
            Assert.IsTrue(TryStick(PrimitiveType.Cube, Vector3.back, out var shape));
            Assert.AreEqual(Size, shape.Size);
            Assert.AreEqual(shape.Bend(Vector3.zero).z, shape.Bend(0.5f * Size).z, 1e-4f);
        }

        [Test]
        public void Label_LiesOnATable()
        {
            Assert.IsTrue(TryStick(PrimitiveType.Cube, Vector3.up, out var shape));
            Assert.AreEqual(1, shape.Pose.up.z, 1e-3f, "the letters are upside down");
        }

        [Test]
        public void Label_NeedsRoom()
        {
            var cube = Create(PrimitiveType.Cube);
            cube.transform.localScale = 0.1f * Vector3.one;
            Physics.SyncTransforms();
            Assert.IsFalse(LabelRoll.TryFindPlace(cube.GetComponent<Collider>(), new Ray(10 * Vector3.back, Vector3.forward), out _, out _));
        }

        [Test]
        public void Letters_AreInFrontOfThePaper()
        {
            Assert.IsTrue(TryStick(PrimitiveType.Cylinder, Vector3.back, out var shape));
            var owner = _things.Last().transform;
            var label = LoadRoll().Stick(LabelSurface.FindOwner(owner.GetComponent<Collider>()), shape, "HCl 0.1 M");
            _things.Add(label.gameObject);
            var text = label.GetComponentInChildren<TextMeshPro>();
            text.ForceMeshUpdate();
            var letters = text.textInfo.characterInfo.Take(text.textInfo.characterCount).Where(letter => letter.isVisible).ToList();
            Assert.AreEqual(7, letters.Count);
            var vertices = text.textInfo.meshInfo[0].vertices;
            var depths = letters.Select(letter => vertices[letter.vertexIndex].z).ToList();
            Assert.Greater(depths[0], depths[3] + 0.02f, "the letters are not bent");
        }

        [TestCase("Substance Jar")]
        [TestCase("Beaker")]
        public void Letters_AreNotCutByTheEdgesOfTheGlass(string name)
        {
            var tool = Load(name == "Beaker" ? LabToolBuilder.ToolFolder + "Beaker.prefab" : LabRoomBuilder.JarPath);
            var label = tool.GetComponentInChildren<Sticker>();
            label.Stick(label.transform.parent, new LabelShape(new Pose(label.transform.position, label.transform.rotation),
                label.Shape.Size, label.Shape.CreatePaper().vertices.Take(LabelShape.PointCount).ToArray()));
            label.Text = "Copper(II) Oxide";
            var text = label.GetComponentInChildren<TextMeshPro>();
            text.ForceMeshUpdate();
            var vertices = text.textInfo.meshInfo[0].vertices;
            foreach (var letter in text.textInfo.characterInfo.Take(text.textInfo.characterCount).Where(letter => letter.isVisible))
            {
                var corners = vertices.Skip(letter.vertexIndex).Take(4).ToArray();
                var middle = (corners[0] + corners[2]) / 2;
                var flat = (letter.bottomLeft + letter.topRight) / 2;
                Assert.Less(middle.z, GetDepth(flat) - 0.005f, letter.character.ToString());
            }

            float GetDepth(Vector3 flat) => label.Shape.Bend(new Vector3(flat.x, flat.y)).z;
        }

        [Test]
        public void Letters_CanHaveAccents()
        {
            var font = AssetDatabase.LoadAssetAtPath<GameObject>(LabelPath).GetComponentInChildren<TextMeshPro>().font;
            Assert.IsTrue(font.HasCharacters("Nước cất, dung dịch đỏ, ống thử", out _, true, true));
        }

        [Test]
        public void Label_WithoutTextIsNotShown()
        {
            var label = Load(LabelPath).GetComponent<Sticker>();
            label.Text = "Acid";
            Assert.IsTrue(label.transform.GetChild(0).gameObject.activeSelf);
            label.Text = "";
            Assert.IsFalse(label.transform.GetChild(0).gameObject.activeSelf);
        }

        [Test]
        public void Tooltip_HasTheTextsOfTheLabels()
        {
            var beaker = Load(LabToolBuilder.ToolFolder + "Beaker.prefab");
            var visual = beaker.transform.GetChild(0);
            Physics.SyncTransforms();
            var ray = new Ray(new Vector3(0, 1.2f, -10), Vector3.forward);
            Assert.IsTrue(LabelSurface.Of(visual.GetComponent<Collider>()).TryHit(ray, 32, out var point, out var normal), "missed");
            Assert.IsTrue(LabelRoll.TryFindPlace(visual.GetComponent<Collider>(), ray, out var owner, out var shape), $"{point:F3} {normal:F3}");
            Assert.AreEqual(visual, owner);
            LoadRoll().Stick(owner, shape, "Waste");
            Assert.AreEqual("Waste", ToolDescription.GetLabels(visual.gameObject));
            Assert.AreEqual("Beaker", ToolDescription.Get(visual.gameObject).Replace("(Clone)", ""), "it does not tell the contents");
            Assert.AreEqual("Waste", Sticker.FindAt(visual.GetComponent<Collider>(), ray).Text);
            Assert.IsNull(Sticker.FindAt(visual.GetComponent<Collider>(), new Ray(new Vector3(0, 1.2f, 10), Vector3.back)), "from behind");
        }

        [Test]
        public void HotPlate_ShowsTheTemperatureOnItsScreen()
        {
            var plate = Load(LabToolBuilder.ToolFolder + "Hot Plate.prefab").transform.GetChild(0);
            var screen = plate.Find("Screen");
            var text = plate.Find("Temperature").GetComponent<TextMeshPro>();
            var place = screen.InverseTransformPoint(text.transform.position);
            Assert.AreEqual(0, place.x, 0.01f);
            Assert.AreEqual(0, place.y, 0.01f);
            //Note: just in front of it
            Assert.That(Vector3.Distance(screen.position, text.transform.position) - screen.localScale.z / 2, Is.InRange(0, 0.02f));
            text.text = "1200 \u00b0C";
            var size = text.GetPreferredValues();
            Assert.Less(size.x, screen.localScale.x);
            Assert.Less(size.y, screen.localScale.y);
        }

        private const string LabelPath = "Assets/com/ethnicthv/assets/game/label/Label.prefab";

        private bool TryStick(PrimitiveType type, Vector3 side, out LabelShape shape)
        {
            var thing = Create(type);
            thing.transform.localScale = 2 * Vector3.one;
            Physics.SyncTransforms();
            //Note: a little from the front, so that there is a direction on a table
            var ray = new Ray(10 * side, -side + (side == Vector3.up ? 0.01f * Vector3.forward : Vector3.zero));
            return Cover(thing, ray, out shape);
        }

        private static bool Cover(GameObject thing, Ray ray, out LabelShape shape)
        {
            var surface = LabelSurface.Of(thing.GetComponent<Collider>());
            shape = null;
            if (!surface.TryHit(ray, 20, out var point, out var normal)) return false;
            return surface.TryCover(point, normal, Mathf.Abs(normal.y) > 0.9f ? Vector3.forward : Vector3.up, Size, out shape);
        }

        private GameObject Create(PrimitiveType type)
        {
            var thing = GameObject.CreatePrimitive(type);
            _things.Add(thing);
            return thing;
        }

        private GameObject Load(string path)
        {
            var thing = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path));
            _things.Add(thing);
            return thing;
        }

        private LabelRoll LoadRoll()
        {
            return Load(LabToolBuilder.ToolFolder + "Label Roll.prefab").GetComponentInChildren<LabelRoll>();
        }
    }
}
