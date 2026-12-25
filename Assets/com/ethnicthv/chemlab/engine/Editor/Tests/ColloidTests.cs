using System.Linq;
using com.ethnicthv.chemlab.engine.equation;
using com.ethnicthv.chemlab.engine.mixture;
using com.ethnicthv.chemlab.engine.molecule;
using NUnit.Framework;

namespace com.ethnicthv.chemlab.engine.tests
{
    public class ColloidTests
    {
        private const float Boiling = 372.5f;

        private static Bottle CreateIron(float moles, float temperature, float acid = 0)
        {
            return new Bottle((Molecules.Iron3Ion, moles), (Molecules.Chloride, 3 * moles + acid), (Molecules.Proton, acid)) { Temperature = temperature };
        }

        private static float GetColloid(Bottle bottle) => bottle.Moles(Molecules.IronHydroxideColloid);

        [Test]
        public void BoilingWater_MakesTheColloid()
        {
            var bottle = CreateIron(0.01f, Boiling).Wait(30);
            Assert.Greater(GetColloid(bottle), 0.0015f);
            Assert.AreEqual(0, bottle.Moles(Molecules.IronTrihydroxide), 1E-6f);
            bottle.Wait(600);
            Assert.Greater(GetColloid(bottle), 0.008f);
            Assert.AreEqual(0, bottle.TotalCharge(), 1E-3f);
        }

        [Test]
        public void ColdWater_StaysClear_AndComesToRest()
        {
            var bottle = CreateIron(0.01f, 298).Wait(300);
            Assert.AreEqual(0, GetColloid(bottle), 1E-6f);
            Assert.IsTrue(bottle.Mixture.IsAtEquilibrium());
        }

        [Test]
        public void ClearSolution_ReactsWhenItIsHeatedLater()
        {
            var bottle = CreateIron(0.01f, 298).Wait(300);
            bottle.Temperature = Boiling;
            Assert.Greater(GetColloid(bottle.Wait(120)), 0.003f);
        }

        [Test]
        public void Acid_KeepsTheIronInTheWater()
        {
            Assert.Less(GetColloid(CreateIron(0.01f, Boiling, 0.5f).Wait(600)), 0.0005f);
        }

        [Test]
        public void Colloid_StaysWhenItCools_AndSinksWithSulfate()
        {
            var bottle = CreateIron(0.01f, Boiling).Wait(300);
            var made = GetColloid(bottle);
            bottle.Temperature = 298;
            Assert.AreEqual(made, GetColloid(bottle.Wait(300)), made * 0.02f);
            bottle.Add(Molecules.SodiumIon, 0.02f);
            bottle.Add(Molecules.Sulfate, 0.01f);
            bottle.Wait(60);
            Assert.AreEqual(0, GetColloid(bottle), made * 0.02f);
            //Note: the acid that was made with it dissolves some of it again
            Assert.Greater(bottle.Moles(Molecules.IronTrihydroxide), made * 0.4f);
        }

        [Test]
        public void Colloid_ColorsTheWaterRedBrown()
        {
            var clear = CreateIron(0.01f, 298).Wait(10).Mixture.GetLiquidColor();
            var brown = CreateIron(0.01f, Boiling).Wait(300).Mixture.GetLiquidColor();
            Assert.Less(brown.g, clear.g - 0.15f);
            Assert.Greater(brown.r, brown.g + 0.2f);
        }

        [Test]
        public void Boiling_IsWrittenAsAnEquation()
        {
            var bottle = CreateIron(0.01f, Boiling);
            var journal = bottle.Mixture.Journal = new ReactionJournal();
            for (var i = 0; i < 200; i++)
            {
                journal.Advance();
                bottle.Wait(0.05f);
            }

            var names = EquationWriter.Write(journal, bottle.Mixture).Select(equation => equation.Plain).ToList();
            Assert.Contains("FeCl3 + 3H2O → Fe(OH)3 + 3HCl", names, string.Join(" | ", names));
        }

        [Test]
        public void DriedColloid_IsASolid()
        {
            var bottle = CreateIron(0.01f, Boiling).Wait(300);
            bottle.Temperature = 420;
            bottle.Wait(60);
            Assert.AreEqual(0, GetColloid(bottle), 1E-6f);
        }
    }
}
