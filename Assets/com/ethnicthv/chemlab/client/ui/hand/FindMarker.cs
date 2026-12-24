using TMPro;
using UnityEngine;

namespace com.ethnicthv.chemlab.client.ui.hand
{
    /// <summary>
    /// Shows where the thing is that the player searches for, and how far away.
    /// </summary>
    public class FindMarker : MonoBehaviour
    {
        // On the canvas
        private const float Margin = 130;
        private const float Height = 32;
        private const float TextDistance = 45;

        [SerializeField] private RectTransform arrow;
        [SerializeField] private TextMeshProUGUI text;

        /// <param name="view"> The camera of the player </param>
        /// <param name="target"> The top of the thing </param>
        /// <param name="title"> What it is </param>
        /// <param name="meters"> How far away it is </param>
        public void Show(Camera view, Vector3 target, string title, float meters)
        {
            var size = ((RectTransform)transform.parent).rect.size;
            var place = MarkerPlace.Find(view.WorldToViewportPoint(target), size, Margin);
            //Note: over the thing, it points down to it
            var direction = place.IsOutside ? place.Position.normalized : Vector2.down;
            arrow.anchoredPosition = place.IsOutside ? place.Position : place.Position + Vector2.up * Height;
            arrow.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
            //Note: always on the side of the middle, where there is room
            var isBelow = place.IsOutside && place.Position.y > 0;
            text.rectTransform.anchoredPosition = arrow.anchoredPosition + (isBelow ? Vector2.down : Vector2.up) * TextDistance;
            text.text = $"{title}  <alpha=#BB>{meters:0.0} m";
        }
    }
}
