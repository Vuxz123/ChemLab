using System.Linq;
using com.ethnicthv.chemlab.engine.molecule;
using NUnit.Framework;

namespace com.ethnicthv.chemlab.engine.tests
{
    public class AmphotericTests
    {
        private static readonly Molecule ZincHydroxide = SaltCatalog.Get(Molecules.ZincIon, Molecules.Hydroxide);
        private static readonly Molecule AluminumHydroxide = SaltCatalog.Get(Molecules.AluminumIon, Molecules.Hydroxide);
        private static readonly Molecule NickelHydroxide = SaltCatalog.Get(Molecules.NickelIon, Molecules.Hydroxide);

        private static Bottle Chloride(Molecule metal, params (Molecule, float)[] others)
        {
            return new Bottle(others.Concat(new[] { (metal, 0.05f), (Molecules.Chloride, 0.05f * metal.GetCharge()) }).ToArray());
        }

        private static void AddLye(Bottle bottle, float moles)
        {
            bottle.Add(Molecules.SodiumIon, moles);
            bottle.Add(Molecules.Hydroxide, moles);
        }

        private static void AddAcid(Bottle bottle, float moles)
        {
            bottle.Add(Molecules.Proton, moles);
            bottle.Add(Molecules.Chloride, moles);
        }

        private static void Check(Molecule metal, Molecule solid, Molecule complex)
        {
            var bottle = Chloride(metal);
            AddLye(bottle, 0.05f * metal.GetCharge());
            Assert.AreEqual(0.05f, bottle.Wait(30).Moles(solid), 0.001f, "a little lye");

            AddLye(bottle, 2);
            bottle.Wait(60);
            Assert.AreEqual(0, bottle.Moles(solid), 0.0001f, "much lye");
            Assert.AreEqual(0.05f, bottle.Moles(complex), 0.0005f);
            Assert.AreEqual(0, bottle.TotalCharge(), 0.001f);

            AddAcid(bottle, 2);
            Assert.AreEqual(0.05f, bottle.Wait(30).Moles(solid), 0.001f, "neutral again");

            AddAcid(bottle, 0.5f);
            bottle.Wait(60);
            Assert.AreEqual(0.05f, bottle.Moles(metal), 0.001f, "much acid");
            Assert.AreEqual(0, bottle.TotalCharge(), 0.001f);
        }

        [Test]
        public void ZincHydroxide_DissolvesInABaseAndInAnAcid()
        {
            Check(Molecules.ZincIon, ZincHydroxide, Molecules.Zincate);
        }

        [Test]
        public void AluminumHydroxide_DissolvesInABaseAndInAnAcid()
        {
            Check(Molecules.AluminumIon, AluminumHydroxide, Molecules.Aluminate);
        }

        [Test]
        public void OtherHydroxides_StayInABase()
        {
            foreach (var solid in new[] { Molecules.MagnesiumHydroxide, Molecules.IronTrihydroxide, NickelHydroxide })
            {
                var bottle = new Bottle((solid, 0.05f), (Molecules.SodiumIon, 2), (Molecules.Hydroxide, 2)).Wait(60);
                Assert.AreEqual(0.05f, bottle.Moles(solid), 0.0001f, solid.GetFullID());
            }
        }

        [Test]
        public void CarbonDioxide_MakesAluminumHydroxideFromAluminate()
        {
            var bottle = new Bottle((Molecules.Aluminate, 0.03f), (Molecules.SodiumIon, 0.05f), (Molecules.Hydroxide, 0.02f)).Wait(5);
            Assert.AreEqual(0.03f, bottle.Moles(Molecules.Aluminate), 0.002f);
            for (var i = 0; i < 10; i++)
            {
                bottle.Add(Molecules.CarbonDioxide, 0.02f);
                bottle.Wait(5);
            }

            Assert.AreEqual(0.03f, bottle.Moles(AluminumHydroxide), 0.001f);
        }

        [Test]
        public void Ammonia_DissolvesTheHydroxideOfZinc_ButNotOfAluminum()
        {
            var zinc = Chloride(Molecules.ZincIon, (Molecules.Ammonia, 3)).Wait(60);
            Assert.AreEqual(0.05f, zinc.Moles(Molecules.TetraamminezincIon), 0.002f);
            Assert.Less(zinc.Moles(ZincHydroxide), 0.001f);

            var aluminum = Chloride(Molecules.AluminumIon, (Molecules.Ammonia, 2)).Wait(60);
            Assert.AreEqual(0.05f, aluminum.Moles(AluminumHydroxide), 0.002f);
        }

        private static readonly Molecule Aluminum = Bottle.Read("linear:Al");

        private static Bottle MetalInLye(Molecule metal, float moles, float lye) =>
            new((metal, moles), (Molecules.SodiumIon, lye), (Molecules.Hydroxide, lye));

        [Test]
        public void Aluminum_InLye_GivesHydrogen()
        {
            var bottle = MetalInLye(Aluminum, 0.05f, 2).WaitHours(2);
            Assert.AreEqual(0, bottle.Moles(Aluminum), 0.001f);
            Assert.AreEqual(0.05f, bottle.Moles(Molecules.Aluminate), 0.001f);
            Assert.AreEqual(0.075f, bottle.Gas(Molecules.Hydrogen), 0.002f);
            Assert.AreEqual(1.95f, bottle.Moles(Molecules.Hydroxide), 0.01f);
            Assert.AreEqual(0, bottle.TotalCharge(), 0.001f);
        }

        [Test]
        public void Zinc_InLye_IsSlowerThanAluminum()
        {
            var zinc = MetalInLye(Molecules.Zinc, 0.05f, 2).WaitHours(24);
            var gas = zinc.Gas(Molecules.Hydrogen);
            Assert.Greater(gas, 0.0005f);
            Assert.AreEqual(gas, zinc.Moles(Molecules.Zincate), 0.0002f);
            Assert.Less(gas, MetalInLye(Aluminum, 0.05f, 2).WaitHours(1).Gas(Molecules.Hydrogen) / 3);
        }

        [Test]
        public void OtherMetals_StayInLye()
        {
            foreach (var metal in new[] { Molecules.Iron, Molecules.Copper, Molecules.Silver })
            {
                var bottle = MetalInLye(metal, 0.05f, 2).Wait(60);
                Assert.AreEqual(0.05f, bottle.Moles(metal), 0.00001f, metal.GetFullID());
                Assert.AreEqual(0, bottle.Gas(Molecules.Hydrogen));
            }
        }

        [Test]
        public void ZincAndAluminum_StayInPlainWater()
        {
            foreach (var metal in new[] { Molecules.Zinc, Aluminum })
            {
                var bottle = new Bottle((metal, 0.05f)).Wait(60);
                Assert.AreEqual(0.05f, bottle.Moles(metal), 0.00001f, metal.GetFullID());
            }
        }

        [Test]
        public void Nickel_WithMuchAmmonia_IsBlue()
        {
            var bottle = Chloride(Molecules.NickelIon, (Molecules.Ammonia, 3)).Wait(60);
            Assert.AreEqual(0.05f, bottle.Moles(Molecules.HexaamminenickelIon), 0.002f);
            var (complex, ion) = (bottle.Mixture.GetLiquidColor(), Chloride(Molecules.NickelIon).Wait(1).Mixture.GetLiquidColor());
            Assert.Greater(complex.b, complex.g);
            Assert.Greater(ion.g, ion.b);
        }
    }
}
