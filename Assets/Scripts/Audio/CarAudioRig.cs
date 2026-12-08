using UnityEngine;

namespace RealDrive
{
    /// <summary>
    /// Multi-layer vehicle sound mixer. Assign properly recorded/licensed clips in the Inspector.
    /// No fake placeholder audio is generated when source clips are missing.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CarAudioRig : MonoBehaviour
    {
        public CarController car;
        [Header("Loop layers - recorded clips")]
        public AudioSource lowEngine;
        public AudioSource highEngine;
        public AudioSource exhaustBass;
        public AudioSource intakeWhistle;
        public AudioSource intakeTurbo;
        public AudioSource roadWind;
        public AudioSource tireSkid;
        [Header("One-shot sources")]
        public AudioSource gearShift;
        public AudioSource brake;
        public AudioSource collision;
        [Header("One-shot clips")]
        public AudioClip[] gearShiftClips;
        public AudioClip brakeClip;
        public AudioClip collisionClip;
        [Range(0f, 1f)] public float masterVolume = 0.9f;
        [Range(0.1f, 2f)] public float engineLoadResponse = 0.8f;

        float previousSpeed;
        int previousGear;
        float brakeCooldown;
        float collisionCooldown;
        float previousBrake;

        void Awake()
        {
            if (car == null) car = GetComponent<CarController>();
            ConfigureLoop(lowEngine, 0.8f, 48f);
            ConfigureLoop(highEngine, 0.8f, 48f);
            ConfigureLoop(exhaustBass, 0.48f, 48f);
            ConfigureLoop(intakeWhistle, 0.22f, 42f);
            ConfigureLoop(intakeTurbo, 0.7f, 42f);
            ConfigureLoop(roadWind, 0.7f, 65f);
            ConfigureLoop(tireSkid, 0.7f, 42f);
        }

        void Update()
        {
            if (car == null) return;
            float speed = car.SpeedKmh;
            float load = Mathf.Clamp01(car.EngineLoad * engineLoadResponse);
            float speed01 = car.NormalizedSpeed;

            SetLayer(lowEngine, Mathf.Lerp(0.2f, 0.95f, load), Mathf.Lerp(0.72f, 1.25f, load));
            SetLayer(highEngine, Mathf.Lerp(0f, 0.9f, Mathf.InverseLerp(0.28f, 1f, load)),
                Mathf.Lerp(0.8f, 1.65f, load));
            SetLayer(exhaustBass, Mathf.Lerp(0.22f, 0.62f, load), Mathf.Lerp(0.82f, 1.42f, load));
            SetLayer(intakeWhistle, car.IsNitroActive ? 0.72f : load * 0.16f, Mathf.Lerp(0.8f, 1.45f, speed01));
            SetLayer(intakeTurbo, car.IsNitroActive ? 0.9f : load * 0.12f,
                Mathf.Lerp(0.85f, 1.35f, speed01));
            SetLayer(roadWind, Mathf.Lerp(0f, 0.65f, speed01), Mathf.Lerp(0.8f, 1.35f, speed01));

            if (brakeCooldown > 0f) brakeCooldown -= Time.deltaTime;
            if (collisionCooldown > 0f) collisionCooldown -= Time.deltaTime;

            // Detect gear transitions from the car's simulated automatic gearbox.
            if (car.Gear != previousGear)
            {
                if (gearShift != null && gearShiftClips != null && gearShiftClips.Length > 0)
                    gearShift.PlayOneShot(gearShiftClips[Random.Range(0, gearShiftClips.Length)], masterVolume);
                previousGear = car.Gear;
            }

            float brakeInput = speed < previousSpeed - 2.5f ? 1f : 0f;
            if (brakeInput > 0.5f && previousBrake < 0.5f && brakeCooldown <= 0f && brake != null && brakeClip != null)
            {
                brake.PlayOneShot(brakeClip, masterVolume * 0.55f);
                brakeCooldown = 0.35f;
            }
            previousBrake = brakeInput;
            previousSpeed = speed;
        }

        void OnCollisionEnter(Collision collisionInfo)
        {
            if (collisionCooldown > 0f || collision == null || collisionClip == null) return;
            float impact = collisionInfo.relativeVelocity.magnitude;
            if (impact < 4f) return;
            collision.PlayOneShot(collisionClip, masterVolume * Mathf.Clamp01(impact / 18f));
            collisionCooldown = 0.5f;
        }

        void ConfigureLoop(AudioSource source, float volume, float maxDistance)
        {
            if (source == null) return;
            source.loop = true;
            source.spatialBlend = 1f;
            source.dopplerLevel = 0.35f;
            source.rolloffMode = AudioRolloffMode.Logarithmic;
            source.minDistance = 4f;
            source.maxDistance = maxDistance;
            source.volume = volume * masterVolume;
            if (source.clip != null && !source.isPlaying) source.Play();
        }

        void SetLayer(AudioSource source, float volume, float pitch)
        {
            if (source == null || source.clip == null) return;
            source.volume = Mathf.Clamp01(volume) * masterVolume;
            source.pitch = Mathf.Clamp(pitch, 0.65f, 1.8f);
            if (!source.isPlaying) source.Play();
        }
    }
}
