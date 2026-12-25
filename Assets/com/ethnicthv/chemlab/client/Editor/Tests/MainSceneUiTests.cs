using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.chemlab.client.api.core.game;
using com.ethnicthv.chemlab.client.editor;
using com.ethnicthv.chemlab.client.game.room;
using com.ethnicthv.chemlab.client.ui;
using com.ethnicthv.chemlab.client.ui.notebook;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace com.ethnicthv.chemlab.client.tests
{
    /// <summary>
    /// The laboratory has the notebook interface, with everything that it needs.
    /// </summary>
    public class MainSceneUiTests
    {
        private Scene _scene;

        [OneTimeSetUp]
        public void OpenScene()
        {
            _scene = EditorSceneManager.OpenScene("Assets/Scenes/MainScene 1.unity", OpenSceneMode.Additive);
        }

        [OneTimeTearDown]
        public void CloseScene() => EditorSceneManager.CloseScene(_scene, true);

        private List<T> Find<T>() => _scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<T>(true)).ToList();

        [Test]
        public void Interface_IsTheNotebookOnly()
        {
            Assert.AreEqual(1, Find<UIManager>().Count);
            Assert.IsNotNull(Find<UIDocument>().Single().panelSettings);
            //Note: the clock and the scales have canvases of their own in the room
            Assert.IsEmpty(Find<Canvas>().Where(canvas => canvas.renderMode != RenderMode.WorldSpace).Select(canvas => canvas.name));
        }

        [Test]
        public void Interface_HasAllItNeeds()
        {
            var manager = new SerializedObject(Find<UIManager>().Single());
            foreach (var name in new[] { "cameraBox", "moleculeCamera", "toolSupply" })
                Assert.IsNotNull(manager.FindProperty(name).objectReferenceValue, name);

            var screens = manager.FindProperty("screens");
            var names = Enumerable.Range(0, screens.arraySize).Select(i => screens.GetArrayElementAtIndex(i).objectReferenceValue?.name);
            Assert.That(names, Is.EquivalentTo(NotebookPreviewBuilder.NamedScreens));
        }

        [Test]
        public void Tools_HaveAPrefabAndTheirVolume()
        {
            var tools = Find<ToolSupply>().Single().GetTools();
            Assert.AreEqual(33, tools.Count);
            Assert.That(tools.Select(tool => tool.Name), Is.Unique);
            Assert.That(tools.Select(tool => tool.Name), Is.SupersetOf(new[] { "Beaker", "Bunsen Burner", "Crucible Tongs", "Condenser Stand", "Sample Tube", "Tablet" }));
            Assert.Greater(tools.Single(tool => tool.Name == "Beaker").Volume, 0);
            Assert.IsNull(tools.Single(tool => tool.Name == "Bunsen Burner").Volume);
        }

        [Test]
        public void Create_PutsALabelledToolWhereThereIsRoom()
        {
            var supply = Find<ToolSupply>().Single();
            var before = Find<IHasName>().Count;

            //Note: the bench is full of tools at the start
            Assert.AreEqual(UiText.OnTheBench, supply.GetTools().Single(tool => tool.Name == "Dropper").Create(""));
            Assert.AreEqual(UiText.OnACounter, supply.GetTools().Single(tool => tool.Name == "Beaker").Create("Mine"));
            foreach (var tool in supply.GetTools()) Assert.IsNotNull(tool.Create(""), tool.Name);

            var made = Find<IHasName>().Where(thing => thing.GetName() == "Mine").ToList();
            Assert.AreEqual(1, made.Select(thing => ((Component)thing).GetComponentInParent<IInteractable>().GetMainTransform()).Distinct().Count());
            Assert.Greater(Find<IHasName>().Count, before);
            Assert.AreEqual("Beaker", ((Component)made[0]).transform.parent.name);
        }
    }
}
