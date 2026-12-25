using com.ethnicthv.chemlab.client.api.core.game;
using com.ethnicthv.chemlab.client.game.reaction;
using com.ethnicthv.chemlab.client.ui;
using UnityEngine;

namespace com.ethnicthv.chemlab.client.game.tool
{
    /// <summary>
    /// Writes a reaction on the chalkboard, the player chooses which one. If there is a question mark, it writes what it is.
    /// </summary>
    public class Chalk : HandheldTool
    {
        public override string GetUse(GameObject target, out HandPose pose)
        {
            pose = HandPose.Over;
            if (target.GetComponentInParent<Chalkboard>() is not { } board) return null;
            return board.Page.FindUnknown().Count > 0 ? "Write what the ? is" : "Write a reaction";
        }

        public override string Use(GameObject target, float seconds, float usedSeconds)
        {
            if (usedSeconds > 0) return null;
            var board = target.GetComponentInParent<Chalkboard>();
            var panels = UIManager.Instance.Utility;
            if (board.Page.FindUnknown().Count > 0) panels.GuessPanelController.OpenPanel(board);
            else panels.ReactionPanelController.OpenPanel(board);
            return null;
        }
    }
}
