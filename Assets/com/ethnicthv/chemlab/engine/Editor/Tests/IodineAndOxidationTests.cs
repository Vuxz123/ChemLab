using System;
using System.Linq;
using com.ethnicthv.chemlab.engine.mixture;
using com.ethnicthv.chemlab.engine.molecule;
using com.ethnicthv.chemlab.engine.reaction;
using NUnit.Framework;

namespace com.ethnicthv.chemlab.engine.tests
{
    public class IodineAndOxidationTests
    {
        private static Molecule Read(string code) => Bottle.Read(code.Contains(":") ? code : "linear:" + code);

        /// <summary> Of all the iodine that is not an ion of its own, also the one that iodide holds </summary>
        private static float GetIodine(Bottle bottle) => bottle.All(Molecules.Iodine) + bottle.Moles(Molecules.Triiodide);

        // Standard potentials in volts. The tables give 1.33 to 1.36 for dichromate, and the one of tetrathionate
        // was not compared to a source
        [TestCase("iodine", 0.62)]
        [TestCase("permanganate", 1.51)]
        [TestCase("dichromate", 1.36)]
        [TestCase("tetrathionate", 0.02)]
        [TestCase("chromium_III_ion", -0.74)]
        public void Couple_HasTheKnownPotential(string oxidized, double volts)
        {
            Assert.AreEqual(volts, RedoxCouple.All.First(couple => couple.Oxidized == Molecule.GetMolecule(oxidized)).Potential, 0.02);
        }

        [Test]
        public void Triiodide_HasThePublishedConstant()
        {
            var bottle = new Bottle((Molecules.Iodine, 0.001f), (Molecules.PotassiumIon, 0.1f), (Molecules.Iodide, 0.1f)).Wait(5);
            var constant = bottle.Moles(Molecules.Triiodide) / bottle.Moles(Molecules.Iodine) / bottle.Moles(Molecules.Iodide);
            Assert.That(constant, Is.InRange(600, 780));
        }

        [TestCase("chlorine")]
        [TestCase("bromine")]
        public void StrongerHalogen_TakesThePlaceOfIodine(string halogen)
        {
            var bottle = new Bottle((Molecule.GetMolecule(halogen), 0.02f), (Molecules.PotassiumIon, 0.2f), (Molecules.Iodide, 0.2f)).Wait(5);
            Assert.AreEqual(0.02f, GetIodine(bottle), 0.001f);
            Assert.AreEqual(0, bottle.TotalCharge(), 0.001f);
        }

        [Test]
        public void Iodine_DoesNotTakeThePlaceOfBromine()
        {
            var bottle = new Bottle((Molecules.Iodine, 0.02f), (Molecules.PotassiumIon, 0.2f), (Molecules.Bromide, 0.2f)).Wait(5);
            Assert.AreEqual(0.02f, GetIodine(bottle), 0.0005f);
        }

        [Test]
        public void IronAndIodide_AreAsFastAsMeasured()
        {
            var bottle = new Bottle((Molecules.Iron3Ion, 0.001f), (Molecules.Proton, 0.1f), (Molecules.Chloride, 0.053f), (Molecules.Iodide, 0.05f),
                (Molecules.PotassiumIon, 0f));
            bottle.Wait(1);
            Assert.AreEqual(16 * 0.001 * 0.05 * 0.05, GetIodine(bottle), 16 * 0.001 * 0.05 * 0.05 * 0.12);
        }

        [Test]
        public void CopperAndIodide_GiveAWhiteSolidAndIodine()
        {
            var bottle = new Bottle((Molecules.CopperSulfate, 0.05f), (Molecules.PotassiumIon, 0.3f), (Molecules.Iodide, 0.3f)).Wait(30);
            Assert.AreEqual(0.05f, bottle.Moles(Molecules.CopperIodide), 0.002f);
            Assert.AreEqual(0.025f, GetIodine(bottle), 0.001f);
        }

        [Test]
        public void Thiosulfate_TakesTheColorOfIodine()
        {
            var bottle = new Bottle((Molecules.Iodine, 0.02f), (Molecules.PotassiumIon, 0.1f), (Molecules.Iodide, 0.1f),
                (Molecules.SodiumThiosulfate, 0.03f)).Wait(60);
            Assert.AreEqual(0.005f, GetIodine(bottle), 0.0005f);
            Assert.AreEqual(0.015f, bottle.Moles(Molecules.Tetrathionate), 0.0005f);
        }

        [TestCase("iodine", "iodate")]
        [TestCase("bromine", "bromate")]
        public void Halogen_LosesItsColorInABase_AndGetsItBackInAnAcid(string id, string oxide)
        {
            var halogen = Molecule.GetMolecule(id);
            var bottle = new Bottle((halogen, 0.03f), (Molecules.SodiumIon, 0.5f), (Molecules.Hydroxide, 0.5f)).Wait(7200, 0.5f);
            Assert.AreEqual(0.01f, bottle.Moles(Molecule.GetMolecule(oxide)), 0.0005f);
            Assert.AreEqual(0, bottle.All(halogen), 0.001f);

            bottle.Add(Molecules.Proton, 1.5f);
            bottle.Add(Molecules.Chloride, 1.5f);
            bottle.Wait(300);
            Assert.AreEqual(0.03f, bottle.All(halogen) + bottle.Moles(Molecules.Triiodide), 0.002f);
        }

