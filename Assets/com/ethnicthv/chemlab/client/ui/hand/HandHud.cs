using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace com.ethnicthv.chemlab.client.ui.hand
{
    /// <summary>
    /// The point in the middle of the view, and what can be done with what is there.
    /// </summary>
    public class HandHud : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI nameText;
        [SerializeField] private TextMeshProUGUI hintText;
        [SerializeField] private TextMeshProUGUI messageText;

        public static string Hint(string key, string action)
        {
            return $"<color=#FFD45E>[{key}]</color> {action}";
        }

        public void Show(string target, IEnumerable<string> hints, string message)
        {
            gameObject.SetActive(true);
            nameText.text = target;
            hintText.text = string.Join("    ", hints);
            messageText.text = message;
        }

        public void Hide()
        {
            gameObject.SetActive(false);
        }
    }
}
