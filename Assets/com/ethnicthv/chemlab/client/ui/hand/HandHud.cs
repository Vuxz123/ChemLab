using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace com.ethnicthv.chemlab.client.ui.hand
{
    /// <summary>
    /// The point in the middle of the view, and what can be done with what is there.
    /// </summary>
    public class HandHud : MonoBehaviour
    {
        [Tooltip("Beside the point, around the name")]
        [SerializeField] private RectTransform tooltip;
        [SerializeField] private TextMeshProUGUI nameText;
        [SerializeField] private TextMeshProUGUI hintText;
        [SerializeField] private TextMeshProUGUI messageText;
        [SerializeField] private Image point;

        private static readonly Vector2 TooltipBorder = new(12, 7);
        private const float WidestTooltip = 640;
        private const float ActiveSize = 1.7f;
        private const float PointSpeed = 18;
        private static readonly Color ActiveColor = new(1, 0.83f, 0.37f, 1);

        private Color _restColor;
        private float _part;
        private bool _isActive;

        private void Awake()
        {
            _restColor = point.color;
        }

        private void Update()
        {
            _part = Mathf.Lerp(_part, _isActive ? 1 : 0, 1 - Mathf.Exp(-PointSpeed * Time.unscaledDeltaTime));
            point.rectTransform.localScale = Vector3.one * Mathf.Lerp(1, ActiveSize, _part);
            point.color = Color.Lerp(_restColor, ActiveColor, _part);
        }

        /// <param name="isActive"> Whether there is something to use in the middle of the view </param>
        public void Point(bool isActive)
        {
            _isActive = isActive;
        }

        public static string Hint(string key, string action)
        {
            return $"<color=#FFD45E>[{key}]</color> {action}";
        }

        /// <param name="target"> What is in the middle of the view, null if nothing </param>
        /// <param name="hints"> What the player can do </param>
        /// <param name="message"> What has just happened </param>
        /// <param name="labels"> What the player has written on it </param>
        public void Show(string target, IEnumerable<string> hints, string message, string labels = null)
        {
            gameObject.SetActive(true);
            ShowTooltip(target, labels);
            hintText.text = string.Join("    ", hints);
            messageText.text = message;
        }

        private void ShowTooltip(string target, string labels)
        {
            if (!string.IsNullOrEmpty(labels))
            {
                labels = $"<color=#FFD45E><noparse>{labels}</noparse></color>";
                target = string.IsNullOrEmpty(target) ? labels : $"{target}\n{labels}";
            }

            var isShown = !string.IsNullOrEmpty(target);
            tooltip.gameObject.SetActive(isShown);
            if (!isShown || nameText.text == target) return;
            nameText.text = target;
            var size = nameText.GetPreferredValues(target, WidestTooltip, 0);
            tooltip.sizeDelta = new Vector2(Mathf.Min(size.x, WidestTooltip), size.y) + 2 * TooltipBorder;
        }

        public void Hide()
        {
            gameObject.SetActive(false);
        }
    }
}
