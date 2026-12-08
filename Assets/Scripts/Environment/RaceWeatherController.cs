using System.Collections.Generic;
using UnityEngine;

namespace RealDrive
{
    /// <summary>
    /// Cycles between clear day, warm sunset and rainy storm.
    /// Rain reduces tire grip and adds a capped particle effect for mobile devices.
    /// </summary>
    public sealed class RaceWeatherController : MonoBehaviour
    {
        public enum WeatherMode { ClearDay, Sunset, RainStorm }

        [Header("Optional audio clips - assign recorded/licensed assets")]
        public AudioSource weatherAudio;
        public AudioClip rainAmbience;
        public AudioClip thunderClip;

        [Range(100, 1200)] public int mobileRainParticleRate = 620;
        public WeatherMode CurrentMode { get; private set; }

        Light sun;
        Renderer roadRenderer;
        MaterialPropertyBlock roadPropertyBlock;
        MaterialPropertyBlock originalRoadPropertyBlock;
        bool roadHasColor;
        bool roadHasGlossiness;
        bool roadHasSmoothness;
        ParticleSystem rain;
        Light lightning;
        AudioSource thunderSource;
        CarController[] cars;
        readonly Dictionary<WheelCollider, WheelFrictionCurve[]> originalWheelFriction = new Dictionary<WheelCollider, WheelFrictionCurve[]>();
        float nextLightningTime;
        float lightningFlash;
        float nextVehicleRefresh;
        Color originalSunColor;
        float originalSunIntensity;
        LightShadows originalSunShadows;
        bool hasOriginalSun;
        Color originalAmbientLight;
        Color originalFogColor;
        float originalFogDensity;
        bool originalFog;
        FogMode originalFogMode;

        void Start()
        {
            originalAmbientLight = RenderSettings.ambientLight;
            originalFogColor = RenderSettings.fogColor;
            originalFogDensity = RenderSettings.fogDensity;
            originalFog = RenderSettings.fog;
            originalFogMode = RenderSettings.fogMode;
            Light[] sceneLights = FindObjectsOfType<Light>();
            for (int i = 0; i < sceneLights.Length; i++)
            {
                if (sceneLights[i] != null && sceneLights[i].type == LightType.Directional)
                {
                    sun = sceneLights[i];
                    originalSunColor = sun.color;
                    originalSunIntensity = sun.intensity;
                    originalSunShadows = sun.shadows;
                    hasOriginalSun = true;
                    break;
                }
            }
            GameObject road = GameObject.Find("Race Track - Asphalt");
            if (road != null)
            {
                roadRenderer = road.GetComponent<Renderer>();
                CacheOriginalRoadAppearance();
            }
            cars = FindObjectsOfType<CarController>();
            CacheOriginalWheelFriction();
            CreateRain();
            CreateLightning();
            CurrentMode = WeatherMode.ClearDay;
            ApplyWeather();
        }

        void Update()
        {
            // Include cars spawned during an active race without searching every frame.
            if (Time.unscaledTime >= nextVehicleRefresh)
            {
                nextVehicleRefresh = Time.unscaledTime + 2f;
                RefreshVehicleWeather();
            }
            if (CurrentMode != WeatherMode.RainStorm || lightning == null) return;
            if (lightningFlash > 0f)
            {
                lightningFlash -= Time.deltaTime;
                lightning.intensity = Mathf.Lerp(0f, 4.5f, Mathf.Clamp01(lightningFlash / 0.12f));
                if (lightningFlash <= 0f) lightning.intensity = 0f;
            }
            if (Time.time >= nextLightningTime)
            {
                lightningFlash = 0.16f;
                nextLightningTime = Time.time + Random.Range(10f, 22f);
                if (thunderSource != null && thunderClip != null)
                    thunderSource.PlayOneShot(thunderClip, 0.7f);
            }
        }

        public void CycleWeather()
        {
            CurrentMode = (WeatherMode)(((int)CurrentMode + 1) % 3);
            ApplyWeather();
        }

