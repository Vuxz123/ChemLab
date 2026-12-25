using System;
using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.chemlab.client.api.core.game;
using com.ethnicthv.chemlab.client.ui.notebook;
using UnityEngine;

namespace com.ethnicthv.chemlab.client.game.room
{
    /// <summary>
    /// The kinds of tools that the player can get in the menu. New ones are put on the bench if there is room.
    /// </summary>
    public class ToolSupply : MonoBehaviour
    {
        [Serializable]
        public class Entry
        {
            public string name;
            public GameObject prefab;
        }

        [SerializeField] private List<Entry> tools = new();
        [Tooltip("What new tools become a part of")]
        [SerializeField] private Transform container;
        [Tooltip("Where new tools are put")]
        [SerializeField] private Shelf bench;

        private List<ToolChoice> _choices;

        /// <summary> The same ones each time, so that the menu knows which one was chosen </summary>
        public IReadOnlyList<ToolChoice> GetTools()
        {
            return _choices ??= tools.Select(tool =>
            {
                var bottle = tool.prefab.GetComponentInChildren<BottleBehaviour>(true);
                return new ToolChoice(tool.name, bottle == null ? null : bottle.GetMaxVolume(), FindNamed(tool.prefab) != null,
                    label => Create(tool.prefab, label));
            }).ToList();
        }

        /// <returns> Where it is, null if there is no room for it </returns>
        public string Create(GameObject prefab, string label)
        {
            var tool = Instantiate(prefab, container);
            tool.name = prefab.name;
            var place = FindPlace(tool.transform, tool.GetComponentInChildren<BoxCollider>());
            if (place == null)
            {
                if (Application.isPlaying) Destroy(tool);
                else DestroyImmediate(tool);
                return null;
            }

            FindNamed(tool)?.SetName(label);
            return place;
        }

        // The bench if there is room, or else the nearest counter, or else the nearest cabinet
        private string FindPlace(Transform tool, BoxCollider box)
        {
            if (bench.TryPlace(tool, box)) return UiText.OnTheBench;
            var others = FindObjectsByType<Shelf>(FindObjectsSortMode.None).Where(shelf => shelf != bench)
                .OrderBy(shelf => shelf.IsStorage)
                .ThenBy(shelf => (shelf.transform.position - bench.transform.position).sqrMagnitude);
            var found = others.FirstOrDefault(shelf => shelf.TryPlace(tool, box));
            if (found == null) return null;
            return found.IsStorage ? UiText.InACabinet : UiText.OnACounter;
        }

        private static IHasName FindNamed(GameObject tool) => tool.transform.GetChild(0).GetComponent<IHasName>();
    }
}
