using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using com.ethnicthv.chemlab.engine.api.element;
using com.ethnicthv.chemlab.engine.formula;
using com.ethnicthv.chemlab.engine.mixture;
using com.ethnicthv.chemlab.engine.molecule;
using NUnit.Framework;

namespace com.ethnicthv.chemlab.engine.tests
{
    public class SolubilityTests
    {
        private const float Water = 55.5f;

        private static Mixture Mix(params (Molecule Molecule, float Moles)[] content)
        {
            var mixture = Mixture.CreateMixture();
            foreach (var (molecule, moles) in content) mixture.AddMoles(molecule, moles, out _);
            return mixture;
        }

        private static Mixture Wait(Mixture mixture, float seconds)
        {
            for (var i = 0; i < seconds * 20; i++)
            {
                mixture.SetTemperature(298.15f);
                mixture.DisturbEquilibrium();
                mixture.Stirring = 1;
                mixture.Tick(out _);
            }

            return mixture;
        }

        private static float InWater(Mixture mixture, Molecule ion)
        {
            var waterVolume = mixture.GetMoles(Molecules.Water) / Molecules.Water.GetPureConcentration();
            return mixture.GetMoles(ion) / waterVolume;
        }

        [Test]
        public void Dissolve_LittleSalt_LeavesNoSolid()
        {
            var mixture = Wait(Mix((Molecules.Water, Water), (Molecules.SodiumChloride, 1)), 20);

            Assert.IsFalse(mixture.ContainMolecule(Molecules.SodiumChloride));
            Assert.AreEqual(1, mixture.GetMoles(Molecules.SodiumIon), 0.001f);
            Assert.AreEqual(1, mixture.GetMoles(Molecules.Chloride), 0.001f);
        }

        [Test]
        public void Dissolve_TakesSomeTime()
        {
            var mixture = Wait(Mix((Molecules.Water, Water), (Molecules.SodiumChloride, 1)), 0.5f);
            Assert.That(mixture.GetMoles(Molecules.SodiumChloride), Is.InRange(0.2f, 0.9f));
        }

        [Test]
        public void Dissolve_MoreThanTheWaterCanHold_LeavesTheRest()
        {
            var mixture = Wait(Mix((Molecules.Water, Water), (Molecules.SodiumChloride, 10)), 30);

            Assert.AreEqual(359f / 58.44f, InWater(mixture, Molecules.SodiumIon), 0.02f);
            Assert.AreEqual(10,
                mixture.GetMoles(Molecules.SodiumChloride) + mixture.GetMoles(Molecules.SodiumIon), 0.001f);
        }

        [Test]
        public void Dissolve_WithACommonIon_DissolvesLess()
        {
            var alone = Wait(Mix((Molecules.Water, Water), (Molecules.BariumSulfate, 1)), 60);
            var withSulfate = Wait(Mix((Molecules.Water, Water), (Molecules.BariumSulfate, 1),
                (Molecules.SodiumIon, 0.2f), (Molecules.Sulfate, 0.1f)), 60);

            Assert.AreEqual(1.05E-5f, InWater(alone, Molecules.BariumIon), 1E-6f);
            Assert.AreEqual(1.1E-9f, InWater(withSulfate, Molecules.BariumIon), 2E-10f);
        }

        [Test]
        public void Precipitate_SilverNitrateWithSodiumChloride_GivesSilverChloride()
        {
            var mixture = Wait(Mix((Molecules.Water, Water), (Molecules.SilverIon, 0.5f), (Molecules.Nitrate, 0.5f),
                (Molecules.SodiumIon, 1), (Molecules.Chloride, 1)), 20);

            Assert.AreEqual(0.5f, mixture.GetMoles(Molecules.SilverChloride), 0.001f);
            Assert.AreEqual(0.5f, mixture.GetMoles(Molecules.Chloride), 0.001f);
            Assert.AreEqual(1, mixture.GetMoles(Molecules.SodiumIon), 0.001f);
            Assert.AreEqual(0.5f, mixture.GetMoles(Molecules.Nitrate), 0.001f);
            Assert.Less(mixture.GetMoles(Molecules.SilverIon), 1E-8f);
        }

