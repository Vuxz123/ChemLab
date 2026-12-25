using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.chemlab.client.api.core;
using com.ethnicthv.chemlab.client.core.game;
using com.ethnicthv.chemlab.engine.molecule;
using com.ethnicthv.chemlab.engine.reaction;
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

        [SerializeField] private VisualTreeAsset gallery;
        [Tooltip("Every screen, found by the name of its file")]
        [SerializeField] private VisualTreeAsset[] screens;
        [SerializeField] private Transform cameraBox;
        [SerializeField] private Camera moleculeCamera;

        private VisualElement _gallery;
        private VisualElement _backdrop;
        private readonly BottleChoice[] _bottles =
        {
            new("Beaker", new PreviewVessel("Beaker", 0.25f, 0), null),
            new("Erlenmeyer Flask with a long label for the waste of last week", new PreviewVessel("Flask", 0.5f, 0), null),
            new("Test Tube", new PreviewVessel("Test Tube", 0.02f, 0), null)
        };

        private readonly ToolChoice[] _tools =
        {
            new("Beaker", 2.5f, true, _ => UiText.InACabinet), new("Bunsen Burner", null, false, _ => UiText.OnTheBench),
            new("Erlenmeyer Flask", 1, true, _ => null), new("Test Tube", 0.02f, true, _ => UiText.OnTheBench)
        };

        public NotebookInterface Notebook { get; private set; }
        public HudView Hud => Notebook.Hud;
        public OptionsMenu Options => Notebook.Options;
        public PourDialog Pour => Notebook.Pour;
        public NameDialog Label => Notebook.Label;
        public AddToBottleDialog AddToBottle => Notebook.AddToBottle;
        public FindDialog Find => Notebook.Find;
        public SubstanceDialog Substances => Notebook.Substances;
        public ReactionDialog Reactions => Notebook.Reactions;
        public ContentWindow Content => Notebook.Content;
        public CompoundWindow Compound => Notebook.Compound;
        public ElementWindows Elements => Notebook.Elements;
        public GameShell Shell => Notebook.Shell;
        public NotebookMenu Menu => Notebook.Menu;
        public CompoundsScreen Compounds => Notebook.Compounds;
        public NewCompoundScreen NewCompound => Notebook.NewCompound;
        public ReactionsScreen AllReactions => Notebook.AllReactions;
        public NewReactionScreen NewReaction => Notebook.NewReaction;
        public ToolsScreen Tools => Notebook.Tools;

        public ITranslator Translator { get; } = new Names();

        public Camera MoleculeCamera => moleculeCamera;

        private void Start()
        {
            MoleculeNames.AddTo(Translator);
            //Note: the engine does that in the laboratory
            _ = StaticReactions.SodiumDissolution;
            var root = GetComponent<UIDocument>().rootVisualElement;
            _backdrop = MakeBackdrop();
            foreach (var sheet in GetScreen("Hud").stylesheets) _backdrop.styleSheets.Add(sheet);
            root.Add(_backdrop);
            _gallery = new ScrollView();
            gallery.CloneTree(_gallery);
            _gallery.StretchToParentSize();
            root.Add(_gallery);

            var layer = new VisualElement { pickingMode = PickingMode.Ignore };
            layer.StretchToParentSize();
            root.Add(layer);
            Notebook = new NotebookInterface(layer, new NotebookPorts
            {
                GetScreen = GetScreen,
                Translator = Translator,
                CameraBox = cameraBox,
                MoleculeCamera = moleculeCamera,
                GetTools = () => _tools,
                FindBottles = _ => _bottles,
                GetVesselName = vessel => ((PreviewVessel)vessel).GetName(),
                ScreenModes = new MonitorModes(),
                StartAgain = ShowTitle,
                Quit = () => { }
            });
            Notebook.Time.Show("Day 1, 08:05", "Normal time", false);
            Notebook.Toolbar.LaboratoryChosen += ShowLaboratory;
            Notebook.Toolbar.MenuChosen += ShowMenu;
            ShowMenu();
        }

        public void ShowTitle()
        {
            ShowLaboratory();
            Notebook.ShowTitle();
        }

        public void ShowMenu()
        {
            CloseAll();
            Notebook.ShowMenu();
        }

        public void ShowPage(IScreen page)
        {
            Menu.Show(page);
            ShowMenu();
        }

        private VisualTreeAsset GetScreen(string screen) => screens.First(asset => asset.name == screen);

        /// <summary>
        /// Something bright and something dark, instead of the laboratory.
        /// </summary>
        public void ShowLaboratory()
        {
            CloseAll();
            _backdrop.style.display = DisplayStyle.Flex;
            Hud.Show(null, new[] { new KeyHint("Q", "Find") }, null);
        }

        public void ShowMarker(Vector3 viewportPoint, string title)
        {
            Notebook.Marker.Show(viewportPoint, title, 3.2f);
        }

        private void CloseAll()
        {
            Notebook.Stack.CloseAll();
            foreach (var element in new[] { _gallery, _backdrop }) element.style.display = DisplayStyle.None;
            Hud.Hide();
            Notebook.Marker.Hide();
        }

        public void ShowGallery()
        {
            CloseAll();
            _gallery.style.display = DisplayStyle.Flex;
        }

        private static VisualElement MakeBackdrop()
        {
            var backdrop = new VisualElement();
            backdrop.StretchToParentSize();
            backdrop.style.flexDirection = FlexDirection.Row;
            foreach (var className in new[] { "preview__bright", "preview__dark" })
            {
                var half = new VisualElement();
                half.AddToClassList(className);
                backdrop.Add(half);
            }

            return backdrop;
        }
    }
}
