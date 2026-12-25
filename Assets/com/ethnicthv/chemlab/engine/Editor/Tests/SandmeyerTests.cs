using NUnit.Framework;
using static com.ethnicthv.chemlab.engine.molecule.Molecules;

namespace com.ethnicthv.chemlab.engine.tests
{
    public class SandmeyerTests
    {
        [Test]
        public void Copper1Chloride_MakesChlorobenzene()
        {
            var bottle = new Bottle((BenzenediazoniumIon, 0.1f), (Proton, 2), (Chloride, 2.1f), (Copper1Chloride, 0.1f)) { Temperature = 275 };
            bottle.Wait(20);
            bottle.Temperature = 313;
            bottle.Wait(300);
            TestContext.WriteLine($"{bottle.All(Chlorobenzene)} {bottle.All(Phenol)} {bottle.Moles(DichlorocuprateIon)} {bottle.Moles(Copper1Chloride)} {bottle.Moles(Copper)} {bottle.Moles(Copper2Ion)}");
            Assert.Greater(bottle.All(Chlorobenzene), 0.09f);
            Assert.AreEqual(0.1f, bottle.All(Nitrogen), 0.002f);
            Assert.Greater(bottle.Moles(DichlorocuprateIon) + bottle.Moles(Copper1Chloride), 0.09f, "copper is only a catalyst");
            Assert.AreEqual(0, bottle.TotalCharge(), 0.002f);
        }

        [Test]
        public void Copper1Bromide_MakesBromobenzene()
        {
            var bottle = new Bottle((BenzenediazoniumIon, 0.1f), (Proton, 2), (Bromide, 2.1f), (Copper1Bromide, 0.1f)) { Temperature = 313 }.Wait(600, 0.1f);
            TestContext.WriteLine($"{bottle.All(Bromobenzene)} {bottle.All(Phenol)} {bottle.Moles(DibromocuprateIon)}");
            Assert.Greater(bottle.All(Bromobenzene), 0.06f);
        }

        [Test]
        public void WithoutCopper_ChlorideDoesNothing()
        {
            var bottle = new Bottle((BenzenediazoniumIon, 0.1f), (Proton, 2), (Chloride, 2.1f)) { Temperature = 275 }.Wait(300, 0.1f);
            Assert.AreEqual(0, bottle.All(Chlorobenzene));
            Assert.Greater(bottle.Moles(BenzenediazoniumIon), 0.099f);
        }

        [Test]
        public void Iodide_NeedsNoCopper()
        {
            var bottle = new Bottle((BenzenediazoniumIon, 0.1f), (Chloride, 0.1f), (PotassiumIon, 0.5f), (Iodide, 0.5f)).Wait(1200, 0.2f);
            Assert.Greater(bottle.All(Iodobenzene), 0.09f);
            Assert.AreEqual(0.1f, bottle.All(Nitrogen), 0.01f);
        }

        // It dissolves with 10^-6.73 * 10^5.42 = 0.049 times the chloride that is left
        [Test]
        public void Copper1Chloride_DissolvesInHydrochloricAcid()
        {
            var bottle = new Bottle((Copper1Chloride, 0.5f), (Proton, 2), (Chloride, 2)).Wait(120);
            var part = bottle.Moles(DichlorocuprateIon) / bottle.Moles(Chloride);
            TestContext.WriteLine($"{part} {bottle.Moles(Copper)}");
            Assert.AreEqual(0.049f, part, 0.012f);
            Assert.Less(bottle.Moles(Copper), 0.005f);
            Assert.Less(new Bottle((Copper1Chloride, 0.5f)).Wait(120).Moles(DichlorocuprateIon), 0.005f);
        }

        [Test]
        public void CopperAndItsChloride_MakeCopper1()
        {
            var bottle = new Bottle((Copper, 1), (Copper2Ion, 0.1f), (Proton, 3), (Chloride, 3.2f)).Wait(1200, 0.2f);
            TestContext.WriteLine($"{bottle.Moles(DichlorocuprateIon)} {bottle.Moles(Copper1Chloride)} {bottle.Moles(Copper2Ion)}");
            Assert.Greater(bottle.Moles(DichlorocuprateIon) + bottle.Moles(Copper1Chloride), 0.1f);
        }

        [Test]
        public void Propylamine_BecomesPropanolAndNitrogen()
        {
            var bottle = new Bottle((Propylamine, 0.5f), (Proton, 1), (Chloride, 1), (SodiumIon, 1.5f), (Nitrite, 1.5f)).Wait(600, 0.1f);
            TestContext.WriteLine($"{bottle.All(Propanol)} {bottle.All(Nitrogen)} {bottle.Moles(NitrousAcid)}");
            Assert.Greater(bottle.All(Propanol), 0.2f);
            Assert.AreEqual(bottle.All(Propanol), bottle.All(Nitrogen), 0.005f);
            Assert.AreEqual(0, bottle.TotalCharge(), 0.002f);
        }

        // The rate is 3.1E5 for the free amine and the square of nitrous acid
        [Test]
        public void Propylamine_ReactsAsFastAsPublished()
        {
            var bottle = new Bottle((Propylammonium, 0.1f), (Chloride, 0.1f), (NitrousAcid, 0.1f), (SodiumIon, 0.1f), (Nitrite, 0.1f)).Wait(5);
            var (acid, protons) = (bottle.Moles(NitrousAcid), bottle.Moles(Proton));
            var expected = 3.1E5 * 0.1 * System.Math.Pow(10, -10.6) / protons * acid * acid * 5;
            TestContext.WriteLine($"{bottle.All(Propanol)} {expected}");
            Assert.AreEqual(expected, bottle.All(Propanol), 0.25 * expected);
        }

        [Test]
        public void Propylamine_IsAsSlowInStrongAcidAsItsTraceOfFreeAmine()
        {
            var bottle = new Bottle((Propylammonium, 0.1f), (Proton, 1), (Chloride, 1.1f), (SodiumIon, 0.1f), (Nitrite, 0.1f)).Wait(300, 0.1f);
            Assert.Less(bottle.All(Propanol), 1E-4f);
        }

        [Test]
        public void AminoAcids_AreAminesToo()
        {
            var glycine = Bottle.Read("linear:NCC(=O)O");
            var bottle = new Bottle((glycine, 0.5f), (Proton, 0.5f), (Chloride, 0.5f), (SodiumIon, 1.5f), (Nitrite, 1.5f)).Wait(300, 0.1f);
            Assert.Greater(bottle.All(Nitrogen), 0.2f);
            Assert.AreEqual(0, bottle.TotalCharge(), 0.002f);
        }
    }
}
