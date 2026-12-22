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
        public bool IsAtEquilibrium()
        {
            return _equilibrium;
        }

        public void DisturbEquilibrium()
        {
            _equilibrium = false;
        }

        private void AddToGroup(MoleculeGroup getGroup, Molecule molecule)
        {
            if (!_moleculeGroups.ContainsKey(getGroup)) _moleculeGroups.Add(getGroup, new List<Molecule>());
            _moleculeGroups[getGroup].Add(molecule);
        }

        private float CalculateReactionRate(IReactingReaction reaction, ReactionContext context)
        {
            var rate = reaction.GetRateConstant(_temperature) / TicksPerSecond;
            foreach (var molecule in reaction.GetOrders().Keys)
            {
                rate *= (float)Math.Pow(GetMoles(molecule), reaction.GetOrders()[molecule]);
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
            foreach (var molecule in _newMolecules)
            {
                GroupDetectingProgram.Instance.CheckMolecule(molecule, out var groups);

                foreach (var group in groups)
                {
                    AddToGroup(group, molecule);
                }
            }

            _newMolecules.Clear();
            _possibleReaction.Clear();
            var newPossibleReactions = new CustomList<IReactingReaction>();

            //Note: Add Dynamic Reaction
            ReactionProgram.Instance.CheckForReaction(GetReactionContext(), in newPossibleReactions);

            //Note: Add Static Reaction
            //Note: a Reaction is listed by each of its reactants, so keep only one of each
            foreach (var reaction in _mixtureComposition.Keys.SelectMany(possibleReactant =>
                         possibleReactant.GetReactantReactions()).Distinct())
            {
                newPossibleReactions.Push(reaction);
            }

            foreach (var possibleReaction in newPossibleReactions.GetList())
            {
                if (possibleReaction.GetOrders().Keys
                    .Any(necessaryReactantOrCatalyst => GetMoles(necessaryReactantOrCatalyst) == 0))
                    continue; // Skip Reactions which require a reactant or catalyst which is not present
                _possibleReaction.AddLast(possibleReaction);
            }

            UpdateNextBoilingPoints();
        }

        private void RunReactions()
        {
            var context = GetReactionContext();
            _equilibrium = true; // Start by assuming we have reached equilibrium

            Dictionary<Molecule, float> oldContents = new(_mixtureComposition);

            Dictionary<IReactingReaction, float> reactionRates = new(); // Rates of all Reactions
            List<IReactingReaction>
                orderedReactions = new(); // A list of Reactions in the order of their current rate, fastest first

            foreach (var possibleReaction in _possibleReaction)
            {
                if (possibleReaction.GetSolidReactantsAndCatalysts().Any(
                        necessaryReactantOrCatalyst => GetMoles(necessaryReactantOrCatalyst) <= 0))
                    continue; // Check all Reactions have the necessary Item catalysts

                reactionRates[possibleReaction] =
                    CalculateReactionRate(possibleReaction, context); // Calculate the Reaction data for this sub-tick
                orderedReactions.Add(
                    possibleReaction); // Add the Reaction to the rate-ordered list, which is currently not sorted
            }

            orderedReactions.Sort((a, b) =>
                reactionRates[b].CompareTo(reactionRates[a])); // Sort the Reactions by their rate, fastest first

            // Note: Do Reaction
            foreach (var r in orderedReactions)
            {
                // Go through each Reaction, fastest first
                var molesOfReaction =
                    reactionRates
                        [r]; // We are reacting over one tick, so moles of Reaction that take place in this time = rate of Reaction in M per sub-tick

                foreach (var reactant in r.GetReactants())
                {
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

            // Check now if we have actually reached equilibrium or if that was a false assumption at the start
            foreach (var molecule in oldContents.Keys)
            {
                if (!Mathf.Approximately(oldContents[molecule], GetMoles(molecule)))
                {
                    // If there's something that has changed concentration noticeably in this tick...
                    _equilibrium = false; // ...we cannot have reached equilibrium
                    break;
                }
            }
        }

        private void DoReaction(IReactingReaction reaction, float molesPerLiter)
        {
            foreach (var reactant in reaction.GetReactants())
            {
                AddMoles(reactant, -(molesPerLiter * reaction.GetReactantMolarRatio(reactant)),
                    out _);
            }

            foreach (var product in reaction.GetProducts())
            {
                AddMoles(product, molesPerLiter * reaction.GetProductMolarRatio(product),
                    out _);
            }

            Heat(-reaction.GetEnthalpyChange() * 1000.0F * molesPerLiter);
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

        private ReactionContext GetReactionContext()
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

            return new ReactionContext(_moleculeGroups, contextComposition);
        }
    }
}
