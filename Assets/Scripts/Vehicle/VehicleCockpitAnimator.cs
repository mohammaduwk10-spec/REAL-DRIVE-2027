using UnityEngine;

namespace RealDrive
{
    /// <summary>Lightweight cockpit animation: steering wheel, driver hands and brake lamps.</summary>
    [DefaultExecutionOrder(150)]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CarController))]
    public sealed class VehicleCockpitAnimator : MonoBehaviour
    {
        CarController car;
        Transform steeringPivot;
        Transform driverHelmet;
        Transform driverTorso;
        Quaternion helmetRest;
        Quaternion torsoRest;
        Renderer[] brakeLamps;
        MaterialPropertyBlock block;
        Quaternion steeringRest;
        float smoothedSteer;

        void Awake()
        {
            car = GetComponent<CarController>();
            Transform detail = transform.Find("Production Detail Group");
            if (detail != null)
            {
                steeringPivot = FindDeep(detail, "Steering Wheel Pivot");
                driverHelmet = FindDeep(detail, "Driver Helmet");
                driverTorso = FindDeep(detail, "Driver Racing Suit Torso");
                brakeLamps = FindAllNamed(detail, "Rear LED Segment");
                if (steeringPivot != null) steeringRest = steeringPivot.localRotation;
                if (driverHelmet != null) helmetRest = driverHelmet.localRotation;
                if (driverTorso != null) torsoRest = driverTorso.localRotation;
            }
            block = new MaterialPropertyBlock();
        }

        void LateUpdate()
        {
            if (car == null) return;
            float blend = 1f - Mathf.Exp(-12f * Time.deltaTime);
            smoothedSteer = Mathf.Lerp(smoothedSteer, car.SteeringInput, blend);
            if (steeringPivot != null)
                steeringPivot.localRotation = steeringRest * Quaternion.AngleAxis(-smoothedSteer * 205f, Vector3.forward);
            float lean = -smoothedSteer * 7.5f;
            if (driverHelmet != null) driverHelmet.localRotation = Quaternion.Slerp(driverHelmet.localRotation, helmetRest * Quaternion.Euler(0f, 0f, lean), blend);
            if (driverTorso != null) driverTorso.localRotation = Quaternion.Slerp(driverTorso.localRotation, torsoRest * Quaternion.Euler(0f, 0f, lean * .45f), blend);

            bool braking = car.IsBraking;
            if (brakeLamps == null) return;
            for (int i = 0; i < brakeLamps.Length; i++)
            {
                Renderer r = brakeLamps[i];
                if (r == null) continue;
                r.GetPropertyBlock(block);
                Color baseColor = braking ? new Color(1f, .015f, .005f) : new Color(.42f, .008f, .004f);
                block.SetColor("_Color", baseColor);
                block.SetColor("_EmissionColor", braking ? new Color(1f, .018f, .006f) * 3.2f : new Color(.8f, .008f, .003f) * .85f);
                r.SetPropertyBlock(block);
            }
        }

        static Transform FindDeep(Transform root, string name)
        {
            for (int i = 0; i < root.childCount; i++)
            {
                Transform child = root.GetChild(i);
                if (child.name == name) return child;
                Transform found = FindDeep(child, name);
                if (found != null) return found;
            }
            return null;
        }

        static Renderer[] FindAllNamed(Transform root, string name)
        {
            Renderer[] all = root.GetComponentsInChildren<Renderer>(true);
            System.Collections.Generic.List<Renderer> found = new System.Collections.Generic.List<Renderer>();
            for (int i = 0; i < all.Length; i++) if (all[i].name == name) found.Add(all[i]);
            return found.ToArray();
        }
    }
}
