using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using com.ethnicthv.chemlab.client.api.core.game;
using com.ethnicthv.chemlab.client.core.renderer;
using com.ethnicthv.chemlab.client.editor;
using com.ethnicthv.chemlab.client.game.find;
using com.ethnicthv.chemlab.client.game.reaction;
using com.ethnicthv.chemlab.client.ui.notebook;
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
    /// What the notebook interface does only when it is on a screen.
    /// </summary>
    public class NotebookPlayTests
    {
        private const int FramesToSettle = 30;

        private static NotebookPreview Preview => Object.FindFirstObjectByType<NotebookPreview>();
        private static VisualElement Root => Preview.GetComponent<UIDocument>().rootVisualElement;

        private readonly List<string> _problems = new();

        //Note: one test, because it takes long to enter the play mode
        [UnityTest]
        public IEnumerator Notebook_WorksOnAScreen()
        {
            EditorSceneManager.OpenScene(NotebookPreviewBuilder.ScenePath);
            yield return new EnterPlayMode();
            yield return Settle();
            _problems.Clear();

            yield return MoleculeViews_ShareTheCamera();
            yield return MoleculeView_ComesBackAfterItWasRemoved();
            yield return Search_ShowsTheBestResults();
            foreach (var state in new[] { "", "is-hover", "is-focus" }) yield return Error_StaysRed(state);
            foreach (var state in new[] { "Hover", "Active", "Focus" }) yield return Tab_HasNoBackgroundOfAButton(state);

            yield return Options_AreWhereTheyLook();
            yield return Dialog_KeepsTheFocus();
            yield return Search_KeepsTheFocus();
            yield return Pour_CanBeCorrectedWithTheKeyboard();
            yield return AddToBottle_FillsOnlyWhatWasChosen();
            yield return Reactions_AreRefreshedWhileOpen();
            foreach (var kind in new[] { "lab-button", "lab-button--primary", "lab-button--danger", "lab-tab" })
            foreach (var state in new[] { "Hover", "Active", "Focus" })
                yield return Button_LooksLikeInTheGallery(kind, state);

            foreach (var state in new[] { "Hover", "Focus" })
            {
                yield return Input_LooksLikeInTheGallery(() => new LabField(), "unity-base-text-field", "unity-base-text-field__input", state);
                yield return Input_LooksLikeInTheGallery(() => Style(new Toggle(), "lab-toggle"), "unity-toggle", "unity-toggle__checkmark", state);
                yield return Input_LooksLikeInTheGallery(() => Style(new DropdownField(), "lab-dropdown"), "unity-base-popup-field",
                    "unity-base-popup-field__input", state);
            }

            var problems = string.Join("\n", _problems);
            yield return new ExitPlayMode();
            Assert.IsEmpty(problems);
        }

        private IEnumerator MoleculeViews_ShareTheCamera()
        {
            var camera = Preview.MoleculeCamera;
            var first = Preview.Compounds.View;
            var second = new MoleculeView { style = { position = Position.Absolute, width = 300, height = 200 } };
            Root.Add(second);
            second.Setup(camera.transform.parent, camera);
            yield return Settle();
            Check(IsDrawnBy(first, camera), "a view that shows nothing took the camera");

            second.Show(Molecules.Water.GetFormula());
            yield return Settle();
            Check(IsDrawnBy(second, camera), "the later view did not get the camera");

            first.ClearMolecule();
            Check(RenderProgram.Instance.HasAnyRenderEntity(), "a view cleared the molecule of another one");

            second.ClearMolecule();
            first.Show(Molecules.Water.GetFormula());
            yield return Settle();
            Check(IsDrawnBy(first, camera), "the first view did not get the camera back");
            second.RemoveFromHierarchy();
            yield return Settle();
            Check(IsDrawnBy(first, camera), "a removed view took the camera away");
        }

        private IEnumerator MoleculeView_ComesBackAfterItWasRemoved()
        {
            var camera = Preview.MoleculeCamera;
            var view = Preview.Compounds.View;
            var parent = view.parent;
            var index = parent.IndexOf(view);
            view.RemoveFromHierarchy();
            yield return Settle();
            Check(!camera.enabled || camera.targetTexture != null, "without a view, the camera draws over the laboratory");

            parent.Insert(index, view);
            yield return Settle();
            Check(IsDrawnBy(view, camera), "a view that was removed stays empty");
            Check(camera.enabled, "the camera stays off");
        }

        private IEnumerator Search_ShowsTheBestResults()
        {
            Preview.Compounds.Select(Molecules.SulfuricAcid);
            yield return Settle();
            var scroll = Preview.Compounds.Root.Q<ListView>("list").Q<ScrollView>();
            Check(scroll.scrollOffset.y > 0, "the chosen compound is not in view");

            Preview.Compounds.Search("i");
            yield return Settle();
            Check(Preview.Compounds.Shown.Contains(Molecules.SulfuricAcid), "the search is too narrow for this test");
            Check(scroll.scrollOffset.y == 0, "the best results of a search are not in view");
        }

        private IEnumerator Error_StaysRed(string state)
        {
            var field = new LabField { Error = "Not a number" };
            if (state != "") field.AddToClassList(state);
            Preview.Compounds.Root.Add(field);
            yield return Settle();
            var error = field.Q<Label>("error").resolvedStyle.color;
            var border = field.Q(className: "unity-base-text-field__input").resolvedStyle.borderTopColor;
            Check(border == error, $"the border of an error is {border} in the state '{state}'");
            field.RemoveFromHierarchy();
        }

        private IEnumerator Tab_HasNoBackgroundOfAButton(string state)
        {
            var tab = Root.Q<Button>("compounds-tab");
            var before = States.GetValue(tab);
            Enter(tab, state);
            yield return Settle();
            Check(tab.resolvedStyle.backgroundColor.a == 0, $"a tab has a background in the state {state}");
            States.SetValue(tab, before);
        }

        private IEnumerator Options_AreWhereTheyLook()
        {
            var layer = new VisualElement();
            Root.Add(layer);
            var stack = new ScreenStack();
            var menu = new OptionsMenu(layer, stack);
            var chosen = "";
            var options = new List<(string, Action)> { ("Pour", () => chosen = "Pour"), ("Name", () => chosen = "Name") };
            var middle = new Vector2(Screen.width, Screen.height) / 2;
            menu.SetupOptions(options, middle);
            menu.OpenPanel();
            yield return Settle();

            var box = layer.Q(className: "lab-menu").worldBound;
            var scale = Screen.width / Root.worldBound.width;
            Vector2 ToScreen(float x, float y) => new(x * scale, Screen.height - y * scale);
            Check(box.width > 100 && box.height > 60, $"the options are only {box.size}");
            Check(menu.Contains(middle), "the options are not at the pointer");
            Check(menu.Contains(ToScreen(box.xMin + 5, box.yMax - 5)), "a corner of the options is not found");
            Check(!menu.Contains(ToScreen(box.xMin - 10, box.center.y)), "left of the options counts as inside");
            Check(!menu.Contains(ToScreen(box.xMax + 10, box.center.y)), "right of the options counts as inside");
            Check(!menu.Contains(ToScreen(box.center.x, box.yMin - 10)), "above the options counts as inside");
            Check(!menu.Contains(ToScreen(box.center.x, box.yMax + 10)), "below the options counts as inside");

            var focused = layer.focusController.focusedElement as VisualElement;
            Check(focused?.Q<Label>()?.text == "Pour", "the first option does not have the focus");
            if (focused != null)
            {
                using var submit = NavigationSubmitEvent.GetPooled();
                submit.target = focused;
                focused.SendEvent(submit);
            }

            yield return Settle();
            Check(chosen == "Pour" && !menu.IsOpen, "the enter key does not choose the option");
            Check(!menu.Contains(middle), "closed options are still found");

            menu.OpenPanel();
            yield return Settle();
            using (var pointer = PointerDownEvent.GetPooled())
            {
                pointer.target = layer;
                layer.SendEvent(pointer);
            }

            yield return null;
            //Note: the hand closes them, a click that closes them earlier would also act in the laboratory
            Check(menu.IsOpen, "the options close before the hand sees the click");
            layer.RemoveFromHierarchy();
        }

        private IEnumerator Dialog_KeepsTheFocus()
        {
            var layer = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(
                "Assets/com/ethnicthv/assets/ui-toolkit/Screens/NameDialog.uxml").Instantiate();
            Root.Add(layer);
            var stack = new ScreenStack();
            var dialog = new NameDialog(layer, stack);
            var thing = new Thing();
            dialog.SetupPanel(thing);
            dialog.OpenPanel();
            yield return Settle();
            var focus = layer.focusController;
            Check(focus.focusedElement is VisualElement field && layer.Q("name").Contains(field), "the field does not have the focus");

            yield return CheckTab(layer, "name", "cancel-button", "write-button");
            layer.Q("cancel-button").Focus();
            foreach (var direction in new[] { NavigationMoveEvent.Direction.Up, NavigationMoveEvent.Direction.Down,
                         NavigationMoveEvent.Direction.Left, NavigationMoveEvent.Direction.Right })
                for (var i = 0; i < 4; i++)
                {
                    Move(layer, direction);
                    yield return null;
                    Check(focus.focusedElement is VisualElement next && layer.Contains(next), $"the focus left the dialog with {direction}");
                }

            dialog.OnShown();
            layer.Q<LabField>("name").Value = "New";
            var input = focus.focusedElement as VisualElement ?? layer;
            using (var enter = KeyDownEvent.GetPooled('\n', KeyCode.Return, EventModifiers.None))
            {
                enter.target = input;
                input.SendEvent(enter);
            }

            yield return Settle();
            Check(thing.GetName() == "New" && !stack.IsViewOpen, "the enter key does not finish the dialog");
            layer.RemoveFromHierarchy();
        }

        private IEnumerator Search_KeepsTheFocus()
        {
            var layer = AddScreen("SearchDialog");
            var dialog = new FindDialog(layer, new ScreenStack());
            var item = new FoundItem("Beaker", null, Preview.transform, true);
            dialog.OpenPanel(() => new List<FoundItem> { item }, _ => { });
            yield return Settle();
            yield return CheckTab(layer, "search", "list", "cancel-button");
            layer.RemoveFromHierarchy();
        }

        private IEnumerator Pour_CanBeCorrectedWithTheKeyboard()
        {
            var layer = AddScreen("PourDialog");
            var stack = new ScreenStack();
            var dialog = new PourDialog(layer, stack);
            dialog.SetupPanel(new PreviewVessel("A", 1, 0.5f), new PreviewVessel("B", 0.25f, 0.1f));
            dialog.OpenPanel();
            yield return Settle();
            var amount = layer.Q<LabField>("amount");
            Type(layer, "900");
            yield return Settle();
            Check(amount.Value == "900", $"typing 900 wrote '{amount.Value}'");
            PressEnter(layer);
            ReleaseEnter(layer);
            yield return Settle();
            Check(amount.Error != "", "900 mL are not refused");
            Type(layer, "150");
            yield return Settle();
            Check(amount.Value == "150", $"after a wrong amount, typing 150 wrote '{amount.Value}'");
            PressEnter(layer);
            yield return Settle();
            Check(!stack.IsViewOpen, "the corrected amount is not poured");
            layer.RemoveFromHierarchy();
        }

        private IEnumerator AddToBottle_FillsOnlyWhatWasChosen()
        {
            var layer = AddScreen("AddToBottleDialog");
            var bottles = new[] { new PreviewVessel("A", 1, 0), new PreviewVessel("B", 1, 0), new PreviewVessel("C", 1, 0) };
            var choices = bottles.Select((bottle, i) => new BottleChoice("Bottle " + i, bottle, null)).ToList();
            var dialog = new AddToBottleDialog(layer, new ScreenStack(), _ => choices, _ => "Water");
            dialog.SetupPanel(Molecules.Water);
            dialog.OpenPanel();
            yield return Settle();
            int CountFull() => bottles.Count(bottle => !((IMixtureContainer)bottle).IsEmpty());
            Type(layer, "50");
            //Note: a key that is held is pressed again and again
            for (var i = 0; i < 3; i++) PressEnter(layer);
            yield return Settle();
            Check(CountFull() == 0, $"the enter key in the amount filled {CountFull()} bottles");
            var focused = layer.focusController.focusedElement as VisualElement;
            Check(focused?.Q<Label>("text")?.text == "Bottle 0", "the enter key does not lead to the bottles");

            using (var submit = NavigationSubmitEvent.GetPooled())
            {
                submit.target = focused ?? layer;
                (focused ?? layer).SendEvent(submit);
            }

            yield return Settle();
            Check(CountFull() == 1, $"the enter key on a bottle filled {CountFull()} bottles");
            Type(layer, "20");
            yield return Settle();
            Check(layer.Q<LabField>("amount").Value == "20", "the next amount cannot be typed");
            layer.RemoveFromHierarchy();
        }

        // Once around forward and once backward, from the first part
        private IEnumerator CheckTab(VisualElement layer, params string[] order)
        {
            for (var i = 1; i <= order.Length * 2; i++)
            {
                var isForward = i <= order.Length;
                Move(layer, isForward ? NavigationMoveEvent.Direction.Next : NavigationMoveEvent.Direction.Previous);
                yield return null;
                yield return null;
                var expected = order[(isForward ? i : 2 * order.Length - i) % order.Length];
                var focused = layer.focusController.focusedElement as VisualElement;
                Check(focused != null && (layer.Q(expected) == focused || layer.Q(expected).Contains(focused)),
                    $"tab {i} leads to '{focused?.name}' instead of '{expected}'");
            }
        }

        private static VisualElement AddScreen(string name)
        {
            var layer = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(
                "Assets/com/ethnicthv/assets/ui-toolkit/Screens/" + name + ".uxml").Instantiate();
            Root.Add(layer);
            return layer;
        }

        // Keys go to the innermost part, which the focus controller does not tell
        private static readonly MethodInfo GetLeaf =
            typeof(FocusController).GetMethod("GetLeafFocusedElement", BindingFlags.Instance | BindingFlags.NonPublic);

        private static void Send(VisualElement layer, EventBase sent)
        {
            var focused = GetLeaf.Invoke(layer.focusController, null) as VisualElement ?? layer;
            sent.target = focused;
            focused.SendEvent(sent);
        }

        private static void Move(VisualElement layer, NavigationMoveEvent.Direction direction)
        {
            using var move = NavigationMoveEvent.GetPooled(direction);
            Send(layer, move);
        }

        private static void Type(VisualElement layer, string text)
        {
            foreach (var character in text)
            {
                using var key = KeyDownEvent.GetPooled(character, KeyCode.None, EventModifiers.None);
                Send(layer, key);
            }
        }

        // As a keyboard does it: the key, then its character
        private static void PressEnter(VisualElement layer)
        {
            using var key = KeyDownEvent.GetPooled('\0', KeyCode.Return, EventModifiers.None);
            Send(layer, key);
            using var character = KeyDownEvent.GetPooled('\n', KeyCode.None, EventModifiers.None);
            Send(layer, character);
        }

        private static void ReleaseEnter(VisualElement layer)
        {
            using var key = KeyUpEvent.GetPooled('\0', KeyCode.Return, EventModifiers.None);
            Send(layer, key);
        }

        private IEnumerator Reactions_AreRefreshedWhileOpen()
        {
            var layer = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(
                "Assets/com/ethnicthv/assets/ui-toolkit/Screens/SearchDialog.uxml").Instantiate();
            Root.Add(layer);
            var count = 0;
            var dialog = new ReactionDialog(layer, new ScreenStack());
            dialog.OpenPanel(() =>
            {
                count++;
                return new List<ReactionSpot>();
            }, _ => { });
            yield return Settle();
            var focused = layer.focusController.focusedElement;
            Check(focused is VisualElement field && layer.Q("search").Contains(field), "the search does not have the focus");
            var end = Time.realtimeSinceStartup + 1.2f;
            while (Time.realtimeSinceStartup < end) yield return null;
            Check(count is >= 3 and <= 6, $"the reactions were read {count} times in 1.5 seconds");
            Check(layer.focusController.focusedElement == focused, "refreshing took the focus away");

            dialog.ClosePanel();
            count = 0;
            end = Time.realtimeSinceStartup + 0.8f;
            while (Time.realtimeSinceStartup < end) yield return null;
            Check(count == 0, "a closed dialog still reads the reactions");
            layer.RemoveFromHierarchy();
        }

        private class Thing : IHasName
        {
            private string _name = "Old";
            public string GetName() => _name;
            public void SetName(string newName) => _name = newName;
        }

        // The gallery shows a state with a class, players see the real one
        private IEnumerator Button_LooksLikeInTheGallery(string kind, string state)
        {
            var (real, shown) = (new Button(), new Button());
            foreach (var button in new[] { real, shown })
            {
                button.AddToClassList(kind.Split("--")[0]);
                button.AddToClassList(kind);
                Preview.Compounds.Root.Add(button);
            }

            shown.AddToClassList("is-" + state.ToLowerInvariant());
            yield return null;
            Enter(real, state);
            yield return Settle();
            var (a, b) = (real.resolvedStyle, shown.resolvedStyle);
            Check(a.backgroundColor == b.backgroundColor && a.borderTopColor == b.borderTopColor && a.color == b.color,
                $"{kind} in the state {state} has {a.backgroundColor}, {a.borderTopColor}, {a.color} instead of " +
                $"{b.backgroundColor}, {b.borderTopColor}, {b.color}");
            real.RemoveFromHierarchy();
            shown.RemoveFromHierarchy();
        }

        private IEnumerator Input_LooksLikeInTheGallery(Func<VisualElement> make, string field, string box, string state)
        {
            var (real, shown) = (make(), make());
            Preview.Compounds.Root.Add(real);
            Preview.Compounds.Root.Add(shown);
            shown.AddToClassList("is-" + state.ToLowerInvariant());
            yield return null;
            Enter(real.Q(className: field), state);
            //Note: what is under the pointer is in this state too
            if (state == "Hover") Enter(real.Q(className: box), state);
            yield return Settle();
            var (a, b) = (real.Q(className: box).resolvedStyle, shown.Q(className: box).resolvedStyle);
            Check(a.backgroundColor == b.backgroundColor && a.borderTopColor == b.borderTopColor,
                $"{box} in the state {state} has {a.backgroundColor}, {a.borderTopColor} instead of {b.backgroundColor}, {b.borderTopColor}");
            real.RemoveFromHierarchy();
            shown.RemoveFromHierarchy();
        }

        private static VisualElement Style(VisualElement element, string className)
        {
            element.AddToClassList(className);
            return element;
        }

        private static readonly PropertyInfo States =
            typeof(VisualElement).GetProperty("pseudoStates", BindingFlags.Instance | BindingFlags.NonPublic);

        private static void Enter(VisualElement element, string state)
        {
            States.SetValue(element, Enum.ToObject(States.PropertyType,
                Convert.ToInt32(States.GetValue(element)) | Convert.ToInt32(Enum.Parse(States.PropertyType, state))));
        }

        private void Check(bool isRight, string problem)
        {
            if (!isRight) _problems.Add(problem);
        }

        private static bool IsDrawnBy(VisualElement view, Camera camera)
        {
            return PictureOf(view) != null && PictureOf(view) == camera.targetTexture;
        }

        private static RenderTexture PictureOf(VisualElement view) => view.resolvedStyle.backgroundImage.renderTexture;

        private static IEnumerator Settle()
        {
            var end = Time.realtimeSinceStartup + 0.3f;
            for (var i = 0; i < FramesToSettle || Time.realtimeSinceStartup < end; i++) yield return null;
        }
    }
}
