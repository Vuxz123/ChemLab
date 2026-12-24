using UnityEngine.UIElements;

namespace com.ethnicthv.chemlab.client.ui.notebook
{
    /// <summary>
    /// The time of the laboratory, and how fast it runs.
    /// </summary>
    public class TimeView
    {
        private const string FastClass = "hud__time--fast";

        private readonly VisualElement _root;
        private readonly Label _now;
        private readonly Label _speed;

        public TimeView(VisualElement root)
        {
            _root = root.Q("time");
            _now = root.Q<Label>("time-now");
            _speed = root.Q<Label>("time-speed");
        }

        public void Show(string time, string speed, bool isFast)
        {
            _now.text = time;
            _speed.text = speed;
            _root.EnableInClassList(FastClass, isFast);
        }
    }
}
