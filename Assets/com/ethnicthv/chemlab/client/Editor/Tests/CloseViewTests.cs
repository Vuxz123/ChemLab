using System;
using System.Collections.Generic;
using System.Reflection;
using com.ethnicthv.chemlab.client.ui;
using com.ethnicthv.chemlab.client.ui.options;
using com.ethnicthv.chemlab.client.ui.utility;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace com.ethnicthv.chemlab.client.tests
{
    /// <summary>
    /// The player can always get back from a view of the main scene to the laboratory.
    /// </summary>
    public class CloseViewTests
    {
        private Scene _scene;
        private UIManager _ui;

        [SetUp]
        public void SetUp()
        {
            _scene = EditorSceneManager.OpenScene("Assets/Scenes/MainScene 1.unity", OpenSceneMode.Additive);
            foreach (var root in _scene.GetRootGameObjects()) _ui ??= root.GetComponentInChildren<UIManager>(true);
            foreach (var panel in _ui.GetComponentsInChildren<PanelController>(true)) panel.gameObject.SetActive(false);
        }

        [TearDown]
        public void TearDown()
        {
            _ui = null;
            EditorSceneManager.CloseScene(_scene, true);
        }

        [Test]
        public void TryCloseView_WithoutAView_DoesNothing()
        {
            Assert.IsFalse(_ui.TryCloseView());
        }

        [Test]
        public void TryCloseView_ClosesTheUppermostFirst()
        {
            var panels = _ui.GetComponentsInChildren<PanelController>(true);
            Assert.Greater(panels.Length, 1);
            foreach (var panel in panels) panel.gameObject.SetActive(true);
            var utility = _ui.GetComponentInChildren<NamingPanelController>(true);
            utility.transform.parent.gameObject.SetActive(true);
            utility.gameObject.SetActive(true);

            Assert.IsTrue(_ui.TryCloseView());
            Assert.IsFalse(utility.isActiveAndEnabled);
            Assert.IsTrue(Array.TrueForAll(panels, panel => panel.isActiveAndEnabled));
            for (var i = panels.Length - 1; i >= 0; i--)
            {
                Assert.IsTrue(_ui.TryCloseView());
                Assert.IsFalse(panels[i].isActiveAndEnabled);
            }

            Assert.IsFalse(_ui.TryCloseView());
        }

        [Test]
        public void TryCloseView_InTheMenu_GoesBackToTheLaboratory()
        {
            var menuTab = Array.Find(_ui.GetComponentsInChildren<Toggle>(true), toggle => toggle.name == "Menu");
            var laboratoryTab = Array.Find(_ui.GetComponentsInChildren<Toggle>(true), toggle => toggle.name == "Lab");
            laboratoryTab.SetIsOnWithoutNotify(false);
            menuTab.SetIsOnWithoutNotify(true);

            Assert.IsTrue(_ui.TryCloseView());
            Assert.IsTrue(laboratoryTab.isOn);
        }

        [Test]
        public void Options_CloseWhenOneIsChosen()
        {
            var options = _ui.GetComponentInChildren<OptionsPanelController>(true);
            typeof(OptionsPanelController).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(options, null);
            var wasOpen = true;
            options.SetupOptions(new List<(string, Action)> { ("Test", () => wasOpen = options.IsOpen) }, Vector2.zero);
            options.OpenPanel();
            Assert.IsTrue(options.IsOpen);

            options.GetComponentInChildren<OptionItemController>().OnPointerClick(null);
            Assert.IsFalse(wasOpen, "the action may open another panel");
            Assert.IsFalse(options.IsOpen);
        }
    }
}