        public void SetWeather(WeatherMode mode)
        {
            CurrentMode = mode;
            ApplyWeather();
        }

        void ApplyWeather()
        {
            bool wet = CurrentMode == WeatherMode.RainStorm;
            if (rain != null)
            {
                var emission = rain.emission;
                int quality = QualitySettings.GetQualityLevel();
                float qualityScale = quality <= 0 ? .35f : quality == 1 ? .58f : quality == 2 ? .82f : 1f;
                emission.rateOverTime = wet ? mobileRainParticleRate * qualityScale : 0f;
            }
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Exponential;
            if (sun != null)
            {
                sun.shadows = LightShadows.Soft;
                if (CurrentMode == WeatherMode.ClearDay)
                {
                    sun.color = new Color(1f, .96f, .88f);
                    sun.intensity = 1.35f;
                    RenderSettings.ambientLight = new Color(.53f, .57f, .65f);
                    RenderSettings.fogColor = new Color(.62f, .7f, .78f);
                    RenderSettings.fogDensity = .0012f;
                }
                else if (CurrentMode == WeatherMode.Sunset)
                {
                    sun.color = new Color(1f, .58f, .34f);
                    sun.intensity = 1.05f;
                    RenderSettings.ambientLight = new Color(.38f, .34f, .39f);
                    RenderSettings.fogColor = new Color(.67f, .39f, .3f);
                    RenderSettings.fogDensity = .0016f;
                }
                else
                {
                    sun.color = new Color(.48f, .58f, .72f);
                    sun.intensity = .48f;
                    RenderSettings.ambientLight = new Color(.24f, .29f, .38f);
                    RenderSettings.fogColor = new Color(.27f, .34f, .43f);
                    RenderSettings.fogDensity = .0032f;
                }
            }

            ApplyRoadAppearance(wet);

            RefreshVehicleWeather();

            if (weatherAudio != null)
            {
                if (wet && rainAmbience != null)
                {
                    if (weatherAudio.clip != rainAmbience)
                    {
                        weatherAudio.Stop();
                        weatherAudio.clip = rainAmbience;
                    }
                    weatherAudio.loop = true;
                    weatherAudio.volume = .38f;
                    if (!weatherAudio.isPlaying) weatherAudio.Play();
                }
                else if (weatherAudio.isPlaying) weatherAudio.Stop();
            }
            if (!wet && lightning != null) lightning.intensity = 0f;
            nextLightningTime = Time.time + Random.Range(8f, 16f);
        }



        void RefreshVehicleWeather()
        {
            cars = FindObjectsOfType<CarController>();
            CacheOriginalWheelFriction();
            bool wet = CurrentMode == WeatherMode.RainStorm;
            for (int c = 0; c < cars.Length; c++)
            {
                if (cars[c] == null || cars[c].wheels == null) continue;
                for (int w = 0; w < cars[c].wheels.Length; w++)
                {
                    WheelCollider wheel = cars[c].wheels[w];
                    if (wheel == null) continue;
                    if (!originalWheelFriction.TryGetValue(wheel, out WheelFrictionCurve[] original))
                    {
                        original = new[] { wheel.forwardFriction, wheel.sidewaysFriction };
                        originalWheelFriction[wheel] = original;
                    }
                    WheelFrictionCurve forward = original[0];
                    WheelFrictionCurve sideways = original[1];
                    if (wet)
                    {
                        forward.stiffness *= .78f;
                        sideways.stiffness *= .75f;
                    }
                    wheel.forwardFriction = forward;
                    wheel.sidewaysFriction = sideways;
                }
            }
        }

        void CacheOriginalRoadAppearance()
        {
            if (roadRenderer == null || roadRenderer.sharedMaterial == null) return;
            Material mat = roadRenderer.sharedMaterial;
            roadHasColor = mat.HasProperty("_Color");
            roadHasGlossiness = mat.HasProperty("_Glossiness");
            roadHasSmoothness = mat.HasProperty("_Smoothness");
            roadPropertyBlock = new MaterialPropertyBlock();
            originalRoadPropertyBlock = new MaterialPropertyBlock();
            roadRenderer.GetPropertyBlock(originalRoadPropertyBlock);
        }

