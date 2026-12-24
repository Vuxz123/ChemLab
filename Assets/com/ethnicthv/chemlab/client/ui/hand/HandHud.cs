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
        [SerializeField] private TextMeshProUGUI nameText;
        [SerializeField] private TextMeshProUGUI hintText;
        [SerializeField] private TextMeshProUGUI messageText;
        [SerializeField] private Image point;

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
