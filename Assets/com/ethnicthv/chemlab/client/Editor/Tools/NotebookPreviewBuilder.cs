using System.Linq;
using com.ethnicthv.chemlab.client.core.renderer;
using com.ethnicthv.chemlab.client.ui.notebook;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace com.ethnicthv.chemlab.client.editor
{
    /// <summary>
    /// Makes the scene that shows the notebook interface without the laboratory.
    /// </summary>
    public static class NotebookPreviewBuilder
    {
        public const string ScenePath = "Assets/Scenes/NotebookPreview.unity";
        private const string MainScenePath = "Assets/Scenes/MainScene 1.unity";
        private const string Screens = "Assets/com/ethnicthv/assets/ui-toolkit/Screens/";

        public static readonly string[] NamedScreens =
        {
            "Hud", "ContentWindow", "CompoundWindow", "ElementWindow",
            "Menu", "Compounds", "NewCompound", "Reactions", "NewReaction", "Tools",
            "PourDialog", "NameDialog", "AddToBottleDialog", "SearchDialog",
            "TitleScreen", "PauseMenu", "SettingsDialog", "ControlsDialog", "ConfirmDialog"
        };

        [MenuItem("Tools/Chemlab/Build Notebook Preview")]
        public static void Build()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var main = EditorSceneManager.OpenScene(MainScenePath, OpenSceneMode.Additive);
            var roots = main.GetRootGameObjects();
            var cameraBox = Copy(roots.SelectMany(root => root.GetComponentsInChildren<Camera>(true))
                .First(camera => camera.CompareTag("CompoundCamera")).transform.parent.gameObject, scene);
            Copy(roots.SelectMany(root => root.GetComponentsInChildren<EventSystem>(true)).First().gameObject, scene);
            foreach (var volume in roots.SelectMany(root => root.GetComponentsInChildren<Volume>(true)))
                if (volume.isGlobal) Copy(volume.gameObject, scene);
            EditorSceneManager.CloseScene(main, true);
            SceneManager.SetActiveScene(scene);

            new GameObject("Render Program").AddComponent<RenderProgram>();
            var view = new GameObject("Camera").AddComponent<Camera>();
            view.clearFlags = CameraClearFlags.SolidColor;

            var preview = new GameObject("Notebook").AddComponent<NotebookPreview>();
            preview.GetComponent<UIDocument>().panelSettings =
                AssetDatabase.LoadAssetAtPath<PanelSettings>(NotebookThemeBuilder.PanelSettingsPath);
            var serialized = new SerializedObject(preview);
            Set(serialized, "gallery", AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(UiStyleGallery.ScreenPath));
            SetScreens(serialized);
            Set(serialized, "cameraBox", cameraBox.transform);
            Set(serialized, "moleculeCamera", cameraBox.GetComponentInChildren<Camera>(true));
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.SaveScene(scene, ScenePath);
        }

        private static GameObject Copy(GameObject source, Scene scene)
        {
            var copy = Object.Instantiate(source);
            copy.name = source.name;
            SceneManager.MoveGameObjectToScene(copy, scene);
            return copy;
        }

        public static void SetScreens(SerializedObject serialized)
        {
            var screens = serialized.FindProperty("screens");
            screens.arraySize = NamedScreens.Length;
            for (var i = 0; i < NamedScreens.Length; i++)
                screens.GetArrayElementAtIndex(i).objectReferenceValue = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>($"{Screens}{NamedScreens[i]}.uxml");
        }

        private static void Set(SerializedObject serialized, string name, Object value)
        {
            serialized.FindProperty(name).objectReferenceValue = value;
        }
    }
}
