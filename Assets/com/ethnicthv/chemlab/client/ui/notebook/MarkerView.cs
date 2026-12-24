using System.Globalization;
using com.ethnicthv.chemlab.client.ui.hand;
using UnityEngine;
using UnityEngine.UIElements;

namespace com.ethnicthv.chemlab.client.ui.notebook
{
    /// <summary>
    /// Shows where the thing is that the player searches for, and how far away.
    /// </summary>
    public class MarkerView
    {
        // In the units of the panel
        private const float Margin = 130;
        private const float Height = 32;
        private const float TextDistance = 45;

        private readonly VisualElement _root;
        private readonly VisualElement _arrow;
        private readonly VisualElement _text;
        private readonly Label _title;
        private readonly Label _distance;

        public MarkerView(VisualElement root)
        {
            _root = root.Q("marker");
            _arrow = root.Q("marker-arrow");
            _text = root.Q("marker-text");
            _title = root.Q<Label>("marker-title");
            _distance = root.Q<Label>("marker-distance");
            //Note: players name their things
            _title.enableRichText = false;
            _arrow.generateVisualContent += DrawArrow;
            Hide();
        }

        /// <param name="viewportPoint"> The top of the thing in the view of the camera, from 0 to 1, and how far in front of it </param>
        /// <param name="title"> What it is </param>
        /// <param name="meters"> How far away it is </param>
        public void Show(Vector3 viewportPoint, string title, float meters)
        {
            _root.style.display = DisplayStyle.Flex;
            _title.text = title;
            _distance.text = meters.ToString("0.0", CultureInfo.InvariantCulture) + " m";
            var size = _root.layout.size;
            //Note: the size is not known before the first layout
            if (float.IsNaN(size.x) || size.x <= 0 || size.y <= 0) return;
            var (arrow, text, angle) = Place(viewportPoint, size);
            _arrow.style.translate = new Translate(arrow.x, arrow.y);
            _arrow.style.rotate = new Rotate(angle);
            _text.style.translate = new Translate(text.x, text.y);
        }

        public void Hide()
        {
            _root.style.display = DisplayStyle.None;
        }

        /// <returns> The middle of the arrow and of the text from the upper left corner, and the clockwise angle of an arrow
        /// that points to the right </returns>
        public static (Vector2 Arrow, Vector2 Text, float Angle) Place(Vector3 viewportPoint, Vector2 size)
        {
            var place = MarkerPlace.Find(viewportPoint, size, Margin);
            //Note: over the thing, it points down to it
            var direction = place.IsOutside ? place.Position.normalized : Vector2.down;
            var arrow = place.IsOutside ? place.Position : place.Position + Vector2.up * Height;
            //Note: always on the side of the middle, where there is room
            var isBelow = place.IsOutside && place.Position.y > 0;
            var text = arrow + (isBelow ? Vector2.down : Vector2.up) * TextDistance;
            return (ToPanel(arrow, size), ToPanel(text, size), -Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
        }

        // In a panel, down is positive
        private static Vector2 ToPanel(Vector2 fromMiddle, Vector2 size)
        {
            return new Vector2(size.x / 2 + fromMiddle.x, size.y / 2 - fromMiddle.y);
        }

        private static void DrawArrow(MeshGenerationContext context)
        {
            var rect = context.visualElement.contentRect;
            var style = context.visualElement.resolvedStyle;
            var painter = context.painter2D;
            painter.fillColor = style.color;
            painter.strokeColor = style.unityTextOutlineColor;
            painter.lineWidth = 2;
            painter.lineJoin = LineJoin.Round;
            painter.BeginPath();
            painter.MoveTo(new Vector2(rect.xMin, rect.yMin));
            painter.LineTo(new Vector2(rect.xMax, rect.center.y));
            painter.LineTo(new Vector2(rect.xMin, rect.yMax));
            painter.ClosePath();
            painter.Fill();
            painter.Stroke();
        }
    }
}
