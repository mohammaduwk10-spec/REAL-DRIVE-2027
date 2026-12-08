using UnityEngine;

namespace RealDrive
{
    public sealed class CameraSwitcher : MonoBehaviour
    {
        public static CameraSwitcher Instance { get; private set; }
        public GameObject exteriorCamera;
        public GameObject interiorCamera;
        public AudioListener exteriorListener;
        public AudioListener interiorListener;
        public bool startInside;
        bool inside;

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            inside = startInside;
        }

        void Start() => ApplyMode();
        void OnDestroy() { if (Instance == this) Instance = null; }

        public void ToggleCamera()
        {
            inside = !inside;
            ApplyMode();
        }

        void ApplyMode()
        {
            if (exteriorCamera != null) exteriorCamera.SetActive(!inside);
            if (interiorCamera != null) interiorCamera.SetActive(inside);
            if (exteriorListener != null) exteriorListener.enabled = !inside;
            if (interiorListener != null) interiorListener.enabled = inside;
        }
    }
}