        [Test]
        public void Precipitate_TwoDissolvedSalts_GivesTheInsolubleOne()
        {
            var mixture = Wait(Mix((Molecules.Water, Water), (Molecules.BariumChloride, 0.1f),
                (Molecules.CopperSulfate, 0.1f)), 60);

            Assert.AreEqual(0.1f, mixture.GetMoles(Molecules.BariumSulfate), 0.001f);
            Assert.AreEqual(0.1f, mixture.GetMoles(Molecules.Copper2Ion), 0.001f);
            Assert.AreEqual(0.2f, mixture.GetMoles(Molecules.Chloride), 0.001f);
        }

        [Test]
        public void Exchange_SilverChlorideWithBromide_BecomesSilverBromide()
        {
            var mixture = Wait(Mix((Molecules.Water, Water), (Molecules.SilverChloride, 0.5f),
                (Molecules.SodiumIon, 1), (Molecules.Bromide, 1)), 30);

            Assert.Greater(mixture.GetMoles(Molecules.SilverBromide), 0.49f);
            Assert.Less(mixture.GetMoles(Molecules.SilverChloride), 0.01f);
            Assert.AreEqual(0.5f, mixture.GetMoles(Molecules.Chloride), 0.01f);
        }

        [Test]
        public void Exchange_BetweenSolubleSalts_DoesNotHappen()
        {
            var mixture = Mix((Molecules.Water, Water), (Molecules.SodiumChloride, 3), (Molecules.PotassiumIon, 1),
                (Molecules.Nitrate, 1));
            for (var i = 0; i < 400; i++)
            {
                Wait(mixture, 0.05f);
                Assert.IsFalse(mixture.ContainMolecule(Molecules.PotassiumChloride));
            }

            Assert.IsFalse(mixture.ContainMolecule(Molecules.SodiumChloride));
        }

        [Test]
        public void CopperHydroxide_DissolvesInAcid()
        {
            var mixture = Wait(Mix((Molecules.Water, Water), (Molecules.CopperHydroxide, 0.1f), (Molecules.Proton, 1),
                (Molecules.Chloride, 1)), 120);

            Assert.AreEqual(0.1f, mixture.GetMoles(Molecules.Copper2Ion), 0.02f);
            Assert.AreEqual(1 - 2 * mixture.GetMoles(Molecules.Copper2Ion), mixture.GetMoles(Molecules.Proton), 0.02f);
        }

        [Test]
        public void Protons_AreNotPartOfASalt()
        {
            var mixture = Wait(Mix((Molecules.Water, Water), (Molecules.Proton, 1), (Molecules.Nitrate, 1)), 1);
            Assert.IsFalse(mixture.GetMolecules().Any(molecule => molecule.IsSolid()));
        }

        private static Mixture BoilDry(Mixture mixture, ref float volume)
        {
            for (var i = 0; i < 400; i++)
            {
                if (mixture.GetTemperature() < 450) mixture.Heat(100000);
                mixture.DisturbEquilibrium();
                mixture.Tick(out _);
                mixture.ReleaseGas(ref volume, out _);
            }

            return mixture;
        }

        [Test]
        public void BoilDry_Brine_LeavesTheSalt()
        {
            var volume = 2f;
            var mixture = BoilDry(Mix((Molecules.Water, Water), (Molecules.SodiumIon, 1), (Molecules.Chloride, 1)),
                ref volume);

            Assert.IsEmpty(mixture.GetMixtureComposition());
            Assert.AreEqual(2, mixture.GetMoles(Molecules.SodiumChloride) * volume, 0.01f);
            Assert.AreEqual(2 * 58.44f / 2165, volume, 0.001f);
        }

