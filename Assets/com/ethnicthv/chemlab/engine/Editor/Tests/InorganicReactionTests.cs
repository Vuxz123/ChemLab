using System.Linq;
using com.ethnicthv.chemlab.engine.molecule;
using com.ethnicthv.chemlab.engine.reaction;
using com.ethnicthv.chemlab.engine.solid;
using NUnit.Framework;

namespace com.ethnicthv.chemlab.engine.tests
{
    public class InorganicReactionTests
    {
        private static Molecule Read(string code) => Bottle.Read("linear:" + code);

        // Standard potentials in volts
        [TestCase("hydrogen_peroxide", "water", 1.763)]
        [TestCase("oxygen", "hydrogen_peroxide", 0.695)]
        [TestCase("manganese_IV_oxide", "manganese_II_ion", 1.23)]
        public void Couple_HasTheKnownPotential(string oxidized, string reduced, double volts)
        {
            Assert.AreEqual(volts, RedoxCouple.All.First(couple => couple.Oxidized == Molecule.GetMolecule(oxidized) &&
                couple.Reduced == Molecule.GetMolecule(reduced)).Potential, 0.02);
        }

        [Test]
        public void Peroxide_LastsAlone()
        {
            var bottle = new Bottle((Molecules.HydrogenPeroxide, 3)).WaitHours(24);
            Assert.AreEqual(3, bottle.Moles(Molecules.HydrogenPeroxide), 0.01f);
        }

        // At first, a mole of peroxide with this much of the catalyst: twice the rate is gone in a second
        [Test]
        public void Peroxide_BreaksUpAsFastAsMeasuredWithACatalyst()
        {
            var iodide = new Bottle((Molecules.HydrogenPeroxide, 0.5f), (Molecules.PotassiumIon, 0.1f), (Molecules.Iodide, 0.1f)).Wait(60);
            Assert.AreEqual(0.0102 * 0.5 * 0.1 * 60, iodide.All(Molecules.Oxygen), 0.004);
            Assert.Greater(iodide.Moles(Molecules.Iodide), 0.09f);

            var oxide = new Bottle((Molecules.HydrogenPeroxide, 0.5f), (Molecules.ManganeseDioxide, 0.01f)).Wait(20);
            Assert.AreEqual(0.42 * 0.5 * 0.01 * 20, oxide.All(Molecules.Oxygen), 0.006);
            Assert.AreEqual(0.01f, oxide.Moles(Molecules.ManganeseDioxide), 0.0001f);
        }

        [Test]
        public void Iron_BreaksUpPeroxideAndStays()
        {
            var bottle = new Bottle((Molecules.HydrogenPeroxide, 0.5f), (Molecules.Iron3Ion, 0.05f), (Molecules.Chloride, 0.25f), (Molecules.Proton, 0.1f));
            bottle.Wait(7200, 0.2f);
            Assert.Greater(bottle.All(Molecules.Oxygen), 0.1f);
            Assert.AreEqual(0.05f, bottle.Moles(Molecules.Iron3Ion) + bottle.Moles(Molecules.IronHydroxideIon) + bottle.Moles(Molecules.Iron2Ion), 0.001f);
        }

        [Test]
        public void PeroxideAndIodide_GiveIodineInAnAcid()
        {
            var bottle = new Bottle((Molecules.HydrogenPeroxide, 0.1f), (Molecules.PotassiumIon, 0.1f), (Molecules.Iodide, 0.1f),
                (Molecules.Proton, 0.5f), (Molecules.Chloride, 0.5f)).Wait(1800, 0.1f);
            Assert.Greater(bottle.All(Molecules.Iodine) + bottle.Moles(Molecules.Triiodide), 0.03f);
        }

        [Test]
        public void Permanganate_LosesItsColorWithPeroxide()
        {
            var acid = new Bottle((Molecules.HydrogenPeroxide, 0.2f), (Molecules.PotassiumPermanganate, 0.02f), (Molecules.Proton, 1),
                (Molecules.Chloride, 1)).Wait(60);
            Assert.AreEqual(0.02f, acid.Moles(Molecules.ManganeseIon), 0.001f);
            Assert.AreEqual(0.05f, acid.All(Molecules.Oxygen), 0.005f);

            var water = new Bottle((Molecules.HydrogenPeroxide, 0.2f), (Molecules.PotassiumPermanganate, 0.02f)).Wait(60);
            Assert.AreEqual(0.02f, water.Moles(Molecules.ManganeseDioxide), 0.001f);
            Assert.AreEqual(0, water.TotalCharge(), 0.001f);
        }

