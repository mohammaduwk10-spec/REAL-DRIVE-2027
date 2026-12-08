using UnityEngine;

namespace RealDrive
{
    /// <summary>Collectible track pickup: restores nitro and awards career credits once.</summary>
    [RequireComponent(typeof(Collider))]
    public sealed class NitroPickup : MonoBehaviour
    {
        [Min(1f)] public float nitroRestore = 35f;
        [Min(0)] public int creditReward = 50;
        [Min(0.1f)] public float rotationSpeed = 95f;
        Vector3 basePosition;
        bool collected;

        void Awake()
        {
            basePosition = transform.position;
            Collider trigger = GetComponent<Collider>();
            trigger.isTrigger = true;
        }

        void Update()
        {
            if (collected) return;
            transform.Rotate(Vector3.up, rotationSpeed * Time.deltaTime, Space.World);
            transform.position = basePosition + Vector3.up * (0.16f * Mathf.Sin(Time.time * 2.4f));
        }

        void OnTriggerEnter(Collider other)
        {
            if (collected) return;
            CarController car = other.GetComponentInParent<CarController>();
            if (car == null || !car.usePlayerInput) return;

            collected = true;
            car.RestoreNitro(nitroRestore);
            CareerProgression.AddCredits(creditReward);
            RaceManager race = FindObjectOfType<RaceManager>();
            if (race != null) race.ShowPickupMessage("NITRO +" + Mathf.RoundToInt(nitroRestore) + "%   •   +" + creditReward + " CREDITS");
            gameObject.SetActive(false);
        }
    }
}