        [Test]
        public void BoilDry_SeveralIons_LeavesOnlySolids()
        {
            var volume = 1f;
            var mixture = BoilDry(Mix((Molecules.Water, Water), (Molecules.SodiumIon, 1), (Molecules.Acetate, 0.5f),
                (Molecules.PotassiumIon, 0.5f), (Molecules.Nitrate, 1)), ref volume);

            Assert.IsEmpty(mixture.GetMixtureComposition());
            Assert.IsTrue(mixture.GetMolecules().All(molecule => molecule.IsSalt));
            var sodium = mixture.GetMolecules().Sum(salt => mixture.GetMoles(salt) *
                salt.Ions.Where(entry => entry.Ion == Molecules.SodiumIon).Sum(entry => entry.Count));
            Assert.AreEqual(1, sodium * volume, 0.01f);
        }

        [Test]
        public void BoilDry_ThenAddWater_DissolvesAgain()
        {
            var volume = 1f;
            var dry = BoilDry(Mix((Molecules.Water, Water), (Molecules.SodiumIon, 1), (Molecules.Chloride, 1)), ref volume);
            var (mixture, amount) = Mixture.Mix(new Dictionary<Mixture, float>
                { { dry, volume }, { Mixture.Pure(Molecules.Water), 1 } });
            Wait(mixture, 20);

            Assert.IsFalse(mixture.ContainMolecule(Molecules.SodiumChloride));
            Assert.AreEqual(1, mixture.GetMoles(Molecules.SodiumIon) * amount, 0.01f);
        }

        [Test]
        public void FullWater_ReachesEquilibrium()
        {
            var mixture = Mix((Molecules.Water, Water), (Molecules.SodiumChloride, 10), (Molecules.SilverChloride, 1));
            mixture.Stirring = 1;
            for (var i = 0; i < 2000 && !(i > 0 && mixture.IsAtEquilibrium()); i++) mixture.Tick(out _);
            Assert.IsTrue(mixture.IsAtEquilibrium());
        }

        [Test]
        public void ParallelMixtures_GiveTheSameResult()
        {
            Mixture Create() => Mix((Molecules.Water, Water), (Molecules.SilverChloride, 0.5f), (Molecules.Iron3Ion, 0.5f),
                (Molecules.Bromide, 1.5f), (Molecules.SodiumIon, 1), (Molecules.Benzoate, 1), (Molecules.Phenolate, 0.2f),
                (Molecules.PotassiumIon, 0.2f));

            var expected = Describe(Wait(Create(), 5));
            var results = new string[16];
            Parallel.For(0, results.Length, i => results[i] = Describe(Wait(Create(), 5)));

            foreach (var result in results) Assert.AreEqual(expected, result);
        }

        private static Molecule Read(string code)
        {
            return Molecule.Builder.Create(true).Structure(Formula.Deserialize(code)).Build();
        }

        [Test]
        public void UnknownIons_PrecipitateOnTheSolidThatIsThere()
        {
            var mixture = Wait(Mix((Molecules.Water, Water), (Read("linear:Sr^2"), 0.5f), (Molecules.Sulfate, 0.5f),
                (Read("linear:Sr^2.O^-1S(=O)(=O)O^-1"), 0.1f)), 20);

            var salts = mixture.GetMolecules().Where(molecule => molecule.IsSalt).ToList();
            Assert.AreEqual(1, salts.Count);
            Assert.AreEqual(0.6f, mixture.GetMoles(salts[0]), 0.001f);
        }

        [Test]
        public void UnknownSalt_DissolvesIntoItsIons()
        {
            var mixture = Wait(Mix((Molecules.Water, Water), (Read("linear:Ni^2.Cl^-1.Cl^-1"), 0.5f)), 20);

            Assert.IsFalse(mixture.GetMolecules().Any(molecule => molecule.IsSolid()));
            Assert.AreEqual(1, mixture.GetMoles(Molecules.Chloride), 0.001f);
            Assert.AreEqual(3, mixture.GetMolecules().Count);
        }

