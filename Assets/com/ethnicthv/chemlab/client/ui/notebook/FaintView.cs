using System;
using com.ethnicthv.chemlab.client.core.game;
using UnityEngine.UIElements;

namespace com.ethnicthv.chemlab.client.ui.notebook
{
    /// <summary>
    /// What a player sees who is about to faint, and what they read when they wake up. It never flickers, and gets blurred
    /// only for those who like their view to move.
    /// </summary>
    public class FaintView : Dialog
    {
        private readonly VisualElement _shade;
        private readonly Action<float> _blur;
        private readonly ScreenStack _stack;
        private Action _onClosed;

        protected override VisualElement First => Root.Q("cancel-button");

        /// <param name="shade"> Lies over the view </param>
        /// <param name="root"> A dialog with one button </param>
        /// <param name="blur"> Blurs the laboratory, from 0 to 1. Can be null </param>
        public FaintView(VisualElement shade, VisualElement root, ScreenStack stack, Action<float> blur) : base(root, stack)
        {
            _shade = shade;
            _shade.pickingMode = PickingMode.Ignore;
            _shade.AddToClassList("lab-faint");
            _stack = stack;
            _blur = blur;
            root.Q<Button>("confirm-button").RemoveFromHierarchy();
            root.Q<Button>("cancel-button").text = UiText.GetUp;
        }

        /// <param name="strength"> From 0, which is a clear view, to 1, when nothing can be seen anymore </param>
        public void SetBlur(float strength)
        {
            //Note: this way, what is not a number is clear
            strength = strength > 0 ? Math.Min(strength, 1) : 0;
            _shade.style.opacity = strength;
            _blur?.Invoke(ViewMotion.IsOn ? strength : 0);
        }

        /// <summary>
        /// The player wakes up: the view is clear again, and tells what went wrong.
        /// </summary>
        /// <param name="onClosed"> Called once, when the player has read it. Can be null </param>
        public void WakeUp(string title, string reason, Action onClosed)
        {
            SetBlur(0);
            _stack.CloseAll();
            Root.Q<Label>("title").text = title;
            Root.Q<Label>("text").text = reason;
            _onClosed = onClosed;
            OpenPanel();
        }

        public override void OnHidden()
        {
            //Note: forgotten first, as it may wake the player up again
            var action = _onClosed;
            _onClosed = null;
            action?.Invoke();
        }
    }
}
