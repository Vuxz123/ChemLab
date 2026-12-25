using _VuTH.Common.Log;
using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.chemlab.client.ui.notebook;
using com.ethnicthv.chemlab.engine.molecule;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace com.ethnicthv.chemlab.client.ui.menu.newreaction
{
    public class NewReactionController : MonoBehaviour
    {
        [Header("Main")] [SerializeField] private TMP_InputField idInput;

        [Header("Properties")] [SerializeField]
        private TMP_InputField preexponentialFactorInputField;

        [SerializeField] private TMP_InputField activationEnergyInputField;
        [SerializeField] private TMP_InputField enthalpyInputField;
        [SerializeField] private TMP_InputField standardHalfCellPotentialInputField;
        [SerializeField] private Toggle isReversibleToggle;

        [Header("View Control")] [SerializeField]
        private GameObject mainView;
        [SerializeField] private GameObject reactantEditorView;
        [SerializeField] private GameObject productEditorView;
        [SerializeField] private GameObject catalystEditorView;
        private int _curViewIndex;
        
        [Header("Main View")]
        [SerializeField]
        private GameObject compoundNamePrefab;

        [SerializeField] private GameObject plusPrefab;
        [SerializeField] private Transform leftReactantContainer;
        [SerializeField] private Transform rightProductContainer;
        [SerializeField] private Transform catalystContainer;
        [SerializeField] private GameObject catalystMainObject;

        [Header("Reactant Editor")] [SerializeField]
        private Transform reactantContainer;

        [SerializeField] private ReactantItemController reactantPrefab;
        [SerializeField] private List<ReactantItemController> reactants;
        [SerializeField] private ToggleGroup reactantToggleGroup;

        [Header("Product Editor")] [SerializeField]
        private Transform productContainer;

        [SerializeField] private ProductItemController productPrefab;
        [SerializeField] private List<ProductItemController> products;
        [SerializeField] private ToggleGroup productToggleGroup;

        [Header("Catalyst Editor")] [SerializeField]
        private Transform catalystItemContainer;

        [SerializeField] private CatalystItemController catalystPrefab;
        [SerializeField] private List<CatalystItemController> catalysts;
        [SerializeField] private ToggleGroup catalystToggleGroup;

        private ReactionDisplay _display;

        private void Awake()
        {
            OpenView(0);
        }

        private void SetupReactionDisplay()
        {
            _display ??= new ReactionDisplay(compoundNamePrefab, plusPrefab, leftReactantContainer,
                rightProductContainer, catalystContainer, catalystMainObject);
            _display.Show(
                reactants.Select(item => item.GetReactant()).Select(r => (Molecule.GetMolecule(r.id), r.ratio)).ToList(),
                products.Select(item => item.GetProduct()).Select(p => (Molecule.GetMolecule(p.id), p.ratio)).ToList(),
                catalysts.Select(item => Molecule.GetMolecule(item.GetCatalyst().id)).ToList());
        }

        private void OpenView(int viewIndex)
        {
            if (viewIndex == _curViewIndex) return;
            _curViewIndex = viewIndex;
            mainView.SetActive(viewIndex == 0);
            reactantEditorView.SetActive(viewIndex == 1);
            productEditorView.SetActive(viewIndex == 2);
            catalystEditorView.SetActive(viewIndex == 3);
            
            if (viewIndex == 0)
            {
                SetupReactionDisplay();
            }
        }

        public void OpenReactantEditor()
        {
            if (_curViewIndex != 0) return;
            OpenView(1);
        }

        public void AddReactant()
        {
            AddItem(reactantPrefab, reactantContainer, reactants);
        }

        public void RemoveReactant()
        {
            RemoveSelectedItem(reactantToggleGroup, reactants);
        }

        public void SubmitReactant()
        {
            if (reactants.All(item => item.IsValid())) OpenView(0);
        }

        public void OpenProductEditor()
        {
            if (_curViewIndex != 0) return;
            OpenView(2);
        }

        public void AddProduct()
        {
            AddItem(productPrefab, productContainer, products);
        }

        public void RemoveProduct()
        {
            RemoveSelectedItem(productToggleGroup, products);
        }

        public void SubmitProduct()
        {
            if (products.All(item => item.IsValid())) OpenView(0);
        }

        public void OpenCatalystEditor()
        {
            if (_curViewIndex != 0) return;
            OpenView(3);
        }

        public void AddCatalyst()
        {
            AddItem(catalystPrefab, catalystItemContainer, catalysts);
        }

        public void RemoveCatalyst()
        {
            RemoveSelectedItem(catalystToggleGroup, catalysts);
        }

        public void SubmitCatalyst()
        {
            if (catalysts.All(item => item.IsValid())) OpenView(0);
        }

        private static void AddItem<T>(T prefab, Transform container, ICollection<T> items) where T : Component
        {
            var item = Instantiate(prefab, container);
            item.gameObject.SetActive(true);
            items.Add(item);
        }

        private static void RemoveSelectedItem<T>(ToggleGroup toggleGroup, ICollection<T> items) where T : Component
        {
            if (!toggleGroup.AnyTogglesOn()) return;
            var selectedToggle = toggleGroup.GetFirstActiveToggle();
            items.Remove(selectedToggle.GetComponent<T>());
            Destroy(selectedToggle.gameObject);
        }

        private static void ClearItems<T>(ICollection<T> items) where T : Component
        {
            foreach (var item in items)
            {
                Destroy(item.gameObject);
            }

            items.Clear();
        }

        private static ReactionForm.Part Write(string id, int ratio, int order)
        {
            return new ReactionForm.Part { Compound = id, Ratio = ratio.ToString(), Order = order.ToString() };
        }

        private ReactionForm ReadForm()
        {
            return new ReactionForm
            {
                Id = idInput.text,
                Reactants = reactants.Select(item => item.GetReactant()).Select(part => Write(part.id, part.ratio, part.order)).ToList(),
                Products = products.Select(item => item.GetProduct()).Select(part => Write(part.id, part.ratio, 1)).ToList(),
                Catalysts = catalysts.Select(item => item.GetCatalyst()).Select(part => Write(part.id, 1, part.order)).ToList(),
                PreexponentialFactor = preexponentialFactorInputField.text,
                ActivationEnergy = activationEnergyInputField.text,
                EnthalpyChange = enthalpyInputField.text,
                StandardHalfCellPotential = standardHalfCellPotentialInputField.text,
                IsReversible = isReversibleToggle.isOn
            };
        }

        public void CreateReaction()
        {
            if (_curViewIndex != 0) return;
            if (!ReadForm().TryCreate(id => (Molecule.GetMolecule(id), null), out _, out var errors))
            {
                this.Log(string.Join(", ", errors.Values));
                return;
            }

            ResetForm();
        }

        private void ResetForm()
        {
            idInput.text = "";
            preexponentialFactorInputField.text = "";
            activationEnergyInputField.text = "";
            standardHalfCellPotentialInputField.text = "";
            enthalpyInputField.text = "";
            isReversibleToggle.isOn = false;

            ClearItems(reactants);
            ClearItems(products);
            ClearItems(catalysts);

            SetupReactionDisplay();
        }
    }
}
