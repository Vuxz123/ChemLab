using System;
using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.chemlab.engine.api.molecule.group;
using com.ethnicthv.chemlab.engine.api.reaction;
using com.ethnicthv.chemlab.engine.molecule;
using com.ethnicthv.chemlab.engine.molecule.group;
using com.ethnicthv.chemlab.engine.reaction;
using com.ethnicthv.chemlab.engine.util;
using UnityEngine;

namespace com.ethnicthv.chemlab.engine.mixture
{
    public partial class Mixture
    {
        //Note: buffers of RunReactions, one set per thread as Mixtures are simulated in parallel
        [ThreadStatic] private static List<(Molecule, float)> _oldContents;
        [ThreadStatic] private static Dictionary<IReactingReaction, float> _reactionRates;
        [ThreadStatic] private static List<IReactingReaction> _orderedReactions;
        [ThreadStatic] private static Comparison<IReactingReaction> _compareRates;

        private const int MaxRecentChecks = 4;

        // For each of the reactions of the check, in seconds. See SmallestStep
        private double[] _reactionWaiting;
        private double[] _reactionSpeeds;
        private List<IReactingReaction> _slowReactions;

        private ContentCheck _check;
        private ContentCheck[] _recentChecks = Array.Empty<ContentCheck>();

        public bool IsAtEquilibrium()
        {
            return _equilibrium;
        }

        public void DisturbEquilibrium()
        {
            _equilibrium = false;
        }

        private float CalculateReactionRate(IReactingReaction reaction, float seconds)
        {
            var rate = reaction.GetRateConstant(_temperature) * seconds;
            foreach (var (molecule, order) in reaction.GetOrders())
            {
                rate *= (float)Math.Pow(GetMoles(molecule), order);
            }

            return rate;
        }

        /// <summary>
        /// A Molecule appeared or ran out, so other Reactions may be possible now.
        /// </summary>
        private void OnMoleculesChanged()
        {
            _isMixtureChecked = false;
            _equilibrium = false;
        }

        private void CheckMixture()
        {
            _isMixtureChecked = true;
            _check = FindRecentCheck() ?? CreateCheck();
            UpdateNextBoilingPoints();
        }

        private ContentCheck FindRecentCheck()
        {
            if (!CanReuseChecks()) return null;

            foreach (var check in _recentChecks)
            {
                if (check.IsFor(_mixtureComposition, _solidMolecules)) return check;
            }

            return null;
        }

        private ContentCheck CreateCheck()
        {
            var (groups, reactions) = (FindGroups(), new List<IReactingReaction>());
            FindPossibleReactions(groups, reactions);
            var check = new ContentCheck(_mixtureComposition, _solidMolecules, groups, reactions);
            if (!CanReuseChecks()) return check;

            //Note: always a new array, as the old one can be shared with another Mixture
            var recentChecks = new ContentCheck[Math.Min(_recentChecks.Length + 1, MaxRecentChecks)];
            recentChecks[0] = check;
            Array.Copy(_recentChecks, 0, recentChecks, 1, recentChecks.Length - 1);
            _recentChecks = recentChecks;
            return check;
        }

        /// <summary>
        /// A check depends only on which Molecules there are, unless one of them has no moles or a generated reaction
        /// looks at the amounts.
        /// </summary>
        private bool CanReuseChecks()
        {
            if (ReactionProgram.Instance.NeedsNewChecks) return false;

            foreach (var moles in _mixtureComposition.Values)
            {
                if (moles == 0) return false;
            }

            foreach (var moles in _solidMolecules.Values)
            {
                if (moles == 0) return false;
            }

            return true;
        }

        private Dictionary<MoleculeGroup, List<Molecule>> FindGroups()
        {
            var moleculeGroups = new Dictionary<MoleculeGroup, List<Molecule>>();
            foreach (var molecule in _mixtureComposition.Keys.Concat(_solidMolecules.Keys))
            {
                foreach (var group in molecule.GetGroups())
                {
                    if (!moleculeGroups.ContainsKey(group)) moleculeGroups.Add(group, new List<Molecule>());
                    moleculeGroups[group].Add(molecule);
                }
            }

            return moleculeGroups;
        }