        [TestCase(1f, 298, false)]
        [TestCase(10f, 350, true)]
        public void ManganeseDioxide_GivesChlorineOnlyWithHotConcentratedAcid(float acid, float kelvins, bool isExpected)
        {
            var bottle = new Bottle(35, new[] { (Molecules.ManganeseDioxide, 0.2f), (Molecules.Proton, acid), (Molecules.Chloride, acid) })
                { Temperature = kelvins }.Wait(600);
            Assert.AreEqual(isExpected, bottle.All(Molecules.Chlorine) > 0.02f, bottle.All(Molecules.Chlorine).ToString());
        }

        [Test]
        public void Manganate_IsGreenOnlyInAStrongBase()
        {
            var green = new Bottle((Molecules.PotassiumManganate, 0.02f), (Molecules.PotassiumIon, 3), (Molecules.Hydroxide, 3)).Wait(300);
            Assert.Greater(green.Moles(Molecules.Manganate), 0.012f);
            var water = new Bottle((Molecules.PotassiumManganate, 0.02f), (Molecules.Proton, 0.02f), (Molecules.Chloride, 0.02f)).Wait(3600, 0.1f);
            Assert.Less(water.Moles(Molecules.Manganate), 0.006f);
            Assert.Greater(water.Moles(Molecules.ManganeseDioxide), 0.004f);
        }

        [Test]
        public void Sulfite_TakesTheColorOfIodine()
        {
            var bottle = new Bottle((Molecules.Iodine, 0.02f), (Molecules.SodiumIon, 0.06f), (Molecules.Sulfite, 0.03f)).Wait(20);
            Assert.AreEqual(0.02f, bottle.Moles(Molecules.Sulfate) + bottle.Moles(Molecules.Hydrogensulfate), 0.001f);
            Assert.AreEqual(0, bottle.All(Molecules.Iodine), 0.001f);
        }

        // Acid dissolves the sulfide of iron, but not the one of copper
        [Test]
        public void Acid_DissolvesOnlySomeSulfides()
        {
            var iron = new Bottle((Molecules.IronSulfide, 0.05f), (Molecules.Proton, 2), (Molecules.Chloride, 2)).Wait(600);
            Assert.Greater(iron.All(Molecules.HydrogenSulfide), 0.03f);

            var copper = new Bottle((Molecules.Copper2Ion, 0.05f), (Molecules.Proton, 1), (Molecules.Chloride, 1.1f), (Molecules.HydrogenSulfide, 0.06f)).Wait(20);
            Assert.AreEqual(0.05f, copper.Moles(SaltCatalog.Get(Molecules.Copper2Ion, Molecules.Sulfide)), 0.002f);

            var iron2 = new Bottle((Molecules.Iron2Ion, 0.05f), (Molecules.Proton, 1), (Molecules.Chloride, 1.1f), (Molecules.HydrogenSulfide, 0.06f)).Wait(20);
            Assert.AreEqual(0, iron2.Moles(Molecules.IronSulfide), 0.001f);
        }

        [TestCase("chromium_III_ion", "chromite", 3)]
        [TestCase("lead_II_ion", "plumbite", 2)]
        public void AmphotericHydroxide_DissolvesOnlyInMuchBase(string metal, string complex, int charge)
        {
            var (ion, held) = (Molecule.GetMolecule(metal), Molecule.GetMolecule(complex));
            Bottle Create(float hydroxide) => new Bottle((ion, 0.05f), (Molecules.Nitrate, 0.05f * charge), (Molecules.SodiumIon, hydroxide),
                (Molecules.Hydroxide, hydroxide)).Wait(60);
            Assert.AreEqual(0.05f, Create(0.05f * charge).Moles(SaltCatalog.Get(ion, Molecules.Hydroxide)), 0.004f);
            Assert.Greater(Create(3).Moles(held), 0.04f);
        }

        [Test]
        public void Thiocyanate_ShowsIron()
        {
            var bottle = new Bottle((Molecules.Iron3Ion, 0.001f), (Molecules.Chloride, 0.103f), (Molecules.Proton, 0.1f), (Molecules.PotassiumThiocyanate, 0.01f)).Wait(10);
            var constant = bottle.Moles(Molecules.IronThiocyanateIon) / bottle.Moles(Molecules.Iron3Ion) / bottle.Moles(Molecules.Thiocyanate);
            Assert.That(constant, Is.InRange(800, 980));
        }

        [Test]
        public void HotCopperHydroxide_BecomesRedOnlyWithAnAldehyde()
        {
            float Heat(Molecule molecule, float kelvins) => new Bottle((Molecules.CopperHydroxide, 0.05f), (Molecules.SodiumIon, 1), (Molecules.Hydroxide, 1),
                (molecule, 0.1f)) { Temperature = kelvins }.Wait(300).Moles(Molecules.Copper1Oxide);
            //Note: in a warm bath, as boiling water takes the aldehyde away
            Assert.Greater(Heat(Read("CCCCCC=O"), 350), 0.015f);
            Assert.Less(Heat(Read("CCCCCC=O"), 298), 0.001f);
            Assert.AreEqual(0, Heat(Molecules.Ethanol, 350), 0.0001f);
        }

