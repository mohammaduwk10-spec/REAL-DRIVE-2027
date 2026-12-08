using UnityEngine;
using UnityEngine.EventSystems;

namespace RealDrive
{
    public enum TouchAction { Left, Right, Accelerator, Brake, Nitro, CameraSwitch, WeatherCycle, Recover, UpgradeEngine, UpgradeGrip, UpgradeNitro, Pause }

    public sealed class TouchButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public TouchAction action;
        bool pressed;

        public void OnPointerDown(PointerEventData eventData)
        {
            if (action == TouchAction.Pause)
            {
                PauseMenu menu = FindObjectOfType<PauseMenu>(true);
                if (menu != null) menu.TogglePause();
                return;
            }
            if (action == TouchAction.CameraSwitch)
            {
                CameraSwitcher.Instance?.ToggleCamera();
                return;
            }
            if (action == TouchAction.WeatherCycle)
            {
                RaceWeatherController weather = FindObjectOfType<RaceWeatherController>();
                if (weather != null) weather.CycleWeather();
                return;
            }
            if (action == TouchAction.Recover)
            {
                VehicleRecovery recovery = FindObjectOfType<VehicleRecovery>();
                if (recovery != null) recovery.Recover();
                return;
            }
            if (action == TouchAction.UpgradeEngine || action == TouchAction.UpgradeGrip || action == TouchAction.UpgradeNitro)
            {
                CareerProgression career = FindObjectOfType<CareerProgression>();
                if (career != null)
                {
                    bool bought = action == TouchAction.UpgradeEngine ? career.BuyEngineUpgrade() :
                                  action == TouchAction.UpgradeGrip ? career.BuyGripUpgrade() : career.BuyNitroUpgrade();
                    if (!bought && career.resultText != null) career.resultText.text = "NOT ENOUGH CREDITS OR MAX LEVEL";
                }
                return;
            }
            pressed = true;
            Apply(true);
        }

        public void OnPointerUp(PointerEventData eventData) => Release();
        public void OnPointerExit(PointerEventData eventData) => Release();

        void OnDisable() => Release();

        void Release()
        {
            if (!pressed) return;
            pressed = false;
            Apply(false);
        }

        void Apply(bool value)
        {
            TouchInput input = TouchInput.Instance;
            if (input == null) return;
            switch (action)
            {
                case TouchAction.Left: input.SetLeft(value); break;
                case TouchAction.Right: input.SetRight(value); break;
                case TouchAction.Accelerator: input.SetAccelerator(value); break;
                case TouchAction.Brake: input.SetBrake(value); break;
                case TouchAction.Nitro: input.SetNitro(value); break;
            }
        }
    }
}
