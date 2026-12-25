using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.chemlab.engine.equation;
using com.ethnicthv.chemlab.engine.mixture;
using com.ethnicthv.chemlab.engine.molecule;
using com.ethnicthv.chemlab.engine.solid;
using NUnit.Framework;
using static com.ethnicthv.chemlab.engine.molecule.Molecules;

namespace com.ethnicthv.chemlab.engine.tests
{
    public class EquationTests
    {
        /// <summary>
        /// Tick a bottle and look at its equations all the time, as the ones of fast reactions are only there at the start.
        /// </summary>
        /// <returns> The one that did the most first </returns>
        private static List<ReactionEquation> Run(Bottle bottle, float seconds)
        {
            var journal = new ReactionJournal();
            bottle.Mixture.Journal = journal;
            var found = new Dictionary<string, (ReactionEquation Equation, double Sum)>();
            for (var i = 0; i < seconds * 20; i++)
            {
                journal.Advance();
                bottle.Wait(0.049f);
                foreach (var equation in EquationWriter.Write(journal, bottle.Mixture))
                {
                    found[equation.Plain] = (equation, found.GetValueOrDefault(equation.Plain).Sum + equation.Speed);
                }
            }

            return found.Values.OrderByDescending(entry => entry.Sum).Select(entry => entry.Equation).ToList();
        }