        [Test]
        public void Bottle_WithManySalts_KeepsAllTheAtomsAndReachesEquilibrium()
        {
            var volume = 1f;
            var mixture = Mix((Molecules.Water, Water), (Molecules.SodiumChloride, 8), (Molecules.SilverChloride, 0.5f),
                (Molecules.CopperSulfate, 0.3f), (Molecules.BariumChloride, 0.4f), (Molecules.Bromide, 0.2f),
                (Molecules.PotassiumIon, 0.2f), (Molecules.SodiumHydroxide, 0.5f), (Molecules.CalciumCarbonate, 0.1f));
            var before = CountAtoms(mixture, volume);

            mixture.Stirring = 1;
            var ticks = 0;
            for (; ticks < 20000 && !(ticks > 0 && mixture.IsAtEquilibrium()); ticks++)
            {
                //Note: limestone takes hours
                mixture.Tick(out var shouldUpdate, ticks < 1000 ? 0.05f : 5);
                if (shouldUpdate) mixture.ReleaseGas(ref volume, out _);
            }

            Assert.Less(ticks, 20000);
            var after = CountAtoms(mixture, volume);
            foreach (var (element, moles) in before)
            {
                Assert.AreEqual(moles, after[element], moles * 0.005, element.ToString());
            }

            Assert.AreEqual(0, mixture.GetMolecules().Sum(molecule =>
                molecule.GetCharge() * mixture.GetMoles(molecule) * volume), 0.01f);
        }

        private static Dictionary<Element, double> CountAtoms(Mixture mixture, float volume)
        {
            return mixture.GetMolecules()
                .SelectMany(molecule => molecule.GetMolecularFormula().Select(entry =>
                    (Element: entry.Key, Moles: (double)entry.Value * mixture.GetMoles(molecule) * volume)))
                .GroupBy(entry => entry.Element).ToDictionary(same => same.Key, same => same.Sum(entry => entry.Moles));
        }

        [Test]
        public void LiquidColor_WithAPrecipitate_IsCloudy()
        {
            var clear = Mix((Molecules.Water, Water), (Molecules.Copper2Ion, 0.1f), (Molecules.Sulfate, 0.1f));
            var little = Mix((Molecules.Water, Water), (Molecules.Copper2Ion, 0.1f), (Molecules.Sulfate, 0.1f),
                (Molecules.BariumSulfate, 0.002f));
            var much = Mix((Molecules.Water, Water), (Molecules.Copper2Ion, 0.1f), (Molecules.Sulfate, 0.1f),
                (Molecules.BariumSulfate, 0.2f));

            Assert.Greater(little.GetLiquidColor().a, clear.GetLiquidColor().a + 0.02f);
            Assert.Greater(much.GetLiquidColor().a, little.GetLiquidColor().a + 0.2f);
            Assert.Greater(much.GetLiquidColor().r, clear.GetLiquidColor().r);
            Assert.Greater(much.GetLiquidColor().r, 0.8f);
        }

        [Test]
        public void LiquidColor_WithColoredIons_IsNotHiddenByTheWater()
        {
            var blue = Mix((Molecules.Water, Water), (Molecules.Copper2Ion, 0.3f), (Molecules.Sulfate, 0.3f)).GetLiquidColor();
            var pale = Mix((Molecules.Water, Water), (Molecules.Copper2Ion, 0.02f), (Molecules.Sulfate, 0.02f)).GetLiquidColor();
            var salt = Mix((Molecules.Water, Water), (Molecules.SodiumIon, 1), (Molecules.Chloride, 1)).GetLiquidColor();

            Assert.Greater(blue.b, blue.r + 0.3f);
            Assert.That(pale.b - pale.r, Is.InRange(0.03f, 0.2f));
            Assert.AreEqual(1, salt.r, 0.001f);
        }

        [Test]
        public void LiquidColor_WithColoredPrecipitate_HasItsColor()
        {
            var color = Mix((Molecules.Water, Water), (Molecules.IronTrihydroxide, 0.2f)).GetLiquidColor();
            Assert.Greater(color.r, color.b + 0.3f);
        }

        [Test]
        public void LiquidColor_WithAPieceOfMetal_StaysClear()
        {
            var clear = Mix((Molecules.Water, Water)).GetLiquidColor();
            Assert.AreEqual(clear, Mix((Molecules.Water, Water), (Molecules.Copper, 1)).GetLiquidColor());
        }

