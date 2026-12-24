using com.ethnicthv.chemlab.client.ui.notebook;
using NUnit.Framework;
using UnityEngine;

namespace com.ethnicthv.chemlab.client.tests
{
    /// <summary>
    /// A molecule follows the pointer that turns it.
    /// </summary>
    public class MoleculeViewTests
    {
        [Test]
        public void GetTurn_FollowsThePointer([Values(-10, 10)] float x, [Values(-10, 10)] float y)
        {
            var turn = MoleculeView.GetTurn(new Vector2(x, y), 0.5f);
            var camera = Turn(turn) * Vector3.back;

            // The camera goes to the other side, so the near side of the molecule moves with the pointer.
            // Down is positive in a panel
            Assert.AreEqual(-Mathf.Sign(x), Mathf.Sign(camera.x));
            Assert.AreEqual(Mathf.Sign(y), Mathf.Sign(camera.y));
        }

        [Test]
        public void GetTurn_IsInDegrees()
        {
            Assert.AreEqual(new Vector2(5, 0), MoleculeView.GetTurn(new Vector2(10, 0), 0.5f));
        }

        private static Quaternion Turn(Vector2 turn)
        {
            return Quaternion.AngleAxis(turn.x, Vector3.up) * Quaternion.AngleAxis(turn.y, Vector3.right);
        }
    }
}
