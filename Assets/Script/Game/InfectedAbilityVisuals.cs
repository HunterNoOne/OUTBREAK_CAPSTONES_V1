using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace OUTBREAK.Game
{
    internal static class InfectedAbilityVisuals
    {
        public static GameObject CreateFeverProjectile(float radius)
        {
            GameObject result = Primitive("Fever projectile", PrimitiveType.Sphere, Vector3.one * radius * 2f);
            Paint(result, new Color(1f, 0.22f, 0.06f), 0f);
            return result;
        }

        public static void CreateIncubationZone(Vector3 position, float radius, float duration)
        {
            GameObject result = Ring("Incubation zone", new Color(0.4f, 1f, 0.16f, 0.8f), duration, 0f);
            result.transform.position = position + Vector3.up * 0.12f;
            result.transform.localScale = Vector3.one * radius;
        }

        public static GameObject CreateTrailMarker(RaycastHit ground, Vector3 direction, bool left, float duration, float clarity = 0.7f)
        {
            GameObject result = Primitive(left ? "Left scent footprint" : "Right scent footprint",
                PrimitiveType.Quad, new Vector3(0.34f, 0.7f, 1f));
            Vector3 tangent = Vector3.ProjectOnPlane(direction, ground.normal).normalized;
            if (tangent.sqrMagnitude < 0.001f) tangent = Vector3.ProjectOnPlane(Vector3.forward, ground.normal).normalized;
            result.transform.SetPositionAndRotation(ground.point + ground.normal * 0.006f,
                Quaternion.LookRotation(ground.normal, tangent));
            Material template = Resources.Load<Material>("UI/ScentFootprint");
            Color tint = new Color(0.75f, 0.12f, 0.1f, Mathf.Lerp(0.22f, 0.95f, Mathf.Clamp01(clarity)));
            Material material = template != null ? new Material(template) : CreateMaterial(tint);
            SetColor(material, tint);
            if (left && material.HasProperty("_UnlitColorMap"))
            {
                material.SetTextureScale("_UnlitColorMap", new Vector2(-1f, 1f));
                material.SetTextureOffset("_UnlitColorMap", new Vector2(1f, 0f));
            }
            result.GetComponent<Renderer>().sharedMaterial = material;
            result.transform.SetParent(ground.collider.transform, true);
            result.AddComponent<InfectedWorldEffect>().Initialize(material, duration, 0f);
            return result;
        }
        public static GameObject CreatePulse(Vector3 position, Color color, float duration = 2f, float radius = 2f)
        {
            GameObject result = Ring("Noise pulse", color, duration, radius);
            result.transform.position = position + Vector3.up * 0.15f;
            result.transform.localScale = Vector3.one * 0.3f;
            return result;
        }

        public static GameObject CreateOutbreakAura()
        {
            return Ring("Outbreak aura", new Color(1f, 0.45f, 0.06f, 0.9f), 0f, 0f);
        }

        private static GameObject Ring(string name, Color color, float duration, float growth)
        {
            GameObject result = new GameObject(name);
            LineRenderer line = result.AddComponent<LineRenderer>();
            line.useWorldSpace = false;
            line.loop = true;
            line.positionCount = 64;
            line.widthMultiplier = 0.06f;
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.receiveShadows = false;
            for (int i = 0; i < line.positionCount; i++)
            {
                float angle = i * Mathf.PI * 2f / line.positionCount;
                line.SetPosition(i, new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)));
            }
            Material material = CreateMaterial(color);
            line.sharedMaterial = material;
            result.AddComponent<InfectedWorldEffect>().Initialize(material, duration, growth);
            return result;
        }

        private static GameObject Primitive(string name, PrimitiveType type, Vector3 scale)
        {
            GameObject result = GameObject.CreatePrimitive(type);
            result.name = name;
            result.layer = 2; // Visuals never participate in aim or combat queries.
            result.transform.localScale = scale;
            Collider collider = result.GetComponent<Collider>();
            collider.enabled = false;
            Object.Destroy(collider);
            Renderer renderer = result.GetComponent<Renderer>();
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return result;
        }

        private static void Paint(GameObject target, Color color, float duration)
        {
            Material material = CreateMaterial(color);
            target.GetComponent<Renderer>().sharedMaterial = material;
            target.AddComponent<InfectedWorldEffect>().Initialize(material, duration, 0f);
        }

        internal static Material CreateMaterial(Color color)
        {
            Shader shader = Shader.Find("HDRP/Unlit") ?? Shader.Find("Unlit/Color");
            Material material = new Material(shader);
            SetColor(material, color);
            if (material.HasProperty("_SurfaceType"))
            {
                material.SetFloat("_SurfaceType", 1f);
                material.SetFloat("_BlendMode", 0f);
                material.SetFloat("_TransparentZWrite", 0f);
                material.SetFloat("_EmissiveExposureWeight", 0f);
                HDMaterial.ValidateMaterial(material);
            }
            return material;
        }

        internal static void SetColor(Material material, Color color)
        {
            if (material.HasProperty("_UnlitColor")) material.SetColor("_UnlitColor", color);
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
            if (material.HasProperty("_Color")) material.SetColor("_Color", color);
            if (material.HasProperty("_EmissiveColor")) material.SetColor("_EmissiveColor", color * 2f);
        }
    }
}
