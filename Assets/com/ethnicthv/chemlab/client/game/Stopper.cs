using com.ethnicthv.chemlab.client.game.effect;
using UnityEngine;

namespace com.ethnicthv.chemlab.client.game
{
    /// <summary>
    /// The rubber stopper in the mouth of a vessel. It flies away when the pressure is too high.
    /// </summary>
    public class Stopper
    {
        /// <summary> More pressure than this pushes it out if it is not tied down, in atmospheres. Estimated </summary>
        public const float Hold = 0.7f;

        // Of the radius of the mouth
        private const float Width = 1.05f;
        private const float Height = 1.4f;

        private const float FlightSpeed = 16;
        private const float FlightSeconds = 4;

        // It trembles from this part of what it can hold
        private const float TremblePart = 0.6f;
        private const float Tremble = 0.03f;

        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly Color Rubber = new(0.42f, 0.22f, 0.17f);

        private readonly Vessel _vessel;
        private GameObject _body;

        public bool IsTied { get; set; }

        public Stopper(Vessel vessel)
        {
            _vessel = vessel;
        }

        public void PutOn()
        {
            if (_body == null) _body = Create();
        }

        public void TakeOff()
        {
            IsTied = false;
            if (_body != null) Object.Destroy(_body);
            _body = null;
        }

        /// <param name="overpressure"> In atmospheres </param>
        /// <param name="most"> What it, or the glass, can hold </param>
        public void Show(float overpressure, float most)
        {
            if (_body == null) return;
            var part = Mathf.InverseLerp(TremblePart, 1, overpressure / most);
            _body.transform.localPosition = Vector3.up * _vessel.Shape.Top + Tremble * part * Random.insideUnitSphere;
        }

        public void FlyAway()
        {
            IsTied = false;
            if (_body == null) return;
            var body = _body;
            _body = null;
            LabSound.Play(EffectAssets.Instance.pop, body.transform.position);
            body.transform.SetParent(null);
            var flight = body.AddComponent<Rigidbody>();
            flight.linearVelocity = FlightSpeed * _vessel.transform.up + 2 * Random.insideUnitSphere;
            flight.angularVelocity = 10 * Random.insideUnitSphere;
            Object.Destroy(body, FlightSeconds);
        }

        private GameObject Create()
        {
            var body = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            body.name = "Stopper";
            //Note: the player still points at the glass
            Object.DestroyImmediate(body.GetComponent<Collider>());
            body.layer = _vessel.gameObject.layer;
            body.transform.SetParent(_vessel.transform, false);
            body.transform.localPosition = Vector3.up * _vessel.Shape.Top;
            var radius = _vessel.MouthRadius;
            //Note: the cylinder of Unity is one wide and two high
            body.transform.localScale = new Vector3(2 * Width * radius, Height * radius / 2, 2 * Width * radius);
            var renderer = body.GetComponent<Renderer>();
            renderer.sharedMaterial = _vessel.TubeMaterial;
            var color = new MaterialPropertyBlock();
            color.SetColor(BaseColor, Rubber);
            renderer.SetPropertyBlock(color);
            return body;
        }
    }
}
