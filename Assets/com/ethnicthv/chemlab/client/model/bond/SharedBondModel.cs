using System.Collections.Generic;
using com.ethnicthv.chemlab.client.core.renderer;
using UnityEngine;

namespace com.ethnicthv.chemlab.client.model.bond
{
    /// <summary>
    /// A full line next to a dashed one. All of its parts are drawn with the mesh of a single bond.
    /// </summary>
    public class SharedBondModel
    {
        private const float DashLength = 0.16f;
        private const float DashDistance = 0.32f;

        // As far from the middle as the lines of a double bond, compared to the radius
        private const float LineOffset = 0.75f;

        private readonly Vector3 _position;
        private readonly Quaternion _rotation;
        private readonly float _length;

        public SharedBondModel(Vector3 position, Quaternion rotation, float length)
        {
            _position = position;
            _rotation = rotation;
            _length = length;
        }

        public IEnumerable<ModelTransform> GetTransforms(float radius)
        {
            yield return GetPart(-LineOffset * radius, 0, _length, radius);

            for (var start = (DashDistance - DashLength) / 2; start + DashLength <= _length; start += DashDistance)
            {
                yield return GetPart(LineOffset * radius, start, DashLength, radius);
            }
        }

        private ModelTransform GetPart(float side, float start, float length, float radius)
        {
            return new ModelTransform
            {
                Position = _position + _rotation * new Vector3(side, start, 0),
                Rotation = _rotation,
                Scale = new Vector3(radius, length, radius)
            };
        }
    }
}
