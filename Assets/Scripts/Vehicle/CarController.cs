using UnityEngine;

namespace RealDrive
{
    [RequireComponent(typeof(Rigidbody))]
    public sealed class CarController : MonoBehaviour
    {
        [Header("Wheel order: front-left, front-right, rear-left, rear-right")]
        public WheelCollider[] wheels = new WheelCollider[4];
        public Transform[] wheelMeshes = new Transform[4];

        [Header("Vehicle setup")]
        [Min(700f)] public float motorTorque = 2450f;
        [Min(1500f)] public float brakeTorque = 6800f;
        [Range(12f, 42f)] public float maxSteerAngle = 31f;
        [Min(40f)] public float maxSpeedKmh = 225f;
        [Range(0f, 1f)] public float steeringReductionAtSpeed = 0.58f;
        [Range(0f, 4f)] public float downforce = 1.8f;
        [Header("Mobile handling assist")]
        [Range(1f, 12f)] public float steeringResponse = 7.5f;
        [Range(0f, 1f)] public float tractionControl = 0.42f;
        [Range(0f, 1f)] public float antiRollStrength = 0.32f;
        [Range(0f, 1f)] public float lateralGripAssist = 0.18f;
        [Header("Nitro boost")]
        [Min(0f)] public float nitroForce = 1850f;
        [Range(1f, 2f)] public float nitroTorqueMultiplier = 1.42f;
        [Min(1f)] public float nitroDrainPerSecond = 24f;
        [Min(0f)] public float nitroRechargePerSecond = 8f;
        [Range(0.1f, 1f)] public float aiThrottle = 0.75f;
        public bool usePlayerInput = true;

        [Header("Optional licensed audio clips")]
        public AudioSource engineSource;
        public AudioClip engineClip;
        public AudioSource skidSource;
        public AudioClip skidClip;
        [Range(0.5f, 1.5f)] public float engineIdlePitch = 0.72f;
        [Range(1.2f, 3f)] public float engineRedlinePitch = 2.15f;

        Rigidbody body;
        float throttle;
        float steering;
        bool braking;
        float engineLoad;
        int gear = 1;
        float nitroCharge = 100f;
        bool nitroActive;
        float appliedSteering;
        float appliedBrake;
        bool aiBrake;
        bool raceEnabled = true;
        float baseMotorTorque, baseMaxSpeed, baseGripAssist, baseTractionControl, baseNitroForce, baseNitroDrain, baseSteerAngle;
        float damageLevel;

        public float SpeedKmh => body == null ? 0f : body.velocity.magnitude * 3.6f;
        public float EngineLoad => engineLoad;
        public int Gear => gear;
        public float NormalizedSpeed => Mathf.Clamp01(SpeedKmh / Mathf.Max(1f, maxSpeedKmh));
        public float NitroPercent => nitroCharge;
        public bool IsNitroActive => nitroActive;
        public bool IsBraking => appliedBrake > 0.12f;
        public float SteeringInput => appliedSteering;

        public void RestoreNitro(float amount)
        {
            nitroCharge = Mathf.Clamp(nitroCharge + Mathf.Max(0f, amount), 0f, 100f);
        }

        void Awake()
        {
            body = GetComponent<Rigidbody>();
            body.mass = Mathf.Max(950f, body.mass);
            body.centerOfMass = new Vector3(0f, -0.48f, 0.05f);
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            body.maxAngularVelocity = 7f;
            baseMotorTorque = motorTorque; baseMaxSpeed = maxSpeedKmh; baseSteerAngle = maxSteerAngle;
            baseGripAssist = lateralGripAssist; baseTractionControl = tractionControl;
            baseNitroForce = nitroForce; baseNitroDrain = nitroDrainPerSecond;
            RefreshCareerUpgrades();

            if (engineSource == null && engineClip != null)
            {
                engineSource = gameObject.AddComponent<AudioSource>();
                engineSource.clip = engineClip;
                engineSource.loop = true;
                engineSource.spatialBlend = 1f;
                engineSource.minDistance = 4f;
                engineSource.maxDistance = 55f;
                engineSource.Play();
            }
            if (!HasFourWheels())
                Debug.LogError(name + ": Assign all four WheelColliders in the Inspector.", this);
        }

