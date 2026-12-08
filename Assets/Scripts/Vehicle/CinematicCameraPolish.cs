using UnityEngine;

namespace RealDrive
{
    /// <summary>Lightweight speed, nitro and steering camera polish designed for mobile.</summary>
    [DefaultExecutionOrder(120)]
    [DisallowMultipleComponent]
    public sealed class CinematicCameraPolish : MonoBehaviour
    {
        public CarController target;
        [Range(0f, 8f)] public float nitroFovBoost = 3.2f;
        [Range(0f, .08f)] public float roadVibration = .012f;
        [Range(0f, .15f)] public float impactShake = .055f;
        Camera cam;
        SimpleFollowCamera follow;
        Vector3 previousVelocity;
        float impactPulse;
        float seed;

        void Awake()
        {
            cam = GetComponent<Camera>();
            follow = GetComponent<SimpleFollowCamera>();
            if (target == null && follow != null && follow.target != null)
                target = follow.target.GetComponent<CarController>();
            seed = Random.Range(1f, 900f);
        }

        void LateUpdate()
        {
            if (target == null || cam == null) return;
            Rigidbody body = target.GetComponent<Rigidbody>();
            Vector3 velocity = body != null ? body.velocity : target.transform.forward * (target.SpeedKmh / 3.6f);
            Vector3 acceleration = (velocity - previousVelocity) / Mathf.Max(.001f, Time.deltaTime);
            previousVelocity = velocity;
            float speed = target.NormalizedSpeed;

            if (acceleration.magnitude > 28f) impactPulse = Mathf.Max(impactPulse, Mathf.Clamp01(acceleration.magnitude / 95f));
            impactPulse = Mathf.MoveTowards(impactPulse, 0f, Time.deltaTime * 1.8f);

            float nitro = target.IsNitroActive ? nitroFovBoost : 0f;
            float desiredFov = (follow != null ? follow.baseFov + speed * follow.speedFovBoost : 62f) + nitro;
            cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, desiredFov, 1f - Mathf.Exp(-5f * Time.deltaTime));

            float vibration = roadVibration * speed + impactShake * impactPulse;
            Vector3 shake = new Vector3(
                (Mathf.PerlinNoise(seed, Time.time * 22f) - .5f) * vibration,
                (Mathf.PerlinNoise(seed + 13f, Time.time * 27f) - .5f) * vibration,
                0f);
            transform.position += shake;
        }
    }
}