        private static readonly object[] Cases =
        {
            new object[] { "NaOH + HCl → NaCl + H2O", 25, new[] { (SodiumIon, .5f), (Hydroxide, .5f), (Proton, .5f), (Chloride, .5f) } },
            new object[] { "2NaOH + H2SO4 → Na2SO4 + 2H2O", 25, new[] { (SodiumIon, 1f), (Hydroxide, 1f), (SulfuricAcid, .5f) } },
            new object[] { "NaOH + CH3COOH → CH3COONa + H2O", 25, new[] { (SodiumIon, .5f), (Hydroxide, .5f), (AceticAcid, .5f) } },
            new object[] { "Zn + 2HCl → ZnCl2 + H2↑", 25, new[] { (Zinc, .5f), (Proton, 1f), (Chloride, 1f) } },
            new object[] { "Zn + H2SO4 → ZnSO4 + H2↑", 25, new[] { (Zinc, .5f), (SulfuricAcid, 1f) } },
            new object[] { "Fe + CuSO4 → FeSO4 + Cu", 25, new[] { (Iron, .5f), (Copper2Ion, .3f), (Sulfate, .3f) } },
            new object[] { "Cu + 2AgNO3 → Cu(NO3)2 + 2Ag", 25, new[] { (Copper, .5f), (SilverIon, .3f), (Nitrate, .3f) } },
            new object[] { "AgNO3 + NaCl → AgCl↓ + NaNO3", 25, new[] { (SilverIon, .1f), (Nitrate, .1f), (SodiumIon, .1f), (Chloride, .1f) } },
            new object[] { "BaCl2 + H2SO4 → BaSO4↓ + 2HCl", 25, new[] { (BariumIon, .2f), (Chloride, .4f), (SulfuricAcid, .2f) } },
            new object[] { "CuSO4 + 2NaOH → Cu(OH)2↓ + Na2SO4", 25, new[] { (Copper2Ion, .1f), (Sulfate, .1f), (SodiumIon, .4f), (Hydroxide, .4f) } },
            new object[] { "FeCl3 + 3NaOH → Fe(OH)3↓ + 3NaCl", 25, new[] { (Iron3Ion, .1f), (Chloride, .3f), (SodiumIon, .4f), (Hydroxide, .4f) } },
            new object[] { "CaCO3 + 2HCl → CaCl2 + CO2↑ + H2O", 25, new[] { (CalciumCarbonate, .3f), (Proton, 1f), (Chloride, 1f) } },
            new object[] { "NaHCO3 + HCl → NaCl + CO2↑ + H2O", 25, new[] { (SodiumIon, .3f), (Hydrogencarbonate, .3f), (Proton, .3f), (Chloride, .3f) } },
            new object[] { "NaHCO3 + CH3COOH → CH3COONa + CO2↑ + H2O", 25, new[] { (SodiumHydrogencarbonate, .3f), (AceticAcid, 1f) } },
            new object[] { "Cu(OH)2 + 2HCl → CuCl2 + 2H2O", 25, new[] { (CopperHydroxide, .1f), (Proton, 1f), (Chloride, 1f) } },
            new object[] { "CuO + H2SO4 → CuSO4 + H2O", 60, new[] { (CopperOxide, .1f), (SulfuricAcid, 1f) } },
            new object[] { "CO2 + Ca(OH)2 → CaCO3↓ + H2O", 25, new[] { (CalciumIon, .02f), (Hydroxide, .04f), (CarbonDioxide, .01f) } },
            new object[] { "CaO + H2O → Ca(OH)2", 25, new[] { (CalciumOxide, .2f) } },
            new object[] { "2Na + 2H2O → 2NaOH + H2↑", 25, new[] { (Sodium, .3f) } },
            new object[] { "2Na2O2 + 2H2O → 4NaOH + O2↑", 25, new[] { (SodiumPeroxide, .1f) } },
            new object[] { "Cl2 + 2NaOH → NaCl + NaClO + H2O", 25, new[] { (Chlorine, .05f), (SodiumIon, 1f), (Hydroxide, 1f) } },
            new object[] { "Cl2 + 2NaBr → 2NaCl + Br2", 25, new[] { (Chlorine, .05f), (SodiumIon, .5f), (Bromide, .5f) } },
            new object[] { "3Cu + 8HNO3 → 3Cu(NO3)2 + 2NO↑ + 4H2O", 25, new[] { (Copper, .5f), (Proton, 2f), (Nitrate, 2f) } },
            new object[] { "Mg + 2HCl → MgCl2 + H2↑", 25, new[] { (Magnesium, .3f), (Proton, 1f), (Chloride, 1f) } },
            new object[] { "Cl2 + 2FeCl2 → 2FeCl3", 25, new[] { (Chlorine, .05f), (Iron2Ion, .3f), (Chloride, .6f) } },
            new object[] { "NaClO + 2HCl → NaCl + Cl2↑ + H2O", 25, new[] { (SodiumIon, .3f), (Hypochlorite, .3f), (Proton, 1f), (Chloride, 1f) } },
            new object[] { "C6H5OH + NaOH → C6H5ONa + H2O", 25, new[] { (Phenol, .3f), (SodiumIon, .3f), (Hydroxide, .3f) } },
            new object[] { "AgCl + 2NH3 → [Ag(NH3)2]Cl", 25, new[] { (SilverChloride, .02f), (Ammonia, 3f) } },
            new object[] { "2KI + Br2 → 2KBr + I2", 25, new[] { (Bromine, .05f), (PotassiumIon, .11f), (Iodide, .11f) } },
            new object[] { "2NO2 + 2NaOH → NaNO2 + NaNO3 + H2O", 25, new[] { (NitrogenDioxide, .1f), (SodiumIon, .5f), (Hydroxide, .5f) } },
            new object[] { "2Na2S2O3 + I2 → Na2S4O6 + 2NaI", 25, new[] { (Iodine, .05f), (SodiumIon, .4f), (Thiosulfate, .2f) } },
            new object[] { "2CuSO4 + 4KI → 2CuI↓ + 2K2SO4 + I2", 25, new[] { (Copper2Ion, .1f), (Sulfate, .1f), (PotassiumIon, .2f), (Iodide, .2f) } },
            new object[] { "K2Cr2O7 + 2KOH → 2K2CrO4 + H2O", 25, new[] { (Dichromate, .1f), (PotassiumIon, .6f), (Hydroxide, .4f) } },
            new object[] { "10FeSO4 + 2KMnO4 + 8H2SO4 → 5Fe2(SO4)3 + K2SO4 + 2MnSO4 + 8H2O", 25,
                new[] { (Permanganate, .02f), (PotassiumIon, .02f), (Iron2Ion, .2f), (Sulfate, .2f), (SulfuricAcid, .5f) } },
            new object[] { "Na2S2O3 + 2HCl → S↓ + 2NaCl + SO2↑ + H2O", 25, new[] { (SodiumIon, .4f), (Thiosulfate, .2f), (Proton, 1f), (Chloride, 1f) } },
            new object[] { "AgBr + 2Na2S2O3 → Na3[Ag(S2O3)2] + NaBr", 25, new[] { (SilverBromide, .05f), (SodiumIon, 1f), (Thiosulfate, .5f) } },
            new object[] { "2H2O2 → O2↑ + 2H2O", 25, new[] { (HydrogenPeroxide, 1f), (ManganeseDioxide, .1f) } },
            new object[] { "2KMnO4 + 3MnSO4 + 2H2O → 5MnO2↓ + K2SO4 + 2H2SO4", 25, new[] { (Permanganate, .02f), (PotassiumIon, .02f), (ManganeseIon, .03f), (Sulfate, .03f) } },
            new object[] { "2NaOH + I2 → NaI + NaIO + H2O", 25, new[] { (Iodine, .05f), (SodiumIon, .5f), (Hydroxide, .5f) } },
            new object[] { "FeS + 2HCl → FeCl2 + H2S↑", 25, new[] { (IronSulfide, .2f), (Proton, 1f), (Chloride, 1f) } },
            new object[] { "H2S + CuSO4 → CuS↓ + H2SO4", 25, new[] { (Copper2Ion, .1f), (Sulfate, .1f), (HydrogenSulfide, .05f) } },
            new object[] { "C10H7ONa + C6H5N2Cl → C6H5N2C10H6OH↓ + NaCl", 25, new[] { (BenzenediazoniumIon, .02f), (Chloride, .02f), (Naphtholate, .05f), (SodiumIon, .05f) } },
            new object[] { "C6H5N2Cl + NaI → C6H5I + NaCl + N2↑", 25, new[] { (BenzenediazoniumIon, .1f), (Chloride, .1f), (SodiumIon, .5f), (Iodide, .5f) } },
            new object[] { "NH4Cl + NaOH → NaCl + NH3 + H2O", 25, new[] { (Ammonium, .5f), (Chloride, .5f), (SodiumIon, .5f), (Hydroxide, .5f) } }
        };

