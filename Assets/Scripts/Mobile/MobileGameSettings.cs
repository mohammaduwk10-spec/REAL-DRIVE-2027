using UnityEngine;

namespace RealDrive
{
    /// <summary>
    /// Android-first setup with gradual, reversible quality scaling. The governor
    /// uses unscaled frame time and cooldowns to avoid quality-level oscillation.
    /// </summary>
    public sealed class MobileGameSettings : MonoBehaviour
    {
        [Header("Display")]
        [Range(30, 120)] public int targetFrameRate = 60;
        [Range(0, 3)] public int qualityLevel = 2;
        [Range(30f, 250f)] public float shadowDistance = 85f;

        [Header("Adaptive performance")]
        [Range(3f, 15f)] public float sampleWindowSeconds = 7f;
        [Range(0.012f, 0.04f)] public float lowerQualityFrameTime = 0.023f;
        [Range(0.010f, 0.03f)] public float raiseQualityFrameTime = 0.017f;
        [Range(1, 5)] public int samplesBeforeChange = 2;
        [Range(5f, 45f)] public float changeCooldown = 14f;

        float sampleTimer;
        float frameTimeTotal;
        int frameCount;
        int slowWindows;
        int fastWindows;
        float nextChangeTime;
        int minimumQuality;
        int maximumQuality;
        float baseShadowDistance;

        void Awake()
        {
            Application.targetFrameRate = targetFrameRate;
            Application.runInBackground = false;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            Screen.orientation = ScreenOrientation.LandscapeLeft;
            Screen.autorotateToLandscapeLeft = true;
            Screen.autorotateToLandscapeRight = true;
            Screen.autorotateToPortrait = false;
            Screen.autorotateToPortraitUpsideDown = false;
            QualitySettings.vSyncCount = 0;

            int ram = SystemInfo.systemMemorySize;
            int gpu = SystemInfo.graphicsMemorySize;
            int chosen = qualityLevel;
            if (ram > 0 && ram <= 3000) chosen = 0;
            else if (gpu > 0 && gpu <= 1024) chosen = Mathf.Min(chosen, 1);

            int count = QualitySettings.names.Length;
            if (count == 0) return;
            maximumQuality = Mathf.Clamp(chosen, 0, count - 1);
            minimumQuality = 0;
            QualitySettings.SetQualityLevel(maximumQuality, true);
            baseShadowDistance = shadowDistance;
            ApplyQualityProfile(maximumQuality);
        }

        void Update()
        {
            sampleTimer += Time.unscaledDeltaTime;
            frameTimeTotal += Time.unscaledDeltaTime;
            frameCount++;
            if (sampleTimer < sampleWindowSeconds) return;

            float averageFrameTime = frameTimeTotal / Mathf.Max(1, frameCount);
            sampleTimer = 0f;
            frameTimeTotal = 0f;
            frameCount = 0;

            if (Time.unscaledTime < nextChangeTime) return;
            if (averageFrameTime > lowerQualityFrameTime)
            {
                slowWindows++;
                fastWindows = 0;
            }
            else if (averageFrameTime < raiseQualityFrameTime)
            {
                fastWindows++;
                slowWindows = 0;
            }
            else
            {
                slowWindows = Mathf.Max(0, slowWindows - 1);
                fastWindows = Mathf.Max(0, fastWindows - 1);
            }

            int current = QualitySettings.GetQualityLevel();
            if (slowWindows >= samplesBeforeChange && current > minimumQuality)
            {
                ApplyQualityProfile(current - 1);
                slowWindows = fastWindows = 0;
                nextChangeTime = Time.unscaledTime + changeCooldown;
            }
            else if (fastWindows >= samplesBeforeChange && current < maximumQuality)
            {
                ApplyQualityProfile(current + 1);
                slowWindows = fastWindows = 0;
                nextChangeTime = Time.unscaledTime + changeCooldown;
            }
        }

        void ApplyQualityProfile(int level)
        {
            int count = QualitySettings.names.Length;
            if (count == 0) return;
            level = Mathf.Clamp(level, minimumQuality, Mathf.Min(maximumQuality, count - 1));
            QualitySettings.SetQualityLevel(level, true);
            float scale = level <= 0 ? .42f : level == 1 ? .68f : level == 2 ? .86f : 1f;
            QualitySettings.shadowDistance = baseShadowDistance * scale;
            QualitySettings.shadowResolution = level >= 2 ? ShadowResolution.Medium : ShadowResolution.Low;
            QualitySettings.antiAliasing = level >= 2 ? 2 : 0;
            QualitySettings.anisotropicFiltering = level >= 2 ? AnisotropicFiltering.Enable : AnisotropicFiltering.Disable;
            QualitySettings.pixelLightCount = level >= 2 ? 4 : 1;
            QualitySettings.softParticles = level >= 2;
            QualitySettings.realtimeReflectionProbes = level >= 3;
        }
    }
}