        private void FindPossibleReactions(Dictionary<MoleculeGroup, List<Molecule>> groups,
            List<IReactingReaction> possibleReactions)
        {
            var newPossibleReactions = new CustomList<IReactingReaction>();

            //Note: Add Dynamic Reaction
            ReactionProgram.Instance.CheckForReaction(GetReactionContext(groups), in newPossibleReactions);

            //Note: Add Static Reaction
            //Note: a Reaction is listed by each of its reactants, so keep only one of each
            foreach (var reaction in _mixtureComposition.Keys.SelectMany(possibleReactant =>
                         possibleReactant.GetReactantReactions()).Distinct())
            {
                if (!reaction.IsInstant) newPossibleReactions.Push(reaction);
            }

            foreach (var possibleReaction in newPossibleReactions.GetList())
            {
                if (possibleReaction.GetOrders().Keys
                    .Any(necessaryReactantOrCatalyst => GetMoles(necessaryReactantOrCatalyst) == 0))
                    continue; // Skip Reactions which require a reactant or catalyst which is not present
                possibleReactions.Add(possibleReaction);
            }
        }

        private void RunReactions(float seconds)
        {
            _equilibrium = true; // Start by assuming we have reached equilibrium

            _oldContents ??= new List<(Molecule, float)>();
            _reactionRates ??= new Dictionary<IReactingReaction, float>();
            _orderedReactions ??= new List<IReactingReaction>();
            _compareRates ??= (a, b) => _reactionRates[b].CompareTo(_reactionRates[a]);
            _oldContents.Clear();
            _reactionRates.Clear();
            _orderedReactions.Clear();

            foreach (var (molecule, moles) in _mixtureComposition)
            {
                _oldContents.Add((molecule, moles));
            }

            if (_slowReactions != _check.Reactions)
            {
                _slowReactions = _check.Reactions;
                _reactionWaiting = new double[_slowReactions.Count];
                _reactionSpeeds = new double[_slowReactions.Count];
            }

            UpdateOil(seconds);
            for (var i = 0; i < _slowReactions.Count; i++)
            {
                //Note: all Reactions need their Item catalysts
                _reactionSpeeds[i] = HasAll(_slowReactions[i].GetSolidReactantsAndCatalysts()) ? CalculateReactionRate(_slowReactions[i], 1) : 0;
            }

            LimitByLayers(_slowReactions, _reactionSpeeds);
            var isWaiting = false;
            for (var i = 0; i < _slowReactions.Count; i++)
            {
                var possibleReaction = _slowReactions[i];
                //Note: a slow reaction waits until it changes enough to be noticed, or it would never happen
                var speed = _reactionSpeeds[i];
                if (speed <= 0) continue;
                var smallest = GetSmallestStep(possibleReaction);
                if (speed * LongestWait < smallest) continue;
                _reactionWaiting[i] += seconds;
                if (speed * _reactionWaiting[i] < smallest)
                {
                    isWaiting = true;
                    Journal?.Wait(possibleReaction);
                    continue;
                }

                _reactionRates[possibleReaction] = (float)(speed * _reactionWaiting[i]);
                _reactionWaiting[i] = 0;
                _orderedReactions.Add(
                    possibleReaction); // Add the Reaction to the rate-ordered list, which is currently not sorted
            }

            _orderedReactions.Sort(_compareRates); // Sort the Reactions by their rate, fastest first

            // Note: Do Reaction
            foreach (var r in _orderedReactions)
            {
                // Go through each Reaction, fastest first
                var molesOfReaction =
                    _reactionRates
                        [r]; // We are reacting over one tick, so moles of Reaction that take place in this time = rate of Reaction in M per sub-tick

                var reactants = r.GetReactants();
                for (var i = 0; i < reactants.Count; i++)
                {
                    var reactant = reactants[i];
                    var reactantMolarRatio = r.GetReactantMolarRatio(reactant);
                    var reactantConcentration = GetMoles(reactant);
                    if (reactantConcentration < reactantMolarRatio * molesOfReaction)
                    {
                        // Determine the limiting reagent, if there is one
                        molesOfReaction = reactantConcentration /
                                          reactantMolarRatio; // If there is a new limiting reagent, alter the moles of reaction which will take place
                    }
                }

                if (molesOfReaction <= 0.0F) // Don't bother going any further if this Reaction won't happen
                {
                    continue;
                }

                DoReaction(r,
                    molesOfReaction); // Increment the amount of this Reaction which has occured, add all products and remove all reactants
            }

            RunAcids();
            RunComplexes();
            RunWaterReactions(seconds);
            RunSalts(seconds);
            RunFastReactions(seconds);
            DissolveGases();

            // Check now if we have actually reached equilibrium or if that was a false assumption at the start
            foreach (var (molecule, oldMoles) in _oldContents)
            {
                if (!Mathf.Approximately(oldMoles, GetMoles(molecule)))
                {
                    // If there's something that has changed concentration noticeably in this tick...
                    _equilibrium = false; // ...we cannot have reached equilibrium
                    break;
                }
            }

            //Note: it can be too slow to notice, or only change solids
            if (_isReacting || isWaiting) _equilibrium = false;
            BleachIndicators(seconds);
        }

