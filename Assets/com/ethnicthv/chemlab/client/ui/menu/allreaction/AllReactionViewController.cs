using System.Linq;
using com.ethnicthv.chemlab.engine.api.reaction;
using TMPro;
using UnityEngine;

namespace com.ethnicthv.chemlab.client.ui.menu.allreaction
{
    public class AllReactionViewController : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI nameText;

        [Header("Reaction Display")] [SerializeField]
        private GameObject compoundNamePrefab;

        [SerializeField] private GameObject plusPrefab;
        [SerializeField] private Transform leftReactantContainer;
        [SerializeField] private Transform rightProductContainer;
        [SerializeField] private Transform catalystContainer;
        [SerializeField] private GameObject catalystMainObject;

        private ReactionDisplay _display;

        public void SetupView(IReactingReaction reaction)
        {
            nameText.text = GetReactionName(reaction);

            var reactants = reaction.GetReactants();
            var products = reaction.GetProducts();
            var catalysts = reaction.GetOrders().Keys
                .Where(molecule => !reactants.Contains(molecule) && !products.Contains(molecule))
                .ToList();

            _display ??= new ReactionDisplay(compoundNamePrefab, plusPrefab, leftReactantContainer,
                rightProductContainer, catalystContainer, catalystMainObject);
            _display.Show(
                reactants.Select(molecule => (molecule, reaction.GetReactantMolarRatio(molecule))).ToList(),
                products.Select(molecule => (molecule, reaction.GetProductMolarRatio(molecule))).ToList(),
                catalysts);
        }

        private static string GetReactionName(IReactingReaction reaction)
        {
            return reaction.GetId()
                .Replace('_', ' ')
                .Replace('.', ' ')
                .Split(' ')
                .Aggregate("", 
                    (current, s) => current + s[0].ToString().ToUpper() + s[1..] + ' ');
        }
    }
}
