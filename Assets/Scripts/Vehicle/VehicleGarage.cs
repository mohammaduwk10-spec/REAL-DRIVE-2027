using UnityEngine;

namespace RealDrive
{
    /// <summary>Persistent three-class vehicle garage with distinct proportions and handling presets.</summary>
    [DefaultExecutionOrder(100)]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CarController))]
    public sealed class VehicleGarage : MonoBehaviour
    {
        const string UnlockedKey = "RD_Vehicle_Unlocked";
        const string SelectedKey = "RD_Vehicle_Selected";

        static readonly string[] Names = { "TRACK GT", "STREET SPORT", "HYPER GT" };
        static readonly int[] Prices = { 0, 1400, 3200 };
        static readonly float[] Torque = { 2500f, 2250f, 2950f };
        static readonly float[] TopSpeed = { 245f, 225f, 292f };
        static readonly float[] Grip = { .18f, .24f, .16f };
        static readonly float[] Steer = { 31f, 34f, 28f };
        static readonly Color[] Accent =
        {
            new Color(.12f,.72f,1f), new Color(1f,.34f,.035f), new Color(.78f,.9f,1f)
        };

        CarController controller;
        int appliedIndex = -1;
        public int UnlockedCount => Mathf.Clamp(PlayerPrefs.GetInt(UnlockedKey, 1), 1, 3);
        public int SelectedIndex => Mathf.Clamp(PlayerPrefs.GetInt(SelectedKey, 0), 0, UnlockedCount - 1);
        public string CurrentVehicleName => Names[SelectedIndex];
        public string CurrentVehicleSpecs => "TOP SPEED " + TopSpeed[SelectedIndex].ToString("0") + " KM/H  •  TORQUE " + Torque[SelectedIndex].ToString("0");
        public int NextVehiclePrice => UnlockedCount >= 3 ? 0 : Prices[UnlockedCount];
        public string NextVehicleName => UnlockedCount >= 3 ? "ALL CARS UNLOCKED" : Names[UnlockedCount];

        void Awake()
        {
            controller = GetComponent<CarController>();
            // Repair out-of-range legacy/corrupt garage selections safely.
            PlayerPrefs.SetInt(UnlockedKey, UnlockedCount);
            PlayerPrefs.SetInt(SelectedKey, SelectedIndex);
            PlayerPrefs.Save();
            ApplySelectedVehicle();
        }

        public void SelectNext()
        {
            if (SelectedIndex + 1 < UnlockedCount)
            {
                PlayerPrefs.SetInt(SelectedKey, SelectedIndex + 1);
                PlayerPrefs.Save();
                ApplySelectedVehicle();
            }
        }

        public void SelectPrevious()
        {
            if (SelectedIndex > 0)
            {
                PlayerPrefs.SetInt(SelectedKey, SelectedIndex - 1);
                PlayerPrefs.Save();
                ApplySelectedVehicle();
            }
        }

        public bool BuyNextVehicle()
        {
            if (UnlockedCount >= Names.Length || !CareerProgression.TrySpendCredits(NextVehiclePrice)) return false;
            int count = UnlockedCount + 1;
            PlayerPrefs.SetInt(UnlockedKey, count);
            PlayerPrefs.SetInt(SelectedKey, count - 1);
            PlayerPrefs.Save();
            ApplySelectedVehicle();
            return true;
        }

        public void ApplySelectedVehicle()
        {
            if (controller == null) controller = GetComponent<CarController>();
            if (controller == null) return;
            int index = SelectedIndex;
            if (appliedIndex == index) return;
            appliedIndex = index;

            float vehicleDownforce = index == 2 ? 2.35f : (index == 1 ? 1.35f : 1.8f);
            controller.SetVehicleBasePerformance(Torque[index], TopSpeed[index], Grip[index], Steer[index], vehicleDownforce);

            SetPart("Sculpted Lower Body", index == 1 ? new Vector3(1.88f,.44f,4.05f) : (index == 2 ? new Vector3(2.02f,.43f,4.38f) : new Vector3(1.95f,.48f,4.2f)));
            SetPart("Hood", index == 2 ? new Vector3(1.86f,.14f,1.55f) : new Vector3(1.78f,.18f,1.35f));
            SetPart("Cabin", index == 1 ? new Vector3(1.58f,.79f,1.98f) : (index == 2 ? new Vector3(1.42f,.59f,1.72f) : new Vector3(1.52f,.72f,1.85f)));
            SetPart("Rear Wing", index == 1 ? new Vector3(1.82f,.055f,.25f) : (index == 2 ? new Vector3(2.16f,.10f,.38f) : new Vector3(2.05f,.08f,.34f)));
            SetPart("Front Bumper", index == 2 ? new Vector3(2.02f,.19f,.28f) : new Vector3(1.9f,.22f,.22f));

            Renderer[] all = GetComponentsInChildren<Renderer>(true);
            MaterialPropertyBlock block = new MaterialPropertyBlock();
            for (int i = 0; i < all.Length; i++)
            {
                string n = all[i].gameObject.name;
                if (n == "Left Racing Door Stripe" || n == "Right Racing Door Stripe" || n == "Roof Racing Blade")
                {
                    all[i].GetPropertyBlock(block);
                    block.SetColor("_Color", Accent[index]);
                    all[i].SetPropertyBlock(block);
                }
            }
            PlayerPrefs.SetInt(SelectedKey, index);
            PlayerPrefs.Save();
        }

        void SetPart(string partName, Vector3 scale)
        {
            Transform part = transform.Find(partName);
            if (part == null) part = FindDeep(transform, partName);
            if (part != null) part.localScale = scale;
        }

        static Transform FindDeep(Transform root, string target)
        {
            for (int i = 0; i < root.childCount; i++)
            {
                Transform child = root.GetChild(i);
                if (child.name == target) return child;
                Transform nested = FindDeep(child, target);
                if (nested != null) return nested;
            }
            return null;
        }
    }
}
