using UnityEngine;

namespace RealDrive
{
    [RequireComponent(typeof(CarController))]
    public sealed class WaypointDriver : MonoBehaviour
    {
        public Transform[] waypoints;
        [Min(3f)] public float reachDistance = 13f;
        [Min(0.1f)] public float steeringSensitivity = 2.35f;
        [Min(30f)] public float targetSpeedKmh = 155f;
        [Range(0.1f, 1f)] public float cruiseThrottle = 0.84f;
        [Range(0.1f, 1f)] public float cornerSpeedFactor = 0.56f;
        [Range(-4f, 4f)] public float laneOffset = 0f;
        [Range(0, 4)] public int lookAheadWaypoints = 2;
        CarController car;
        int index;

        void Awake()
        {
            car = GetComponent<CarController>();
            car.usePlayerInput = false;
        }

        void FixedUpdate()
        {
            if (waypoints == null || waypoints.Length == 0)
            {
                car.SetAIThrottle(0f);
                car.SetAISteering(0f);
                return;
            }

            int attempts = 0;
            while (attempts < waypoints.Length && waypoints[index] == null)
            {
                index = (index + 1) % waypoints.Length;
                attempts++;
            }
            if (waypoints[index] == null) { car.SetAIThrottle(0f); return; }

            Transform target = waypoints[index];
            Transform future = waypoints[(index + Mathf.Max(1, lookAheadWaypoints)) % waypoints.Length];
            Vector3 tangent = (future.position - target.position).normalized;
            Vector3 side = Vector3.Cross(Vector3.up, tangent).normalized;
            Vector3 aimPoint = future.position + side * laneOffset;
            Vector3 local = transform.InverseTransformPoint(aimPoint);
            float lookDistance = Mathf.Max(7f, Mathf.Abs(local.z));
            float steer = Mathf.Clamp((local.x / lookDistance) * steeringSensitivity, -1f, 1f);
            car.SetAISteering(steer);

            float cornerFactor = Mathf.Lerp(1f, cornerSpeedFactor, Mathf.Pow(Mathf.Abs(steer), .8f));
            float desiredSpeed = targetSpeedKmh * cornerFactor;
            float error = desiredSpeed - car.SpeedKmh;
            car.SetAIThrottle(error > 14f ? cruiseThrottle : (error > 2f ? .32f : .04f));
            car.SetAIBrake(error < -10f);

            if (Vector3.Distance(transform.position, target.position) <= reachDistance)
                index = (index + 1) % waypoints.Length;
        }
    }
}
