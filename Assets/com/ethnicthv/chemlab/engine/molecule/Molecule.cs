using System;
using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.chemlab.engine.api;
using com.ethnicthv.chemlab.engine.api.atom;
using com.ethnicthv.chemlab.engine.api.element;
using com.ethnicthv.chemlab.engine.api.molecule;
using com.ethnicthv.chemlab.engine.api.molecule.formula;
using com.ethnicthv.chemlab.engine.api.molecule.group;
using com.ethnicthv.chemlab.engine.molecule.group;
using com.ethnicthv.chemlab.engine.reaction;
using Unity.Serialization.Json;
using UnityEngine;
using Formula = com.ethnicthv.chemlab.engine.formula.Formula;

namespace com.ethnicthv.chemlab.engine.molecule
{
    public partial class Molecule : IMolecule, IJsonAdapter<Molecule>
    {
        private static readonly Dictionary<string, Molecule> MoleculeRegistry = new();
        
        public static bool IsMolecule(string id)
        {
            return !string.IsNullOrEmpty(id) && MoleculeRegistry.ContainsKey(id);
        }

        public static Molecule GetMolecule(string id) {
            if (string.IsNullOrEmpty(id)) return null;

            var molecule = MoleculeRegistry[id];
            if (molecule != null) return molecule;
            try
            {
                return Builder.Create(true)
                    .Structure(Formula.Deserialize(id))
                    .Build();
            }catch (Exception e)
            {
                Debug.LogWarning("Could not find Molecule '"+id+"'. With error: "+e.Message);
            }
            if (!"NO_MOLECULE".Equals(id)) Debug.LogWarning("Could not find Molecule '"+id+"'."); // The 'NO_MOLECULE' is just to stop false warnings due to the Chemical Poison mob effect
            return null;
        }

        public static IReadOnlyList<Molecule> GetAllMolecules()
        {
            return MoleculeRegistry.Values.ToList();
        }

        private Formula _formula;
        
        private readonly List<ReactingReaction> _reactantReactions = new();
        private readonly List<ReactingReaction> _productReactions = new();

        private Dictionary<MoleculeGroup, List<IFunctionalGroup>> _groups = new();
        private readonly HashSet<MoleculeTag> _tags = new();
        private bool _isSolid; //Note: the same as the tag, but it is asked for many times in each tick

        private string _translationKey;

        private string _id;
        private int _charge;
        private float _mass;
        private float _density;
        private float _boilingPoint;
        private float _dipoleMoment;
        private float _molarHeatCapacity;
        private float _latentHeat;
        private int _color;
        private Color _burnColor = Color.red;
        private float _burnIntensity = 1F;
        private Color _gasColor = Color.white;
        private Color _solidColor = Color.white;

        private bool _novel;

        private FormationEnergy? _formationEnergy;

        /// <returns> null if it is not known </returns>
        public FormationEnergy? GetFormationEnergy()
        {
            return _formationEnergy;
        }

        public void Serialize(in JsonSerializationContext<Molecule> context, Molecule value)
        {
            context.Writer.WriteBeginObject();
            context.Writer.WriteKeyValue("id", value._id);
            context.Writer.WriteKeyValue("translationKey", value.GetTranslationKey(false));
            context.Writer.WriteKeyValue("formula", value.GetFrownsCode());
            context.Writer.WriteKey("tags");
            context.Writer.WriteBeginArray();
            foreach (var tag in value._tags)
            {
                context.Writer.WriteValue(tag.ToString());
            }
            context.Writer.WriteEndArray();
            context.Writer.WriteKeyValue("charge", value.GetCharge());
            context.Writer.WriteKeyValue("mass", value.GetMass());
            context.Writer.WriteKeyValue("density", value.GetDensity());
            context.Writer.WriteKeyValue("boilingPoint", value.GetBoilingPoint());
            context.Writer.WriteKeyValue("dipoleMoment", value.GetDipoleMoment());
            context.Writer.WriteKeyValue("molarHeatCapacity", value.GetMolarHeatCapacity());
            context.Writer.WriteKeyValue("latentHeat", value.GetLatentHeat());
            context.Writer.WriteKeyValue("color", value.GetColor());
            context.Writer.WriteKey("burnColor");
            context.Writer.WriteValue(ColorUtility.ToHtmlStringRGBA(value._burnColor));
            context.Writer.WriteKey("burnIntensity");
            context.Writer.WriteValue(value._burnIntensity);
            context.Writer.WriteKey("gasColor");
            context.Writer.WriteValue(ColorUtility.ToHtmlStringRGBA(value._gasColor));
            context.Writer.WriteKey("solidColor");
            context.Writer.WriteValue(ColorUtility.ToHtmlStringRGBA(value._solidColor));
            context.Writer.WriteEndObject();
        }

        public Molecule Deserialize(in JsonDeserializationContext<Molecule> context)
        {
            throw new NotImplementedException();
        }

        private Molecule()
        {
        }

        public Molecule(Formula formula)
        {
            _formula = formula;
        }

        public string GetTranslationKey(bool iupac)
        {
            if (_novel)
            {
                return "chemical.unknown";
            }

            var key = "chemical." + _translationKey;
            var iupacKey = key + ".iupac";
            if (iupac)
            {
                key = iupacKey;
            }

            return key;
        }

        public Molecule GetEquivalent() {
            foreach (var molecule in MoleculeRegistry.Values)
            {
                if (!(Math.Abs(GetMass() - molecule.GetMass()) < 0.001)) continue;  // Initially just check the masses match
                if (_formula.Serialize()
                    .Equals(molecule._formula.Serialize())) { // Check the structures match
                    return molecule;
                }
            }
            return this;
        }