        void OnDestroy()
        {
            if (roadRenderer != null && originalRoadPropertyBlock != null)
                roadRenderer.SetPropertyBlock(originalRoadPropertyBlock);
            RenderSettings.ambientLight = originalAmbientLight;
            RenderSettings.fogColor = originalFogColor;
            RenderSettings.fogDensity = originalFogDensity;
            RenderSettings.fog = originalFog;
            RenderSettings.fogMode = originalFogMode;
            if (hasOriginalSun && sun != null)
            {
                sun.color = originalSunColor;
                sun.intensity = originalSunIntensity;
                sun.shadows = originalSunShadows;
            }
            foreach (KeyValuePair<WheelCollider, WheelFrictionCurve[]> pair in originalWheelFriction)
            {
                WheelCollider wheel = pair.Key;
                if (wheel == null || pair.Value == null || pair.Value.Length < 2) continue;
                wheel.forwardFriction = pair.Value[0];
                wheel.sidewaysFriction = pair.Value[1];
            }
        }

        void ApplyRoadAppearance(bool wet)
        {
            if (roadRenderer == null || roadRenderer.sharedMaterial == null) return;
            if (!wet && originalRoadPropertyBlock != null)
            {
                roadRenderer.SetPropertyBlock(originalRoadPropertyBlock);
                return;
            }
            if (roadPropertyBlock == null) roadPropertyBlock = new MaterialPropertyBlock();
            roadRenderer.GetPropertyBlock(roadPropertyBlock);
            if (roadHasColor) roadPropertyBlock.SetColor("_Color", new Color(.055f, .067f, .085f));
            if (roadHasGlossiness) roadPropertyBlock.SetFloat("_Glossiness", .92f);
            if (roadHasSmoothness) roadPropertyBlock.SetFloat("_Smoothness", .92f);
            // Per-renderer overrides avoid mutating a shared project material asset.
            roadRenderer.SetPropertyBlock(roadPropertyBlock);
        }

        void CacheOriginalWheelFriction()
        {
            if (cars == null) return;
            for (int c = 0; c < cars.Length; c++)
            {
                if (cars[c] == null || cars[c].wheels == null) continue;
                for (int w = 0; w < cars[c].wheels.Length; w++)
                {
                    WheelCollider wheel = cars[c].wheels[w];
                    if (wheel != null && !originalWheelFriction.ContainsKey(wheel))
                        originalWheelFriction.Add(wheel, new[] { wheel.forwardFriction, wheel.sidewaysFriction });
                }
            }
        }

        void CreateRain()
        {
            GameObject cameraObject = Camera.main != null ? Camera.main.gameObject : gameObject;
            GameObject rainObject = new GameObject("Mobile Rain Particles");
            rainObject.transform.SetParent(cameraObject.transform, false);
            rainObject.transform.localPosition = new Vector3(0f, 7f, 2f);
            rain = rainObject.AddComponent<ParticleSystem>();
            var main = rain.main;
            main.loop = true;
            main.startLifetime = .8f;
            main.startSpeed = 19f;
            main.startSize = .045f;
            main.startColor = new Color(.72f, .82f, 1f, .55f);
            main.maxParticles = 900;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.gravityModifier = .15f;
            var emission = rain.emission;
            emission.rateOverTime = 0f;
            var shape = rain.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(19f, 1f, 18f);
            var renderer = rain.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.velocityScale = .08f;
            rain.Play();
        }

        void CreateLightning()
        {
            GameObject flash = new GameObject("Storm Lightning Flash");
            flash.transform.SetParent(transform, false);
            lightning = flash.AddComponent<Light>();
            lightning.type = LightType.Directional;
            lightning.color = new Color(.72f, .84f, 1f);
            lightning.intensity = 0f;
            lightning.shadows = LightShadows.None;
            thunderSource = gameObject.AddComponent<AudioSource>();
            thunderSource.spatialBlend = 0f;
        }
    }
}
