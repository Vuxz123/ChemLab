using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;

namespace com.ethnicthv.chemlab.client.core.renderer
{
    /// <summary>
    /// Draws the charges next to their atoms, always facing the camera and where nothing else is in the way.
    /// </summary>
    public class ChargeLabelRenderer : IDisposable
    {
        // The space around the middle of a text, for a sign with a number
        public const float TextRadius = 0.5f;

        // The usual place of a charge is the upper right, then the other corners before the sides
        private static readonly float[] Angles = { 45, 135, -45, -135, 90, 0, 180, -90 };
        private static readonly float[] Distances = { TextRadius + 0.05f, TextRadius + 0.45f };

        // A label stays at its place while it has this much space, so that it does not go back and forth
        private const float SpaceToStay = 0.3f;

        // How much of the way to a new place is left after a second is e^-Speed
        private const float Speed = 8;

        private static readonly int DepthTest = Shader.PropertyToID("unity_GUIZTestMode");

        private readonly Dictionary<string, Mesh> _meshes = new();
        private readonly List<(Vector3 Position, float Radius, Mesh Mesh)> _labels = new();
        private readonly List<LabelPlace> _places = new();
        private readonly List<(Vector3 Position, float Radius)> _atoms = new();
        private readonly List<(Vector3 Start, Vector3 End)> _bonds = new();
        private Material _material;

        public void Build(RenderProcessor processor)
        {
            _labels.Clear();
            _places.Clear();
            _atoms.Clear();
            _bonds.Clear();
            if (processor.ChargeLabels.Count == 0) return;

            _bonds.AddRange(processor.BondLines);
            foreach (var models in processor.Atoms.Values)
            {
                foreach (var model in models) _atoms.Add((model.Position, model.Radius));
            }

            foreach (var label in processor.ChargeLabels)
            {
                if (!_meshes.TryGetValue(label.Text, out var mesh))
                {
                    mesh = ChargeLabelMesh.Create(label.Text, TMP_Settings.defaultFontAsset);
                    _meshes.Add(label.Text, mesh);
                }

                _labels.Add((label.Atom.Position, label.Atom.Radius, mesh));
                _places.Add(new LabelPlace());
            }

            if (_material != null) return;

            _material = new Material(TMP_Settings.defaultFontAsset.material) { hideFlags = HideFlags.HideAndDontSave };
            //Note: when there is no free place, it is drawn over the atoms
            _material.SetFloat(DepthTest, (float)CompareFunction.Always);
        }

        public void Draw(RasterCommandBuffer cmd, Vector3 cameraPosition, Quaternion cameraRotation)
        {
            for (var i = 0; i < _labels.Count; i++)
            {
                cmd.DrawMesh(_labels[i].Mesh, GetMatrix(i, cameraPosition, cameraRotation, Time.unscaledDeltaTime), _material, 0, 0);
            }
        }

        /// <param name="label"> The index of the label </param>
        /// <param name="cameraPosition"> Where it is seen from </param>
        /// <param name="cameraRotation"> The label has the same one </param>
        /// <param name="seconds"> Since the last time. A new label is at its place at once </param>
        public Matrix4x4 GetMatrix(int label, Vector3 cameraPosition, Quaternion cameraRotation, float seconds = 0)
        {
            var (position, radius, _) = _labels[label];
            var place = _places[label];
            var view = new View(cameraPosition, cameraRotation, position);
            if (!place.IsKnown)
            {
                place.Target = place.Current = FindPlace(radius, view);
                place.IsKnown = true;
            }
            else
            {
                if (GetSpace(place.Target, view) < SpaceToStay) place.Target = FindPlace(radius, view);
                place.Current = Vector2.Lerp(place.Target, place.Current, Mathf.Exp(-Speed * seconds));
            }

            return Matrix4x4.TRS(position + cameraRotation * place.Current, cameraRotation, Vector3.one);
        }

        private Vector2 FindPlace(float radius, View view)
        {
            Vector2 best = default;
            var bestSpace = float.NegativeInfinity;
            foreach (var distance in Distances)
            {
                foreach (var angle in Angles)
                {
                    var offset = (radius + distance) *
                                 new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad));
                    var space = GetSpace(offset, view);
                    if (space <= bestSpace) continue;

                    best = offset;
                    bestSpace = space;
                    if (space >= TextRadius) return best;
                }
            }

            return best;
        }

        /// <summary>
        /// How far the nearest atom or bond is from this place, as the camera sees it.
        /// </summary>
        private float GetSpace(Vector2 place, View view)
        {
            var space = float.PositiveInfinity;
            foreach (var (position, radius) in _atoms)
            {
                space = Mathf.Min(space, Vector2.Distance(place, view.Project(position)) - radius);
            }

            foreach (var (start, end) in _bonds)
            {
                var from = view.Project(start);
                var line = view.Project(end) - from;
                var along = Mathf.Clamp01(Vector2.Dot(place - from, line) / Mathf.Max(line.sqrMagnitude, 0.0001f));
                space = Mathf.Min(space, Vector2.Distance(place, from + along * line));
            }

            return space;
        }

        private class LabelPlace
        {
            public bool IsKnown;
            public Vector2 Current;
            public Vector2 Target;
        }

        public void Dispose()
        {
            foreach (var mesh in _meshes.Values) CoreUtils.Destroy(mesh);
            _meshes.Clear();
            _labels.Clear();
            CoreUtils.Destroy(_material);
        }

        /// <summary>
        /// Where the camera sees a point, measured from a center and at its distance.
        /// </summary>
        private readonly struct View
        {
            private readonly Vector3 _camera;
            private readonly Quaternion _toCamera;
            private readonly Vector3 _center;

            public View(Vector3 camera, Quaternion rotation, Vector3 center)
            {
                _camera = camera;
                _toCamera = Quaternion.Inverse(rotation);
                _center = _toCamera * (center - camera);
            }

            public Vector2 Project(Vector3 point)
            {
                var seen = _toCamera * (point - _camera);
                return (Vector2)seen * (_center.z / Mathf.Max(seen.z, 0.1f)) - (Vector2)_center;
            }
        }
    }
}
