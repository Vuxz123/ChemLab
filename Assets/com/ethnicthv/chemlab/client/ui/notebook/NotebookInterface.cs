using com.ethnicthv.chemlab.client.core.game;
using com.ethnicthv.chemlab.engine.molecule;
using com.ethnicthv.chemlab.engine.reaction;
using UnityEngine.UIElements;

namespace com.ethnicthv.chemlab.client.ui.notebook
{
    /// <summary>
    /// The whole interface, and how its parts lead to each other. From the lowest layer: what lies on the view, the windows,
    /// the menu, the toolbar, the dialogs, and the game menus.
    /// </summary>
    public class NotebookInterface
    {
        private readonly NotebookPorts _ports;

        public ScreenStack Stack { get; } = new();

        public HudView Hud { get; }
        public MarkerView Marker { get; }
        public TimeView Time { get; }
        public ToolbarView Toolbar { get; }

        public ContentWindow Content { get; }
        public CompoundWindow Compound { get; }
        public ElementWindows Elements { get; }

        public NotebookMenu Menu { get; }
        public CompoundsScreen Compounds { get; }
        public NewCompoundScreen NewCompound { get; }
        public ReactionsScreen AllReactions { get; }
        public NewReactionScreen NewReaction { get; }
        public ToolsScreen Tools { get; }

        public PourDialog Pour { get; }
        public NameDialog Label { get; }
        public AddToBottleDialog AddToBottle { get; }
        public FindDialog Find { get; }
        public SubstanceDialog Substances { get; }
        public ReactionDialog Reactions { get; }
        public OptionsMenu Options { get; }

        public GameShell Shell { get; }

        public NotebookInterface(VisualElement root, NotebookPorts ports)
        {
            _ports = ports;
            var windows = AddLayer(root);
            Elements = new ElementWindows(windows, ports.GetScreen("ElementWindow"), Stack);
            Compound = new CompoundWindow(Add(windows, "CompoundWindow"), Stack, ports.Translator, Elements.OpenNewPanel);
            Compound.View.Setup(ports.CameraBox, ports.MoleculeCamera);
            Content = new ContentWindow(Add(windows, "ContentWindow"), Stack, ports.Translator, ports.GetVesselName, ShowCompound);

            Menu = new NotebookMenu(Add(AddLayer(root), "Menu"));
            Compounds = new CompoundsScreen(AddPage("Compounds"), ports.Translator, Molecule.GetAllMolecules, OpenAddToBottle);
            Compounds.View.Setup(ports.CameraBox, ports.MoleculeCamera);
            NewCompound = new NewCompoundScreen(AddPage("NewCompound"), ports.Translator);
            NewCompound.View.Setup(ports.CameraBox, ports.MoleculeCamera);
            AllReactions = new ReactionsScreen(AddPage("Reactions"), ports.Translator, ReactingReaction.GetAllReactions);
            NewReaction = new NewReactionScreen(AddPage("NewReaction"), ports.Translator, Molecule.GetAllMolecules);
            Tools = new ToolsScreen(AddPage("Tools"), ports.GetTools);
            Menu.AddPage("compounds-tab", Compounds);
            Menu.AddPage("new-compound-tab", NewCompound);
            Menu.AddPage("reactions-tab", AllReactions);
            Menu.AddPage("new-reaction-tab", NewReaction);
            Menu.AddPage("tools-tab", Tools);

            var hud = Add(root, "Hud");
            hud.StretchToParentSize();
            hud.pickingMode = PickingMode.Ignore;
            Hud = new HudView(hud);
            Marker = new MarkerView(hud);
            Time = new TimeView(hud);
            Toolbar = new ToolbarView(hud, () => ViewMotion.IsOn, isOn => ViewMotion.IsOn = isOn);
            Toolbar.MenuChosen += ShowMenu;
            Toolbar.LaboratoryChosen += () => Stack.Close(Menu);
            Menu.Closed += () => Toolbar.SetMenuOpen(false);

            var dialogs = AddLayer(root);
            Pour = new PourDialog(Add(dialogs, "PourDialog"), Stack);
            Label = new NameDialog(Add(dialogs, "NameDialog"), Stack);
            AddToBottle = new AddToBottleDialog(Add(dialogs, "AddToBottleDialog"), Stack, ports.FindBottles,
                molecule => CompoundDetails.WriteName(ports.Translator, molecule));
            Find = new FindDialog(Add(dialogs, "SearchDialog"), Stack);
            Substances = new SubstanceDialog(Add(dialogs, "SearchDialog"), Stack);
            Reactions = new ReactionDialog(Add(dialogs, "SearchDialog"), Stack);
            var options = new VisualElement();
            dialogs.Add(options);
            Options = new OptionsMenu(options, Stack);

            var game = AddLayer(root);
            Shell = new GameShell(screen => Add(game, screen), Stack, ports.ScreenModes, ports.StartAgain, ports.Quit);
            //Note: the settings can turn it off too
            Shell.Settings.Closed += Toolbar.Refresh;
        }

        public void ShowTitle()
        {
            Stack.CloseAll();
            Stack.Open(Shell.Title);
        }

        public void ShowMenu()
        {
            //Note: a window would lie under the menu, and still take the escape key
            Stack.CloseAll();
            Toolbar.SetMenuOpen(true);
            Stack.Open(Menu);
        }

        private void ShowCompound(Molecule molecule)
        {
            Compound.SetDisplayedMolecule(molecule);
            Compound.OpenPanel();
        }

        private void OpenAddToBottle(Molecule molecule)
        {
            AddToBottle.SetupPanel(molecule);
            AddToBottle.OpenPanel();
        }

        private VisualElement AddPage(string screen) => Add(Menu.Root.Q("content"), screen);

        private VisualElement Add(VisualElement parent, string screen)
        {
            var element = _ports.GetScreen(screen).Instantiate();
            element.style.flexGrow = 1;
            parent.Add(element);
            return element;
        }

        private static VisualElement AddLayer(VisualElement root)
        {
            var layer = new VisualElement { pickingMode = PickingMode.Ignore };
            layer.StretchToParentSize();
            root.Add(layer);
            return layer;
        }
    }
}
