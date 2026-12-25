using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine.UIElements;

namespace com.ethnicthv.chemlab.client.ui.notebook
{
    /// <summary>
    /// A page of the menu on which the player describes something new. What is wrong is written below each field.
    /// </summary>
    public abstract class FormPage : IScreen
    {
        private readonly Label _message;

        public VisualElement Root { get; }

        protected FormPage(VisualElement root)
        {
            Root = root;
            _message = root.Q<Label>("message");
            _message.enableRichText = false;
            root.Q<Button>("create-button").clicked += Create;
        }

        public virtual void OnShown() => Say("");

        public virtual void OnHidden() { }

        public abstract void Create();

        /// <summary> Every field by its name in the errors </summary>
        protected abstract IEnumerable<(string Name, LabField Field)> GetFields();

        /// <summary> "BoilingPoint" is the field "boiling-point" </summary>
        protected LabField GetField(string name)
        {
            return Root.Q<LabField>(Regex.Replace(name, "(?<!^)[A-Z]", letter => "-" + letter.Value).ToLowerInvariant());
        }

        /// <param name="errors"> By the name of the field. What belongs to no field is told at the button </param>
        protected void ShowErrors(IReadOnlyDictionary<string, string> errors)
        {
            var fields = GetFields().ToList();
            foreach (var (name, field) in fields) field.Error = errors.TryGetValue(name, out var error) ? error : null;
            var other = errors.Keys.Except(fields.Select(entry => entry.Name)).Select(name => errors[name]).FirstOrDefault();
            Say(other ?? (errors.Count > 0 ? UiText.LookAtTheFields : ""), errors.Count > 0);
            fields.Find(entry => errors.ContainsKey(entry.Name)).Field?.Focus();
        }

        protected void Say(string message, bool isProblem = false)
        {
            _message.text = message;
            _message.EnableInClassList("page__problem", isProblem);
        }
    }
}
