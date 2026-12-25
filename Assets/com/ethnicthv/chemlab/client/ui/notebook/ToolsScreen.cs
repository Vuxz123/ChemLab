using System;
using System.Collections.Generic;
using com.ethnicthv.chemlab.client.game.room;
using UnityEngine.UIElements;

namespace com.ethnicthv.chemlab.client.ui.notebook
{
    /// <summary>
    /// Lists every kind of tool, and puts new ones into the laboratory.
    /// </summary>
    public class ToolsScreen : ListPage<ToolChoice>
    {
        private readonly Func<IEnumerable<ToolChoice>> _getTools;
        private readonly LabField _label;
        private readonly Label _message;
        private readonly Button _createButton;

        public ToolsScreen(VisualElement root, Func<IEnumerable<ToolChoice>> getTools) : base(root)
        {
            _getTools = getTools;
            _label = root.Q<LabField>("label");
            _message = root.Q<Label>("message");
            _createButton = root.Q<Button>("create-button");
            _createButton.SetEnabled(false);
            _createButton.clicked += Create;
            _label.Submitted += Create;
        }

        public override void OnShown()
        {
            base.OnShown();
            Say("");
        }

        protected override IEnumerable<ToolChoice> GetAll() => _getTools();

        protected override List<ToolChoice> Find(List<ToolChoice> all, string text)
        {
            return NameSearch.Find(all, text, tool => tool.Name, _ => null);
        }

        protected override (string, string) Describe(ToolChoice tool)
        {
            return (tool.Name, tool.Volume is { } volume ? Amount.WriteVolume(volume) : null);
        }

        protected override void ShowDetails(ToolChoice tool)
        {
            Root.Q<Label>("name").text = tool.Name;
            SetRow("volume", tool.Volume is { } volume ? Amount.WriteVolume(volume) : "");
            Root.Q("volume").style.display = tool.Volume.HasValue ? DisplayStyle.Flex : DisplayStyle.None;
            _label.Value = "";
            _label.style.display = tool.HasLabel ? DisplayStyle.Flex : DisplayStyle.None;
            _createButton.SetEnabled(true);
            Say("");
        }

        public void Create()
        {
            if (Selected == null) return;
            var place = Selected.Create(_label.Value.Trim());
            Say(place == null ? UiText.NoRoom : UiText.IsAt(Selected.Name, place), place == null);
            if (place != null) _label.Value = "";
        }

        private void Say(string message, bool isProblem = false)
        {
            _message.text = message;
            _message.EnableInClassList("page__problem", isProblem);
        }
    }
}