        [TestCaseSource(nameof(Cases))]
        public void Equation_IsTheOneOfTextbooks(string expected, int celsius, (Molecule, float)[] content)
        {
            var bottle = new Bottle(content) { Temperature = celsius + 273.15f };
            var equations = Run(bottle, 4);
            Assert.IsNotEmpty(equations, "nothing is written");
            TestContext.WriteLine(string.Join("\n", equations.Select(equation => $"{equation} {equation.Speed:0.#####} [{equation.Condition}] {equation.Ionic}")));
            Assert.AreEqual(expected, equations[0].Plain, string.Join(" | ", equations.Select(equation => $"{equation} {equation.Speed:0.#####}")));
        }

        //Note: at first the copper takes the ammonia itself
        [Test]
        public void LittleAmmonia_MakesTheHydroxide()
        {
            var names = Run(new Bottle((Copper2Ion, .2f), (Sulfate, .2f), (Ammonia, .1f)), 4).Select(equation => equation.Plain).ToList();
            Assert.Contains("CuSO4 + 2NH3 + 2H2O → Cu(OH)2↓ + (NH4)2SO4", names);
            Assert.Contains("CuSO4 + 4NH3 → [Cu(NH3)4]SO4", names);
        }

        //Note: at first the carbonate becomes hydrogencarbonate
        [Test]
        public void IronAndCarbonate_MakeTheHydroxide()
        {
            var names = Run(new Bottle((Iron3Ion, .2f), (Chloride, .6f), (SodiumIon, .6f), (Carbonate, .3f)), 4).Select(equation => equation.Plain).ToList();
            Assert.Contains("2FeCl3 + 3Na2CO3 + 3H2O → 2Fe(OH)3↓ + 6NaCl + 3CO2↑", names, string.Join(" | ", names));
            Assert.IsFalse(names.Any(name => name.Contains("NaOH")), string.Join(" | ", names));
        }

        [Test]
        public void HotAmmonia_LeavesTheWater()
        {
            var bottle = new Bottle((Ammonium, .5f), (Chloride, .5f), (SodiumIon, .5f), (Hydroxide, .5f)) { Temperature = 350 };
            var equation = Run(bottle, 2)[0];
            Assert.AreEqual("NH4Cl + NaOH → NaCl + NH3↑ + H2O", equation.Plain);
            Assert.AreEqual("t°", equation.Condition);
        }

