using UnityEngine;

namespace RealDrive
{
    /// <summary>Mobile touch input. The Android build intentionally has no keyboard dependency.</summary>
    public sealed class TouchInput : MonoBehaviour
    {
        public static TouchInput Instance { get; private set; }
        public float Steering { get; private set; }
        public bool Accelerating { get; private set; }
        public bool Braking { get; private set; }
        public bool Nitro { get; private set; }

        bool leftPressed, rightPressed;

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            ReleaseAll();
        }

        void OnDestroy() { if (Instance == this) Instance = null; }
        void OnApplicationFocus(bool hasFocus) { if (!hasFocus) ReleaseAll(); }
        void OnApplicationPause(bool paused) { if (paused) ReleaseAll(); }

        public void SetLeft(bool pressed) { leftPressed = pressed; RefreshSteering(); }
        public void SetRight(bool pressed) { rightPressed = pressed; RefreshSteering(); }
        public void SetAccelerator(bool value) { Accelerating = value; }
        public void SetNitro(bool value) { Nitro = value; }
        public void SetBrake(bool value) { Braking = value; }

        public void ReleaseAll()
        {
            leftPressed = rightPressed = false;
            Steering = 0f;
            Accelerating = Braking = Nitro = false;
        }

        void RefreshSteering()
        {
            // Screen-left steers left; screen-right steers right.
            Steering = leftPressed == rightPressed ? 0f : (leftPressed ? -1f : 1f);
        }
    }
}
