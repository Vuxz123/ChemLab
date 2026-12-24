using System;
using System.Collections.Generic;
using com.ethnicthv.chemlab.client.api.ui.options;
using UnityEngine;
using UnityEngine.UIElements;

namespace com.ethnicthv.chemlab.client.ui.notebook
{
    /// <summary>
    /// What can be done with a thing. A click beside it closes it.
    /// </summary>
    public class OptionsMenu : IScreen, IOptionsPanelController
    {
        // How far the pointer is inside the corner, in the units of the panel
        private const float PointerInset = 20;

        private readonly ScreenStack _stack;
        private readonly VisualElement _box = new();
        private IReadOnlyList<(string Name, Action OnChosen)> _options = Array.Empty<(string, Action)>();
        private Vector2 _screenPoint;

        public VisualElement Root { get; }

        public bool IsOpen { get; private set; }

        public OptionsMenu(VisualElement root, ScreenStack stack)
        {
            Root = root;
            _stack = stack;
            root.StretchToParentSize();
            root.style.display = DisplayStyle.None;
            root.RegisterCallback<PointerDownEvent>(pointer =>
            {
                if (pointer.target == Root) ClosePanel();
            });
            _box.AddToClassList("lab-menu");
            _box.style.position = Position.Absolute;
            _box.RegisterCallback<GeometryChangedEvent>(_ => Place());
            root.Add(_box);
        }

        /// <param name="options"> Their names, and what they do </param>
        /// <param name="position"> On the screen, from the lower left corner </param>
        public void SetupOptions(IReadOnlyList<(string, Action)> options, Vector2 position)
        {
            _options = options;
            _screenPoint = position;
            _box.Clear();
            for (var i = 0; i < options.Count; i++) _box.Add(MakeOption(i));
            Place();
        }

        public void OpenPanel() => _stack.Open(this);

        public void ClosePanel() => _stack.Close(this);

        public void OnShown()
        {
            IsOpen = true;
            if (_box.childCount > 0) _box[0].Focus();
        }

        public void OnHidden()
        {
            IsOpen = false;
        }

        public void Choose(int index)
        {
            var onChosen = _options[index].OnChosen;
            //Note: closed first, the action may open a dialog
            ClosePanel();
            onChosen?.Invoke();
        }

        public bool Contains(Vector2 screenPoint)
        {
            return IsOpen && Root.panel != null && _box.worldBound.Contains(ToPanel(screenPoint));
        }

        /// <param name="point"> The pointer </param>
        /// <param name="size"> Of the menu </param>
        /// <param name="room"> Of the whole panel </param>
        /// <returns> The upper left corner, so that all of the menu is visible </returns>
        public static Vector2 FindPlace(Vector2 point, Vector2 size, Vector2 room)
        {
            return Vector2.Max(Vector2.zero, Vector2.Min(point - Vector2.one * PointerInset, room - size));
        }

        private void Place()
        {
            if (Root.panel == null) return;
            var place = FindPlace(Root.WorldToLocal(ToPanel(_screenPoint)), _box.layout.size, Root.layout.size);
            if (float.IsNaN(place.x) || float.IsNaN(place.y)) return;
            _box.style.left = place.x;
            _box.style.top = place.y;
        }

        //Note: a panel begins at the upper left corner
        private Vector2 ToPanel(Vector2 screenPoint)
        {
            return RuntimePanelUtils.ScreenToPanel(Root.panel, new Vector2(screenPoint.x, Screen.height - screenPoint.y));
        }

        private VisualElement MakeOption(int index)
        {
            var row = new VisualElement { focusable = true };
            row.AddToClassList("lab-row");
            var text = new Label(_options[index].Name) { enableRichText = false, pickingMode = PickingMode.Ignore };
            text.AddToClassList("lab-row__text");
            row.Add(text);
            row.AddManipulator(new Clickable(() => Choose(index)));
            row.RegisterCallback<NavigationSubmitEvent>(submit =>
            {
                submit.StopPropagation();
                Choose(index);
            });
            return row;
        }
    }
}