        [Test]
        public void Acid_TurnsRedOxideIntoCopper()
        {
            var bottle = new Bottle((Molecules.Copper1Oxide, 0.05f), (Molecules.SulfuricAcid, 1)).Wait(600);
            Assert.AreEqual(0.05f, bottle.Moles(Molecules.Copper), 0.005f);
            Assert.AreEqual(0.05f, bottle.Moles(Molecules.Copper2Ion), 0.005f);
        }

        [Test]
        public void Iodoform_ComesOnlyFromAMethylGroup()
        {
            float React(Molecule molecule, float kelvins) => new Bottle((Molecules.Iodine, 0.1f), (Molecules.PotassiumIon, 0.6f), (Molecules.Iodide, 0.2f),
                (Molecules.Hydroxide, 0.4f), (molecule, 0.2f)) { Temperature = kelvins }.Wait(600).Moles(Molecules.Iodoform);
            Assert.Greater(React(Molecules.Acetone, 298), 0.02f);
            Assert.Greater(React(Molecules.Ethanol, 333), 0.001f);
            Assert.AreEqual(0, React(Molecules.Methanol, 333), 0.0001f);
            Assert.AreEqual(0, React(Molecules.Propanal, 298), 0.0001f);
        }

        [Test]
        public void Bleach_MakesChloroformOfAcetone()
        {
            var bottle = new Bottle((Molecules.SodiumIon, 0.7f), (Molecules.Hypochlorite, 0.6f), (Molecules.Hydroxide, 0.1f), (Molecules.Acetone, 0.1f))
                { Temperature = 290 }.Wait(1800, 0.1f);
            Assert.Greater(bottle.All(Molecules.Chloroform), 0.05f);
        }

        [Test]
        public void Permanganate_LosesItsColorWithADoubleBond()
        {
            var alkene = new Bottle((Molecules.Cyclohexene, 0.05f), (Molecules.PotassiumPermanganate, 0.005f)).Wait(300);
            Assert.AreEqual(0.005f, alkene.Moles(Molecules.ManganeseDioxide), 0.0005f);
            var alkane = new Bottle((Molecules.Hexane, 0.05f), (Molecules.PotassiumPermanganate, 0.005f)).Wait(300);
            Assert.AreEqual(0.005f, alkane.Moles(Molecules.Permanganate), 0.0001f);
        }

        private static SolidSample Heat(double temperature, params (Molecule Molecule, float Moles)[] solids)
        {
            var sample = new SolidSample();
            foreach (var (molecule, moles) in solids) sample.Add(molecule, moles);
            for (var i = 0; i < 2400; i++) sample.Step(0.05, 1500, temperature, 298.15, 25, 0.9);
            return sample;
        }

        [Test]
        public void Thermite_GivesIron()
        {
            var sample = Heat(1300, (Molecules.Aluminum, 0.2f), (Molecules.IronTrioxide, 0.1f));
            Assert.AreEqual(0.2f, sample.Solids[Molecules.Iron], 0.002f);
            Assert.AreEqual(0.1f, sample.Solids[SaltCatalog.Get(Molecules.AluminumIon, Molecules.Oxide)], 0.001f);
            Assert.IsNull(HeatReactions.Find(Molecules.Aluminum, Molecules.MagnesiumOxide));
            Assert.IsNull(HeatReactions.Find(Molecules.Copper, Molecules.ZincOxide));
        }

        [Test]
        public void ThermiteEnergy_IsTheKnownOne()
        {
            Assert.AreEqual(-851.5 / 2, HeatReactions.Find(Molecules.Aluminum, Molecules.IronTrioxide).Enthalpy, 2);
        }

        [Test]
        public void HotPermanganate_GivesOxygen()
        {
            var sample = Heat(600, (Molecules.PotassiumPermanganate, 0.02f));
            Assert.AreEqual(0.01f, sample.Solids[Molecules.PotassiumManganate], 0.0005f);
            Assert.AreEqual(0.01f, sample.Solids[Molecules.ManganeseDioxide], 0.0005f);
        }

        // It is known to be gone at about 338 degrees
        [Test]
        public void AmmoniumChloride_LeavesNothing()
        {
            var reaction = HeatReactions.Find(Molecules.AmmoniumChloride);
            var temperature = 298.0;
            while (reaction.GetPressure(temperature) < 1) temperature++;
            Assert.AreEqual(338, temperature - 273.15, 40);
            Assert.IsTrue(Heat(900, (Molecules.AmmoniumChloride, 0.02f)).IsEmpty);
        }
    }
}