        void FixedUpdate()
        {
            // Hold every vehicle during the countdown and after the finish.
            if (!raceEnabled)
            {
                throttle = 0f;
                steering = 0f;
                braking = true;
                nitroActive = false;
                if (HasFourWheels())
                {
                    for (int i = 0; i < 4; i++)
                    {
                        wheels[i].motorTorque = 0f;
                        wheels[i].brakeTorque = brakeTorque;
                        if (i < 2) wheels[i].steerAngle = 0f;
                    }
                }
                appliedSteering = 0f;
                appliedBrake = 1f;
                UpdateAudio();
                return;
            }

            if (usePlayerInput)
            {
                TouchInput input = TouchInput.Instance;
                throttle = input != null && input.Accelerating ? 1f : 0f;
                steering = input != null ? input.Steering : 0f;
                braking = input != null && input.Braking;
            }
            else
            {
                throttle = Mathf.Clamp01(aiThrottle);
                braking = aiBrake;
            }

            if (!HasFourWheels()) return;

            float blend = 1f - Mathf.Exp(-steeringResponse * Time.fixedDeltaTime);
            appliedSteering = Mathf.Lerp(appliedSteering, steering, blend);
            appliedBrake = Mathf.Lerp(appliedBrake, braking ? 1f : 0f, 1f - Mathf.Exp(-14f * Time.fixedDeltaTime));

            float speedRatio = NormalizedSpeed;
            float steerScale = Mathf.Lerp(1f, 1f - steeringReductionAtSpeed, speedRatio);
            float speedLimiter = SpeedKmh >= maxSpeedKmh ? 0.08f : 1f;
            TouchInput touch = TouchInput.Instance;
            nitroActive = usePlayerInput && touch != null && touch.Nitro && nitroCharge > 0.1f && throttle > 0.05f;
            if (nitroActive) nitroCharge = Mathf.Max(0f, nitroCharge - nitroDrainPerSecond * Time.fixedDeltaTime);
            else nitroCharge = Mathf.Min(100f, nitroCharge + nitroRechargePerSecond * Time.fixedDeltaTime);

            float boostMultiplier = nitroActive ? nitroTorqueMultiplier : 1f;
            float torque = throttle * motorTorque * speedLimiter * boostMultiplier;
            if (nitroActive) body.AddForce(transform.forward * nitroForce, ForceMode.Force);

            wheels[0].steerAngle = appliedSteering * maxSteerAngle * steerScale;
            wheels[1].steerAngle = appliedSteering * maxSteerAngle * steerScale;

            // Rear-wheel drive, with a gentle traction reduction at very high wheel speed.
            float rearTorque = torque * 0.5f;
            float rearSpin = Mathf.Max(Mathf.Abs(wheels[2].rpm), Mathf.Abs(wheels[3].rpm));
            float tractionScale = Mathf.Lerp(1f, 0.72f, tractionControl * Mathf.Clamp01((rearSpin - 900f) / 900f));
            wheels[2].motorTorque = rearTorque * tractionScale;
            wheels[3].motorTorque = rearTorque * tractionScale;

            for (int i = 0; i < 4; i++)
                wheels[i].brakeTorque = appliedBrake * brakeTorque;

            ApplyAntiRoll(0, 1);
            ApplyAntiRoll(2, 3);
            Vector3 localVelocity = transform.InverseTransformDirection(body.velocity);
            Vector3 gripForce = -transform.right * localVelocity.x * lateralGripAssist * body.mass;
            body.AddForce(gripForce, ForceMode.Force);
            body.AddForce(-transform.up * downforce * body.velocity.sqrMagnitude, ForceMode.Force);
            UpdatePowertrain();
            UpdateAudio();
        }

        void LateUpdate()
        {
            if (!HasFourWheels() || wheelMeshes == null) return;
            for (int i = 0; i < 4 && i < wheelMeshes.Length; i++)
            {
                if (wheelMeshes[i] == null) continue;
                wheels[i].GetWorldPose(out Vector3 position, out Quaternion rotation);
                wheelMeshes[i].SetPositionAndRotation(position, rotation);
            }
        }

        void ApplyAntiRoll(int leftIndex, int rightIndex)
        {
            if (antiRollStrength <= 0f) return;
            WheelHit hit;
            bool groundedL = wheels[leftIndex].GetGroundHit(out hit);
            float travelL = groundedL ? (-wheels[leftIndex].transform.InverseTransformPoint(hit.point).y - wheels[leftIndex].radius) / Mathf.Max(0.01f, wheels[leftIndex].suspensionDistance) : 1f;
            bool groundedR = wheels[rightIndex].GetGroundHit(out hit);
            float travelR = groundedR ? (-wheels[rightIndex].transform.InverseTransformPoint(hit.point).y - wheels[rightIndex].radius) / Mathf.Max(0.01f, wheels[rightIndex].suspensionDistance) : 1f;
            float force = (travelL - travelR) * antiRollStrength * 8500f;
            if (groundedL) body.AddForceAtPosition(wheels[leftIndex].transform.up * -force, wheels[leftIndex].transform.position);
            if (groundedR) body.AddForceAtPosition(wheels[rightIndex].transform.up * force, wheels[rightIndex].transform.position);
        }