        public void AddReactantReaction(ReactingReaction reaction) {
            ReactionProgram.OnRegistryChanged();
            if (reaction.ContainsReactant(this)) _reactantReactions.Add(reaction);
        }

        public void AddProductReaction(ReactingReaction reaction) {
            if (reaction.ContainsProduct(this)) _productReactions.Add(reaction);
        }

        public IReadOnlyCollection<ReactingReaction> GetReactantReactions() {
            return _reactantReactions;
        }

        public IReadOnlyCollection<ReactingReaction> GetProductReactions() {
            return _productReactions;
        }

        public string GetFullID()
        {
            return _id ?? _formula.Serialize();
        }

        public string GetFrownsCode()
        {
            return _formula.Serialize();
        }

        public IFormula GetFormula()
        {
            return _formula;
        }

        public IReadOnlyCollection<MoleculeGroup> GetGroups()
        {
            return _groups.Keys;
        }

        public IReadOnlyCollection<IFunctionalGroup> GetAtomsInGroup(MoleculeGroup group)
        {
            return _groups.TryGetValue(group, out var found) ? found : Array.Empty<IFunctionalGroup>();
        }

        public bool IsIon()
        {
            return _charge != 0;
        }

        public bool IsAromatic()
        {
            return _formula.IsAromatic;
        }

        public bool IsCyclic()
        {
            return _formula.IsCyclic;
        }

        public int GetCharge()
        {
            return _charge;
        }

        public float GetMass()
        {
            return _mass;
        }

        public float GetDensity()
        {
            return _density;
        }

        public float GetPureConcentration()
        {
            return GetDensity() / GetMass();
        }

        public float GetBoilingPoint()
        {
            return _boilingPoint;
        }

        public float GetDipoleMoment()
        {
            return _dipoleMoment;
        }

        public float GetMolarHeatCapacity()
        {
            return _molarHeatCapacity;
        }

        public float GetLatentHeat()
        {
            return _latentHeat;
        }

        public Formula ShallowCopyStructure()
        {
            return (Formula)_formula.Clone();
        }

        public IReadOnlyList<Atom> GetAtoms()
        {
            return _formula.GetAtoms();
        }

        public bool IsHypothetical()
        {
            return _tags.Contains(MoleculeTag.Hypothetical);
        }

        public bool IsSolid()
        {
            return _isSolid;
        }

        /// <summary> A pure metal that stays in one piece. Other solids are powders </summary>
        public bool IsMetal => _isSolid && !IsSalt && GetAtoms().Count == 1 && GetAtoms()[0].GetProperty().Group == ElementGroup.Metals;

        public bool IsUnsolvableGas()
        {
            return _tags.Contains(MoleculeTag.UnsolvableGas);
        }

        public bool IsBurnable()
        {
            return _tags.Contains(MoleculeTag.Burnable);
        }

        public HashSet<MoleculeTag> GetTags()
        {
            return new HashSet<MoleculeTag>(_tags);
        }

        public bool HasTag(MoleculeTag tag)
        {
            return _tags.Contains(tag);
        }

        public Dictionary<Element, int> GetMolecularFormula()
        {
            Dictionary<Element, int> empiricalFormula = new();
            foreach (var atom in _formula.GetAtoms())
            {
                var element = atom.GetElement();
                if (empiricalFormula.ContainsKey(element))
                {
                    var count = empiricalFormula[element];
                    empiricalFormula[element] = count + 1;
                }
                else
                {
                    empiricalFormula.Add(element, 1);
                }
            }

            return empiricalFormula;
        }

        public string GetSerlializedMolecularFormula(bool subscript, bool charge = false)
        {
            if (IsSalt) return WriteSaltFormula(subscript);

            var formulaMap = GetMolecularFormula();
            List<Element> elements = new(formulaMap.Keys);
            elements.Sort((e1, e2) => e1.CompareTo(e2));
            var formula = "";

            foreach (var element in elements)
            {
                var count = formulaMap[element];
                var number = count == 1 ? "" : count.ToString();
                if (subscript)
                {
                    number = "<sub>" + number + "</sub>";
                }
                formula += ElementProperty.GetElementProperty(element).Symbol + number;
            }

            if (!charge || _charge == 0) return formula;
            var serializedCharge = GetSerializedCharge(true);
            formula += subscript ? "<sup>" + serializedCharge + "</sup>" : serializedCharge;

            return formula;
        }

        public int GetColor()
        {
            return _color;
        }

        public Color GetBurnColor()
        {
            return _burnColor;
        }

        public float GetBurnIntensity()
        {
            return _burnIntensity;
        }

        /// <summary> How strongly it colors a liquid, compared to other molecules of its kind </summary>
        public float ColorStrength { get; private set; } = 1;

        /// <summary> A little of it is enough to color a lot of water </summary>
        public bool IsDye { get; private set; }

        /// <summary>
        /// Pieces of a solid that are so small that they float in the water and never sink. The water stays clear, but the way of a
        /// light through it can be seen.
        /// </summary>
        public bool IsColloid { get; private set; }

        public Color GetGasColor()
        {
            return _gasColor;
        }

        public bool IsColorless()
        {
            return _color >> 24 == 0;
        }

        public string GetSerializedCharge(bool alwaysShowNumber)
        {
            var chargeString = "";
            if (_charge == 0)
            {
                return chargeString;
            }

            if (alwaysShowNumber || _charge != 1 && _charge != -1)
            {
                chargeString += Math.Abs(_charge);
            }

            chargeString += (_charge < 0 ? "-" : "+");
            return chargeString;
        }

        public bool IsNovel()
        {
            return _novel;
        }
    }
}
