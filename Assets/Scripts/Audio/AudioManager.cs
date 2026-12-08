using UnityEngine;

namespace RealDrive
{
    public sealed class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }
        [Range(0f, 1f)] public float musicVolume = 0.6f;
        [Range(0f, 1f)] public float effectsVolume = 0.9f;
        [Range(0f, 1f)] public float ambienceVolume = 0.65f;
        public AudioSource musicSource;
        public AudioSource ambienceSource;

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            ApplyVolumes();
        }

        void OnDestroy() { if (Instance == this) Instance = null; }
        public void SetMusic(float value) { musicVolume = Mathf.Clamp01(value); ApplyVolumes(); }
        public void SetEffects(float value) { effectsVolume = Mathf.Clamp01(value); ApplyVolumes(); }
        public void SetAmbience(float value) { ambienceVolume = Mathf.Clamp01(value); ApplyVolumes(); }

        public void PlayEffect(AudioSource source, AudioClip clip)
        {
            if (source != null && clip != null) source.PlayOneShot(clip, effectsVolume);
        }

        void ApplyVolumes()
        {
            if (musicSource != null) musicSource.volume = musicVolume;
            if (ambienceSource != null) ambienceSource.volume = ambienceVolume;
        }
    }
}
