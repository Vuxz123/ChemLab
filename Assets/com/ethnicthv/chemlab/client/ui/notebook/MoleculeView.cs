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
        private IFormula _shown;

        public MoleculeView()
        {
            AddToClassList("lab-molecule");
            RegisterCallback<PointerDownEvent>(OnPointerDown);
            RegisterCallback<PointerMoveEvent>(OnPointerMove);
            RegisterCallback<PointerUpEvent>(pointer => this.ReleasePointer(pointer.pointerId));
            RegisterCallback<WheelEvent>(OnWheel);
        }

        /// <param name="cameraBox"> What the camera turns around </param>
        /// <param name="camera"> The camera that sees the molecule </param>
        /// <param name="texture"> What the camera draws on </param>
        public void Setup(Transform cameraBox, Camera camera, RenderTexture texture)
        {
            _cameraBox = cameraBox;
            _camera = camera;
            style.backgroundImage = Background.FromRenderTexture(texture);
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
