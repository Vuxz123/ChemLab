using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using com.ethnicthv.chemlab.client.api.core;
using com.ethnicthv.chemlab.client.core.game;
using com.ethnicthv.chemlab.engine.formula;
using com.ethnicthv.chemlab.engine.molecule;
using NUnit.Framework;

namespace com.ethnicthv.chemlab.client.tests
{
    public class MoleculeNamesTests
    {
        private class FakeTranslator : ITranslator
        {
            private readonly Dictionary<string, string> _map = new();
            public string Translate(string key) => _map.TryGetValue(key, out var value) ? value : key;
            public void AddTranslation(string key, string value) => _map[key] = value;
            public bool HasTranslation(string key) => _map.ContainsKey(key);
        }

        private static ITranslator CreateTranslator()
        {
            var translator = new FakeTranslator();
            MoleculeNames.AddTo(translator);
            return translator;
        }

        private static Molecule Read(string code)
        {
            return Molecule.Builder.Create(true).Structure(Formula.Deserialize("linear:" + code)).Build();
        }

        [Test]
        public void EveryRegisteredMolecule_HasAName()
        {
            var translator = CreateTranslator();
            var molecules = typeof(Molecules).GetFields(BindingFlags.Public | BindingFlags.Static)
                .Select(field => field.GetValue(null)).OfType<Molecule>().ToList();
            Assert.Greater(molecules.Count, 60);
            var names = molecules.Select(molecule => MoleculeNames.Get(translator, molecule)).ToList();

            Assert.IsEmpty(names.Where(name => name.Contains("chemical.")));
            Assert.AreEqual(names.Count, names.Distinct().Count());
        }

        [TestCase("Cu^2.O^-1N^1(=O)O^-1.O^-1N^1(=O)O^-1", "Copper(II) Nitrate")]
        [TestCase("K^1.Br^-1", "Potassium Bromide")]
        [TestCase("N^1.Cl^-1", "Ammonium Chloride")]
        [TestCase("Ni^2.Cl^-1.Cl^-1", "Nickel(II) Chloride")]
        [TestCase("Al^3.Cl^-1.Cl^-1.Cl^-1", "Aluminum Chloride")]
        [TestCase("Ca^2.O^-1.O^-1", "Calcium Hydroxide")]
        [TestCase("Na^1.OC(=O)O^-1", "Sodium Hydrogen Carbonate")]
        [TestCase("Ni", "Nickel")]
        [TestCase("Ni^2", "Nickel(II) Ion")]
        [TestCase("I^-1", "Iodide")]
        [TestCase("Cu^2.S^-2", "Copper(II) Sulfide")]
        [TestCase("Cu^2.O^-1S(=O)(=O)O^-1.O.O.O.O.O", "Copper(II) Sulfate Pentahydrate")]
        public void NewSubstance_IsNamedByItsParts(string code, string name)
        {
            Assert.AreEqual(name, MoleculeNames.Get(CreateTranslator(), Read(code)));
        }

        [Test]
        public void UnknownMolecule_ShowsItsFormula()
        {
            var molecule = Read("CCCCO");
            Assert.AreEqual(molecule.GetSerlializedMolecularFormula(true, true), MoleculeNames.Get(CreateTranslator(), molecule));
        }

        [Test]
        public void NameThatIsAlreadyThere_IsKept()
        {
            var translator = new FakeTranslator();
            translator.AddTranslation("chemical.water", "Nước");
            MoleculeNames.AddTo(translator);
            Assert.AreEqual("Nước", MoleculeNames.Get(translator, Molecules.Water));
        }
    }
}
