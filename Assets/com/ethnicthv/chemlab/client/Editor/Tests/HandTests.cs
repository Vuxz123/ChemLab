using System;
using System.Collections.Generic;
using com.ethnicthv.chemlab.client.api.core.game;
using com.ethnicthv.chemlab.client.core.game.hand;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace com.ethnicthv.chemlab.client.tests
{
    public class HandTests
    {
        private class FakeTool : MonoBehaviour, IInteractable
        {
            public void OnInteract() { }
            public List<(string name, Action onClick)> GetOptions() => new();
            public void OnHover() { }
            public (GameObject panelObject, Action<GameObject> setupFunction) GetHoverPanel() => (null, null);
            public Transform GetMainTransform() => transform.parent;
            public void OnDrop(GameObject other) { }
            public List<(string name, Action onClick)> GetDropOptions(GameObject other) => null;
        }

        private readonly List<GameObject> _objects = new();
        private PlayerHand _hand;

        [SetUp]
        public void SetUp()
        {
            _hand = new PlayerHand(LayerMask.GetMask("Draggable"), LayerMask.GetMask("Table"));
            CreateBox("Table", "Table", new Vector3(500, 499, 500), new Vector3(20, 2, 20));
        }

        [TearDown]
        public void TearDown()
        {
            _objects.ForEach(Object.DestroyImmediate);
            _objects.Clear();
        }

        private GameObject CreateBox(string name, string layer, Vector3 position, Vector3 size)
        {
            var box = new GameObject(name) { layer = LayerMask.NameToLayer(layer) };
            box.transform.position = position;
            box.AddComponent<BoxCollider>().size = size;
            _objects.Add(box);
            return box;
        }

        private Transform CreateTool(Vector3 position, float width = 2)
        {
            var root = new GameObject("Tool").transform;
            root.position = position;
            _objects.Add(root.gameObject);
            var visual = CreateBox("Visual", "Draggable", position, Vector3.one * width);
            visual.GetComponent<BoxCollider>().center = Vector3.up * width / 2;
            visual.transform.SetParent(root);
            visual.AddComponent<FakeTool>();
            return root;
        }

        private static GameObject Visual(Transform tool) => tool.GetChild(0).gameObject;

        private static RaycastHit LookDownAt(float x, float z)
        {
            Physics.SyncTransforms();
            Assert.IsTrue(Physics.Raycast(new Vector3(x, 520, z), Vector3.down, out var hit, 40));
            return hit;
        }

        [Test]
        public void Take_OnlyOneTool()
        {
            var (first, second) = (CreateTool(new Vector3(500, 500, 500)), CreateTool(new Vector3(505, 500, 500)));
            Assert.IsTrue(_hand.TryTake(Visual(first)));
            Assert.AreEqual(first, _hand.Held);
            Assert.IsFalse(_hand.TryTake(Visual(second)));
            Assert.AreEqual(first, _hand.Held);
        }

        [Test]
        public void Take_NotTheFurniture()
        {
            Assert.IsFalse(_hand.TryTake(_objects[0]));
            Assert.IsTrue(_hand.IsEmpty);
        }

        [Test]
        public void HeldTool_IsNotInTheWay()
        {
            var tool = CreateTool(new Vector3(500, 500, 500));
            _hand.TryTake(Visual(tool));
            Assert.AreEqual("Table", LookDownAt(500, 500).collider.name);
        }

        [Test]
        public void Put_StandsWhereThePlayerLooksAndCanBeTakenAgain()
        {
            var tool = CreateTool(new Vector3(500, 500, 500));
            _hand.TryTake(Visual(tool));
            Assert.IsTrue(_hand.TryPut(LookDownAt(504, 503), 80, out _));
            Assert.IsTrue(_hand.IsEmpty);
            Assert.That(Vector3.Distance(new Vector3(504, 500, 503), tool.position), Is.LessThan(0.01f));
            Assert.AreEqual(90, tool.eulerAngles.y, 0.1f, "not along the table");
            Assert.AreEqual("Visual", LookDownAt(504, 503).collider.name);
            Assert.IsTrue(_hand.TryTake(Visual(tool)));
        }

        [Test]
        public void Put_NotIntoAnotherTool()
        {
            var tool = CreateTool(new Vector3(500, 500, 500));
            CreateTool(new Vector3(504, 500, 500));
            _hand.TryTake(Visual(tool));
            Assert.IsFalse(_hand.TryPut(LookDownAt(502.5f, 500), 0, out var problem));
            Assert.IsNotNull(problem);
            Assert.AreEqual(tool, _hand.Held);
        }

        [Test]
        public void Put_NotOnAWall()
        {
            var tool = CreateTool(new Vector3(500, 500, 500));
            CreateBox("Wall", "Table", new Vector3(505, 505, 500), new Vector3(1, 10, 10));
            _hand.TryTake(Visual(tool));
            Physics.SyncTransforms();
            Assert.IsTrue(Physics.Raycast(new Vector3(500, 505, 500), Vector3.right, out var hit, 10));
            Assert.IsFalse(_hand.TryPut(hit, 0, out _));
        }

        [Test]
        public void Put_IntoAMovingPart_MovesWithIt()
        {
            var drawer = CreateBox("Drawer", "Table", new Vector3(500, 501, 500), new Vector3(6, 0.5f, 6));
            drawer.AddComponent<MovingSurface>();
            var tool = CreateTool(new Vector3(507, 500, 500));
            _hand.TryTake(Visual(tool));
            Assert.IsTrue(_hand.TryPut(LookDownAt(500, 500), 0, out _));
            drawer.transform.position += Vector3.back * 3;
            Assert.AreEqual(497, tool.position.z, 0.01f);
            Assert.IsTrue(_hand.TryTake(Visual(tool)));
            drawer.transform.position += Vector3.back * 3;
            Assert.AreEqual(497, tool.position.z, 0.01f, "still in the drawer");
        }

        private (Transform Machine, ToolSlot Slot) CreateMachine(float width)
        {
            var machine = CreateBox("Machine", "Table", new Vector3(500, 501, 500), new Vector3(4, 2, 4));
            machine.AddComponent<SlotGroup>();
            var slot = new GameObject("Slot").AddComponent<ToolSlot>();
            slot.transform.SetParent(machine.transform, false);
            slot.transform.localPosition = Vector3.up * 3;
            slot.Setup(ToolSlot.ToolKind.Any, width);
            return (machine.transform, slot);
        }

        [Test]
        public void Machine_GivesItsToolBack()
        {
            CreateMachine(3);
            var tool = CreateTool(new Vector3(507, 500, 500));
            _hand.TryTake(Visual(tool));
            _hand.TryPut(LookDownAt(501.5f, 500), 0, out _);
            Assert.IsTrue(_hand.TryTake(LookDownAt(501.5f, 500)));
            Assert.AreEqual(tool, _hand.Held);
        }

        private class FakeLid : MovingSurface
        {
            public bool isShut;
            public override bool IsClosed => isShut;
        }

        [Test]
        public void Machine_KeepsItsToolUnderAClosedLid()
        {
            var (machine, slot) = CreateMachine(3);
            var lid = machine.gameObject.AddComponent<FakeLid>();
            machine.GetComponent<SlotGroup>().Setup(lid);
            var tool = CreateTool(new Vector3(507, 500, 500));
            _hand.TryTake(Visual(tool));

            lid.isShut = true;
            Assert.IsNull(_hand.FindSlot(LookDownAt(501.5f, 500)));
            lid.isShut = false;
            Assert.IsTrue(_hand.TryPut(LookDownAt(501.5f, 500), 0, out _));
            lid.isShut = true;
            Assert.IsFalse(_hand.TryTake(LookDownAt(501.5f, 500)));
            Assert.AreEqual(tool, slot.Tool);
        }

        [Test]
        public void Slot_TakesAToolThatFits()
        {
            var (machine, slot) = CreateMachine(3);
            var tool = CreateTool(new Vector3(507, 500, 500));
            var changes = 0;
            slot.Changed += () => changes++;
            _hand.TryTake(Visual(tool));
            Assert.IsTrue(_hand.TryPut(LookDownAt(501.5f, 500), 0, out _));
            Assert.AreEqual(tool, slot.Tool);
            Assert.AreEqual(slot.transform.position, tool.position);
            Assert.AreEqual(slot, ToolSlot.FindOf(tool));
            machine.position += Vector3.right;
            Assert.AreEqual(slot.transform.position, tool.position);

            Assert.IsTrue(_hand.TryTake(Visual(tool)));
            Assert.IsTrue(slot.IsFree);
            Assert.IsNull(tool.parent);
            Assert.AreEqual(2, changes);
        }

        [Test]
        public void Slot_RefusesWhatIsTooWideOrOfAnotherKind()
        {
            var (_, slot) = CreateMachine(1);
            var tool = CreateTool(new Vector3(507, 500, 500));
            Assert.IsFalse(slot.Fits(tool), "too wide");
            slot.Setup(ToolSlot.ToolKind.Container, 5);
            Assert.IsFalse(slot.Fits(tool), "no container");
            slot.Setup(ToolSlot.ToolKind.Any, 5);
            Assert.IsTrue(slot.Fits(tool));
        }

        [Test]
        public void Slot_HoldsOneTool()
        {
            var (_, slot) = CreateMachine(5);
            var (first, second) = (CreateTool(new Vector3(507, 500, 500)), CreateTool(new Vector3(507, 500, 505)));
            slot.Put(first);
            Assert.IsFalse(slot.Fits(second));
            Assert.AreEqual(first, slot.Tool);
        }

        [Test]
        public void Tool_IsTakenWithWhatStandsOnIt()
        {
            var rack = CreateTool(new Vector3(500, 500, 500));
            var slot = new GameObject("Slot").AddComponent<ToolSlot>();
            slot.transform.SetParent(rack.GetChild(0), false);
            slot.Setup(ToolSlot.ToolKind.Any, 5);
            var tube = CreateTool(new Vector3(507, 500, 500), 1);
            slot.Put(tube);
            _hand.TryTake(Visual(rack));
            Assert.AreEqual("Table", LookDownAt(500, 500).collider.name, "the tube is in the way");
            _hand.TryPut(LookDownAt(504, 500), 0, out _);
            Assert.AreEqual(504, tube.position.x, 0.01f);
            Assert.IsTrue(_hand.TryTake(Visual(tube)), "the tube cannot be taken anymore");
        }

        [Test]
        public void Cursor_IsFreeWhileAViewIsOpen()
        {
            var cursor = new CursorCapture();
            cursor.Update(false, false);
            Assert.IsTrue(cursor.IsCaptured);
            cursor.Update(true, false);
            Assert.IsFalse(cursor.IsCaptured);
            cursor.Update(true, false);
            Assert.IsFalse(cursor.IsCaptured);
            cursor.Update(false, false);
            Assert.IsTrue(cursor.IsCaptured);
        }

        [Test]
        public void Cursor_CanBeAskedFor()
        {
            var cursor = new CursorCapture();
            cursor.Update(false, false);
            cursor.Update(false, true);
            Assert.IsFalse(cursor.IsCaptured);
            cursor.Update(false, false);
            Assert.IsFalse(cursor.IsCaptured);
            cursor.Update(false, true);
            Assert.IsTrue(cursor.IsCaptured);
        }

        [TestCase(-30)]
        [TestCase(0)]
        [TestCase(40)]
        public void Rest_ShowsTheTopOfAFlatTool(float pitch)
        {
            var eyes = new GameObject("Eyes").transform;
            try
            {
                eyes.rotation = Quaternion.Euler(pitch, 30, 0);
                var spoon = new Bounds(Vector3.up * 0.15f, new Vector3(0.7f, 0.3f, 4));

                var pose = HandPlacement.FindRest(eyes, spoon, 100);

                var toEyes = (eyes.position - pose.position).normalized;
                Assert.Greater(Vector3.Dot(pose.rotation * Vector3.up, toEyes), 0.3f);
            }
            finally
            {
                Object.DestroyImmediate(eyes.gameObject);
            }
        }
    }
}