        //Note: it takes days, so it only does a step every few seconds
        [Test]
        public void WarmAmmoniumNitrite_MakesNitrogen()
        {
            var bottle = new Bottle((SodiumIon, 1f), (Nitrite, 1f), (Ammonium, 1f), (Chloride, 1f)) { Temperature = 353.15f };
            CollectionAssert.Contains(Run(bottle, 10).Select(equation => equation.Plain), "NH4Cl + NaNO2 → NaCl + N2↑ + 2H2O");
        }

        //Note: nitrous acid also breaks up by itself there
        [Test]
        public void AmineAndNitrite_MakeAnAlcoholAndNitrogen()
        {
            var bottle = new Bottle((Propylammonium, .3f), (Chloride, .3f), (SodiumIon, .5f), (Nitrite, .5f), (NitrousAcid, .1f));
            var equations = Run(bottle, 10).Select(equation => equation.Plain).ToList();
            CollectionAssert.Contains(equations, "C3H7NH3Cl + NaNO2 → C3H7OH + NaCl + N2↑ + H2O", string.Join(" | ", equations));
        }

        [Test]
        public void NitriteAndPermanganate_MakeNitrate()
        {
            var bottle = new Bottle((Permanganate, .02f), (PotassiumIon, .12f), (Nitrite, .1f), (SulfuricAcid, .2f));
            CollectionAssert.Contains(Run(bottle, 4).Select(equation => equation.Plain),
                "2KMnO4 + 5KNO2 + 3H2SO4 → K2SO4 + 5KNO3 + 2MnSO4 + 3H2O");
        }

        [Test]
        public void SlowReaction_StaysThere()
        {
            var journal = new ReactionJournal();
            var bottle = new Bottle((Iron, .5f), (Proton, 1f), (Chloride, 1f));
            bottle.Mixture.Journal = journal;
            var (first, missing) = (-1, 0);
            for (var i = 0; i < 1200; i++)
            {
                journal.Advance();
                bottle.Wait(0.049f);
                var isThere = EquationWriter.Write(journal, bottle.Mixture).Any(equation => equation.Plain == "Fe + 2HCl → FeCl2 + H2↑");
                if (isThere && first < 0) first = i;
                if (!isThere && first >= 0) missing++;
            }

            Assert.That(first, Is.InRange(0, 600));
            Assert.AreEqual(0, missing);
        }

        [Test]
        public void EsterInABase_MakesASaltAndTheAlcohol()
        {
            var equation = Run(new Bottle((EthylAcetate, .3f), (SodiumIon, .5f), (Hydroxide, .5f)), 10)[0];
            Assert.AreEqual("CH3COOC2H5 + NaOH → CH3COONa + C2H5OH", equation.Plain);
        }

        [Test]
        public void AmphotericHydroxide_DissolvesInABase()
        {
            var equations = Run(new Bottle((SaltCatalog.Get(AluminumIon, Hydroxide), .1f), (SodiumIon, 1f), (Hydroxide, 1f)), 4);
            Assert.AreEqual("Al(OH)3 + NaOH → Na[Al(OH)4]", equations[0].Plain);
        }

        [Test]
        public void TwoReactions_AreWrittenOneByOne()
        {
            var bottle = new Bottle((Magnesium, .3f), (CalciumCarbonate, .3f), (Proton, 2f), (Chloride, 2f));
            var names = Run(bottle, 1).Take(2).Select(equation => equation.Plain).ToList();
            Assert.That(names, Is.EquivalentTo(new[] { "Mg + 2HCl → MgCl2 + H2↑", "CaCO3 + 2HCl → CaCl2 + CO2↑ + H2O" }));
        }

        [Test]
        public void Ionic_HasOnlyTheIonsThatTakePart()
        {
            var equation = Run(new Bottle((Zinc, .5f), (Proton, 1f), (Chloride, 1f)), 1)[0];
            Assert.AreEqual(("Zn + 2H<sup>+</sup>", "Zn<sup>2+</sup> + H<sub>2</sub>↑"), equation.Ionic);
            Assert.AreEqual("ZnCl<sub>2</sub> + H<sub>2</sub>↑", equation.Products);
            Assert.AreEqual("", equation.Condition);
        }

