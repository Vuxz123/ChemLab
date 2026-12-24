using com.ethnicthv.chemlab.client.core.game;
using UnityEngine;
using UnityEngine.UI;

namespace com.ethnicthv.chemlab.client.ui
{
    /// <summary>
    /// Turns the motion of the view while walking on and off.
    /// </summary>
    [RequireComponent(typeof(Toggle))]
    public class ViewMotionToggle : MonoBehaviour
    {
        private void Awake()
        {
            var toggle = GetComponent<Toggle>();
            toggle.SetIsOnWithoutNotify(ViewMotion.IsOn);
            toggle.onValueChanged.AddListener(isOn => ViewMotion.IsOn = isOn);
        }
    }
}
