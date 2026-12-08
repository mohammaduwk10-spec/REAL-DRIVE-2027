using UnityEngine;
using UnityEngine.UI;

namespace RealDrive
{
    public sealed class SpeedometerUI : MonoBehaviour
    {
        public CarController playerCar;
        public Text speedText;
        public Text gearText;
        public Text statusText;
        public Text nitroText;

        void Update()
        {
            if (playerCar == null) return;
            if (speedText != null) speedText.text = Mathf.RoundToInt(playerCar.SpeedKmh).ToString("000") + " KM/H";
            if (gearText != null) gearText.text = "GEAR  " + playerCar.Gear;
            if (nitroText != null) nitroText.text = "NITRO  " + Mathf.RoundToInt(playerCar.NitroPercent) + "%";
        }
    }
}
