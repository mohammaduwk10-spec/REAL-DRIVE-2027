using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace RealDrive
{
    /// <summary>Mobile-friendly pause overlay with safe resume and race restart handling.</summary>
    public sealed class PauseMenu : MonoBehaviour
    {
        public GameObject panel;
        public Text stateLabel;
        public PaintCustomization paintShop;
        public Text paintLabel;
        public Text paintMessage;
        public VehicleGarage vehicleGarage;
        public Text vehicleLabel;
        public Text vehicleMessage;
        bool paused;

        void Start()
        {
            paused = false;
            Time.timeScale = 1f;
            if (panel != null) panel.SetActive(false);
        }

        public void TogglePause()
        {
            if (paused) Resume(); else Pause();
        }

        public void Pause()
        {
            if (paused) return;
            paused = true;
            if (TouchInput.Instance != null) TouchInput.Instance.ReleaseAll();
            Time.timeScale = 0f;
            if (panel != null) panel.SetActive(true);
            if (stateLabel != null) stateLabel.text = "PAUSED";
            RefreshPaintLabel();
            RefreshVehicleLabel();
        }

        public void Resume()
        {
            if (TouchInput.Instance != null) TouchInput.Instance.ReleaseAll();
            paused = false;
            Time.timeScale = 1f;
            if (panel != null) panel.SetActive(false);
        }

        public void VehicleNext()
        {
            if (vehicleGarage != null) vehicleGarage.SelectNext();
            RefreshVehicleLabel();
        }

        public void VehiclePrevious()
        {
            if (vehicleGarage != null) vehicleGarage.SelectPrevious();
            RefreshVehicleLabel();
        }

        public void BuyVehicle()
        {
            if (vehicleGarage == null) return;
            bool bought = vehicleGarage.BuyNextVehicle();
            if (vehicleMessage != null)
                vehicleMessage.text = bought ? "NEW VEHICLE UNLOCKED" : (vehicleGarage.UnlockedCount >= 3 ? "ALL VEHICLES UNLOCKED" : "NOT ENOUGH CREDITS");
            CareerProgression career = FindObjectOfType<CareerProgression>();
            if (career != null) career.RefreshLabels();
            RefreshVehicleLabel();
        }

        void RefreshVehicleLabel()
        {
            if (vehicleGarage != null && vehicleLabel != null)
                vehicleLabel.text = vehicleGarage.CurrentVehicleName + "  •  " + vehicleGarage.UnlockedCount + "/3 UNLOCKED\n" + vehicleGarage.CurrentVehicleSpecs;
        }

        public void PaintNext()
        {
            if (paintShop != null) paintShop.SelectNext();
            RefreshPaintLabel();
        }

        public void PaintPrevious()
        {
            if (paintShop != null) paintShop.SelectPrevious();
            RefreshPaintLabel();
        }

        public void BuyPaint()
        {
            if (paintShop == null) return;
            bool bought = paintShop.BuyNextPaint();
            if (paintMessage != null)
                paintMessage.text = bought ? "NEW PAINT UNLOCKED" : (paintShop.UnlockedCount >= 8 ? "ALL PAINTS UNLOCKED" : "NOT ENOUGH CREDITS");
            CareerProgression career = FindObjectOfType<CareerProgression>();
            if (career != null) career.RefreshLabels();
            RefreshPaintLabel();
        }

        void RefreshPaintLabel()
        {
            if (paintShop != null && paintLabel != null)
                paintLabel.text = paintShop.CurrentPaintName + "  •  " + paintShop.UnlockedCount + "/8 UNLOCKED";
        }

        public void RestartRace()
        {
            Time.timeScale = 1f;
            Scene active = SceneManager.GetActiveScene();
            if (!string.IsNullOrEmpty(active.path)) SceneManager.LoadScene(active.path);
            else SceneManager.LoadScene(active.buildIndex);
        }

        void OnDestroy() { Time.timeScale = 1f; }
        void OnApplicationPause(bool pause)
        {
            if (pause && !paused) Pause();
        }
    }
}
