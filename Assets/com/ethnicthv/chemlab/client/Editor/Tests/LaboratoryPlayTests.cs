using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using com.ethnicthv.chemlab.client.api.core.game;
using com.ethnicthv.chemlab.client.core.game;
using com.ethnicthv.chemlab.client.game;
using com.ethnicthv.chemlab.client.core.game.hand;
using com.ethnicthv.chemlab.client.editor;
using com.ethnicthv.chemlab.client.game.device;
using com.ethnicthv.chemlab.client.game.find;
using com.ethnicthv.chemlab.client.game.room;
using com.ethnicthv.chemlab.client.game.tool;
using com.ethnicthv.chemlab.client.game.reaction;
using com.ethnicthv.chemlab.client.ui;
using com.ethnicthv.chemlab.client.ui.notebook;
using com.ethnicthv.chemlab.engine;
using com.ethnicthv.chemlab.engine.mixture;
using com.ethnicthv.chemlab.engine.molecule;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace com.ethnicthv.chemlab.client.tests
{
    /// <summary>
    /// Plays the real laboratory with the notebook interface. Takes pictures in Logs/shots.
    /// </summary>
    [Category("Shots")]
    public class LaboratoryPlayTests
    {
        private readonly List<string> _problems = new();
        private readonly List<string> _errors = new();

        private static UIManager Manager => Object.FindFirstObjectByType<UIManager>();
        private static NotebookInterface Notebook => Manager.Notebook;
        private static PlayerController Player => Object.FindFirstObjectByType<PlayerController>();

        //Note: one test, because it takes long to enter the play mode
        [UnityTest]
        public IEnumerator Laboratory_CanBePlayed()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/MainScene 1.unity");
            yield return new EnterPlayMode();
            _problems.Clear();
            _errors.Clear();
            Application.logMessageReceived += Collect;
            yield return Wait();

            Check(Notebook.Stack.Top == Notebook.Shell.Title, "the title is not open at the start");
            Check(GamePause.IsPaused && !Player.IsCaptured, "the laboratory does not wait for the player");
            Manager.GoBack();
            Check(Notebook.Stack.Top == Notebook.Shell.Title, "the escape key closed the title");
            yield return Shoot("game-title");

            Press(Notebook.Shell.Title.Root, "start-button");
            yield return Wait();
            Check(!GamePause.IsPaused && Player.IsCaptured, "the player cannot walk after the title");
            yield return Shoot("game-laboratory");

            Manager.GoBack();
            yield return Wait();
            Check(Notebook.Stack.Top == Notebook.Shell.Pause && GamePause.IsPaused && !Player.IsCaptured, "the escape key does not pause");
            yield return Shoot("game-pause");
            Manager.GoBack();
            yield return Wait();
            Check(!GamePause.IsPaused && Player.IsCaptured, "the escape key does not go on");

            yield return Motion_CanBeTurnedOff();
            yield return Secrets_FollowWhatIsMoved();
            yield return Fainting_BlursTheView();
            yield return Menu_Works();
            yield return Panels_Open();
            yield return Marker_ShowsTheThing();
            yield return Laboratory_StartsAgain();

            Application.logMessageReceived -= Collect;
            var problems = string.Join("\n", _problems.Concat(_errors.Distinct()));
            yield return new ExitPlayMode();
            Assert.IsEmpty(problems);
        }

        private IEnumerator Motion_CanBeTurnedOff()
        {
            var toggle = Manager.GetComponent<UIDocument>().rootVisualElement.Q<Toggle>("motion");
            var wasOn = ViewMotion.IsOn;
            toggle.value = !wasOn;
            yield return Wait();
            Check(ViewMotion.IsOn == !wasOn, "the box does not change the motion");
            toggle.value = wasOn;
            yield return Wait();
            Check(ViewMotion.IsOn == wasOn, "the box does not change the motion back");
        }

        private IEnumerator Fainting_BlursTheView()
        {
            var wasOn = ViewMotion.IsOn;
            ViewMotion.IsOn = true;
            foreach (var strength in new[] { 0.3f, 0.7f })
            {
                UIManager.Instance.Faint.SetBlur(strength);
                yield return Shoot($"game-faint-{strength * 10:0}");
            }

            ViewMotion.IsOn = wasOn;
            var hasGotUp = false;
            UIManager.Instance.Faint.WakeUp("You fainted", "There was too much chlorine in the air.", () => hasGotUp = true);
            yield return Wait();
            Check(!Player.IsCaptured && Notebook.Stack.Top == Notebook.Faint, "the player cannot read why they fainted");
            Manager.GoBack();
            yield return Wait();
            Check(hasGotUp && Player.IsCaptured, "the player does not get up");
        }

        //Note: here and not in the other tests, as the heaps need the colors of the laboratory
        private IEnumerator Secrets_FollowWhatIsMoved()
        {
            var tools = new List<GameObject>();
            T Create<T>(string tool)
            {
                tools.Add(Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(LabToolBuilder.ToolFolder + tool + ".prefab"), 50 * Vector3.up, Quaternion.identity));
                foreach (var body in tools[^1].GetComponentsInChildren<Rigidbody>()) body.isKinematic = true;
                return tools[^1].GetComponentInChildren<T>();
            }

            bool Has(SecretContents secrets) => secrets != null && secrets.FindUnknown().Count == 1;

            var acid = new Substance("Unknown Acid", Molecules.HydrochloricAcid, (Molecules.Proton, 1), (Molecules.Chloride, 1)).WithSecret("1 M");
            var (bottle, spoon, dish) = (Create<BottleBehaviour>("Beaker"), Create<Spoon>("Spoon"), Create<SolidHolderBehaviour>("Evaporating Dish"));
            var (crucible, other) = (Create<Crucible>("Crucible"), Create<BottleBehaviour>("Beaker"));
            var (condenser, below) = (Create<Condenser>("Condenser Stand"), Create<BottleBehaviour>("Erlenmeyer Flask"));
            yield return Wait();

            ((IMixtureContainer)new SubstanceSupply(acid)).TryPourInto(bottle, 0.05f);
            bottle.AddSolidMolecule(Molecules.SilverChloride, 0.02f);
            spoon.Use(bottle.gameObject, 0.1f, 0);
            Check(!spoon.Portion.IsEmpty && Has(spoon.Portion.Secrets), "a spoon forgets what is unknown");
            spoon.Use(dish.gameObject, 10, 0);
            Check(spoon.Portion.IsEmpty && !Has(spoon.Portion.Secrets) && Has(dish.Secrets), "a dish forgets what is unknown");
            dish.Use(crucible.gameObject, 0.01f, 0);
            Check(Has(crucible.Secrets), "a crucible forgets what is unknown");
            dish.GetDropOptions(other.gameObject).Single().onClick();
            Check(dish.IsSolidEmpty() && !Has(dish.Secrets) && Has(other.Secrets), "a liquid forgets what was unknown in a dish");

            condenser.GetComponentInChildren<ToolSlot>().Put(below.GetMainTransform());
            bottle.GetDropOptions(condenser.gameObject).First(option => option.name == "Lead gas into").onClick();
            var steam = Mixture.Pure(Molecules.Water);
            steam.SetTemperature(375.5f);
            bottle.GasTube.Put(steam, 1);
            for (var i = 0; i < 20; i++) yield return Wait();
            Check(!below.IsEmpty() && Has(below.Secrets), "what condenses forgets what is unknown");

            var jars = Object.FindObjectsByType<SubstanceJar>(FindObjectsSortMode.None);
            var salt = jars.Single(jar => jar.GetMainTransform().name == "Unknown Salt");
            spoon.Portion.Clear();
            spoon.Use(salt.gameObject, 0.1f, 0);
            Check(Has(spoon.Portion.Secrets), "a spoon forgets that a salt is unknown");
            salt.GetDropOptions(dish.gameObject).First(option => option.name.StartsWith("Add")).onClick();
            Check(!dish.IsSolidEmpty() && Has(dish.Secrets), "a dish forgets that a salt is unknown");

            foreach (var tool in tools) Object.Destroy(tool);
            yield return Wait();
        }

        private IEnumerator Menu_Works()
        {
            Notebook.ShowMenu();
            yield return Wait();
            Check(Manager.IsViewOpen && !Player.IsCaptured, "the menu does not free the pointer");
            foreach (var (name, page) in new (string, IScreen)[] { ("compounds", Notebook.Compounds), ("new-compound", Notebook.NewCompound),
                         ("reactions", Notebook.AllReactions), ("new-reaction", Notebook.NewReaction), ("tools", Notebook.Tools) })
            {
                Notebook.Menu.Show(page);
                yield return Wait();
                yield return Shoot("game-" + name);
            }

            var before = Object.FindObjectsByType<BottleBehaviour>(FindObjectsSortMode.None).Length;
            Notebook.Tools.Create();
            yield return Wait();
            Check(Object.FindObjectsByType<BottleBehaviour>(FindObjectsSortMode.None).Length == before + 1, "there is no new tool");

            Manager.GoBack();
            yield return Wait();
            Check(!Manager.IsViewOpen && Player.IsCaptured, "the escape key does not lead back from the menu");
        }

        private IEnumerator Panels_Open()
        {
            UIManager.Instance.Utility.GuessPanelController.OpenPanel(Object.FindFirstObjectByType<Chalkboard>());
            Check(Notebook.Stack.Top == Notebook.Guess, "the question of the board did not open");
            Notebook.Stack.CloseAll();

            var finder = Object.FindFirstObjectByType<LabFinder>();
            UIManager.Instance.Utility.FindPanelController.OpenPanel(finder);
            Check(Notebook.Stack.Top == Notebook.Find, "the search did not open");
            yield return Shoot("game-find");
            Notebook.Stack.CloseAll();

            var chosen = false;
            UIManager.Instance.OptionsPanelController.SetupOptions(new List<(string, Action)> { ("Test", () => chosen = true) },
                new Vector2(Screen.width, Screen.height) / 2);
            UIManager.Instance.OptionsPanelController.OpenPanel();
            Check(UIManager.Instance.OptionsPanelController.IsOpen, "the options did not open");
            yield return Shoot("game-options");
            Manager.GoBack();
            yield return Wait();
            Check(!chosen && !Manager.IsViewOpen && Player.IsCaptured, "the escape key does not close the options");
        }

        private IEnumerator Marker_ShowsTheThing()
        {
            var finder = Object.FindFirstObjectByType<LabFinder>();
            var item = finder.GetItems().First(found => found.CanBeTaken);
            finder.Track(item);
            yield return Wait();
            var root = Manager.GetComponent<UIDocument>().rootVisualElement;
            Check(root.Q<Label>("marker-title").text == item.Name && root.Q("marker").resolvedStyle.display == DisplayStyle.Flex,
                "the marker does not show what is searched for");
            yield return Shoot("game-marker");
            finder.Stop();
            yield return Wait();
            Check(root.Q("marker").resolvedStyle.display == DisplayStyle.None, "the marker stays");
        }

        private IEnumerator Laboratory_StartsAgain()
        {
            var old = Manager;
            var engine = ChemLabEngine.Instance;
            Object.FindFirstObjectByType<BottleBehaviour>().GetComponentInParent<IHasName>()?.SetName("Old");
            Manager.GoBack();
            Press(Notebook.Shell.Pause.Root, "again-button");
            yield return Wait();
            Check(Notebook.Stack.Top == Notebook.Shell.Confirm, "it does not ask before it starts again");
            Press(Notebook.Shell.Confirm.Root, "confirm-button");
            yield return Wait();
            yield return Wait();

            Check(old == null, "the old interface is still there");
            Check(engine == null, "the old engine is still there");
            Check(ChemLabEngine.Instance != null, "there is no new engine");
            Check(ClientManager.Instance != null && ClientManager.Instance.mainCamera != null, "there is no new camera");
            Check(Notebook.Stack.Top == Notebook.Shell.Title && GamePause.IsPaused, "the new laboratory has no title");
            Press(Notebook.Shell.Title.Root, "start-button");
            yield return Wait();
            var time = TickClock.LabTime;
            for (var end = Time.realtimeSinceStartup + 1; Time.realtimeSinceStartup < end;) yield return null;
            Check(TickClock.LabTime > time, "the chemistry of the new laboratory does not run");
            Notebook.ShowMenu();
            Notebook.Menu.Show(Notebook.Compounds);
            yield return Wait();
            Notebook.Compounds.Search("Sulfuric Acid");
            Check(Notebook.Compounds.Shown.Contains(Molecules.SulfuricAcid), "the substances have no names");
        }

        private void Check(bool isRight, string problem)
        {
            if (!isRight) _problems.Add(problem);
        }

        private void Collect(string text, string stack, LogType type)
        {
            if (type is LogType.Error or LogType.Exception or LogType.Assert) _errors.Add(text + "\n" + stack);
        }

        private static void Press(VisualElement root, string name)
        {
            using var press = NavigationSubmitEvent.GetPooled();
            var button = root.Q<Button>(name);
            press.target = button;
            button.SendEvent(press);
        }

        private static IEnumerator Wait()
        {
            for (var i = 0; i < 20; i++) yield return null;
        }

        // The laboratory with the interface over it, as the player sees it
        private static IEnumerator Shoot(string name)
        {
            var size = new Vector2Int(1920, 1080);
            var document = Manager.GetComponent<UIDocument>();
            var (shared, camera) = (document.panelSettings, ClientManager.Instance.mainCamera);
            var texture = new RenderTexture(size.x, size.y, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            shared.targetTexture = texture;
            shared.clearColor = false;
            for (var i = 0; i < 25; i++)
            {
                camera.targetTexture = texture;
                //Note: the bars are for the shape of the window, not of the picture
                camera.rect = new Rect(0, 0, 1, 1);
                yield return null;
            }

            RenderTexture.active = texture;
            var image = new Texture2D(size.x, size.y, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, size.x, size.y), 0, 0);
            RenderTexture.active = null;
            Directory.CreateDirectory("Logs/shots");
            File.WriteAllBytes($"Logs/shots/{name}-1920x1080.png", image.EncodeToPNG());
            Object.Destroy(image);
            camera.targetTexture = null;
            shared.targetTexture = null;
        }
    }
}