        private static string Describe(Mixture mixture)
        {
            return string.Join(",", mixture.GetMolecules().Select(molecule =>
                molecule.GetFullID() + "=" + mixture.GetMoles(molecule).ToString("R")));
        }

        [Test]
        public void PureIon_IsDissolvedInWaterWithoutASolid()
        {
            foreach (var ion in new[]
                     {
                         Molecules.SodiumIon, Molecules.SilverIon, Molecules.BariumIon, Molecules.Copper2Ion,
                         Molecules.Iron3Ion, Molecules.Chloride, Molecules.Carbonate, Molecules.Hydroxide
                     })
            {
                var mixture = Wait(Mixture.Pure(ion), 2);
                Assert.IsFalse(mixture.GetMolecules().Any(molecule => molecule.IsSolid()), ion.GetFullID());
                Assert.Greater(mixture.GetMoles(Molecules.Water), 30, ion.GetFullID());
                Assert.AreEqual(0, mixture.GetMolecules().Sum(molecule => molecule.GetCharge() * mixture.GetMoles(molecule)),
                    0.001f, ion.GetFullID());
            }
        }

        [TestCase("linear:Ba^2.O^-1C(=O)O^-1", false)]
        [TestCase("linear:Ag^1.I^-1", false)]
        [TestCase("linear:Zn^2.O^-1.O^-1", false)]
        [TestCase("linear:Ca^2.Ca^2.Ca^2.O^-1P(=O)(O^-1)O^-1.O^-1P(=O)(O^-1)O^-1", false)]
        [TestCase("linear:Sr^2.O^-1S(=O)(=O)O^-1", false)]
        [TestCase("linear:K^1.K^1.K^1.O^-1P(=O)(O^-1)O^-1", true)]
        [TestCase("linear:N^1.Cl^-1", true)]
        [TestCase("linear:Zn^2.Cl^-1.Cl^-1", true)]
        [TestCase("linear:Mg^2.O^-1S(=O)(=O)O^-1", true)]
        [TestCase("linear:Cu^2.CC~(~O^-0.5)O^-0.5.CC~(~O^-0.5)O^-0.5", true)]
        public void UnknownSalt_FollowsTheUsualRules(string code, bool dissolves)
        {
            var salt = Molecule.Builder.Create(true).Structure(Formula.Deserialize(code)).Build();
            Assert.AreEqual(dissolves, salt.GetSolubility() > 0.5);
            if (!dissolves) Assert.Less(salt.GetSolubility(), 0.001);
        }

        [Test]
        public void RegisteredSalts_AreMadeOfRegisteredIons()
        {
            var salts = Molecule.GetAllMolecules().Where(molecule => molecule.IsSalt).ToList();
            Assert.GreaterOrEqual(salts.Count, 18);
            foreach (var salt in salts)
            {
                Assert.IsTrue(salt.Ions.All(entry => !entry.Ion.IsNovel()), salt.GetFullID());
                Assert.AreEqual(0, salt.Ions.Sum(entry => entry.Ion.GetCharge() * entry.Count));
                //Note: a hydrate and an oxide with two kinds of iron cannot be found by two ions
                if (salt.Ions.Count > 2) continue;
                Assert.AreSame(salt, SaltCatalog.Get(salt.Ions.First(entry => entry.Ion.GetCharge() > 0).Ion,
                    salt.Ions.First(entry => entry.Ion.GetCharge() < 0).Ion));
            }
        }

        [Test]
        public void Solubility_IsReadInGrams()
        {
            Assert.AreEqual(359 / 58.44, Molecules.SodiumChloride.GetSolubility(), 0.01);
            Assert.AreEqual(811 / 110.98, Molecules.CalciumChloride.GetSolubility(), 0.01);
            Assert.AreEqual(Math.Sqrt(1.8E-10), Molecules.SilverChloride.GetSolubility(), 1E-7);
        }
    }
}
