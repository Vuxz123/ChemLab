using System.Collections.Generic;
using com.ethnicthv.chemlab.client.api.core;
using com.ethnicthv.chemlab.client.core.game;
using com.ethnicthv.chemlab.engine.molecule;
using UnityEngine;
using UnityEngine.UIElements;

namespace com.ethnicthv.chemlab.client.ui.notebook
{
    /// <summary>
    /// Shows the notebook interface without the laboratory, to look at it while it is made.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public class NotebookPreview : MonoBehaviour
    {
        private class Names : ITranslator
        {
            private readonly Dictionary<string, string> _names = new();
            public string Translate(string key) => _names.TryGetValue(key, out var name) ? name : key;
            public void AddTranslation(string key, string value) => _names[key] = value;
            public bool HasTranslation(string key) => _names.ContainsKey(key);
        }

        [SerializeField] private VisualTreeAsset menu;
        [SerializeField] private VisualTreeAsset compounds;
        [SerializeField] private VisualTreeAsset gallery;
        [SerializeField] private Transform cameraBox;
        [SerializeField] private Camera moleculeCamera;

        private readonly ScreenStack _stack = new();
        private VisualElement _gallery;
        private VisualElement _menu;

        public CompoundsScreen Compounds { get; private set; }

        public ITranslator Translator { get; } = new Names();

        public Camera MoleculeCamera => moleculeCamera;

        private void Start()
        {
            MoleculeNames.AddTo(Translator);
            var root = GetComponent<UIDocument>().rootVisualElement;
            _menu = Add(root, menu);
            _gallery = new ScrollView();
            gallery.CloneTree(_gallery);
            _gallery.StretchToParentSize();
            root.Add(_gallery);

            var page = Add(_menu.Q("content"), compounds);
            Compounds = new CompoundsScreen(page, Translator, Molecule.GetAllMolecules, _ => { });
            Compounds.View.Setup(cameraBox, moleculeCamera);
            ShowMenu();
        }

        public void ShowMenu()
        {
            Show(_menu, _gallery);
            _stack.Open(Compounds);
        }

        public void ShowGallery()
        {
            _stack.CloseAll();
            Show(_gallery, _menu);
        }

        private static void Show(VisualElement shown, VisualElement hidden)
        {
            shown.style.display = DisplayStyle.Flex;
            hidden.style.display = DisplayStyle.None;
        }

        private static VisualElement Add(VisualElement parent, VisualTreeAsset asset)
        {
            var element = asset.Instantiate();
            element.style.flexGrow = 1;
            parent.Add(element);
            return element;
        }
    }
}
