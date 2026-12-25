using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.chemlab.client.api.core.game;
using com.ethnicthv.chemlab.client.api.ui;
using com.ethnicthv.chemlab.client.api.ui.compound;
using com.ethnicthv.chemlab.client.api.ui.contents;
using com.ethnicthv.chemlab.client.api.ui.element;
using com.ethnicthv.chemlab.client.api.ui.options;
using com.ethnicthv.chemlab.client.core.game;
using com.ethnicthv.chemlab.client.core.game.hand;
using com.ethnicthv.chemlab.client.game;
using com.ethnicthv.chemlab.client.game.find;
using com.ethnicthv.chemlab.client.game.plugin;
using com.ethnicthv.chemlab.client.game.room;
using com.ethnicthv.chemlab.client.ui.notebook;
using com.ethnicthv.chemlab.engine;
using com.ethnicthv.chemlab.engine.molecule;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace com.ethnicthv.chemlab.client.ui
{
    /// <summary>
    /// Puts the notebook interface over the laboratory. The only part of it that knows the scene.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public class UIManager : MonoBehaviour, IUIManager
    {
        [Tooltip("Every screen, found by the name of its file")]
        [SerializeField] private VisualTreeAsset[] screens;
        [Tooltip("What the camera of the molecules turns around")]
        [SerializeField] private Transform cameraBox;
        [SerializeField] private Camera moleculeCamera;
        [SerializeField] private ToolSupply toolSupply;
        [Tooltip("All vessels are in it")]
        [SerializeField] private Transform bottleContainer;

        private VisualElement _root;

        public static IUIManager Instance { get; private set; }

        public NotebookInterface Notebook { get; private set; }

        public UtilityPanels Utility { get; private set; }
        public ICompoundPanelController CompoundPanelController => Notebook.Compound;
        public IElementPanelManager ElementPanelManager => Notebook.Elements;
        public IOptionsPanelController OptionsPanelController => Notebook.Options;
        public IContentPanelController ContentPanelController => Notebook.Content;
        public HudView Hud => Notebook.Hud;
        public MarkerView Marker => Notebook.Marker;
        public TimeView Time => Notebook.Time;

        public bool IsViewOpen => Notebook.Stack.IsViewOpen;

        private void Awake()
        {
            Instance = this;
        }

        //Note: the document and the translator are ready now, and nothing has been updated yet
        private void Start()
        {
            _root = GetComponent<UIDocument>().rootVisualElement;
            Notebook = new NotebookInterface(_root, new NotebookPorts
            {
                GetScreen = screen => screens.First(asset => asset.name == screen),
                Translator = Translator.Instance,
                CameraBox = cameraBox,
                MoleculeCamera = moleculeCamera,
                GetTools = toolSupply.GetTools,
                FindBottles = FindBottles,
                GetVesselName = vessel => ToolDescription.GetName((Component)vessel),
                ScreenModes = new MonitorModes(),
                StartAgain = StartAgain,
                Quit = Quit
            });
            Utility = new UtilityPanels(Notebook);
            Notebook.ShowTitle();
        }

        public void GoBack() => Notebook.Shell.GoBack();

        public void ReleaseKeys()
        {
            (_root.focusController?.focusedElement as VisualElement)?.Blur();
        }

        private IReadOnlyList<BottleChoice> FindBottles(Molecule molecule)
        {
            return molecule.IsSolid()
                ? Find<SolidHolderBehaviour>(holder => holder.IsSolidEmpty(), (title, holder) => new BottleChoice(title, null, holder))
                : Find<BottleBehaviour>(bottle => bottle.IsEmpty(), (title, bottle) => new BottleChoice(title, bottle, null));
        }

        // The nearest ones first
        private List<BottleChoice> Find<T>(Func<T, bool> isEmpty, Func<string, T, BottleChoice> make) where T : Component, IPluggable
        {
            var player = ClientManager.Instance.mainCamera.transform.position;
            return bottleContainer.GetComponentsInChildren<T>()
                .Where(vessel => vessel.TryGetPlugin(out NamePlugin _) && isEmpty(vessel))
                .Select(vessel => (Vessel: vessel, Distance: FoundItem.GetDistance(vessel.transform, player)))
                .OrderBy(entry => entry.Distance)
                .Select(entry => make(UiText.At(ToolDescription.GetName(entry.Vessel), entry.Distance), entry.Vessel))
                .ToList();
        }

        private void StartAgain() => StartCoroutine(LoadAgain());

        private static IEnumerator LoadAgain()
        {
            //Note: it survives when a scene is loaded, but knows only what was in the old one. As long as it is there, the
            //new one takes itself for a copy and leaves
            var engine = ChemLabEngine.Instance;
            Destroy(engine.gameObject);
            while (engine != null) yield return null;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        private static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
