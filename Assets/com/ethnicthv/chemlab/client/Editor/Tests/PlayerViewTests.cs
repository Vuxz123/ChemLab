using com.ethnicthv.chemlab.client.core.game;
using NUnit.Framework;
using UnityEngine;

namespace com.ethnicthv.chemlab.client.tests
{
    public class PlayerViewTests
    {
        [Test]
        public void Turn_FollowsThePointer()
        {
            var view = new PlayerView(10, 20);
            view.Turn(new Vector2(30, 10));
            Assert.AreEqual(40, view.Yaw, 0.001f);
            Assert.AreEqual(10, view.Pitch, 0.001f);
        }

        [Test]
        public void Turn_StopsBeforeTheViewIsUpsideDown()
        {
            var view = new PlayerView(0, 0);
            view.Turn(new Vector2(0, -500));
            Assert.AreEqual(PlayerView.SteepestPitch, view.Pitch);
            view.Turn(new Vector2(0, 900));
            Assert.AreEqual(-PlayerView.SteepestPitch, view.Pitch);
        }

        [Test]
        public void GetDirection_IsAlongTheViewAndLevel()
        {
            var view = new PlayerView(90, 60);
            Assert.Less(Vector3.Distance(Vector3.right, view.GetDirection(Vector2.up)), 0.001f);
            Assert.Less(Vector3.Distance(Vector3.back, view.GetDirection(Vector2.right)), 0.001f);
        }

        [Test]
        public void GetDirection_IsNotFasterAcross()
        {
            var view = new PlayerView(0, 0);
            Assert.AreEqual(1, view.GetDirection(Vector2.one).magnitude, 0.001f);
            Assert.AreEqual(Vector3.zero, view.GetDirection(Vector2.zero));
        }

        [Test]
        public void PointerPress_WithoutMovement_IsAClick()
        {
            var press = new PointerPress();
            press.Begin();
            press.Move(new Vector2(1, 1));
            Assert.IsFalse(press.IsDrag);
            Assert.IsTrue(press.End());
        }

        [Test]
        public void PointerPress_ThatMovedAndCameBack_IsADrag()
        {
            var press = new PointerPress();
            press.Begin();
            press.Move(new Vector2(20, 0));
            press.Move(new Vector2(-20, 0));
            Assert.IsTrue(press.IsDrag);
            Assert.IsFalse(press.End());
        }

        [Test]
        public void PointerPress_ForgetsTheLastDrag()
        {
            var press = new PointerPress();
            press.Move(new Vector2(50, 0));
            Assert.IsFalse(press.IsDrag, "moved without being pressed");
            Assert.IsFalse(press.End(), "ended without being pressed");
            press.Begin();
            press.Move(new Vector2(50, 0));
            press.End();
            press.Begin();
            Assert.IsTrue(press.End());
        }
    }
}
