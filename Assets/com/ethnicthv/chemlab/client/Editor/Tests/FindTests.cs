using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.chemlab.client.game.find;
using com.ethnicthv.chemlab.client.game.room;
using com.ethnicthv.chemlab.client.ui.hand;
using NUnit.Framework;
using UnityEngine;

namespace com.ethnicthv.chemlab.client.tests
{
    public class FindTests
    {
        private static readonly Vector2 Screen = new(1920, 1080);
        private const float Margin = 100;

        private readonly List<GameObject> _objects = new();

        [TearDown]
        public void TearDown()
        {
            _objects.ForEach(Object.DestroyImmediate);
            _objects.Clear();
        }

        private FoundItem Create(string name, float distance, string formula = null)
        {
            var place = new GameObject(name);
            place.transform.position = Vector3.right * distance;
            _objects.Add(place);
            return new FoundItem(name, formula, place.transform, true);
        }

        [Test]
        public void KeepNearest_ShowsEveryKindOnce()
        {
            var items = FoundItem.KeepNearest(new[] { Create("Test Tube", 60), Create("beaker", 30), Create("Test Tube", 15) }, Vector3.zero);
            Assert.That(items.Select(item => item.Name), Is.EqualTo(new[] { "beaker", "Test Tube" }));
            Assert.AreEqual(1, items[1].Distance, 1e-4f);
            Assert.AreEqual(2, items[1].Count);
            Assert.AreEqual(1, items[0].Count);
        }

        [TestCase("ben", "Benzene")]
        [TestCase("C6H6", "Benzene")]
        [TestCase(" flask ", "Florence Flask")]
        public void Search_FindsNamesAndFormulas(string text, string expected)
        {
            var items = new[] { Create("Florence Flask", 1), Create("Benzene", 1, "H6C6"), Create("Water", 1, "H2O") };
            var found = NameSearch.Find(items, text, item => item.Name, item => item.Formula);
            Assert.That(found.Select(item => item.Name), Is.EqualTo(new[] { expected }));
        }

        [Test]
        public void Marker_IsAtAVisibleThing()
        {
            var place = MarkerPlace.Find(new Vector3(0.75f, 0.5f, 10), Screen, Margin);
            Assert.IsFalse(place.IsOutside);
            Assert.AreEqual(480, place.Position.x, 0.01f);
            Assert.AreEqual(0, place.Position.y, 0.01f);
        }

        [TestCase(1.8f, 0.5f, 5, 1, 0)]
        [TestCase(-3, 0.5f, 5, -1, 0)]
        [TestCase(0.5f, 4, 5, 0, 1)]
        //Note: behind the player everything is mirrored
        [TestCase(0.9f, 0.5f, -5, -1, 0)]
        [TestCase(0.1f, 0.9f, -5, 1, 0)]
        [TestCase(0.5f, 0.5f, -5, 1, 0)]
        public void Marker_StaysAtTheEdgeOnTheRightSide(float x, float y, float z, int sideX, int sideY)
        {
            var place = MarkerPlace.Find(new Vector3(x, y, z), Screen, Margin);
            Assert.IsTrue(place.IsOutside);
            Assert.AreEqual(sideX * (Screen.x / 2 - Margin), place.Position.x, 0.5f);
            Assert.AreEqual(sideY * (Screen.y / 2 - Margin), place.Position.y, 0.5f);
        }
    }
}
