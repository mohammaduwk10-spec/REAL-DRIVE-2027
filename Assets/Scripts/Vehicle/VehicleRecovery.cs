using UnityEngine;

namespace RealDrive
{
    /// <summary>Stores safe driving poses and provides manual/automatic vehicle recovery.</summary>
    [RequireComponent(typeof(Rigidbody))]
    public sealed class VehicleRecovery : MonoBehaviour
    {
        public float autoRecoverDelay = 2.4f;
        public float upsideDownAngle = 78f;

        Rigidbody body;
        CarController car;
        Vector3 safePosition;
        Quaternion safeRotation;
        float unsafeTimer;
        float sampleTimer;

        void Awake()
        {
            body = GetComponent<Rigidbody>();
            car = GetComponent<CarController>();
            safePosition = transform.position;
            safeRotation = transform.rotation;
        }

        void FixedUpdate()
        {
            if (body == null) return;
            // Recover immediately if the vehicle falls below the playable world.
            if (transform.position.y < -5f)
            {
                Recover();
                return;
            }
            sampleTimer += Time.fixedDeltaTime;
            bool upright = Vector3.Angle(transform.up, Vector3.up) < 35f;
            bool grounded = false;
            if (car != null && car.wheels != null)
                for (int i = 0; i < car.wheels.Length; i++)
                    if (car.wheels[i] != null && car.wheels[i].isGrounded) grounded = true;

            if (upright && grounded && body.velocity.magnitude < 42f && transform.position.y > -2f && sampleTimer >= .45f)
            {
                safePosition = transform.position;
                safeRotation = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
                sampleTimer = 0f;
            }

            bool upsideDown = Vector3.Angle(transform.up, Vector3.up) > upsideDownAngle;
            unsafeTimer = upsideDown ? unsafeTimer + Time.fixedDeltaTime : Mathf.Max(0f, unsafeTimer - Time.fixedDeltaTime * 2f);
            if (unsafeTimer >= autoRecoverDelay) Recover();
        }

        public void Recover()
        {
            if (body == null) return;
            Vector3 position = safePosition;
            position.y = Mathf.Max(position.y, 0f) + 1.35f;
            transform.SetPositionAndRotation(position, safeRotation);
            body.velocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            body.Sleep();
            unsafeTimer = 0f;
            sampleTimer = 0f;
        }
    }
}
