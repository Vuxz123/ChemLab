using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.chemlab.engine.mixture;
using com.ethnicthv.chemlab.engine.molecule;
using com.ethnicthv.chemlab.engine.solid;
using NUnit.Framework;
using UnityEngine;

namespace com.ethnicthv.chemlab.engine.tests
{
    /// <summary>
    /// The jars without a name: each of them must be found with the reagents of the laboratory.
    /// </summary>
    public class UnknownSampleTests
    {
        private const float Weak = 0.06f;
        private const float Strong = 0.18f;
        private const float Reagent = 0.02f;

        private static readonly Molecule[] Salts = { Molecules.SodiumChloride, Molecules.PotassiumChloride, Molecules.PotassiumBromide,
            Molecules.PotassiumIodide, Molecules.SodiumCarbonate, Molecules.AmmoniumChloride };

        private static Bottle CreateAcid(string name, float moles)
        {
            return name switch
            {
                "HCl" => new Bottle((Molecules.Proton, moles), (Molecules.Chloride, moles)),
                "H2SO4" => new Bottle((Molecules.Proton, 2 * moles), (Molecules.Sulfate, moles)),
                _ => new Bottle((Molecules.AceticAcid, moles))
            };
        }

        private static float GetPH(Bottle bottle)
        {
            Assert.IsTrue(bottle.Mixture.TryGetPH(out var ph));
            return ph;
        }

        private static float GetSolid(Bottle bottle) => bottle.Mixture.GetMolecules().Where(molecule => molecule.IsSolid()).Sum(bottle.Moles);

        private static Bottle AddSilver(Bottle bottle, float moles = Reagent)
        {
            bottle.Add(Molecules.SilverIon, moles);
            bottle.Add(Molecules.Nitrate, moles);
            return bottle.Wait(30);
        }

        [Test]
        public void Barium_FindsOnlyTheSulfuricAcid([Values("HCl", "H2SO4", "CH3COOH")] string acid, [Values(Weak, Strong)] float moles)
        {
            var bottle = CreateAcid(acid, moles).Wait(5);
            bottle.Add(Molecules.BariumIon, Reagent);
            bottle.Add(Molecules.Chloride, 2 * Reagent);
            bottle.Wait(30);
            Assert.AreEqual(acid == "H2SO4" ? Reagent : 0, bottle.Moles(Molecules.BariumSulfate), Reagent * 0.05f);
            Assert.AreEqual(bottle.Moles(Molecules.BariumSulfate), GetSolid(bottle), 1E-6f);
        }

        [Test]
        public void Silver_FindsTheHydrochloricAcid([Values("HCl", "CH3COOH")] string acid, [Values(Weak, Strong)] float moles)
        {
            var bottle = AddSilver(CreateAcid(acid, moles).Wait(5));
            Assert.AreEqual(acid == "HCl" ? Reagent : 0, bottle.Moles(Molecules.SilverChloride), Reagent * 0.05f);
            Assert.AreEqual(bottle.Moles(Molecules.SilverChloride), GetSolid(bottle), 1E-6f);
        }

        // Silver sulfate dissolves only a bit, so a lot of silver makes a solid in sulfuric acid too. A little does not
        [TestCase(0.01f, false)]
        [TestCase(0.1f, true)]
        public void Silver_InSulfuricAcid(float silver, bool isSolid)
        {
            Assert.AreEqual(isSolid, GetSolid(AddSilver(CreateAcid("H2SO4", Strong).Wait(5), silver)) > 1E-4f);
        }

        [Test]
        public void AceticAcid_IsLessSourThanTheStrongOnes([Values("HCl", "H2SO4")] string strong)
        {
            //Note: also the strongest acetic acid compared to the weakest other one
            Assert.Greater(GetPH(CreateAcid("CH3COOH", Strong).Wait(5)), GetPH(CreateAcid(strong, Weak).Wait(5)) + 1);
        }

