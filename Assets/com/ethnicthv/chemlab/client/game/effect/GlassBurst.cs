using UnityEngine;

namespace com.ethnicthv.chemlab.client.game.effect
{
    /// <summary>
    /// The splinters and drops of a vessel that breaks.
    /// </summary>
    public static class GlassBurst
    {
        private const int Splinters = 70;
        private const int Drops = 90;
        private const float Seconds = 1.6f;

        // Fifteen units are one meter
        private const float Gravity = 6;

        // Of an explosion
        private const int Clouds = 22;
        private const float CloudSeconds = 2.4f;
        private const float BangPitch = 0.45f;
        private const float FlashBrightness = 60;
        private const float FlashRange = 45;
        private const float ShakeStrength = 0.9f;

        private static readonly Color Mist = new(1, 1, 1, 0.16f);
        private static readonly Color FlashColor = new(1, 0.93f, 0.8f);

        private static Mesh _splinter;

        /// <param name="glass"> The material of the splinters </param>
        /// <param name="room"> Where the vessel was, in the world </param>
        /// <param name="liquid"> Its color, clear if it was empty </param>
        /// <param name="strength"> 1 for a vessel that falls down, more for an explosion </param>
        public static void Show(Material glass, Bounds room, Color liquid, float strength)
        {
            LabSound.Play(EffectAssets.Instance.glass, room.center, 1);
            if (!Application.isPlaying) return;
            if (strength > 1) Explode(room);
            var splinters = Emit("Splinters", glass, room, Color.white, Splinters, 0.5f, 5 * strength);
            splinters.renderMode = ParticleSystemRenderMode.Mesh;
            splinters.mesh = _splinter = _splinter != null ? _splinter : CreateSplinter();
            if (liquid.a <= 0) return;
            liquid.a = Mathf.Max(liquid.a, 0.6f);
            Emit("Drops", EffectAssets.Instance.cloud, room, liquid, Drops, 0.25f, 4 * strength);
        }

        //Note: only an effect, it breaks nothing and hurts nobody
        private static void Explode(Bounds room)
        {
            var bang = LabSound.Create(new GameObject("Bang"), EffectAssets.Instance.pop);
            bang.transform.position = room.center;
            bang.pitch = BangPitch;
            bang.Play();
            Object.Destroy(bang.gameObject, bang.clip.length / BangPitch + 0.1f);

            var flash = new GameObject("Flash").AddComponent<Flash>();
            flash.transform.position = room.center;
            flash.Setup(FlashColor, FlashBrightness, FlashRange);

            Emit("Mist", EffectAssets.Instance.cloud, room, Mist, Clouds, 4.5f, 2.2f, -0.03f, CloudSeconds, true);
            ViewShake.Add(room.center, ShakeStrength);
        }

        private static ParticleSystemRenderer Emit(string name, Material material, Bounds room, Color color, int count,
            float size, float speed, float gravity = Gravity, float seconds = Seconds, bool isFading = false)
        {
            var particles = new GameObject(name).AddComponent<ParticleSystem>();
            particles.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
            particles.transform.position = room.center;
            var main = particles.main;
            main.loop = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = seconds;
            main.gravityModifier = gravity;
            main.maxParticles = count;
            if (isFading) Fade(particles);
            var renderer = particles.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            for (var i = 0; i < count; i++)
            {
                var direction = Random.onUnitSphere;
                particles.Emit(new ParticleSystem.EmitParams
                {
                    position = room.center + Vector3.Scale(direction, room.extents),
                    velocity = Random.Range(0.4f, 1.6f) * speed * (direction + 0.6f * Vector3.up),
                    startSize = Random.Range(0.4f, 1f) * size,
                    startColor = color,
                    rotation3D = 360 * new Vector3(Random.value, Random.value, Random.value),
                    angularVelocity3D = 500 * Random.insideUnitSphere
                }, 1);
            }

            Object.Destroy(particles.gameObject, seconds + 0.2f);
            return renderer;
        }

        private static void Fade(ParticleSystem particles)
        {
            var fade = new Gradient();
            fade.SetKeys(new[] { new GradientColorKey(Color.white, 0) }, new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(0, 1) });
            var color = particles.colorOverLifetime;
            color.enabled = true;
            color.color = fade;
            var size = particles.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.EaseInOut(0, 0.35f, 1, 1));
            //Note: the air stops the mist soon
            var limit = particles.limitVelocityOverLifetime;
            limit.enabled = true;
            limit.limit = 0.5f;
            limit.dampen = 0.12f;
        }

        //Note: a triangle with two sides
        private static Mesh CreateSplinter()
        {
            var mesh = new Mesh
            {
                name = "Splinter",
                vertices = new Vector3[] { new(-0.4f, -0.5f), new(0.3f, -0.3f), new(0, 0.6f), new(-0.4f, -0.5f), new(0.3f, -0.3f), new(0, 0.6f) },
                triangles = new[] { 0, 2, 1, 3, 4, 5 }
            };
            mesh.RecalculateNormals();
            return mesh;
        }
    }
}
