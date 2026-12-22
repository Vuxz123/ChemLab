using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;

namespace com.ethnicthv.chemlab.client.core.renderer
{
    public struct ModelTransform
    {
        public float3 Position;
        public quaternion Rotation;
        public float3 Scale;
    }

    /// <summary>
    /// Turns the transforms of atoms or bonds into the matrices used to draw them.
    /// </summary>
    [BurstCompile]
    public struct BuildMatricesJob : IJobFor
    {
        [ReadOnly] public NativeArray<ModelTransform> Transforms;
        [WriteOnly] public NativeArray<float4x4> Matrices;

        public void Execute(int index)
        {
            var transform = Transforms[index];
            Matrices[index] = float4x4.TRS(transform.Position, transform.Rotation, transform.Scale);
        }
    }
}
