using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace com.ethnicthv.chemlab.client.game.effect
{
    /// <summary>
    /// Draws an outline around a thing for as long as it is asked to in every frame. The thing itself is not changed.
    /// </summary>
    public sealed class Highlight : IDisposable
    {
        private static readonly int WidthProperty = Shader.PropertyToID("_Width");
        private static readonly int BitProperty = Shader.PropertyToID("_Bit");
        private static readonly int DepthTestProperty = Shader.PropertyToID("_DepthTest");

        private readonly Material _mask;
        private readonly Material _outline;
        private readonly List<(MeshFilter Filter, MeshRenderer Renderer)> _parts = new();
        private Transform _target;

        /// <param name="bit"> Of the stencil buffer. Two highlights with the same one do not cover each other. </param>
        /// <param name="isSeenThroughWalls"> Whether nothing can hide the outline </param>
        /// <param name="isSolid"> Whether there is something at this place, so that its hidden sides are left out </param>
        public Highlight(int bit, bool isSeenThroughWalls, bool isSolid = true)
        {
            _mask = Create(EffectAssets.Instance.highlightMask, bit, isSeenThroughWalls || isSolid);
            _outline = Create(EffectAssets.Instance.highlightOutline, bit, isSeenThroughWalls);
        }

        private static Material Create(Material source, int bit, bool isAlwaysDrawn)
        {
            var material = new Material(source) { hideFlags = HideFlags.HideAndDontSave };
            material.SetInteger(BitProperty, bit);
            material.SetInteger(DepthTestProperty, (int)(isAlwaysDrawn ? CompareFunction.Always : CompareFunction.LessEqual));
            return material;
        }

        /// <param name="color"> Of the outline </param>
        /// <param name="width"> Of the outline, in pixels of a screen that is 1080 pixels high </param>
        /// <param name="fill"> How strong the thing itself is tinted, from 0 to 1 </param>
        public void SetStyle(Color color, float width, float fill)
        {
            _outline.color = color;
            _outline.SetFloat(WidthProperty, width);
            color.a *= fill;
            _mask.color = color;
        }

        public void Draw(Transform target)
        {
            Draw(target, Matrix4x4.identity);
        }

        /// <param name="target"> What is drawn </param>
        /// <param name="move"> From where it is to where it is drawn </param>
        public void Draw(Transform target, Matrix4x4 move)
        {
            if (target == null) return;
            if (target != _target) FindParts(target);
            foreach (var (filter, renderer) in _parts)
            {
                if (filter == null || renderer == null || !renderer.enabled || !renderer.gameObject.activeInHierarchy) continue;
                var mesh = OutlineMesh.Get(filter.sharedMesh);
                var matrix = move * filter.transform.localToWorldMatrix;
                Graphics.RenderMesh(new RenderParams(_mask), mesh, 0, matrix);
                Graphics.RenderMesh(new RenderParams(_outline), mesh, 0, matrix);
            }
        }

        private void FindParts(Transform target)
        {
            _target = target;
            _parts.Clear();
            foreach (var renderer in target.GetComponentsInChildren<MeshRenderer>(true))
                if (IsShape(renderer, out var filter)) _parts.Add((filter, renderer));
        }

        //Note: texts and liquids change their meshes, and are inside of the outline anyway
        public static bool IsShape(MeshRenderer renderer, out MeshFilter filter)
        {
            if (!renderer.TryGetComponent(out filter) || filter.sharedMesh == null || renderer.isPartOfStaticBatch) return false;
            if (renderer.TryGetComponent<TMPro.TMP_Text>(out _)) return false;
            var vessel = renderer.GetComponentInParent<Vessel>(true);
            return vessel == null || !vessel.IsContent(filter);
        }

        public void Dispose()
        {
            Object.Destroy(_mask);
            Object.Destroy(_outline);
        }
    }
}
