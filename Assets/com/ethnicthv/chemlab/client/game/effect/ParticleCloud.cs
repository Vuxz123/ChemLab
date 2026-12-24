using UnityEngine;
using UnityEngine.Rendering;

namespace com.ethnicthv.chemlab.client.game.effect
{
    /// <summary>
    /// Small round things that move together: bubbles, flakes or smoke. It is only made when there is something to see.
    /// </summary>
    public class ParticleCloud
    {
        private readonly Transform _owner;
        private readonly string _name;
        private readonly Material _material;
        private readonly int _order;
        private readonly bool _isInRoom;
        private readonly float _growth;
        private readonly float _fadePart;
        private ParticleSystem _particles;

        /// <param name="owner"> What it belongs to </param>
        /// <param name="name"> The name in the scene </param>
        /// <param name="material"> How one of them looks </param>
        /// <param name="order"> Which of the transparent parts of the tool are behind it </param>
        /// <param name="isInRoom"> Whether they stay where they are when the owner moves </param>
        /// <param name="growth"> How much larger they are in the end </param>
        /// <param name="fadePart"> Of their life, at the start and at the end </param>
        public ParticleCloud(Transform owner, string name, Material material, int order, bool isInRoom,
            float growth = 1, float fadePart = 0.2f)
        {
            _owner = owner;
            _name = name;
            _material = material;
            _order = order;
            _isInRoom = isInRoom;
            _growth = growth;
            _fadePart = fadePart;
        }

        /// <param name="room"> Where they start, seen from the owner </param>
        /// <param name="velocity"> In units per second, seen from the owner or the room </param>
        /// <param name="spread"> How much the velocity of each one differs </param>
        /// <param name="lifetime"> In seconds </param>
        /// <param name="size"> The size of the largest </param>
        /// <param name="rate"> How many there are each second </param>
        public void Show(Bounds room, Vector3 velocity, float spread, float lifetime, float size, float rate, Color color)
        {
            if (rate <= 0)
            {
                Hide();
                return;
            }

            if (_particles == null) _particles = Create();
            var main = _particles.main;
            main.startLifetime = lifetime;
            main.startSize = new ParticleSystem.MinMaxCurve(0.45f * size, size);
            main.startColor = color;
            var shape = _particles.shape;
            shape.position = room.center;
            shape.scale = Vector3.Max(room.size, 0.001f * Vector3.one);
            var movement = _particles.velocityOverLifetime;
            movement.x = new ParticleSystem.MinMaxCurve(velocity.x - spread, velocity.x + spread);
            movement.y = new ParticleSystem.MinMaxCurve(velocity.y, velocity.y);
            movement.z = new ParticleSystem.MinMaxCurve(velocity.z - spread, velocity.z + spread);
            var emission = _particles.emission;
            emission.rateOverTime = rate;
            if (!_particles.isEmitting) _particles.Play();
        }

        /// <summary> No new ones appear </summary>
        public void Hide()
        {
            if (_particles != null && _particles.isEmitting)
                _particles.Stop(false, ParticleSystemStopBehavior.StopEmitting);
        }

        private ParticleSystem Create()
        {
            var particles = new GameObject(_name).AddComponent<ParticleSystem>();
            particles.transform.SetParent(_owner, false);
            particles.gameObject.layer = _owner.gameObject.layer;
            particles.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = particles.main;
            main.startSpeed = 0;
            main.maxParticles = 400;
            main.simulationSpace = _isInRoom ? ParticleSystemSimulationSpace.World : ParticleSystemSimulationSpace.Local;
            var shape = particles.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            var movement = particles.velocityOverLifetime;
            movement.enabled = true;
            movement.space = main.simulationSpace;

            var fade = new Gradient();
            fade.SetKeys(new[] { new GradientColorKey(Color.white, 0) }, new[]
            {
                new GradientAlphaKey(0, 0), new GradientAlphaKey(1, _fadePart), new GradientAlphaKey(1, 1 - _fadePart),
                new GradientAlphaKey(0, 1)
            });
            var color = particles.colorOverLifetime;
            color.enabled = true;
            color.color = fade;
            var size = particles.sizeOverLifetime;
            size.enabled = _growth > 1;
            size.size = new ParticleSystem.MinMaxCurve(_growth, AnimationCurve.Linear(0, 1 / _growth, 1, 1));

            var renderer = particles.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = _material;
            renderer.sortingOrder = _order;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            return particles;
        }
    }
}
