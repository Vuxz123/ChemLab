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
            //Note: molecules look as bright as in the laboratory
            foreach (var light in roots.SelectMany(root => root.GetComponentsInChildren<Light>()))
                if (light.type == LightType.Directional) Copy(light.gameObject, scene);
            SceneManager.SetActiveScene(main);
            var (mode, color) = (RenderSettings.ambientMode, RenderSettings.ambientLight);
            SceneManager.SetActiveScene(scene);
            (RenderSettings.ambientMode, RenderSettings.ambientLight) = (mode, color);
            EditorSceneManager.CloseScene(main, true);

            new GameObject("Render Program").AddComponent<RenderProgram>();
            var view = new GameObject("Camera").AddComponent<Camera>();
            view.clearFlags = CameraClearFlags.SolidColor;

            var preview = new GameObject("Notebook").AddComponent<NotebookPreview>();
            preview.GetComponent<UIDocument>().panelSettings =
                AssetDatabase.LoadAssetAtPath<PanelSettings>(NotebookThemeBuilder.PanelSettingsPath);
            var serialized = new SerializedObject(preview);
            Set(serialized, "menu", AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(Screens + "Menu.uxml"));
            Set(serialized, "compounds", AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(Screens + "Compounds.uxml"));
            Set(serialized, "gallery", AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(UiStyleGallery.ScreenPath));
            Set(serialized, "hud", AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(Screens + "Hud.uxml"));
            Set(serialized, "pour", AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(Screens + "PourDialog.uxml"));
            Set(serialized, "label", AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(Screens + "NameDialog.uxml"));
            Set(serialized, "addToBottle", AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(Screens + "AddToBottleDialog.uxml"));
            Set(serialized, "search", AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(Screens + "SearchDialog.uxml"));
            Set(serialized, "content", AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(Screens + "ContentWindow.uxml"));
            Set(serialized, "compound", AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(Screens + "CompoundWindow.uxml"));
            Set(serialized, "element", AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(Screens + "ElementWindow.uxml"));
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

        private static void Set(SerializedObject serialized, string name, Object value)
        {
            serialized.FindProperty(name).objectReferenceValue = value;
        }
    }
}
