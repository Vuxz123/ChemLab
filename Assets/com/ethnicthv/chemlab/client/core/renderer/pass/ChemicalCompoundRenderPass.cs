using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

namespace com.ethnicthv.chemlab.client.core.renderer.pass
{
    public class ChemicalCompoundRenderPass : ScriptableRenderPass
    {
        private readonly Material _atomMaterial;
        private readonly Material _bondMaterial;

        private readonly Color _singleBondColor;
        private readonly Color _doubleBondColor;
        private readonly Color _tripleBondColor;

        private readonly Mesh _atomMesh;
        private readonly Mesh _oneBondMesh;
        private readonly Mesh _twoBondMesh;
        private readonly Mesh _threeBondMesh;

        private static readonly int Color1 = Shader.PropertyToID("_Color");
        private static readonly int RenderData = Shader.PropertyToID("UnityInstancing_PerUnitData");

        private Material _singleBondMaterial;
        private Material _doubleBondMaterial;
        private Material _tripleBondMaterial;

        public ChemicalCompoundRenderPass(
            Material atomMaterial, Material bondMaterial,
            Color singleBondColor, Color doubleBondColor, Color tripleBondColor,
            Mesh atomMesh, Mesh oneBondMesh, Mesh twoBondMesh, Mesh threeBondMesh)
        {
            _atomMaterial = atomMaterial;
            _bondMaterial = bondMaterial;
            _singleBondColor = singleBondColor;
            _doubleBondColor = doubleBondColor;
            _tripleBondColor = tripleBondColor;
            _atomMesh = atomMesh;
            _oneBondMesh = oneBondMesh;
            _twoBondMesh = twoBondMesh;
            _threeBondMesh = threeBondMesh;
        }

        private class PassData
        {
            public Matrix4x4[] AtomMatrices;
            public Matrix4x4[] SingleBondMatrices;
            public Matrix4x4[] DoubleBondMatrices;
            public Matrix4x4[] TripleBondMatrices;
            public Matrix4x4[] SharedBondMatrices;
            public ChargeLabelRenderer ChargeLabels;
            public Vector3 CameraPosition;
            public Quaternion CameraRotation;
            public Mesh AtomMesh;
            public Mesh OneBondMesh;
            public Mesh TwoBondMesh;
            public Mesh ThreeBondMesh;
            public Material AtomMaterial;
            public Material SingleBondMaterial;
            public Material DoubleBondMaterial;
            public Material TripleBondMaterial;
            public BufferHandle AtomBuffer;
        }

        public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
        {
            if (RenderProgram.RP == null) return;
            if (_bondMaterial == null || _atomMaterial == null) return;
            if (_atomMesh == null || _oneBondMesh == null || _twoBondMesh == null || _threeBondMesh == null) return;
            if (RenderProgram.RP.GetAtomCount() == 0) return;

            using (var builder = renderGraph
                       .AddRasterRenderPass<PassData>("ChemicalCompoundRenderPass", out var passData))
            {
                RenderProgram.RP.CheckModelMatrix();

                passData.AtomMaterial = _atomMaterial;
                passData.SingleBondMaterial = GetBondMaterial(ref _singleBondMaterial, _singleBondColor);
                passData.DoubleBondMaterial = GetBondMaterial(ref _doubleBondMaterial, _doubleBondColor);
                passData.TripleBondMaterial = GetBondMaterial(ref _tripleBondMaterial, _tripleBondColor);
                passData.AtomMesh = _atomMesh;
                passData.OneBondMesh = _oneBondMesh;
                passData.TwoBondMesh = _twoBondMesh;
                passData.ThreeBondMesh = _threeBondMesh;
                var volumeComponent =
                    VolumeManager.instance.stack.GetComponent<ChemicalCompoundVolume>();

                RenderProgram.RP.SetBondRadius(volumeComponent.bondRadius.value);

                passData.AtomMatrices = RenderProgram.RP.AtomMatrices;
                passData.SingleBondMatrices = RenderProgram.RP.SingleBondMatrices;
                passData.DoubleBondMatrices = RenderProgram.RP.DoubleBondMatrices;
                passData.TripleBondMatrices = RenderProgram.RP.TripleBondMatrices;
                passData.SharedBondMatrices = RenderProgram.RP.SharedBondMatrices;
                passData.ChargeLabels = RenderProgram.RP.ChargeLabels;
                var camera = frameData.Get<UniversalCameraData>().camera.transform;
                passData.CameraPosition = camera.position;
                passData.CameraRotation = camera.rotation;

                builder.AllowPassCulling(false);

                var resourceData = frameData.Get<UniversalResourceData>();

                passData.AtomBuffer = builder.UseBuffer(renderGraph.ImportBuffer(RenderProgram.RP.AtomDataBuffer));

                builder.AllowGlobalStateModification(true);

                builder.SetRenderAttachment(resourceData.activeColorTexture, 0);
                builder.SetRenderAttachmentDepth(resourceData.activeDepthTexture);
                builder.SetRenderFunc((PassData data, RasterGraphContext context) => ExecutePass(data, context));
            }
        }

        private Material GetBondMaterial(ref Material material, Color color)
        {
            if (material != null) return material;

            material = new Material(_bondMaterial) { hideFlags = HideFlags.HideAndDontSave };
            material.SetColor(Color1, color);
            return material;
        }

        public void Dispose()
        {
            CoreUtils.Destroy(_singleBondMaterial);
            CoreUtils.Destroy(_doubleBondMaterial);
            CoreUtils.Destroy(_tripleBondMaterial);
        }

        private static void ExecutePass(PassData data, RasterGraphContext context)
        {
            if (RenderProgram.RP == null) return;

            var cmd = context.cmd;

            data.AtomMaterial.SetConstantBuffer(RenderData, data.AtomBuffer, 0,
                Marshal.SizeOf<AtomRenderData>() * RenderProgram.RP.GetAtomCount());

            cmd.DrawMeshInstanced(data.AtomMesh, 0, data.AtomMaterial, 0, data.AtomMatrices);

            cmd.DrawMeshInstanced(data.OneBondMesh, 0, data.SingleBondMaterial, 0, data.SingleBondMatrices);
            cmd.DrawMeshInstanced(data.TwoBondMesh, 0, data.DoubleBondMaterial, 0, data.DoubleBondMatrices);
            cmd.DrawMeshInstanced(data.ThreeBondMesh, 0, data.TripleBondMaterial, 0, data.TripleBondMatrices);
            cmd.DrawMeshInstanced(data.OneBondMesh, 0, data.DoubleBondMaterial, 0, data.SharedBondMatrices);

            data.ChargeLabels.Draw(cmd, data.CameraPosition, data.CameraRotation);
        }
    }
}