using UnityEngine;
using com.ethnicthv.chemlab.client.model.position.topology;
using com.ethnicthv.chemlab.client.model.position.topology.rings;
using com.ethnicthv.chemlab.engine.api.atom;
using com.ethnicthv.chemlab.engine.api.molecule.formula;

namespace com.ethnicthv.chemlab.client.model.position
{
    public class PositionCalculator
    {
        private readonly DefaultLinear _linear = new();
        
        public Vector3 GetCurrentPosition(IFormula formula, Atom currentAtom, GenericAtomModel previousAtomModel)
        {
            var prevAtomData = formula.CheckAtomData(previousAtomModel.GetAtom());
            
            var inDirection = Vector3.right;
            if (previousAtomModel.ParentAtom != null)
            {
                inDirection = previousAtomModel.GetPosition() - previousAtomModel.ParentAtom.GetPosition();
            }
            
            inDirection.Normalize();
            
            if (prevAtomData.InRing)
            {
                return RingTopology.GetDirection(formula, previousAtomModel.GetAtom(), currentAtom);
            }

            var parentAtom = previousAtomModel.ParentAtom?.GetAtom();
            var branchIndex = GetBranchIndex(currentAtom, parentAtom, prevAtomData);
            var maxBranch = prevAtomData.Neighbors.Count;

            //Note: apply rotation of the parent atom to the final position
            return previousAtomModel.GetRotation() * _linear.GetNextPriorityPosition(inDirection, maxBranch, branchIndex);
        }
        
        /// <summary>
        /// The index 0 points back to the parent, so the parent always takes it.
        /// </summary>
        private static int GetBranchIndex(Atom atom, Atom parentAtom, FormulaAtomData prevAtomData)
        {
            var index = parentAtom == null ? 0 : 1;
            foreach (var neighbor in prevAtomData.Neighbors)
            {
                if (neighbor == atom) return index;
                if (neighbor != parentAtom) index++;
            }

            throw new System.Exception("Branch index not found");
        }
    }
}