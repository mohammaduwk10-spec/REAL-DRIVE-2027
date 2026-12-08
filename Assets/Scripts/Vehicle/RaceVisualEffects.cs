using UnityEngine;

namespace RealDrive
{
    /// <summary>Low-cost procedural race effects; particle counts stay modest for Android.</summary>
    public sealed class RaceVisualEffects : MonoBehaviour
    {
        public CarController car;
        public Transform exhaustPoint;
        public Light nitroGlow;
        ParticleSystem skidSmoke;
        ParticleSystem nitroFlame;
        TrailRenderer[] skidTrails = new TrailRenderer[2];

        void Awake()
        {
            if (car == null) car = GetComponent<CarController>();
            skidSmoke = CreateParticles("Rear Tire Smoke", new Color(0.72f, 0.76f, 0.8f, 0.38f), 22, 0.65f);
            nitroFlame = CreateParticles("Nitro Exhaust Flame", new Color(0.2f, 0.65f, 1f, 0.85f), 18, 0.32f);
            if (nitroGlow == null)
            {
                GameObject glow = new GameObject("Nitro Glow");
                glow.transform.SetParent(transform, false);
                glow.transform.localPosition = new Vector3(0f, 0.48f, -2.15f);
                nitroGlow = glow.AddComponent<Light>();
                nitroGlow.type = LightType.Point;
                nitroGlow.color = new Color(0.15f, 0.55f, 1f);
                nitroGlow.range = 3.2f;
                nitroGlow.intensity = 0f;
            }
            if (exhaustPoint == null)
            {
                GameObject exhaust = new GameObject("Exhaust FX Point");
                exhaust.transform.SetParent(transform, false);
                exhaust.transform.localPosition = new Vector3(0f, 0.45f, -2.2f);
                exhaustPoint = exhaust.transform;
            }
            skidSmoke.transform.localPosition = new Vector3(0f, 0.25f, -1.15f);
            nitroFlame.transform.SetParent(exhaustPoint, false);
            nitroFlame.transform.localPosition = Vector3.zero;
            if (car != null && car.wheelMeshes != null && car.wheelMeshes.Length >= 4)
            {
                for (int i = 0; i < 2; i++)
                {
                    Transform wheel = car.wheelMeshes[i + 2];
                    if (wheel == null) continue;
                    TrailRenderer trail = wheel.gameObject.AddComponent<TrailRenderer>();
                    trail.time = 2.2f;
                    trail.startWidth = .13f;
                    trail.endWidth = .025f;
                    trail.minVertexDistance = .18f;
                    trail.emitting = false;
                    trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    Shader trailShader = Shader.Find("Sprites/Default");
                    if (trailShader != null) trail.material = new Material(trailShader);
                    else trail.enabled = false;
                    trail.startColor = new Color(.08f, .085f, .09f, .45f);
                    trail.endColor = new Color(.08f, .085f, .09f, 0f);
                    skidTrails[i] = trail;
                }
            }
        }

        void OnDestroy()
        {
            for (int i = 0; i < skidTrails.Length; i++)
            {
                if (skidTrails[i] == null) continue;
                Material runtimeMaterial = skidTrails[i].sharedMaterial;
                if (runtimeMaterial != null) Destroy(runtimeMaterial);
            }
        }

        void Update()
        {
            if (car == null) return;
            float slip = 0f;
            if (car.wheels != null && car.wheels.Length >= 4)
            {
                for (int i = 2; i < 4; i++)
                {
                    WheelHit hit;
                    if (car.wheels[i] != null && car.wheels[i].GetGroundHit(out hit))
                        slip = Mathf.Max(slip, Mathf.Abs(hit.sidewaysSlip));
                }
            }

            bool sliding = car.SpeedKmh > 38f && slip > .28f;
            var smokeEmission = skidSmoke.emission;
            smokeEmission.rateOverTime = sliding ? Mathf.Clamp((slip - 0.18f) * 26f, 0f, 18f) : 0f;
            for (int i = 0; i < skidTrails.Length; i++)
                if (skidTrails[i] != null) skidTrails[i].emitting = sliding;
            var flameEmission = nitroFlame.emission;
            flameEmission.rateOverTime = car.IsNitroActive ? 26f : 0f;
            nitroGlow.intensity = Mathf.Lerp(nitroGlow.intensity, car.IsNitroActive ? 3.4f : 0f, 1f - Mathf.Exp(-12f * Time.deltaTime));
        }

        ParticleSystem CreateParticles(string objectName, Color tint, int particles, float lifetime)
        {
            GameObject obj = new GameObject(objectName);
            obj.transform.SetParent(transform, false);
            var ps = obj.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.startLifetime = lifetime;
            main.startSpeed = objectName.Contains("Smoke") ? 1.1f : 4.5f;
            main.startSize = objectName.Contains("Smoke") ? 0.65f : 0.22f;
            main.startColor = tint;
            main.maxParticles = particles;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = ps.emission;
            emission.rateOverTime = 0f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 18f;
            shape.radius = 0.16f;
            var color = ps.colorOverLifetime;
            color.enabled = true;
            Gradient gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(tint, 0f), new GradientColorKey(new Color(tint.r, tint.g, tint.b), 1f) },
                new[] { new GradientAlphaKey(tint.a, 0f), new GradientAlphaKey(0f, 1f) });
            color.color = gradient;
            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new AnimationCurve(new Keyframe(0f, 0.5f), new Keyframe(1f, 1.7f));
            ps.Play();
            return ps;
        }
    }
}
