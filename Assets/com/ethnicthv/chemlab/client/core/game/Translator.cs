using _VuTH.Common;
using System;
using System.Collections.Generic;
using com.ethnicthv.chemlab.client.api.core;
using UnityEngine;
using UnityEngine.Serialization;

namespace com.ethnicthv.chemlab.client.core.game
{
    public class Translator : VSingleton<Translator, ITranslator>, ITranslator
    {
        [Serializable]
        public class Translation
        {
            public string key;
            public string value;
        }
        
        [SerializeField] private List<Translation> translations;
        
        private readonly Dictionary<string, string> _translationMap = new();
        
        protected override void Awake()
        {
            base.Awake();
            if (!IsPrimaryInstance) return;

            Setup();
        }

        private void Setup()
        {
            foreach (var translation in translations)
            {
                _translationMap[translation.key] = translation.value;
            }
        }
        
        public string Translate(string key)
        {
            //Debug.Log("Translating: " + key);
            return _translationMap.TryGetValue(key, out var value) ? value : key;
        }
        
        public bool HasTranslation(string key)
        {
            return _translationMap.ContainsKey(key);
        }
        
        public void AddTranslation(string key, string value)
        {
            _translationMap[key] = value;
        }
    }
}