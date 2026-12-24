using System;
using com.ethnicthv.chemlab.client.api.core.game;
using com.ethnicthv.chemlab.client.game.effect;
using com.ethnicthv.chemlab.engine;
using TMPro;
using UnityEngine;

namespace com.ethnicthv.chemlab.client.game.device
{
    /// <summary>
    /// Shows the time of the laboratory, and makes it faster when it is touched.
    /// </summary>
    public class WallClock : MonoBehaviour, IOperable
    {
        // Per second. The time only changes with each tick, but the hands turn all the time
        private const float Correction = 6;

        // In seconds of the player, a larger difference is a new start
        private const float LargestDifference = 1;

        [SerializeField] private Transform hourHand;
        [SerializeField] private Transform minuteHand;
        [Tooltip("Not shown when an hour goes by in a second, as it would only flicker")]
        [SerializeField] private Transform secondHand;
        [SerializeField] private TextMeshPro display;
        [Tooltip("What lights up when the player looks at it")]
        [SerializeField] private Transform visiblePart;

        private double _shown;

        public Transform VisiblePart => visiblePart;

        public string GetOperation()
        {
            var next = LabTime.NextSpeed;
            return next > 1 ? $"Speed up the time: {LabTime.DescribeSpeed(next)}" : "Back to normal time";
        }

        public void Operate()
        {
            LabTime.ChangeSpeed();
            LabSound.Play(EffectAssets.Instance.click, transform.position, 0.8f);
        }

        private void OnEnable()
        {
            _shown = LabTime.Now;
        }

        private void Update()
        {
            _shown += Time.deltaTime * TickClock.Speed;
            var difference = LabTime.Now - _shown;
            _shown += Math.Abs(difference) > LargestDifference * TickClock.Speed
                ? difference
                : difference * (1 - Mathf.Exp(-Correction * Time.deltaTime));
            Show(_shown);
        }

        /// <param name="seconds"> See <see cref="LabTime.Now"/> </param>
        public void Show(double seconds)
        {
            var (hour, minute, second) = LabTime.GetHands(seconds);
            Turn(hourHand, hour);
            Turn(minuteHand, minute);
            Turn(secondHand, second);
            secondHand.gameObject.SetActive(TickClock.Speed < TickClock.FastestSpeed);
            display.text = $"{LabTime.Format(LabTime.Now)}\n{LabTime.DescribeSpeed(TickClock.Speed)}";
        }

        private static void Turn(Transform hand, float degrees)
        {
            hand.localRotation = Quaternion.Euler(0, 0, -degrees);
        }
    }
}
