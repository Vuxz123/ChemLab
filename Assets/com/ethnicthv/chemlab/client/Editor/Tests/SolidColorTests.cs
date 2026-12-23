using com.ethnicthv.chemlab.client.core.game;
using com.ethnicthv.chemlab.engine.molecule;
using NUnit.Framework;

namespace com.ethnicthv.chemlab.client.tests
{
    public class SolidColorTests
    {
        [Test]
        public void Salt_HasItsOwnColor()
        {
            var color = SolidColors.Get(Molecules.CopperHydroxide);
            Assert.Greater(color.b, color.r + 0.2f);
            Assert.AreEqual(1, color.a);
        }

        [Test]
        public void WhiteSalt_IsWhite()
        {
            var color = SolidColors.Get(Molecules.SodiumChloride);
            Assert.Greater(color.r, 0.9f);
            Assert.AreEqual(color.r, color.b, 0.05f);
            Assert.AreEqual(1, color.a);
        }

        [Test]
        public void Metal_IsGray()
        {
            var color = SolidColors.Get(Molecules.Iron);
            Assert.That(color.r, Is.InRange(0.4f, 0.85f));
        }
    }
}
