using System;
using System.Collections.Generic;
using com.ethnicthv.chemlab.client.core.renderer;
using com.ethnicthv.chemlab.client.ui.compound;
using com.ethnicthv.chemlab.engine.api.molecule.formula;
using UnityEngine;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace com.ethnicthv.chemlab.client.ui.notebook
{
    /// <summary>
    /// Shows a molecule, which the player turns with the pointer and brings closer with the wheel.
    /// </summary>
    [UxmlElement]
    public partial class MoleculeView : VisualElement
    {
        private const float DegreesPerPixel = 0.5f;
        private const float ZoomSpeed = 1;

        // The program knows the bounds of a molecule only after it was drawn
        private const long FrameDelay = 100;

        private static MoleculeView _owner;

        // All that show a molecule, the last one is seen. The one before gets the camera back
        private static readonly List<MoleculeView> Showing = new();

        private Transform _cameraBox;
        private Camera _camera;
        private RenderTexture _texture;
        private IFormula _shown;

        /// <summary> The molecule was drawn, so its size and its colors are known </summary>
        public event Action Framed;

        public MoleculeView()
        {
            AddToClassList("lab-molecule");
            RegisterCallback<PointerDownEvent>(OnPointerDown);
            RegisterCallback<PointerMoveEvent>(OnPointerMove);
            RegisterCallback<PointerUpEvent>(pointer => this.ReleasePointer(pointer.pointerId));
            RegisterCallback<WheelEvent>(OnWheel);
            RegisterCallback<GeometryChangedEvent>(_ => FitTexture());
            RegisterCallback<AttachToPanelEvent>(_ => OnAttached());
            RegisterCallback<DetachFromPanelEvent>(_ => OnDetached());
        }

        /// <param name="cameraBox"> What the camera turns around </param>
        /// <param name="camera"> The camera that sees the molecule </param>
        public void Setup(Transform cameraBox, Camera camera)
        {
            _cameraBox = cameraBox;
            _camera = camera;
            FitTexture();
        }

        // The picture has exactly as many pixels as the view
        private void FitTexture()
        {
            var size = Vector2Int.RoundToInt(contentRect.size * scaledPixelsPerPoint);
            if (_camera == null || panel == null || size.x <= 0 || size.y <= 0) return;
            if (_texture == null || _texture.width != size.x || _texture.height != size.y)
            {
                var old = _texture;
                _texture = new RenderTexture(size.x, size.y, 32) { name = "Molecule View" };
                style.backgroundImage = Background.FromRenderTexture(_texture);
                if (_owner == this) TakeCamera();
                if (old != null) Delete(old);
            }

            if (_owner == this) TakeCamera();
        }

        // All views share one camera, and the last one that shows a molecule has it
        private void TakeCamera()
        {
            _owner = this;
            if (_camera == null || _texture == null) return;
            var isNew = _camera.targetTexture != _texture;
            _camera.backgroundColor = resolvedStyle.backgroundColor;
            _camera.targetTexture = _texture;
            _camera.enabled = true;
            if (!isNew) return;
            _camera.ResetAspect();
            FrameSoon();
        }

        private void OnAttached()
        {
            //Note: its size is known after the next layout, and may be the old one, which raises no event
            schedule.Execute(() =>
            {
                if (_shown != null && _owner == null) Show(_shown);
                else FitTexture();
            });
        }

        private void OnDetached()
        {
            Showing.Remove(this);
            if (_owner == this)
            {
                _owner = null;
                //Note: without a texture it would draw on the screen
                if (_camera != null)
                {
                    _camera.enabled = false;
                    _camera.targetTexture = null;
                }
            }

            if (_texture == null) return;
            style.backgroundImage = StyleKeyword.Null;
            Delete(_texture);
            _texture = null;
        }

        private static void Delete(RenderTexture texture)
        {
            texture.Release();
            if (Application.isPlaying) Object.Destroy(texture);
            else Object.DestroyImmediate(texture);
        }

        public void Show(IFormula formula)
        {
            //Note: the player may have turned it and come closer
            var isShown = _owner == this && _shown == formula && RenderProgram.Instance != null &&
                          RenderProgram.Instance.HasAnyRenderEntity();
            _shown = formula;
            Showing.Remove(this);
            Showing.Add(this);
            _owner = this;
            FitTexture();
            if (isShown || RenderProgram.Instance == null) return;
            RenderProgram.Instance.ClearRenderEntity();
            RenderProgram.Instance.RegisterRenderEntity(formula, Vector3.zero);
            FrameSoon();
        }

        public void ClearMolecule()
        {
            _shown = null;
            Showing.Remove(this);
            if (_owner != this) return;
            RenderProgram.Instance?.ClearRenderEntity();
            if (Showing.Count > 0) Showing[^1].Show(Showing[^1]._shown);
        }

        /// <summary>
        /// How far the camera turns around the up axis and the right axis, in degrees.
        /// </summary>
        public static Vector2 GetTurn(Vector2 pointerDelta, float speed)
        {
            return pointerDelta * speed;
        }

        private void FrameSoon()
        {
            var formula = _shown;
            if (formula != null) schedule.Execute(() => Frame(formula)).StartingIn(FrameDelay);
        }

        private void Frame(IFormula formula)
        {
            if (_owner != this || _shown != formula || _cameraBox == null) return;
            if (RenderProgram.Instance == null || !RenderProgram.Instance.HasAnyRenderEntity()) return;
            MoleculeCamera.Frame(_cameraBox, RenderProgram.Instance.GetBound(0));
            Framed?.Invoke();
        }

        private void OnPointerDown(PointerDownEvent pointer)
        {
            this.CapturePointer(pointer.pointerId);
            pointer.StopPropagation();
        }

        private void OnPointerMove(PointerMoveEvent pointer)
        {
            if (_cameraBox == null || !this.HasPointerCapture(pointer.pointerId)) return;
            var turn = GetTurn(pointer.deltaPosition, DegreesPerPixel);
            _cameraBox.Rotate(Vector3.up, turn.x);
            _cameraBox.Rotate(Vector3.right, turn.y);
        }

        private void OnWheel(WheelEvent wheel)
        {
            if (_camera != null) MoleculeCamera.Zoom(_camera, -wheel.delta.y * ZoomSpeed);
            wheel.StopPropagation();
        }
    }
}
