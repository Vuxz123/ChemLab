using com.ethnicthv.chemlab.client.api.core.game;
using com.ethnicthv.chemlab.client.core.game.hand;
using com.ethnicthv.chemlab.client.game.reaction;
using com.ethnicthv.chemlab.client.ui;
using UnityEngine;

namespace com.ethnicthv.chemlab.client.game.device
{
    /// <summary>
    /// Shows how the solid on its stage is built.
    /// </summary>
    public class Microscope : MonoBehaviour, IControlPanel, IGauge
    {
        [SerializeField] private ToolSlot stage;

        public string GetReading()
        {
            if (stage.IsFree) return "nothing on the stage";
            return FindSolid() == null ? "the dish is empty" : "ready";
        }

        public string GetOperation(int control)
        {
            return stage.IsFree ? "Put a dish with a solid on it first" : Describe(Dish);
        }

        public void Operate(int control)
        {
            var solid = FindSolid();
            if (solid == null || IsUnknown(Dish)) return;
            UIManager.Instance.CompoundPanelController.SetDisplayedMolecule(solid);
            UIManager.Instance.CompoundPanelController.OpenPanel();
        }

        /// <returns> What can be done with a dish on the stage </returns>
        public static string Describe(ISolidSource dish)
        {
            if (dish?.FindSolid() == null) return "The dish is empty";
            return IsUnknown(dish) ? "Only small crystals, test it to find out what it is" : "Look through";
        }

        //Note: the view names the substance and all its atoms
        private static bool IsUnknown(ISolidSource dish)
        {
            return dish.Secrets is { } contents && EquationMask.Tells(dish.FindSolid(), contents);
        }

        private ISolidSource Dish => stage.IsFree ? null : stage.Tool.GetComponentInChildren<ISolidSource>();

        private engine.molecule.Molecule FindSolid() => Dish?.FindSolid();
    }
}
