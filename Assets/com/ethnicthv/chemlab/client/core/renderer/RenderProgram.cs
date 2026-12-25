using System.Collections.Generic;
using System.Runtime.InteropServices;
using com.ethnicthv.chemlab.client.api.core;
using com.ethnicthv.chemlab.client.api.core.render;
using com.ethnicthv.chemlab.client.model;
using com.ethnicthv.chemlab.engine.api.element;
using com.ethnicthv.chemlab.engine.api.molecule.formula;
using Unity.Collections;
using Unity.Mathematics;
using UnityEngine;

namespace com.ethnicthv.chemlab.client.core.renderer
{
    public struct AtomRenderData
    {
        public float4 Color;
    }
    
    [ExecuteInEditMode]
    public class RenderProgram : MonoBehaviour, IRenderProgram
    {
        // <-- program properties -->
        public static IRenderProgram Instance { get; private set; }
        public static RenderProgram RP { get; private set; }

        private readonly RenderProcessor _renderProcessor = new();
        private readonly AtomColorAssigner _colorAssigner = new();
        
        private NativeArray<AtomRenderData> _atomRenderData;
        private GraphicsBuffer _atomRenderDataBuffer;
        // <-- end of program properties -->

        private readonly MoleculeMatrices _matrices = new();
        private readonly ChargeLabelRenderer _chargeLabels = new();

        // <-- state -->
        private bool _isDirty;
        // <-- end of state -->
        
        // <-- shader properties -->
        private static readonly int Color = Shader.PropertyToID("_AtomColor");
        // <-- end of shader properties -->

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                RP = this;
                if (Application.isPlaying) DontDestroyOnLoad(gameObject);
            }
            else
            {
                Destroy(gameObject);
            }
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
                RP = this;
            }
            
            _atomRenderData.Dispose();
            _atomRenderDataBuffer?.Dispose();
            _chargeLabels.Dispose();
        }
        
        public bool HasAnyRenderEntity()
        {
            return _renderProcessor.HasAnyRenderEntity();
        }
        
        public (Vector3, Vector3) GetBound(int index)
        {
            return _renderProcessor.GetBound(index);
        }
        
        public void ClearRenderEntity()
        {
            _renderProcessor.Clear();
            _isDirty = true;
        }

        public void UnregisterRenderEntity(IFormula formula)
        {
            _renderProcessor.RemoveFormula(formula);
            _isDirty = true;
        }

        public void RegisterRenderEntity(IFormula formula, Vector3 offset)
        {
            _renderProcessor.AddFormula(formula, offset);
            _isDirty = true;
        }
        
        public int GetAtomCount()
        {
            return _renderProcessor.GetAtomCount();
        }
        
        public IReadOnlyDictionary<Element,Color> GetElementColors()
        {
            return _colorAssigner.GetElementColors();
        }

        public Matrix4x4[] AtomMatrices => _matrices.Atoms;
        public Matrix4x4[] SingleBondMatrices => _matrices.SingleBonds;
        public Matrix4x4[] DoubleBondMatrices => _matrices.DoubleBonds;
        public Matrix4x4[] TripleBondMatrices => _matrices.TripleBonds;
        public Matrix4x4[] SharedBondMatrices => _matrices.SharedBonds;
        public ChargeLabelRenderer ChargeLabels => _chargeLabels;
        public GraphicsBuffer AtomDataBuffer => _atomRenderDataBuffer;

        public void SetBondRadius(float bondRadius)
        {
            _matrices.BuildBonds(_renderProcessor, bondRadius);
        }

        public void CheckModelMatrix()
        {
            if (!_isDirty) return;
            // Note: Dispose the previous atom render data
            _atomRenderData.Dispose();
            _atomRenderDataBuffer?.Dispose();

            // Note: Refresh the render processor
            _renderProcessor.Refresh();
            _renderProcessor.Recalculate();
            _colorAssigner.Clear();
            _atomRenderData = new NativeArray<AtomRenderData>(_renderProcessor.GetAtomCount(), Allocator.Persistent);
            _atomRenderDataBuffer = _atomRenderData.Length != 0 ? new GraphicsBuffer(GraphicsBuffer.Target.Constant, _atomRenderData.Length, Marshal.SizeOf<AtomRenderData>()) : null;
            BuildAtoms();
            _matrices.InvalidateBonds();
            _chargeLabels.Build(_renderProcessor);
            _isDirty = false;
        }

        private void BuildAtoms()
        {
            var atoms = new List<GenericAtomModel>(_renderProcessor.GetAtomCount());
            foreach (var (element, elementAtoms) in _renderProcessor.Atoms)
            {
                //Note: a buffer is not converted, as the property of a material is
                var color = _colorAssigner.GetColorForElement(element).linear;
                foreach (var atom in elementAtoms)
                {
                    _atomRenderData[atoms.Count] = new AtomRenderData
                    {
                        Color = new float4(color.r, color.g, color.b, color.a)
                    };
                    atoms.Add(atom);
                }
            }

            _matrices.BuildAtoms(atoms);
            _atomRenderDataBuffer?.SetData(_atomRenderData);
        }
    }
}
