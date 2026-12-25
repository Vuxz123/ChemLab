using System;
using System.Collections.Generic;
using com.ethnicthv.chemlab.client.game.reaction;
using com.ethnicthv.chemlab.client.game.room;
using UnityEngine.UIElements;

namespace com.ethnicthv.chemlab.client.ui.notebook
{
    /// <summary>
    /// Lists the vessels in which something reacts, to write one of them on the board.
    /// </summary>
    public class ReactionDialog : SearchDialog<ReactionSpot>
    {
        // In milliseconds, reactions go on while the player reads
        private const long RefreshInterval = 500;

        private readonly IVisualElementScheduledItem _refreshing;
        private Func<List<ReactionSpot>> _getSpots;
        private Action<ReactionSpot> _follow;

        protected override string EmptyMessage => UiText.NothingReacts;

        public ReactionDialog(VisualElement root, ScreenStack stack) : base(root, stack, UiText.ReactionsTitle, UiText.ChooseReaction)
        {
            _refreshing = root.schedule.Execute(Refresh).Every(RefreshInterval);
            _refreshing.Pause();
        }

        public void OpenPanel(Func<List<ReactionSpot>> getSpots, Action<ReactionSpot> follow)
        {
            _getSpots = getSpots;
            _follow = follow;
            OpenPanel();
        }

        public void OpenPanel(Chalkboard board)
        {
            OpenPanel(() => ReactionSpot.FindAll(ClientManager.Instance.mainCamera.transform.position), board.Follow);
        }

        public override void OnShown()
        {
            base.OnShown();
            _refreshing.ExecuteLater(RefreshInterval);
        }

        public override void OnHidden()
        {
            _refreshing.Pause();
        }

        protected override List<ReactionSpot> GetAll() => _getSpots();

        protected override List<ReactionSpot> Find(List<ReactionSpot> all, string text)
        {
            //Note: the ones that react now are the first ones
            return string.IsNullOrWhiteSpace(text)
                ? all
                : NameSearch.Find(all, text, spot => spot.Name, spot => spot.Reactions.Entries[0].Equation.Plain);
        }

        protected override (string, string) Describe(ReactionSpot spot) => (spot.Name, spot.Describe());

        protected override object GetIdentity(ReactionSpot spot) => spot.Owner;

        protected override void Choose(ReactionSpot spot)
        {
            ClosePanel();
            _follow(spot);
        }
    }
}
