using System.Collections.Generic;
using com.ethnicthv.chemlab.client.game.room;
using NUnit.Framework;
using UnityEngine;

namespace com.ethnicthv.chemlab.client.tests
{
    public class ShelfTests
    {
        private readonly List<GameObject> _objects = new();

        [TearDown]
        public void TearDown()
        {
            _objects.ForEach(Object.DestroyImmediate);
            _objects.Clear();
        }

        [Test]
        public void FindRoom_StartsInTheMiddle()
        {
            Assert.IsTrue(Shelf.TryFindRoom(10, 2, new List<(float, float)>(), out var center));
            Assert.AreEqual(0, center, 0.001f);
        }

        [Test]
        public void FindRoom_TakesTheNearestFreePlace()
        {
            Assert.IsTrue(Shelf.TryFindRoom(10, 2, new List<(float, float)> { (-1, 1.5f) }, out var center));
            Assert.AreEqual(-2 - Shelf.Gap, center, 0.001f);
        }

        [Test]
        public void FindRoom_BetweenOtherTools()
        {
            var occupied = new List<(float, float)> { (-5, -1.5f), (1.5f, 5) };
            Assert.IsTrue(Shelf.TryFindRoom(10, 2, occupied, out var center));
            Assert.AreEqual(0, center, 0.001f);
            Assert.IsFalse(Shelf.TryFindRoom(10, 2.9f, occupied, out _));
        }

        [Test]
        public void FindRoom_NeverLeavesTheShelf()
        {
            Assert.IsFalse(Shelf.TryFindRoom(3, 3.5f, new List<(float, float)>(), out _));
            Assert.IsFalse(Shelf.TryFindRoom(4, 2, new List<(float, float)> { (-1, 1) }, out _));
        }

        [Test]
        public void TryPlace_PutsToolsNextToEachOther()
        {
            var shelf = CreateShelf(new Vector3(8, 4, 4), new Vector3(20, 5, 30), 90);
            var (first, second) = (CreateTool(Vector3.one * 2), CreateTool(Vector3.one * 2));
            Assert.IsTrue(shelf.TryPlace(first.transform, first.GetComponentInChildren<BoxCollider>()));
            Assert.IsTrue(shelf.TryPlace(second.transform, second.GetComponentInChildren<BoxCollider>()));
            Assert.AreEqual(5, first.transform.position.y, 0.01f);
            Assert.AreEqual(5, second.transform.position.y, 0.01f);
            Assert.AreEqual(20, second.transform.position.x, 0.01f);
            Assert.AreEqual(2 + Shelf.Gap, Mathf.Abs(first.transform.position.z - second.transform.position.z), 0.02f);
        }

        [Test]
        public void TryPlace_RefusesToolsThatAreTooBig()
        {
            var shelf = CreateShelf(new Vector3(8, 4, 4), Vector3.zero, 0);
            foreach (var size in new[] { new Vector3(1, 5, 1), new Vector3(9, 1, 1), new Vector3(1, 1, 5) })
            {
                var tool = CreateTool(size);
                tool.transform.position = Vector3.one * 100;
                Assert.IsFalse(shelf.TryPlace(tool.transform, tool.GetComponentInChildren<BoxCollider>()));
                Assert.AreEqual(Vector3.one * 100, tool.transform.position);
            }
        }

        private Shelf CreateShelf(Vector3 size, Vector3 position, float angle)
        {
            var shelf = new GameObject("Shelf").AddComponent<Shelf>();
            _objects.Add(shelf.gameObject);
            shelf.transform.SetPositionAndRotation(position, Quaternion.Euler(0, angle, 0));
            shelf.Setup(size, true);
            return shelf;
        }

        private GameObject CreateTool(Vector3 size)
        {
            var tool = new GameObject("Tool");
            _objects.Add(tool);
            tool.transform.position = Vector3.left * 50;
            var visual = new GameObject("Visual") { layer = LayerMask.NameToLayer("Draggable") };
            visual.transform.SetParent(tool.transform, false);
            var box = visual.AddComponent<BoxCollider>();
            box.size = size;
            box.center = Vector3.up * size.y / 2;
            return tool;
        }
    }
}
