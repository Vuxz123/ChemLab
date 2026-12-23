using System;
using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.chemlab.engine.api.reaction;
using com.ethnicthv.chemlab.engine.molecule;
using com.ethnicthv.chemlab.engine.util;

namespace com.ethnicthv.chemlab.engine.reaction
{
    public partial class ReactingReaction : IReactingReaction
    {
        public static readonly float GasConstant = 8.3145F;
        public static readonly int PriorityDefault = 0;
        
        private static readonly Dictionary<string, ReactingReaction> Reactions = new();
        
        public static ReactingReaction Get(string reactionId) {
            return Reactions[reactionId];
        }

        public static IEnumerable<IReactingReaction> GetAllReactions()
        {
            return new List<IReactingReaction>(Reactions.Values.ToList());
        }

        public static ReactionBuilder CreateBuilder()
        {
            return new ReactionBuilder();
        }

        private Dictionary<Molecule, int> _reactants;
        private Dictionary<Molecule, int> _products;
        private Dictionary<Molecule, int> _orders;

        private List<Molecule> _solids;
        private List<Molecule> _reactantList;
        private List<Molecule> _productList;

        private ReactionResult _result;

        private float _preexponentialFactor;
        private float _activationEnergy;
        private float _enthalpyChange;
        private float _standardHalfCellPotential;
        private int _electrons;

        /// <summary> Between an acid and a base, see <see cref="AcidPair"/> </summary>
        public bool IsInstant { get; private set; }

        private ReactingReaction _reverseReaction;
        private string _id;

        public int CompareTo(IReactingReaction other)
        {
            return GetPriority().CompareTo(other.GetPriority());
        }

        public int GetPriority()
        {
            return PriorityDefault;
        }

        public bool ContainsReactant(Molecule molecule)
        {
            return _reactants.Keys.Contains(molecule);
        }

        public bool ContainsProduct(Molecule molecule)
        {
            return _products.Keys.Contains(molecule);
        }

        private static List<Molecule> GetKeys(Dictionary<Molecule, int> ratios, ref List<Molecule> cache)
        {
            //Note: the builder can still add a Molecule after the first call
            if (cache == null || cache.Count != ratios.Count) cache = new List<Molecule>(ratios.Keys);
            return cache;
        }

        public IReadOnlyList<Molecule> GetReactants()
        {
            return GetKeys(_reactants, ref _reactantList);
        }

        public IReadOnlyList<Molecule> GetProducts()
        {
            return GetKeys(_products, ref _productList);
        }

        public float GetPreexponentialFactor()
        {
            return _preexponentialFactor;
        }

        public float GetActivationEnergy()
        {
            return _activationEnergy;
        }

        public float GetEnthalpyChange()
        {
            return _enthalpyChange;
        }

        public bool IsConsumedSolid()
        {
            GetSolidReactantsAndCatalysts();
            return _solids.Any(molecule => _reactants.ContainsKey(molecule));
        }

        public bool IsMoleculeCatalyst(Molecule molecule)
        {
            return _orders.ContainsKey(molecule) && !_reactants.ContainsKey(molecule) && !_products.ContainsKey(molecule);
        }

        public IReadOnlyList<Molecule> GetSolidReactants()
        {
            GetSolidReactantsAndCatalysts();
            return _solids.Where(molecule => _reactants.ContainsKey(molecule)).ToList();
        }

        public IReadOnlyList<Molecule> GetSolidReactantsAndCatalysts()
        {
            return _solids ??= new List<Molecule>(_orders.Keys);
        }

        public float GetRateConstant(float temperature)
        {
            return _preexponentialFactor * (float)Math.Exp(-(_activationEnergy * 1000.0F / (8.3145F * temperature)));
        }

        public bool HasResult()
        {
            return _result != null;
        }

        public ReactionResult GetResult()
        {
            return _result;
        }

        public int GetReactantMolarRatio(Molecule reactant)
        {
            return !_reactants.ContainsKey(reactant) ? 0 : _reactants[reactant];
        }

        public int GetProductMolarRatio(Molecule product)
        {
            return !_products.ContainsKey(product) ? 0 : _products[product];
        }

        public Dictionary<Molecule, int> GetOrders()
        {
            return _orders;
        }

        public float GetStandardHalfCellPotential()
        {
            return _standardHalfCellPotential;
        }

        public int GetElectronsTransferred()
        {
            return _electrons;
        }

        public bool IsHalfReaction()
        {
            return _electrons != 0;
        }

        public string GetId()
        {
            return _id;
        }

        public static ReactionBuilder GeneratedReactionBuilder(in IOnlyPushList<IReactingReaction> results)
        {
            return new ReactionBuilder(results , new ReactingReaction(), true, false);
        }
    }
}
