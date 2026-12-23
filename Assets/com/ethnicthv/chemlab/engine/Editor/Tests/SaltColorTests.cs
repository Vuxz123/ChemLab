using com.ethnicthv.chemlab.engine.molecule;
using NUnit.Framework;

namespace com.ethnicthv.chemlab.engine.tests
{
    public class SaltColorTests
    {
        private static (int Red, int Green, int Blue) Color(string code)
        {
            var color = Bottle.Read("linear:" + code).GetColor();
            return ((color >> 16) & 255, (color >> 8) & 255, color & 255);
        }

        [Test]
        public void UnknownSalt_HasTheColorOfItsIons()
        {
            var copper = Color("Cu^2.O^-1N^1(=O)O^-1.O^-1N^1(=O)O^-1");
            Assert.Greater(copper.Blue, copper.Red + 20);

            var nickel = Color("Ni^2.Cl^-1.Cl^-1");
            Assert.Greater(nickel.Green, nickel.Red + 20);

            var cobalt = Color("Co^2.Cl^-1.Cl^-1");
            Assert.Greater(cobalt.Red, cobalt.Green + 20);

            Assert.AreEqual((255, 255, 255), Color("K^1.Br^-1"));
        }

        [Test]
        public void SulfidesOfHeavyMetals_AreBlack()
        {
            Assert.Less(Color("Cu^2.S^-2").Red, 60);
            Assert.Less(Color("Pb^2.S^-2").Green, 60);
            Assert.AreEqual((255, 255, 255), Color("Zn^2.S^-2"));
        }

        [Test]
        public void UnknownIon_HasAColorInWater()
        {
            Assert.IsFalse(Bottle.Read("linear:Ni^2").IsColorless());
            var (red, green, _) = Color("Ni^2");
            Assert.Greater(green, red + 20);
        }

        [Test]
        public void KnownSalt_KeepsItsColor()
        {
            Assert.AreEqual(unchecked((int)0xFFC8DCE8), Molecules.CopperSulfate.GetColor());
        }
    }
}
