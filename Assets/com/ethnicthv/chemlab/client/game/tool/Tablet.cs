using System;
using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.chemlab.client.api.core.game;
using com.ethnicthv.chemlab.client.core.game;
using com.ethnicthv.chemlab.client.core.game.hand;
using com.ethnicthv.chemlab.client.game.device;
using com.ethnicthv.chemlab.client.game.effect;
using com.ethnicthv.chemlab.client.game.label;
using com.ethnicthv.chemlab.client.ui;
using UnityEngine;

namespace com.ethnicthv.chemlab.client.game.tool
{
    /// <summary>
    /// Has apps that calculate. Its camera reads labels: it knows what is written there, and not what is in the vessel.
    /// </summary>
    public class Tablet : HandheldTool, IControlPanel
    {
        public override string GetUse(GameObject target, out HandPose pose)
        {
            pose = HandPose.Rest;
            return target.GetComponentInParent<IInteractable>() == null ? null : "Take a photo of the label";
        }

        public override string Use(GameObject target, float seconds, float usedSeconds)
        {
            if (usedSeconds > 0) return null;
            var label = FindLabel(target, PointerRaycast.GetRay());
            LabSound.Play(EffectAssets.Instance.click, transform.position, 0.6f);
            if (label == null) return "There is no label on it";
            UIManager.Instance.Tablet.ShowPhoto(label);
            return null;
        }

        /// <returns> The label in the middle of the view, or else the first one on the tool. Null if there is none </returns>
        public static string FindLabel(GameObject target, Ray ray)
        {
            if (target.GetComponentInParent<IInteractable>() is not Component tool) return null;
            var middle = target.TryGetComponent<Collider>(out var collider) ? Sticker.FindAt(collider, ray) : null;
            return (middle != null ? middle : Sticker.FindOn(tool).FirstOrDefault())?.Text;
        }

        public string GetOperation(int control) => "Open the apps";

        public void Operate(int control) => UIManager.Instance.Tablet.OpenPanel();

        public override List<(string name, Action onClick)> GetOptions()
        {
            return new List<(string name, Action onClick)> { ("Open the apps", () => Operate(0)) };
        }
    }
}
