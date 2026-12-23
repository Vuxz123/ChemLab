using TMPro;
using UnityEngine;

namespace com.ethnicthv.chemlab.client.ui.hand
{
    /// <summary>
    /// Gives a text an outline, so that it can be read in front of bright and dark things.
    /// </summary>
    [RequireComponent(typeof(TMP_Text))]
    public class TextBackground : MonoBehaviour
    {
        [SerializeField] private float width = 0.22f;
        [SerializeField] private Color color = new(0.05f, 0.07f, 0.1f, 1);

        private void Awake()
        {
            var text = GetComponent<TMP_Text>();
            text.outlineWidth = width;
            text.outlineColor = color;
        }
    }
}
