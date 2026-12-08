using UnityEngine;

namespace RealDrive
{
    public sealed class SimpleFollowCamera : MonoBehaviour
    {
        public Transform target;
        public Vector3 offset = new Vector3(0f, 4.6f, -8.8f);
        [Min(0.1f)] public float smooth = 5.5f;
        [Min(0f)] public float lookAhead = 6f;
        [Range(45f, 90f)] public float baseFov = 62f;
        [Range(0f, 20f)] public float speedFovBoost = 9f;
        [Range(0f, 8f)] public float cornerLean = 2.2f;
        [Range(0f, 0.12f)] public float speedShake = 0.035f;
        [Range(0f, 2f)] public float accelerationFov = 0.65f;
        float shakeSeed;
        CarController car;

        void Start()
        {
            shakeSeed = Random.Range(0f, 1000f);
            if (target != null) car = target.GetComponent<CarController>();
            Camera cam = GetComponent<Camera>();
            if (cam != null) cam.fieldOfView = baseFov;
        }

        void LateUpdate()
        {
            if (target == null) return;
            Vector3 desired = target.TransformPoint(offset);
            float blend = 1f - Mathf.Exp(-smooth * Time.deltaTime);
            transform.position = Vector3.Lerp(transform.position, desired, blend);
            if (car != null && speedShake > 0f)
            {
                float shake = speedShake * car.NormalizedSpeed;
                Vector3 vibration = new Vector3(
                    (Mathf.PerlinNoise(shakeSeed, Time.time * 17f) - 0.5f) * shake,
                    (Mathf.PerlinNoise(shakeSeed + 5f, Time.time * 19f) - 0.5f) * shake,
                    0f);
                transform.position += vibration;
            }

            Vector3 focus = target.position + target.forward * lookAhead + Vector3.up * 1.05f;
            Vector3 direction = focus - transform.position;
            Quaternion desiredRotation = direction.sqrMagnitude > 0.001f
                ? Quaternion.LookRotation(direction, Vector3.up) : transform.rotation;

            Camera cam = GetComponent<Camera>();
            if (cam != null && car != null)
            {
                cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, baseFov + car.NormalizedSpeed * speedFovBoost + car.EngineLoad * accelerationFov, blend);
                TouchInput input = TouchInput.Instance;
                float steer = input != null ? input.Steering : 0f;
                desiredRotation *= Quaternion.Euler(0f, 0f, -steer * cornerLean * car.NormalizedSpeed);
            }
            transform.rotation = Quaternion.Slerp(transform.rotation, desiredRotation, blend);
        }
    }
}
