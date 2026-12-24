using com.ethnicthv.chemlab.client.core.renderer;
using com.ethnicthv.chemlab.client.ui.compound;
using com.ethnicthv.chemlab.engine.api.molecule.formula;
using UnityEngine;
using UnityEngine.UIElements;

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

        private Transform _cameraBox;
        private Camera _camera;
        private RenderTexture _texture;
        private IFormula _shown;

        public MoleculeView()
        {
            AddToClassList("lab-molecule");
            RegisterCallback<PointerDownEvent>(OnPointerDown);
            RegisterCallback<PointerMoveEvent>(OnPointerMove);
            RegisterCallback<PointerUpEvent>(pointer => this.ReleasePointer(pointer.pointerId));
            RegisterCallback<WheelEvent>(OnWheel);
            RegisterCallback<GeometryChangedEvent>(_ => FitTexture());
            RegisterCallback<DetachFromPanelEvent>(_ => ReleaseTexture());
        }

        /// <param name="cameraBox"> What the camera turns around </param>
        /// <param name="camera"> The camera that sees the molecule </param>
        public void Setup(Transform cameraBox, Camera camera)
        {
            _cameraBox = cameraBox;
            _camera = camera;
            FitTexture();
        }

        // The camera draws exactly as many pixels as the view has, on the same paper
        private void FitTexture()
        {
            var size = Vector2Int.RoundToInt(contentRect.size * scaledPixelsPerPoint);
            if (_camera == null || panel == null || size.x <= 0 || size.y <= 0) return;
            _camera.backgroundColor = resolvedStyle.backgroundColor;
            if (_texture != null && _texture.width == size.x && _texture.height == size.y) return;

            var texture = new RenderTexture(size.x, size.y, 32) { name = "Molecule View" };
            _camera.targetTexture = texture;
            _camera.ResetAspect();
            style.backgroundImage = Background.FromRenderTexture(texture);
            if (_texture != null) ReleaseOld(_texture);
            _texture = texture;
            if (_shown != null) schedule.Execute(() => Frame(_shown)).StartingIn(FrameDelay);
        }

        private void ReleaseTexture()
        {
            if (_texture == null) return;
            if (_camera != null && _camera.targetTexture == _texture) _camera.targetTexture = null;
            style.backgroundImage = StyleKeyword.Null;
            ReleaseOld(_texture);
            _texture = null;
        }

        private static void ReleaseOld(RenderTexture texture)
        {
            texture.Release();
            Object.Destroy(texture);
        }

        public void Show(IFormula formula)
        {
            _shown = formula;
            if (RenderProgram.Instance == null) return;
            RenderProgram.Instance.ClearRenderEntity();
            RenderProgram.Instance.RegisterRenderEntity(formula, Vector3.zero);
            schedule.Execute(() => Frame(formula)).StartingIn(FrameDelay);
        }

        public void ClearMolecule()
        {
            _shown = null;
            RenderProgram.Instance?.ClearRenderEntity();
        }

        /// <summary>
        /// How far the camera turns around the up axis and the right axis, in degrees.
        /// </summary>
        public static Vector2 GetTurn(Vector2 pointerDelta, float speed)
        {
            return pointerDelta * speed;
        }

        private void Frame(IFormula formula)
        {
            if (_shown != formula || _cameraBox == null || !RenderProgram.Instance.HasAnyRenderEntity()) return;
            MoleculeCamera.Frame(_cameraBox, RenderProgram.Instance.GetBound(0));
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
