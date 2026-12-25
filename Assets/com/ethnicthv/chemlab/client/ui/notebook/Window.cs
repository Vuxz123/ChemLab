using System;
using com.ethnicthv.chemlab.client.api.ui;
using UnityEngine;
using UnityEngine.UIElements;

namespace com.ethnicthv.chemlab.client.ui.notebook
{
    /// <summary>
    /// A window that the player moves by its header. Others can stay open beside it, a click brings it to the front.
    /// All windows need the same parent, so that each of them can be the uppermost one.
    /// </summary>
    public abstract class Window : IScreen, IOpenablePanel, ICloseablePanel
    {
        private readonly ScreenStack _stack;
        private readonly VisualElement _window;
        private readonly VisualElement _header;
        private readonly Button _closeButton;

        // From the upper left corner of the window to the pointer that drags it
        private Vector2 _grip;
        private Vector2 _shift;

        // The layout only knows it later, and more than one thing can move the window until then
        private Vector2? _moved;

        public event Action Closed;

        public VisualElement Root { get; }

        public bool IsOpen { get; private set; }

        /// <summary> The upper left corner, in the units of the panel </summary>
        public Vector2 Place => _moved ?? _window.layout.position;

        protected Window(VisualElement root, ScreenStack stack)
        {
            Root = root;
            _stack = stack;
            root.StretchToParentSize();
            root.pickingMode = PickingMode.Ignore;
            root.style.display = DisplayStyle.None;
            _window = root.Q("window");
            _header = root.Q("header");
            _closeButton = root.Q<Button>("close-button");
            _closeButton.clicked += ClosePanel;
            //Note: titles can be names that players wrote
            root.Q<Label>("title").enableRichText = false;

            _window.RegisterCallback<PointerDownEvent>(_ => ComeToFront(), TrickleDown.TrickleDown);
            _window.RegisterCallback<GeometryChangedEvent>(_ => StayInside());
            root.RegisterCallback<GeometryChangedEvent>(_ => StayInside());
            _header.RegisterCallback<PointerDownEvent>(OnGrabbed);
            _header.RegisterCallback<PointerMoveEvent>(OnDragged);
            _header.RegisterCallback<PointerUpEvent>(pointer => _header.ReleasePointer(pointer.pointerId));
        }

        public virtual void OpenPanel() => _stack.Open(this);

        public void ClosePanel() => _stack.Close(this);

        public virtual void OnShown()
        {
            IsOpen = true;
            _closeButton.Focus();
        }

        public virtual void OnHidden()
        {
            IsOpen = false;
            Closed?.Invoke();
        }

        public void MoveTo(Vector2 place)
        {
            var inside = KeepInside(place, _window.layout.size, Root.layout.size);
            _moved = inside;
            _window.style.left = inside.x;
            _window.style.top = inside.y;
        }

        /// <summary>
        /// Appear beside the usual place, so that a window behind stays visible.
        /// </summary>
        public void Shift(Vector2 shift)
        {
            _shift = shift;
        }

        /// <param name="place"> The upper left corner </param>
        /// <param name="size"> Of the window </param>
        /// <param name="room"> Of the whole panel </param>
        /// <returns> The nearest place at which all of it is visible, or at least its header </returns>
        public static Vector2 KeepInside(Vector2 place, Vector2 size, Vector2 room)
        {
            return Vector2.Max(Vector2.zero, Vector2.Min(place, room - size));
        }

        protected void SetTitle(string title)
        {
            Root.Q<Label>("title").text = title;
        }

        private void ComeToFront()
        {
            if (_stack.Top != this) _stack.Open(this);
        }

        private void StayInside()
        {
            var (size, room) = (_window.layout.size, Root.layout.size);
            //Note: not known before the first layout, and nothing while it is closed
            if (float.IsNaN(size.x) || float.IsNaN(room.x) || size.x <= 0 || room.x <= 0) return;
            var place = Place + _shift;
            _shift = Vector2.zero;
            if (place != Place || KeepInside(place, size, room) != place) MoveTo(place);
        }

        private void OnGrabbed(PointerDownEvent pointer)
        {
            if (pointer.button != 0) return;
            _grip = (Vector2)pointer.position - Place;
            _header.CapturePointer(pointer.pointerId);
        }

        private void OnDragged(PointerMoveEvent pointer)
        {
            if (_header.HasPointerCapture(pointer.pointerId)) MoveTo((Vector2)pointer.position - _grip);
        }
    }
}
