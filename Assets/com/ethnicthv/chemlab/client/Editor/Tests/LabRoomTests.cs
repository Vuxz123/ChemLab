using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.chemlab.client.core.game;
using com.ethnicthv.chemlab.client.core.game.hand;
using com.ethnicthv.chemlab.client.editor;
using com.ethnicthv.chemlab.client.game;
using com.ethnicthv.chemlab.client.game.device;
using com.ethnicthv.chemlab.client.game.find;
using com.ethnicthv.chemlab.client.game.room;
using com.ethnicthv.chemlab.client.game.tool;
using com.ethnicthv.chemlab.client.ui.utility;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace com.ethnicthv.chemlab.client.tests
{
    public class LabRoomTests
    {
        private const string ScenePath = "Assets/Scenes/MainScene 1.unity";
        private Scene _scene;
        private GameObject[] _roots;

        [OneTimeSetUp]
        public void OpenScene()
        {
            _scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            _roots = _scene.GetRootGameObjects();
            Physics.SyncTransforms();
        }

        [OneTimeTearDown]
        public void CloseScene()
        {
            EditorSceneManager.CloseScene(_scene, true);
        }

        private List<T> Find<T>() where T : Component
        {
            return _roots.SelectMany(root => root.GetComponentsInChildren<T>(true)).ToList();
        }

        [Test]
        public void Everything_HasAColoredMaterial()
        {
            var renderers = Find<MeshRenderer>().Where(renderer => renderer.GetComponent<MeshFilter>()?.sharedMesh != null).ToList();
            Assert.Greater(renderers.Count, 50);
            foreach (var material in renderers.SelectMany(renderer => renderer.sharedMaterials).Distinct())
            {
                Assert.IsNotNull(material);
                Assert.That(material.name, Is.Not.EqualTo("Lit").And.Not.EqualTo("Solid").And.Not.EqualTo("Solid - 25%"));
            }
        }

        [Test]
        public void Textures_Repeat()
        {
            var textures = Find<MeshRenderer>().SelectMany(renderer => renderer.sharedMaterials)
                .Where(material => material.HasProperty("_BaseMap")).Select(material => material.mainTexture)
                .Where(texture => texture != null).Distinct().ToList();
            Assert.GreaterOrEqual(textures.Count, 3);
            foreach (var texture in textures) Assert.AreEqual(TextureWrapMode.Repeat, texture.wrapMode, texture.name);
        }

        [TestCase("Hot Plate", 4)]
        [TestCase("Bunsen Burner", 2)]
        public void Tool_IsMadeOfDifferentMaterials(string name, int count)
        {
            var tool = AssetDatabase.LoadAssetAtPath<GameObject>(LabToolBuilder.ToolFolder + name + ".prefab");
            var materials = tool.GetComponentsInChildren<MeshRenderer>().SelectMany(renderer => renderer.sharedMaterials)
                .Distinct().ToList();
            Assert.GreaterOrEqual(materials.Count, count);
        }

        [Test]
        public void EveryShelf_HasASurfaceUnderItAndRoomAbove()
        {
            var shelves = Find<Shelf>();
            Assert.GreaterOrEqual(shelves.Count(shelf => shelf.IsStorage), 6);
            Assert.AreEqual(1, shelves.Count(shelf => !shelf.IsStorage && shelf.name == "Bench"));
            foreach (var shelf in shelves)
            foreach (var side in new[] { -0.45f, 0, 0.45f })
            {
                var start = shelf.transform.TransformPoint(new Vector3(side * shelf.Size.x, 0.5f, 0));
                Assert.IsTrue(Physics.Raycast(start, Vector3.down, out var hit, 0.7f, LayerMask.GetMask("Table")), shelf.name);
                Assert.AreEqual(shelf.transform.position.y, hit.point.y, 0.1f, shelf.name);
                Assert.IsTrue(DropSurface.IsSurface(hit, LayerMask.GetMask("Table")));
                Assert.IsFalse(Physics.Raycast(start, Vector3.up, shelf.Size.y - 0.6f, LayerMask.GetMask("Table")), shelf.name);
            }
        }

        [Test]
        public void Tools_StandOnASurface()
        {
            foreach (var tool in Find<BoxCollider>().Where(box => box.gameObject.layer == LayerMask.NameToLayer("Draggable")))
            {
                var start = tool.transform.parent.position + Vector3.up * 0.5f;
                Assert.IsTrue(Physics.Raycast(start, Vector3.down, out var hit, 0.7f, LayerMask.GetMask("Table")), tool.transform.parent.name);
                Assert.AreEqual(tool.transform.parent.position.y, hit.point.y, 0.1f);
            }
        }

        [Test]
        public void SubstanceCabinets_HaveASpotForEveryCommonJar()
        {
            var store = Find<SubstanceStore>().Single();
            Assert.GreaterOrEqual(store.SpotCount, SubstanceCatalog.CommonCount);
            Assert.GreaterOrEqual(Find<SubstanceCabinet>().Count, 1);
        }

        [Test]
        public void Storeroom_HasASpotForEveryOtherSubstance()
        {
            var store = Find<SubstanceStore>().Single();
            Assert.GreaterOrEqual(store.StoreSpotCount, SubstanceTests.GetAll().Count - SubstanceCatalog.CommonCount);
            foreach (var spot in store.GetComponentsInChildren<Transform>().Where(spot => spot.parent.name == "Store Spots"))
            {
                Assert.IsTrue(Physics.Raycast(spot.position + Vector3.up * 0.5f, Vector3.down, out var hit, 0.7f, LayerMask.GetMask("Table")));
                Assert.AreEqual(spot.position.y, hit.point.y, 0.05f);
            }
        }

        [Test]
        public void Storeroom_IsBehindADoorThatStopsThePlayer()
        {
            var doors = Find<Door>().Where(door => door.StopsPlayer).ToList();
            Assert.AreEqual(1, doors.Count);
            var middle = doors[0].GetComponent<Collider>().bounds.center;
            Assert.IsTrue(Physics.Raycast(middle + Vector3.forward * 5, Vector3.back, out var hit, 10));
            Assert.AreEqual(doors[0].gameObject, hit.collider.gameObject);
            //Note: behind the door the way is free
            Assert.IsFalse(Physics.CheckCapsule(middle + new Vector3(0, -8, -7), middle + new Vector3(0, 3, -7), 3.6f));
        }

        [Test]
        public void Finder_KnowsTheMachinesAndHasItsPanel()
        {
            var landmarks = Find<Landmark>();
            Assert.That(landmarks.Select(landmark => landmark.Title), Is.SupersetOf(new[] { "Storeroom", "Sink", "Centrifuge", "Microscope" }));
            foreach (var landmark in landmarks)
            {
                Assert.IsNotEmpty(landmark.GetComponentsInChildren<MeshRenderer>(), landmark.Title);
                foreach (var renderer in landmark.GetComponentsInChildren<MeshRenderer>())
                    Assert.IsFalse(renderer.gameObject.isStatic, landmark.Title);
            }

            Assert.AreEqual(1, Find<LabFinder>().Count);
            Assert.AreEqual(1, Find<FindPanelController>().Count);
        }

        [Test]
        public void Scene_HasNoMissingScripts()
        {
            foreach (var item in Find<Transform>())
                Assert.AreEqual(0, GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(item.gameObject), item.name);
        }

        [Test]
        public void Player_HasAHandAndDoesNotSeeItself()
        {
            var hand = Find<HandController>().Single();
            Assert.IsNotNull(hand.GetComponent<PlayerController>());
            Assert.AreEqual(0, Physics.DefaultRaycastLayers & 1 << hand.gameObject.layer);
        }

        [Test]
        public void Doors_CanMoveAndBeLookedAt()
        {
            var doors = Find<Door>();
            Assert.Greater(doors.Count, 30);
            foreach (var door in doors)
            {
                Assert.IsFalse(door.gameObject.isStatic, door.name);
                Assert.IsTrue(door.IsClosed, door.name);
                Assert.IsNotNull(door.GetComponent<Collider>(), door.name);
                Assert.IsNotEmpty(door.GetOperation(), door.name);
                Assert.IsNotEmpty(door.GetComponentsInChildren<MeshRenderer>(), door.name);
            }
        }

        [Test]
        public void Doors_OpenToThePlayer()
        {
            var count = 0;
            foreach (var door in Find<Door>())
            {
                var turn = new SerializedObject(door).FindProperty("openTurn").vector3Value;
                if (Mathf.Approximately(turn.y, 0)) continue;
                count++;
                //Note: the front of all furniture is at its negative z
                var middle = door.GetComponentInChildren<MeshFilter>().sharedMesh.bounds.center;
                if (door.TryGetComponent<BoxCollider>(out var box)) middle = box.center;
                //Note: a high door has its origin at the bottom
                middle.y = 0;
                var closed = door.transform.localRotation * middle;
                var open = door.transform.localRotation * Quaternion.Euler(turn) * middle;
                Assert.Less(open.z, closed.z - 0.5f * middle.magnitude, $"{door.name} in {door.transform.parent.name} opens to the inside");
            }

            Assert.Greater(count, 20);
        }

        [Test]
        public void EveryJar_IsBehindADoor()
        {
            var doors = Find<Door>().Select(door => door.GetComponent<Collider>().bounds).ToList();
            var cabinets = Find<SubstanceCabinet>();
            foreach (var cabinet in cabinets)
                Assert.IsTrue(doors.Any(door => Vector3.Distance(door.center, cabinet.transform.position) < 12), cabinet.name);
        }

        [Test]
        public void Machines_HaveAPlaceAndASwitch()
        {
            Assert.AreEqual(1, GetSlots<ElectronicScale>());
            Assert.AreEqual(1, GetSlots<Microscope>());
            Assert.AreEqual(1, GetSlots<Desiccator>());
            Assert.AreEqual(6, GetSlots<Centrifuge>());
            Assert.IsNotNull(Find<Sink>().First().GetComponent<Control>());
            Assert.IsNotNull(Find<Centrifuge>().Single().GetComponent<Control>());
        }

        private int GetSlots<T>() where T : Component
        {
            return Find<T>().Single().GetComponentsInChildren<ToolSlot>().Length;
        }

        [Test]
        public void Player_StartsInTheRoomAndCannotLeaveIt()
        {
            var body = Find<PlayerController>().Single().GetComponent<CharacterController>();
            var middle = body.transform.TransformPoint(body.center);
            var solid = LayerMask.GetMask("Default", "Table");
            var others = Physics.OverlapSphere(middle, body.radius, solid).Where(other => other != body);
            Assert.IsEmpty(others.Select(other => other.name));
            Assert.IsTrue(Physics.Raycast(middle, Vector3.down, body.height, solid), "no floor");
            for (var angle = 0; angle < 360; angle += 15)
                Assert.IsTrue(Physics.Raycast(middle, Quaternion.Euler(0, angle, 0) * Vector3.forward, 200, solid), "open side at " + angle);
        }
    }
}
