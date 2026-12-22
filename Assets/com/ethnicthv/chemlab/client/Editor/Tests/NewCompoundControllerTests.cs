using System.Collections.Generic;
using com.ethnicthv.chemlab.client.api.core;
using com.ethnicthv.chemlab.client.ui.menu.newcompound;
using com.ethnicthv.chemlab.engine.molecule;
using NUnit.Framework;

namespace com.ethnicthv.chemlab.client.tests
{
    public class NewCompoundControllerTests
    {
        private class FakeTranslator : ITranslator
        {
            private readonly Dictionary<string, string> _map = new();
            public string Translate(string key) => _map.TryGetValue(key, out var value) ? value : key;
            public void AddTranslation(string key, string value) => _map[key] = value;
            public bool HasTranslation(string key) => _map.ContainsKey(key);
        }

        [Test]
        public void RegisterName_IsFoundThroughTheMoleculeTranslationKey()
        {
            var translator = new FakeTranslator();

            NewCompoundController.RegisterName(translator, Molecules.Water, "My compound");

            Assert.AreEqual("My compound", translator.Translate(Molecules.Water.GetTranslationKey(false)));
        }
    }
}
