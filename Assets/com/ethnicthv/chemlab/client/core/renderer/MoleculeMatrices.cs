using System;
using System.Collections.Generic;
using System.Linq;
using com.ethnicthv.chemlab.client.model;
using com.ethnicthv.chemlab.client.model.bond;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;

namespace com.ethnicthv.chemlab.client.core.renderer
{
    /// <summary>
    /// The matrices of the displayed atoms and bonds, kept until the molecule or the bond radius changes.
    /// </summary>
    public class MoleculeMatrices
    {
        private float _bondRadius = float.NaN;

        public Matrix4x4[] Atoms { get; private set; } = Array.Empty<Matrix4x4>();
        public Matrix4x4[] SingleBonds { get; private set; } = Array.Empty<Matrix4x4>();
        public Matrix4x4[] DoubleBonds { get; private set; } = Array.Empty<Matrix4x4>();
        public Matrix4x4[] TripleBonds { get; private set; } = Array.Empty<Matrix4x4>();
        public Matrix4x4[] SharedBonds { get; private set; } = Array.Empty<Matrix4x4>();

        public void BuildAtoms(IReadOnlyList<GenericAtomModel> atoms)
        {
            Atoms = Build(atoms, atom => atom.GetTransform());
        }

        /// <summary>
        /// The bonds must be built again, even with the same radius.
        /// </summary>
        public void InvalidateBonds()
        {
            _bondRadius = float.NaN;
        }

        public void BuildBonds(RenderProcessor processor, float bondRadius)
        {
            if (_bondRadius == bondRadius) return;
            _bondRadius = bondRadius;

            SingleBonds = Build(processor.SingleBonds, bond => bond.GetTransform(bondRadius));
            DoubleBonds = Build(processor.DoubleBonds, bond => bond.GetTransform(bondRadius));
            TripleBonds = Build(processor.TripleBonds, bond => bond.GetTransform(bondRadius));
            SharedBonds = Build(processor.SharedBonds.SelectMany(bond => bond.GetTransforms(bondRadius)).ToList(),
                part => part);
        }

        private static Matrix4x4[] Build<T>(IReadOnlyList<T> models, Func<T, ModelTransform> getTransform)
        {
            if (models.Count == 0) return Array.Empty<Matrix4x4>();

            using var transforms = new NativeArray<ModelTransform>(models.Count, Allocator.TempJob);
            using var matrices = new NativeArray<float4x4>(models.Count, Allocator.TempJob);
            var writer = transforms;
            for (var i = 0; i < models.Count; i++)
            {
                writer[i] = getTransform(models[i]);
            }

            new BuildMatricesJob { Transforms = transforms, Matrices = matrices }.Run(models.Count);
            return matrices.Reinterpret<Matrix4x4>().ToArray();
        }
    }
}