        void UpdatePowertrain()
        {
            // Lightweight automatic gearbox simulation for the HUD/audio pitch.
            int nextGear = Mathf.Clamp(1 + Mathf.FloorToInt(NormalizedSpeed * 5.2f), 1, 6);
            gear = Mathf.RoundToInt(Mathf.MoveTowards((float)gear, (float)nextGear, 1f));
            engineLoad = Mathf.Clamp01(throttle * 0.62f + NormalizedSpeed * 0.38f);
        }

        void UpdateAudio()
        {
            if (engineSource != null)
            {
                engineSource.pitch = Mathf.Lerp(engineIdlePitch, engineRedlinePitch, engineLoad) + (nitroActive ? 0.12f : 0f);
                engineSource.volume = throttle > 0.01f || SpeedKmh > 2f ? Mathf.Lerp(0.25f, 0.9f, engineLoad) : 0.12f;
            }

            if (skidSource != null && skidClip != null && HasFourWheels())
            {
                WheelHit frontHit, rearHit;
                float frontSlip = wheels[0].GetGroundHit(out frontHit) ? Mathf.Abs(frontHit.sidewaysSlip) : 0f;
                float rearSlip = wheels[2].GetGroundHit(out rearHit) ? Mathf.Abs(rearHit.sidewaysSlip) : 0f;
                float slip = Mathf.Max(frontSlip, rearSlip);
                bool shouldPlay = SpeedKmh > 28f && slip > 0.32f;
                skidSource.volume = Mathf.Clamp01((slip - 0.25f) * 1.8f);
                if (shouldPlay && !skidSource.isPlaying) skidSource.Play();
                if (!shouldPlay && skidSource.isPlaying) skidSource.Stop();
            }
        }

        bool HasFourWheels()
        {
            return wheels != null && wheels.Length >= 4 &&
                   wheels[0] != null && wheels[1] != null &&
                   wheels[2] != null && wheels[3] != null;
        }

        public void SetVehicleBasePerformance(float torque, float topSpeed, float gripAssist, float steerAngle, float vehicleDownforce)
        {
            baseMotorTorque = Mathf.Max(700f, torque);
            baseMaxSpeed = Mathf.Max(40f, topSpeed);
            baseGripAssist = Mathf.Clamp01(gripAssist);
            baseSteerAngle = Mathf.Clamp(steerAngle, 12f, 42f);
            maxSteerAngle = baseSteerAngle;
            downforce = Mathf.Max(0f, vehicleDownforce);
            RefreshCareerUpgrades();
        }

        public void RefreshCareerUpgrades()
        {
            motorTorque = baseMotorTorque; maxSpeedKmh = baseMaxSpeed;
            lateralGripAssist = baseGripAssist; tractionControl = baseTractionControl;
            nitroForce = baseNitroForce; nitroDrainPerSecond = baseNitroDrain;
            maxSteerAngle = baseSteerAngle;
            if (usePlayerInput) CareerProgression.ApplyUpgrades(this);
            // Progressive collision damage affects performance gently, without changing wheel physics.
            float d = Mathf.Clamp01(damageLevel);
            motorTorque *= 1f - 0.22f * d;
            maxSpeedKmh *= 1f - 0.12f * d;
            lateralGripAssist *= 1f - 0.28f * d;
            nitroForce *= 1f - 0.18f * d;
            maxSteerAngle *= 1f - 0.08f * d;
        }

        public void SetDamageLevel(float normalizedDamage)
        {
            damageLevel = Mathf.Clamp01(normalizedDamage);
            RefreshCareerUpgrades();
        }

        public void SetRaceEnabled(bool enabled)
        {
            raceEnabled = enabled;
            if (!enabled)
            {
                throttle = 0f;
                steering = 0f;
                braking = true;
                nitroActive = false;
            }
        }

        public void SetAISteering(float value)
        {
            if (!usePlayerInput) steering = Mathf.Clamp(value, -1f, 1f);
        }

        public void SetAIThrottle(float value)
        {
            if (!usePlayerInput) aiThrottle = Mathf.Clamp01(value);
        }

        public void SetAIBrake(bool value)
        {
            if (!usePlayerInput) aiBrake = value;
        }
    }
}
