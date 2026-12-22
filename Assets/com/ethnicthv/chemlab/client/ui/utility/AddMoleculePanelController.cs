using com.ethnicthv.chemlab.client.api.core.game;
using com.ethnicthv.chemlab.client.api.ui.utility;
using com.ethnicthv.chemlab.client.game;
using com.ethnicthv.chemlab.client.game.plugin;
using com.ethnicthv.chemlab.engine.molecule;
using UnityEngine;

namespace com.ethnicthv.chemlab.client.ui.utility
{
    public class AddMoleculePanelController : UtilityPanelController, IAddMoleculePanelController
    {
        private Molecule _molecule;
        
        [SerializeField] private Transform bottleContainer;
        
        [SerializeField] private Transform itemContainer;
        [SerializeField] private AddMoleculeItemController itemPrefab;
        
        public override void ClosePanel()
        {
            base.ClosePanel();

            //Note: reset the target container
            _molecule = null;
        }

        public void SetupPanel(Molecule molecule)
        {
            _molecule = molecule;
            
            foreach (Transform child in itemContainer)
            {
                Destroy(child.gameObject);
            }

            if (_molecule == null) return;

            if (_molecule.IsSolid())
            {
                foreach (var solidHolder in bottleContainer.GetComponentsInChildren<SolidHolderBehaviour>())
                {
                    if (solidHolder.IsSolidEmpty()) AddItem(solidHolder, null, solidHolder);
                }
            }
            else
            {
                foreach (var bottle in bottleContainer.GetComponentsInChildren<BottleBehaviour>())
                {
                    if (bottle.IsEmpty()) AddItem(bottle, bottle, null);
                }
            }
        }

        private void AddItem(IPluggable container, IMixtureContainer mixtureContainer, ISolidContainer solidContainer)
        {
            if (!container.TryGetPlugin(out NamePlugin plugin)) return;

            var item = Instantiate(itemPrefab, itemContainer);
            item.Set(_molecule, plugin.GetName(), mixtureContainer, solidContainer);
            item.gameObject.SetActive(true);
        }
    }
}
