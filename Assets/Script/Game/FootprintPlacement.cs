using UnityEngine;

namespace OUTBREAK.Game
{
    public static class FootprintPlacement
    {
        public static bool TryPlace(Transform target, Vector3 forward, bool left, out RaycastHit ground)
        {
            CharacterController body = target.GetComponent<CharacterController>();
            if (body == null) { ground = default; return false; }
            Vector3 scale = target.lossyScale;
            Vector3 bottom = target.TransformPoint(body.center) - Vector3.up * (body.height * Mathf.Abs(scale.y) * 0.5f);
            float tolerance = Mathf.Clamp(body.skinWidth * Mathf.Abs(scale.y) + 0.06f, 0.1f, 0.3f);
            Vector3 right = Vector3.Cross(Vector3.up, forward).normalized;
            return TryProject(target.gameObject.scene.GetPhysicsScene(), bottom + right * (left ? -0.18f : 0.18f),
                tolerance, out ground);
        }

        public static bool TryProject(PhysicsScene scene, Vector3 sole, float tolerance, out RaycastHit ground)
        {
            const float lift = 0.12f;
            int surfaces = Physics.DefaultRaycastLayers & ~(1 << 3) & ~(1 << 5);
            if (!scene.Raycast(sole + Vector3.up * lift, Vector3.down, out ground,
                lift + tolerance, surfaces, QueryTriggerInteraction.Ignore)) return false;
            return Vector3.Dot(ground.normal, Vector3.up) >= 0.5f;
        }
    }
}