        [Test]
        public void Nitration_ShowsItsCatalyst()
        {
            var bottle = new Bottle(0, new[] { (Benzene, 2f), (NitricAcid, 4f), (SulfuricAcid, 8f) }) { Temperature = 328 };
            var equations = Run(bottle, 5);
            var equation = equations.First(entry => entry.Plain.Contains("C6H5NO2"));
            Assert.AreEqual("C6H6 + HNO3 → C6H5NO2 + H2O", equation.Plain);
            Assert.AreEqual("H<sub>2</sub>SO<sub>4</sub>", equation.Condition);
            Assert.IsNull(equation.Ionic);
        }

        [Test]
        public void Dissolving_IsNoReaction()
        {
            Assert.IsEmpty(Run(new Bottle((SodiumChloride, 1f), (SilverNitrate, 0f)), 3));
            Assert.IsEmpty(Run(new Bottle((CopperSulfate, .3f)), 3));
        }

        [Test]
        public void Rest_IsNoReaction()
        {
            var bottle = new Bottle((SodiumIon, 1f), (Hydroxide, .5f), (AceticAcid, 1f), (Chloride, .5f)).Wait(20);
            Assert.IsEmpty(Run(bottle, 3));
        }

        [Test]
        public void Journal_DoesNotChangeTheMixture()
        {
            var content = new[] { (CalciumCarbonate, .3f), (AceticAcid, .5f), (Copper2Ion, .1f), (Chloride, .2f), (Ammonia, .4f) };
            var (with, without) = (new Bottle(content), new Bottle(content));
            Run(with, 3);
            for (var i = 0; i < 60; i++) without.Wait(0.049f);
            foreach (var molecule in without.Mixture.GetMolecules()) Assert.AreEqual(without.Moles(molecule), with.Moles(molecule), molecule.GetFullID());
        }

        private static readonly object[] HeatCases =
        {
            new object[] { "CaCO3 → CaO + CO2↑", CalciumCarbonate },
            new object[] { "CuSO4·5H2O → CuSO4 + 5H2O", CopperSulfatePentahydrate },
            new object[] { "2NaHCO3 → Na2CO3 + CO2↑ + H2O", SodiumHydrogencarbonate },
            new object[] { "2Cu(NO3)2 → 2CuO + 4NO2↑ + O2↑", SaltCatalog.Get(Copper2Ion, Nitrate) },
            new object[] { "2Mg + O2 → 2MgO", Magnesium },
            new object[] { "2Na + O2 → Na2O2", Sodium },
            new object[] { "3Fe + 2O2 → Fe3O4", Iron }
        };

        [TestCaseSource(nameof(HeatCases))]
        public void HeatedSolid_IsWrittenWithHeat(string expected, Molecule solid)
        {
            var sample = new SolidSample { Journal = new ReactionJournal() };
            sample.Add(solid, .05f);
            var found = new Dictionary<string, ReactionEquation>();
            for (var i = 0; i < 1200; i++)
            {
                sample.Journal.Advance();
                sample.Step(.05, 300, 1400, 298, 5, .1);
                foreach (var equation in EquationWriter.WriteDry(sample.Journal, sample.Temperature)) found.TryAdd(equation.Plain, equation);
            }

            Assert.Contains(expected, found.Keys, string.Join(" | ", found.Keys));
            Assert.AreEqual("t°", found[expected].Condition);
        }

        [Test]
        public void Salts_AreWrittenAsInTextbooks()
        {
            Assert.AreEqual("(CH3COO)2Cu", TextbookFormula.Write(Copper2Ion, 1, Acetate, 2));
            Assert.AreEqual("(NH4)2SO4", TextbookFormula.Write(Ammonium, 2, Sulfate, 1));
            Assert.AreEqual("[Cu(NH3)4](OH)2", TextbookFormula.Write(TetraamminecopperIon, 1, Hydroxide, 2));
            Assert.AreEqual("Fe3O4", TextbookFormula.Write(Magnetite));
            Assert.AreEqual("NaHCO3", TextbookFormula.Write(SodiumHydrogencarbonate));
            Assert.AreEqual("CuSO<sub>4</sub>·5H<sub>2</sub>O", TextbookFormula.Format(TextbookFormula.Write(CopperSulfatePentahydrate)));
        }
    }
}
