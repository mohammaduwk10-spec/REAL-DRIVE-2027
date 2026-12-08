using System.Collections.Generic;
using UnityEngine;

namespace RealDrive
{
    /// <summary>Lightweight runtime impact visuals. Cosmetic only; it never changes vehicle physics.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Rigidbody))]
    public sealed class VehicleDamageSystem : MonoBehaviour
    {
        [Range(1f, 30f)] public float impactThreshold = 7f;
        [Range(0.05f, 1f)] public float damagePerImpact = 0.18f;
        [Range(0.1f, 2f)] public float impactCooldown = 0.42f;
        [Range(1, 12)] public int maxVisualMarks = 8;
        public float Damage01 { get; private set; }

        readonly List<GameObject> marks = new List<GameObject>();
        float cooldown;
        Material scratchMaterial;
        Material crackMaterial;

        void Awake()
        {
            scratchMaterial = MakeMaterial("Impact Scuff", new Color(.035f, .042f, .048f, .9f));
            crackMaterial = MakeMaterial("Glass Crack", new Color(.035f, .045f, .052f, .96f));
        }

        void Update() { if (cooldown > 0f) cooldown -= Time.deltaTime; }

        void OnDestroy()
        {
            // These materials are created at runtime and are not owned by an asset.
            if (scratchMaterial != null) Destroy(scratchMaterial);
            if (crackMaterial != null) Destroy(crackMaterial);
        }

        void OnCollisionEnter(Collision collision)
        {
            float force = collision.relativeVelocity.magnitude;
            if (cooldown > 0f || force < impactThreshold || collision.contactCount == 0) return;
            ContactPoint contact = collision.GetContact(0);
            float severity = Mathf.Clamp01((force - impactThreshold) / 24f + .12f);
            Damage01 = Mathf.Clamp01(Damage01 + damagePerImpact * severity);
            CarController controller = GetComponent<CarController>();
            if (controller != null) controller.SetDamageLevel(Damage01);
            cooldown = impactCooldown;

            Vector3 normal = contact.normal.normalized;
            AddScuff(contact.point, normal, severity);
            Vector3 localPoint = transform.InverseTransformPoint(contact.point);
            // The procedural cabin is centered near y=1.03, z=-0.12. Only impacts
            // close to that area receive the cosmetic glass-crack overlay.
            if (localPoint.y > .76f && localPoint.y < 1.48f && localPoint.z > -.98f && localPoint.z < .82f && Mathf.Abs(localPoint.x) < .82f)
                AddGlassCrack(localPoint, severity);
        }

        public void RepairFully()
        {
            Damage01 = 0f;
            CarController controller = GetComponent<CarController>();
            if (controller != null) controller.SetDamageLevel(0f);
            for (int i = marks.Count - 1; i >= 0; i--)
                if (marks[i] != null) Destroy(marks[i]);
            marks.Clear();
            cooldown = 0f;
        }

        void AddScuff(Vector3 worldPoint, Vector3 worldNormal, float severity)
        {
            if (scratchMaterial == null) return;
            Vector3 local = transform.InverseTransformPoint(worldPoint);
            Vector3 localNormal = transform.InverseTransformDirection(worldNormal).normalized;
            Quaternion rotation = Quaternion.LookRotation(localNormal);
            GameObject mark = new GameObject("Impact Scuff Mark");
            mark.transform.SetParent(transform, false);
            mark.transform.localPosition = local + localNormal * .012f;
            mark.transform.localRotation = rotation;
            float width = Mathf.Lerp(.11f, .28f, severity);
            float length = Mathf.Lerp(.22f, .58f, severity);
            CreateMarkSegment(mark.transform, Vector3.zero, new Vector3(width, .008f, length), scratchMaterial);
            CreateMarkSegment(mark.transform, new Vector3(width * .55f, .002f, -length * .18f), new Vector3(width * .42f, .006f, length * .62f), scratchMaterial, 18f);
            RegisterMark(mark);
        }

        void AddGlassCrack(Vector3 localPoint, float severity)
        {
            if (crackMaterial == null) return;
            GameObject crack = new GameObject("Glass Crack Overlay");
            crack.transform.SetParent(transform, false);
            crack.transform.localPosition = localPoint;
            crack.transform.localRotation = Quaternion.identity;
            float radius = Mathf.Lerp(.18f, .42f, severity);
            int branches = 5;
            for (int i = 0; i < branches; i++)
            {
                float angle = i * (Mathf.PI * 2f / branches) + .24f;
                Vector3 end = new Vector3(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius, 0f);
                CreateLine(crack.transform, Vector3.zero, end, crackMaterial, .012f);
                Vector3 mid = end * .62f;
                Vector3 branchEnd = mid + new Vector3(-end.y, end.x, 0f).normalized * radius * .28f;
                CreateLine(crack.transform, mid, branchEnd, crackMaterial, .008f);
            }
            RegisterMark(crack);
        }

        void RegisterMark(GameObject mark)
        {
            marks.Add(mark);
            while (marks.Count > maxVisualMarks)
            {
                GameObject oldest = marks[0]; marks.RemoveAt(0);
                if (oldest != null) Destroy(oldest);
            }
        }

        static void CreateMarkSegment(Transform parent, Vector3 position, Vector3 scale, Material material, float angle = 0f)
        {
            GameObject segment = GameObject.CreatePrimitive(PrimitiveType.Cube);
            segment.name = "Scuff Detail"; segment.transform.SetParent(parent, false);
            segment.transform.localPosition = position; segment.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
            segment.transform.localScale = scale; segment.GetComponent<Renderer>().sharedMaterial = material;
            Collider col = segment.GetComponent<Collider>(); if (col != null) Destroy(col);
        }

        static void CreateLine(Transform parent, Vector3 a, Vector3 b, Material material, float thickness)
        {
            Vector3 delta = b - a;
            GameObject line = GameObject.CreatePrimitive(PrimitiveType.Cube);
            line.name = "Crack Branch"; line.transform.SetParent(parent, false);
            line.transform.localPosition = (a + b) * .5f;
            line.transform.localRotation = Quaternion.FromToRotation(Vector3.right, delta.normalized);
            line.transform.localScale = new Vector3(delta.magnitude, thickness, thickness);
            line.GetComponent<Renderer>().sharedMaterial = material;
            Collider col = line.GetComponent<Collider>(); if (col != null) Destroy(col);
        }

        static Material MakeMaterial(string materialName, Color color)
        {
            Shader shader = Shader.Find("Standard");
            if (shader == null) shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
            {
                Debug.LogWarning("REAL DRIVE: No supported shader found for impact visuals; cosmetic marks are disabled.");
                return null;
            }
            Material material = new Material(shader) { name = materialName, color = color, enableInstancing = true };
            if (material.HasProperty("_Glossiness")) material.SetFloat("_Glossiness", .12f);
            return material;
        }
    }
}
