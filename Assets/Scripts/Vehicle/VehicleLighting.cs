using UnityEngine;

namespace RealDrive
{
    /// <summary>Responsive headlamps and brake lamps; low light counts for Android.</summary>
    public sealed class VehicleLighting : MonoBehaviour
    {
        public CarController car;
        Light[] headlights = new Light[2];
        Renderer[] brakeLamps = new Renderer[2];
        Material[] brakeMaterials = new Material[2];
        float brakeEmission;

        void Awake()
        {
            if (car == null) car = GetComponent<CarController>();
            for (int i = 0; i < 2; i++)
            {
                GameObject head = new GameObject("Vehicle Headlamp " + i);
                head.transform.SetParent(transform, false);
                head.transform.localPosition = new Vector3(i == 0 ? -.68f : .68f, .72f, 2.12f);
                head.transform.localRotation = Quaternion.Euler(4f, i == 0 ? -5f : 5f, 0f);
                Light beam = head.AddComponent<Light>();
                beam.type = LightType.Spot;
                beam.range = 28f;
                beam.spotAngle = 52f;
                beam.intensity = .0f;
                beam.color = new Color(.76f, .86f, 1f);
                beam.shadows = LightShadows.None;
                headlights[i] = beam;

                Transform lamp = transform.Find(i == 0 ? "Tail Light L" : "Tail Light R");
                if (lamp != null)
                {
                    Renderer r = lamp.GetComponent<Renderer>();
                    if (r != null)
                    {
                        brakeLamps[i] = r;
                        brakeMaterials[i] = new Material(r.sharedMaterial);
                        r.material = brakeMaterials[i];
                    }
                }
            }
        }

        void OnDestroy()
        {
            for (int i = 0; i < brakeMaterials.Length; i++)
                if (brakeMaterials[i] != null) Destroy(brakeMaterials[i]);
        }

        void Update()
        {
            bool dark = RenderSettings.ambientLight.grayscale < .43f;
            bool braking = car != null && car.IsBraking && car.SpeedKmh > 1f;
            brakeEmission = Mathf.Lerp(brakeEmission, braking ? 1.7f : 0f, 1f - Mathf.Exp(-10f * Time.deltaTime));

            for (int i = 0; i < headlights.Length; i++)
            {
                if (headlights[i] != null)
                    headlights[i].intensity = Mathf.Lerp(headlights[i].intensity, dark ? .85f : 0f, 1f - Mathf.Exp(-4f * Time.deltaTime));
                if (brakeMaterials[i] != null && brakeMaterials[i].HasProperty("_EmissionColor"))
                {
                    brakeMaterials[i].EnableKeyword("_EMISSION");
                    brakeMaterials[i].SetColor("_EmissionColor", new Color(1f, .015f, .005f) * brakeEmission);
                }
            }
        }
    }
}
