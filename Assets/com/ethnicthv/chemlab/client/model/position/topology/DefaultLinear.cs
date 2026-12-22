using UnityEngine;

namespace com.ethnicthv.chemlab.client.model.position.topology
{
    public class DefaultLinear
    {
        private Vector3[] _4BranchDirections;
        
        public DefaultLinear()
        {
            _4BranchDirections = new Vector3[4];
            
            var v0 = new Vector3(1, 1, 1);
            var v1 = new Vector3(-1, 1, -1);
            var v2 = new Vector3(-1, -1, 1);
            var v3 = new Vector3(1, -1, -1);
            
            v0.Normalize();
            v1.Normalize();
            v2.Normalize();
            v3.Normalize();
            
            _4BranchDirections[0] = v0;
            _4BranchDirections[1] = v1;
            _4BranchDirections[2] = v2;
            _4BranchDirections[3] = v3;
        }
        
        /// <param name="inDirection"> The direction from the parent </param>
        /// <param name="angle"> The angle between a branch and the next one </param>
        /// <param name="branchIndex"> 0 goes back to the parent </param>
        public Vector3 GetBentPosition(Vector3 inDirection, float angle, int branchIndex)
        {
            var axis = Vector3.Cross(Vector3.up, inDirection);
            if (axis == Vector3.zero)
            {
                axis = Vector3.Cross(Vector3.right, inDirection);
            }

            return Quaternion.AngleAxis(180f + angle * branchIndex, axis) * inDirection;
        }

        public Vector3 GetNextPriorityPosition(Vector3 inDirection, int maxBranch, int branchIndex)
        {
            switch (maxBranch)
            {
                case 1:
                    return inDirection;
                case < 4:
                {
                    //Note: the first branch goes back to the parent, the others are spread evenly from there
                    var angle = 360f / maxBranch;
                    
                    return GetBentPosition(inDirection, angle, branchIndex);
                }
                case 4 :
                {
                    var rotation = Quaternion.FromToRotation(-_4BranchDirections[0], inDirection);
                    return rotation * _4BranchDirections[branchIndex];
                }
                default:
                    return Vector3.one + inDirection;
            }
        }
    }
}