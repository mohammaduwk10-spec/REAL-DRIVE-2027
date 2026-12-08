using UnityEngine;

namespace RealDrive
{
    /// <summary>
    /// Lightweight collider-free ping-pong motion for distant background transport.
    /// Intended for trains and aircraft taxiing in generated regional environments.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class AmbientVehicleMotion : MonoBehaviour
    {
        [Tooltip("World-space direction of travel.")]
        public Vector3 worldDirection = Vector3.forward;
        [Min(0f)] public float travelDistance = 20f;
        [Min(0f)] public float speed = 2f;
        public float phaseOffset;

        Vector3 startPosition;
        Vector3 direction;

        void Start()
        {
            startPosition = transform.position;
            direction = worldDirection.sqrMagnitude > 0.0001f
                ? worldDirection.normalized
                : transform.forward;
        }

        void Update()
        {
            if (travelDistance <= 0f || speed <= 0f) return;
            float offset = Mathf.PingPong(Time.time * speed + phaseOffset, travelDistance)
                           - travelDistance * 0.5f;
            transform.position = startPosition + direction * offset;
        }
    }
}