        private double GetSmallestStep(IReactingReaction reaction)
        {
            return SmallestStep * Math.Max(FindMost(reaction.GetReactants()), FindMost(reaction.GetProducts()));

            double FindMost(IReadOnlyList<Molecule> molecules)
            {
                var most = 0f;
                for (var i = 0; i < molecules.Count; i++)
                {
                    if (molecules[i] != Molecules.Water) most = Math.Max(most, GetMoles(molecules[i]));
                }

                return most;
            }
        }

        private bool HasAll(IReadOnlyList<Molecule> molecules)
        {
            for (var i = 0; i < molecules.Count; i++)
            {
                if (GetMoles(molecules[i]) <= 0) return false;
            }

            return true;
        }

        private void DoReaction(IReactingReaction reaction, float molesPerLiter)
        {
            var reactants = reaction.GetReactants();
            for (var i = 0; i < reactants.Count; i++)
            {
                var reactant = reactants[i];
                AddMoles(reactant, -(molesPerLiter * reaction.GetReactantMolarRatio(reactant)),
                    out _);
            }

            var products = reaction.GetProducts();
            for (var i = 0; i < products.Count; i++)
            {
                var product = products[i];
                AddMoles(product, molesPerLiter * reaction.GetProductMolarRatio(product),
                    SolidForm.Precipitate, out _);
            }

            Heat(-reaction.GetEnthalpyChange() * 1000.0F * molesPerLiter);
            Journal?.Add(reaction, molesPerLiter);
            IncrementReactionResults(reaction, molesPerLiter);
        }

        private void IncrementReactionResults(IReactingReaction reaction, float molesPerBucket)
        {
            if (!reaction.HasResult()) return;

            var result = reaction.GetResult();

            if (_reactionResults.ContainsKey(result))
            {
                _reactionResults[result] += molesPerBucket;
            }
            else
            {
                _reactionResults[result] = molesPerBucket;
            }
        }

        private ReactionTickContext GetReactionTickContext()
        {
            return new ReactionTickContext();
        }

        private ReactionContext GetReactionContext(Dictionary<MoleculeGroup, List<Molecule>> groups)
        {
            //Note: Get full Mixture composition

            var contextComposition = new Dictionary<Molecule, float>(_mixtureComposition);

            foreach (var (molecule, value) in _solidMolecules)
            {
                if (contextComposition.ContainsKey(molecule))
                {
                    contextComposition[molecule] += value;
                }
                else
                {
                    contextComposition[molecule] = value;
                }
            }

            return new ReactionContext(groups, contextComposition);
        }
    }
}
