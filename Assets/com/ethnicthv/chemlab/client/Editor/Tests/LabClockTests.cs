using System.Linq;
using com.ethnicthv.chemlab.client.editor;
using com.ethnicthv.chemlab.client.game.device;
using com.ethnicthv.chemlab.engine;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace com.ethnicthv.chemlab.client.tests
{
    public class LabClockTests
    {
        private const double Hour = 3600;

        private GameObject _room;

        [SetUp]
        public void SetUp() => TickClock.Reset();

        [TearDown]
        public void TearDown()
        {
            TickClock.Reset();
            if (_room != null) Object.DestroyImmediate(_room);
        }

        [Test]
        public void Speed_GoesRoundThroughAllOfThem()
        {
            foreach (var speed in TickClock.Speeds.Skip(1).Append(TickClock.Speeds[0]))
            {
                LabTime.ChangeSpeed();
                Assert.AreEqual(speed, TickClock.Speed);
            }

            Assert.IsFalse(LabTime.IsFast);
        }

        [TestCase(1, "Normal time")]
        [TestCase(60, "1 s = 1 min")]
        [TestCase(3600, "1 s = 1 h")]
        public void Speed_IsDescribed(float speed, string text) => Assert.AreEqual(text, LabTime.DescribeSpeed(speed));

        [TestCase(8, "Day 1, 08:00")]
        [TestCase(23.99, "Day 1, 23:59")]
        [TestCase(24, "Day 2, 00:00")]
        [TestCase(61.5, "Day 3, 13:30")]
        public void Time_IsFormatted(double hours, string text) => Assert.AreEqual(text, LabTime.Format(hours * Hour + 0.5));

        [Test]
        public void Time_StartsInTheMorning() => Assert.AreEqual("Day 1, 08:00", LabTime.Format(LabTime.Now));

        [TestCase(3, 90, 0)]
        [TestCase(15, 90, 0)]
        [TestCase(8.5, 255, 180)]
        public void Hands_ShowTheTime(double hours, float hourHand, float minuteHand)
        {
            var (hour, minute, _) = LabTime.GetHands(hours * Hour);
            Assert.AreEqual(hourHand, hour, 0.01f);
            Assert.AreEqual(minuteHand, minute, 0.01f);
        }

        [Test]
        public void WallClock_TurnsItsHandsAndChangesTheSpeed()
        {
            _room = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(LabRoomBuilder.RoomPath));
            var clock = _room.GetComponentInChildren<WallClock>();
            clock.Show(3 * Hour);
            //Note: at three o'clock, the player sees the short hand point to the right
            var hand = clock.transform.Find("Hour Hand");
            Assert.AreEqual(1, Vector3.Dot(hand.up, clock.transform.right), 0.001f);
            Assert.AreEqual(1, Vector3.Dot(clock.transform.Find("Minute Hand").up, Vector3.up), 0.001f);
            Assert.IsTrue(clock.transform.Find("Second Hand").gameObject.activeSelf);

            StringAssert.Contains("1 min", clock.GetOperation());
            clock.Operate();
            clock.Operate();
            Assert.AreEqual(TickClock.FastestSpeed, TickClock.Speed);
            clock.Show(LabTime.Now);
            Assert.IsFalse(clock.transform.Find("Second Hand").gameObject.activeSelf);
            StringAssert.Contains("1 s = 1 h", clock.GetComponentsInChildren<TextMeshPro>().Last().text);
            StringAssert.Contains("normal", clock.GetOperation());
        }
    }
}
