using com.ethnicthv.chemlab.client.api.core.game;
using com.ethnicthv.chemlab.client.core.game.hand;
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
            if (stage.IsFree) return "Put a dish with a solid on it first";
            return FindSolid() == null ? "The dish is empty" : "Look through";
        }

        public void Operate(int control)
        {
            var solid = FindSolid();
            if (solid == null) return;
            UIManager.Instance.CompoundPanelController.SetDisplayedMolecule(solid);
            UIManager.Instance.CompoundPanelController.OpenPanel();
        }

        private engine.molecule.Molecule FindSolid()
        {
            return stage.IsFree ? null : stage.Tool.GetComponentInChildren<ISolidSource>()?.FindSolid();
        }
    }
}
