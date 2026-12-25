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

        [SerializeField] private VisualTreeAsset menu;
        [SerializeField] private VisualTreeAsset gallery;
        [SerializeField] private VisualTreeAsset hud;
        [SerializeField] private VisualTreeAsset pour;
        [SerializeField] private VisualTreeAsset label;
        [SerializeField] private VisualTreeAsset addToBottle;
        [SerializeField] private VisualTreeAsset search;
        [SerializeField] private VisualTreeAsset content;
        [SerializeField] private VisualTreeAsset compound;
        [SerializeField] private VisualTreeAsset element;
        [Tooltip("The pages of the menu, the title, the pause menu and what they open")]
        [SerializeField] private VisualTreeAsset[] screens;
        [SerializeField] private Transform cameraBox;
        [SerializeField] private Camera moleculeCamera;

        private readonly ScreenStack _stack = new();
        private VisualElement _gallery;
        private VisualElement _backdrop;
        private MarkerView _marker;
        private ToolbarView _toolbar;
        private readonly BottleChoice[] _bottles =
        {
            new("Beaker", new PreviewVessel("Beaker", 0.25f, 0), null),
            new("Erlenmeyer Flask with a long label for the waste of last week", new PreviewVessel("Flask", 0.5f, 0), null),
            new("Test Tube", new PreviewVessel("Test Tube", 0.02f, 0), null)
        };

        private readonly ToolChoice[] _tools =
        {
            new("Beaker", 2.5f, true, _ => true), new("Bunsen Burner", null, false, _ => true),
            new("Erlenmeyer Flask", 1, true, _ => false), new("Test Tube", 0.02f, true, _ => true)
        };

        public HudView Hud { get; private set; }
        public OptionsMenu Options { get; private set; }
        public PourDialog Pour { get; private set; }
        public NameDialog Label { get; private set; }
        public AddToBottleDialog AddToBottle { get; private set; }
        public FindDialog Find { get; private set; }
        public SubstanceDialog Substances { get; private set; }
        public ReactionDialog Reactions { get; private set; }

        public ContentWindow Content { get; private set; }
        public CompoundWindow Compound { get; private set; }
        public ElementWindows Elements { get; private set; }

        public GameShell Shell { get; private set; }

        public NotebookMenu Menu { get; private set; }
        public CompoundsScreen Compounds { get; private set; }
        public NewCompoundScreen NewCompound { get; private set; }
        public ReactionsScreen AllReactions { get; private set; }
        public NewReactionScreen NewReaction { get; private set; }
        public ToolsScreen Tools { get; private set; }

        public ITranslator Translator { get; } = new Names();

        public Camera MoleculeCamera => moleculeCamera;

        private void Start()
        {
            MoleculeNames.AddTo(Translator);
            //Note: the engine does that in the laboratory
            _ = StaticReactions.SodiumDissolution;
            var root = GetComponent<UIDocument>().rootVisualElement;
            _backdrop = MakeBackdrop();
            foreach (var sheet in hud.stylesheets) _backdrop.styleSheets.Add(sheet);
            root.Add(_backdrop);
            var menuLayer = new VisualElement { pickingMode = PickingMode.Ignore };
            menuLayer.StretchToParentSize();
            root.Add(menuLayer);
            Menu = new NotebookMenu(Add(menuLayer, menu));
            _gallery = new ScrollView();
            gallery.CloneTree(_gallery);
            _gallery.StretchToParentSize();
            root.Add(_gallery);

            VisualElement AddPage(string screen) => Add(Menu.Root.Q("content"), GetScreen(screen));
            Compounds = new CompoundsScreen(AddPage("Compounds"), Translator, Molecule.GetAllMolecules, OpenAddToBottle);
            Compounds.View.Setup(cameraBox, moleculeCamera);
            NewCompound = new NewCompoundScreen(AddPage("NewCompound"), Translator);
            NewCompound.View.Setup(cameraBox, moleculeCamera);
            AllReactions = new ReactionsScreen(AddPage("Reactions"), Translator, ReactingReaction.GetAllReactions);
            NewReaction = new NewReactionScreen(AddPage("NewReaction"), Translator, Molecule.GetAllMolecules);
            Tools = new ToolsScreen(AddPage("Tools"), () => _tools);
            Menu.AddPage("compounds-tab", Compounds);
            Menu.AddPage("new-compound-tab", NewCompound);
            Menu.AddPage("reactions-tab", AllReactions);
            Menu.AddPage("new-reaction-tab", NewReaction);
            Menu.AddPage("tools-tab", Tools);
            AddHud(root);
            AddWindows(root);
            Pour = new PourDialog(Add(root, pour), _stack);
            Label = new NameDialog(Add(root, label), _stack);
            AddToBottle = new AddToBottleDialog(Add(root, addToBottle), _stack, _ => _bottles,
                molecule => CompoundDetails.WriteName(Translator, molecule));
            Find = new FindDialog(Add(root, search), _stack);
            Substances = new SubstanceDialog(Add(root, search), _stack);
            Reactions = new ReactionDialog(Add(root, search), _stack);
            var options = new VisualElement();
            root.Add(options);
            Options = new OptionsMenu(options, _stack);
            Shell = new GameShell(name => Add(root, GetScreen(name)), _stack, new MonitorModes(),
                ShowTitle, () => { });
            ShowMenu();
        }

        public void ShowTitle()
        {
            ShowLaboratory();
            _stack.Open(Shell.Title);
        }

        private void AddHud(VisualElement root)
        {
            var element = Add(root, hud);
            element.StretchToParentSize();
            element.pickingMode = PickingMode.Ignore;
            Hud = new HudView(element);
            _marker = new MarkerView(element);
            new TimeView(element).Show("Day 1, 08:05", "Normal time", false);
            var toolbar = new ToolbarView(element, () => ViewMotion.IsOn, isOn => ViewMotion.IsOn = isOn);
            toolbar.MenuChosen += ShowMenu;
            toolbar.LaboratoryChosen += ShowLaboratory;
            _toolbar = toolbar;
        }

        private void AddWindows(VisualElement root)
        {
            var layer = new VisualElement { pickingMode = PickingMode.Ignore };
            layer.StretchToParentSize();
            root.Add(layer);
            Elements = new ElementWindows(layer, element, _stack);
            Compound = new CompoundWindow(Add(layer, compound), _stack, Translator, Elements.OpenNewPanel);
            Compound.View.Setup(cameraBox, moleculeCamera);
            Content = new ContentWindow(Add(layer, content), _stack, Translator,
                vessel => ((PreviewVessel)vessel).GetName(), ShowCompound);
        }

        private void ShowCompound(Molecule molecule)
        {
            Compound.SetDisplayedMolecule(molecule);
            Compound.OpenPanel();
        }

        public void ShowMenu()
        {
            CloseAll();
            _toolbar.SetMenuOpen(true);
            _stack.Open(Menu);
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
            _toolbar.SetMenuOpen(false);
            Hud.Show(null, new[] { new KeyHint("Q", "Find") }, null);
        }

        public void ShowMarker(Vector3 viewportPoint, string title)
        {
            _marker.Show(viewportPoint, title, 3.2f);
        }

        private void CloseAll()
        {
            _stack.CloseAll();
            foreach (var element in new[] { _gallery, _backdrop }) element.style.display = DisplayStyle.None;
            Hud.Hide();
            _marker.Hide();
        }

        private void OpenAddToBottle(Molecule molecule)
        {
            AddToBottle.SetupPanel(molecule);
            AddToBottle.OpenPanel();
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

        private static VisualElement Add(VisualElement parent, VisualTreeAsset asset)
        {
            var element = asset.Instantiate();
            element.style.flexGrow = 1;
            parent.Add(element);
            return element;
        }
    }
}
