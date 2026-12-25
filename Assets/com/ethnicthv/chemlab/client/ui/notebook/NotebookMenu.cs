using System;
using System.Collections.Generic;
using UnityEngine.UIElements;

namespace com.ethnicthv.chemlab.client.ui.notebook
{
    /// <summary>
    /// The notebook with its tabs. Opens at the page that was read last.
    /// </summary>
    public class NotebookMenu : IScreen
    {
        private const string ChosenClass = "lab-tab--on";

        private readonly List<(Button Tab, IScreen Page)> _pages = new();
        private bool _isShown;

        public VisualElement Root { get; }

        public IScreen Page { get; private set; }

        /// <summary> Also when it was closed with the escape key </summary>
        public event Action Closed;

        public NotebookMenu(VisualElement root)
        {
            Root = root;
            root.StretchToParentSize();
            root.style.display = DisplayStyle.None;
        }

        /// <param name="tab"> The name of its tab </param>
        public void AddPage(string tab, IScreen page)
        {
            var button = Root.Q<Button>(tab);
            button.clicked += () => Show(page);
            _pages.Add((button, page));
            page.Root.style.display = DisplayStyle.None;
            if (Page == null) Show(page);
        }

        public void Show(IScreen page)
        {
            if (Page == page) return;
            var old = Page;
            Page = page;
            foreach (var (tab, other) in _pages)
            {
                tab.EnableInClassList(ChosenClass, other == page);
                other.Root.style.display = other == page ? DisplayStyle.Flex : DisplayStyle.None;
            }

            if (!_isShown) return;
            old?.OnHidden();
            page.OnShown();
        }

        public void OnShown()
        {
            _isShown = true;
            Page?.OnShown();
        }

        public void OnHidden()
        {
            _isShown = false;
            Page?.OnHidden();
            Closed?.Invoke();
        }
    }
}
