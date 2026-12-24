using System.Collections.Generic;
using com.ethnicthv.chemlab.client.core.game;
using com.ethnicthv.chemlab.client.game.reaction;
using com.ethnicthv.chemlab.client.game.room;
using UnityEngine;

namespace com.ethnicthv.chemlab.client.ui.utility
{
    /// <summary>
    /// Lists the vessels in which something reacts, to write one of them on the board.
    /// </summary>
    public class ReactionPanelController : SearchPanelController<ReactionSpot>
    {
        // In seconds, reactions go on while the player reads
        private const float RefreshInterval = 0.5f;

        private Chalkboard _board;
        private float _rest;

        protected override string Instruction => "Choose a reaction to write";
        protected override string EmptyMessage => "Nothing reacts right now";

        public void OpenPanel(Chalkboard board)
        {
            _board = board;
            _rest = RefreshInterval;
            OpenPanel();
        }

        private void Update()
        {
            _rest -= Time.unscaledDeltaTime;
            if (_rest > 0) return;
            _rest = RefreshInterval;
            Refresh();
        }

        protected override List<ReactionSpot> GetAll()
        {
            return ReactionSpot.FindAll(ClientManager.Instance.mainCamera.transform.position);
        }

        protected override List<ReactionSpot> Search(List<ReactionSpot> all, string text)
        {
            //Note: the ones that react now are the first ones
            return string.IsNullOrWhiteSpace(text)
                ? all
                : NameSearch.Find(all, text, spot => spot.Name, spot => spot.Reactions.Entries[0].Equation.Plain);
        }

        protected override (string Title, string Detail) Describe(ReactionSpot spot) => (spot.Name, spot.Describe());

        protected override void Choose(ReactionSpot spot)
        {
            _board.Follow(spot);
            ClosePanel();
        }
    }
}
