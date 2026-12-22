using System.Collections.Generic;
using com.ethnicthv.chemlab.engine.molecule;
using TMPro;
using UnityEngine;

namespace com.ethnicthv.chemlab.client.ui.menu
{
    /// <summary>
    /// Draws the equation of a reaction: the reactants, the products and the catalysts.
    /// </summary>
    public class ReactionDisplay
    {
        private readonly GameObject _compoundNamePrefab;
        private readonly GameObject _plusPrefab;
        private readonly Transform _reactantContainer;
        private readonly Transform _productContainer;
        private readonly Transform _catalystContainer;
        private readonly GameObject _catalystMainObject;

        public ReactionDisplay(GameObject compoundNamePrefab, GameObject plusPrefab, Transform reactantContainer,
            Transform productContainer, Transform catalystContainer, GameObject catalystMainObject)
        {
            _compoundNamePrefab = compoundNamePrefab;
            _plusPrefab = plusPrefab;
            _reactantContainer = reactantContainer;
            _productContainer = productContainer;
            _catalystContainer = catalystContainer;
            _catalystMainObject = catalystMainObject;
        }

        public void Show(IReadOnlyList<(Molecule molecule, int ratio)> reactants,
            IReadOnlyList<(Molecule molecule, int ratio)> products, IReadOnlyList<Molecule> catalysts)
        {
            ShowSide(_reactantContainer, reactants);
            ShowSide(_productContainer, products);

            Clear(_catalystContainer);
            _catalystMainObject.SetActive(catalysts.Count > 0);
            foreach (var catalyst in catalysts)
            {
                AddCompound(_catalystContainer, catalyst, 1);
            }
        }

        private void ShowSide(Transform container, IReadOnlyList<(Molecule molecule, int ratio)> compounds)
        {
            Clear(container);
            for (var i = 0; i < compounds.Count; i++)
            {
                if (i > 0) Object.Instantiate(_plusPrefab, container).SetActive(true);
                AddCompound(container, compounds[i].molecule, compounds[i].ratio);
            }
        }

        private void AddCompound(Transform container, Molecule molecule, int ratio)
        {
            var compoundName = Object.Instantiate(_compoundNamePrefab, container);
            compoundName.transform.GetChild(0).GetComponent<TextMeshProUGUI>().text =
                (ratio != 1 ? ratio + " " : "") + molecule.GetSerlializedMolecularFormula(true, true);
            compoundName.SetActive(true);
        }

        private static void Clear(Transform container)
        {
            foreach (Transform child in container)
            {
                Object.Destroy(child.gameObject);
            }
        }
    }
}
