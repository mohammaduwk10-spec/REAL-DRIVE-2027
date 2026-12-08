using UnityEngine;

namespace RealDrive
{
    /// <summary>
    /// Lightweight mobile-friendly race intro and finish camera beats.
    /// The regular follow camera takes over after the opening sweep.
    /// </summary>
    public sealed class CinematicRaceDirector : MonoBehaviour
    {
        public Transform target;
        public Camera raceCamera;
        public SimpleFollowCamera followCamera;
        [Min(1f)] public float introDuration = 3.8f;
        [Min(3f)] public float introRadius = 10f;
        [Min(1f)] public float introHeight = 3.2f;
        [Min(0.1f)] public float finishSlowMotion = 0.42f;

        float introTimer;
        bool introComplete;
        bool finishBeatPlayed;
        float previousTimeScale = 1f;

        void Start()
        {
            if (raceCamera == null) raceCamera = Camera.main;
            if (followCamera == null && raceCamera != null) followCamera = raceCamera.GetComponent<SimpleFollowCamera>();
            if (followCamera != null) followCamera.enabled = false;
            introTimer = 0f;
            if (target != null && raceCamera != null)
                raceCamera.transform.position = target.position + new Vector3(0f, introHeight, -introRadius);
        }

        void LateUpdate()
        {
            if (target == null || raceCamera == null || introComplete) return;
            introTimer += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(introTimer / introDuration);
            // Three short trailer-style angles before handing control to the chase camera.
            Vector3[] shotOffsets =
            {
                new Vector3(5.8f, 2.0f, 7.4f),
                new Vector3(-8.2f, 2.5f, -1.2f),
                new Vector3(0f, introHeight, -introRadius)
            };
            float shotProgress = t * 3f;
            int shot = Mathf.Min(2, Mathf.FloorToInt(shotProgress));
            float blendShot = Mathf.SmoothStep(0f, 1f, shotProgress - shot);
            Vector3 localOffset = shotOffsets[shot];
            if (shot < 2) localOffset = Vector3.Lerp(shotOffsets[shot], shotOffsets[shot + 1], blendShot);
            Vector3 desired = target.TransformPoint(localOffset);
            raceCamera.transform.position = Vector3.Lerp(raceCamera.transform.position, desired,
                1f - Mathf.Exp(-5.5f * Time.unscaledDeltaTime));
            Vector3 focus = target.position + target.forward * 1.4f + Vector3.up * 0.85f;
            raceCamera.transform.rotation = Quaternion.Slerp(raceCamera.transform.rotation,
                Quaternion.LookRotation(focus - raceCamera.transform.position), 1f - Mathf.Exp(-6f * Time.unscaledDeltaTime));
            if (t >= 1f)
            {
                introComplete = true;
                if (followCamera != null) followCamera.enabled = true;
            }
        }

        public void PlayFinishBeat()
        {
            if (finishBeatPlayed) return;
            finishBeatPlayed = true;
            previousTimeScale = Time.timeScale;
            Time.timeScale = finishSlowMotion;
            Invoke(nameof(RestoreTimeScale), 0.75f);
        }

        void RestoreTimeScale()
        {
            Time.timeScale = previousTimeScale <= 0f ? 1f : previousTimeScale;
        }

        void OnDisable() { RestoreTimeScale(); }
    }
}
