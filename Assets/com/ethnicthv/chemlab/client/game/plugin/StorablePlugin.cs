using System;
using System.Collections.Generic;
using _VuTH.Common.Log;
using com.ethnicthv.chemlab.client.api.core.game;
using com.ethnicthv.chemlab.client.core.game.hand;
using com.ethnicthv.chemlab.client.game.room;
using UnityEngine;

namespace com.ethnicthv.chemlab.client.game.plugin
{
    public class StorablePlugin : MonoBehaviour, IInteractablePlugin, IStorable
    {
        [SerializeField] private string storageTexKey;
        
        public void OnGetOptions(ref List<(string name, Action onClick)> options)
        {
            //Note: what is in the hand or on a machine must be put down first
            if (!GetComponent<BoxCollider>().enabled || ToolSlot.FindOf(GetMainTransform()) != null) return;
            options.Add(("Store", () =>
            {
                if (!Shelf.TryStore(GetMainTransform(), GetComponent<BoxCollider>()))
                    this.LogWarning("There is no room left in the cabinets");
            }));
        }

        public string GetStorageTexKey()
        {
            return storageTexKey;
        }

        public Transform GetMainTransform()
        {
            return transform.parent;
        }
    }
}