        [TestCase("HCl", 1, 7f, 0.3f)]
        [TestCase("H2SO4", 2, 7.3f, 0.4f)]
        [TestCase("CH3COOH", 1, 8.8f, 0.3f)]
        public void Titration_EndsAtThePHOfItsSalt(string acid, int protons, float ph, float error)
        {
            foreach (var moles in new[] { Weak, Strong })
            {
                var bottle = CreateAcid(acid, moles).Wait(5);
                Add(protons * moles * 0.98f);
                Assert.Less(GetPH(bottle), 6.6f, "before");
                Add(protons * moles * 0.02f);
                Assert.AreEqual(ph, GetPH(bottle), error, "equal");
                Add(protons * moles * 0.02f);
                Assert.Greater(GetPH(bottle), 10.8f, "after");

                void Add(float lye)
                {
                    bottle.Add(Molecules.SodiumIon, lye);
                    bottle.Add(Molecules.Hydroxide, lye);
                    bottle.Wait(5);
                }
            }
        }

        [Test]
        public void Salts_DissolveInWater()
        {
            foreach (var salt in Salts) Assert.AreEqual(0, GetSolid(new Bottle((salt, 0.1f)).Wait(30)), 1E-5f, salt.GetFullID());
        }

        [Test]
        public void Silver_MakesAnotherColorWithEachHalide()
        {
            var colors = new Dictionary<Molecule, Color32>();
            foreach (var salt in new[] { Molecules.PotassiumChloride, Molecules.PotassiumBromide, Molecules.PotassiumIodide })
            {
                var bottle = AddSilver(new Bottle((salt, 0.1f)).Wait(30));
                //Note: iodide makes a trace of silver metal too, far too little to be seen
                var solids = bottle.Mixture.GetMolecules().Where(molecule => molecule.IsSolid() && bottle.Moles(molecule) > 1E-5f).ToList();
                Assert.AreEqual(1, solids.Count, string.Join(", ", solids.Select(molecule => molecule.GetFullID() + " " + bottle.Moles(molecule))));
                var solid = solids[0];
                Assert.AreEqual(Reagent, bottle.Moles(solid), Reagent * 0.05f, salt.GetFullID());
                var color = solid.GetColor();
                colors[salt] = new Color32((byte)(color >> 16), (byte)(color >> 8), (byte)color, 255);
            }

            //Note: the blue shows how yellow it is
            Assert.AreEqual(255, colors[Molecules.PotassiumChloride].b);
            Assert.Less(colors[Molecules.PotassiumBromide].b, 210);
            Assert.Less(colors[Molecules.PotassiumIodide].b, colors[Molecules.PotassiumBromide].b - 60);
        }

        [Test]
        public void Acid_FreesGasOnlyFromTheCarbonate()
        {
            foreach (var salt in Salts)
            {
                var bottle = new Bottle((salt, 0.1f)).Wait(30);
                bottle.Add(Molecules.Proton, 0.4f);
                bottle.Add(Molecules.Chloride, 0.4f);
                bottle.Wait(60);
                var gas = bottle.Gas(Molecules.CarbonDioxide);
                if (salt == Molecules.SodiumCarbonate) Assert.Greater(gas, 0.03f);
                else Assert.AreEqual(0, gas, salt.GetFullID());
            }
        }

        [Test]
        public void HotLye_FreesAmmoniaOnlyFromTheAmmoniumSalt()
        {
            foreach (var salt in Salts)
            {
                var bottle = new Bottle((salt, 0.1f)).Wait(30);
                bottle.Add(Molecules.SodiumIon, 0.2f);
                bottle.Add(Molecules.Hydroxide, 0.2f);
                bottle.Temperature = 363;
                bottle.Wait(5);
                var ammonia = bottle.Mixture.GetVapor().GetValueOrDefault(Molecules.Ammonia);
                if (salt == Molecules.AmmoniumChloride) Assert.Greater(ammonia, 1E-4f);
                else Assert.AreEqual(0, ammonia, salt.GetFullID());
            }
        }

        [Test]
        public void Flame_TellsSodiumFromPotassium()
        {
            Color? Find(Molecule salt) => FlameColors.Find(new[] { new KeyValuePair<Molecule, float>(salt, 1) });

            var (sodium, potassium) = (Find(Molecules.SodiumChloride).Value, Find(Molecules.PotassiumChloride).Value);
            Assert.Greater(sodium.r, sodium.b + 0.5f);
            Assert.Greater(potassium.b, potassium.g + 0.3f);
            Assert.AreEqual(sodium, Find(Molecules.SodiumCarbonate));
            Assert.AreEqual(potassium, Find(Molecules.PotassiumIodide));
            Assert.IsNull(Find(Molecules.AmmoniumChloride));
        }
    }
}
