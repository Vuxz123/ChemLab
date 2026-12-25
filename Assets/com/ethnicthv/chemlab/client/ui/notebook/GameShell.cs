using System;
using com.ethnicthv.chemlab.client.core.game;
using UnityEngine.UIElements;

namespace com.ethnicthv.chemlab.client.ui.notebook
{
    /// <summary>
    /// What every game has around it: the title, the pause menu, the settings, the keys, and the way out.
    /// </summary>
    public class GameShell
    {
        private readonly ScreenStack _stack;
        private readonly Action _startAgain;
        private readonly Action _quit;

        public TitleScreen Title { get; }
        public PauseMenu Pause { get; }
        public SettingsDialog Settings { get; }
        public ControlsDialog Controls { get; }
        public ConfirmDialog Confirm { get; }

        /// <param name="add"> Makes a screen of this name and puts it over the others </param>
        /// <param name="startAgain"> Makes a new laboratory </param>
        /// <param name="quit"> Ends the game </param>
        public GameShell(Func<string, VisualElement> add, ScreenStack stack, IScreenModes modes, Action startAgain, Action quit)
        {
            _stack = stack;
            _startAgain = startAgain;
            _quit = quit;
            Title = new TitleScreen(add("TitleScreen"), stack, GamePause.Set);
            Pause = new PauseMenu(add("PauseMenu"), stack, GamePause.Set);
            Settings = new SettingsDialog(add("SettingsDialog"), stack, modes);
            Controls = new ControlsDialog(add("ControlsDialog"), stack);
            Confirm = new ConfirmDialog(add("ConfirmDialog"), stack);
            foreach (var root in new[] { Title.Root, Pause.Root })
            {
                root.Q<Button>("settings-button").clicked += Settings.OpenPanel;
                root.Q<Button>("controls-button").clicked += Controls.OpenPanel;
            }

            //Note: nothing has been done yet that could be lost
            Title.Root.Q<Button>("quit-button").clicked += () => _quit();
            Pause.Root.Q<Button>("quit-button").clicked += () => Confirm.Ask(UiText.QuitTitle, UiText.NothingIsSaved, UiText.Quit, _quit);
            Pause.Root.Q<Button>("again-button").clicked += () => Confirm.Ask(UiText.AgainTitle, UiText.NothingIsSaved, UiText.StartAgain, _startAgain);
        }

        /// <summary>
        /// The escape key: close what is open, or pause when nothing is.
        /// </summary>
        public void GoBack()
        {
            if (!_stack.TryCloseTop()) Pause.OpenPanel();
        }
    }
}
