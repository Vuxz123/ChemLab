using System;
using UnityEngine.UIElements;

namespace com.ethnicthv.chemlab.client.ui.notebook
{
    /// <summary>
    /// Leads to the menu and back, and turns the motion of the view while walking on and off.
    /// </summary>
    public class ToolbarView
    {
        private const string OnClass = "lab-tab--on";

        private readonly Func<bool> _getMotion;
        private readonly Toggle _motion;
        private readonly Button _laboratory;
        private readonly Button _menu;

        public event Action LaboratoryChosen;
        public event Action MenuChosen;

        public ToolbarView(VisualElement root, Func<bool> getMotion, Action<bool> setMotion)
        {
            _getMotion = getMotion;
            _motion = root.Q<Toggle>("motion");
            Refresh();
            _motion.RegisterValueChangedCallback(change => setMotion(change.newValue));
            _laboratory = root.Q<Button>("laboratory-button");
            _laboratory.clicked += () => LaboratoryChosen?.Invoke();
            _menu = root.Q<Button>("menu-button");
            _menu.clicked += () => MenuChosen?.Invoke();
            SetMenuOpen(false);
        }

        public void SetMenuOpen(bool isOpen)
        {
            _menu.EnableInClassList(OnClass, isOpen);
            _laboratory.EnableInClassList(OnClass, !isOpen);
        }

        /// <summary> Show whether the motion is on, it can be changed somewhere else too </summary>
        public void Refresh() => _motion.SetValueWithoutNotify(_getMotion());
    }
}
