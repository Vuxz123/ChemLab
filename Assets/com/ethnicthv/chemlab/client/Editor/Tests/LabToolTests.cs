using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.chemlab.client.api.core.game;
using com.ethnicthv.chemlab.client.core.game.hand;
using com.ethnicthv.chemlab.client.editor;
using com.ethnicthv.chemlab.client.game;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace com.ethnicthv.chemlab.client.tests
{
    public class LabToolTests
    {
        private static GameObject Load(string name)
        {
            return AssetDatabase.LoadAssetAtPath<GameObject>(LabToolBuilder.ToolFolder + name + ".prefab");
        }

        private static IEnumerable<string> ContainerNames => LabToolBuilder.Containers.Select(container => container.Name).Append(LabToolBuilder.CentrifugeTube).Append(LabToolBuilder.SampleTube);

        private static IEnumerable<string> ToolNames =>
            ContainerNames.Concat(new[] { "Hot Plate", "Bunsen Burner", "Evaporating Dish", "Watch Glass", "Spoon", "Thermometer", "Test Tube Rack", "Iron Stand",
                "Titration Stand", "Pipet", "Dropper", "pH Meter", "Litmus Paper", "Crucible", "Crucible Tongs", "Flame Test Wire",
            "Separation Stand", "Filter Stand", "Condenser Stand", "Chalk", "Label Roll", "Tablet" });

        [TestCaseSource(nameof(ToolNames))]
        public void Tool_IsSolidAndCanBeTaken(string name)
        {
            var tool = Load(name);
            Assert.IsNotNull(tool, "missing prefab");
            Assert.IsEmpty(tool.GetComponentsInChildren<SpriteRenderer>(true));

            //Note: the menu that creates tools expects the parts in the first child
            var visual = tool.transform.GetChild(0);
            Assert.IsNotNull(visual.GetComponent<IInteractable>());
            Assert.AreEqual(LayerMask.NameToLayer("Draggable"), visual.gameObject.layer);
            var collider = visual.GetComponent<BoxCollider>();
            Assert.Greater(collider.size.z, 0.25f);
            Assert.AreEqual(0, collider.center.y - collider.size.y / 2, 0.01f, "does not stand on the table");
            foreach (var renderer in tool.GetComponentsInChildren<MeshRenderer>(true))
                Assert.That(renderer.sharedMaterials, Has.None.Null, renderer.name);
        }

        [TestCaseSource(nameof(ContainerNames))]
        public void Container_HoldsLiquidInItsGlass(string name)
        {
            var visual = Load(name).transform.GetChild(0);
            var shape = visual.GetComponent<Vessel>().Shape;
            var collider = visual.GetComponent<BoxCollider>();
            var (size, center) = (collider.size, collider.center);
            //Note: the lip of the beaker makes one side longer
            var farthest = Mathf.Max(size.x / 2 + Mathf.Abs(center.x), size.z / 2 + Mathf.Abs(center.z));
            Assert.Greater(shape.Bottom, 0);
            Assert.Less(shape.Bottom, 0.2f * size.y);
            Assert.Greater(shape.Top, 0.85f * size.y);
            for (var height = shape.Bottom; height < shape.Top; height += 0.05f)
            for (var side = 0; side < VesselShape.Sides; side++)
                Assert.That(shape.GetRadius(height, side), Is.InRange(0, farthest));
        }

        [Test]
        public void Containers_HaveTheVolumeOfTheirModel()
        {
            Assert.That(GetMaxVolume("Beaker"), Is.InRange(1.5f, 3.5f));
            Assert.That(GetMaxVolume("Florence Flask"), Is.InRange(0.8f, 2f));
            Assert.That(GetMaxVolume("Test Tube"), Is.InRange(0.08f, 0.3f));
        }

        [Test]
        public void MainScene_UsesOnlyTheNewTools()
        {
            var used = AssetDatabase.GetDependencies("Assets/Scenes/MainScene 1.unity", true);
            Assert.That(used, Has.None.Contains("assets/game/inst/"));
            Assert.That(used, Has.None.Contains("assets/images/inst/"));
            foreach (var name in ToolNames) Assert.That(used, Has.Member(LabToolBuilder.ToolFolder + name + ".prefab"));
        }

        [TestCase("Test Tube Rack", 6)]
        [TestCase("Iron Stand", 2)]
        [TestCase("Titration Stand", 1)]
        [TestCase("Separation Stand", 1)]
        [TestCase("Filter Stand", 1)]
        [TestCase("Condenser Stand", 1)]
        [TestCase("Hot Plate", 1)]
        public void Tool_HasPlacesForOthers(string name, int count)
        {
            Assert.AreEqual(count, Load(name).GetComponentsInChildren<ToolSlot>().Length);
        }

        private static float GetMaxVolume(string name)
        {
            return Load(name).GetComponentInChildren<BottleBehaviour>().GetMaxVolume();
        }
    }
}
