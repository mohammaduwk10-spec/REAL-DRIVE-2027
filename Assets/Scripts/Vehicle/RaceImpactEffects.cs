using UnityEngine;

namespace RealDrive
{
    /// <summary>Short low-budget spark burst on significant impacts.</summary>
    public sealed class RaceImpactEffects : MonoBehaviour
    {
        ParticleSystem sparks;
        float cooldown;

        void Awake()
        {
            GameObject fx = new GameObject("Impact Sparks");
            fx.transform.SetParent(transform, false);
            sparks = fx.AddComponent<ParticleSystem>();
            var main = sparks.main;
            main.loop = false;
            main.duration = .35f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(.12f, .42f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(2.5f, 7f);
            main.startSize = new ParticleSystem.MinMaxCurve(.025f, .07f);
            main.startColor = new Color(1f, .62f, .18f, 1f);
            main.maxParticles = 55;
            var emission = sparks.emission;
            emission.rateOverTime = 0f;
            var shape = sparks.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 48f;
            shape.radius = .18f;
            var renderer = sparks.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.lengthScale = 2.4f;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        void Update()
        {
            if (cooldown > 0f) cooldown -= Time.deltaTime;
        }

        void OnCollisionEnter(Collision collision)
        {
            if (cooldown > 0f || collision.relativeVelocity.magnitude < 5.5f) return;
            ContactPoint contact = collision.GetContact(0);
            sparks.transform.position = contact.point;
            sparks.transform.rotation = Quaternion.LookRotation(contact.normal);
            sparks.Play();
            cooldown = .28f;
        }
    }
}
