using System.Linq;
using com.ethnicthv.chemlab.engine.molecule;
using NUnit.Framework;

namespace com.ethnicthv.chemlab.engine.tests
{
    public class IonComplexTests
    {
        /// <summary> The two parts mixed, with a little more tartrate and base than in the usual recipe </summary>
        private static Bottle Fehling(params (Molecule, float)[] others)
        {
            return new Bottle(others.Concat(new[]
            {
                (Molecules.Copper2Ion, 0.1f), (Molecules.Sulfate, 0.1f), (Molecules.PotassiumSodiumTartrate, 0.8f),
                (Molecules.SodiumIon, 1.2f), (Molecules.Hydroxide, 1.2f)
            }).ToArray());
        }

        [TestCase("silver_chloride")]
        [TestCase("silver_bromide")]
        public void Fixer_DissolvesSilverSalts(string salt)
        {
            var solid = Molecule.GetMolecule(salt);
            var bottle = new Bottle((solid, 0.05f), (Molecules.SodiumThiosulfate, 0.5f)).Wait(120);
            Assert.Less(bottle.Moles(solid), 0.0001f);
            Assert.AreEqual(0.05f, bottle.Moles(Molecules.SilverThiosulfateIon), 0.001f);
            Assert.AreEqual(0, bottle.TotalCharge(), 0.001f);
        }

        [Test]
        public void SilverIodide_DissolvesAsMuchAsItsConstantsTell()
        {
            var iodide = SaltCatalog.Get(Molecules.SilverIon, Molecules.Iodide);
            var bottle = new Bottle((iodide, 0.2f), (Molecules.SodiumThiosulfate, 0.2f)).Wait(300);
            var water = bottle.Mixture.GetMoles(Molecules.Water) / Molecules.Water.GetPureConcentration() * bottle.Volume;
            var (complex, ion, free) = (bottle.Moles(Molecules.SilverThiosulfateIon) / water, bottle.Moles(Molecules.Iodide) / water,
                bottle.Moles(Molecules.Thiosulfate) / water);
            var expected = iodide.SolubilityProduct * 4.7E13;
            Assert.AreEqual(expected, complex * ion / (free * free), expected * 0.03);
        }

        [Test]
        public void Fehling_IsClearAndBlue()
        {
            var bottle = Fehling().Wait(120);
            Assert.Less(bottle.Moles(Molecules.CopperHydroxide), 0.001f);
            Assert.AreEqual(0.1f, bottle.Moles(Molecules.CopperTartrateIon), 0.002f);
            Assert.AreEqual(0, bottle.TotalCharge(), 0.001f);
            var color = bottle.Mixture.GetLiquidColor();
            Assert.Greater(color.b, color.r + 0.25f);
            var before = bottle.Moles(Molecules.CopperTartrateIon);
            Assert.AreEqual(before, bottle.Wait(20).Moles(Molecules.CopperTartrateIon), 0.0001f);
        }

        [Test]
        public void Acid_BreaksTheTartrateComplex()
        {
            var bottle = Fehling().Wait(60);
            bottle.Add(Molecules.Proton, 4);
            bottle.Add(Molecules.Nitrate, 4);
            bottle.Wait(300);
            Assert.Less(bottle.Moles(Molecules.CopperTartrateIon), 0.001f);
            //Note: the solubility of copper tartrate is only estimated, so some of it can be a solid
            Assert.AreEqual(0.1f, bottle.Moles(Molecules.Copper2Ion) + bottle.Moles(SaltCatalog.Get(Molecules.Copper2Ion, Molecules.Tartrate)), 0.002f);
        }

        [Test]
        public void Fehling_BecomesRedWithAHotAldehyde()
        {
            float Heat(string molecule, float kelvins, float seconds = 600)
            {
                var bottle = Fehling((Bottle.Read("linear:" + molecule), 0.2f));
                bottle.Temperature = kelvins;
                return bottle.Wait(seconds).Moles(Molecules.Copper1Oxide);
            }

            //Note: in a warm bath, as boiling water takes the aldehyde away
            Assert.Greater(Heat("CCCCCC=O", 350), 0.03f);
            Assert.Less(Heat("CCCCCC=O", 298, 300), 0.001f);
            Assert.AreEqual(0, Heat("CCCCCO", 350), 0.0001f);
        }

        // Steel wool takes the silver out of used fixer, and zinc takes the color of the copper complexes
        [TestCase("iron", "silver", 0.1f)]
        [TestCase("copper", "silver", 0)]
        public void Metal_InFixer(string metal, string other, float expected)
        {
            var bottle = new Bottle((Molecules.SilverBromide, 0.1f), (Molecules.SodiumThiosulfate, 0.6f)).Wait(60);
            bottle.Add(Molecule.GetMolecule(metal), 0.5f);
            bottle.Wait(7200, 0.5f);
            Assert.AreEqual(expected, bottle.Moles(Molecule.GetMolecule(other)), 0.01f);
        }

        [Test]
        public void Metals_TakeTheIonsOfAmmoniaComplexes()
        {
            var copper = new Bottle((Molecules.Copper2Ion, 0.1f), (Molecules.Sulfate, 0.1f), (Molecules.Ammonia, 1)).Wait(30);
            copper.Add(Molecules.Zinc, 0.3f);
            copper.Wait(7200, 0.5f);
            Assert.AreEqual(0.1f, copper.Moles(Molecules.Copper), 0.005f);
            Assert.AreEqual(0.1f, copper.Moles(Molecules.TetraamminezincIon) + copper.Moles(SaltCatalog.Get(Molecules.ZincIon, Molecules.Hydroxide)), 0.005f);
            Assert.AreEqual(0, copper.TotalCharge(), 0.001f);

            var silver = new Bottle((Molecules.SilverIon, 0.1f), (Molecules.Nitrate, 0.1f), (Molecules.Ammonia, 1)).Wait(30);
            silver.Add(Molecules.Copper, 0.3f);
            silver.Wait(7200, 0.5f);
            Assert.AreEqual(0.1f, silver.Moles(Molecules.Silver), 0.005f);
            Assert.AreEqual(0.05f, silver.Moles(Molecules.TetraamminecopperIon), 0.003f);
        }
    }
}