        [Test]
        public void Dichromate_IsYellowInABase_AndOrangeInAnAcid()
        {
            var bottle = new Bottle((Molecules.PotassiumDichromate, 0.05f), (Molecules.SodiumIon, 0.2f), (Molecules.Hydroxide, 0.2f)).Wait(20);
            Assert.AreEqual(0.1f, bottle.Moles(Molecules.Chromate), 0.002f);
            bottle.Add(Molecules.Proton, 0.4f);
            bottle.Add(Molecules.Chloride, 0.4f);
            bottle.Wait(20);
            Assert.Greater(bottle.Moles(Molecules.Dichromate), 0.045f);
            Assert.AreEqual(0, bottle.TotalCharge(), 0.002f);
        }

        [Test]
        public void Permanganate_MeasuresIron()
        {
            var bottle = new Bottle((Molecules.PotassiumPermanganate, 0.01f), (Molecules.Iron2Ion, 0.04f), (Molecules.Proton, 1),
                (Molecules.Chloride, 1.08f)).Wait(20);
            Assert.AreEqual(0.002f, bottle.Moles(Molecules.Permanganate), 0.0003f);
            Assert.AreEqual(0.008f, bottle.Moles(Molecules.ManganeseIon), 0.0003f);
        }

        // With an excess of the alcohol, the first product stays. The dichromate becomes green
        [TestCase("CCO", "CC=O")]
        [TestCase("CC(O)C", "CC(=O)C")]
        public void Dichromate_OxidizesAnAlcohol(string alcohol, string product)
        {
            var bottle = new Bottle((Read(alcohol), 1), (Molecules.PotassiumDichromate, 0.01f), (Molecules.Proton, 3), (Molecules.Chloride, 3));
            bottle.Wait(600);
            Assert.Greater(bottle.Moles(Molecules.ChromiumIon), 0.019f);
            Assert.Greater(bottle.All(Read(product)), 0.025f);
        }

        [Test]
        public void EnoughDichromate_MakesAnAcidOfEthanol()
        {
            var bottle = new Bottle((Molecules.Ethanol, 0.05f), (Molecules.PotassiumDichromate, 0.2f), (Molecules.Proton, 4), (Molecules.Chloride, 4))
                { Temperature = 285 }.Wait(7200, 1);
            Assert.Greater(bottle.Moles(Molecules.AceticAcid), 0.04f);
        }

        [Test]
        public void TertiaryAlcohol_KeepsTheDichromateOrange()
        {
            var bottle = new Bottle((Molecules.TertButanol, 1), (Molecules.PotassiumDichromate, 0.01f), (Molecules.Proton, 1), (Molecules.Chloride, 1));
            Assert.Greater(bottle.Wait(300).Moles(Molecules.Dichromate), 0.0095f);
        }

        [Test]
        public void SilverWithAmmonia_MakesAMirrorOnlyWithAnAldehyde()
        {
            Bottle Create(Molecule molecule) => new Bottle((Molecules.SilverNitrate, 0.05f), (Molecules.Ammonia, 0.4f), (Molecules.SodiumIon, 0.05f),
                (Molecules.Hydroxide, 0.05f), (molecule, 0.1f)).Wait(1800, 0.1f);
            Assert.Greater(Create(Molecules.Propanal).Moles(Molecules.Silver), 0.04f);
            Assert.AreEqual(0, Create(Molecules.Acetone).Moles(Molecules.Silver), 0.0001f);
        }

        [Test]
        public void Hydration_FollowsMarkovnikov()
        {
            var bottle = new Bottle((Read("CC(=C)C"), 0.02f), (Molecules.Proton, 1), (Molecules.Chloride, 1)) { Temperature = 262 };
            var isobutene = Read("CC(=C)C");
            bottle.Mixture.SetTemperature(262);
            bottle.Wait(200000, 20);
            Assert.Greater(bottle.Moles(Molecules.TertButanol), 0.0005f);
            Assert.AreEqual(0.02f, bottle.Moles(Molecules.TertButanol) + bottle.All(isobutene), 0.0005f);
        }

        [Test]
        public void SulfuricAcid_TakesWaterFromAnAlcohol()
        {
            var bottle = new Bottle(0, new[] { (Molecules.TertButanol, 5f), (Molecules.SulfuricAcid, 3f) }) { Temperature = 350 };
            bottle.Wait(1200, 0.5f);
            Assert.Greater(bottle.All(Read("CC(=C)C")), 1);
        }

        [Test]
        public void Acetylene_TakesBromineTwice()
        {
            var alkyne = Read("CC#CC");
            var bottle = new Bottle((alkyne, 0.02f), (Molecules.Bromine, 0.06f)) { Temperature = 285 }.Wait(60);
            Assert.AreEqual(0.02f, bottle.Moles(Read("CC(Br)(Br)C(Br)(Br)C")), 0.002f);
        }
    }
}
