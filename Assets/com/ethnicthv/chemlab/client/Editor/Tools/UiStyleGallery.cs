using UnityEditor;
using UnityEngine.UIElements;

namespace com.ethnicthv.chemlab.client.editor
{
    /// <summary>
    /// Shows every component of the notebook interface in every state.
    /// </summary>
    public class UiStyleGallery : EditorWindow
    {
        public const string ScreenPath = "Assets/com/ethnicthv/assets/ui-toolkit/Screens/Gallery.uxml";
        private const string ThemePath = "Assets/com/ethnicthv/assets/ui-toolkit/Theme/LabTheme.tss";

        [MenuItem("Tools/Chemlab/UI Style Gallery")]
        public static void Open()
        {
            GetWindow<UiStyleGallery>("UI Style Gallery");
        }

        private void CreateGUI()
        {
            rootVisualElement.styleSheets.Add(AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(ThemePath));
            var scroll = new ScrollView(ScrollViewMode.VerticalAndHorizontal);
            AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(ScreenPath).CloneTree(scroll);
            rootVisualElement.Add(scroll);
        }
    }
}
