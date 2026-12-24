using com.ethnicthv.chemlab.client.api.core.game;
using com.ethnicthv.chemlab.client.game.reaction;
using com.ethnicthv.chemlab.client.ui;
using UnityEngine;

namespace com.ethnicthv.chemlab.client.game.tool
{
    /// <summary>
    /// Writes a reaction on the chalkboard, the player chooses which one.
    /// </summary>
    public class Chalk : HandheldTool
    {
        public override string GetUse(GameObject target, out HandPose pose)
        {
            pose = HandPose.Over;
            return target.GetComponentInParent<Chalkboard>() == null ? null : "Write a reaction";
        }

        public override string Use(GameObject target, float seconds, float usedSeconds)
        {
            if (usedSeconds <= 0)
                UIManager.Instance.Utility.ReactionPanelController.OpenPanel(target.GetComponentInParent<Chalkboard>());
            return null;
        }
    }
}
