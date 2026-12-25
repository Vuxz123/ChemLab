using System.Collections.Generic;
using com.ethnicthv.chemlab.client.api.core;
using com.ethnicthv.chemlab.client.game.reaction;
using com.ethnicthv.chemlab.client.game.room;
using UnityEngine.UIElements;

namespace com.ethnicthv.chemlab.client.ui.notebook
{
    /// <summary>
    /// Asks what a substance is that the player had to find out. It only tells whether the answer is right.
    /// </summary>
    public class GuessDialog : Dialog
    {
        private readonly ITranslator _translator;
        private readonly LabField _answer;

        private IReadOnlyList<Substance> _unknown;

        protected override VisualElement First => _answer;

        public GuessDialog(VisualElement root, ScreenStack stack, ITranslator translator) : base(root, stack)
        {
            _translator = translator;
            _answer = root.Q<LabField>("answer");
            _answer.Submitted += Answer;
            root.Q<Button>("write-button").clicked += Answer;
        }

        public void OpenPanel(Chalkboard board) => OpenPanel(board.Page.FindUnknown());

        /// <param name="unknown"> The answer can be any of them </param>
        public void OpenPanel(IReadOnlyList<Substance> unknown)
        {
            _unknown = unknown;
            _answer.Value = "";
            _answer.Error = null;
            OpenPanel();
        }

        public void Answer()
        {
            if (string.IsNullOrWhiteSpace(_answer.Value))
            {
                _answer.Error = UiText.IsMissing;
                return;
            }

            var isRight = false;
            foreach (var substance in _unknown) isRight |= substance.TryFindOut(_answer.Value, _translator);
            if (isRight) ClosePanel();
            else _answer.Error = UiText.WrongAnswer;
        }
    }
}
